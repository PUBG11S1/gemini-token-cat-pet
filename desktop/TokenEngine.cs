using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace GeminiCatPet;

public sealed class TokenEngine
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(45) };

    public PetConfig Config { get; private set; }
    public TokenLedger Ledger { get; private set; }
    public long SessionTokens { get; private set; }
    public int SessionMeals { get; private set; }
    public bool IsEating { get; private set; }
    public string LatestTitle { get; private set; } = "现在饱饱的，不做数学题，专心陪主人～";
    public string LatestStreamText { get; private set; } = "✨ 小猫吃饱开心时零消耗；饿了会自动演算数学题吃 Token（越饿题目越复杂）。";
    public long LatestMealTokens { get; private set; }

    private CancellationTokenSource? _activeCts;
    private readonly List<(DateTime Ts, long Tokens)> _recentBurns = new();

    public event Action<int, string, string>? MealStarted; // tier, tierName, title
    public event Action<int, string, string, long>? MealProgress; // tier, title, text, curTok
    public event Action<MathMealRecord, double>? MealFinished;
    public event Action<string>? MealAborted;
    public event Action<string>? MealError;
    public event Action<string>? EatBlocked;
    public event Action? StatsChanged;

    public TokenEngine()
    {
        Config = AppStorage.LoadConfig();
        Ledger = AppStorage.LoadLedger();
    }

    public void SaveConfig()
    {
        AppStorage.SaveConfig(Config);
        StatsChanged?.Invoke();
    }

    public void SetFrozen(bool frozen)
    {
        Config.Frozen = frozen;
        SaveConfig();
        if (frozen && IsEating)
        {
            AbortCurrentMeal("主人开启了停嘴锁，小猫乖乖放下笔啦～");
        }
    }

    public void AbortCurrentMeal(string reason)
    {
        _activeCts?.Cancel();
        _activeCts = null;
        if (IsEating)
        {
            IsEating = false;
            MealAborted?.Invoke(reason);
            StatsChanged?.Invoke();
        }
    }

    public void RefillSimPool(long delta = 50_000)
    {
        Config.SimPoolTotal = Math.Min(10_000_000, Config.SimPoolTotal + delta);
        SaveConfig();
    }

    public void ResetToday()
    {
        Ledger.Date = DateTime.Now.ToString("yyyy-MM-dd");
        Ledger.DailyTokens = 0;
        Ledger.Meals.Clear();
        SessionTokens = 0;
        SessionMeals = 0;
        _recentBurns.Clear();
        AppStorage.SaveLedger(Ledger);
        StatsChanged?.Invoke();
    }

    public long GetBurnRatePerMin()
    {
        var cutoff = DateTime.UtcNow.AddSeconds(-60);
        _recentBurns.RemoveAll(b => b.Ts < cutoff);
        long sum = 0;
        foreach (var b in _recentBurns) sum += b.Tokens;
        return sum;
    }

    public string GetModeLabel() => Config.Mode switch
    {
        "gemini" => $"Gemini ({Config.GeminiModel})",
        "openai" => $"API ({Config.OpenAiModel})",
        _ => "本地模拟池"
    };

    public (bool Ok, string Reason, string Message) CanEat()
    {
        if (Config.Frozen)
            return (false, "frozen", "停嘴锁已开启，小猫乖乖不吃 Token～");
        if (IsEating)
            return (false, "busy", "正在啃上一道数学题中");

        var today = DateTime.Now.ToString("yyyy-MM-dd");
        if (Ledger.Date != today)
        {
            Ledger.Date = today;
            Ledger.DailyTokens = 0;
        }
        if (Ledger.DailyTokens >= Config.DailyCap)
            return (false, "cap", $"已达到单日安全上限（{Config.DailyCap:N0} tok），今天先停嘴啦！");
        if (Config.Mode == "sim" && Ledger.SimConsumed >= Config.SimPoolTotal)
            return (false, "empty_sim", "本地模拟猫粮碗空啦！右键→设置里点「+补货 50k」即可续杯～");
        return (true, "", "");
    }

    private void RecordDelta(long delta)
    {
        if (delta <= 0) return;
        SessionTokens += delta;
        Ledger.DailyTokens += delta;
        if (Config.Mode == "sim") Ledger.SimConsumed += delta;
        _recentBurns.Add((DateTime.UtcNow, delta));
        StatsChanged?.Invoke();
    }

    private void FinishMeal(int tier, string tierName, string title, long totalTok, long promptTok, long compTok, double fullnessGain, string fullText)
    {
        SessionMeals++;
        LatestTitle = title;
        LatestStreamText = fullText;
        LatestMealTokens = totalTok;

        var rec = new MathMealRecord
        {
            Time = DateTime.Now.ToString("HH:mm:ss"),
            Tier = tier,
            TierName = tierName,
            Title = title,
            TotalTokens = totalTok,
            PromptTokens = promptTok,
            CompletionTokens = compTok,
            Mode = Config.Mode
        };
        Ledger.Meals.Insert(0, rec);
        if (Ledger.Meals.Count > 30) Ledger.Meals.RemoveRange(30, Ledger.Meals.Count - 30);
        AppStorage.SaveLedger(Ledger);

        IsEating = false;
        MealFinished?.Invoke(rec, fullnessGain);
        StatsChanged?.Invoke();
    }

    public async Task EatMathMealAsync(int tier)
    {
        var check = CanEat();
        if (!check.Ok)
        {
            if (check.Reason != "busy") EatBlocked?.Invoke(check.Message);
            return;
        }

        IsEating = true;
        _activeCts?.Cancel();
        _activeCts = new CancellationTokenSource();
        var ct = _activeCts.Token;

        try
        {
            if (Config.Mode == "sim")
            {
                await RunSimMealAsync(tier, ct);
            }
            else if (Config.Mode == "gemini")
            {
                await RunGeminiMealAsync(tier, ct);
            }
            else
            {
                await RunOpenAiMealAsync(tier, ct);
            }
        }
        catch (OperationCanceledException)
        {
            IsEating = false;
        }
        catch (Exception ex)
        {
            IsEating = false;
            LatestStreamText = $"⚠ 调用失败：{ex.Message}";
            MealError?.Invoke($"数学猫粮请求失败：{ex.Message}");
            StatsChanged?.Invoke();
        }
    }

    private async Task RunSimMealAsync(int tier, CancellationToken ct)
    {
        var meal = MathBank.GenerateSimMeal(tier);
        LatestTitle = meal.Title;
        LatestMealTokens = 0;
        MealStarted?.Invoke(meal.Tier, meal.TierName, meal.Title);
        RecordDelta(meal.PromptTokens);

        int cursor = 0;
        long creditedComp = 0;
        int stepChars = tier >= 3 ? 18 : tier == 2 ? 12 : 7;
        int delayMs = tier >= 3 ? 42 : tier == 2 ? 55 : 65;

        while (cursor < meal.Content.Length)
        {
            ct.ThrowIfCancellationRequested();
            cursor = Math.Min(meal.Content.Length, cursor + stepChars);
            double ratio = (double)cursor / Math.Max(1, meal.Content.Length);
            long targetComp = (long)Math.Round(meal.CompletionTokens * ratio);
            long delta = Math.Max(0, targetComp - creditedComp);
            creditedComp = targetComp;
            if (delta > 0) RecordDelta(delta);

            LatestStreamText = meal.Content[..cursor];
            LatestMealTokens = meal.PromptTokens + creditedComp;
            MealProgress?.Invoke(meal.Tier, meal.Title, LatestStreamText, LatestMealTokens);
            await Task.Delay(delayMs, ct);
        }

        FinishMeal(meal.Tier, meal.TierName, meal.Title,
            meal.PromptTokens + meal.CompletionTokens,
            meal.PromptTokens, meal.CompletionTokens,
            meal.FullnessGain, meal.Content);
    }

    private async Task RunGeminiMealAsync(int tier, CancellationToken ct)
    {
        var key = Config.GeminiKey.Trim();
        if (string.IsNullOrEmpty(key))
        {
            IsEating = false;
            MealError?.Invoke("尚未填写 Gemini API Key，右键小猫 → 设置 里填入或切回本地模拟模式。");
            return;
        }

        var spec = MathBank.BuildApiSpec(tier);
        var model = string.IsNullOrWhiteSpace(Config.GeminiModel) ? "gemini-2.5-flash" : Config.GeminiModel.Trim();
        var baseUrl = (string.IsNullOrWhiteSpace(Config.GeminiBase) ? "https://generativelanguage.googleapis.com" : Config.GeminiBase).TrimEnd('/');
        var url = $"{baseUrl}/v1beta/models/{Uri.EscapeDataString(model)}:generateContent?key={Uri.EscapeDataString(key)}";

        LatestTitle = spec.Title;
        LatestStreamText = $"✦ 正在向 Gemini ({model}) 发送数学题点单...";
        MealStarted?.Invoke(spec.Tier, spec.TierName, spec.Title);
        MealProgress?.Invoke(spec.Tier, spec.Title, LatestStreamText, 0);

        var payload = new
        {
            systemInstruction = new { parts = new[] { new { text = spec.SystemPrompt } } },
            contents = new[] { new { role = "user", parts = new[] { new { text = spec.UserPrompt } } } },
            generationConfig = new { temperature = 0.7, maxOutputTokens = spec.MaxOutputTokens }
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        using var resp = await Http.SendAsync(req, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(raw);

        if (!resp.IsSuccessStatusCode)
        {
            var errMsg = doc.RootElement.TryGetProperty("error", out var e) && e.TryGetProperty("message", out var m)
                ? m.GetString() : $"HTTP {(int)resp.StatusCode}";
            throw new InvalidOperationException(errMsg);
        }

        var sb = new StringBuilder();
        if (doc.RootElement.TryGetProperty("candidates", out var cands) && cands.GetArrayLength() > 0)
        {
            var parts = cands[0].GetProperty("content").GetProperty("parts");
            foreach (var p in parts.EnumerateArray())
            {
                if (p.TryGetProperty("text", out var t)) sb.Append(t.GetString());
            }
        }
        var outText = sb.ToString().Trim();
        if (string.IsNullOrEmpty(outText)) outText = "(返回为空)";

        long promptTok = MathBank.EstimateTokens(spec.SystemPrompt + spec.UserPrompt);
        long compTok = MathBank.EstimateTokens(outText);
        long totalTok = promptTok + compTok;

        if (doc.RootElement.TryGetProperty("usageMetadata", out var u))
        {
            if (u.TryGetProperty("promptTokenCount", out var pt)) promptTok = pt.GetInt64();
            if (u.TryGetProperty("candidatesTokenCount", out var ctEl)) compTok = ctEl.GetInt64();
            if (u.TryGetProperty("totalTokenCount", out var tt)) totalTok = tt.GetInt64();
        }

        await RevealAndFinishAsync(spec, outText, promptTok, compTok, totalTok, ct);
    }

    private async Task RunOpenAiMealAsync(int tier, CancellationToken ct)
    {
        var baseUrl = (string.IsNullOrWhiteSpace(Config.OpenAiBase) ? "http://localhost:11434/v1" : Config.OpenAiBase).TrimEnd('/');
        var model = string.IsNullOrWhiteSpace(Config.OpenAiModel) ? "qwen2.5:7b" : Config.OpenAiModel.Trim();
        var spec = MathBank.BuildApiSpec(tier);

        LatestTitle = spec.Title;
        LatestStreamText = $"✦ 正在向 {model} ({baseUrl}) 点单数学猫粮...";
        MealStarted?.Invoke(spec.Tier, spec.TierName, spec.Title);
        MealProgress?.Invoke(spec.Tier, spec.Title, LatestStreamText, 0);

        var payload = new
        {
            model,
            messages = new[]
            {
                new { role = "system", content = spec.SystemPrompt },
                new { role = "user", content = spec.UserPrompt }
            },
            max_tokens = spec.MaxOutputTokens,
            temperature = 0.7
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/chat/completions")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrWhiteSpace(Config.OpenAiKey))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Config.OpenAiKey.Trim());
        }

        using var resp = await Http.SendAsync(req, ct);
        var raw = await resp.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(raw);

        if (!resp.IsSuccessStatusCode)
        {
            var errMsg = doc.RootElement.TryGetProperty("error", out var e) && e.TryGetProperty("message", out var m)
                ? m.GetString() : $"HTTP {(int)resp.StatusCode}";
            throw new InvalidOperationException(errMsg);
        }

        var outText = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()?.Trim()
            ?? "(返回为空)";

        long promptTok = MathBank.EstimateTokens(spec.SystemPrompt + spec.UserPrompt);
        long compTok = MathBank.EstimateTokens(outText);
        long totalTok = promptTok + compTok;

        if (doc.RootElement.TryGetProperty("usage", out var u))
        {
            if (u.TryGetProperty("prompt_tokens", out var pt)) promptTok = pt.GetInt64();
            if (u.TryGetProperty("completion_tokens", out var ctEl)) compTok = ctEl.GetInt64();
            if (u.TryGetProperty("total_tokens", out var tt)) totalTok = tt.GetInt64();
        }

        await RevealAndFinishAsync(spec, outText, promptTok, compTok, totalTok, ct);
    }

    private async Task RevealAndFinishAsync(ApiMathSpec spec, string outText, long promptTok, long compTok, long totalTok, CancellationToken ct)
    {
        RecordDelta(promptTok);
        int cursor = 0;
        long credited = 0;
        int step = Math.Max(14, outText.Length / 36);

        while (cursor < outText.Length)
        {
            ct.ThrowIfCancellationRequested();
            cursor = Math.Min(outText.Length, cursor + step);
            double ratio = (double)cursor / Math.Max(1, outText.Length);
            long target = (long)Math.Round(Math.Max(0, totalTok - promptTok) * ratio);
            long delta = Math.Max(0, target - credited);
            credited = target;
            if (delta > 0) RecordDelta(delta);

            LatestStreamText = outText[..cursor];
            LatestMealTokens = promptTok + credited;
            MealProgress?.Invoke(spec.Tier, spec.Title, LatestStreamText, LatestMealTokens);
            await Task.Delay(34, ct);
        }

        FinishMeal(spec.Tier, spec.TierName, spec.Title, totalTok, promptTok, compTok, spec.FullnessGain, outText);
    }

    public async Task<(bool Ok, string Message)> TestConnectionAsync(PetConfig draft)
    {
        if (draft.Mode == "sim")
            return (true, $"本地安全模拟池已就绪（容量 {draft.SimPoolTotal:N0} tokens，零花费）。");

        try
        {
            if (draft.Mode == "gemini")
            {
                if (string.IsNullOrWhiteSpace(draft.GeminiKey))
                    return (false, "请先填写 Gemini API Key。");
                var model = string.IsNullOrWhiteSpace(draft.GeminiModel) ? "gemini-2.5-flash" : draft.GeminiModel.Trim();
                var baseUrl = (string.IsNullOrWhiteSpace(draft.GeminiBase) ? "https://generativelanguage.googleapis.com" : draft.GeminiBase).TrimEnd('/');
                var url = $"{baseUrl}/v1beta/models/{Uri.EscapeDataString(model)}:generateContent?key={Uri.EscapeDataString(draft.GeminiKey.Trim())}";
                var payload = new
                {
                    contents = new[] { new { role = "user", parts = new[] { new { text = "2+3=? 只回答数字和喵" } } } },
                    generationConfig = new { maxOutputTokens = 20 }
                };
                using var resp = await Http.PostAsync(url, new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json"));
                var raw = await resp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(raw);
                if (!resp.IsSuccessStatusCode)
                    return (false, $"连接失败：HTTP {(int)resp.StatusCode} - {raw[..Math.Min(160, raw.Length)]}");
                var txt = doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString()?.Trim();
                long tok = doc.RootElement.TryGetProperty("usageMetadata", out var u) && u.TryGetProperty("totalTokenCount", out var t) ? t.GetInt64() : 0;
                return (true, $"连接 Gemini 成功！回复「{txt}」（消耗 {tok} tok）");
            }
            else
            {
                var baseUrl = (string.IsNullOrWhiteSpace(draft.OpenAiBase) ? "http://localhost:11434/v1" : draft.OpenAiBase).TrimEnd('/');
                var model = string.IsNullOrWhiteSpace(draft.OpenAiModel) ? "qwen2.5:7b" : draft.OpenAiModel.Trim();
                var payload = new
                {
                    model,
                    messages = new[] { new { role = "user", content = "2+3=? 只回答数字和喵" } },
                    max_tokens = 20
                };
                using var req = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/chat/completions")
                {
                    Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
                };
                if (!string.IsNullOrWhiteSpace(draft.OpenAiKey))
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", draft.OpenAiKey.Trim());
                using var resp = await Http.SendAsync(req);
                var raw = await resp.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(raw);
                if (!resp.IsSuccessStatusCode)
                    return (false, $"连接失败：HTTP {(int)resp.StatusCode} - {raw[..Math.Min(160, raw.Length)]}");
                var txt = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()?.Trim();
                long tok = doc.RootElement.TryGetProperty("usage", out var u) && u.TryGetProperty("total_tokens", out var t) ? t.GetInt64() : 0;
                return (true, $"连接成功！回复「{txt}」（消耗 {tok} tok）");
            }
        }
        catch (Exception ex)
        {
            return (false, $"连接失败：{ex.Message}");
        }
    }
}

using System.IO;
using System.Text.Json;

namespace GeminiCatPet;

public enum PetState
{
    Idle,
    Happy,
    Petted,
    Nuzzle,
    TiredMeow,
    Hungry,
    StarvingMath,
    FullSleepy
}

public sealed class PetConfig
{
    public string Mode { get; set; } = "sim"; // "sim" | "gemini" | "openai"
    public long SimPoolTotal { get; set; } = 100_000;
    public string GeminiKey { get; set; } = "";
    public string GeminiModel { get; set; } = "gemini-2.5-flash";
    public string GeminiBase { get; set; } = "https://generativelanguage.googleapis.com";
    public string OpenAiBase { get; set; } = "http://localhost:11434/v1";
    public string OpenAiModel { get; set; } = "qwen2.5:7b";
    public string OpenAiKey { get; set; } = "";
    public long DailyCap { get; set; } = 30_000;
    public bool AutoEat { get; set; } = true;
    public bool Frozen { get; set; } = false;
    public bool SoundEnabled { get; set; } = true;
    public bool BubbleEnabled { get; set; } = true;
    public bool Topmost { get; set; } = true;
    public string Pace { get; set; } = "normal"; // "chill" | "normal" | "turbo"
    public int PetSize { get; set; } = 196; // 150 | 196 | 240
}

public sealed class MathMealRecord
{
    public string Time { get; set; } = "";
    public int Tier { get; set; }
    public string TierName { get; set; } = "";
    public string Title { get; set; } = "";
    public long TotalTokens { get; set; }
    public long PromptTokens { get; set; }
    public long CompletionTokens { get; set; }
    public string Mode { get; set; } = "sim";
}

public sealed class TokenLedger
{
    public string Date { get; set; } = DateTime.Now.ToString("yyyy-MM-dd");
    public long DailyTokens { get; set; }
    public long SimConsumed { get; set; }
    public List<MathMealRecord> Meals { get; set; } = new();
}

public static class AppStorage
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    private static string DataDir
    {
        get
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeminiCatPet");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    private static string ConfigPath => Path.Combine(DataDir, "config.json");
    private static string LedgerPath => Path.Combine(DataDir, "ledger.json");

    public static PetConfig LoadConfig()
    {
        try
        {
            if (File.Exists(ConfigPath))
            {
                var json = File.ReadAllText(ConfigPath);
                return JsonSerializer.Deserialize<PetConfig>(json) ?? new PetConfig();
            }
        }
        catch { }
        return new PetConfig();
    }

    public static void SaveConfig(PetConfig cfg)
    {
        try
        {
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(cfg, JsonOpts));
        }
        catch { }
    }

    public static TokenLedger LoadLedger()
    {
        var today = DateTime.Now.ToString("yyyy-MM-dd");
        try
        {
            if (File.Exists(LedgerPath))
            {
                var parsed = JsonSerializer.Deserialize<TokenLedger>(File.ReadAllText(LedgerPath));
                if (parsed != null)
                {
                    if (parsed.Date != today)
                    {
                        return new TokenLedger
                        {
                            Date = today,
                            DailyTokens = 0,
                            SimConsumed = parsed.SimConsumed,
                            Meals = new()
                        };
                    }
                    return parsed;
                }
            }
        }
        catch { }
        return new TokenLedger { Date = today };
    }

    public static void SaveLedger(TokenLedger ledger)
    {
        try
        {
            File.WriteAllText(LedgerPath, JsonSerializer.Serialize(ledger, JsonOpts));
        }
        catch { }
    }
}

using System.Text;

namespace GeminiCatPet;

public sealed class SimMathMeal
{
    public int Tier { get; init; }
    public string TierName { get; init; } = "";
    public string Title { get; init; } = "";
    public string Content { get; init; } = "";
    public long PromptTokens { get; init; }
    public long CompletionTokens { get; init; }
    public double FullnessGain { get; init; }
}

public sealed class ApiMathSpec
{
    public int Tier { get; init; }
    public string TierName { get; init; } = "";
    public string Title { get; init; } = "";
    public string SystemPrompt { get; init; } = "";
    public string UserPrompt { get; init; } = "";
    public int MaxOutputTokens { get; init; }
    public double FullnessGain { get; init; }
}

public static class MathBank
{
    private static readonly Random Rng = new();

    public static long EstimateTokens(string? text)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        int cjk = 0, other = 0;
        foreach (char c in text)
        {
            if (c >= 0x4e00 && c <= 0x9fff) cjk++;
            else other++;
        }
        return Math.Max(1, (long)Math.Round(cjk * 0.65 + other * 0.28));
    }

    public static SimMathMeal GenerateSimMeal(int tier)
    {
        if (tier <= 1)
        {
            int kind = Rng.Next(3);
            if (kind == 0)
            {
                int a = Rng.Next(14, 52), b = Rng.Next(12, 39), c = Rng.Next(25, 190);
                int prod = a * b, ans = prod + c;
                string body = string.Join('\n',
                    "[猫粮点心 · Tier 1 轻度解馋]",
                    $"题目：计算 {a} × {b} + {c}",
                    $"Step 1: {a} × {b} = {prod}",
                    $"Step 2: {prod} + {c} = {ans}",
                    $"喵~ 嚼嚼嚼，小饼干下肚，结果 = {ans} ✦");
                return new SimMathMeal
                {
                    Tier = 1, TierName = "微饿·轻食",
                    Title = $"轻食算术：{a} × {b} + {c}",
                    Content = body,
                    PromptTokens = Rng.Next(16, 27),
                    CompletionTokens = Math.Max(42, EstimateTokens(body) + Rng.Next(14, 30)),
                    FullnessGain = 19
                };
            }
            if (kind == 1)
            {
                int x = Rng.Next(3, 19), k = Rng.Next(3, 10), m = Rng.Next(5, 35);
                int rhs = k * x + m;
                string body = string.Join('\n',
                    "[猫粮点心 · Tier 1 轻度解馋]",
                    $"解方程：{k}x + {m} = {rhs}",
                    $"Step 1: {k}x = {rhs} - {m} = {k * x}",
                    $"Step 2: x = {x}，验算 {k}×{x}+{m} = {rhs} ✓",
                    "喵呜~ 刚好垫垫小肚子！");
                return new SimMathMeal
                {
                    Tier = 1, TierName = "微饿·轻食",
                    Title = $"一元方程：{k}x + {m} = {rhs}",
                    Content = body,
                    PromptTokens = Rng.Next(18, 28),
                    CompletionTokens = Math.Max(46, EstimateTokens(body) + Rng.Next(15, 32)),
                    FullnessGain = 20
                };
            }
            int n = Rng.Next(12, 38);
            int sum = n * (n + 1) / 2;
            string gBody = string.Join('\n',
                "[猫粮点心 · Tier 1 轻度解馋]",
                $"高斯求和：S_{n} = 1 + 2 + … + {n}",
                $"S_{n} = {n}×({n}+1)/2 = {sum}",
                $"喵~ 顺滑得像小鱼干一样，S_{n} = {sum} ✦");
            return new SimMathMeal
            {
                Tier = 1, TierName = "微饿·轻食",
                Title = $"高斯求和：1 + 2 + … + {n}",
                Content = gBody,
                PromptTokens = Rng.Next(15, 25),
                CompletionTokens = Math.Max(40, EstimateTokens(gBody) + Rng.Next(12, 26)),
                FullnessGain = 18
            };
        }

        if (tier == 2)
        {
            int a = Rng.Next(2, 7), b = Rng.Next(1, 6), up = Rng.Next(2, 5);
            double val = a * Math.Pow(up, 3) / 3.0 + b * Math.Pow(up, 2) / 2.0;
            string body = string.Join('\n',
                "[星辰正餐 · Tier 2 中度饥饿演算]",
                $"求定积分 I = ∫₀^{up} ({a}x² + {b}x) dx",
                $"Step 1: 原函数 F(x) = ({a}/3)x³ + ({b}/2)x² + C",
                $"Step 2: F({up}) - F(0) = {(a * Math.Pow(up, 3) / 3.0):F4} + {(b * Math.Pow(up, 2) / 2.0):F4} = {val:F4}",
                $"Step 3: 辛普森数值复核 I_simpson = {val:F4}，零误差通过！",
                $"咔嚓咔嚓真香喵 ✦");
            return new SimMathMeal
            {
                Tier = 2, TierName = "饿了·正餐",
                Title = $"定积分正餐：∫₀^{up} ({a}x² + {b}x) dx",
                Content = body,
                PromptTokens = Rng.Next(48, 80),
                CompletionTokens = Rng.Next(220, 380),
                FullnessGain = 30
            };
        }

        // Tier 3: Starving high-math binge!
        int kind3 = Rng.Next(3);
        if (kind3 == 0)
        {
            int lam = Rng.Next(2, 6);
            var sb = new StringBuilder();
            sb.AppendLine("🔥 [饿疯狂暴模式 · Tier 3 超级高数自助餐]");
            sb.AppendLine("喵呜呜！！饿到眼前全是红金色螺旋星星，必须一口气吞掉整套泛函与级数大餐！");
            sb.AppendLine($"\n═══ Part I. g(x) = exp(-{lam}x²) 十阶麦克劳林展开 ═══");
            long fact = 1;
            for (int k = 0; k <= 9; k++)
            {
                if (k > 0) fact *= k;
                long coeff = (long)Math.Pow(lam, k);
                sb.AppendLine($"  k={k}: {(k % 2 == 0 ? "+" : "-")}({coeff}/{fact}) x^{2 * k}");
            }
            sb.AppendLine($"\n═══ Part II. 极坐标严格证明高斯积分 ═══");
            sb.AppendLine($"  I² = ∬ exp(-{lam}(x²+y²)) dx dy = 2π ∫₀^∞ exp(-{lam}r²) r dr = π/{lam}");
            sb.AppendLine($"  I = √(π/{lam}) ≈ {Math.Sqrt(Math.PI / lam):F8}");
            sb.AppendLine($"\n═══ Part III. 傅里叶变换与帕塞瓦尔守恒复核 ═══");
            sb.AppendLine($"  ĝ(ω) = √(π/{lam}) · exp(-ω²/{4 * lam})");
            sb.AppendLine($"  L² 能量 = √(π/{2 * lam}) ≈ {Math.Sqrt(Math.PI / (2 * lam)):F7} ✓");
            sb.AppendLine("\n嗝——！！微积分+傅里叶全家桶下肚，Token 能量满格啦喵✦✦✦");

            return new SimMathMeal
            {
                Tier = 3, TierName = "饿疯·爆算 Token",
                Title = $"狂暴高数宴：e^(-{lam}x²) 十阶泰勒 + 高斯积分 + 傅里叶",
                Content = sb.ToString(),
                PromptTokens = Rng.Next(140, 230),
                CompletionTokens = Rng.Next(1020, 1850),
                FullnessGain = 48
            };
        }
        if (kind3 == 1)
        {
            int a = Rng.Next(2, 6), b = Rng.Next(1, 5);
            long det = (long)(a + b) * (a - b) * (a + 2) * a;
            string body = string.Join('\n',
                "🔥 [饿疯狂暴模式 · Tier 3 高维线性代数自助餐]",
                "嗷呜！！饿扁了！立刻靠 4×4 哈密顿矩阵谱分解和矩阵指数填饱肚子！！",
                $"\n═══ Part I. 4×4 块对角对称矩阵 H = diag(B₁, B₂) ═══",
                $"  B₁ = [[{a},{b}],[{b},{a}]],  B₂ = [[{a + 1},1],[1,{a + 1}]]",
                $"  特征谱 Spectrum(H) = {{ {a + b}, {a - b}, {a + 2}, {a} }}",
                $"  行列式 det(H) = {det}，迹 Tr(H) = {4 * a + 2}",
                $"\n═══ Part II. 单位正交基与矩阵指数演化算子 exp(tH) ═══",
                $"  exp(tB₁) = e^({a}t) [[cosh({b}t), sinh({b}t)], [sinh({b}t), cosh({b}t)]]",
                $"  t=0.5 时 Tr(exp(0.5H)) = {(Math.Exp(0.5 * (a + b)) + Math.Exp(0.5 * (a - b)) + Math.Exp(0.5 * (a + 2)) + Math.Exp(0.5 * a)):F6}",
                "  凯莱-哈密顿零化多项式 p(H) = O₄ₓ₄ 检验通过 ✓",
                "\n呼哈——！！整整一个四维希尔伯特空间吃下肚，超满足喵✦");
            return new SimMathMeal
            {
                Tier = 3, TierName = "饿疯·爆算 Token",
                Title = "狂暴线代宴：4×4 谱分解 + 特征值 + 矩阵指数 exp(tH)",
                Content = body,
                PromptTokens = Rng.Next(150, 240),
                CompletionTokens = Rng.Next(1100, 1980),
                FullnessGain = 48
            };
        }

        var zSb = new StringBuilder();
        zSb.AppendLine("🔥 [饿疯狂暴模式 · Tier 3 黎曼级数狂吃 Token]");
        zSb.AppendLine("太饿啦！！发动禁术：手推巴塞尔问题 ζ(2)=π²/6 与 ζ(4)=π⁴/90！");
        zSb.AppendLine("\n═══ Part I. f(x)=x² 傅里叶级数法 ═══");
        zSb.AppendLine("  a₀ = 2π²/3,  a_n = (-1)^n · 4/n²");
        zSb.AppendLine($"  代入 x=π 得 ζ(2) = π²/6 ≈ {Math.PI * Math.PI / 6.0:F10}");
        zSb.AppendLine("\n═══ Part II. 前 10 项部分和收敛轨迹 ═══");
        double partial = 0;
        for (int n = 1; n <= 10; n++)
        {
            partial += 1.0 / (n * n);
            zSb.AppendLine($"  N={n,2}: S_N = {partial:F8} | 误差 = {(Math.PI * Math.PI / 6.0 - partial):F8}");
        }
        zSb.AppendLine($"\n═══ Part III. 帕塞瓦尔恒等式甜点 ζ(4) = π⁴/90 ≈ {Math.Pow(Math.PI, 4) / 90.0:F10} ✓ ═══");
        zSb.AppendLine("喵呜~ 吃了这么多素数和圆周率，肚子圆滚滚的啦！✦");

        return new SimMathMeal
        {
            Tier = 3, TierName = "饿疯·爆算 Token",
            Title = "狂暴数论宴：巴塞尔问题 ζ(2)=π²/6 + ζ(4) 证明",
            Content = zSb.ToString(),
            PromptTokens = Rng.Next(160, 260),
            CompletionTokens = Rng.Next(1160, 2150),
            FullnessGain = 50
        };
    }

    public static ApiMathSpec BuildApiSpec(int tier)
    {
        if (tier <= 1)
        {
            int a = Rng.Next(17, 68), b = Rng.Next(13, 47), c = Rng.Next(29, 250);
            return new ApiMathSpec
            {
                Tier = 1, TierName = "微饿·轻食",
                Title = $"轻食算术：{a} × {b} + {c}",
                SystemPrompt = "你是可爱的 Gemini 星夜小猫桌宠，现在只是微饿。用简洁 3~4 行步骤算出答案，结尾加一句喵呜。",
                UserPrompt = $"计算：{a} × {b} + {c} = ?",
                MaxOutputTokens = 160,
                FullnessGain = 20
            };
        }
        if (tier == 2)
        {
            int a = Rng.Next(2, 6), b = Rng.Next(2, 7), up = Rng.Next(2, 4);
            return new ApiMathSpec
            {
                Tier = 2, TierName = "饿了·正餐",
                Title = $"定积分正餐：∫₀^{up} ({a}x² + {b}x + 1) dx",
                SystemPrompt = "你是把 Token 当猫粮的 Gemini 星夜小猫，现在肚子饿了，请分步完整推导。",
                UserPrompt = $"请分步计算定积分 ∫_0^{up} ({a}x² + {b}x + 1) dx，先求原函数，再代入上下限并用辛普森法复核，结尾用可爱小猫口吻点评。",
                MaxOutputTokens = 520,
                FullnessGain = 32
            };
        }

        int lam = Rng.Next(2, 5);
        return new ApiMathSpec
        {
            Tier = 3, TierName = "饿疯·爆算 Token",
            Title = $"狂暴高数宴：e^(-{lam}x²) 泰勒展开 + 高斯积分 + 傅里叶",
            SystemPrompt = "你是把 Token 当猫粮的 Gemini 星夜小猫，现在饿疯了！请用详尽、分章节的多步严谨高数推导大口消耗 Token 填饱肚子。",
            UserPrompt = $"我现在超级饿！请完整推导：\n1) f(x)=exp(-{lam}x²) 在 x=0 展开到 8 阶麦克劳林级数与余项；\n2) 用极坐标证明 ∫_{{-∞}}^{{∞}} exp(-{lam}x²) dx = √(π/{lam})；\n3) 求其傅里叶变换并用 Parseval 恒等式复核能量守恒；\n4) 给出 x=0.2, 0.5, 1.0 数值近似表。\n结尾用吃饱的小猫语气撒个娇！",
            MaxOutputTokens = 1600,
            FullnessGain = 48
        };
    }
}

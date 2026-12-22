using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ComboBox = System.Windows.Controls.ComboBox;
using WpfBrush = System.Windows.Media.Brush;
using WpfColor = System.Windows.Media.Color;
using WpfBrushes = System.Windows.Media.Brushes;

namespace GeminiCatPet;

/// <summary>
/// On-demand Settings dialog (only opens when user right-clicks pet -> 设置).
/// Keeps the desktop 100% UI-free during normal companionship.
/// </summary>
public sealed class SettingsDialog : Window
{
    private readonly TokenEngine _engine;
    private readonly ComboBox _modeBox;
    private readonly ComboBox _paceBox;
    private readonly System.Windows.Controls.TextBox _simPoolBox;
    private readonly PasswordBox _geminiKeyBox;
    private readonly System.Windows.Controls.TextBox _geminiModelBox;
    private readonly System.Windows.Controls.TextBox _geminiBaseBox;
    private readonly System.Windows.Controls.TextBox _openAiBaseBox;
    private readonly System.Windows.Controls.TextBox _openAiModelBox;
    private readonly PasswordBox _openAiKeyBox;
    private readonly System.Windows.Controls.TextBox _dailyCapBox;
    private readonly System.Windows.Controls.CheckBox _autoEatCheck;
    private readonly StackPanel _simPanel;
    private readonly StackPanel _geminiPanel;
    private readonly StackPanel _openAiPanel;
    private readonly TextBlock _statusText;

    private static SolidColorBrush Bg(byte r, byte g, byte b) => new(WpfColor.FromRgb(r, g, b));

    public SettingsDialog(TokenEngine engine)
    {
        _engine = engine;
        Title = "Gemini 桌宠 · Token 猫粮设置";
        Width = 490;
        Height = 560;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;
        Background = Bg(16, 13, 38);
        Foreground = WpfBrushes.White;
        FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");

        var root = new DockPanel { Margin = new Thickness(20) };

        // Footer buttons
        var footer = new DockPanel { Margin = new Thickness(0, 14, 0, 0) };
        DockPanel.SetDock(footer, Dock.Bottom);

        var testBtn = MakeBtn("测试连通性", Bg(46, 38, 92));
        var saveBtn = MakeBtn("保存并生效", Bg(139, 92, 246));
        var refillBtn = MakeBtn("+ 模拟池补货 50k", Bg(65, 48, 30));

        testBtn.Click += async (_, _) =>
        {
            _statusText.Text = "正在测试连接...";
            _statusText.Foreground = Bg(255, 224, 138);
            var (ok, msg) = await _engine.TestConnectionAsync(BuildDraft());
            _statusText.Text = msg;
            _statusText.Foreground = ok ? Bg(110, 231, 183) : Bg(252, 165, 165);
        };

        refillBtn.Click += (_, _) =>
        {
            _engine.RefillSimPool(50_000);
            _simPoolBox.Text = _engine.Config.SimPoolTotal.ToString();
            _statusText.Text = $"已补货 +50,000！当前模拟池容量：{_engine.Config.SimPoolTotal:N0} tok";
            _statusText.Foreground = Bg(110, 231, 183);
        };

        saveBtn.Click += (_, _) =>
        {
            var d = BuildDraft();
            var c = _engine.Config;
            c.Mode = d.Mode;
            c.Pace = d.Pace;
            c.SimPoolTotal = d.SimPoolTotal;
            c.GeminiKey = d.GeminiKey;
            c.GeminiModel = d.GeminiModel;
            c.GeminiBase = d.GeminiBase;
            c.OpenAiBase = d.OpenAiBase;
            c.OpenAiModel = d.OpenAiModel;
            c.OpenAiKey = d.OpenAiKey;
            c.DailyCap = d.DailyCap;
            c.AutoEat = d.AutoEat;
            _engine.SaveConfig();
            DialogResult = true;
            Close();
        };

        var rightBtns = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        rightBtns.Children.Add(testBtn);
        rightBtns.Children.Add(new Border { Width = 8 });
        rightBtns.Children.Add(saveBtn);
        DockPanel.SetDock(rightBtns, Dock.Right);
        footer.Children.Add(rightBtns);
        footer.Children.Add(refillBtn);
        root.Children.Add(footer);

        // Scrollable form body
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var stack = new StackPanel();
        scroll.Content = stack;
        root.Children.Add(scroll);

        var c0 = engine.Config;

        stack.Children.Add(new TextBlock
        {
            Text = "Token 猫粮来源模式",
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = Bg(216, 204, 255),
            Margin = new Thickness(0, 0, 0, 6)
        });

        _modeBox = new ComboBox { Height = 34, FontSize = 13, Margin = new Thickness(0, 0, 0, 12) };
        _modeBox.Items.Add(new ComboBoxItem { Content = "本地安全模拟池（零花费 · 流式算高数）", Tag = "sim" });
        _modeBox.Items.Add(new ComboBoxItem { Content = "Google Gemini API（真实消耗 · usageMetadata）", Tag = "gemini" });
        _modeBox.Items.Add(new ComboBoxItem { Content = "本地 Ollama / OpenAI 兼容接口", Tag = "openai" });
        _modeBox.SelectedIndex = c0.Mode == "gemini" ? 1 : c0.Mode == "openai" ? 2 : 0;
        stack.Children.Add(_modeBox);

        // Sim panel
        _simPanel = new StackPanel();
        _simPoolBox = AddTextField(_simPanel, "本地模拟猫粮总额度（Tokens）", c0.SimPoolTotal.ToString());
        stack.Children.Add(_simPanel);

        // Gemini panel
        _geminiPanel = new StackPanel();
        _geminiKeyBox = AddPasswordField(_geminiPanel, "Gemini API Key", c0.GeminiKey);
        _geminiModelBox = AddTextField(_geminiPanel, "模型名称（如 gemini-2.5-flash）", c0.GeminiModel);
        _geminiBaseBox = AddTextField(_geminiPanel, "Base URL（可选代理）", c0.GeminiBase);
        stack.Children.Add(_geminiPanel);

        // OpenAI / Ollama panel
        _openAiPanel = new StackPanel();
        _openAiBaseBox = AddTextField(_openAiPanel, "API Base URL（本地 Ollama 默认 http://localhost:11434/v1）", c0.OpenAiBase);
        _openAiModelBox = AddTextField(_openAiPanel, "模型名称（如 qwen2.5:7b / llama3.2）", c0.OpenAiModel);
        _openAiKeyBox = AddPasswordField(_openAiPanel, "API Key（本地 Ollama 可留空）", c0.OpenAiKey);
        stack.Children.Add(_openAiPanel);

        // Shared guardrails
        stack.Children.Add(new Border
        {
            Height = 1,
            Background = Bg(48, 40, 88),
            Margin = new Thickness(0, 8, 0, 12)
        });

        _dailyCapBox = AddTextField(stack, "单日最高 Token 消耗安全上限", c0.DailyCap.ToString());

        stack.Children.Add(new TextBlock
        {
            Text = "饥饿与玩耍节奏",
            FontSize = 12,
            Foreground = Bg(185, 175, 224),
            Margin = new Thickness(0, 2, 0, 5)
        });
        _paceBox = new ComboBox { Height = 32, FontSize = 12.5, Margin = new Thickness(0, 0, 0, 10) };
        _paceBox.Items.Add(new ComboBoxItem { Content = "休闲陪伴（掉饿很慢）", Tag = "chill" });
        _paceBox.Items.Add(new ComboBoxItem { Content = "标准陪伴", Tag = "normal" });
        _paceBox.Items.Add(new ComboBoxItem { Content = "演示加速（快速饿肚子爆算高数）", Tag = "turbo" });
        _paceBox.SelectedIndex = c0.Pace == "chill" ? 0 : c0.Pace == "turbo" ? 2 : 1;
        stack.Children.Add(_paceBox);

        _autoEatCheck = new System.Windows.Controls.CheckBox
        {
            Content = "饿了自动开始演算数学题消耗 Token（取消则仅手动投喂）",
            IsChecked = c0.AutoEat,
            Foreground = Bg(230, 224, 255),
            Margin = new Thickness(0, 4, 0, 10)
        };
        stack.Children.Add(_autoEatCheck);

        _statusText = new TextBlock
        {
            Text = "提示：配置仅保存在本机 %LocalAppData%\\GeminiCatPet\\config.json",
            TextWrapping = TextWrapping.Wrap,
            FontSize = 12,
            Foreground = Bg(148, 138, 194),
            Margin = new Thickness(0, 4, 0, 0)
        };
        stack.Children.Add(_statusText);

        _modeBox.SelectionChanged += (_, _) => SyncPanels();
        SyncPanels();

        Content = root;
    }

    private void SyncPanels()
    {
        var tag = (_modeBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "sim";
        _simPanel.Visibility = tag == "sim" ? Visibility.Visible : Visibility.Collapsed;
        _geminiPanel.Visibility = tag == "gemini" ? Visibility.Visible : Visibility.Collapsed;
        _openAiPanel.Visibility = tag == "openai" ? Visibility.Visible : Visibility.Collapsed;
    }

    private PetConfig BuildDraft()
    {
        var mode = (_modeBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "sim";
        var pace = (_paceBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "normal";
        return new PetConfig
        {
            Mode = mode,
            Pace = pace,
            SimPoolTotal = long.TryParse(_simPoolBox.Text, out var sp) ? Math.Max(1000, sp) : 100_000,
            GeminiKey = _geminiKeyBox.Password.Trim(),
            GeminiModel = _geminiModelBox.Text.Trim(),
            GeminiBase = _geminiBaseBox.Text.Trim(),
            OpenAiBase = _openAiBaseBox.Text.Trim(),
            OpenAiModel = _openAiModelBox.Text.Trim(),
            OpenAiKey = _openAiKeyBox.Password.Trim(),
            DailyCap = long.TryParse(_dailyCapBox.Text, out var dc) ? Math.Max(500, dc) : 30_000,
            AutoEat = _autoEatCheck.IsChecked == true
        };
    }

    private static System.Windows.Controls.TextBox AddTextField(StackPanel parent, string label, string value)
    {
        parent.Children.Add(new TextBlock
        {
            Text = label, FontSize = 12, Foreground = Bg(185, 175, 224), Margin = new Thickness(0, 2, 0, 5)
        });
        var tb = new System.Windows.Controls.TextBox
        {
            Text = value,
            Height = 32,
            Padding = new Thickness(8, 5, 8, 5),
            Background = Bg(9, 7, 24),
            Foreground = WpfBrushes.White,
            BorderBrush = Bg(74, 62, 130),
            CaretBrush = WpfBrushes.White,
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
            Margin = new Thickness(0, 0, 0, 10)
        };
        parent.Children.Add(tb);
        return tb;
    }

    private static PasswordBox AddPasswordField(StackPanel parent, string label, string value)
    {
        parent.Children.Add(new TextBlock
        {
            Text = label, FontSize = 12, Foreground = Bg(185, 175, 224), Margin = new Thickness(0, 2, 0, 5)
        });
        var pb = new PasswordBox
        {
            Password = value,
            Height = 32,
            Padding = new Thickness(8, 5, 8, 5),
            Background = Bg(9, 7, 24),
            Foreground = WpfBrushes.White,
            BorderBrush = Bg(74, 62, 130),
            CaretBrush = WpfBrushes.White,
            Margin = new Thickness(0, 0, 0, 10)
        };
        parent.Children.Add(pb);
        return pb;
    }

    private static System.Windows.Controls.Button MakeBtn(string text, WpfBrush bg) => new()
    {
        Content = text,
        Height = 34,
        Padding = new Thickness(14, 0, 14, 0),
        Background = bg,
        Foreground = WpfBrushes.White,
        BorderThickness = new Thickness(0),
        Cursor = System.Windows.Input.Cursors.Hand
    };
}

/// <summary>
/// On-demand Scratchpad & Token Quota dialog (only shown when user right-clicks pet -> 查看数学草稿纸与额度).
/// </summary>
public sealed class ScratchpadDialog : Window
{
    private readonly TokenEngine _engine;
    private readonly TextBlock _summaryText;
    private readonly TextBlock _titleText;
    private readonly System.Windows.Controls.TextBox _streamBox;
    private readonly System.Windows.Controls.ListBox _historyList;

    private static SolidColorBrush Bg(byte r, byte g, byte b) => new(WpfColor.FromRgb(r, g, b));

    public ScratchpadDialog(TokenEngine engine)
    {
        _engine = engine;
        Title = "米妮的数学草稿纸 & Token 猫粮账单";
        Width = 560;
        Height = 540;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Bg(14, 11, 34);
        Foreground = WpfBrushes.White;
        FontFamily = new System.Windows.Media.FontFamily("Microsoft YaHei UI");

        var root = new DockPanel { Margin = new Thickness(18) };

        // Top summary
        var headerBorder = new Border
        {
            Background = Bg(26, 20, 58),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14, 10, 14, 10),
            Margin = new Thickness(0, 0, 0, 12)
        };
        _summaryText = new TextBlock { FontSize = 13, Foreground = Bg(255, 224, 138), TextWrapping = TextWrapping.Wrap };
        headerBorder.Child = _summaryText;
        DockPanel.SetDock(headerBorder, Dock.Top);
        root.Children.Add(headerBorder);

        // Footer
        var footer = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
        DockPanel.SetDock(footer, Dock.Bottom);
        var resetBtn = new System.Windows.Controls.Button
        {
            Content = "重置今日计数",
            Height = 32,
            Padding = new Thickness(12, 0, 12, 0),
            Background = Bg(80, 28, 48),
            Foreground = WpfBrushes.White,
            BorderThickness = new Thickness(0)
        };
        resetBtn.Click += (_, _) => _engine.ResetToday();
        var closeBtn = new System.Windows.Controls.Button
        {
            Content = "关闭窗口（恢复桌面零 UI）",
            Height = 32,
            Padding = new Thickness(14, 0, 14, 0),
            Background = Bg(124, 92, 236),
            Foreground = WpfBrushes.White,
            BorderThickness = new Thickness(0)
        };
        closeBtn.Click += (_, _) => Close();
        DockPanel.SetDock(closeBtn, Dock.Right);
        footer.Children.Add(closeBtn);
        footer.Children.Add(resetBtn);
        root.Children.Add(footer);

        // History list at bottom
        var histWrap = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
        histWrap.Children.Add(new TextBlock
        {
            Text = "最近吃掉的数学猫粮记录",
            FontSize = 12,
            Foreground = Bg(164, 152, 214),
            Margin = new Thickness(0, 0, 0, 5)
        });
        _historyList = new System.Windows.Controls.ListBox
        {
            Height = 120,
            Background = Bg(9, 7, 22),
            Foreground = Bg(222, 214, 250),
            BorderBrush = Bg(56, 46, 106),
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
            FontSize = 11.5
        };
        histWrap.Children.Add(_historyList);
        DockPanel.SetDock(histWrap, Dock.Bottom);
        root.Children.Add(histWrap);

        // Live scratchpad center
        var center = new DockPanel();
        _titleText = new TextBlock
        {
            FontSize = 12.5,
            FontWeight = FontWeights.SemiBold,
            Foreground = Bg(216, 204, 255),
            Margin = new Thickness(0, 0, 0, 6)
        };
        DockPanel.SetDock(_titleText, Dock.Top);
        center.Children.Add(_titleText);

        _streamBox = new System.Windows.Controls.TextBox
        {
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = Bg(8, 6, 20),
            Foreground = Bg(228, 222, 252),
            BorderBrush = Bg(64, 54, 120),
            Padding = new Thickness(10),
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
            FontSize = 12
        };
        center.Children.Add(_streamBox);
        root.Children.Add(center);

        Content = root;

        _engine.StatsChanged += OnStatsChanged;
        _engine.MealProgress += OnMealProgress;
        Closed += (_, _) =>
        {
            _engine.StatsChanged -= OnStatsChanged;
            _engine.MealProgress -= OnMealProgress;
        };

        RefreshView();
    }

    private void OnStatsChanged() => Dispatcher.InvokeAsync(RefreshView);

    private void OnMealProgress(int tier, string title, string text, long curTok)
    {
        Dispatcher.InvokeAsync(() =>
        {
            _titleText.Text = $"{title}  (+{curTok:N0} tok)";
            _streamBox.Text = text;
            _streamBox.ScrollToEnd();
        });
    }

    private void RefreshView()
    {
        long limit = _engine.Config.Mode == "sim" ? _engine.Config.SimPoolTotal : _engine.Config.DailyCap;
        long used = _engine.Config.Mode == "sim" ? _engine.Ledger.SimConsumed : _engine.Ledger.DailyTokens;
        double pct = limit > 0 ? Math.Min(100.0, used * 100.0 / limit) : 0;

        _summaryText.Text =
            $"模式：{_engine.GetModeLabel()}   |   本次已吃：{_engine.SessionTokens:N0} tok（{_engine.SessionMeals} 题）\n" +
            $"今日累计：{_engine.Ledger.DailyTokens:N0} / {_engine.Config.DailyCap:N0} tok   |   当前池进度：{pct:F1}%   |   吃速：{_engine.GetBurnRatePerMin():N0} tok/m";

        _titleText.Text = $"{_engine.LatestTitle}" + (_engine.LatestMealTokens > 0 ? $"  ({_engine.LatestMealTokens:N0} tok)" : "");
        _streamBox.Text = _engine.LatestStreamText;

        _historyList.Items.Clear();
        if (_engine.Ledger.Meals.Count == 0)
        {
            _historyList.Items.Add("（还没有吃过数学猫粮呢～）");
        }
        else
        {
            foreach (var m in _engine.Ledger.Meals)
            {
                _historyList.Items.Add($"[{m.Time}] [{m.TierName}] +{m.TotalTokens:N0} tok  ·  {m.Title}");
            }
        }
    }
}

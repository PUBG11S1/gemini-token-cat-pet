using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WinForms = System.Windows.Forms;
using MenuItem = System.Windows.Controls.MenuItem;
using ContextMenu = System.Windows.Controls.ContextMenu;
using WpfBrushes = System.Windows.Media.Brushes;
using WpfColor = System.Windows.Media.Color;
using WpfPoint = System.Windows.Point;

namespace GeminiCatPet;

public partial class PetWindow : Window
{
    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X; public int Y; }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint lpPoint);

    private readonly TokenEngine _tokenEngine = new();
    private readonly SoundSynth _sound = new();
    private readonly Dictionary<PetState, BitmapImage> _stickers = new();
    private readonly Random _rng = new();
    private readonly List<ParticleItem> _particles = new();

    private readonly DispatcherTimer _frameTimer;
    private readonly DispatcherTimer _bubbleHideTimer;
    private WinForms.NotifyIcon? _trayIcon;
    private ScratchpadDialog? _scratchpadDialog;

    // Pet Vitals (0 - 100)
    private double _fullness = 78;
    private double _mood = 84;
    private double _energy = 86;
    private int _petCount;
    private PetState _state = PetState.Idle;

    // Desktop Roaming Physics
    private double _targetLeft;
    private double _targetTop;
    private bool _isDragging;
    private bool _dragMoved;
    private WpfPoint _dragStartScreen;
    private double _dragOriginLeft;
    private double _dragOriginTop;
    private WpfPoint? _lastHoverPos;
    private double _strokeAccum;

    // Timers / Milestones
    private DateTime _lastFrame = DateTime.UtcNow;
    private double _animTime;
    private double _petPopTimer;
    private DateTime _pettingUntil = DateTime.MinValue;
    private DateTime _nuzzleUntil = DateTime.MinValue;
    private DateTime _happyUntil = DateTime.MinValue;
    private DateTime _sleepUntil = DateTime.MinValue;
    private DateTime _nextWanderAt;
    private DateTime _nextNuzzleAt;
    private DateTime _nextTiredMeowAt = DateTime.MinValue;
    private DateTime _nextAutoEatAt;

    private static readonly Dictionary<PetState, (string File, string Label)> StateMeta = new()
    {
        [PetState.Idle]         = ("idle.png", "乖巧待机"),
        [PetState.Happy]        = ("happy.png", "开心撒欢"),
        [PetState.Petted]       = ("petted.png", "被撸享受"),
        [PetState.Nuzzle]       = ("nuzzle.png", "蹭蹭撒娇"),
        [PetState.TiredMeow]    = ("tired_meow.png", "玩累求撸"),
        [PetState.Hungry]       = ("hungry.png", "饿了找粮"),
        [PetState.StarvingMath] = ("starving_math.png", "狂暴算高数"),
        [PetState.FullSleepy]   = ("full_sleepy.png", "吃饱打盹")
    };

    private static readonly string[] PetLines =
    [
        "呼噜呼噜~ 好舒服呀主人，再摸摸嘛♡",
        "喵呜 >w< 飞机耳藏不住啦，主人手心暖暖的~",
        "贴贴！心情超棒，决定乖乖省着点吃 Token ♪",
        "呼噜噜~ 精力瞬间充满啦，最喜欢主人了♡"
    ];

    private static readonly string[] NuzzleLines =
    [
        "蹭蹭鼠标~ 主人别光顾着忙啦，看看人家嘛♡",
        "贴脸蹭蹭！忙累了就摸摸小猫吧~",
        "咕噜咕噜蹭过来~ 没事的时候就想黏在你旁边撒娇！",
        "蹭蹭你~ 今天也要元气满满哦✦"
    ];

    private static readonly string[] TiredLines =
    [
        "喵~ 玩累啦…耳朵都垂下来了，主人快来撸撸我充充电嘛！",
        "喵呜~ 跑来跑去没力气了，要主人摸头才能回血哦…",
        "咪~ 提醒一下！桌面上有一只玩累的小猫在等你撸！"
    ];

    private sealed class ParticleItem
    {
        public required TextBlock Visual { get; init; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Vx { get; init; }
        public double Vy { get; init; }
        public double Age { get; set; }
        public double Life { get; init; }
    }

    public PetWindow()
    {
        InitializeComponent();

        _sound.Enabled = _tokenEngine.Config.SoundEnabled;
        Topmost = _tokenEngine.Config.Topmost;
        ApplyPetSize(_tokenEngine.Config.PetSize);

        LoadStickers();
        PlaceInitialPosition();
        WireTokenEvents();
        SetupTrayIcon();

        var now = DateTime.UtcNow;
        _nextWanderAt = now.AddSeconds(3.5);
        _nextNuzzleAt = now.AddSeconds(14);
        _nextAutoEatAt = now.AddSeconds(4);

        _bubbleHideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4.2) };
        _bubbleHideTimer.Tick += (_, _) =>
        {
            _bubbleHideTimer.Stop();
            BubbleBorder.Visibility = Visibility.Collapsed;
        };

        _frameTimer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16) // ~60fps smooth desktop animation
        };
        _frameTimer.Tick += OnFrameTick;
        _frameTimer.Start();

        Loaded += (_, _) =>
        {
            SetState(PetState.Idle);
            ShowBubble("喵呜~ 我来你桌面上陪你啦！滑过我就能撸猫，右键我看 Token 额度与设置✦", 5.5);
        };

        Closing += (_, _) =>
        {
            _frameTimer.Stop();
            _tokenEngine.AbortCurrentMeal("");
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            _scratchpadDialog?.Close();
        };
    }

    private void LoadStickers()
    {
        var baseDir = Path.Combine(AppContext.BaseDirectory, "Assets", "Stickers");
        foreach (var (state, meta) in StateMeta)
        {
            var path = Path.Combine(baseDir, meta.File);
            if (!File.Exists(path)) continue;
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();
            _stickers[state] = bmp;
        }
    }

    private void PlaceInitialPosition()
    {
        var wa = SystemParameters.WorkArea;
        Left = wa.Right - Width - 42;
        Top = wa.Bottom - Height - 18;
        _targetLeft = Left;
        _targetTop = Top;
    }

    private void ApplyPetSize(int px)
    {
        px = Math.Clamp(px, 130, 260);
        _tokenEngine.Config.PetSize = px;
        PetImage.Width = px;
        PetImage.Height = px;
        Width = Math.Max(310, px + 115);
        Height = Math.Max(300, px + 125);
    }

    private void WireTokenEvents()
    {
        _tokenEngine.MealStarted += (tier, _, _) => Dispatcher.InvokeAsync(() =>
        {
            if (tier >= 2)
            {
                SetState(PetState.StarvingMath);
                ShowBubble("饿疯啦！！戴上金丝眼镜，全息数学板狂算高数大口炫 Token ！！✦", 4.6, isMath: true);
            }
            else
            {
                SetState(PetState.Hungry);
                ShowBubble("肚子有点小饿~ 偷偷算道简单算术题垫垫肚子喵✦", 3.6, isMath: true);
            }
        });

        _tokenEngine.MealProgress += (tier, _, _, _) => Dispatcher.InvokeAsync(() =>
        {
            _sound.PlayMathTick(tier);
            if (_rng.NextDouble() < (tier >= 3 ? 0.36 : 0.16))
            {
                string[] glyphs = tier >= 3
                    ? ["∫", "∑", "π", "∞", "∇", "√", "λ", "∂"]
                    : ["+", "×", "=", "x"];
                SpawnParticle(glyphs[_rng.Next(glyphs.Length)], WpfColor.FromRgb(255, 214, 102), 16);
            }
        });

        _tokenEngine.MealFinished += (rec, gain) => Dispatcher.InvokeAsync(() =>
        {
            _fullness = Math.Clamp(_fullness + gain, 0, 100);
            _mood = Math.Clamp(_mood + 10, 0, 100);
            _sound.PlaySparkle();
            SpawnParticle($"+{rec.TotalTokens:N0} tok ✦", WpfColor.FromRgb(255, 224, 128), 13.5);
            for (int i = 0; i < 3; i++) SpawnParticle("✦", WpfColor.FromRgb(255, 200, 87), 16);

            if (_fullness >= 78)
            {
                _sleepUntil = DateTime.UtcNow.AddSeconds(9.5);
                SetState(PetState.FullSleepy);
                ShowBubble($"嗝~ 吃掉 {rec.TotalTokens:N0} Token，肚子圆滚滚啦，停嘴打盹零消耗 zZz", 5.0);
            }
            else
            {
                _happyUntil = DateTime.UtcNow.AddSeconds(4.2);
                SetState(PetState.Happy);
                ShowBubble($"嚼嚼嚼！吃了 {rec.TotalTokens:N0} Token 猫粮，好香喵✦", 4.0);
            }
            _nextAutoEatAt = DateTime.UtcNow.AddSeconds(_tokenEngine.Config.Pace == "turbo" ? 3.5 : 8.0);
            UpdateTrayTooltip();
        });

        _tokenEngine.MealAborted += reason => Dispatcher.InvokeAsync(() =>
        {
            SetState(PetState.Idle);
            if (!string.IsNullOrEmpty(reason)) ShowBubble(reason, 3.2);
        });

        _tokenEngine.MealError += msg => Dispatcher.InvokeAsync(() =>
        {
            SetState(PetState.Hungry);
            ShowBubble(msg, 5.5);
        });

        _tokenEngine.EatBlocked += msg => Dispatcher.InvokeAsync(() =>
        {
            ShowBubble(msg, 4.2);
        });

        _tokenEngine.StatsChanged += () => Dispatcher.InvokeAsync(UpdateTrayTooltip);
    }

    // ==================== 60fps Autonomous Behavior & Physics ====================

    private void OnFrameTick(object? sender, EventArgs e)
    {
        var now = DateTime.UtcNow;
        double dt = Math.Min(0.06, (now - _lastFrame).TotalSeconds);
        _lastFrame = now;
        _animTime += dt;

        double paceMult = _tokenEngine.Config.Pace switch
        {
            "chill" => 0.45,
            "turbo" => 3.5,
            _ => 1.0
        };

        // 1. Vitals decay
        if (!_tokenEngine.IsEating)
            _fullness = Math.Clamp(_fullness - 0.52 * paceMult * dt, 0, 100);

        if (_state is PetState.Happy or PetState.Nuzzle or PetState.Idle)
            _energy = Math.Clamp(_energy - 0.58 * paceMult * dt, 0, 100);
        else if (_state == PetState.FullSleepy)
            _energy = Math.Clamp(_energy + 1.25 * dt, 0, 100);

        if (_fullness < 30 || _energy < 28)
            _mood = Math.Clamp(_mood - 0.48 * paceMult * dt, 10, 100);
        else if (_fullness >= 70)
            _mood = Math.Clamp(_mood + 0.14 * dt, 0, 100);

        // 2. Hunger-driven auto Token eating (Zero math when fullness >= 72!)
        if (_tokenEngine.Config.AutoEat && !_tokenEngine.Config.Frozen && !_tokenEngine.IsEating
            && now >= _nextAutoEatAt && now > _pettingUntil)
        {
            if (_fullness < 34)
            {
                _nextAutoEatAt = now.AddSeconds(_tokenEngine.Config.Pace == "turbo" ? 3.5 : 8.0);
                _ = _tokenEngine.EatMathMealAsync(3);
            }
            else if (_fullness < 50)
            {
                _nextAutoEatAt = now.AddSeconds(_tokenEngine.Config.Pace == "turbo" ? 4.5 : 10.0);
                _ = _tokenEngine.EatMathMealAsync(2);
            }
            else if (_fullness < 68)
            {
                _nextAutoEatAt = now.AddSeconds(_tokenEngine.Config.Pace == "turbo" ? 5.5 : 12.5);
                _ = _tokenEngine.EatMathMealAsync(1);
            }
        }

        // 3. Autonomous nuzzle toward real desktop cursor!
        if (!_isDragging && !_tokenEngine.IsEating && now >= _nextNuzzleAt
            && _fullness >= 58 && _energy >= 38 && now > _pettingUntil)
        {
            _nextNuzzleAt = now.AddSeconds((_tokenEngine.Config.Pace == "turbo" ? 12 : 24) + _rng.Next(8));
            TriggerNuzzle();
        }

        // 4. Tired meow reminder
        if (!_tokenEngine.IsEating && _energy < 34 && now > _pettingUntil && now >= _nextTiredMeowAt)
        {
            _nextTiredMeowAt = now.AddSeconds(_tokenEngine.Config.Pace == "turbo" ? 8 : 15);
            _sound.PlayMeow("sleepy");
            ShowBubble(TiredLines[_rng.Next(TiredLines.Length)], 4.8);
            SpawnParticle("♪", WpfColor.FromRgb(125, 211, 252), 18);
        }

        // 5. State machine resolution
        PetState next = _state;
        if (_tokenEngine.IsEating)
            next = _fullness < 45 ? PetState.StarvingMath : PetState.Hungry;
        else if (now < _pettingUntil)
            next = PetState.Petted;
        else if (_fullness < 36)
            next = PetState.StarvingMath;
        else if (_fullness < 68)
            next = PetState.Hungry;
        else if (_energy < 34)
            next = PetState.TiredMeow;
        else if (now < _nuzzleUntil)
            next = PetState.Nuzzle;
        else if (now < _sleepUntil)
            next = PetState.FullSleepy;
        else if (now < _happyUntil || (_fullness >= 82 && _mood >= 88))
            next = PetState.Happy;
        else
            next = PetState.Idle;

        if (next != _state) SetState(next);

        // 6. Desktop roaming movement
        if (!_isDragging)
        {
            if (now >= _nextWanderAt && _state is PetState.Idle or PetState.Happy or PetState.Hungry)
            {
                PickDesktopWanderTarget();
                _nextWanderAt = now.AddSeconds(5.5 + _rng.NextDouble() * 6.5);
            }

            double speed = _state == PetState.Nuzzle ? 3.6 : _state == PetState.StarvingMath ? 2.0 : 1.35;
            double dx = _targetLeft - Left;
            double dy = _targetTop - Top;
            if (Math.Abs(dx) > 1.0 || Math.Abs(dy) > 1.0)
            {
                Left += dx * Math.Min(1.0, speed * dt);
                Top += dy * Math.Min(1.0, speed * dt);
            }
        }

        // 7. Procedural sprite bounce / breathe / nuzzle / frenzy transforms
        UpdateSpriteTransform(dt);

        // 8. Update floating particles
        UpdateParticles(dt);
    }

    private void UpdateSpriteTransform(double dt)
    {
        if (_petPopTimer > 0) _petPopTimer = Math.Max(0, _petPopTimer - dt);
        double popBoost = _petPopTimer > 0 ? Math.Sin((_petPopTimer / 0.18) * Math.PI) : 0;

        double sx = 1.0, sy = 1.0, rot = 0.0, tx = 0.0, ty = 0.0;
        double t = _animTime;

        if (_isDragging)
        {
            sx = 1.04; sy = 0.96; rot = -4.0;
        }
        else
        {
            switch (_state)
            {
                case PetState.Idle:
                    ty = -3.5 * Math.Sin(t * 2.1);
                    sx = 1.0 + 0.014 * Math.Sin(t * 2.1);
                    sy = 1.0 - 0.014 * Math.Sin(t * 2.1);
                    break;
                case PetState.Happy:
                    double hop = Math.Abs(Math.Sin(t * 5.2));
                    ty = -14.0 * hop;
                    rot = 3.2 * Math.Sin(t * 5.2);
                    sx = 1.0 - 0.04 * hop;
                    sy = 1.0 + 0.05 * hop;
                    break;
                case PetState.Petted:
                    sx = 1.05 + 0.04 * Math.Sin(t * 11.0);
                    sy = 0.94 - 0.03 * Math.Sin(t * 11.0);
                    rot = 2.0 * Math.Sin(t * 9.0);
                    break;
                case PetState.Nuzzle:
                    tx = 7.5 * Math.Sin(t * 7.0);
                    rot = 4.8 * Math.Sin(t * 7.0);
                    sx = 1.03; sy = 0.97;
                    break;
                case PetState.TiredMeow:
                    ty = 3.0 + 2.5 * Math.Sin(t * 2.4);
                    rot = 2.8 * Math.Sin(t * 2.4);
                    sy = 0.97;
                    break;
                case PetState.Hungry:
                    ty = -4.0 * Math.Abs(Math.Sin(t * 4.0));
                    rot = 2.2 * Math.Sin(t * 4.0);
                    break;
                case PetState.StarvingMath:
                    tx = 3.0 * Math.Sin(t * 26.0);
                    ty = -4.0 + 3.0 * Math.Cos(t * 21.0);
                    rot = 3.0 * Math.Sin(t * 19.0);
                    sx = 1.03 + 0.03 * Math.Sin(t * 15.0);
                    sy = 1.0 - 0.02 * Math.Sin(t * 15.0);
                    break;
                case PetState.FullSleepy:
                    ty = -5.5 * Math.Sin(t * 1.5);
                    sx = 1.018 * (1.0 + 0.01 * Math.Sin(t * 1.5));
                    sy = 0.985;
                    break;
            }
        }

        SpriteScale.ScaleX = sx + 0.11 * popBoost;
        SpriteScale.ScaleY = sy - 0.09 * popBoost;
        SpriteRotate.Angle = rot;
        SpriteTranslate.X = tx;
        SpriteTranslate.Y = ty;
    }

    private void PickDesktopWanderTarget()
    {
        var wa = SystemParameters.WorkArea;
        double minX = wa.Left + 24;
        double maxX = Math.Max(minX, wa.Right - Width - 24);
        double minY = wa.Top + 40;
        double maxY = Math.Max(minY, wa.Bottom - Height - 12);

        // Favor cozy lower-half desktop roaming like a classic desktop pet!
        _targetLeft = minX + _rng.NextDouble() * (maxX - minX);
        _targetTop = minY + (0.45 + 0.55 * _rng.NextDouble()) * (maxY - minY);
    }

    private WpfPoint GetDesktopCursorDip()
    {
        GetCursorPos(out var pt);
        var src = PresentationSource.FromVisual(this);
        if (src?.CompositionTarget != null)
        {
            var m = src.CompositionTarget.TransformFromDevice;
            return m.Transform(new WpfPoint(pt.X, pt.Y));
        }
        return new WpfPoint(pt.X, pt.Y);
    }

    private void SetState(PetState newState)
    {
        _state = newState;
        if (_stickers.TryGetValue(newState, out var bmp))
        {
            PetImage.Source = bmp;
        }
    }

    private void ShowBubble(string text, double seconds = 3.8, bool isMath = false)
    {
        if (!_tokenEngine.Config.BubbleEnabled) return;

        BubbleText.Text = text;
        if (isMath)
        {
            BubbleBorder.Background = new SolidColorBrush(WpfColor.FromArgb(238, 34, 22, 74));
            BubbleBorder.BorderBrush = new SolidColorBrush(WpfColor.FromRgb(255, 200, 87));
            BubbleText.Foreground = new SolidColorBrush(WpfColor.FromRgb(255, 236, 179));
        }
        else
        {
            BubbleBorder.Background = new SolidColorBrush(WpfColor.FromArgb(242, 255, 250, 255));
            BubbleBorder.BorderBrush = new SolidColorBrush(WpfColor.FromRgb(184, 164, 255));
            BubbleText.Foreground = new SolidColorBrush(WpfColor.FromRgb(36, 22, 74));
        }

        BubbleBorder.Visibility = Visibility.Visible;
        _bubbleHideTimer.Stop();
        _bubbleHideTimer.Interval = TimeSpan.FromSeconds(seconds);
        _bubbleHideTimer.Start();
    }

    private void SpawnParticle(string text, WpfColor color, double fontSize = 18)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(color),
            IsHitTestVisible = false
        };
        double startX = Width * 0.5 + (_rng.NextDouble() - 0.5) * 110;
        double startY = Height - PetImage.Height * 0.72 + (_rng.NextDouble() - 0.5) * 36;
        Canvas.SetLeft(tb, startX);
        Canvas.SetTop(tb, startY);
        ParticleCanvas.Children.Add(tb);

        _particles.Add(new ParticleItem
        {
            Visual = tb,
            X = startX,
            Y = startY,
            Vx = (_rng.NextDouble() - 0.5) * 34,
            Vy = -58 - _rng.NextDouble() * 38,
            Age = 0,
            Life = 1.05
        });
    }

    private void UpdateParticles(double dt)
    {
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            p.Age += dt;
            if (p.Age >= p.Life)
            {
                ParticleCanvas.Children.Remove(p.Visual);
                _particles.RemoveAt(i);
                continue;
            }
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            double ratio = p.Age / p.Life;
            p.Visual.Opacity = ratio < 0.2 ? ratio / 0.2 : 1.0 - (ratio - 0.2) / 0.8;
            Canvas.SetLeft(p.Visual, p.X);
            Canvas.SetTop(p.Visual, p.Y);
        }
    }

    // ==================== Petting, Nuzzling, Feeding & Dragging ====================

    private void PetStroke(double strength, bool burst)
    {
        _strokeAccum += strength;
        if (!burst && _strokeAccum < 18) return;
        _strokeAccum = 0;

        bool wasTired = _energy < 38 || _state == PetState.TiredMeow;
        _petCount++;
        _mood = Math.Clamp(_mood + (burst ? 9 : 4.5), 0, 100);
        _energy = Math.Clamp(_energy + (burst ? 16 : 7.5), 0, 100);
        _pettingUntil = DateTime.UtcNow.AddSeconds(burst ? 2.5 : 1.8);
        _sleepUntil = DateTime.MinValue;
        _petPopTimer = 0.18;

        if (!_tokenEngine.IsEating) SetState(PetState.Petted);
        _sound.PlayPurr();
        if (burst || _rng.NextDouble() < 0.3) _sound.PlayMeow("excited");

        int hearts = burst ? 4 : 2;
        for (int i = 0; i < hearts; i++)
            SpawnParticle(_rng.NextDouble() < 0.7 ? "♥" : "♡", WpfColor.FromRgb(255, 77, 141), 19);

        if (wasTired && _energy >= 50)
            ShowBubble("呼噜噜~ 被主人撸完元气恢复啦！又能陪你玩了♡", 3.8);
        else if (burst || _rng.NextDouble() < 0.28)
            ShowBubble(PetLines[_rng.Next(PetLines.Length)], 3.4);

        UpdateTrayTooltip();
    }

    private void TriggerNuzzle()
    {
        if (_tokenEngine.IsEating)
        {
            ShowBubble("嘴里还在嚼数学题呢，吃完马上过来蹭你喵！", 2.8);
            return;
        }
        var wa = SystemParameters.WorkArea;
        var cursor = GetDesktopCursorDip();
        double offsetX = cursor.X > wa.Left + wa.Width * 0.5 ? -Width * 0.78 : -Width * 0.22;
        _targetLeft = Math.Clamp(cursor.X + offsetX, wa.Left + 10, wa.Right - Width - 10);
        _targetTop = Math.Clamp(cursor.Y - Height * 0.6, wa.Top + 10, wa.Bottom - Height - 10);

        _nuzzleUntil = DateTime.UtcNow.AddSeconds(5.4);
        _mood = Math.Clamp(_mood + 6, 0, 100);
        SetState(PetState.Nuzzle);
        _sound.PlayMeow("soft");
        ShowBubble(NuzzleLines[_rng.Next(NuzzleLines.Length)], 4.2);
        for (int i = 0; i < 3; i++) SpawnParticle("♥", WpfColor.FromRgb(255, 118, 178), 18);
    }

    private void TriggerFeed(int? forcedTier = null)
    {
        if (_tokenEngine.IsEating)
        {
            ShowBubble("还在嚼上一道数学题呢，马上吃完喵！", 2.5);
            return;
        }
        int tier = forcedTier ?? (_fullness < 36 ? 3 : _fullness < 68 ? 2 : 1);
        _ = _tokenEngine.EatMathMealAsync(tier);
    }

    private void PetImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _isDragging = true;
        _dragMoved = false;
        _dragStartScreen = GetDesktopCursorDip();
        _dragOriginLeft = Left;
        _dragOriginTop = Top;
        PetImage.CaptureMouse();
    }

    private void PetImage_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (_isDragging)
        {
            var cur = GetDesktopCursorDip();
            double dx = cur.X - _dragStartScreen.X;
            double dy = cur.Y - _dragStartScreen.Y;
            if (!_dragMoved && Math.Sqrt(dx * dx + dy * dy) > 7)
            {
                _dragMoved = true;
                _nuzzleUntil = DateTime.MinValue;
            }
            if (_dragMoved)
            {
                Left = _dragOriginLeft + dx;
                Top = _dragOriginTop + dy;
                _targetLeft = Left;
                _targetTop = Top;
            }
            return;
        }

        // Gentle hover stroking pets the cat directly on desktop!
        var pos = e.GetPosition(PetImage);
        if (_lastHoverPos.HasValue)
        {
            double dist = (pos - _lastHoverPos.Value).Length;
            if (dist > 2 && dist < 85)
            {
                PetStroke(dist * 0.28, false);
            }
        }
        _lastHoverPos = pos;
    }

    private void PetImage_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging) return;
        _isDragging = false;
        PetImage.ReleaseMouseCapture();

        if (!_dragMoved)
        {
            PetStroke(24, true);
        }
        else
        {
            _nextWanderAt = DateTime.UtcNow.AddSeconds(4);
        }
    }

    private void PetImage_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _lastHoverPos = null;
    }

    private void PetImage_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        OpenContextMenu();
    }

    // ==================== Right-Click Menu & System Tray ====================

    private void OpenContextMenu()
    {
        var menu = new ContextMenu();

        // Status summary header (read-only)
        var statusHeader = new MenuItem
        {
            Header = $"✦ 饱食 {(int)Math.Round(_fullness)}% · 心情 {(int)Math.Round(_mood)}% · 精力 {(int)Math.Round(_energy)}%",
            IsEnabled = false
        };
        var tokenHeader = new MenuItem
        {
            Header = $"🥣 今日已吃 {_tokenEngine.Ledger.DailyTokens:N0} tok · {_tokenEngine.GetModeLabel()}",
            IsEnabled = false
        };
        menu.Items.Add(statusHeader);
        menu.Items.Add(tokenHeader);
        menu.Items.Add(new Separator());

        menu.Items.Add(MakeMenuItem("🫶 摸摸头（撸猫）", () => PetStroke(24, true)));
        menu.Items.Add(MakeMenuItem("✦ 喂一口 Token 数学猫粮", () => TriggerFeed()));
        menu.Items.Add(MakeMenuItem("🐾 叫来蹭蹭撒娇", TriggerNuzzle));

        // Demo states submenu
        var demoSub = new MenuItem { Header = "🎭 预览/触发表情状态" };
        demoSub.Items.Add(MakeMenuItem("乖巧待机", () => DemoState(PetState.Idle)));
        demoSub.Items.Add(MakeMenuItem("开心撒欢", () => DemoState(PetState.Happy)));
        demoSub.Items.Add(MakeMenuItem("被撸摸头杀", () => PetStroke(24, true)));
        demoSub.Items.Add(MakeMenuItem("蹭蹭撒娇", TriggerNuzzle));
        demoSub.Items.Add(MakeMenuItem("玩累喵喵求撸", () => DemoState(PetState.TiredMeow)));
        demoSub.Items.Add(MakeMenuItem("有点饿（算轻食算术）", () => DemoState(PetState.Hungry)));
        demoSub.Items.Add(MakeMenuItem("饿疯了（狂暴算高数烧 Token！）", () => DemoState(PetState.StarvingMath)));
        demoSub.Items.Add(MakeMenuItem("吃饱打盹（零消耗）", () => DemoState(PetState.FullSleepy)));
        menu.Items.Add(demoSub);

        menu.Items.Add(new Separator());
        menu.Items.Add(MakeMenuItem("📝 查看数学草稿纸 & Token 账单...", OpenScratchpad));
        menu.Items.Add(MakeMenuItem("⚙ Token 来源与安全设置...", OpenSettings));

        // Checkable toggles
        var freezeItem = new MenuItem
        {
            Header = "🔒 停嘴锁（禁止消耗 Token）",
            IsCheckable = true,
            IsChecked = _tokenEngine.Config.Frozen
        };
        freezeItem.Click += (_, _) => _tokenEngine.SetFrozen(freezeItem.IsChecked);
        menu.Items.Add(freezeItem);

        var soundItem = new MenuItem
        {
            Header = "🔊 喵叫与呼噜音效",
            IsCheckable = true,
            IsChecked = _sound.Enabled
        };
        soundItem.Click += (_, _) =>
        {
            _sound.Enabled = soundItem.IsChecked;
            _tokenEngine.Config.SoundEnabled = _sound.Enabled;
            _tokenEngine.SaveConfig();
        };
        menu.Items.Add(soundItem);

        var bubbleItem = new MenuItem
        {
            Header = "💬 显示临时气泡台词",
            IsCheckable = true,
            IsChecked = _tokenEngine.Config.BubbleEnabled
        };
        bubbleItem.Click += (_, _) =>
        {
            _tokenEngine.Config.BubbleEnabled = bubbleItem.IsChecked;
            if (!bubbleItem.IsChecked) BubbleBorder.Visibility = Visibility.Collapsed;
            _tokenEngine.SaveConfig();
        };
        menu.Items.Add(bubbleItem);

        var topItem = new MenuItem
        {
            Header = "📌 始终置顶在所有窗口上方",
            IsCheckable = true,
            IsChecked = Topmost
        };
        topItem.Click += (_, _) =>
        {
            Topmost = topItem.IsChecked;
            _tokenEngine.Config.Topmost = Topmost;
            _tokenEngine.SaveConfig();
        };
        menu.Items.Add(topItem);

        var sizeSub = new MenuItem { Header = "📏 小猫尺寸" };
        sizeSub.Items.Add(MakeMenuItem("小巧（150px）", () => { ApplyPetSize(150); _tokenEngine.SaveConfig(); }));
        sizeSub.Items.Add(MakeMenuItem("标准（196px）", () => { ApplyPetSize(196); _tokenEngine.SaveConfig(); }));
        sizeSub.Items.Add(MakeMenuItem("大号（240px）", () => { ApplyPetSize(240); _tokenEngine.SaveConfig(); }));
        menu.Items.Add(sizeSub);

        menu.Items.Add(new Separator());
        menu.Items.Add(MakeMenuItem("❌ 退出桌宠", () => Close()));

        menu.PlacementTarget = PetImage;
        menu.IsOpen = true;
    }

    private static MenuItem MakeMenuItem(string header, Action onClick)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => onClick();
        return item;
    }

    private void DemoState(PetState s)
    {
        switch (s)
        {
            case PetState.Happy:
                _fullness = Math.Max(_fullness, 80);
                _mood = 94;
                _happyUntil = DateTime.UtcNow.AddSeconds(5);
                SetState(PetState.Happy);
                _sound.PlaySparkle();
                ShowBubble("双龙星猫欢呼！折纸千纸鹤起飞，饱饱开心绝不乱烧 Token ✦", 3.8);
                break;
            case PetState.TiredMeow:
                _energy = 24;
                _pettingUntil = DateTime.MinValue;
                _nuzzleUntil = DateTime.MinValue;
                _happyUntil = DateTime.MinValue;
                SetState(PetState.TiredMeow);
                _sound.PlayMeow("sleepy");
                ShowBubble(TiredLines[_rng.Next(TiredLines.Length)], 4.8);
                break;
            case PetState.Hungry:
                _fullness = 54;
                _sleepUntil = DateTime.MinValue;
                TriggerFeed(1);
                break;
            case PetState.StarvingMath:
                _fullness = 20;
                _sleepUntil = DateTime.MinValue;
                TriggerFeed(3);
                break;
            case PetState.FullSleepy:
                _tokenEngine.AbortCurrentMeal("");
                _fullness = 96;
                _mood = 92;
                _sleepUntil = DateTime.UtcNow.AddSeconds(10);
                SetState(PetState.FullSleepy);
                ShowBubble("吃饱饱抱紧星星枕头打盹~ 零 Token 消耗 zZz", 4.2);
                break;
            default:
                _fullness = Math.Max(_fullness, 78);
                _energy = Math.Max(_energy, 76);
                _pettingUntil = DateTime.MinValue;
                _nuzzleUntil = DateTime.MinValue;
                _happyUntil = DateTime.MinValue;
                _sleepUntil = DateTime.MinValue;
                SetState(PetState.Idle);
                break;
        }
    }

    private void OpenSettings()
    {
        var dlg = new SettingsDialog(_tokenEngine);
        if (dlg.ShowDialog() == true)
        {
            ShowBubble($"猫粮设置已保存（{_tokenEngine.GetModeLabel()}）✦", 3.2);
            UpdateTrayTooltip();
        }
    }

    private void OpenScratchpad()
    {
        if (_scratchpadDialog == null || !_scratchpadDialog.IsLoaded)
        {
            _scratchpadDialog = new ScratchpadDialog(_tokenEngine);
            _scratchpadDialog.Closed += (_, _) => _scratchpadDialog = null;
            _scratchpadDialog.Show();
        }
        else
        {
            _scratchpadDialog.Activate();
        }
    }

    private void SetupTrayIcon()
    {
        try
        {
            Icon trayBmpIcon;
            var idlePath = Path.Combine(AppContext.BaseDirectory, "Assets", "Stickers", "idle.png");
            if (File.Exists(idlePath))
            {
                using var bmp = new Bitmap(idlePath);
                using var resized = new Bitmap(bmp, new System.Drawing.Size(32, 32));
                var hIcon = resized.GetHicon();
                trayBmpIcon = System.Drawing.Icon.FromHandle(hIcon);
            }
            else
            {
                trayBmpIcon = SystemIcons.Application;
            }

            var cms = new WinForms.ContextMenuStrip();
            cms.Items.Add("🫶 摸摸头", null, (_, _) => Dispatcher.Invoke(() => PetStroke(24, true)));
            cms.Items.Add("✦ 喂一口 Token", null, (_, _) => Dispatcher.Invoke(() => TriggerFeed()));
            cms.Items.Add("🐾 叫来蹭蹭", null, (_, _) => Dispatcher.Invoke(TriggerNuzzle));
            cms.Items.Add(new WinForms.ToolStripSeparator());
            cms.Items.Add("📝 数学草稿纸 & 额度...", null, (_, _) => Dispatcher.Invoke(OpenScratchpad));
            cms.Items.Add("⚙ Token 与 API 设置...", null, (_, _) => Dispatcher.Invoke(OpenSettings));
            cms.Items.Add(new WinForms.ToolStripSeparator());
            cms.Items.Add("❌ 退出桌宠", null, (_, _) => Dispatcher.Invoke(Close));

            _trayIcon = new WinForms.NotifyIcon
            {
                Icon = trayBmpIcon,
                Visible = true,
                ContextMenuStrip = cms
            };
            _trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(OpenScratchpad);
            UpdateTrayTooltip();
        }
        catch { }
    }

    private void UpdateTrayTooltip()
    {
        if (_trayIcon == null) return;
        string tip = $"米妮桌宠 | 饱食{(int)Math.Round(_fullness)}% | 今日{_tokenEngine.Ledger.DailyTokens:N0} tok";
        _trayIcon.Text = tip.Length > 63 ? tip[..63] : tip;
    }
}

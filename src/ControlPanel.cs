using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace AntigravityAura
{
    /// <summary>
    /// Custom glowing particle slider inspired by the iridescent crimson/neon energy bar UI.
    /// </summary>
    public class GlowingParticleSlider : FrameworkElement
    {
        private readonly double[] _px = new double[20];
        private readonly double[] _py = new double[20];
        private readonly double[] _pr = new double[20];
        private readonly double[] _ps = new double[20];
        private readonly DispatcherTimer _animTimer;
        private double _phase = 0;
        private bool _dragging = false;

        public double Minimum { get; set; }
        public double Maximum { get; set; }
        public double Value { get; set; }
        public bool SnapToInt { get; set; }
        public Color StartColor { get; set; }
        public Color MidColor { get; set; }
        public Color EndColor { get; set; }

        public event Action<double> ValueChanged;

        public GlowingParticleSlider()
        {
            Minimum = 0;
            Maximum = 1;
            Value = 0.5;
            Height = 28;
            Cursor = Cursors.Hand;
            StartColor = Color.FromRgb(127, 29, 29);
            MidColor = Color.FromRgb(239, 68, 68);
            EndColor = Color.FromRgb(254, 202, 202);

            var rng = new Random(77);
            for (int i = 0; i < _px.Length; i++)
            {
                _px[i] = rng.NextDouble();
                _py[i] = 0.2 + rng.NextDouble() * 0.6;
                _pr[i] = 0.9 + rng.NextDouble() * 1.6;
                _ps[i] = 0.08 + rng.NextDouble() * 0.16;
            }

            _animTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
            _animTimer.Tick += (s, e) =>
            {
                if (!IsVisible) return;
                _phase += 0.033;
                for (int i = 0; i < _px.Length; i++)
                {
                    _px[i] += _ps[i] * 0.033;
                    if (_px[i] > 1.0) _px[i] = 0.0;
                }
                InvalidateVisual();
            };
            IsVisibleChanged += (s, e) =>
            {
                if (IsVisible) _animTimer.Start();
                else _animTimer.Stop();
            };
        }

        public void SetValueSilent(double v)
        {
            Value = Math.Max(Minimum, Math.Min(Maximum, v));
            InvalidateVisual();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            _dragging = true;
            CaptureMouse();
            UpdateFromMouse(e.GetPosition(this).X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging) UpdateFromMouse(e.GetPosition(this).X);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            if (_dragging)
            {
                _dragging = false;
                ReleaseMouseCapture();
            }
        }

        private void UpdateFromMouse(double x)
        {
            double w = Math.Max(1.0, ActualWidth - 24);
            double frac = Math.Max(0.0, Math.Min(1.0, (x - 12.0) / w));
            double v = Minimum + frac * (Maximum - Minimum);
            if (SnapToInt) v = Math.Round(v);
            if (Math.Abs(v - Value) > 0.0001)
            {
                Value = v;
                InvalidateVisual();
                if (ValueChanged != null) ValueChanged(Value);
            }
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 20 || h <= 10) return;

            double frac = (Maximum > Minimum) ? (Value - Minimum) / (Maximum - Minimum) : 0;
            frac = Math.Max(0.0, Math.Min(1.0, frac));

            double trackH = 22;
            double trackY = (h - trackH) * 0.5;
            double radius = trackH * 0.5;

            var trackRect = new Rect(0, trackY, w, trackH);
            dc.DrawRoundedRectangle(
                new SolidColorBrush(Color.FromArgb(200, 24, 24, 34)),
                new Pen(new SolidColorBrush(Color.FromArgb(120, MidColor.R, MidColor.G, MidColor.B)), 1.0),
                trackRect, radius, radius);

            double thumbX = radius + frac * (w - trackH);
            double fillW = Math.Max(trackH, thumbX + radius);
            var fillRect = new Rect(0, trackY, Math.Min(w, fillW), trackH);

            var grad = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            grad.GradientStops.Add(new GradientStop(StartColor, 0.0));
            grad.GradientStops.Add(new GradientStop(MidColor, 0.62));
            grad.GradientStops.Add(new GradientStop(EndColor, 1.0));
            dc.DrawRoundedRectangle(grad, null, fillRect, radius, radius);

            dc.PushClip(new RectangleGeometry(fillRect, radius, radius));
            for (int i = 0; i < _px.Length; i++)
            {
                double sx = _px[i] * fillRect.Width;
                double sy = trackY + _py[i] * trackH;
                double tw = 0.35 + 0.65 * Math.Abs(Math.Sin(_phase * 3.0 + i * 1.7));
                byte alpha = (byte)(tw * 235);
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(alpha, 255, 255, 255)), null, new Point(sx, sy), _pr[i], _pr[i]);
            }
            dc.Pop();

            dc.DrawEllipse(
                new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)),
                null,
                new Point(thumbX, h * 0.5),
                radius + 2.5, radius + 2.5);
            dc.DrawEllipse(
                Brushes.White,
                new Pen(new SolidColorBrush(Color.FromArgb(80, MidColor.R, MidColor.G, MidColor.B)), 1.0),
                new Point(thumbX, h * 0.5),
                radius - 1.5, radius - 1.5);
        }
    }

    public class ControlPanelWindow : Window
    {
        private readonly AuraConfig _config;
        private readonly OverlayWindow _overlay;
        private readonly CdpTranslator _translator;
        private readonly Action _onExit;

        private TextBlock _statusLabel;
        private TextBlock _zhStatusLabel;
        private GlowingParticleSlider _levelSlider;
        private TextBlock _levelValue;
        private GlowingParticleSlider _opacitySlider;
        private TextBlock _opacityValue;
        private Slider _piggyXSlider;
        private Slider _piggyYSlider;
        private CheckBox _enabledCheck;
        private CheckBox _introCheck;
        private CheckBox _chineseUiCheck;
        private CheckBox _exitWithAgCheck;
        private CheckBox _piggyCheck;
        private CheckBox _fallbackCheck;
        private Button _btnCrimson;
        private Button _btnTwinStars;
        private Button _btnAurora;
        private Button _btnMoonlight;
        private bool _updatingUi = false;

        public ControlPanelWindow(AuraConfig config, OverlayWindow overlay, CdpTranslator translator, Action onExit)
        {
            _config = config;
            _overlay = overlay;
            _translator = translator;
            _onExit = onExit;

            Title = "AntigravityAura 控制面板";
            Width = 348;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            Topmost = true;
            ResizeMode = ResizeMode.NoResize;

            Deactivated += (s, e) => { Hide(); };

            BuildUi();
            SyncFromConfig();
        }

        private void BuildUi()
        {
            var outer = new Border
            {
                CornerRadius = new CornerRadius(16),
                Background = new SolidColorBrush(Color.FromArgb(245, 14, 16, 25)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(120, 148, 163, 184)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(16, 13, 16, 13),
                Margin = new Thickness(6)
            };

            var stack = new StackPanel();

            var header = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            var title = new TextBlock
            {
                Text = "✦ Antigravity Aura Pro",
                Foreground = MakeRainbowBrush(),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 15.5,
                FontWeight = FontWeights.Bold
            };
            DockPanel.SetDock(title, Dock.Left);
            header.Children.Add(title);

            _statusLabel = new TextBlock
            {
                Text = "● 运行中",
                Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128)),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            header.Children.Add(_statusLabel);
            stack.Children.Add(header);

            stack.Children.Add(MakeDivider());

            stack.Children.Add(MakeLabel("炫彩视觉主题"));
            var themeStack = new StackPanel { Margin = new Thickness(0, 4, 0, 5) };
            _btnCrimson = MakeThemeRow("♥  绯瞳动漫女神", "Crimson Heart", Color.FromRgb(251, 113, 133), Color.FromRgb(225, 29, 72), "crimson");
            _btnTwinStars = MakeThemeRow("✦  苍星持剑女神", "4K Star Blade", Color.FromRgb(125, 211, 252), Color.FromRgb(129, 140, 248), "twinstars");
            _btnAurora = MakeThemeRow("◈  纯粹流光星河", "Pure Milky Way", Color.FromRgb(147, 197, 253), Color.FromRgb(192, 132, 252), "aurora");
            _btnMoonlight = MakeThemeRow("☾  黑洞视界奇点", "Event Horizon", Color.FromRgb(251, 191, 36), Color.FromRgb(56, 189, 248), "moonlight");
            themeStack.Children.Add(_btnCrimson);
            themeStack.Children.Add(_btnTwinStars);
            themeStack.Children.Add(_btnAurora);
            themeStack.Children.Add(_btnMoonlight);
            stack.Children.Add(themeStack);

            // Glowing Crimson Particle Energy Level Card
            var levelCard = new Border
            {
                CornerRadius = new CornerRadius(10),
                Background = new SolidColorBrush(Color.FromArgb(65, 127, 29, 29)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(140, 239, 68, 68)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 3, 0, 7)
            };
            var levelStack = new StackPanel();
            var levelHeader = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
            levelHeader.Children.Add(MakeLabel("特效等级（同款推理等级滑条）"));
            _levelValue = new TextBlock
            {
                Text = "High",
                Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113)),
                FontFamily = new FontFamily("Segoe UI, Microsoft YaHei UI"),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            levelHeader.Children.Add(_levelValue);
            levelStack.Children.Add(levelHeader);

            _levelSlider = new GlowingParticleSlider
            {
                Minimum = 1,
                Maximum = 4,
                Value = 3,
                SnapToInt = true,
                StartColor = Color.FromRgb(127, 29, 29),
                MidColor = Color.FromRgb(239, 68, 68),
                EndColor = Color.FromRgb(254, 202, 202)
            };
            _levelSlider.ValueChanged += (val) =>
            {
                if (_updatingUi) return;
                _config.EffectLevel = (int)Math.Round(val);
                UpdateLevelBadge(_config.EffectLevel);
                _config.Save();
                _overlay.ApplyConfig();
            };
            levelStack.Children.Add(_levelSlider);
            levelCard.Child = levelStack;
            stack.Children.Add(levelCard);

            // Opacity Slider
            var opHeader = new DockPanel { Margin = new Thickness(0, 2, 0, 3) };
            opHeader.Children.Add(MakeLabel("壁纸透明度"));
            _opacityValue = new TextBlock
            {
                Text = "24%",
                Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253)),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            opHeader.Children.Add(_opacityValue);
            stack.Children.Add(opHeader);

            _opacitySlider = new GlowingParticleSlider
            {
                Minimum = 0.0,
                Maximum = 0.65,
                Value = 0.24,
                SnapToInt = false,
                StartColor = Color.FromRgb(30, 58, 138),
                MidColor = Color.FromRgb(99, 102, 241),
                EndColor = Color.FromRgb(216, 180, 254),
                Margin = new Thickness(0, 0, 0, 6)
            };
            _opacitySlider.ValueChanged += (val) =>
            {
                if (_updatingUi) return;
                _config.WallpaperOpacity = Math.Round(val, 2);
                _opacityValue.Text = ((int)Math.Round(_config.WallpaperOpacity * 100)) + "%";
                _config.Save();
                _overlay.ApplyConfig();
            };
            stack.Children.Add(_opacitySlider);

            stack.Children.Add(MakeDivider());

            // Interactive Piggy Controls
            var pigHeader = new DockPanel();
            _piggyCheck = MakeToggle("🐷 动态小猪挂件（可鼠标拖动/摸头/点击）", (val) =>
            {
                _config.PiggyEnabled = val;
                _config.Save();
                _overlay.ApplyConfig();
            });
            DockPanel.SetDock(_piggyCheck, Dock.Left);
            pigHeader.Children.Add(_piggyCheck);

            var btnResetPig = new Button
            {
                Content = "复位",
                FontFamily = new FontFamily("Microsoft YaHei UI"),
                FontSize = 11,
                Foreground = new SolidColorBrush(Color.FromRgb(249, 168, 212)),
                Background = new SolidColorBrush(Color.FromArgb(65, 190, 24, 93)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(90, 244, 114, 182)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(6, 2, 6, 2),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Cursor = Cursors.Hand
            };
            btnResetPig.Click += (s, e) =>
            {
                _config.PiggyX = 0.78;
                _config.PiggyY = 0.80;
                _config.PiggyEnabled = true;
                _config.Save();
                SyncFromConfig();
                _overlay.ApplyConfig();
            };
            pigHeader.Children.Add(btnResetPig);
            stack.Children.Add(pigHeader);

            var pigGrid = new Grid { Margin = new Thickness(0, 2, 0, 5) };
            pigGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
            pigGrid.ColumnDefinitions.Add(new ColumnDefinition());
            pigGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(52) });
            pigGrid.ColumnDefinitions.Add(new ColumnDefinition());

            var lx = MakeLabel("左右微调"); lx.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(lx, 0); pigGrid.Children.Add(lx);
            _piggyXSlider = new Slider { Minimum = 0.05, Maximum = 0.95, Value = 0.78, Margin = new Thickness(2, 0, 8, 0) };
            _piggyXSlider.ValueChanged += (s, e) =>
            {
                if (_updatingUi) return;
                _config.PiggyX = Math.Round(_piggyXSlider.Value, 3);
                _config.Save();
                _overlay.ApplyConfig();
            };
            Grid.SetColumn(_piggyXSlider, 1); pigGrid.Children.Add(_piggyXSlider);

            var ly = MakeLabel("上下微调"); ly.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(ly, 2); pigGrid.Children.Add(ly);
            _piggyYSlider = new Slider { Minimum = 0.05, Maximum = 0.95, Value = 0.80, Margin = new Thickness(2, 0, 0, 0) };
            _piggyYSlider.ValueChanged += (s, e) =>
            {
                if (_updatingUi) return;
                _config.PiggyY = Math.Round(_piggyYSlider.Value, 3);
                _config.Save();
                _overlay.ApplyConfig();
            };
            Grid.SetColumn(_piggyYSlider, 3); pigGrid.Children.Add(_piggyYSlider);
            stack.Children.Add(pigGrid);

            _enabledCheck = MakeToggle("启用动态壁纸与开场动画", (val) =>
            {
                _config.Enabled = val;
                _config.Save();
                _overlay.ApplyConfig();
            });
            stack.Children.Add(_enabledCheck);

            _introCheck = MakeToggle("打开 Antigravity 时自动播放开场动画", (val) =>
            {
                _config.IntroEnabled = val;
                _config.Save();
            });
            stack.Children.Add(_introCheck);

            var zhRow = new DockPanel();
            _chineseUiCheck = MakeToggle("🈶 表层无损中文汉化（零改核心）", (val) =>
            {
                _config.ChineseUiEnabled = val;
                _config.Save();
                if (_translator != null) _translator.NotifyConfigChanged();
                SyncFromConfig();
            });
            DockPanel.SetDock(_chineseUiCheck, Dock.Left);
            zhRow.Children.Add(_chineseUiCheck);

            _zhStatusLabel = new TextBlock
            {
                Text = "",
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                FontFamily = new FontFamily("Microsoft YaHei UI"),
                FontSize = 10.5,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            zhRow.Children.Add(_zhStatusLabel);
            stack.Children.Add(zhRow);

            _exitWithAgCheck = MakeToggle("关闭 Antigravity 时自动退出动画程序", (val) =>
            {
                _config.ExitWithAntigravity = val;
                _config.Save();
            });
            stack.Children.Add(_exitWithAgCheck);

            _fallbackCheck = MakeToggle("未检测到窗口时全屏预览", (val) =>
            {
                _config.FullscreenFallback = val;
                _config.Save();
                _overlay.ApplyConfig();
            });
            stack.Children.Add(_fallbackCheck);

            stack.Children.Add(MakeDivider());

            stack.Children.Add(MakeActionButton("▶  立即重播女神开场动画", () =>
            {
                Hide();
                _overlay.PlayIntro();
            }, true));

            Button btnShortcut = null;
            btnShortcut = MakeActionButton("⚡  绑定 Antigravity 图标 0 秒瞬发启动", () =>
            {
                bool ok = ShortcutHelper.BindOriginalShortcuts(_config);
                if (btnShortcut != null)
                {
                    btnShortcut.Content = ok ? "✓  已绑定 0 秒瞬发启动" : "绑定失败";
                }
            }, false);
            stack.Children.Add(btnShortcut);

            Button btnRestore = null;
            btnRestore = MakeActionButton("↺  恢复原版 Antigravity 快捷方式", () =>
            {
                bool ok = ShortcutHelper.RestoreOriginalShortcuts(_config);
                if (btnRestore != null)
                {
                    btnRestore.Content = ok ? "✓  已恢复原版快捷方式" : "恢复失败";
                }
            }, false);
            stack.Children.Add(btnRestore);

            stack.Children.Add(MakeActionButton("🎬  导入本地动态图/视频壁纸 (GIF/MP4/图)", () => PickCustomFile(false), false));
            stack.Children.Add(MakeActionButton("🎞  导入本地开场动画 (MP4/GIF)", () => PickCustomFile(true), false));
            stack.Children.Add(MakeActionButton("↺  清除自定义素材（恢复内置女神）", () =>
            {
                _config.CustomIntroPath = "";
                _config.CustomWallpaperPath = "";
                if (_config.Theme == "custom") _config.Theme = "crimson";
                _config.Save();
                SyncFromConfig();
                _overlay.ApplyConfig();
            }, false));

            stack.Children.Add(MakeActionButton("✕  退出 Antigravity Aura", () =>
            {
                Hide();
                if (_onExit != null) _onExit();
            }, false, true));

            outer.Child = stack;
            Content = outer;
        }

        private void UpdateLevelBadge(int lvl)
        {
            if (lvl <= 1)
            {
                _levelValue.Text = "Calm";
                _levelValue.Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253));
            }
            else if (lvl == 2)
            {
                _levelValue.Text = "Medium";
                _levelValue.Foreground = new SolidColorBrush(Color.FromRgb(192, 132, 252));
            }
            else if (lvl == 3)
            {
                _levelValue.Text = "High";
                _levelValue.Foreground = new SolidColorBrush(Color.FromRgb(251, 146, 60));
            }
            else
            {
                _levelValue.Text = "Extra High";
                _levelValue.Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113));
            }
        }

        public void SyncFromConfig()
        {
            _updatingUi = true;
            _enabledCheck.IsChecked = _config.Enabled;
            _introCheck.IsChecked = _config.IntroEnabled;
            _chineseUiCheck.IsChecked = _config.ChineseUiEnabled;
            _exitWithAgCheck.IsChecked = _config.ExitWithAntigravity;
            _piggyCheck.IsChecked = _config.PiggyEnabled;
            _fallbackCheck.IsChecked = _config.FullscreenFallback;

            if (_zhStatusLabel != null)
            {
                if (!_config.ChineseUiEnabled)
                {
                    _zhStatusLabel.Text = "已关闭";
                    _zhStatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                }
                else if (_translator != null && _translator.IsConnected)
                {
                    _zhStatusLabel.Text = "● 已生效";
                    _zhStatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(74, 222, 128));
                }
                else
                {
                    _zhStatusLabel.Text = "重启后生效";
                    _zhStatusLabel.Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36));
                }
            }

            _levelSlider.SetValueSilent(_config.EffectLevel);
            UpdateLevelBadge(_config.EffectLevel);

            _opacitySlider.SetValueSilent(_config.WallpaperOpacity);
            _opacityValue.Text = ((int)Math.Round(_config.WallpaperOpacity * 100)) + "%";

            _piggyXSlider.Value = _config.PiggyX;
            _piggyYSlider.Value = _config.PiggyY;

            _statusLabel.Text = _overlay.IsTargetFound ? "● 已绑定 Antigravity" : "○ 等待 Antigravity";
            _statusLabel.Foreground = _overlay.IsTargetFound
                ? new SolidColorBrush(Color.FromRgb(74, 222, 128))
                : new SolidColorBrush(Color.FromRgb(148, 163, 184));

            HighlightThemeRow(_btnCrimson, _config.Theme == "crimson");
            HighlightThemeRow(_btnTwinStars, _config.Theme == "twinstars");
            HighlightThemeRow(_btnAurora, _config.Theme == "aurora");
            HighlightThemeRow(_btnMoonlight, _config.Theme == "moonlight");
            _updatingUi = false;
        }

        public void ShowNearTray()
        {
            SyncFromConfig();
            var workArea = SystemParameters.WorkArea;
            Show();
            UpdateLayout();
            Left = Math.Max(12, workArea.Right - ActualWidth - 12);
            Top = Math.Max(12, workArea.Bottom - ActualHeight - 12);
            Activate();
        }

        private void PickCustomFile(bool isIntro)
        {
            var dlg = new OpenFileDialog
            {
                Title = isIntro ? "选择本地开场动画视频或 GIF" : "选择本地动态壁纸 (GIF / MP4 / 图片)",
                Filter = isIntro
                    ? "动态图或视频 (*.mp4;*.gif;*.wmv;*.mov;*.avi)|*.mp4;*.gif;*.wmv;*.mov;*.avi|所有文件 (*.*)|*.*"
                    : "动态图/视频/图片 (*.gif;*.mp4;*.wmv;*.mov;*.png;*.jpg;*.jpeg)|*.gif;*.mp4;*.wmv;*.mov;*.png;*.jpg;*.jpeg|所有文件 (*.*)|*.*"
            };

            if (dlg.ShowDialog() == true && File.Exists(dlg.FileName))
            {
                if (isIntro) _config.CustomIntroPath = dlg.FileName;
                else { _config.CustomWallpaperPath = dlg.FileName; _config.Theme = "custom"; }
                _config.Save();
                SyncFromConfig();
                _overlay.ApplyConfig();
                if (isIntro) _overlay.PlayIntro();
            }
        }

        private Button MakeThemeRow(string title, string badge, Color c1, Color c2, string themeKey)
        {
            var dock = new DockPanel { LastChildFill = true };
            var nameTxt = new TextBlock
            {
                Text = title,
                Foreground = new SolidColorBrush(Color.FromRgb(241, 245, 249)),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 12,
                FontWeight = FontWeights.Medium
            };
            DockPanel.SetDock(nameTxt, Dock.Left);
            dock.Children.Add(nameTxt);

            var grad = new LinearGradientBrush(c1, c2, 0);
            var badgeTxt = new TextBlock
            {
                Text = badge,
                Foreground = grad,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            dock.Children.Add(badgeTxt);

            var btn = new Button
            {
                Content = dock,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Background = new SolidColorBrush(Color.FromArgb(75, 30, 35, 52)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(65, 100, 116, 139)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 1.5, 0, 1.5),
                Cursor = Cursors.Hand
            };
            btn.Click += (s, e) =>
            {
                _config.Theme = themeKey;
                _config.CustomWallpaperPath = "";
                _config.Save();
                SyncFromConfig();
                _overlay.ApplyConfig();
            };
            return btn;
        }

        private void HighlightThemeRow(Button btn, bool active)
        {
            btn.Background = active
                ? new SolidColorBrush(Color.FromArgb(145, 76, 40, 96))
                : new SolidColorBrush(Color.FromArgb(75, 30, 35, 52));
            btn.BorderBrush = active
                ? new SolidColorBrush(Color.FromRgb(244, 114, 182))
                : new SolidColorBrush(Color.FromArgb(65, 100, 116, 139));
        }

        private static LinearGradientBrush MakeRainbowBrush()
        {
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            g.GradientStops.Add(new GradientStop(Color.FromRgb(251, 113, 133), 0.0));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(192, 132, 252), 0.5));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(96, 165, 250), 1.0));
            return g;
        }

        private Button MakeActionButton(string text, Action onClick, bool primary, bool danger = false)
        {
            var bg = danger
                ? Color.FromArgb(70, 220, 38, 38)
                : (primary ? Color.FromArgb(200, 190, 24, 93) : Color.FromArgb(75, 30, 35, 52));
            var fg = danger ? Color.FromRgb(252, 165, 165) : Color.FromRgb(241, 245, 249);

            var btn = new Button
            {
                Content = text,
                HorizontalContentAlignment = HorizontalAlignment.Left,
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.5,
                Foreground = new SolidColorBrush(fg),
                Background = new SolidColorBrush(bg),
                BorderBrush = new SolidColorBrush(Color.FromArgb(70, 148, 163, 184)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 5.5, 10, 5.5),
                Margin = new Thickness(0, 2, 0, 2),
                Cursor = Cursors.Hand
            };
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private CheckBox MakeToggle(string text, Action<bool> onChanged)
        {
            var cb = new CheckBox
            {
                Content = text,
                Foreground = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.5,
                Margin = new Thickness(0, 2, 0, 2)
            };
            cb.Checked += (s, e) => { if (!_updatingUi) onChanged(true); };
            cb.Unchecked += (s, e) => { if (!_updatingUi) onChanged(false); };
            return cb;
        }

        private TextBlock MakeLabel(string text)
        {
            return new TextBlock
            {
                Text = text,
                Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.5
            };
        }

        private Border MakeDivider()
        {
            return new Border
            {
                Height = 1,
                Background = new SolidColorBrush(Color.FromArgb(50, 148, 163, 184)),
                Margin = new Thickness(0, 6, 0, 6)
            };
        }
    }
}

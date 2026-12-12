using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace AntigravityAura
{
    public class PiggyVisual : FrameworkElement
    {
        private struct FloatingParticle
        {
            public double X;
            public double Y;
            public double Vx;
            public double Vy;
            public double Life;
            public double MaxLife;
            public bool IsStar;
        }

        private readonly List<FloatingParticle> _particles = new List<FloatingParticle>();
        private readonly Random _rng = new Random(99);
        private static readonly string[] Bubbles = new[]
        {
            "哼哼~ 加油鸭 ♥",
            "摸摸小猪头 ✦",
            "今天超棒哦!",
            "灵感满满~ ♪",
            "可以拖着我走哦!"
        };
        private int _bubbleIdx = 0;

        public double TotalElapsed { get; set; }
        public double PetEnergy { get; set; }
        public double JumpOffsetY { get; set; }
        public double JumpVelocity { get; set; }
        public double SpinAngle { get; set; }
        public double SpinRemaining { get; set; }
        public bool IsHovered { get; set; }
        public string BubbleText { get; set; }
        public double BubbleTimer { get; set; }

        public PiggyVisual()
        {
            Width = 140;
            Height = 155;
            Cursor = Cursors.Hand;
            BubbleText = "";
        }

        public void AddPetEnergy(double amount)
        {
            PetEnergy = Math.Min(1.0, PetEnergy + amount);
            if (_particles.Count < 10 && _rng.NextDouble() < 0.35)
            {
                SpawnParticle(false);
            }
        }

        public void TriggerPoke()
        {
            JumpVelocity = -165.0;
            PetEnergy = 1.0;
            BubbleText = Bubbles[_bubbleIdx % Bubbles.Length];
            _bubbleIdx++;
            BubbleTimer = 2.2;
            for (int i = 0; i < 4; i++) SpawnParticle(false);
        }

        public void TriggerCelebrate()
        {
            JumpVelocity = -195.0;
            PetEnergy = 1.0;
            SpinRemaining = 360.0;
            BubbleText = "✦ 能量满格! ✦";
            BubbleTimer = 2.4;
            for (int i = 0; i < 8; i++) SpawnParticle(i % 2 == 0);
        }

        private void SpawnParticle(bool isStar)
        {
            _particles.Add(new FloatingParticle
            {
                X = 70 + (_rng.NextDouble() - 0.5) * 44,
                Y = 66 + (_rng.NextDouble() - 0.5) * 14,
                Vx = (_rng.NextDouble() - 0.5) * 26,
                Vy = -(26 + _rng.NextDouble() * 24),
                Life = 0,
                MaxLife = 1.1 + _rng.NextDouble() * 0.6,
                IsStar = isStar
            });
        }

        public void Step(double dt)
        {
            TotalElapsed += dt;

            if (PetEnergy > 0)
            {
                PetEnergy = Math.Max(0.0, PetEnergy - dt * 0.78);
            }

            if (BubbleTimer > 0)
            {
                BubbleTimer = Math.Max(0.0, BubbleTimer - dt);
                if (BubbleTimer <= 0) BubbleText = "";
            }

            // Physical hop & gravity
            if (JumpOffsetY < 0 || JumpVelocity < 0)
            {
                JumpOffsetY += JumpVelocity * dt;
                JumpVelocity += 520.0 * dt;
                if (JumpOffsetY >= 0)
                {
                    JumpOffsetY = 0;
                    JumpVelocity = 0;
                }
            }

            // Celebratory 360 spin
            if (SpinRemaining > 0)
            {
                double stepSpin = Math.Min(SpinRemaining, 660.0 * dt);
                SpinAngle = (SpinAngle + stepSpin) % 360.0;
                SpinRemaining -= stepSpin;
                if (SpinRemaining <= 0.1)
                {
                    SpinRemaining = 0;
                    SpinAngle = 0;
                }
            }

            // Occasional idle ambient heart
            if (_particles.Count < 3 && _rng.NextDouble() < dt * 0.45)
            {
                SpawnParticle(false);
            }

            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Life += dt;
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                if (p.Life >= p.MaxLife) _particles.RemoveAt(i);
                else _particles[i] = p;
            }

            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            // Transparent hit-test backing so the piggie area catches drag & hover reliably
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(1, 0, 0, 0)), null, new Rect(28, 52, 84, 78));

            double cx = 70;
            double baseCy = 92;
            double t = TotalElapsed;

            double idleBounce = Math.Abs(Math.Sin(t * (PetEnergy > 0.2 ? 4.2 : 2.5)));
            double squashX = 1.0 + (1.0 - idleBounce) * 0.08 + (JumpOffsetY < -1 ? -0.06 : 0);
            double stretchY = 1.0 - (1.0 - idleBounce) * 0.07 + (JumpOffsetY < -1 ? 0.07 : 0);
            double hopY = -idleBounce * (PetEnergy > 0.2 ? 7.5 : 4.5) + JumpOffsetY;
            double earWiggle = Math.Sin(t * (PetEnergy > 0.2 ? 14.0 : 5.0)) * (PetEnergy > 0.2 ? 12.0 : 6.5);

            double blinkPhase = t % 3.4;
            bool isBlinking = (blinkPhase > 3.18 && blinkPhase < 3.34);
            bool isHappyEyes = (PetEnergy > 0.25) || ((t % 8.0) > 6.6);

            double px = cx;
            double py = baseCy + hopY;

            // Ground shadow
            double shadowScale = Math.Max(0.45, 1.0 - (idleBounce * 0.18) + (JumpOffsetY * 0.008));
            dc.DrawEllipse(
                new SolidColorBrush(Color.FromArgb(115, 0, 0, 0)),
                null,
                new Point(cx, baseCy + 24),
                24 * shadowScale, 5.5 * shadowScale);

            dc.PushTransform(new TranslateTransform(px, py));
            if (SpinAngle > 0.1) dc.PushTransform(new RotateTransform(SpinAngle));
            dc.PushTransform(new ScaleTransform(squashX, stretchY));

            var outlinePen = new Pen(new SolidColorBrush(Color.FromRgb(120, 48, 72)), 2.2)
            { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

            // Curly tail
            var tailGeo = new StreamGeometry();
            using (var ctx = tailGeo.Open())
            {
                double tw = Math.Sin(t * (PetEnergy > 0.2 ? 12.0 : 6.5)) * 3.0;
                ctx.BeginFigure(new Point(22, 4), false, false);
                ctx.BezierTo(new Point(32, 0 + tw), new Point(35, -8 + tw), new Point(28, -9 + tw), true, true);
                ctx.BezierTo(new Point(24, -10 + tw), new Point(26, -3 + tw), new Point(33, -4 + tw), true, true);
            }
            tailGeo.Freeze();
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromRgb(244, 114, 182)), 2.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, tailGeo);

            // Ears
            DrawPigEar(dc, -16, -18, -28 + earWiggle, outlinePen);
            DrawPigEar(dc, 16, -18, 28 - earWiggle, outlinePen);

            // Plump sakura-pink body
            var bodyBrush = new RadialGradientBrush(
                Color.FromRgb(255, 226, 238),
                Color.FromRgb(251, 158, 195))
            { GradientOrigin = new Point(0.38, 0.30), Center = new Point(0.45, 0.42), RadiusX = 0.72, RadiusY = 0.72 };
            dc.DrawEllipse(bodyBrush, outlinePen, new Point(0, 0), 25, 22);

            // Hover highlight halo
            if (IsHovered)
            {
                dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(140, 249, 168, 212)), 2.0), new Point(0, 0), 27.5, 24.5);
            }

            // Little hooves
            var hoofBrush = new SolidColorBrush(Color.FromRgb(244, 114, 182));
            dc.DrawEllipse(hoofBrush, outlinePen, new Point(-11, 19), 5.5, 4.2);
            dc.DrawEllipse(hoofBrush, outlinePen, new Point(11, 19), 5.5, 4.2);

            // Mini golden crown
            DrawMiniCrown(dc, 0, -23);

            // Kawaii cheek blush (deeper when petted!)
            byte blushA = (byte)(PetEnergy > 0.2 ? 205 : 145);
            var blushBrush = new SolidColorBrush(Color.FromArgb(blushA, 244, 63, 94));
            dc.DrawEllipse(blushBrush, null, new Point(-15.5, 5.5), 5.6, 3.2);
            dc.DrawEllipse(blushBrush, null, new Point(15.5, 5.5), 5.6, 3.2);

            // Eyes
            if (isHappyEyes)
            {
                var happyPen = new Pen(new SolidColorBrush(Color.FromRgb(74, 29, 48)), 2.4)
                { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                DrawArcEye(dc, -10.5, -2.5, happyPen);
                DrawArcEye(dc, 10.5, -2.5, happyPen);
            }
            else if (isBlinking)
            {
                var blinkPen = new Pen(new SolidColorBrush(Color.FromRgb(74, 29, 48)), 2.3)
                { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                dc.DrawLine(blinkPen, new Point(-14, -2), new Point(-7, -2));
                dc.DrawLine(blinkPen, new Point(7, -2), new Point(14, -2));
            }
            else
            {
                var eyeBrush = new SolidColorBrush(Color.FromRgb(45, 18, 34));
                dc.DrawEllipse(eyeBrush, null, new Point(-10.5, -2.5), 3.7, 4.3);
                dc.DrawEllipse(eyeBrush, null, new Point(10.5, -2.5), 3.7, 4.3);
                dc.DrawEllipse(Brushes.White, null, new Point(-11.6, -4.1), 1.5, 1.5);
                dc.DrawEllipse(Brushes.White, null, new Point(9.4, -4.1), 1.5, 1.5);
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(180, 255, 255, 255)), null, new Point(-9.4, -1.0), 0.8, 0.8);
                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(180, 255, 255, 255)), null, new Point(11.6, -1.0), 0.8, 0.8);
            }

            // Snout
            var snoutBrush = new SolidColorBrush(Color.FromRgb(255, 182, 211));
            dc.DrawEllipse(snoutBrush, new Pen(new SolidColorBrush(Color.FromRgb(190, 75, 118)), 1.6), new Point(0, 5.5), 8.2, 5.8);
            var nostrilBrush = new SolidColorBrush(Color.FromRgb(145, 45, 82));
            dc.DrawEllipse(nostrilBrush, null, new Point(-3.0, 5.5), 1.4, 2.1);
            dc.DrawEllipse(nostrilBrush, null, new Point(3.0, 5.5), 1.4, 2.1);

            // Smile
            var smileGeo = new StreamGeometry();
            using (var ctx = smileGeo.Open())
            {
                ctx.BeginFigure(new Point(-3.5, 12.5), false, false);
                ctx.QuadraticBezierTo(new Point(0, 15.8), new Point(3.5, 12.5), true, true);
            }
            smileGeo.Freeze();
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromRgb(120, 48, 72)), 1.7) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, smileGeo);

            dc.Pop(); // scale
            if (SpinAngle > 0.1) dc.Pop();
            dc.Pop(); // translate

            // Floating hearts & stars
            for (int i = 0; i < _particles.Count; i++)
            {
                var p = _particles[i];
                double frac = p.Life / p.MaxLife;
                double alpha = Math.Sin(frac * Math.PI);
                if (p.IsStar) DrawTinyStar(dc, p.X, p.Y, 6.0, alpha);
                else DrawTinyHeart(dc, p.X, p.Y, 5.0 + frac * 1.8, alpha);
            }

            // Kawaii Speech Bubble above head
            if (!string.IsNullOrEmpty(BubbleText) && BubbleTimer > 0)
            {
                double ba = Math.Min(1.0, BubbleTimer * 2.5);
                var tf = new Typeface(new FontFamily("Microsoft YaHei UI, Segoe UI"), FontStyles.Normal, FontWeights.Medium, FontStretches.Normal);
                var ft = new FormattedText(BubbleText, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    tf, 11.5, new SolidColorBrush(Color.FromArgb((byte)(ba * 250), 255, 241, 242)), 1.0);

                double bw = ft.Width + 16;
                double bh = ft.Height + 8;
                double bx = Math.Max(4, Math.Min(136 - bw, cx - bw * 0.5));
                double by = Math.Max(4, py - 56);

                dc.DrawRoundedRectangle(
                    new SolidColorBrush(Color.FromArgb((byte)(ba * 220), 30, 20, 42)),
                    new Pen(new SolidColorBrush(Color.FromArgb((byte)(ba * 190), 244, 114, 182)), 1.1),
                    new Rect(bx, by, bw, bh), 9, 9);
                dc.DrawText(ft, new Point(bx + 8, by + 4));
            }
        }

        private void DrawPigEar(DrawingContext dc, double x, double y, double angleDeg, Pen outlinePen)
        {
            dc.PushTransform(new TranslateTransform(x, y));
            dc.PushTransform(new RotateTransform(angleDeg));
            var earGeo = new StreamGeometry();
            using (var ctx = earGeo.Open())
            {
                ctx.BeginFigure(new Point(-7, 6), true, true);
                ctx.BezierTo(new Point(-8, -8), new Point(8, -8), new Point(7, 6), true, true);
            }
            earGeo.Freeze();
            dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(251, 160, 196)), outlinePen, earGeo);
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(244, 114, 182)), null, new Point(0, 1), 3.5, 3.0);
            dc.Pop();
            dc.Pop();
        }

        private void DrawMiniCrown(DrawingContext dc, double cx, double cy)
        {
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(cx - 7, cy + 3), true, true);
                ctx.LineTo(new Point(cx - 8, cy - 4), true, true);
                ctx.LineTo(new Point(cx - 3, cy - 1), true, true);
                ctx.LineTo(new Point(cx, cy - 6), true, true);
                ctx.LineTo(new Point(cx + 3, cy - 1), true, true);
                ctx.LineTo(new Point(cx + 8, cy - 4), true, true);
                ctx.LineTo(new Point(cx + 7, cy + 3), true, true);
            }
            geo.Freeze();
            dc.DrawGeometry(
                new SolidColorBrush(Color.FromRgb(253, 224, 71)),
                new Pen(new SolidColorBrush(Color.FromRgb(180, 83, 9)), 1.3),
                geo);
        }

        private void DrawArcEye(DrawingContext dc, double cx, double cy, Pen pen)
        {
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(cx - 4.0, cy + 1.5), false, false);
                ctx.QuadraticBezierTo(new Point(cx, cy - 3.8), new Point(cx + 4.0, cy + 1.5), true, true);
            }
            geo.Freeze();
            dc.DrawGeometry(null, pen, geo);
        }

        private void DrawTinyHeart(DrawingContext dc, double cx, double cy, double s, double alpha)
        {
            if (alpha <= 0.02) return;
            byte a = (byte)(Math.Max(0, Math.Min(1, alpha)) * 235);
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(cx, cy + s * 0.45), true, true);
                ctx.BezierTo(new Point(cx - s, cy - s * 0.2), new Point(cx - s * 0.6, cy - s), new Point(cx, cy - s * 0.35), true, true);
                ctx.BezierTo(new Point(cx + s * 0.6, cy - s), new Point(cx + s, cy - s * 0.2), new Point(cx, cy + s * 0.45), true, true);
            }
            geo.Freeze();
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(a, 244, 114, 182)), null, geo);
        }

        private void DrawTinyStar(DrawingContext dc, double cx, double cy, double r, double alpha)
        {
            if (alpha <= 0.02) return;
            byte a = (byte)(Math.Max(0, Math.Min(1, alpha)) * 240);
            double inner = r * 0.22;
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(cx, cy - r), true, true);
                ctx.LineTo(new Point(cx + inner, cy - inner), false, false);
                ctx.LineTo(new Point(cx + r, cy), false, false);
                ctx.LineTo(new Point(cx + inner, cy + inner), false, false);
                ctx.LineTo(new Point(cx, cy + r), false, false);
                ctx.LineTo(new Point(cx - inner, cy + inner), false, false);
                ctx.LineTo(new Point(cx - r, cy), false, false);
                ctx.LineTo(new Point(cx - inner, cy - inner), false, false);
            }
            geo.Freeze();
            dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(a, 253, 224, 71)), null, geo);
        }
    }

    public class PiggyPetWindow : Window
    {
        private readonly AuraConfig _config;
        private readonly PiggyVisual _visual;
        private readonly Action<double, double> _onDragged;
        private readonly Action _onConfigChanged;

        private IntPtr _hwnd = IntPtr.Zero;
        private bool _isMouseDown = false;
        private bool _isDragging = false;
        private Point _dragStartScreen;
        private double _winStartLeft;
        private double _winStartTop;
        private DateTime _lastClickTime = DateTime.MinValue;

        public bool IsDragging { get { return _isDragging; } }

        public PiggyPetWindow(AuraConfig config, Action<double, double> onDragged, Action onConfigChanged)
        {
            _config = config;
            _onDragged = onDragged;
            _onConfigChanged = onConfigChanged;

            Title = "AntigravityAuraPiggy";
            Width = 140;
            Height = 155;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            Topmost = false;
            ResizeMode = ResizeMode.NoResize;
            ShowActivated = false;

            _visual = new PiggyVisual();
            Content = _visual;

            SourceInitialized += OnSourceInitialized;
            SetupContextMenu();
            SetupMouseHandlers();
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            if (_hwnd != IntPtr.Zero)
            {
                long exStyle = Win32Interop.GetWindowLongPtr(_hwnd, Win32Interop.GWL_EXSTYLE);
                exStyle |= Win32Interop.WS_EX_TOOLWINDOW | Win32Interop.WS_EX_LAYERED;
                exStyle &= ~Win32Interop.WS_EX_TRANSPARENT;
                Win32Interop.SetWindowLongPtr(_hwnd, Win32Interop.GWL_EXSTYLE, exStyle);
            }
        }

        private void SetupContextMenu()
        {
            var cm = new ContextMenu();
            var mPet = new MenuItem { Header = "♥ 摸摸小猪头" };
            mPet.Click += (s, e) => _visual.TriggerCelebrate();

            var mReset = new MenuItem { Header = "↺ 重置回输入框默认位置" };
            mReset.Click += (s, e) =>
            {
                _config.PiggyX = 0.78;
                _config.PiggyY = 0.80;
                _config.Save();
                if (_onConfigChanged != null) _onConfigChanged();
            };

            var mHide = new MenuItem { Header = "✕ 隐藏小猪挂件" };
            mHide.Click += (s, e) =>
            {
                _config.PiggyEnabled = false;
                _config.Save();
                Hide();
                if (_onConfigChanged != null) _onConfigChanged();
            };

            cm.Items.Add(mPet);
            cm.Items.Add(mReset);
            cm.Items.Add(new Separator());
            cm.Items.Add(mHide);
            ContextMenu = cm;
        }

        private void SetupMouseHandlers()
        {
            _visual.MouseEnter += (s, e) => { _visual.IsHovered = true; };
            _visual.MouseLeave += (s, e) => { _visual.IsHovered = false; };

            _visual.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                _isMouseDown = true;
                _isDragging = false;
                _dragStartScreen = _visual.PointToScreen(e.GetPosition(_visual));
                _winStartLeft = Left;
                _winStartTop = Top;
                _visual.CaptureMouse();
            };

            _visual.MouseMove += (s, e) =>
            {
                if (_isMouseDown)
                {
                    Point cur = _visual.PointToScreen(e.GetPosition(_visual));
                    double dx = cur.X - _dragStartScreen.X;
                    double dy = cur.Y - _dragStartScreen.Y;
                    if (!_isDragging && (dx * dx + dy * dy) > 16.0)
                    {
                        _isDragging = true;
                    }
                    if (_isDragging)
                    {
                        double dpiX = 1.0, dpiY = 1.0;
                        var src = PresentationSource.FromVisual(this);
                        if (src != null && src.CompositionTarget != null)
                        {
                            dpiX = src.CompositionTarget.TransformToDevice.M11;
                            dpiY = src.CompositionTarget.TransformToDevice.M22;
                        }
                        Left = _winStartLeft + dx / dpiX;
                        Top = _winStartTop + dy / dpiY;
                    }
                }
                else
                {
                    _visual.AddPetEnergy(0.06);
                }
            };

            _visual.MouseLeftButtonUp += (s, e) =>
            {
                if (!_isMouseDown) return;
                _isMouseDown = false;
                _visual.ReleaseMouseCapture();

                if (_isDragging)
                {
                    _isDragging = false;
                    if (_onDragged != null)
                    {
                        _onDragged(Left + 70.0, Top + 92.0);
                    }
                }
                else
                {
                    var now = DateTime.UtcNow;
                    if ((now - _lastClickTime).TotalMilliseconds < 380)
                    {
                        _lastClickTime = DateTime.MinValue;
                        _visual.TriggerCelebrate();
                    }
                    else
                    {
                        _lastClickTime = now;
                        _visual.TriggerPoke();
                    }
                }
            };
        }

        public void Step(double dt)
        {
            if (Visibility == Visibility.Visible)
            {
                _visual.Step(dt);
            }
        }

        public void SyncPosition(double targetLeft, double targetTop, double targetWidth, double targetHeight, IntPtr overlayHwnd)
        {
            if (!_isDragging && targetWidth > 10 && targetHeight > 10)
            {
                double desiredLeft = targetLeft + targetWidth * _config.PiggyX - 70.0;
                double desiredTop = targetTop + targetHeight * _config.PiggyY - 92.0;

                if (Math.Abs(Left - desiredLeft) > 0.5) Left = desiredLeft;
                if (Math.Abs(Top - desiredTop) > 0.5) Top = desiredTop;
            }

            if (_hwnd != IntPtr.Zero && overlayHwnd != IntPtr.Zero)
            {
                Win32Interop.PlaceDirectlyAbove(_hwnd, overlayHwnd);
            }
        }
    }
}

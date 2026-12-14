using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AntigravityAura
{
    public class AuraVisualCanvas : FrameworkElement
    {
        private struct StarParticle
        {
            public double X;
            public double Y;
            public double Size;
            public double SpeedY;
            public double SpeedX;
            public double Phase;
            public double TwinkleSpeed;
            public bool HasSpike;
            public Color Color;
        }

        private struct FlowMote
        {
            public double Progress; // 0..1 along Milky Way streamline
            public double Offset;   // perpendicular spread
            public double Speed;
            public double Size;
            public double Phase;
            public Color Color;
        }

        private struct ShootingStar
        {
            public double X;
            public double Y;
            public double Vx;
            public double Vy;
            public double Life;
            public double MaxLife;
            public Color Tint;
        }

        private readonly List<StarParticle> _stars = new List<StarParticle>();
        private readonly List<FlowMote> _flowMotes = new List<FlowMote>();
        private readonly List<ShootingStar> _meteors = new List<ShootingStar>();
        private readonly Random _rng = new Random(42);

        private BitmapImage _crimsonLineart;
        private BitmapImage _crimsonColor;
        private BitmapImage _swordLineart;
        private BitmapImage _swordColor;
        private BitmapImage _horizonLineart;
        private BitmapImage _horizonColor;

        public string Theme { get; set; }
        public bool IsIntroPlaying { get; set; }
        public double IntroElapsed { get; set; }
        public double IntroDuration { get; set; }
        public double TotalElapsed { get; set; }
        public double WallpaperOpacity { get; set; }
        public int EffectLevel { get; set; } // 1..4
        public string Subtitle1 { get; set; }
        public string Subtitle2 { get; set; }

        public AuraVisualCanvas()
        {
            Theme = "crimson";
            WallpaperOpacity = 0.24;
            EffectLevel = 3;
            IntroDuration = 7.2;
            Subtitle1 = "Where twin stars align, my blades carve a new horizon.";
            Subtitle2 = "Ready to rewrite the universe?";
            IsHitTestVisible = false;
            SnapsToDevicePixels = true;
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);

            LoadGoddessAssets();
            InitStarsAndStream();
        }

        private void LoadGoddessAssets()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string assetsDir = Path.Combine(baseDir, "assets");
            _crimsonLineart = TryLoadImage(Path.Combine(assetsDir, "crimson_lineart.png"));
            _crimsonColor = TryLoadImage(Path.Combine(assetsDir, "crimson_goddess.png"));
            _swordLineart = TryLoadImage(Path.Combine(assetsDir, "sword_lineart.png"));
            _swordColor = TryLoadImage(Path.Combine(assetsDir, "sword_goddess.png"));
            _horizonLineart = TryLoadImage(Path.Combine(assetsDir, "horizon_lineart.png"));
            _horizonColor = TryLoadImage(Path.Combine(assetsDir, "horizon_main.png"));
        }

        private static BitmapImage TryLoadImage(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch { return null; }
        }

        private void InitStarsAndStream()
        {
            _stars.Clear();
            _flowMotes.Clear();

            Color[] starPalette = new Color[]
            {
                Color.FromRgb(255, 255, 255),
                Color.FromRgb(224, 242, 254),
                Color.FromRgb(191, 219, 254),
                Color.FromRgb(221, 214, 254),
                Color.FromRgb(254, 226, 226)
            };

            for (int i = 0; i < 150; i++)
            {
                double sz = 0.6 + _rng.NextDouble() * 1.35;
                bool isBright = i < 20;
                if (isBright) sz = 1.35 + _rng.NextDouble() * 0.65;

                _stars.Add(new StarParticle
                {
                    X = _rng.NextDouble(),
                    Y = _rng.NextDouble(),
                    Size = sz,
                    SpeedY = -(0.0025 + _rng.NextDouble() * 0.010),
                    SpeedX = (_rng.NextDouble() - 0.5) * 0.004,
                    Phase = _rng.NextDouble() * Math.PI * 2,
                    TwinkleSpeed = 1.2 + _rng.NextDouble() * 3.0,
                    HasSpike = isBright,
                    Color = starPalette[_rng.Next(starPalette.Length)]
                });
            }

            Color[] streamPalette = new Color[]
            {
                Color.FromRgb(224, 242, 254),
                Color.FromRgb(191, 219, 254),
                Color.FromRgb(196, 181, 253),
                Color.FromRgb(255, 255, 255),
                Color.FromRgb(253, 230, 138)
            };

            for (int i = 0; i < 160; i++)
            {
                // Gaussian-like perpendicular spread for Milky Way band
                double u1 = (_rng.NextDouble() + _rng.NextDouble() + _rng.NextDouble()) / 3.0 - 0.5;
                _flowMotes.Add(new FlowMote
                {
                    Progress = _rng.NextDouble(),
                    Offset = u1 * 0.42,
                    Speed = 0.012 + _rng.NextDouble() * 0.026,
                    Size = 0.7 + _rng.NextDouble() * 1.7,
                    Phase = _rng.NextDouble() * Math.PI * 2,
                    Color = streamPalette[_rng.Next(streamPalette.Length)]
                });
            }
        }

        public void Step(double dt)
        {
            TotalElapsed += dt;
            double speedMult = 0.72 + EffectLevel * 0.22;

            for (int i = 0; i < _stars.Count; i++)
            {
                var s = _stars[i];
                s.Y += s.SpeedY * dt * speedMult;
                s.X += s.SpeedX * dt * speedMult;
                if (s.Y < -0.02) { s.Y = 1.02; s.X = _rng.NextDouble(); }
                if (s.X < -0.02) s.X = 1.02;
                if (s.X > 1.02) s.X = -0.02;
                _stars[i] = s;
            }

            for (int i = 0; i < _flowMotes.Count; i++)
            {
                var m = _flowMotes[i];
                m.Progress += m.Speed * dt * speedMult;
                if (m.Progress > 1.06) m.Progress = -0.06;
                _flowMotes[i] = m;
            }

            int maxMeteors = 1 + (EffectLevel >= 3 ? 2 : 1);
            double meteorRate = 0.18 + EffectLevel * 0.16;
            if (_meteors.Count < maxMeteors && _rng.NextDouble() < dt * meteorRate)
            {
                string th = (Theme ?? "crimson").ToLowerInvariant();
                Color tint = th == "crimson"
                    ? (_rng.NextDouble() < 0.55 ? Color.FromRgb(251, 113, 133) : Color.FromRgb(226, 232, 240))
                    : (th == "moonlight"
                        ? (_rng.NextDouble() < 0.55 ? Color.FromRgb(251, 191, 36) : Color.FromRgb(147, 197, 253))
                        : (_rng.NextDouble() < 0.65 ? Color.FromRgb(186, 230, 253) : Color.FromRgb(224, 231, 255)));

                _meteors.Add(new ShootingStar
                {
                    X = 0.22 + _rng.NextDouble() * 0.76,
                    Y = 0.02 + _rng.NextDouble() * 0.34,
                    Vx = -(0.24 + _rng.NextDouble() * 0.20),
                    Vy = 0.12 + _rng.NextDouble() * 0.10,
                    Life = 0,
                    MaxLife = 0.85 + _rng.NextDouble() * 0.55,
                    Tint = tint
                });
            }

            for (int i = _meteors.Count - 1; i >= 0; i--)
            {
                var m = _meteors[i];
                m.X += m.Vx * dt;
                m.Y += m.Vy * dt;
                m.Life += dt;
                if (m.Life >= m.MaxLife) _meteors.RemoveAt(i);
                else _meteors[i] = m;
            }

            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 1 || h <= 1) return;

            string theme = (Theme ?? "crimson").ToLowerInvariant();
            if (IsIntroPlaying)
            {
                if (theme == "twinstars") RenderTwinStarsIntro(dc, w, h);
                else if (theme == "moonlight") RenderHorizonIntro(dc, w, h);
                else if (theme == "aurora") RenderMilkyWayIntro(dc, w, h);
                else RenderCrimsonIntro(dc, w, h);
            }
            else
            {
                if (theme == "twinstars") RenderTwinStarsWallpaper(dc, w, h);
                else if (theme == "moonlight") RenderHorizonWallpaper(dc, w, h);
                else if (theme == "aurora") RenderMilkyWayWallpaper(dc, w, h);
                else RenderCrimsonWallpaper(dc, w, h);
            }
        }

        // =========================================================================
        // THEME 1: CRIMSON HEART GODDESS (绯瞳动漫女神)
        // =========================================================================
        private void RenderCrimsonIntro(DrawingContext dc, double w, double h)
        {
            double t = IntroElapsed;
            double dur = IntroDuration; // 7.2s
            double cx = w * 0.5;
            double scale = Math.Min(w, h) / 720.0;

            double dissolve = t > 6.0 ? Clamp01((t - 6.0) / (dur - 6.0)) : 0.0;
            double bgAlpha = 1.0 - SmoothStep(dissolve);
            double introMaster = 1.0 - SmoothStep(dissolve) * (1.0 - WallpaperOpacity);

            if (bgAlpha > 0.005)
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(ToByte(bgAlpha * 0.98), 4, 4, 10)), null, new Rect(0, 0, w, h));
            }

            double slitP = SmoothStep(Clamp01(t / 1.95));
            double bloom = SmoothStep(Clamp01((t - 1.90) / 1.0));
            double zoom = 1.0 + 0.055 * SmoothStep(Clamp01(t / 6.8));

            if (_crimsonLineart != null && bloom < 0.98 && bgAlpha > 0.01)
            {
                double lineOpacity = (1.0 - bloom * 0.85) * bgAlpha;
                Rect imgRect = ComputeCoverRect(_crimsonLineart.PixelWidth, _crimsonLineart.PixelHeight, w, h, zoom, 0, 0);

                double slitCenterY = h * 0.52;
                double halfSlit = (h * 0.58) * slitP;
                double yTop = Math.Max(0, slitCenterY - halfSlit);
                double yBot = Math.Min(h, slitCenterY + halfSlit);

                dc.PushClip(new RectangleGeometry(new Rect(0, yTop, w, Math.Max(1, yBot - yTop))));
                dc.PushOpacity(lineOpacity);
                dc.DrawImage(_crimsonLineart, imgRect);
                dc.Pop();
                dc.Pop();

                if (slitP > 0.02 && slitP < 0.96)
                {
                    DrawTaperedMetallicSlash(dc, new Point(w * 0.08, yTop), new Point(w * 0.92, yTop), 3.6 * scale, lineOpacity * 0.9, Color.FromRgb(244, 63, 94));
                    DrawTaperedMetallicSlash(dc, new Point(w * 0.08, yBot), new Point(w * 0.92, yBot), 3.6 * scale, lineOpacity * 0.9, Color.FromRgb(244, 63, 94));
                }
            }

            if (_crimsonColor != null && bloom > 0.005)
            {
                Rect imgRect = ComputeCoverRect(_crimsonColor.PixelWidth, _crimsonColor.PixelHeight, w, h, zoom, 0, 0);
                dc.PushOpacity(bloom * introMaster);
                dc.DrawImage(_crimsonColor, imgRect);
                dc.Pop();

                double beat = BeatPulse(t);
                double eyeAlpha = bloom * (1.0 - SmoothStep(dissolve));
                Point leftHeart = MapImagePoint(imgRect, 0.4631, 0.7030);
                Point rightHeart = MapImagePoint(imgRect, 0.8215, 0.5363);

                RenderCrimsonHeartPupilGlow(dc, leftHeart, 34 * scale, eyeAlpha, beat);
                RenderCrimsonHeartPupilGlow(dc, rightHeart, 29 * scale, eyeAlpha, beat);
            }

            DrawStars(dc, w, h, (0.3 + 0.7 * bloom) * introMaster, true);

            double slashP = SmoothStep(Clamp01((t - 4.5) / 0.50));
            if (slashP > 0.01)
            {
                double sAlpha = (1.0 - SmoothStep(dissolve)) * (1.0 - SmoothStep(Clamp01((t - 5.65) / 0.45)));
                if (sAlpha > 0.01)
                {
                    double span = w * 0.44 * slashP;
                    double sy = h * 0.54;
                    DrawTaperedMetallicSlash(dc,
                        new Point(cx - span, sy + span * 0.20),
                        new Point(cx + span, sy - span * 0.20),
                        7.5 * scale, sAlpha * 0.92, Color.FromRgb(251, 113, 133));

                    double flashPeak = Math.Exp(-Math.Pow((t - 4.82) / 0.36, 2.0));
                    DrawOpticalStarFlare(dc, cx, sy, (68 + 95 * flashPeak) * scale, (0.55 + 0.45 * flashPeak) * sAlpha, Color.FromRgb(253, 164, 175), true);
                }
            }

            double sub1Alpha = SmoothStep(Clamp01((t - 2.2) / 0.55)) * (1.0 - SmoothStep(Clamp01((t - 4.25) / 0.45)));
            if (sub1Alpha > 0.01 && !string.IsNullOrWhiteSpace(Subtitle1))
            {
                DrawCalligraphicSubtitle(dc, w, h * 0.82, Subtitle1, sub1Alpha, 26 * scale, Color.FromRgb(251, 113, 133));
            }

            double sub2Alpha = SmoothStep(Clamp01((t - 4.7) / 0.50)) * (1.0 - SmoothStep(Clamp01((t - 6.1) / 0.50)));
            if (sub2Alpha > 0.01 && !string.IsNullOrWhiteSpace(Subtitle2))
            {
                DrawCalligraphicSubtitle(dc, w, h * 0.82, Subtitle2, sub2Alpha, 29 * scale, Color.FromRgb(253, 164, 175));
            }
        }

        private void RenderCrimsonWallpaper(DrawingContext dc, double w, double h)
        {
            double op = WallpaperOpacity;
            if (op <= 0.005) return;

            double t = TotalElapsed;
            double levelFactor = 0.65 + EffectLevel * 0.22;
            double scale = Math.Min(w, h) / 720.0;

            if (_crimsonColor != null)
            {
                double floatX = Math.Cos(t * 0.38) * 5.0;
                double floatY = Math.Sin(t * 0.62) * 6.0;
                double zoom = 1.035 + 0.010 * Math.Sin(t * 0.45);
                Rect imgRect = ComputeCoverRect(_crimsonColor.PixelWidth, _crimsonColor.PixelHeight, w, h, zoom, floatX, floatY);

                dc.PushOpacity(op * 1.15);
                dc.DrawImage(_crimsonColor, imgRect);
                dc.Pop();

                double beat = BeatPulse(t);
                double glowAlpha = Math.Min(1.0, op * (1.2 + 0.4 * EffectLevel));
                Point leftHeart = MapImagePoint(imgRect, 0.4631, 0.7030);
                Point rightHeart = MapImagePoint(imgRect, 0.8215, 0.5363);

                RenderCrimsonHeartPupilGlow(dc, leftHeart, 28 * scale, glowAlpha, beat);
                RenderCrimsonHeartPupilGlow(dc, rightHeart, 24 * scale, glowAlpha, beat);
            }

            DrawStars(dc, w, h, Math.Min(1.0, op * 2.2 * levelFactor), true);
        }

        private void RenderCrimsonHeartPupilGlow(DrawingContext dc, Point center, double radius, double alpha, double beat)
        {
            if (alpha <= 0.01) return;
            double intensity = alpha * (0.42 + 0.58 * beat);

            DrawRadialGlow(dc, center.X, center.Y, radius * (1.1 + 0.25 * beat), radius * (1.1 + 0.25 * beat),
                Color.FromArgb(ToByte(intensity * 0.55), 251, 113, 133),
                Color.FromArgb(ToByte(intensity * 0.22), 225, 29, 72),
                Color.FromArgb(0, 0, 0, 0));

            DrawGlowingHeartOutline(dc, center.X, center.Y, radius * (0.36 + 0.06 * beat), intensity * 0.92);

            DrawOpticalStarFlare(dc, center.X + radius * 0.42, center.Y - radius * 0.22,
                radius * (0.52 + 0.22 * beat), intensity * 0.85, Color.FromRgb(255, 228, 230), false);
        }

        // =========================================================================
        // THEME 2: 4K STAR BLADE GODDESS (苍星持剑女神)
        // =========================================================================
        private void RenderTwinStarsIntro(DrawingContext dc, double w, double h)
        {
            double t = IntroElapsed;
            double dur = IntroDuration; // 7.5s
            double cx = w * 0.5;
            double scale = Math.Min(w, h) / 720.0;

            double dissolve = t > 6.3 ? Clamp01((t - 6.3) / (dur - 6.3)) : 0.0;
            double bgAlpha = 1.0 - SmoothStep(dissolve);
            double introMaster = 1.0 - SmoothStep(dissolve) * (1.0 - WallpaperOpacity);

            if (bgAlpha > 0.005)
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(ToByte(bgAlpha * 0.98), 4, 6, 14)), null, new Rect(0, 0, w, h));
            }

            double scanP = SmoothStep(Clamp01(t / 2.05));
            double bloom = SmoothStep(Clamp01((t - 2.0) / 1.05));
            double zoom = 1.0 + 0.05 * SmoothStep(Clamp01(t / 7.0));

            if (_swordLineart != null && bloom < 0.98 && bgAlpha > 0.01)
            {
                double lineOpacity = (1.0 - bloom * 0.85) * bgAlpha;
                Rect imgRect = ComputeCoverRect(_swordLineart.PixelWidth, _swordLineart.PixelHeight, w, h, zoom, 0, 0);

                double revealH = h * scanP;
                dc.PushClip(new RectangleGeometry(new Rect(0, 0, w, revealH)));
                dc.PushOpacity(lineOpacity);
                dc.DrawImage(_swordLineart, imgRect);
                dc.Pop();
                dc.Pop();

                if (scanP > 0.02 && scanP < 0.98)
                {
                    DrawTaperedMetallicSlash(dc, new Point(w * 0.12, revealH), new Point(w * 0.88, revealH), 3.6 * scale, lineOpacity * 0.9, Color.FromRgb(125, 211, 252));
                }
            }

            if (_swordColor != null && bloom > 0.005)
            {
                Rect imgRect = ComputeCoverRect(_swordColor.PixelWidth, _swordColor.PixelHeight, w, h, zoom, 0, 0);
                dc.PushOpacity(bloom * introMaster);
                dc.DrawImage(_swordColor, imgRect);
                dc.Pop();

                double vAlpha = bloom * (1.0 - SmoothStep(dissolve));
                Point swordTop = MapImagePoint(imgRect, 0.8785, 0.03);
                Point swordFlarePt = MapImagePoint(imgRect, 0.8785, 0.1805);
                Point swordHilt = MapImagePoint(imgRect, 0.8785, 0.80);

                double travel = SmoothStep(Clamp01((t - 2.2) / 1.1));
                Point gleamPt = new Point(
                    swordHilt.X + (swordFlarePt.X - swordHilt.X) * travel,
                    swordHilt.Y + (swordFlarePt.Y - swordHilt.Y) * travel);

                DrawTaperedMetallicSlash(dc, swordTop, swordHilt, 4.0 * scale, vAlpha * 0.78, Color.FromRgb(147, 197, 253));
                DrawOpticalStarFlare(dc, gleamPt.X, gleamPt.Y, (55 + 35 * travel) * scale, vAlpha * 0.95, Color.FromRgb(186, 230, 253), true);
            }

            DrawStars(dc, w, h, (0.35 + 0.65 * bloom) * introMaster, true);

            double hSlash = SmoothStep(Clamp01((t - 4.7) / 0.50));
            if (hSlash > 0.01)
            {
                double sAlpha = (1.0 - SmoothStep(dissolve)) * (1.0 - SmoothStep(Clamp01((t - 5.9) / 0.45)));
                if (sAlpha > 0.01)
                {
                    double span = w * 0.44 * hSlash;
                    double sy = h * 0.52;
                    DrawTaperedMetallicSlash(dc, new Point(cx - span, sy), new Point(cx + span, sy), 6.5 * scale, sAlpha * 0.90, Color.FromRgb(186, 230, 253));

                    double flashPeak = Math.Exp(-Math.Pow((t - 5.0) / 0.36, 2.0));
                    DrawOpticalStarFlare(dc, cx, sy, (65 + 95 * flashPeak) * scale, (0.55 + 0.45 * flashPeak) * sAlpha, Color.FromRgb(191, 219, 254), true);
                }
            }

            double sub1Alpha = SmoothStep(Clamp01((t - 2.2) / 0.55)) * (1.0 - SmoothStep(Clamp01((t - 4.35) / 0.45)));
            if (sub1Alpha > 0.01 && !string.IsNullOrWhiteSpace(Subtitle1))
            {
                DrawCalligraphicSubtitle(dc, w, h * 0.82, Subtitle1, sub1Alpha, 26 * scale, Color.FromRgb(125, 211, 252));
            }

            double sub2Alpha = SmoothStep(Clamp01((t - 4.8) / 0.50)) * (1.0 - SmoothStep(Clamp01((t - 6.2) / 0.50)));
            if (sub2Alpha > 0.01 && !string.IsNullOrWhiteSpace(Subtitle2))
            {
                DrawCalligraphicSubtitle(dc, w, h * 0.82, Subtitle2, sub2Alpha, 29 * scale, Color.FromRgb(192, 132, 252));
            }
        }

        private void RenderTwinStarsWallpaper(DrawingContext dc, double w, double h)
        {
            double op = WallpaperOpacity;
            if (op <= 0.005) return;

            double t = TotalElapsed;
            double levelFactor = 0.65 + EffectLevel * 0.22;
            double breath = 0.84 + 0.16 * Math.Sin(t * 0.95);
            double scale = Math.Min(w, h) / 720.0;

            if (_swordColor != null)
            {
                double floatY = Math.Sin(t * 0.62) * 5.0;
                double floatX = Math.Cos(t * 0.38) * 4.0;
                double zoom = 1.03 + 0.008 * Math.Sin(t * 0.48);
                Rect imgRect = ComputeCoverRect(_swordColor.PixelWidth, _swordColor.PixelHeight, w, h, zoom, floatX, floatY);

                dc.PushOpacity(op * 1.15);
                dc.DrawImage(_swordColor, imgRect);
                dc.Pop();

                Point flarePt = MapImagePoint(imgRect, 0.8785, 0.1805);
                Point swordTop = MapImagePoint(imgRect, 0.8785, 0.03);
                Point swordHilt = MapImagePoint(imgRect, 0.8785, 0.78);
                double glintAlpha = Math.Min(1.0, op * (1.15 + 0.3 * EffectLevel) * breath);

                DrawTaperedMetallicSlash(dc, swordTop, swordHilt, 3.0 * scale, glintAlpha * 0.65, Color.FromRgb(147, 197, 253));
                DrawOpticalStarFlare(dc, flarePt.X, flarePt.Y, 54 * scale * breath, glintAlpha, Color.FromRgb(186, 230, 253), true);
            }

            DrawStars(dc, w, h, Math.Min(1.0, op * 2.2 * levelFactor), true);
        }

        // =========================================================================
        // THEME 3: PURE MILKY WAY FLOW (纯粹流光星河 — Refined Luxury Cosmos)
        // =========================================================================
        private void RenderMilkyWayIntro(DrawingContext dc, double w, double h)
        {
            double t = IntroElapsed;
            double dur = 5.6;
            double dissolve = t > 4.4 ? Clamp01((t - 4.4) / (dur - 4.4)) : 0.0;
            double bgAlpha = 1.0 - SmoothStep(dissolve);
            double master = 1.0 - SmoothStep(dissolve) * (1.0 - WallpaperOpacity);
            double scale = Math.Min(w, h) / 720.0;

            if (bgAlpha > 0.005)
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(ToByte(bgAlpha * 0.97), 4, 6, 14)), null, new Rect(0, 0, w, h));
            }

            DrawMilkyWayStream(dc, w, h, master * 1.1);
            DrawConstellationFilaments(dc, w, h, master * 0.85);
            DrawStars(dc, w, h, master, true);

            double subAlpha = SmoothStep(Clamp01((t - 0.65) / 0.8)) * (1.0 - SmoothStep(Clamp01((t - 4.1) / 0.6)));
            if (subAlpha > 0.01)
            {
                DrawCalligraphicSubtitle(dc, w, h * 0.48, "Antigravity", subAlpha, 44 * scale, Color.FromRgb(186, 230, 253));
                DrawCalligraphicSubtitle(dc, w, h * 0.58, Subtitle2, subAlpha * 0.88, 22 * scale, Color.FromRgb(196, 181, 253));
            }
        }

        private void RenderMilkyWayWallpaper(DrawingContext dc, double w, double h)
        {
            double op = WallpaperOpacity;
            if (op <= 0.005) return;
            double levelFactor = 0.65 + EffectLevel * 0.25;

            DrawMilkyWayStream(dc, w, h, op * 1.45 * levelFactor);
            DrawConstellationFilaments(dc, w, h, op * 1.15 * levelFactor);
            DrawStars(dc, w, h, Math.Min(1.0, op * 2.5 * levelFactor), true);
        }

        private void DrawMilkyWayStream(DrawingContext dc, double w, double h, double alpha)
        {
            if (alpha <= 0.01) return;
            double t = TotalElapsed;

            // Whisper-soft diagonal cosmic nebula veil along the Milky Way river
            for (int k = 0; k < 3; k++)
            {
                double x = w * (0.20 + k * 0.30);
                double y = h * (0.72 - k * 0.24 + 0.03 * Math.Sin(t * 0.4 + k));
                DrawRadialGlow(dc, x, y, w * 0.34, h * 0.24,
                    Color.FromArgb(ToByte(alpha * 0.14), 96, 165, 250),
                    Color.FromArgb(ToByte(alpha * 0.06), 139, 92, 246),
                    Color.FromArgb(0, 0, 0, 0));
            }

            int count = Math.Min(_flowMotes.Count, 70 + EffectLevel * 22);
            for (int i = 0; i < count; i++)
            {
                var m = _flowMotes[i];
                double nx = m.Progress;
                if (nx < -0.02 || nx > 1.02) continue;

                // Smooth harmonic S-curve flowing diagonally bottom-left -> top-right
                double streamY = 0.80 - 0.58 * nx + 0.055 * Math.Sin(nx * 5.2 + t * 0.35);
                double ny = streamY + m.Offset + 0.018 * Math.Cos(t * 0.6 + m.Phase);
                if (ny < -0.02 || ny > 1.02) continue;

                double edgeFade = Math.Sin(Clamp01(nx) * Math.PI);
                double twinkle = 0.45 + 0.55 * Math.Sin(t * 2.0 + m.Phase);
                byte a = ToByte(alpha * edgeFade * twinkle * 0.90);
                if (a < 3) continue;

                dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(a, m.Color.R, m.Color.G, m.Color.B)), null, new Point(nx * w, ny * h), m.Size, m.Size);
            }
        }

        private void DrawConstellationFilaments(DrawingContext dc, double w, double h, double alpha)
        {
            if (alpha <= 0.01) return;
            // Connect nearby bright stars (first 20 stars) with whisper-thin silver constellation lines
            int brightCount = Math.Min(20, _stars.Count);
            for (int i = 0; i < brightCount; i++)
            {
                for (int j = i + 1; j < brightCount; j++)
                {
                    double dx = _stars[i].X - _stars[j].X;
                    double dy = _stars[i].Y - _stars[j].Y;
                    double d2 = dx * dx + dy * dy;
                    if (d2 < 0.019) // distance < ~0.138
                    {
                        double strength = 1.0 - Math.Sqrt(d2) / 0.138;
                        byte a = ToByte(alpha * strength * 0.34);
                        if (a < 2) continue;
                        dc.DrawLine(
                            new Pen(new SolidColorBrush(Color.FromArgb(a, 191, 219, 254)), 0.65),
                            new Point(_stars[i].X * w, _stars[i].Y * h),
                            new Point(_stars[j].X * w, _stars[j].Y * h));
                    }
                }
            }
        }

        // =========================================================================
        // THEME 4: EVENT HORIZON SINGULARITY (黑洞视界 · 黄金奇点)
        // =========================================================================
        private void RenderHorizonIntro(DrawingContext dc, double w, double h)
        {
            double t = IntroElapsed;
            double dur = IntroDuration; // 7.4s
            double cx = w * 0.5;
            double cy = h * 0.45;
            double scale = Math.Min(w, h) / 720.0;

            double dissolve = t > 6.2 ? Clamp01((t - 6.2) / (dur - 6.2)) : 0.0;
            double bgAlpha = 1.0 - SmoothStep(dissolve);
            double introMaster = 1.0 - SmoothStep(dissolve) * (1.0 - WallpaperOpacity);

            if (bgAlpha > 0.005)
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(ToByte(bgAlpha * 0.98), 4, 6, 14)), null, new Rect(0, 0, w, h));
            }

            // 1. Expanding circular Event Horizon iris reveal of lineart (0.0s -> 2.1s)
            double irisP = SmoothStep(Clamp01(t / 2.05));
            double bloom = SmoothStep(Clamp01((t - 1.95) / 1.1));
            double zoom = 1.0 + 0.055 * SmoothStep(Clamp01(t / 7.0));

            if (_horizonLineart != null && bloom < 0.98 && bgAlpha > 0.01)
            {
                double lineOpacity = (1.0 - bloom * 0.85) * bgAlpha;
                Rect imgRect = ComputeCoverRect(_horizonLineart.PixelWidth, _horizonLineart.PixelHeight, w, h, zoom, 0, 0);
                double irisR = Math.Max(w, h) * 0.68 * irisP;

                dc.PushClip(new EllipseGeometry(new Point(cx, cy), Math.Max(1, irisR), Math.Max(1, irisR)));
                dc.PushOpacity(lineOpacity);
                dc.DrawImage(_horizonLineart, imgRect);
                dc.Pop();
                dc.Pop();

                if (irisP > 0.04 && irisP < 0.95)
                {
                    dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(ToByte(lineOpacity * 0.75), 251, 191, 36)), 2.2 * scale), new Point(cx, cy), irisR, irisR);
                }
            }

            // 2. Full 4K Gargantua Black Hole & Relativistic Rotating Photon Ring
            if (_horizonColor != null && bloom > 0.005)
            {
                Rect imgRect = ComputeCoverRect(_horizonColor.PixelWidth, _horizonColor.PixelHeight, w, h, zoom, 0, 0);
                dc.PushOpacity(bloom * introMaster);
                dc.DrawImage(_horizonColor, imgRect);
                dc.Pop();

                Point bhCenter = MapImagePoint(imgRect, 0.50, 0.45);
                double ringR = imgRect.Height * 0.138;
                double arcAlpha = bloom * (1.0 - SmoothStep(dissolve));
                DrawRelativisticPhotonArcs(dc, bhCenter.X, bhCenter.Y, ringR, arcAlpha);
            }

            DrawStars(dc, w, h, (0.3 + 0.7 * bloom) * introMaster, true);

            // 3. Gravitational Lensing Flash (4.6s -> 6.2s)
            double flareP = SmoothStep(Clamp01((t - 4.6) / 0.55));
            if (flareP > 0.01)
            {
                double fAlpha = (1.0 - SmoothStep(dissolve)) * (1.0 - SmoothStep(Clamp01((t - 5.9) / 0.45)));
                if (fAlpha > 0.01)
                {
                    double span = w * 0.46 * flareP;
                    DrawTaperedMetallicSlash(dc, new Point(cx - span, cy), new Point(cx + span, cy), 5.5 * scale, fAlpha * 0.88, Color.FromRgb(251, 191, 36));
                    DrawOpticalStarFlare(dc, cx, cy, 82 * scale * flareP, fAlpha * 0.9, Color.FromRgb(253, 230, 138), true);
                }
            }

            double sub1Alpha = SmoothStep(Clamp01((t - 2.2) / 0.55)) * (1.0 - SmoothStep(Clamp01((t - 4.35) / 0.45)));
            if (sub1Alpha > 0.01 && !string.IsNullOrWhiteSpace(Subtitle1))
            {
                DrawCalligraphicSubtitle(dc, w, h * 0.82, Subtitle1, sub1Alpha, 26 * scale, Color.FromRgb(251, 191, 36));
            }

            double sub2Alpha = SmoothStep(Clamp01((t - 4.75) / 0.50)) * (1.0 - SmoothStep(Clamp01((t - 6.2) / 0.50)));
            if (sub2Alpha > 0.01 && !string.IsNullOrWhiteSpace(Subtitle2))
            {
                DrawCalligraphicSubtitle(dc, w, h * 0.82, Subtitle2, sub2Alpha, 29 * scale, Color.FromRgb(147, 197, 253));
            }
        }

        private void RenderHorizonWallpaper(DrawingContext dc, double w, double h)
        {
            double op = WallpaperOpacity;
            if (op <= 0.005) return;

            double t = TotalElapsed;
            double levelFactor = 0.65 + EffectLevel * 0.22;

            if (_horizonColor != null)
            {
                double floatY = Math.Sin(t * 0.45) * 4.5;
                double floatX = Math.Cos(t * 0.30) * 3.5;
                double zoom = 1.03 + 0.010 * Math.Sin(t * 0.38);
                Rect imgRect = ComputeCoverRect(_horizonColor.PixelWidth, _horizonColor.PixelHeight, w, h, zoom, floatX, floatY);

                dc.PushOpacity(op * 1.18);
                dc.DrawImage(_horizonColor, imgRect);
                dc.Pop();

                Point bhCenter = MapImagePoint(imgRect, 0.50, 0.45);
                double ringR = imgRect.Height * 0.138;
                DrawRelativisticPhotonArcs(dc, bhCenter.X, bhCenter.Y, ringR, Math.Min(1.0, op * (1.25 + 0.3 * EffectLevel)));
            }

            DrawStars(dc, w, h, Math.Min(1.0, op * 2.2 * levelFactor), true);
        }

        private void DrawRelativisticPhotonArcs(DrawingContext dc, double cx, double cy, double r, double alpha)
        {
            if (alpha <= 0.01 || r <= 5) return;
            double t = TotalElapsed;

            // Orbiting relativistic golden-amber & sapphire-ice photon arcs around the black hole
            for (int k = 0; k < 2; k++)
            {
                double baseDeg = (t * (k == 0 ? 34.0 : -24.0) + k * 180.0) % 360.0;
                double sweepDeg = 105.0;
                Color c = k == 0 ? Color.FromRgb(253, 224, 71) : Color.FromRgb(125, 211, 252);

                var geo = new StreamGeometry();
                using (var ctx = geo.Open())
                {
                    int steps = 28;
                    for (int i = 0; i <= steps; i++)
                    {
                        double rad = (baseDeg + sweepDeg * i / steps) * Math.PI / 180.0;
                        Point pt = new Point(cx + Math.Cos(rad) * r, cy + Math.Sin(rad) * r);
                        if (i == 0) ctx.BeginFigure(pt, false, false);
                        else ctx.LineTo(pt, true, true);
                    }
                }
                geo.Freeze();

                dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.28), c.R, c.G, c.B)), 6.0) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, geo);
                dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.85), 255, 255, 255)), 1.5) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, geo);
            }
        }

        // =========================================================================
        // SHARED HIGH-PRECISION TYPOGRAPHY, BLADE & STARFIELD HELPERS
        // =========================================================================
        private void DrawCalligraphicSubtitle(DrawingContext dc, double w, double y, string text, double alpha, double fontSize, Color accent)
        {
            if (alpha <= 0.01 || string.IsNullOrEmpty(text)) return;
            // Script/calligraphic faces have smaller x-height, so scale up for regal presence
            double clampedSize = Math.Max(22, Math.Min(64, fontSize * 1.42));

            // Royal ornate English calligraphy (Vivaldi -> French Script MT -> Brush Script MT -> STXingkai)
            // Use FontStyles.Normal so inherently cursive TTFs are rendered natively without fallback
            var tf = new Typeface(
                new FontFamily("Vivaldi, French Script MT, Brush Script MT, STXingkai, Gabriola, Lucida Calligraphy, Georgia"),
                FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

            var shadowFt = new FormattedText(
                text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                tf, clampedSize, new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.92), 2, 6, 20)), 1.0);
            double x = (w - shadowFt.Width) * 0.5;
            dc.DrawText(shadowFt, new Point(x + 2.8, y + 2.8));

            // Soft chromatic halo behind ornate calligraphic strokes
            var glowFt = new FormattedText(
                text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                tf, clampedSize, new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.48), accent.R, accent.G, accent.B)), 1.0);
            dc.DrawText(glowFt, new Point(x - 1.1, y));
            dc.DrawText(glowFt, new Point(x + 1.1, y));
            dc.DrawText(glowFt, new Point(x, y - 0.8));

            // Luminous pearl-silver metallic gradient calligraphic ink core
            var inkBrush = new LinearGradientBrush(
                Color.FromArgb(ToByte(alpha), 255, 255, 255),
                Color.FromArgb(ToByte(alpha * 0.94),
                    (byte)Math.Min(255, 210 + accent.R / 6),
                    (byte)Math.Min(255, 215 + accent.G / 6),
                    (byte)Math.Min(255, 230 + accent.B / 6)),
                new Point(0, 0), new Point(0, 1));
            var mainFt = new FormattedText(
                text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                tf, clampedSize, inkBrush, 1.0);
            dc.DrawText(mainFt, new Point(x, y));

            // Delicate flanking hairline flourish lines (--- * ---)
            double midY = y + shadowFt.Height * 0.58;
            double wingLen = Math.Min(95, Math.Max(32, (w - shadowFt.Width) * 0.14));
            if (x > wingLen + 28)
            {
                DrawTaperedMetallicSlash(dc, new Point(x - 20 - wingLen, midY), new Point(x - 18, midY), 1.6, alpha * 0.72, accent);
                DrawTaperedMetallicSlash(dc, new Point(x + shadowFt.Width + 18, midY), new Point(x + shadowFt.Width + 20 + wingLen, midY), 1.6, alpha * 0.72, accent);
            }
        }

        private void DrawTaperedMetallicSlash(DrawingContext dc, Point p1, Point p2, double maxThickness, double alpha, Color glowTint)
        {
            if (alpha <= 0.01) return;
            double dx = p2.X - p1.X;
            double dy = p2.Y - p1.Y;
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 2.0) return;

            double nx = -dy / len;
            double ny = dx / len;
            Point mid = new Point((p1.X + p2.X) * 0.5, (p1.Y + p2.Y) * 0.5);

            DrawDiamondPolygon(dc, p1, p2, mid, nx, ny, maxThickness * 2.2,
                new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.22), glowTint.R, glowTint.G, glowTint.B)));
            DrawDiamondPolygon(dc, p1, p2, mid, nx, ny, maxThickness * 0.95,
                new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.65), 226, 232, 240)));
            DrawDiamondPolygon(dc, p1, p2, mid, nx, ny, maxThickness * 0.34,
                new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.98), 255, 255, 255)));
        }

        private static void DrawDiamondPolygon(DrawingContext dc, Point p1, Point p2, Point mid, double nx, double ny, double halfWidth, Brush fill)
        {
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(p1, true, true);
                ctx.LineTo(new Point(mid.X + nx * halfWidth, mid.Y + ny * halfWidth), false, false);
                ctx.LineTo(p2, false, false);
                ctx.LineTo(new Point(mid.X - nx * halfWidth, mid.Y - ny * halfWidth), false, false);
            }
            geo.Freeze();
            dc.DrawGeometry(fill, null, geo);
        }

        private void DrawOpticalStarFlare(DrawingContext dc, double cx, double cy, double radius, double alpha, Color tint, bool withDiagonal)
        {
            if (alpha <= 0.01 || radius <= 1) return;

            DrawRadialGlow(dc, cx, cy, radius * 0.65, radius * 0.65,
                Color.FromArgb(ToByte(alpha * 0.85), 255, 255, 255),
                Color.FromArgb(ToByte(alpha * 0.30), tint.R, tint.G, tint.B),
                Color.FromArgb(0, 0, 0, 0));

            DrawNeedleStar(dc, cx, cy, radius, radius * 0.045,
                new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.55), tint.R, tint.G, tint.B)));
            DrawNeedleStar(dc, cx, cy, radius * 0.85, radius * 0.025,
                new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.98), 255, 255, 255)));

            if (withDiagonal)
            {
                dc.PushTransform(new RotateTransform(45, cx, cy));
                DrawNeedleStar(dc, cx, cy, radius * 0.45, radius * 0.022,
                    new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.72), 255, 255, 255)));
                dc.Pop();
            }
        }

        private static void DrawNeedleStar(DrawingContext dc, double cx, double cy, double r, double inner, Brush fill)
        {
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
            dc.DrawGeometry(fill, null, geo);
        }

        private void DrawGlowingHeartOutline(DrawingContext dc, double cx, double cy, double s, double alpha)
        {
            if (alpha <= 0.01) return;
            var geo = new StreamGeometry();
            using (var ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(cx, cy + s * 0.62), false, true);
                ctx.BezierTo(new Point(cx - s * 1.15, cy - s * 0.05), new Point(cx - s * 0.68, cy - s * 0.95), new Point(cx, cy - s * 0.28), true, true);
                ctx.BezierTo(new Point(cx + s * 0.68, cy - s * 0.95), new Point(cx + s * 1.15, cy - s * 0.05), new Point(cx, cy + s * 0.62), true, true);
            }
            geo.Freeze();

            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.45), 244, 63, 94)), 3.8), geo);
            dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.92), 255, 228, 230)), 1.25), geo);
        }

        private void DrawStars(DrawingContext dc, double w, double h, double masterAlpha, bool drawMeteors)
        {
            if (masterAlpha <= 0.01) return;
            double t = TotalElapsed;
            int starCount = Math.Min(_stars.Count, 58 + EffectLevel * 23);

            for (int i = 0; i < starCount; i++)
            {
                var s = _stars[i];
                double twinkle = 0.30 + 0.70 * (0.5 + 0.5 * Math.Sin(t * s.TwinkleSpeed + s.Phase));
                double aNorm = masterAlpha * twinkle * 0.92;
                byte a = ToByte(aNorm);
                if (a < 3) continue;

                double sx = s.X * w;
                double sy = s.Y * h;
                if (s.HasSpike && twinkle > 0.62)
                {
                    DrawNeedleStar(dc, sx, sy, s.Size * 4.2, s.Size * 0.26,
                        new SolidColorBrush(Color.FromArgb(ToByte(aNorm * 0.85), s.Color.R, s.Color.G, s.Color.B)));
                }
                else
                {
                    var brush = new SolidColorBrush(Color.FromArgb(a, s.Color.R, s.Color.G, s.Color.B));
                    dc.DrawEllipse(brush, null, new Point(sx, sy), s.Size, s.Size);
                }
            }

            if (drawMeteors)
            {
                for (int i = 0; i < _meteors.Count; i++)
                {
                    var m = _meteors[i];
                    double progress = m.Life / m.MaxLife;
                    double fade = Math.Sin(progress * Math.PI);
                    Point head = new Point(m.X * w, m.Y * h);
                    Point tail = new Point((m.X - m.Vx * 0.26) * w, (m.Y - m.Vy * 0.26) * h);
                    var grad = new LinearGradientBrush(
                        Color.FromArgb(ToByte(masterAlpha * fade * 0.96), 255, 255, 255),
                        Color.FromArgb(0, m.Tint.R, m.Tint.G, m.Tint.B),
                        head, tail);
                    grad.MappingMode = BrushMappingMode.Absolute;
                    dc.DrawLine(new Pen(grad, 1.8) { StartLineCap = PenLineCap.Round }, head, tail);
                    dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(ToByte(masterAlpha * fade), 255, 255, 255)), null, head, 1.9, 1.9);
                }
            }
        }

        private void DrawRadialGlow(DrawingContext dc, double cx, double cy, double rx, double ry, Color inner, Color mid, Color outer)
        {
            var brush = new RadialGradientBrush();
            brush.GradientStops.Add(new GradientStop(inner, 0.0));
            brush.GradientStops.Add(new GradientStop(mid, 0.45));
            brush.GradientStops.Add(new GradientStop(outer, 1.0));
            dc.DrawEllipse(brush, null, new Point(cx, cy), rx, ry);
        }

        private static Rect ComputeCoverRect(double imgW, double imgH, double viewW, double viewH, double zoom, double offsetX, double offsetY)
        {
            if (imgW <= 0 || imgH <= 0) return new Rect(0, 0, viewW, viewH);
            double scale = Math.Max(viewW / imgW, viewH / imgH) * zoom;
            double drawW = imgW * scale;
            double drawH = imgH * scale;
            double left = (viewW - drawW) * 0.5 + offsetX;
            double top = (viewH - drawH) * 0.5 + offsetY;
            return new Rect(left, top, drawW, drawH);
        }

        private static Point MapImagePoint(Rect imgRect, double nx, double ny)
        {
            return new Point(imgRect.Left + imgRect.Width * nx, imgRect.Top + imgRect.Height * ny);
        }

        private static double BeatPulse(double t)
        {
            double p = t % 1.35;
            double b1 = Math.Exp(-Math.Pow((p - 0.12) / 0.055, 2.0));
            double b2 = 0.72 * Math.Exp(-Math.Pow((p - 0.28) / 0.070, 2.0));
            return Math.Min(1.0, b1 + b2);
        }

        private static double Clamp01(double v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
        private static double SmoothStep(double x) { x = Clamp01(x); return x * x * (3.0 - 2.0 * x); }
        private static byte ToByte(double v) { int b = (int)(Clamp01(v) * 255.0); return (byte)(b < 0 ? 0 : (b > 255 ? 255 : b)); }
    }
}

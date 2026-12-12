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
        private readonly List<ShootingStar> _meteors = new List<ShootingStar>();
        private readonly Random _rng = new Random(42);

        private BitmapImage _crimsonLineart;
        private BitmapImage _crimsonColor;
        private BitmapImage _swordLineart;
        private BitmapImage _swordColor;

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

            LoadGoddessAssets();
            InitStars();
        }

        private void LoadGoddessAssets()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string assetsDir = Path.Combine(baseDir, "assets");
            _crimsonLineart = TryLoadImage(Path.Combine(assetsDir, "crimson_lineart.png"));
            _crimsonColor = TryLoadImage(Path.Combine(assetsDir, "crimson_goddess.png"));
            _swordLineart = TryLoadImage(Path.Combine(assetsDir, "sword_lineart.png"));
            _swordColor = TryLoadImage(Path.Combine(assetsDir, "sword_goddess.png"));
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

        private void InitStars()
        {
            _stars.Clear();
            Color[] starPalette = new Color[]
            {
                Color.FromRgb(255, 255, 255),
                Color.FromRgb(224, 242, 254),
                Color.FromRgb(191, 219, 254),
                Color.FromRgb(221, 214, 254),
                Color.FromRgb(254, 226, 226)
            };

            for (int i = 0; i < 140; i++)
            {
                double sz = 0.6 + _rng.NextDouble() * 1.4;
                bool isBright = i < 16;
                if (isBright) sz = 1.4 + _rng.NextDouble() * 0.6;

                _stars.Add(new StarParticle
                {
                    X = _rng.NextDouble(),
                    Y = _rng.NextDouble(),
                    Size = sz,
                    SpeedY = -(0.003 + _rng.NextDouble() * 0.011),
                    SpeedX = (_rng.NextDouble() - 0.5) * 0.005,
                    Phase = _rng.NextDouble() * Math.PI * 2,
                    TwinkleSpeed = 1.2 + _rng.NextDouble() * 3.0,
                    HasSpike = isBright,
                    Color = starPalette[_rng.Next(starPalette.Length)]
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

            int maxMeteors = 1 + (EffectLevel >= 3 ? 2 : 1);
            double meteorRate = 0.18 + EffectLevel * 0.16;
            if (_meteors.Count < maxMeteors && _rng.NextDouble() < dt * meteorRate)
            {
                bool isCrimson = (Theme ?? "crimson").Equals("crimson", StringComparison.OrdinalIgnoreCase);
                Color tint = isCrimson
                    ? (_rng.NextDouble() < 0.55 ? Color.FromRgb(251, 113, 133) : Color.FromRgb(226, 232, 240))
                    : (_rng.NextDouble() < 0.65 ? Color.FromRgb(186, 230, 253) : Color.FromRgb(224, 231, 255));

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
                else if (theme == "moonlight") RenderMoonlightIntro(dc, w, h);
                else if (theme == "aurora") RenderAuroraIntro(dc, w, h);
                else RenderCrimsonIntro(dc, w, h);
            }
            else
            {
                if (theme == "twinstars") RenderTwinStarsWallpaper(dc, w, h);
                else if (theme == "moonlight") RenderMoonlightWallpaper(dc, w, h);
                else if (theme == "aurora") RenderAuroraWallpaper(dc, w, h);
                else RenderCrimsonWallpaper(dc, w, h);
            }
        }

        // =========================================================================
        // THEME 1: CRIMSON HEART GODDESS (绯瞳动漫女神 — Flagship Default)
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

            // 1. Deep obsidian cinema backdrop
            if (bgAlpha > 0.005)
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(ToByte(bgAlpha * 0.98), 4, 4, 10)), null, new Rect(0, 0, w, h));
            }

            // 2. Phase 1 (0.0s -> 2.0s): Cinema horizontal eye-slit reveal of glowing Crimson Line-Art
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

            // 3. Phase 2 (1.9s -> 7.2s): Full-color Crimson Goddess with Live Heartbeat Pupils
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

            // 4. Crisp stars & slender meteors
            DrawStars(dc, w, h, (0.3 + 0.7 * bloom) * introMaster, true);

            // 5. Phase 3 (4.5s -> 6.0s): Razor-sharp diagonal metallic glint & optical star flare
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

            // 6. Cinematic Subtitles
            double sub1Alpha = SmoothStep(Clamp01((t - 2.2) / 0.55)) * (1.0 - SmoothStep(Clamp01((t - 4.25) / 0.45)));
            if (sub1Alpha > 0.01 && !string.IsNullOrWhiteSpace(Subtitle1))
            {
                DrawCinematicSubtitle(dc, w, h * 0.83, Subtitle1, sub1Alpha, 26 * scale);
            }

            double sub2Alpha = SmoothStep(Clamp01((t - 4.7) / 0.50)) * (1.0 - SmoothStep(Clamp01((t - 6.1) / 0.50)));
            if (sub2Alpha > 0.01 && !string.IsNullOrWhiteSpace(Subtitle2))
            {
                DrawCinematicSubtitle(dc, w, h * 0.83, Subtitle2, sub2Alpha, 28 * scale);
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

                // Synchronized Live2D-style lub-dub heartbeat glow on her heart pupils
                double beat = BeatPulse(t);
                double glowAlpha = Math.Min(1.0, op * (1.2 + 0.4 * EffectLevel));
                Point leftHeart = MapImagePoint(imgRect, 0.4631, 0.7030);
                Point rightHeart = MapImagePoint(imgRect, 0.8215, 0.5363);

                RenderCrimsonHeartPupilGlow(dc, leftHeart, 28 * scale, glowAlpha, beat);
                RenderCrimsonHeartPupilGlow(dc, rightHeart, 24 * scale, glowAlpha, beat);
            }

            // Pure, crisp starfield + slender shooting stars (no cluttered flowers/blobs!)
            DrawStars(dc, w, h, Math.Min(1.0, op * 2.2 * levelFactor), true);
        }

        private void RenderCrimsonHeartPupilGlow(DrawingContext dc, Point center, double radius, double alpha, double beat)
        {
            if (alpha <= 0.01) return;
            double intensity = alpha * (0.42 + 0.58 * beat);

            // Soft rose-crimson iris aura
            DrawRadialGlow(dc, center.X, center.Y, radius * (1.1 + 0.25 * beat), radius * (1.1 + 0.25 * beat),
                Color.FromArgb(ToByte(intensity * 0.55), 251, 113, 133),
                Color.FromArgb(ToByte(intensity * 0.22), 225, 29, 72),
                Color.FromArgb(0, 0, 0, 0));

            // Glowing heart-pupil pulse outline
            DrawGlowingHeartOutline(dc, center.X, center.Y, radius * (0.36 + 0.06 * beat), intensity * 0.92);

            // Razor-sharp anamorphic catchlight glint on the eye rim
            DrawOpticalStarFlare(dc, center.X + radius * 0.42, center.Y - radius * 0.22,
                radius * (0.52 + 0.22 * beat), intensity * 0.85, Color.FromRgb(255, 228, 230), false);
        }

        // =========================================================================
        // THEME 2: TWIN STARS SWORD GODDESS (苍星持剑女神 — Image 1 Reconstruction)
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

            // 1. Phase 1 (0.0s -> 2.1s): Vertical glowing line-art scan reveal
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

            // 2. Phase 2 (2.0s -> 7.5s): Full-color painted Starlight Sword Goddess + Metallic Blade Gleam
            if (_swordColor != null && bloom > 0.005)
            {
                Rect imgRect = ComputeCoverRect(_swordColor.PixelWidth, _swordColor.PixelHeight, w, h, zoom, 0, 0);
                dc.PushOpacity(bloom * introMaster);
                dc.DrawImage(_swordColor, imgRect);
                dc.Pop();

                double vAlpha = bloom * (1.0 - SmoothStep(dissolve));
                Point swordTop = MapImagePoint(imgRect, 0.8785, 0.03);
                Point swordFlarePt = MapImagePoint(imgRect, 0.8785, 0.1634);
                Point swordHilt = MapImagePoint(imgRect, 0.8785, 0.76);

                // Diamond gleam traveling smoothly up her metallic sword blade (2.2s -> 3.3s)
                double travel = SmoothStep(Clamp01((t - 2.2) / 1.1));
                Point gleamPt = new Point(
                    swordHilt.X + (swordFlarePt.X - swordHilt.X) * travel,
                    swordHilt.Y + (swordFlarePt.Y - swordHilt.Y) * travel);

                // Slender tapered metallic sheen along the blade edge (never a thick lightsaber!)
                DrawTaperedMetallicSlash(dc, swordTop, swordHilt, 4.0 * scale, vAlpha * 0.78, Color.FromRgb(147, 197, 253));
                DrawOpticalStarFlare(dc, gleamPt.X, gleamPt.Y, (55 + 35 * travel) * scale, vAlpha * 0.95, Color.FromRgb(186, 230, 253), true);
            }

            DrawStars(dc, w, h, (0.35 + 0.65 * bloom) * introMaster, true);

            // 3. Phase 3 (4.7s -> 6.2s): Crisp tapered metallic cross-glint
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

            // 4. Subtitles
            double sub1Alpha = SmoothStep(Clamp01((t - 2.2) / 0.55)) * (1.0 - SmoothStep(Clamp01((t - 4.35) / 0.45)));
            if (sub1Alpha > 0.01 && !string.IsNullOrWhiteSpace(Subtitle1))
            {
                DrawCinematicSubtitle(dc, w, h * 0.83, Subtitle1, sub1Alpha, 26 * scale);
            }

            double sub2Alpha = SmoothStep(Clamp01((t - 4.8) / 0.50)) * (1.0 - SmoothStep(Clamp01((t - 6.2) / 0.50)));
            if (sub2Alpha > 0.01 && !string.IsNullOrWhiteSpace(Subtitle2))
            {
                DrawCinematicSubtitle(dc, w, h * 0.83, Subtitle2, sub2Alpha, 28 * scale);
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
                double floatY = Math.Sin(t * 0.62) * 5.5;
                double floatX = Math.Cos(t * 0.38) * 4.0;
                double zoom = 1.035 + 0.010 * Math.Sin(t * 0.48);
                Rect imgRect = ComputeCoverRect(_swordColor.PixelWidth, _swordColor.PixelHeight, w, h, zoom, floatX, floatY);

                dc.PushOpacity(op * 1.12);
                dc.DrawImage(_swordColor, imgRect);
                dc.Pop();

                // Breathing 8-point metallic optical glint right on her sword flare point
                Point flarePt = MapImagePoint(imgRect, 0.8785, 0.1634);
                Point swordTop = MapImagePoint(imgRect, 0.8785, 0.03);
                Point swordHilt = MapImagePoint(imgRect, 0.8785, 0.72);
                double glintAlpha = Math.Min(1.0, op * (1.15 + 0.3 * EffectLevel) * breath);

                DrawTaperedMetallicSlash(dc, swordTop, swordHilt, 3.0 * scale, glintAlpha * 0.65, Color.FromRgb(147, 197, 253));
                DrawOpticalStarFlare(dc, flarePt.X, flarePt.Y, 54 * scale * breath, glintAlpha, Color.FromRgb(186, 230, 253), true);
            }

            // Pure twinkling cosmos & slender silver shooting stars
            DrawStars(dc, w, h, Math.Min(1.0, op * 2.2 * levelFactor), true);
        }

        // =========================================================================
        // THEME 3: PURE DEEP STARS (纯粹深空星辰)
        // =========================================================================
        private void RenderAuroraIntro(DrawingContext dc, double w, double h)
        {
            double t = IntroElapsed;
            double dur = 5.4;
            double dissolve = t > 4.2 ? Clamp01((t - 4.2) / (dur - 4.2)) : 0.0;
            double bgAlpha = 1.0 - SmoothStep(dissolve);
            double master = 1.0 - SmoothStep(dissolve) * (1.0 - WallpaperOpacity);
            double scale = Math.Min(w, h) / 720.0;

            if (bgAlpha > 0.005)
            {
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(ToByte(bgAlpha * 0.96), 4, 7, 16)), null, new Rect(0, 0, w, h));
            }

            DrawMidnightVignette(dc, w, h, master);
            DrawStars(dc, w, h, master, true);

            double subAlpha = SmoothStep(Clamp01((t - 0.7) / 0.8)) * (1.0 - SmoothStep(Clamp01((t - 3.9) / 0.6)));
            if (subAlpha > 0.01)
            {
                DrawCinematicSubtitle(dc, w, h * 0.48, "A N T I G R A V I T Y", subAlpha, 38 * scale);
                DrawCinematicSubtitle(dc, w, h * 0.58, Subtitle2, subAlpha * 0.85, 20 * scale);
            }
        }

        private void RenderAuroraWallpaper(DrawingContext dc, double w, double h)
        {
            double op = WallpaperOpacity;
            if (op <= 0.005) return;
            double levelFactor = 0.65 + EffectLevel * 0.24;

            DrawMidnightVignette(dc, w, h, op * 1.1);
            DrawStars(dc, w, h, Math.Min(1.0, op * 2.5 * levelFactor), true);
        }

        private void DrawMidnightVignette(DrawingContext dc, double w, double h, double alpha)
        {
            DrawRadialGlow(dc, w * 0.84, h * 0.18, w * 0.45, h * 0.45,
                Color.FromArgb(ToByte(alpha * 0.26), 30, 58, 138),
                Color.FromArgb(ToByte(alpha * 0.10), 49, 46, 129),
                Color.FromArgb(0, 0, 0, 0));
            DrawRadialGlow(dc, w * 0.16, h * 0.82, w * 0.48, h * 0.45,
                Color.FromArgb(ToByte(alpha * 0.22), 15, 23, 42),
                Color.FromArgb(ToByte(alpha * 0.08), 30, 58, 138),
                Color.FromArgb(0, 0, 0, 0));
        }

        // =========================================================================
        // THEME 4: DEEP MOONLIGHT (深海月光锦鲤)
        // =========================================================================
        private void RenderMoonlightIntro(DrawingContext dc, double w, double h)
        {
            double t = IntroElapsed;
            double dur = 6.2;
            double dissolve = t > 5.0 ? Clamp01((t - 5.0) / (dur - 5.0)) : 0.0;
            double bgAlpha = 1.0 - SmoothStep(dissolve);
            double master = 1.0 - SmoothStep(dissolve) * (1.0 - WallpaperOpacity);
            double scale = Math.Min(w, h) / 720.0;

            if (bgAlpha > 0.005)
            {
                var oceanGrad = new LinearGradientBrush(
                    Color.FromArgb(ToByte(bgAlpha * 0.97), 4, 20, 45),
                    Color.FromArgb(ToByte(bgAlpha * 0.99), 1, 6, 18),
                    90);
                dc.DrawRectangle(oceanGrad, null, new Rect(0, 0, w, h));
            }

            DrawMoonlightShafts(dc, w, h, master * 0.95);
            DrawBioluminescentKoi(dc, w * 0.5, h * 0.48, scale * 1.15, master);
            DrawStars(dc, w, h, master * 0.85, false);

            double subAlpha = SmoothStep(Clamp01((t - 0.8) / 0.8)) * (1.0 - SmoothStep(Clamp01((t - 4.6) / 0.6)));
            if (subAlpha > 0.01)
            {
                DrawCinematicSubtitle(dc, w, h * 0.82, "Where the moonlight falls, the deep answers.", subAlpha, 26 * scale);
            }
        }

        private void RenderMoonlightWallpaper(DrawingContext dc, double w, double h)
        {
            double op = WallpaperOpacity;
            if (op <= 0.005) return;
            double levelFactor = 0.65 + EffectLevel * 0.22;
            double scale = Math.Min(w, h) / 720.0;

            DrawMoonlightShafts(dc, w, h, op * 1.2 * levelFactor);
            DrawBioluminescentKoi(dc, w * 0.52, h * 0.52, scale, op * 1.15);
            DrawStars(dc, w, h, Math.Min(1.0, op * 2.1 * levelFactor), false);
        }

        private void DrawMoonlightShafts(DrawingContext dc, double w, double h, double alpha)
        {
            double t = TotalElapsed;
            for (int i = 0; i < 5; i++)
            {
                double sway = Math.Sin(t * 0.45 + i * 1.3) * w * 0.03;
                double topX = w * (0.28 + i * 0.11) + sway;
                double botX = w * (0.08 + i * 0.21) + sway * 1.6;
                double beamW = w * (0.045 + (i % 2) * 0.025);
                double a = alpha * (0.14 + 0.07 * Math.Sin(t * 0.8 + i));

                var geo = new StreamGeometry();
                using (var ctx = geo.Open())
                {
                    ctx.BeginFigure(new Point(topX - beamW * 0.4, 0), true, true);
                    ctx.LineTo(new Point(topX + beamW * 0.4, 0), false, false);
                    ctx.LineTo(new Point(botX + beamW * 1.5, h), false, false);
                    ctx.LineTo(new Point(botX - beamW * 1.5, h), false, false);
                }
                geo.Freeze();

                var brush = new LinearGradientBrush(
                    Color.FromArgb(ToByte(a), 147, 197, 253),
                    Color.FromArgb(0, 30, 64, 175),
                    90);
                dc.DrawGeometry(brush, null, geo);
            }
        }

        private void DrawBioluminescentKoi(DrawingContext dc, double cx, double cy, double scale, double alpha)
        {
            double t = TotalElapsed;
            double swimX = cx + Math.Sin(t * 0.65) * 65 * scale;
            double swimY = cy + Math.Sin(t * 1.3) * 28 * scale;
            double tailWave = Math.Sin(t * 4.2) * 18 * scale;

            DrawRadialGlow(dc, swimX, swimY, 150 * scale, 120 * scale,
                Color.FromArgb(ToByte(alpha * 0.45), 56, 189, 248),
                Color.FromArgb(ToByte(alpha * 0.18), 37, 99, 235),
                Color.FromArgb(0, 0, 0, 0));

            var body = new StreamGeometry();
            using (var ctx = body.Open())
            {
                ctx.BeginFigure(new Point(swimX - 58 * scale, swimY - 12 * scale), true, true);
                ctx.BezierTo(
                    new Point(swimX - 18 * scale, swimY - 56 * scale),
                    new Point(swimX + 42 * scale, swimY - 30 * scale),
                    new Point(swimX + 66 * scale, swimY + 28 * scale + tailWave * 0.5), true, true);
                ctx.BezierTo(
                    new Point(swimX + 86 * scale, swimY + 10 * scale + tailWave),
                    new Point(swimX + 95 * scale, swimY + 52 * scale + tailWave),
                    new Point(swimX + 54 * scale, swimY + 46 * scale + tailWave * 0.4), true, true);
                ctx.BezierTo(
                    new Point(swimX + 18 * scale, swimY + 22 * scale),
                    new Point(swimX - 24 * scale, swimY + 24 * scale),
                    new Point(swimX - 58 * scale, swimY - 12 * scale), true, true);
            }
            body.Freeze();

            var fill = new LinearGradientBrush(
                Color.FromArgb(ToByte(alpha * 0.85), 186, 230, 253),
                Color.FromArgb(ToByte(alpha * 0.40), 37, 99, 235),
                45);
            var rimPen = new Pen(new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.95), 224, 242, 254)), 2.2 * scale);
            dc.DrawGeometry(fill, rimPen, body);
        }

        // =========================================================================
        // HIGH-PRECISION METALLIC BLADE & OPTICAL STARLIGHT HELPERS
        // =========================================================================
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

            // Outer chromatic shimmer diamond
            DrawDiamondPolygon(dc, p1, p2, mid, nx, ny, maxThickness * 2.2,
                new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.22), glowTint.R, glowTint.G, glowTint.B)));
            // Ice-silver metallic edge diamond
            DrawDiamondPolygon(dc, p1, p2, mid, nx, ny, maxThickness * 0.95,
                new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.65), 226, 232, 240)));
            // Pure white razor core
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

            // Ultra-slender 4-point needle diffraction spikes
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
            int starCount = Math.Min(_stars.Count, 55 + EffectLevel * 21);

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

        private void DrawCinematicSubtitle(DrawingContext dc, double w, double y, string text, double alpha, double fontSize)
        {
            if (alpha <= 0.01 || string.IsNullOrEmpty(text)) return;
            double clampedSize = Math.Max(15, Math.Min(42, fontSize));
            var tf = new Typeface(new FontFamily("Georgia, Times New Roman, Microsoft YaHei UI"), FontStyles.Italic, FontWeights.Normal, FontStretches.Normal);

            var shadowFt = new FormattedText(
                text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                tf, clampedSize, new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.88), 2, 6, 23)), 1.0);
            double x = (w - shadowFt.Width) * 0.5;
            dc.DrawText(shadowFt, new Point(x + 2, y + 2));

            var mainFt = new FormattedText(
                text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                tf, clampedSize, new SolidColorBrush(Color.FromArgb(ToByte(alpha * 0.98), 241, 245, 249)), 1.0);
            dc.DrawText(mainFt, new Point(x, y));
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

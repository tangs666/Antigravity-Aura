using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace AntigravityAura
{
    public class OverlayWindow : Window
    {
        private readonly AuraConfig _config;
        private readonly uint _selfPid;
        private readonly AuraVisualCanvas _visualCanvas;
        private readonly MediaElement _videoPlayer;
        private readonly Image _imageLayer;
        private readonly Border _skipButton;
        private readonly DispatcherTimer _trackTimer;
        private readonly PiggyPetWindow _piggyWindow;

        private IntPtr _overlayHwnd = IntPtr.Zero;
        private IntPtr _boundTargetHwnd = IntPtr.Zero;
        private bool _hasPlayedInitialIntro = false;
        private bool _isPlayingVideoIntro = false;
        private bool _isPlayingGif = false;
        private readonly List<BitmapSource> _gifFrames = new List<BitmapSource>();
        private int _gifIndex = 0;
        private double _gifFrameAccum = 0;
        private Stopwatch _frameClock = new Stopwatch();
        private double _lastFrameSeconds = 0;
        private bool _everBound = false;
        private DateTime _lostSince = DateTime.MinValue;
        private bool _closedEventFired = false;
        private bool _launchSplashPending = false;
        private DateTime _splashStartUtc = DateTime.MinValue;

        public bool IsTargetFound { get { return _boundTargetHwnd != IntPtr.Zero; } }
        public event Action ConfigMutated;
        public event Action AntigravityClosed;

        public OverlayWindow(AuraConfig config, bool instantSplashOnLaunch = false)
        {
            _config = config;
            _selfPid = (uint)Process.GetCurrentProcess().Id;
            if (instantSplashOnLaunch)
            {
                _launchSplashPending = true;
                _splashStartUtc = DateTime.UtcNow;
            }

            Title = "AntigravityAuraOverlay";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            Topmost = false;
            ResizeMode = ResizeMode.NoResize;
            ShowActivated = false;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            var root = new Grid();
            root.Background = Brushes.Transparent;

            // Layer 1: Custom Video Player (MP4 / WMV / MOV)
            _videoPlayer = new MediaElement
            {
                LoadedBehavior = MediaState.Manual,
                UnloadedBehavior = MediaState.Stop,
                Stretch = Stretch.UniformToFill,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            _videoPlayer.MediaEnded += OnVideoMediaEnded;
            _videoPlayer.MediaFailed += (s, e) =>
            {
                if (_isPlayingVideoIntro) FinishIntro();
            };
            root.Children.Add(_videoPlayer);

            // Layer 2: Custom Static Image or Animated GIF Wallpaper
            _imageLayer = new Image
            {
                Stretch = Stretch.UniformToFill,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            RenderOptions.SetBitmapScalingMode(_imageLayer, BitmapScalingMode.HighQuality);
            root.Children.Add(_imageLayer);

            // Layer 3: Built-in 60FPS Procedural Visual Canvas
            _visualCanvas = new AuraVisualCanvas();
            root.Children.Add(_visualCanvas);

            // Layer 4: Floating "跳过 ›" Glass Pill Button (visible only during intro)
            _skipButton = new Border
            {
                CornerRadius = new CornerRadius(16),
                Background = new SolidColorBrush(Color.FromArgb(145, 15, 23, 42)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(120, 148, 163, 184)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(16, 7, 16, 7),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 26, 28, 0),
                Cursor = Cursors.Hand,
                Visibility = Visibility.Collapsed
            };
            _skipButton.Child = new TextBlock
            {
                Text = "跳过  ›",
                Foreground = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 13,
                FontWeight = FontWeights.Medium
            };
            _skipButton.MouseLeftButtonDown += (s, e) =>
            {
                e.Handled = true;
                FinishIntro();
            };
            root.Children.Add(_skipButton);

            Content = root;

            _piggyWindow = new PiggyPetWindow(_config, OnPiggyDragged, OnPiggyConfigChanged);

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;

            _trackTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
            _trackTimer.Tick += OnTrackTick;
        }

        private void OnPiggyDragged(double centerScreenX, double centerScreenY)
        {
            double w = ActualWidth > 10 ? ActualWidth : SystemParameters.PrimaryScreenWidth;
            double h = ActualHeight > 10 ? ActualHeight : SystemParameters.PrimaryScreenHeight;
            double relX = (centerScreenX - Left) / w;
            double relY = (centerScreenY - Top) / h;

            _config.PiggyX = Math.Round(Math.Max(0.05, Math.Min(0.95, relX)), 3);
            _config.PiggyY = Math.Round(Math.Max(0.05, Math.Min(0.95, relY)), 3);
            _config.Save();
            if (ConfigMutated != null) ConfigMutated();
        }

        private void OnPiggyConfigChanged()
        {
            ApplyConfig();
            if (ConfigMutated != null) ConfigMutated();
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            _overlayHwnd = new WindowInteropHelper(this).Handle;
            Win32Interop.SetClickThrough(_overlayHwnd, true);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ApplyConfig();
            _frameClock.Start();
            _lastFrameSeconds = 0;
            CompositionTarget.Rendering += OnRenderFrame;
            _trackTimer.Start();

            SyncWindowBounds();
            if (_config.Enabled && _config.IntroEnabled && !_hasPlayedInitialIntro)
            {
                if (_boundTargetHwnd != IntPtr.Zero || _config.FullscreenFallback || _launchSplashPending)
                {
                    _hasPlayedInitialIntro = true;
                    PlayIntro();
                }
            }
        }

        public void ApplyConfig()
        {
            _config.Normalize();
            _visualCanvas.Theme = _config.Theme;
            _visualCanvas.WallpaperOpacity = _config.WallpaperOpacity;
            _visualCanvas.EffectLevel = _config.EffectLevel;
            _visualCanvas.Subtitle1 = _config.IntroSubtitle1;
            _visualCanvas.Subtitle2 = _config.IntroSubtitle2;
            _videoPlayer.Volume = _config.VideoVolume;

            if (!_config.Enabled)
            {
                StopAllMedia();
                Visibility = Visibility.Hidden;
                _piggyWindow.Hide();
                return;
            }

            if (!_visualCanvas.IsIntroPlaying && !_isPlayingVideoIntro)
            {
                ApplyWallpaperMediaMode();
            }
            UpdatePiggyVisibility();
        }

        private void UpdatePiggyVisibility()
        {
            bool inIntro = _visualCanvas.IsIntroPlaying || _isPlayingVideoIntro;
            bool shouldShow = _config.Enabled && _config.PiggyEnabled && !inIntro && Visibility == Visibility.Visible;
            if (shouldShow)
            {
                if (!_piggyWindow.IsVisible) _piggyWindow.Show();
                _piggyWindow.SyncPosition(Left, Top, Width, Height, _overlayHwnd);
            }
            else
            {
                if (_piggyWindow.IsVisible) _piggyWindow.Hide();
            }
        }

        public void PlayIntro()
        {
            if (!_config.Enabled) return;

            SyncWindowBounds();
            Visibility = Visibility.Visible;
            Topmost = true;
            _piggyWindow.Hide();

            Win32Interop.SetClickThrough(_overlayHwnd, false);
            _skipButton.Visibility = Visibility.Visible;

            if (!string.IsNullOrWhiteSpace(_config.CustomIntroPath) && File.Exists(_config.CustomIntroPath))
            {
                string ext = Path.GetExtension(_config.CustomIntroPath).ToLowerInvariant();
                if (ext == ".gif")
                {
                    // Play GIF intro for 6s
                    _isPlayingVideoIntro = false;
                    StopAllMedia();
                    if (LoadGif(_config.CustomIntroPath))
                    {
                        _imageLayer.Opacity = 1.0;
                        _imageLayer.Visibility = Visibility.Visible;
                        _visualCanvas.Visibility = Visibility.Collapsed;
                        _visualCanvas.IntroElapsed = 0;
                        _visualCanvas.IntroDuration = 6.0;
                        _visualCanvas.IsIntroPlaying = true;
                        return;
                    }
                }
                else
                {
                    _isPlayingVideoIntro = true;
                    _visualCanvas.IsIntroPlaying = false;
                    _visualCanvas.Visibility = Visibility.Collapsed;
                    _imageLayer.Visibility = Visibility.Collapsed;
                    _isPlayingGif = false;

                    _videoPlayer.Visibility = Visibility.Visible;
                    _videoPlayer.Opacity = 1.0;
                    _videoPlayer.Volume = _config.VideoVolume;
                    _videoPlayer.Source = new Uri(_config.CustomIntroPath, UriKind.Absolute);
                    _videoPlayer.Position = TimeSpan.Zero;
                    _videoPlayer.Play();
                    return;
                }
            }

            _isPlayingVideoIntro = false;
            StopAllMedia();
            _visualCanvas.Visibility = Visibility.Visible;
            string t = (_config.Theme == "custom") ? "crimson" : _config.Theme;
            _visualCanvas.Theme = t;
            _visualCanvas.IntroElapsed = 0;
            _visualCanvas.IntroDuration = t == "twinstars" ? 7.5 : (t == "moonlight" ? 7.4 : (t == "aurora" ? 5.6 : 7.2));
            _visualCanvas.IsIntroPlaying = true;
        }

        public void FinishIntro()
        {
            _isPlayingVideoIntro = false;
            _visualCanvas.IsIntroPlaying = false;
            _skipButton.Visibility = Visibility.Collapsed;
            Topmost = false;

            Win32Interop.SetClickThrough(_overlayHwnd, true);
            ApplyWallpaperMediaMode();
            SyncWindowBounds();
            UpdatePiggyVisibility();
        }

        private bool LoadGif(string path)
        {
            _gifFrames.Clear();
            _gifIndex = 0;
            _gifFrameAccum = 0;
            _isPlayingGif = false;
            try
            {
                var decoder = new GifBitmapDecoder(
                    new Uri(path, UriKind.Absolute),
                    BitmapCreateOptions.PreservePixelFormat,
                    BitmapCacheOption.OnLoad);
                foreach (var f in decoder.Frames)
                {
                    if (f.CanFreeze) f.Freeze();
                    _gifFrames.Add(f);
                }
                if (_gifFrames.Count > 0)
                {
                    _imageLayer.Source = _gifFrames[0];
                    _isPlayingGif = _gifFrames.Count > 1;
                    return true;
                }
            }
            catch { }
            return false;
        }

        private void ApplyWallpaperMediaMode()
        {
            string wpPath = _config.CustomWallpaperPath;
            bool useCustom = (_config.Theme == "custom" || !string.IsNullOrWhiteSpace(wpPath)) && File.Exists(wpPath);

            if (useCustom)
            {
                string ext = Path.GetExtension(wpPath).ToLowerInvariant();
                if (ext == ".gif")
                {
                    _videoPlayer.Stop();
                    _videoPlayer.Visibility = Visibility.Collapsed;
                    _visualCanvas.Visibility = Visibility.Collapsed;
                    if (LoadGif(wpPath))
                    {
                        _imageLayer.Opacity = _config.WallpaperOpacity;
                        _imageLayer.Visibility = Visibility.Visible;
                        return;
                    }
                }
                else if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp" || ext == ".webp")
                {
                    _videoPlayer.Stop();
                    _videoPlayer.Visibility = Visibility.Collapsed;
                    _visualCanvas.Visibility = Visibility.Collapsed;
                    _isPlayingGif = false;

                    try
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.UriSource = new Uri(wpPath, UriKind.Absolute);
                        bmp.EndInit();
                        _imageLayer.Source = bmp;
                        _imageLayer.Opacity = _config.WallpaperOpacity;
                        _imageLayer.Visibility = Visibility.Visible;
                        return;
                    }
                    catch { }
                }
                else
                {
                    _imageLayer.Visibility = Visibility.Collapsed;
                    _visualCanvas.Visibility = Visibility.Collapsed;
                    _isPlayingGif = false;

                    _videoPlayer.Visibility = Visibility.Visible;
                    _videoPlayer.Opacity = _config.WallpaperOpacity;
                    _videoPlayer.Volume = _config.VideoVolume;
                    var uri = new Uri(wpPath, UriKind.Absolute);
                    if (_videoPlayer.Source == null || !_videoPlayer.Source.Equals(uri))
                    {
                        _videoPlayer.Source = uri;
                    }
                    _videoPlayer.Play();
                    return;
                }
            }

            StopAllMedia();
            _visualCanvas.Visibility = Visibility.Visible;
            _visualCanvas.Theme = _config.Theme == "custom" ? "crimson" : _config.Theme;
            _visualCanvas.WallpaperOpacity = _config.WallpaperOpacity;
        }

        private void StopAllMedia()
        {
            try { _videoPlayer.Stop(); } catch { }
            _videoPlayer.Visibility = Visibility.Collapsed;
            _imageLayer.Visibility = Visibility.Collapsed;
            _isPlayingGif = false;
            _gifFrames.Clear();
        }

        private void OnVideoMediaEnded(object sender, RoutedEventArgs e)
        {
            if (_isPlayingVideoIntro)
            {
                FinishIntro();
            }
            else if (_videoPlayer.Visibility == Visibility.Visible)
            {
                _videoPlayer.Position = TimeSpan.Zero;
                _videoPlayer.Play();
            }
        }

        private void OnRenderFrame(object sender, EventArgs e)
        {
            if (!_config.Enabled || Visibility != Visibility.Visible) return;

            double now = _frameClock.Elapsed.TotalSeconds;
            double dt = now - _lastFrameSeconds;
            _lastFrameSeconds = now;
            if (dt <= 0 || dt > 0.1) dt = 0.016;

            if (_isPlayingGif && _gifFrames.Count > 1 && _imageLayer.Visibility == Visibility.Visible)
            {
                _gifFrameAccum += dt;
                if (_gifFrameAccum >= 0.042) // ~24 FPS
                {
                    _gifFrameAccum = 0;
                    _gifIndex = (_gifIndex + 1) % _gifFrames.Count;
                    _imageLayer.Source = _gifFrames[_gifIndex];
                }
            }

            if (_visualCanvas.IsIntroPlaying)
            {
                _visualCanvas.IntroElapsed += dt;
                if (_visualCanvas.IntroElapsed >= _visualCanvas.IntroDuration)
                {
                    FinishIntro();
                    return;
                }
            }

            if (_visualCanvas.Visibility == Visibility.Visible)
            {
                _visualCanvas.Step(dt);
            }

            _piggyWindow.Step(dt);
        }

        private void OnTrackTick(object sender, EventArgs e)
        {
            SyncWindowBounds();
        }

        private void SyncWindowBounds()
        {
            if (!_config.Enabled)
            {
                if (Visibility != Visibility.Hidden) Visibility = Visibility.Hidden;
                if (_piggyWindow.IsVisible) _piggyWindow.Hide();
                return;
            }

            // Re-validate bound Antigravity window; if closed, reset intro flag so re-opening triggers intro again!
            if (_boundTargetHwnd != IntPtr.Zero && !Win32Interop.IsWindow(_boundTargetHwnd))
            {
                _boundTargetHwnd = IntPtr.Zero;
                _hasPlayedInitialIntro = false;
            }

            if (_boundTargetHwnd == IntPtr.Zero)
            {
                _boundTargetHwnd = Win32Interop.FindAntigravityWindow(_selfPid);
                if (_boundTargetHwnd != IntPtr.Zero)
                {
                    _launchSplashPending = false;
                    if (_config.IntroEnabled && !_hasPlayedInitialIntro)
                    {
                        _hasPlayedInitialIntro = true;
                        PlayIntro();
                    }
                }
            }

            if (_boundTargetHwnd != IntPtr.Zero)
            {
                _everBound = true;
                _lostSince = DateTime.MinValue;
                _closedEventFired = false;
            }
            else if (_everBound)
            {
                if (_lostSince == DateTime.MinValue)
                {
                    _lostSince = DateTime.UtcNow;
                }
                else if (!_closedEventFired)
                {
                    double lostSec = (DateTime.UtcNow - _lostSince).TotalSeconds;
                    if ((lostSec >= 4.0 && Process.GetProcessesByName("Antigravity").Length == 0) || lostSec >= 6.0)
                    {
                        _closedEventFired = true;
                        if (AntigravityClosed != null) AntigravityClosed();
                        return;
                    }
                }
            }

            if (_boundTargetHwnd != IntPtr.Zero)
            {
                if (!Win32Interop.IsWindowVisible(_boundTargetHwnd) || Win32Interop.IsIconic(_boundTargetHwnd))
                {
                    if (Visibility != Visibility.Hidden) Visibility = Visibility.Hidden;
                    if (_piggyWindow.IsVisible) _piggyWindow.Hide();
                    return;
                }

                RECT rect;
                if (Win32Interop.GetExactWindowRect(_boundTargetHwnd, out rect))
                {
                    double dpiX = 1.0, dpiY = 1.0;
                    var source = PresentationSource.FromVisual(this);
                    if (source != null && source.CompositionTarget != null)
                    {
                        dpiX = source.CompositionTarget.TransformToDevice.M11;
                        dpiY = source.CompositionTarget.TransformToDevice.M22;
                    }

                    double left = rect.Left / dpiX;
                    double top = rect.Top / dpiY;
                    double width = rect.Width / dpiX;
                    double height = rect.Height / dpiY;

                    if (Math.Abs(Left - left) > 0.5) Left = left;
                    if (Math.Abs(Top - top) > 0.5) Top = top;
                    if (Math.Abs(Width - width) > 0.5) Width = width;
                    if (Math.Abs(Height - height) > 0.5) Height = height;

                    if (Visibility != Visibility.Visible) Visibility = Visibility.Visible;

                    if (!Topmost)
                    {
                        Win32Interop.PlaceDirectlyAbove(_overlayHwnd, _boundTargetHwnd);
                    }
                    UpdatePiggyVisibility();
                }
            }
            else if (_launchSplashPending)
            {
                if ((DateTime.UtcNow - _splashStartUtc).TotalSeconds < 15.0)
                {
                    var wa = SystemParameters.WorkArea;
                    if (Math.Abs(Left - wa.Left) > 0.5) Left = wa.Left;
                    if (Math.Abs(Top - wa.Top) > 0.5) Top = wa.Top;
                    if (Math.Abs(Width - wa.Width) > 0.5) Width = wa.Width;
                    if (Math.Abs(Height - wa.Height) > 0.5) Height = wa.Height;
                    if (Visibility != Visibility.Visible) Visibility = Visibility.Visible;
                }
                else
                {
                    _launchSplashPending = false;
                }
            }
            else if (_config.FullscreenFallback)
            {
                Left = 0;
                Top = 0;
                Width = SystemParameters.PrimaryScreenWidth;
                Height = SystemParameters.PrimaryScreenHeight;
                if (Visibility != Visibility.Visible) Visibility = Visibility.Visible;
                UpdatePiggyVisibility();
            }
            else
            {
                if (Visibility != Visibility.Hidden) Visibility = Visibility.Hidden;
                if (_piggyWindow.IsVisible) _piggyWindow.Hide();
            }
        }

        public void ShutdownCleanly()
        {
            _trackTimer.Stop();
            CompositionTarget.Rendering -= OnRenderFrame;
            StopAllMedia();
            try { _piggyWindow.Close(); } catch { }
            Close();
        }
    }
}

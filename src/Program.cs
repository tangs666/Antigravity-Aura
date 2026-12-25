using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Windows;
using WinForms = System.Windows.Forms;

namespace AntigravityAura
{
    [DataContract]
    public class ControlCommand
    {
        [DataMember(Name = "action")] public string Action { get; set; }
        [DataMember(Name = "theme")] public string Theme { get; set; }
        [DataMember(Name = "value")] public double? Value { get; set; }
        [DataMember(Name = "enabled")] public bool? Enabled { get; set; }
        [DataMember(Name = "path")] public string Path { get; set; }
        [DataMember(Name = "subtitle1")] public string Subtitle1 { get; set; }
        [DataMember(Name = "subtitle2")] public string Subtitle2 { get; set; }
        [DataMember(Name = "level")] public int? Level { get; set; }
        [DataMember(Name = "x")] public double? X { get; set; }
        [DataMember(Name = "y")] public double? Y { get; set; }
        [DataMember(Name = "confirm")] public bool? Confirm { get; set; }
    }

    public class AuraApp : Application
    {
        private static Mutex _mutex;
        private AuraConfig _config;
        private OverlayWindow _overlay;
        private ControlPanelWindow _panel;
        private WinForms.NotifyIcon _trayIcon;
        private TcpListener _tcpListener;
        private Thread _httpThread;
        private volatile bool _running = true;
        private readonly bool _instantSplash;

        public AuraApp(bool instantSplash = false)
        {
            _instantSplash = instantSplash;
        }

        [STAThread]
        public static void Main(string[] args)
        {
            bool withAg = false;
            bool runUninstall = false;
            if (args != null)
            {
                foreach (string a in args)
                {
                    if (string.Equals(a, "--with-antigravity", StringComparison.OrdinalIgnoreCase))
                    {
                        withAg = true;
                    }
                    else if (string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase))
                    {
                        runUninstall = true;
                    }
                }
            }

            if (runUninstall)
            {
                AuraConfig uCfg = AuraConfig.Load();
                UninstallHelper.ShowInteractiveUninstallDialog(uCfg, null);
                return;
            }

            if (withAg)
            {
                AuraConfig earlyCfg = AuraConfig.Load();
                LaunchAntigravityIfNeeded(earlyCfg, args);
            }

            bool createdNew;
            _mutex = new Mutex(true, "AntigravityAura_SingleInstance_Mutex", out createdNew);
            if (!createdNew)
            {
                if (withAg)
                {
                    return;
                }
                // Already running — ask existing instance to show its control panel
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:18923/control");
                    req.Method = "POST";
                    req.ContentType = "application/json";
                    req.Timeout = 1000;
                    byte[] data = Encoding.UTF8.GetBytes("{\"action\":\"show_panel\"}");
                    using (var s = req.GetRequestStream()) s.Write(data, 0, data.Length);
                    using (req.GetResponse()) { }
                }
                catch { }
                return;
            }

            var app = new AuraApp(withAg);
            AppDomain.CurrentDomain.UnhandledException += (s, ex) =>
            {
                try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "error.log"), ex.ExceptionObject.ToString()); } catch { }
            };
            app.DispatcherUnhandledException += (s, ex) =>
            {
                try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "error.log"), ex.Exception.ToString()); } catch { }
            };
            app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            app.Run();

            try { _mutex.ReleaseMutex(); } catch { }
        }

        private static void LaunchAntigravityIfNeeded(AuraConfig cfg, string[] args)
        {
            try
            {
                var extraList = new System.Collections.Generic.List<string>();
                if (args != null)
                {
                    foreach (string a in args)
                    {
                        if (string.Equals(a, "--with-antigravity", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(a, "--autostart", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }
                        if (a.IndexOf(' ') >= 0) extraList.Add("\"" + a + "\"");
                        else extraList.Add(a);
                    }
                }
                string extraArgs = string.Join(" ", extraList.ToArray());

                bool hasVisibleWindow = Win32Interop.FindAntigravityWindow((uint)Process.GetCurrentProcess().Id) != IntPtr.Zero;
                if ((!hasVisibleWindow || extraArgs.Length > 0) &&
                    !string.IsNullOrEmpty(cfg.AntigravityPath) &&
                    File.Exists(cfg.AntigravityPath))
                {
                    var psi = new ProcessStartInfo(cfg.AntigravityPath)
                    {
                        Arguments = extraArgs,
                        UseShellExecute = true,
                        WorkingDirectory = Path.GetDirectoryName(cfg.AntigravityPath)
                    };
                    Process.Start(psi);
                }
            }
            catch { }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            _config = AuraConfig.Load();
            AutoStartHelper.SyncRegistry(false);

            _overlay = new OverlayWindow(_config, _instantSplash);

            _panel = new ControlPanelWindow(_config, _overlay, ExitApp);
            _overlay.ConfigMutated += () =>
            {
                if (_panel != null) _panel.SyncFromConfig();
            };
            _overlay.AntigravityClosed += () =>
            {
                if (_config.ExitWithAntigravity) ExitApp();
            };

            SetupTrayIcon();
            StartLocalControlServer();

            _overlay.Show();
        }

        private void SetupTrayIcon()
        {
            _trayIcon = new WinForms.NotifyIcon
            {
                Icon = CreateStarTrayIcon(),
                Text = "Antigravity Aura - 开场动画与动态壁纸（左键调节）",
                Visible = true
            };

            var menu = new WinForms.ContextMenuStrip();
            menu.Items.Add("打开控制面板", null, (s, e) => Dispatcher.Invoke(new Action(() => _panel.ShowNearTray())));
            menu.Items.Add("▶ 重播开场动画", null, (s, e) => Dispatcher.Invoke(new Action(() => _overlay.PlayIntro())));
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add("主题：♥ 绯瞳动漫女神", null, (s, e) => SetThemeFromTray("crimson"));
            menu.Items.Add("主题：✦ 苍星持剑女神", null, (s, e) => SetThemeFromTray("twinstars"));
            menu.Items.Add("主题：◈ 纯粹流光星河", null, (s, e) => SetThemeFromTray("aurora"));
            menu.Items.Add("主题：☾ 黑洞视界奇点", null, (s, e) => SetThemeFromTray("moonlight"));
            menu.Items.Add(new WinForms.ToolStripSeparator());
            menu.Items.Add("🗑 一键卸载（保留反重力本体）", null, (s, e) => Dispatcher.Invoke(new Action(() => UninstallHelper.ShowInteractiveUninstallDialog(_config, ExitApp))));
            menu.Items.Add("✕ 退出 Antigravity Aura", null, (s, e) => Dispatcher.Invoke(new Action(ExitApp)));

            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == WinForms.MouseButtons.Left)
                {
                    Dispatcher.Invoke(new Action(() =>
                    {
                        if (_panel.IsVisible) _panel.Hide();
                        else _panel.ShowNearTray();
                    }));
                }
            };
        }

        private void SetThemeFromTray(string theme)
        {
            Dispatcher.Invoke(new Action(() =>
            {
                _config.Theme = theme;
                _config.CustomWallpaperPath = "";
                _config.Save();
                _overlay.ApplyConfig();
                _panel.SyncFromConfig();
            }));
        }

        private void StartLocalControlServer()
        {
            try
            {
                _tcpListener = new TcpListener(IPAddress.Loopback, _config.ControlPort);
                _tcpListener.Start();

                _httpThread = new Thread(HttpLoop) { IsBackground = true };
                _httpThread.Start();
            }
            catch
            {
                // Port unavailable; tray control still works normally
            }
        }

        private void HttpLoop()
        {
            while (_running && _tcpListener != null)
            {
                try
                {
                    var client = _tcpListener.AcceptTcpClient();
                    ThreadPool.QueueUserWorkItem(_ => HandleTcpClient(client));
                }
                catch
                {
                    if (!_running) break;
                }
            }
        }

        private void HandleTcpClient(TcpClient client)
        {
            using (client)
            {
                client.ReceiveTimeout = 3000;
                client.SendTimeout = 3000;
                try
                {
                    using (var stream = client.GetStream())
                    {
                        byte[] buf = new byte[16384];
                        int read = stream.Read(buf, 0, buf.Length);
                        if (read <= 0) return;

                        string raw = Encoding.UTF8.GetString(buf, 0, read);
                        int headerEnd = raw.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                        string headerPart = headerEnd >= 0 ? raw.Substring(0, headerEnd) : raw;
                        string body = headerEnd >= 0 ? raw.Substring(headerEnd + 4) : "";

                        string[] lines = headerPart.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
                        if (lines.Length == 0) return;
                        string[] reqLine = lines[0].Split(' ');
                        string method = reqLine.Length > 0 ? reqLine[0].ToUpperInvariant() : "GET";
                        string path = reqLine.Length > 1 ? reqLine[1].ToLowerInvariant() : "/";

                        // Handle Expect: 100-continue (sent by PowerShell Invoke-RestMethod / curl on POST)
                        bool hasExpect100 = headerPart.IndexOf("Expect: 100-continue", StringComparison.OrdinalIgnoreCase) >= 0;
                        int contentLen = 0;
                        foreach (string line in lines)
                        {
                            if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                            {
                                int.TryParse(line.Substring(15).Trim(), out contentLen);
                            }
                        }
                        if (hasExpect100 && Encoding.UTF8.GetByteCount(body) < contentLen)
                        {
                            byte[] cont = Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");
                            stream.Write(cont, 0, cont.Length);
                            stream.Flush();
                        }
                        if (contentLen > 0)
                        {
                            int bodyBytesRead = Encoding.UTF8.GetByteCount(body);
                            while (bodyBytesRead < contentLen)
                            {
                                int extra = stream.Read(buf, 0, buf.Length);
                                if (extra <= 0) break;
                                body += Encoding.UTF8.GetString(buf, 0, extra);
                                bodyBytesRead += extra;
                            }
                        }

                        int statusCode;
                        string respJson = ProcessControlRequest(method, path, body, out statusCode);
                        byte[] jsonBytes = Encoding.UTF8.GetBytes(respJson);
                        string statusText = statusCode == 200 ? "OK" : (statusCode == 404 ? "Not Found" : "Error");
                        string httpResp =
                            "HTTP/1.1 " + statusCode + " " + statusText + "\r\n" +
                            "Content-Type: application/json; charset=utf-8\r\n" +
                            "Content-Length: " + jsonBytes.Length + "\r\n" +
                            "Connection: close\r\n\r\n";
                        byte[] headBytes = Encoding.ASCII.GetBytes(httpResp);
                        stream.Write(headBytes, 0, headBytes.Length);
                        stream.Write(jsonBytes, 0, jsonBytes.Length);
                    }
                }
                catch { }
            }
        }

        private string ProcessControlRequest(string method, string path, string body, out int statusCode)
        {
            string respJson = "{\"ok\":true}";
            statusCode = 200;

            try
            {
                if (path == "/status" || path == "/health")
                {
                    string cfgJson = "{}";
                    bool targetFound = false;
                    Dispatcher.Invoke(new Action(() =>
                    {
                        cfgJson = _config.ToJson();
                        targetFound = _overlay.IsTargetFound;
                    }));
                    respJson = "{\"ok\":true,\"targetFound\":" + (targetFound ? "true" : "false") + ",\"config\":" + cfgJson + "}";
                }
                else if (path == "/control" && method == "POST")
                {
                    ControlCommand cmd = null;
                    using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(body)))
                    {
                        var ser = new DataContractJsonSerializer(typeof(ControlCommand));
                        cmd = ser.ReadObject(ms) as ControlCommand;
                    }

                    if (cmd != null && !string.IsNullOrEmpty(cmd.Action))
                    {
                        string act = cmd.Action.ToLowerInvariant();
                        if (act == "uninstall_preview")
                        {
                            var prev = UninstallHelper.BuildPreview(_config);
                            return UninstallHelper.ToJson(prev);
                        }
                        if (act == "uninstall_execute")
                        {
                            if (!cmd.Confirm.HasValue || !cmd.Confirm.Value)
                            {
                                statusCode = 400;
                                return "{\"ok\":false,\"error\":\"卸载前必须先确认：请传入 confirm=true\"}";
                            }
                            var uRes = UninstallHelper.ExecuteUninstall(_config);
                            return UninstallHelper.ToJson(uRes);
                        }
                        Dispatcher.Invoke(new Action(() =>
                        {
                            switch (act)
                            {
                                case "replay_intro":
                                    _config.Enabled = true;
                                    _overlay.PlayIntro();
                                    break;
                                case "set_theme":
                                    if (!string.IsNullOrEmpty(cmd.Theme))
                                    {
                                        _config.Theme = cmd.Theme.ToLowerInvariant();
                                        if (_config.Theme != "custom") _config.CustomWallpaperPath = "";
                                        _config.Save();
                                        _overlay.ApplyConfig();
                                    }
                                    break;
                                case "set_opacity":
                                    if (cmd.Value.HasValue)
                                    {
                                        _config.WallpaperOpacity = cmd.Value.Value;
                                        _config.Save();
                                        _overlay.ApplyConfig();
                                    }
                                    break;
                                case "set_volume":
                                    if (cmd.Value.HasValue)
                                    {
                                        _config.VideoVolume = cmd.Value.Value;
                                        _config.Save();
                                        _overlay.ApplyConfig();
                                    }
                                    break;
                                case "set_enabled":
                                    if (cmd.Enabled.HasValue)
                                    {
                                        _config.Enabled = cmd.Enabled.Value;
                                        _config.Save();
                                        _overlay.ApplyConfig();
                                    }
                                    break;
                                case "set_custom_wallpaper":
                                    if (!string.IsNullOrEmpty(cmd.Path) && File.Exists(cmd.Path))
                                    {
                                        _config.CustomWallpaperPath = cmd.Path;
                                        _config.Theme = "custom";
                                        _config.Save();
                                        _overlay.ApplyConfig();
                                    }
                                    break;
                                case "set_custom_intro":
                                    if (!string.IsNullOrEmpty(cmd.Path) && File.Exists(cmd.Path))
                                    {
                                        _config.CustomIntroPath = cmd.Path;
                                        _config.Save();
                                    }
                                    break;
                                case "set_subtitles":
                                    if (cmd.Subtitle1 != null) _config.IntroSubtitle1 = cmd.Subtitle1;
                                    if (cmd.Subtitle2 != null) _config.IntroSubtitle2 = cmd.Subtitle2;
                                    _config.Save();
                                    _overlay.ApplyConfig();
                                    break;
                                case "set_effect_level":
                                    if (cmd.Level.HasValue)
                                    {
                                        _config.EffectLevel = cmd.Level.Value;
                                        _config.Save();
                                        _overlay.ApplyConfig();
                                    }
                                    break;
                                case "set_piggy":
                                    if (cmd.Enabled.HasValue) _config.PiggyEnabled = cmd.Enabled.Value;
                                    if (cmd.X.HasValue) _config.PiggyX = cmd.X.Value;
                                    if (cmd.Y.HasValue) _config.PiggyY = cmd.Y.Value;
                                    _config.Save();
                                    _overlay.ApplyConfig();
                                    break;
                                case "reset_piggy":
                                    _config.PiggyEnabled = true;
                                    _config.PiggyX = 0.78;
                                    _config.PiggyY = 0.80;
                                    _config.Save();
                                    _overlay.ApplyConfig();
                                    break;
                                case "create_shortcut":
                                    ShortcutHelper.BindOriginalShortcuts(_config);
                                    ShortcutHelper.CreateDesktopShortcut(_config);
                                    break;
                                case "restore_shortcut":
                                    ShortcutHelper.RestoreOriginalShortcuts(_config);
                                    break;
                                case "set_exit_with_antigravity":
                                    if (cmd.Enabled.HasValue)
                                    {
                                        _config.ExitWithAntigravity = cmd.Enabled.Value;
                                        _config.Save();
                                    }
                                    break;
                                case "set_chinese_ui":
                                    // 官方已内置中文汉化，且已彻底移除调试端口与注入模块
                                    _config.ChineseUiEnabled = false;
                                    _config.Save();
                                    break;
                                case "reset_custom":
                                    _config.CustomIntroPath = "";
                                    _config.CustomWallpaperPath = "";
                                    if (_config.Theme == "custom") _config.Theme = "crimson";
                                    _config.Save();
                                    _overlay.ApplyConfig();
                                    break;
                                case "show_panel":
                                    _panel.ShowNearTray();
                                    break;
                                case "quit":
                                    ExitApp();
                                    break;
                            }
                            if (_panel != null) _panel.SyncFromConfig();
                        }));
                        respJson = "{\"ok\":true,\"action\":\"" + act + "\",\"config\":" + _config.ToJson() + "}";
                    }
                    else
                    {
                        statusCode = 400;
                        respJson = "{\"ok\":false,\"error\":\"Missing action\"}";
                    }
                }
                else
                {
                    statusCode = 404;
                    respJson = "{\"ok\":false,\"error\":\"Not found\"}";
                }
            }
            catch (Exception ex)
            {
                statusCode = 500;
                respJson = "{\"ok\":false,\"error\":\"" + ex.Message.Replace("\"", "'") + "\"}";
            }

            return respJson;
        }

        private void ExitApp()
        {
            _running = false;
            try { if (_tcpListener != null) _tcpListener.Stop(); } catch { }
            try
            {
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
            }
            catch { }
            try { if (_panel != null) _panel.Close(); } catch { }
            try { if (_overlay != null) _overlay.ShutdownCleanly(); } catch { }
            Shutdown();
        }

        private static Icon CreateStarTrayIcon()
        {
            using (var bmp = new Bitmap(32, 32))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Dark circular badge
                using (var bgBrush = new LinearGradientBrush(new Rectangle(0, 0, 32, 32),
                    Color.FromArgb(255, 30, 58, 138), Color.FromArgb(255, 88, 28, 135), 45f))
                {
                    g.FillEllipse(bgBrush, 1, 1, 30, 30);
                }

                // Glowing 4-point star
                PointF[] star = new PointF[]
                {
                    new PointF(16, 4),
                    new PointF(19, 13),
                    new PointF(28, 16),
                    new PointF(19, 19),
                    new PointF(16, 28),
                    new PointF(13, 19),
                    new PointF(4, 16),
                    new PointF(13, 13)
                };
                using (var starBrush = new SolidBrush(Color.FromArgb(255, 224, 242, 254)))
                {
                    g.FillPolygon(starBrush, star);
                }

                return Icon.FromHandle(bmp.GetHicon());
            }
        }
    }
}

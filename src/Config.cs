using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using Microsoft.Win32;

namespace AntigravityAura
{
    public static class AutoStartHelper
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "AntigravityAura";

        public static void SyncRegistry(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        string exePath = Assembly.GetExecutingAssembly().Location;
                        if (!string.IsNullOrEmpty(exePath))
                        {
                            key.SetValue(ValueName, "\"" + exePath + "\" --autostart");
                        }
                    }
                    else
                    {
                        key.DeleteValue(ValueName, false);
                    }
                }
            }
            catch
            {
                // Ignore registry access errors in restricted environments
            }
        }
    }

    [DataContract]
    public class AuraConfig
    {
        [DataMember] public bool Enabled { get; set; }
        [DataMember] public bool IntroEnabled { get; set; }
        [DataMember] public double WallpaperOpacity { get; set; }
        [DataMember] public double VideoVolume { get; set; }
        [DataMember] public string Theme { get; set; } // "crimson", "twinstars", "aurora", "moonlight", "custom"
        [DataMember] public string CustomIntroPath { get; set; }
        [DataMember] public string CustomWallpaperPath { get; set; }
        [DataMember] public string IntroSubtitle1 { get; set; }
        [DataMember] public string IntroSubtitle2 { get; set; }
        [DataMember] public bool FullscreenFallback { get; set; }
        [DataMember] public int ControlPort { get; set; }
        [DataMember] public int EffectLevel { get; set; } // 1=Calm, 2=Medium, 3=High, 4=Extra High
        [DataMember] public bool PiggyEnabled { get; set; }
        [DataMember] public double PiggyX { get; set; } // 0.05..0.95
        [DataMember] public double PiggyY { get; set; } // 0.05..0.95
        [DataMember] public bool AutoStartWithWindows { get; set; }
        [DataMember] public string AntigravityPath { get; set; }
        [DataMember] public bool ExitWithAntigravity { get; set; }
        [DataMember] public bool ChineseUiEnabled { get; set; }
        [DataMember] public int CdpPort { get; set; }

        public AuraConfig()
        {
            Enabled = true;
            IntroEnabled = true;
            WallpaperOpacity = 0.24;
            VideoVolume = 0.35;
            Theme = "crimson";
            CustomIntroPath = "";
            CustomWallpaperPath = "";
            IntroSubtitle1 = "Where twin stars align, my blades carve a new horizon.";
            IntroSubtitle2 = "Ready to rewrite the universe?";
            FullscreenFallback = false;
            ControlPort = 18923;
            EffectLevel = 3;
            PiggyEnabled = true;
            PiggyX = 0.78;
            PiggyY = 0.80;
            AutoStartWithWindows = false;
            AntigravityPath = GetDefaultAntigravityPath();
            ExitWithAntigravity = true;
            ChineseUiEnabled = false; // 官方已内置中文汉化，旧自制汉化默认停用
            CdpPort = 19222;
        }

        public static string GetDefaultAntigravityPath()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(localAppData) || localAppData.IndexOf("sandbox.", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return Path.Combine(userProfile, @"AppData\Local\Programs\antigravity\Antigravity.exe");
            }
            return Path.Combine(localAppData, @"Programs\antigravity\Antigravity.exe");
        }

        public static string GetConfigPath()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(baseDir, "config.json");
        }

        public static AuraConfig Load()
        {
            string path = GetConfigPath();
            if (!File.Exists(path))
            {
                var def = new AuraConfig();
                def.Save();
                return def;
            }
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    var ser = new DataContractJsonSerializer(typeof(AuraConfig));
                    var cfg = ser.ReadObject(ms) as AuraConfig;
                    if (cfg != null)
                    {
                        bool needsSave = false;
                        if (json.IndexOf("EffectLevel", StringComparison.Ordinal) < 0) { cfg.EffectLevel = 3; needsSave = true; }
                        if (json.IndexOf("PiggyEnabled", StringComparison.Ordinal) < 0) { cfg.PiggyEnabled = true; needsSave = true; }
                        if (json.IndexOf("PiggyX", StringComparison.Ordinal) < 0) { cfg.PiggyX = 0.78; needsSave = true; }
                        if (json.IndexOf("PiggyY", StringComparison.Ordinal) < 0) { cfg.PiggyY = 0.80; needsSave = true; }
                        if (json.IndexOf("ExitWithAntigravity", StringComparison.Ordinal) < 0) { cfg.ExitWithAntigravity = true; needsSave = true; }
                        if (cfg.ChineseUiEnabled) { cfg.ChineseUiEnabled = false; needsSave = true; }
                        if (json.IndexOf("CdpPort", StringComparison.Ordinal) < 0) { cfg.CdpPort = 19222; needsSave = true; }
                        if (string.IsNullOrEmpty(cfg.AntigravityPath) || cfg.AntigravityPath.IndexOf("sandbox.", StringComparison.OrdinalIgnoreCase) >= 0) { cfg.AntigravityPath = GetDefaultAntigravityPath(); needsSave = true; }
                        if (cfg.AutoStartWithWindows) { cfg.AutoStartWithWindows = false; needsSave = true; }
                        cfg.Normalize();
                        if (needsSave) cfg.Save();
                        return cfg;
                    }
                }
            }
            catch { }
            return new AuraConfig();
        }

        public void Normalize()
        {
            if (WallpaperOpacity < 0.0) WallpaperOpacity = 0.0;
            if (WallpaperOpacity > 0.85) WallpaperOpacity = 0.85;
            if (VideoVolume < 0.0) VideoVolume = 0.0;
            if (VideoVolume > 1.0) VideoVolume = 1.0;
            if (string.IsNullOrEmpty(Theme)) Theme = "crimson";
            if (ControlPort <= 1024 || ControlPort > 65535) ControlPort = 18923;
            if (EffectLevel < 1) EffectLevel = 1;
            if (EffectLevel > 4) EffectLevel = 4;
            if (PiggyX < 0.05 || PiggyX > 0.95) PiggyX = 0.78;
            if (PiggyY < 0.05 || PiggyY > 0.95) PiggyY = 0.80;
            if (CustomIntroPath == null) CustomIntroPath = "";
            if (CustomWallpaperPath == null) CustomWallpaperPath = "";
            if (IntroSubtitle1 == null) IntroSubtitle1 = "Where twin stars align, my blades carve a new horizon.";
            if (IntroSubtitle2 == null) IntroSubtitle2 = "Ready to rewrite the universe?";
            if (string.IsNullOrEmpty(AntigravityPath) || AntigravityPath.IndexOf("sandbox.", StringComparison.OrdinalIgnoreCase) >= 0) AntigravityPath = GetDefaultAntigravityPath();
            if (CdpPort <= 1024 || CdpPort > 65535) CdpPort = 19222;
            ChineseUiEnabled = false;
            AutoStartWithWindows = false;
        }

        public void Save()
        {
            try
            {
                Normalize();
                string path = GetConfigPath();
                using (var ms = new MemoryStream())
                {
                    var ser = new DataContractJsonSerializer(typeof(AuraConfig));
                    ser.WriteObject(ms, this);
                    string json = Encoding.UTF8.GetString(ms.ToArray());
                    File.WriteAllText(path, json, Encoding.UTF8);
                }
            }
            catch { }
        }

        public string ToJson()
        {
            Normalize();
            using (var ms = new MemoryStream())
            {
                var ser = new DataContractJsonSerializer(typeof(AuraConfig));
                ser.WriteObject(ms, this);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }
    }
}

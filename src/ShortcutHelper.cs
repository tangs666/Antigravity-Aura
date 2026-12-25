using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace AntigravityAura
{
    public static class ShortcutHelper
    {
        public static bool CreateDesktopShortcut(AuraConfig cfg)
        {
            string exePath = Assembly.GetExecutingAssembly().Location;
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath)) return false;

            string workDir = Path.GetDirectoryName(exePath);
            string iconLoc = (!string.IsNullOrEmpty(cfg.AntigravityPath) && File.Exists(cfg.AntigravityPath))
                ? (cfg.AntigravityPath + ",0")
                : (exePath + ",0");

            string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string programsDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);

            string fileName = "Antigravity Aura.lnk";
            bool okDesktop = WriteShortcut(Path.Combine(desktopDir, fileName), exePath, "--with-antigravity", workDir, iconLoc, "启动 Antigravity 并同步播放开场动画");
            bool okStartMenu = WriteShortcut(Path.Combine(programsDir, fileName), exePath, "--with-antigravity", workDir, iconLoc, "启动 Antigravity 并同步播放开场动画");
            return okDesktop || okStartMenu;
        }

        public static bool BindOriginalShortcuts(AuraConfig cfg)
        {
            string exePath = Assembly.GetExecutingAssembly().Location;
            if (string.IsNullOrEmpty(exePath) || !File.Exists(exePath)) return false;

            string workDir = Path.GetDirectoryName(exePath);
            string iconLoc = (!string.IsNullOrEmpty(cfg.AntigravityPath) && File.Exists(cfg.AntigravityPath))
                ? (cfg.AntigravityPath + ",0")
                : (exePath + ",0");

            string backupDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "backup");
            try { Directory.CreateDirectory(backupDir); } catch { }

            string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Antigravity.lnk");
            string startLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Antigravity.lnk");

            BackupIfExists(desktopLnk, Path.Combine(backupDir, "Desktop_Antigravity.lnk"));
            BackupIfExists(startLnk, Path.Combine(backupDir, "StartMenu_Antigravity.lnk"));

            bool okDesktop = WriteShortcut(desktopLnk, exePath, "--with-antigravity", workDir, iconLoc, "启动 Antigravity 并同步播放 0 秒开场动画");
            bool okStartMenu = WriteShortcut(startLnk, exePath, "--with-antigravity", workDir, iconLoc, "启动 Antigravity 并同步播放 0 秒开场动画");

            string auraDesktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Antigravity Aura.lnk");
            if (File.Exists(auraDesktop))
            {
                WriteShortcut(auraDesktop, exePath, "--with-antigravity", workDir, iconLoc, "启动 Antigravity 并同步播放 0 秒开场动画");
            }
            string auraStart = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Antigravity Aura.lnk");
            if (File.Exists(auraStart))
            {
                WriteShortcut(auraStart, exePath, "--with-antigravity", workDir, iconLoc, "启动 Antigravity 并同步播放 0 秒开场动画");
            }

            return okDesktop || okStartMenu;
        }

        public static bool RestoreOriginalShortcuts(AuraConfig cfg)
        {
            string agPath = (!string.IsNullOrEmpty(cfg.AntigravityPath) && File.Exists(cfg.AntigravityPath))
                ? cfg.AntigravityPath
                : AuraConfig.GetDefaultAntigravityPath();
            if (!File.Exists(agPath)) return false;

            string agDir = Path.GetDirectoryName(agPath);
            string iconLoc = agPath + ",0";

            string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Antigravity.lnk");
            string startLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Antigravity.lnk");

            bool okDesktop = WriteShortcut(desktopLnk, agPath, "", agDir, iconLoc, "Antigravity");
            bool okStartMenu = WriteShortcut(startLnk, agPath, "", agDir, iconLoc, "Antigravity");
            return okDesktop || okStartMenu;
        }

        public static bool ReadShortcut(string lnkPath, out string targetPath, out string arguments)
        {
            targetPath = "";
            arguments = "";
            if (string.IsNullOrEmpty(lnkPath) || !File.Exists(lnkPath)) return false;

            object shell = null;
            object shortcut = null;
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return false;
                shell = Activator.CreateInstance(shellType);

                shortcut = shellType.InvokeMember("CreateShortcut",
                    BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                if (shortcut == null) return false;

                Type scType = shortcut.GetType();
                object tObj = scType.InvokeMember("TargetPath", BindingFlags.GetProperty, null, shortcut, null);
                object aObj = scType.InvokeMember("Arguments", BindingFlags.GetProperty, null, shortcut, null);
                targetPath = tObj as string ?? "";
                arguments = aObj as string ?? "";
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                try { if (shortcut != null && Marshal.IsComObject(shortcut)) Marshal.ReleaseComObject(shortcut); } catch { }
                try { if (shell != null && Marshal.IsComObject(shell)) Marshal.ReleaseComObject(shell); } catch { }
            }
        }

        public static bool RestoreSingleShortcut(string lnkPath, string backupLnkPath, AuraConfig cfg, out string detail)
        {
            detail = "";
            string agPath = (!string.IsNullOrEmpty(cfg.AntigravityPath) && File.Exists(cfg.AntigravityPath))
                ? cfg.AntigravityPath
                : AuraConfig.GetDefaultAntigravityPath();
            if (string.IsNullOrEmpty(agPath) || !File.Exists(agPath))
            {
                detail = "未找到官方 Antigravity.exe，无法重建原版快捷方式: " + agPath;
                return false;
            }

            if (!string.IsNullOrEmpty(backupLnkPath) && File.Exists(backupLnkPath))
            {
                string bTarget, bArgs;
                if (ReadShortcut(backupLnkPath, out bTarget, out bArgs) &&
                    bTarget.IndexOf("Antigravity.exe", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    bTarget.IndexOf("AntigravityAura", StringComparison.OrdinalIgnoreCase) < 0 &&
                    bArgs.IndexOf("remote-debugging-port", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    try
                    {
                        File.Copy(backupLnkPath, lnkPath, true);
                        detail = "已从原版备份恢复快捷方式（指向官方 Antigravity.exe，无附加参数）";
                        return true;
                    }
                    catch (Exception ex)
                    {
                        detail = "从备份复制失败: " + ex.Message;
                        return false;
                    }
                }
            }

            string agDir = Path.GetDirectoryName(agPath);
            string iconLoc = agPath + ",0";
            bool ok = WriteShortcut(lnkPath, agPath, "", agDir, iconLoc, "Antigravity");
            detail = ok ? "已重建指向官方 Antigravity.exe 的纯净快捷方式（无附加参数）" : "写入官方快捷方式失败（可能无权限或文件被占用）";
            return ok;
        }

        private static void BackupIfExists(string srcLnk, string dstBackup)
        {
            try
            {
                if (File.Exists(srcLnk) && !File.Exists(dstBackup))
                {
                    File.Copy(srcLnk, dstBackup, false);
                }
            }
            catch { }
        }

        private static bool WriteShortcut(string lnkPath, string targetPath, string arguments, string workingDir, string iconLocation, string description)
        {
            object shell = null;
            object shortcut = null;
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return false;
                shell = Activator.CreateInstance(shellType);

                shortcut = shellType.InvokeMember("CreateShortcut",
                    BindingFlags.InvokeMethod, null, shell, new object[] { lnkPath });
                if (shortcut == null) return false;

                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
                scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { arguments });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { iconLocation });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                return File.Exists(lnkPath);
            }
            catch
            {
                return false;
            }
            finally
            {
                try { if (shortcut != null && Marshal.IsComObject(shortcut)) Marshal.ReleaseComObject(shortcut); } catch { }
                try { if (shell != null && Marshal.IsComObject(shell)) Marshal.ReleaseComObject(shell); } catch { }
            }
        }
    }
}

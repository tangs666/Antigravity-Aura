using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace AntigravityAura
{
    [DataContract]
    public class UninstallPlanItem
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "action")] public string Action { get; set; }
        [DataMember(Name = "targetPath")] public string TargetPath { get; set; }
        [DataMember(Name = "exists")] public bool Exists { get; set; }
        [DataMember(Name = "note")] public string Note { get; set; }
    }

    [DataContract]
    public class UninstallItemResult
    {
        [DataMember(Name = "id")] public string Id { get; set; }
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "targetPath")] public string TargetPath { get; set; }
        [DataMember(Name = "status")] public string Status { get; set; } // "成功" | "已跳过" | "失败"
        [DataMember(Name = "detail")] public string Detail { get; set; }
    }

    [DataContract]
    public class UninstallPreviewResponse
    {
        [DataMember(Name = "ok")] public bool Ok { get; set; }
        [DataMember(Name = "protectedItems")] public List<string> ProtectedItems { get; set; }
        [DataMember(Name = "items")] public List<UninstallPlanItem> Items { get; set; }
        [DataMember(Name = "snapshotNote")] public string SnapshotNote { get; set; }
    }

    [DataContract]
    public class UninstallExecutionResult
    {
        [DataMember(Name = "ok")] public bool Ok { get; set; }
        [DataMember(Name = "backupDir")] public string BackupDir { get; set; }
        [DataMember(Name = "backupOk")] public bool BackupOk { get; set; }
        [DataMember(Name = "backupDetail")] public string BackupDetail { get; set; }
        [DataMember(Name = "succeeded")] public int Succeeded { get; set; }
        [DataMember(Name = "skipped")] public int Skipped { get; set; }
        [DataMember(Name = "failed")] public int Failed { get; set; }
        [DataMember(Name = "items")] public List<UninstallItemResult> Items { get; set; }
        [DataMember(Name = "snapshotNote")] public string SnapshotNote { get; set; }
    }

    public static class UninstallHelper
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "AntigravityAura";

        public static string GetInstalledPluginDir()
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(userProfile, @".gemini\config\plugins\antigravity-aura");
        }

        private static string GetRealSpecialFolder(Environment.SpecialFolder folder, string fallbackSubPath)
        {
            string p = Environment.GetFolderPath(folder);
            if (!string.IsNullOrEmpty(p) && p.IndexOf("sandbox.", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return p;
            }
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return Path.Combine(userProfile, fallbackSubPath);
        }

        private static string GetDesktopDir()
        {
            return GetRealSpecialFolder(Environment.SpecialFolder.DesktopDirectory, "Desktop");
        }

        private static string GetStartMenuProgramsDir()
        {
            return GetRealSpecialFolder(Environment.SpecialFolder.Programs, @"AppData\Roaming\Microsoft\Windows\Start Menu\Programs");
        }

        public static UninstallPreviewResponse BuildPreview(AuraConfig cfg)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string desktopDir = GetDesktopDir();
            string programsDir = GetStartMenuProgramsDir();
            string pluginDir = GetInstalledPluginDir();

            string desktopAgLnk = Path.Combine(desktopDir, "Antigravity.lnk");
            string startAgLnk = Path.Combine(programsDir, "Antigravity.lnk");
            string desktopAuraLnk = Path.Combine(desktopDir, "Antigravity Aura.lnk");
            string startAuraLnk = Path.Combine(programsDir, "Antigravity Aura.lnk");
            string legacyDictPath = Path.Combine(baseDir, "dict_zh.json");
            string configPath = Path.Combine(baseDir, "config.json");
            string errorLogPath = Path.Combine(baseDir, "error.log");
            string effortLogPath = Path.Combine(baseDir, "effort_sync.log");

            var items = new List<UninstallPlanItem>();

            string dTarget, dArgs;
            bool dExists = ShortcutHelper.ReadShortcut(desktopAgLnk, out dTarget, out dArgs);
            bool dNeedsRestore = dExists && (
                dTarget.IndexOf("AntigravityAura", StringComparison.OrdinalIgnoreCase) >= 0 ||
                dArgs.IndexOf("with-antigravity", StringComparison.OrdinalIgnoreCase) >= 0 ||
                dArgs.IndexOf("remote-debugging-port", StringComparison.OrdinalIgnoreCase) >= 0);
            items.Add(new UninstallPlanItem
            {
                Id = "restore_desktop_ag_lnk",
                Name = "恢复桌面官方 Antigravity 快捷方式",
                Action = dNeedsRestore ? "恢复为官方默认" : "检查（已是官方默认或不存在）",
                TargetPath = desktopAgLnk,
                Exists = dNeedsRestore,
                Note = dNeedsRestore ? ("当前指向: " + dTarget + " " + dArgs).Trim() : (dExists ? "当前已指向官方默认" : "桌面无此快捷方式")
            });

            string sTarget, sArgs;
            bool sExists = ShortcutHelper.ReadShortcut(startAgLnk, out sTarget, out sArgs);
            bool sNeedsRestore = sExists && (
                sTarget.IndexOf("AntigravityAura", StringComparison.OrdinalIgnoreCase) >= 0 ||
                sArgs.IndexOf("with-antigravity", StringComparison.OrdinalIgnoreCase) >= 0 ||
                sArgs.IndexOf("remote-debugging-port", StringComparison.OrdinalIgnoreCase) >= 0);
            items.Add(new UninstallPlanItem
            {
                Id = "restore_start_ag_lnk",
                Name = "恢复开始菜单官方 Antigravity 快捷方式",
                Action = sNeedsRestore ? "恢复为官方默认" : "检查（已是官方默认或不存在）",
                TargetPath = startAgLnk,
                Exists = sNeedsRestore,
                Note = sNeedsRestore ? ("当前指向: " + sTarget + " " + sArgs).Trim() : (sExists ? "当前已指向官方默认" : "开始菜单无此快捷方式")
            });

            items.Add(new UninstallPlanItem
            {
                Id = "delete_desktop_aura_lnk",
                Name = "删除自建桌面快捷方式 (Antigravity Aura)",
                Action = "删除文件",
                TargetPath = desktopAuraLnk,
                Exists = File.Exists(desktopAuraLnk),
                Note = File.Exists(desktopAuraLnk) ? "将备份后删除" : "不存在，将跳过"
            });

            items.Add(new UninstallPlanItem
            {
                Id = "delete_start_aura_lnk",
                Name = "删除自建开始菜单快捷方式 (Antigravity Aura)",
                Action = "删除文件",
                TargetPath = startAuraLnk,
                Exists = File.Exists(startAuraLnk),
                Note = File.Exists(startAuraLnk) ? "将备份后删除" : "不存在，将跳过"
            });

            items.Add(new UninstallPlanItem
            {
                Id = "delete_plugin_dir",
                Name = "删除自建 Antigravity 插件目录",
                Action = "备份并删除目录",
                TargetPath = pluginDir,
                Exists = Directory.Exists(pluginDir),
                Note = Directory.Exists(pluginDir) ? "仅删除 antigravity-aura 插件，不影响其他插件" : "不存在，将跳过"
            });

            bool regExists = HasAutoStartRegistryValue();
            items.Add(new UninstallPlanItem
            {
                Id = "delete_reg_autostart",
                Name = "清理注册表开机自启项",
                Action = "删除注册表键值",
                TargetPath = @"HKCU\" + RunKeyPath + "\\" + RunValueName,
                Exists = regExists,
                Note = regExists ? "将删除自启项" : "未设置，将跳过"
            });

            items.Add(new UninstallPlanItem
            {
                Id = "delete_legacy_dict",
                Name = "清理根目录旧版自制汉化文件（如残留）",
                Action = "备份并删除文件",
                TargetPath = legacyDictPath,
                Exists = File.Exists(legacyDictPath),
                Note = File.Exists(legacyDictPath) ? "归档版与 Git 快照仍保留" : "已归档/根目录无残留，将跳过"
            });

            bool hasRuntimeFiles = File.Exists(configPath) || File.Exists(errorLogPath) || File.Exists(effortLogPath);
            items.Add(new UninstallPlanItem
            {
                Id = "delete_runtime_config_logs",
                Name = "清理本程序运行配置与日志 (config.json / *.log)",
                Action = "备份并删除文件",
                TargetPath = baseDir,
                Exists = hasRuntimeFiles,
                Note = hasRuntimeFiles ? "将先备份到 backup\\uninstall_<时间>\\ 再清理" : "无运行时配置/日志，将跳过"
            });

            var protectedList = new List<string>
            {
                "Antigravity 官方程序本体与安装目录（绝不卸载、绝不修改）",
                "官方账号登录态、凭据与设置",
                "全部历史聊天记录与对话数据",
                "浏览器数据、下载目录与你的工作区代码",
                "AntigravityAura 源码历史与快照（tag: snapshot-pre-official-zh）"
            };

            return new UninstallPreviewResponse
            {
                Ok = true,
                ProtectedItems = protectedList,
                Items = items,
                SnapshotNote = "卸载前会自动备份至 backup\\uninstall_<时间戳>\\ 并附带回滚脚本；旧版本与旧自制汉化也始终可通过 Git 快照 `git checkout snapshot-pre-official-zh` 找回。"
            };
        }

        public static UninstallExecutionResult ExecuteUninstall(AuraConfig cfg)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string desktopDir = GetDesktopDir();
            string programsDir = GetStartMenuProgramsDir();
            string pluginDir = GetInstalledPluginDir();

            string desktopAgLnk = Path.Combine(desktopDir, "Antigravity.lnk");
            string startAgLnk = Path.Combine(programsDir, "Antigravity.lnk");
            string desktopAuraLnk = Path.Combine(desktopDir, "Antigravity Aura.lnk");
            string startAuraLnk = Path.Combine(programsDir, "Antigravity Aura.lnk");
            string legacyDictPath = Path.Combine(baseDir, "dict_zh.json");
            string configPath = Path.Combine(baseDir, "config.json");
            string errorLogPath = Path.Combine(baseDir, "error.log");
            string effortLogPath = Path.Combine(baseDir, "effort_sync.log");

            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string backupDir = Path.Combine(Path.Combine(baseDir, "backup"), "uninstall_" + stamp);
            bool backupOk = false;
            string backupDetail = "";

            try
            {
                Directory.CreateDirectory(backupDir);
                string scBak = Path.Combine(backupDir, "shortcuts");
                string rtBak = Path.Combine(backupDir, "runtime");
                string plBak = Path.Combine(backupDir, "plugin_antigravity-aura");
                Directory.CreateDirectory(scBak);
                Directory.CreateDirectory(rtBak);

                CopyFileIfExists(desktopAgLnk, Path.Combine(scBak, "Desktop_Antigravity.lnk"));
                CopyFileIfExists(startAgLnk, Path.Combine(scBak, "StartMenu_Antigravity.lnk"));
                CopyFileIfExists(desktopAuraLnk, Path.Combine(scBak, "Desktop_Antigravity_Aura.lnk"));
                CopyFileIfExists(startAuraLnk, Path.Combine(scBak, "StartMenu_Antigravity_Aura.lnk"));
                CopyFileIfExists(configPath, Path.Combine(rtBak, "config.json"));
                CopyFileIfExists(errorLogPath, Path.Combine(rtBak, "error.log"));
                CopyFileIfExists(effortLogPath, Path.Combine(rtBak, "effort_sync.log"));
                CopyFileIfExists(legacyDictPath, Path.Combine(rtBak, "dict_zh.json"));
                if (Directory.Exists(pluginDir))
                {
                    CopyDirectoryRecursive(pluginDir, plBak);
                }

                WriteRollbackInstructions(backupDir, baseDir, pluginDir);
                backupOk = true;
                backupDetail = "已创建回滚备份与恢复脚本: " + backupDir;
            }
            catch (Exception ex)
            {
                backupOk = false;
                backupDetail = "备份创建失败: " + ex.Message;
            }

            var results = new List<UninstallItemResult>();

            // 1. Restore Desktop Antigravity.lnk
            results.Add(RestoreShortcutItem(
                "restore_desktop_ag_lnk",
                "恢复桌面官方 Antigravity 快捷方式",
                desktopAgLnk,
                Path.Combine(Path.Combine(baseDir, "backup"), "Desktop_Antigravity.lnk"),
                cfg));

            // 2. Restore Start Menu Antigravity.lnk
            results.Add(RestoreShortcutItem(
                "restore_start_ag_lnk",
                "恢复开始菜单官方 Antigravity 快捷方式",
                startAgLnk,
                Path.Combine(Path.Combine(baseDir, "backup"), "StartMenu_Antigravity.lnk"),
                cfg));

            // 3. Delete Desktop Antigravity Aura.lnk
            results.Add(DeleteFileItem("delete_desktop_aura_lnk", "删除自建桌面快捷方式 (Antigravity Aura)", desktopAuraLnk));

            // 4. Delete Start Menu Antigravity Aura.lnk
            results.Add(DeleteFileItem("delete_start_aura_lnk", "删除自建开始菜单快捷方式 (Antigravity Aura)", startAuraLnk));

            // 5. Delete installed Antigravity plugin folder
            results.Add(DeleteDirectoryItem("delete_plugin_dir", "删除自建 Antigravity 插件目录", pluginDir));

            // 6. Delete registry autostart
            results.Add(DeleteRegistryAutostartItem());

            // 7. Delete legacy root dict_zh.json if present
            results.Add(DeleteFileItem("delete_legacy_dict", "清理根目录旧版自制汉化文件", legacyDictPath));

            // 8. Delete runtime config & logs
            results.Add(DeleteRuntimeFilesItem(baseDir, new[] { configPath, errorLogPath, effortLogPath }));

            int succeeded = 0, skipped = 0, failed = 0;
            foreach (var r in results)
            {
                if (r.Status == "成功") succeeded++;
                else if (r.Status == "已跳过") skipped++;
                else failed++;
            }

            var execResult = new UninstallExecutionResult
            {
                Ok = (failed == 0),
                BackupDir = backupDir,
                BackupOk = backupOk,
                BackupDetail = backupDetail,
                Succeeded = succeeded,
                Skipped = skipped,
                Failed = failed,
                Items = results,
                SnapshotNote = "旧版本源码与旧汉化均保留在 Git 快照（tag: snapshot-pre-official-zh），本地回滚包见: " + backupDir
            };

            try
            {
                if (Directory.Exists(backupDir))
                {
                    File.WriteAllText(Path.Combine(backupDir, "uninstall_report.txt"), FormatExecutionReportText(execResult), Encoding.UTF8);
                }
            }
            catch { }

            return execResult;
        }

        private static UninstallItemResult RestoreShortcutItem(string id, string name, string lnkPath, string origBackupPath, AuraConfig cfg)
        {
            if (!File.Exists(lnkPath))
            {
                return new UninstallItemResult { Id = id, Name = name, TargetPath = lnkPath, Status = "已跳过", Detail = "该快捷方式不存在" };
            }

            string target, args;
            if (ShortcutHelper.ReadShortcut(lnkPath, out target, out args))
            {
                bool isOurs = target.IndexOf("AntigravityAura", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              args.IndexOf("with-antigravity", StringComparison.OrdinalIgnoreCase) >= 0 ||
                              args.IndexOf("remote-debugging-port", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!isOurs)
                {
                    return new UninstallItemResult { Id = id, Name = name, TargetPath = lnkPath, Status = "已跳过", Detail = "当前已是官方原版快捷方式，无需修改" };
                }
            }

            string detail;
            bool ok = ShortcutHelper.RestoreSingleShortcut(lnkPath, origBackupPath, cfg, out detail);
            return new UninstallItemResult
            {
                Id = id,
                Name = name,
                TargetPath = lnkPath,
                Status = ok ? "成功" : "失败",
                Detail = detail
            };
        }

        private static UninstallItemResult DeleteFileItem(string id, string name, string path)
        {
            if (!File.Exists(path))
            {
                return new UninstallItemResult { Id = id, Name = name, TargetPath = path, Status = "已跳过", Detail = "文件不存在" };
            }
            try
            {
                File.Delete(path);
                if (File.Exists(path))
                {
                    return new UninstallItemResult { Id = id, Name = name, TargetPath = path, Status = "失败", Detail = "调用删除后文件仍然存在" };
                }
                return new UninstallItemResult { Id = id, Name = name, TargetPath = path, Status = "成功", Detail = "已删除" };
            }
            catch (Exception ex)
            {
                return new UninstallItemResult { Id = id, Name = name, TargetPath = path, Status = "失败", Detail = ex.Message };
            }
        }

        private static UninstallItemResult DeleteDirectoryItem(string id, string name, string dirPath)
        {
            if (!Directory.Exists(dirPath))
            {
                return new UninstallItemResult { Id = id, Name = name, TargetPath = dirPath, Status = "已跳过", Detail = "目录不存在" };
            }
            try
            {
                // Ensure no read-only attributes block removal
                foreach (string f in Directory.GetFiles(dirPath, "*", SearchOption.AllDirectories))
                {
                    try { File.SetAttributes(f, FileAttributes.Normal); } catch { }
                }
                Directory.Delete(dirPath, true);
                if (Directory.Exists(dirPath))
                {
                    return new UninstallItemResult { Id = id, Name = name, TargetPath = dirPath, Status = "失败", Detail = "目录删除后仍然存在（可能被进程占用）" };
                }
                return new UninstallItemResult { Id = id, Name = name, TargetPath = dirPath, Status = "成功", Detail = "已删除配套插件目录" };
            }
            catch (Exception ex)
            {
                string hint = dirPath.IndexOf("antigravity-aura", StringComparison.OrdinalIgnoreCase) >= 0
                    ? "（原因：Antigravity 正在运行并加载了该插件进程，导致目录被占用；请先关闭 Antigravity 后双击 一键卸载_AntigravityAura.bat 即可完成删除）"
                    : "";
                return new UninstallItemResult { Id = id, Name = name, TargetPath = dirPath, Status = "失败", Detail = ex.Message + hint };
            }
        }

        private static bool HasAutoStartRegistryValue()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    return key != null && key.GetValue(RunValueName) != null;
                }
            }
            catch { return false; }
        }

        private static UninstallItemResult DeleteRegistryAutostartItem()
        {
            string target = @"HKCU\" + RunKeyPath + "\\" + RunValueName;
            if (!HasAutoStartRegistryValue())
            {
                return new UninstallItemResult { Id = "delete_reg_autostart", Name = "清理注册表开机自启项", TargetPath = target, Status = "已跳过", Detail = "未设置自启项" };
            }
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
                {
                    if (key != null) key.DeleteValue(RunValueName, false);
                }
                bool stillThere = HasAutoStartRegistryValue();
                return new UninstallItemResult
                {
                    Id = "delete_reg_autostart",
                    Name = "清理注册表开机自启项",
                    TargetPath = target,
                    Status = stillThere ? "失败" : "成功",
                    Detail = stillThere ? "删除后键值仍然存在" : "已移除开机自启项"
                };
            }
            catch (Exception ex)
            {
                return new UninstallItemResult { Id = "delete_reg_autostart", Name = "清理注册表开机自启项", TargetPath = target, Status = "失败", Detail = ex.Message };
            }
        }

        private static UninstallItemResult DeleteRuntimeFilesItem(string baseDir, string[] paths)
        {
            var deleted = new List<string>();
            var errors = new List<string>();
            foreach (string p in paths)
            {
                if (!File.Exists(p)) continue;
                try
                {
                    File.Delete(p);
                    if (File.Exists(p)) errors.Add(Path.GetFileName(p) + ": 删除后仍存在");
                    else deleted.Add(Path.GetFileName(p));
                }
                catch (Exception ex)
                {
                    errors.Add(Path.GetFileName(p) + ": " + ex.Message);
                }
            }

            if (errors.Count > 0)
            {
                return new UninstallItemResult
                {
                    Id = "delete_runtime_config_logs",
                    Name = "清理本程序运行配置与日志",
                    TargetPath = baseDir,
                    Status = "失败",
                    Detail = "部分失败 -> " + string.Join("; ", errors.ToArray())
                };
            }
            if (deleted.Count == 0)
            {
                return new UninstallItemResult
                {
                    Id = "delete_runtime_config_logs",
                    Name = "清理本程序运行配置与日志",
                    TargetPath = baseDir,
                    Status = "已跳过",
                    Detail = "无运行时配置或日志文件"
                };
            }
            return new UninstallItemResult
            {
                Id = "delete_runtime_config_logs",
                Name = "清理本程序运行配置与日志",
                TargetPath = baseDir,
                Status = "成功",
                Detail = "已删除: " + string.Join(", ", deleted.ToArray())
            };
        }

        private static void CopyFileIfExists(string src, string dst)
        {
            if (File.Exists(src))
            {
                File.Copy(src, dst, true);
            }
        }

        private static void CopyDirectoryRecursive(string srcDir, string dstDir)
        {
            Directory.CreateDirectory(dstDir);
            foreach (string file in Directory.GetFiles(srcDir))
            {
                File.Copy(file, Path.Combine(dstDir, Path.GetFileName(file)), true);
            }
            foreach (string sub in Directory.GetDirectories(srcDir))
            {
                CopyDirectoryRecursive(sub, Path.Combine(dstDir, Path.GetFileName(sub)));
            }
        }

        private static void WriteRollbackInstructions(string backupDir, string baseDir, string pluginDir)
        {
            string readme =
                "Antigravity Aura 一键卸载回滚备份\r\n" +
                "========================================\r\n" +
                "备份时间: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" +
                "程序目录: " + baseDir + "\r\n" +
                "插件目录: " + pluginDir + "\r\n\r\n" +
                "【一键回滚方式】\r\n" +
                "1. 在 PowerShell 中运行本目录下的 restore_from_backup.ps1 即可恢复卸载前的配置、快捷方式与插件目录。\r\n" +
                "2. 如需找回历史版本或旧版自制汉化，请在仓库目录执行：\r\n" +
                "   git checkout snapshot-pre-official-zh\r\n\r\n" +
                "【说明】\r\n" +
                "本次卸载从未修改或删除 Antigravity 官方本体、账号、聊天记录、浏览器或下载目录。\r\n";
            File.WriteAllText(Path.Combine(backupDir, "ROLLBACK_README.txt"), readme, Encoding.UTF8);

            string ps1 =
                "$ErrorActionPreference = 'Stop'\r\n" +
                "$bak = Split-Path -Parent $MyInvocation.MyCommand.Path\r\n" +
                "$baseDir = '" + baseDir.TrimEnd('\\').Replace("'", "''") + "'\r\n" +
                "$pluginDir = '" + pluginDir.Replace("'", "''") + "'\r\n" +
                "$desktop = [Environment]::GetFolderPath('DesktopDirectory')\r\n" +
                "$progs = [Environment]::GetFolderPath('Programs')\r\n" +
                "if (Test-Path (Join-Path $bak 'runtime\\config.json')) { Copy-Item (Join-Path $bak 'runtime\\config.json') (Join-Path $baseDir 'config.json') -Force }\r\n" +
                "if (Test-Path (Join-Path $bak 'plugin_antigravity-aura')) {\r\n" +
                "  New-Item -ItemType Directory -Force -Path (Split-Path -Parent $pluginDir) | Out-Null\r\n" +
                "  Copy-Item (Join-Path $bak 'plugin_antigravity-aura') $pluginDir -Recurse -Force\r\n" +
                "}\r\n" +
                "if (Test-Path (Join-Path $bak 'shortcuts\\Desktop_Antigravity.lnk')) { Copy-Item (Join-Path $bak 'shortcuts\\Desktop_Antigravity.lnk') (Join-Path $desktop 'Antigravity.lnk') -Force }\r\n" +
                "if (Test-Path (Join-Path $bak 'shortcuts\\Desktop_Antigravity_Aura.lnk')) { Copy-Item (Join-Path $bak 'shortcuts\\Desktop_Antigravity_Aura.lnk') (Join-Path $desktop 'Antigravity Aura.lnk') -Force }\r\n" +
                "if (Test-Path (Join-Path $bak 'shortcuts\\StartMenu_Antigravity_Aura.lnk')) { Copy-Item (Join-Path $bak 'shortcuts\\StartMenu_Antigravity_Aura.lnk') (Join-Path $progs 'Antigravity Aura.lnk') -Force }\r\n" +
                "Write-Host '回滚完成！'\r\n";
            File.WriteAllText(Path.Combine(backupDir, "restore_from_backup.ps1"), ps1, Encoding.UTF8);
        }

        public static string FormatExecutionReportText(UninstallExecutionResult res)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Antigravity Aura 一键卸载结果清单");
            sb.AppendLine("========================================");
            sb.AppendLine("总体结果: " + (res.Ok ? "全部完成（0 失败）" : ("存在失败项（失败 " + res.Failed + " 项）")));
            sb.AppendLine("统计: 成功 " + res.Succeeded + " 项 | 已跳过 " + res.Skipped + " 项 | 失败 " + res.Failed + " 项");
            sb.AppendLine("回滚备份: " + (res.BackupOk ? "[成功] " : "[失败] ") + res.BackupDetail);
            sb.AppendLine();
            foreach (var item in res.Items)
            {
                sb.AppendLine("[" + item.Status + "] " + item.Name);
                sb.AppendLine("    目标: " + item.TargetPath);
                sb.AppendLine("    详情: " + item.Detail);
            }
            sb.AppendLine();
            sb.AppendLine("快照与回滚说明: " + res.SnapshotNote);
            return sb.ToString();
        }

        public static string ToJson<T>(T obj)
        {
            using (var ms = new MemoryStream())
            {
                var ser = new DataContractJsonSerializer(typeof(T));
                ser.WriteObject(ms, obj);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public static void ShowInteractiveUninstallDialog(AuraConfig cfg, Action onUninstallCompletedAndExit)
        {
            var preview = BuildPreview(cfg);
            var dlg = new Window
            {
                Title = "Antigravity Aura - 安全一键卸载",
                Width = 540,
                Height = 560,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = new SolidColorBrush(Color.FromRgb(14, 16, 25)),
                Foreground = new SolidColorBrush(Color.FromRgb(241, 245, 249)),
                ResizeMode = ResizeMode.NoResize,
                Topmost = true
            };

            var root = new Grid { Margin = new Thickness(18) };
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var hdr = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
            hdr.Children.Add(new TextBlock
            {
                Text = "🛡 安全一键卸载（仅清理自建项，绝不动反重力本体）",
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113))
            });
            hdr.Children.Add(new TextBlock
            {
                Text = preview.SnapshotNote,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                Margin = new Thickness(0, 4, 0, 0)
            });
            Grid.SetRow(hdr, 0);
            root.Children.Add(hdr);

            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var bodyPanel = new StackPanel();

            bodyPanel.Children.Add(new TextBlock
            {
                Text = "以下项目将被恢复或删除：",
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                Margin = new Thickness(0, 2, 0, 6)
            });

            foreach (var it in preview.Items)
            {
                var card = new Border
                {
                    CornerRadius = new CornerRadius(8),
                    Background = new SolidColorBrush(Color.FromArgb(120, 30, 35, 52)),
                    BorderBrush = new SolidColorBrush(it.Exists ? Color.FromArgb(130, 248, 113, 113) : Color.FromArgb(60, 100, 116, 139)),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(10, 7, 10, 7),
                    Margin = new Thickness(0, 0, 0, 6)
                };
                var sp = new StackPanel();
                sp.Children.Add(new TextBlock
                {
                    Text = (it.Exists ? "● " : "○ ") + it.Name + "  [" + it.Action + "]",
                    FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(it.Exists ? Color.FromRgb(254, 202, 202) : Color.FromRgb(148, 163, 184))
                });
                sp.Children.Add(new TextBlock
                {
                    Text = it.TargetPath,
                    FontFamily = new FontFamily("Consolas, Segoe UI"),
                    FontSize = 10.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 2, 0, 0)
                });
                sp.Children.Add(new TextBlock
                {
                    Text = it.Note,
                    FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                    FontSize = 11,
                    Foreground = new SolidColorBrush(Color.FromRgb(203, 213, 225)),
                    Margin = new Thickness(0, 2, 0, 0)
                });
                card.Child = sp;
                bodyPanel.Children.Add(card);
            }

            var safeBox = new Border
            {
                CornerRadius = new CornerRadius(8),
                Background = new SolidColorBrush(Color.FromArgb(70, 20, 83, 45)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(140, 74, 222, 128)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(0, 6, 0, 4)
            };
            var safeStack = new StackPanel();
            safeStack.Children.Add(new TextBlock
            {
                Text = "✓ 以下官方与个人数据绝不触碰：",
                FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(134, 239, 172))
            });
            foreach (var p in preview.ProtectedItems)
            {
                safeStack.Children.Add(new TextBlock
                {
                    Text = "  • " + p,
                    FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                    FontSize = 11,
                    Foreground = new SolidColorBrush(Color.FromRgb(220, 252, 231)),
                    Margin = new Thickness(0, 2, 0, 0)
                });
            }
            safeBox.Child = safeStack;
            bodyPanel.Children.Add(safeBox);

            scroll.Content = bodyPanel;
            Grid.SetRow(scroll, 1);
            root.Children.Add(scroll);

            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 12, 0, 0)
            };

            var btnCancel = new Button
            {
                Content = "取消",
                Width = 90,
                Height = 32,
                Margin = new Thickness(0, 0, 10, 0),
                Background = new SolidColorBrush(Color.FromRgb(51, 65, 85)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            btnCancel.Click += (s, e) => dlg.Close();

            var btnConfirm = new Button
            {
                Content = "确认备份并卸载",
                Width = 148,
                Height = 32,
                Background = new SolidColorBrush(Color.FromRgb(220, 38, 38)),
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };

            btnConfirm.Click += (s, e) =>
            {
                btnConfirm.IsEnabled = false;
                btnCancel.IsEnabled = false;
                var res = ExecuteUninstall(cfg);

                bodyPanel.Children.Clear();
                bodyPanel.Children.Add(new TextBlock
                {
                    Text = res.Ok
                        ? ("卸载已完成：成功 " + res.Succeeded + " 项，跳过 " + res.Skipped + " 项，失败 0 项")
                        : ("卸载已执行但存在失败项：成功 " + res.Succeeded + " 项，跳过 " + res.Skipped + " 项，失败 " + res.Failed + " 项"),
                    FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(res.Ok ? Color.FromRgb(74, 222, 128) : Color.FromRgb(251, 191, 36)),
                    Margin = new Thickness(0, 2, 0, 6)
                });
                bodyPanel.Children.Add(new TextBlock
                {
                    Text = (res.BackupOk ? "✓ " : "✕ ") + res.BackupDetail,
                    FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                    FontSize = 11.5,
                    Foreground = new SolidColorBrush(Color.FromRgb(147, 197, 253)),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 8)
                });

                foreach (var r in res.Items)
                {
                    Color badgeCol = r.Status == "成功"
                        ? Color.FromRgb(74, 222, 128)
                        : (r.Status == "已跳过" ? Color.FromRgb(148, 163, 184) : Color.FromRgb(248, 113, 113));
                    var card = new Border
                    {
                        CornerRadius = new CornerRadius(8),
                        Background = new SolidColorBrush(Color.FromArgb(120, 30, 35, 52)),
                        BorderBrush = new SolidColorBrush(badgeCol),
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(10, 6, 10, 6),
                        Margin = new Thickness(0, 0, 0, 6)
                    };
                    var sp = new StackPanel();
                    sp.Children.Add(new TextBlock
                    {
                        Text = "[" + r.Status + "] " + r.Name,
                        FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                        FontSize = 12,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = new SolidColorBrush(badgeCol)
                    });
                    sp.Children.Add(new TextBlock
                    {
                        Text = r.Detail,
                        FontFamily = new FontFamily("Microsoft YaHei UI, Segoe UI"),
                        FontSize = 11,
                        Foreground = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 2, 0, 0)
                    });
                    card.Child = sp;
                    bodyPanel.Children.Add(card);
                }

                btnRow.Children.Clear();
                if (res.BackupOk && Directory.Exists(res.BackupDir))
                {
                    var btnOpenBak = new Button
                    {
                        Content = "打开备份目录",
                        Width = 110,
                        Height = 32,
                        Margin = new Thickness(0, 0, 10, 0),
                        Background = new SolidColorBrush(Color.FromRgb(51, 65, 85)),
                        Foreground = Brushes.White,
                        BorderThickness = new Thickness(0),
                        Cursor = Cursors.Hand
                    };
                    btnOpenBak.Click += (s2, e2) =>
                    {
                        try { Process.Start("explorer.exe", res.BackupDir); } catch { }
                    };
                    btnRow.Children.Add(btnOpenBak);
                }

                var btnDone = new Button
                {
                    Content = "完成并退出 Aura",
                    Width = 138,
                    Height = 32,
                    Background = new SolidColorBrush(Color.FromRgb(22, 163, 74)),
                    Foreground = Brushes.White,
                    FontWeight = FontWeights.Bold,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand
                };
                btnDone.Click += (s2, e2) =>
                {
                    dlg.Close();
                    if (onUninstallCompletedAndExit != null) onUninstallCompletedAndExit();
                };
                btnRow.Children.Add(btnDone);
            };

            btnRow.Children.Add(btnCancel);
            btnRow.Children.Add(btnConfirm);
            Grid.SetRow(btnRow, 2);
            root.Children.Add(btnRow);

            dlg.Content = root;
            dlg.ShowDialog();
        }
    }
}

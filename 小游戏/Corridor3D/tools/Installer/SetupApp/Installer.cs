using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace MengshouSetup
{
    /// <summary>安装包与卸载登记共用的标识（必须与 UninstallApp/Program.cs 里的常量保持一致）。</summary>
    internal static class AppInfo
    {
        public const string AppKey = "MengshouParty-WolfTutorial";
        public const string DisplayName = "猛兽派对 · 狼人杀教学演示";
        public const string ShortcutName = "猛兽派对 · 狼人杀教学演示.lnk";
        public const string Version = "1.0.0";
        public const string Publisher = "猛兽派对狼人杀教学演示";
        public const string Comments = "3D 走廊狼人杀教学演示：24 个角色全部可训练";
        public const string GameExe = "Corridor3D.exe";
        public const string UninstallerExe = "卸载程序.exe";

        public static string DefaultInstallDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Programs", "猛兽派对狼人杀教学演示");
            }
        }

        public static string UninstallKeyPath
        {
            get { return @"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + AppKey; }
        }
    }

    internal sealed class InstallOptions
    {
        public string Dir;
        public bool DesktopShortcut = true;
        public bool StartMenuShortcut = true;
    }

    /// <summary>
    /// 「仅当前用户」安装逻辑：释放文件到 %LOCALAPPDATA%\Programs\猛兽派对狼人杀教学演示，
    /// 创建桌面 / 开始菜单快捷方式，写 HKCU 卸载登记项（控制面板「程序和功能」与「设置 → 应用」都读它）。
    /// 全程不写 HKLM、不需要管理员权限，不弹 UAC。
    /// </summary>
    internal static class Installer
    {
        public static string NormalizeInstallDir(string dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) return null;
            dir = dir.Trim().Trim('"');
            try { dir = Path.GetFullPath(dir); } catch { return null; }
            dir = dir.TrimEnd('\\', '/');
            if (dir.Length == 0) return null;
            // 不允许直接装到盘符根目录（例如 C:\ 或 C:）
            string root = null;
            try { root = Path.GetPathRoot(dir); } catch { }
            if (string.IsNullOrEmpty(root)) return null;
            root = root.TrimEnd('\\', '/');
            if (string.Equals(dir, root, StringComparison.OrdinalIgnoreCase)) return null;
            if (dir.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return null;
            return dir;
        }

        /// <summary>目录里是否已有本游戏（用于判断「覆盖安装」与安全清理旧目录）。</summary>
        public static bool IsOurInstallDir(string dir)
        {
            try
            {
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return false;
                return File.Exists(Path.Combine(dir, AppInfo.GameExe))
                    || File.Exists(Path.Combine(dir, AppInfo.UninstallerExe))
                    || Directory.Exists(Path.Combine(dir, "Corridor3D_Data"));
            }
            catch { return false; }
        }

        /// <summary>读取当前已登记的安装目录（没有则返回 null）。</summary>
        public static string GetRegisteredInstallDir()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(AppInfo.UninstallKeyPath))
                {
                    if (k == null) return null;
                    string s = k.GetValue("InstallLocation") as string;
                    return string.IsNullOrWhiteSpace(s) ? null : s.TrimEnd('\\', '/');
                }
            }
            catch { return null; }
        }

        public static bool IsGameRunning()
        {
            try
            {
                Process[] ps = Process.GetProcessesByName("Corridor3D");
                foreach (Process p in ps)
                {
                    try { p.Dispose(); } catch { }
                }
                return ps.Length > 0;
            }
            catch { return false; }
        }

        /// <summary>执行安装。report(百分比, 状态文案) 会在后台线程里被调用。</summary>
        public static bool Install(InstallOptions o, Action<int, string> report, out string error, out List<string> warnings)
        {
            error = null;
            warnings = new List<string>();
            try
            {
                report(2, "检查安装环境…");
                if (IsGameRunning())
                {
                    error = "游戏正在运行（Corridor3D.exe）。\n请先关闭游戏窗口，再点击「开始安装」。";
                    return false;
                }

                string dir = NormalizeInstallDir(o.Dir);
                if (dir == null)
                {
                    error = "安装文件夹路径无效（不能直接装到磁盘根目录，也不能包含非法字符）。";
                    return false;
                }

                string oldDir = GetRegisteredInstallDir();

                report(4, "准备安装文件夹…");
                if (Directory.Exists(dir))
                {
                    bool empty = true;
                    try { empty = Directory.GetFileSystemEntries(dir).Length == 0; } catch { empty = false; }
                    if (!empty && !IsOurInstallDir(dir))
                    {
                        error = "目标文件夹不是空文件夹：\n" + dir + "\n\n请选择一个空文件夹或新建文件夹，避免误删你的文件。";
                        return false;
                    }
                    if (!empty && !TryDeleteDirectory(dir))
                    {
                        error = "无法清理目标文件夹里的旧文件：\n" + dir + "\n\n可能有文件被占用（例如游戏还开着、资源管理器停在该目录），请关闭后重试。";
                        return false;
                    }
                }
                Directory.CreateDirectory(dir);
                string root = Path.GetFullPath(dir).TrimEnd('\\', '/');
                string rootWithSep = root + Path.DirectorySeparatorChar;

                report(6, "正在释放程序文件…");
                using (Stream s = typeof(Installer).Assembly.GetManifestResourceStream("payload.zip"))
                {
                    if (s == null)
                    {
                        error = "安装包不完整（缺少 payload.zip），请重新获取安装程序。";
                        return false;
                    }
                    using (ZipArchive zip = new ZipArchive(s, ZipArchiveMode.Read, false))
                    {
                        long total = 0;
                        foreach (ZipArchiveEntry e in zip.Entries)
                        {
                            if (!string.IsNullOrEmpty(e.Name)) total += e.Length;
                        }
                        if (total <= 0) total = 1;
                        long done = 0;
                        int lastPct = -1;
                        foreach (ZipArchiveEntry e in zip.Entries)
                        {
                            if (string.IsNullOrEmpty(e.Name)) continue; // 目录项，解压文件时会自动建目录
                            string rel = e.FullName.Replace('/', Path.DirectorySeparatorChar).TrimStart(Path.DirectorySeparatorChar);
                            string dest = Path.GetFullPath(Path.Combine(root, rel));
                            // 防止 zip 路径穿越（..\..\ 之类）
                            if (!dest.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
                            {
                                error = "安装包内容异常（路径越界）：" + e.FullName;
                                return false;
                            }
                            string parent = Path.GetDirectoryName(dest);
                            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                            e.ExtractToFile(dest, true);
                            done += e.Length;
                            int pct = 6 + (int)(74 * done / total);
                            if (pct != lastPct)
                            {
                                lastPct = pct;
                                report(Math.Min(80, pct), "正在释放文件… " + e.Name);
                            }
                        }
                    }
                }

                string gameExe = Path.Combine(root, AppInfo.GameExe);
                string uninstallerExe = Path.Combine(root, AppInfo.UninstallerExe);
                if (!File.Exists(gameExe) || !File.Exists(uninstallerExe))
                {
                    error = "文件释放不完整（缺少 " + AppInfo.GameExe + " 或 " + AppInfo.UninstallerExe + "）。\n请确认杀毒软件没有拦截，然后重试。";
                    return false;
                }

                // 快捷方式
                report(84, "创建快捷方式…");
                string iconLoc = uninstallerExe + ",0"; // 卸载程序 exe 内置了应用图标（见 UninstallApp.csproj 的 ApplicationIcon）
                if (o.DesktopShortcut)
                {
                    try
                    {
                        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                        if (!string.IsNullOrEmpty(desktop))
                            CreateShortcut(Path.Combine(desktop, AppInfo.ShortcutName), gameExe, root, iconLoc);
                    }
                    catch (Exception ex) { warnings.Add("桌面快捷方式创建失败：" + ex.Message); }
                }
                if (o.StartMenuShortcut)
                {
                    try
                    {
                        string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                        if (!string.IsNullOrEmpty(programs))
                            CreateShortcut(Path.Combine(programs, AppInfo.ShortcutName), gameExe, root, iconLoc);
                    }
                    catch (Exception ex) { warnings.Add("开始菜单快捷方式创建失败：" + ex.Message); }
                }

                // 卸载登记项（HKCU）：控制面板「程序和功能」与「设置 → 应用」都读取这里的值
                report(92, "写入卸载登记…");
                int estKb = 0;
                try
                {
                    long bytes = 0;
                    foreach (string f in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                    {
                        try { bytes += new FileInfo(f).Length; } catch { }
                    }
                    estKb = (int)Math.Min(int.MaxValue, bytes / 1024);
                }
                catch { }
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(AppInfo.UninstallKeyPath))
                    {
                        if (k == null)
                        {
                            error = "无法写入卸载登记项（注册表被限制）。";
                            return false;
                        }
                        string installLocation = root + "\\";
                        k.SetValue("DisplayName", AppInfo.DisplayName, RegistryValueKind.String);
                        k.SetValue("DisplayVersion", AppInfo.Version, RegistryValueKind.String);
                        k.SetValue("Publisher", AppInfo.Publisher, RegistryValueKind.String);
                        k.SetValue("Comments", AppInfo.Comments, RegistryValueKind.String);
                        k.SetValue("InstallLocation", installLocation, RegistryValueKind.String);
                        k.SetValue("DisplayIcon", uninstallerExe + ",0", RegistryValueKind.String);
                        k.SetValue("UninstallString", "\"" + uninstallerExe + "\"", RegistryValueKind.String);
                        k.SetValue("QuietUninstallString", "\"" + uninstallerExe + "\" /S", RegistryValueKind.String);
                        k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"), RegistryValueKind.String);
                        k.SetValue("EstimatedSize", estKb, RegistryValueKind.DWord);
                        k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    }
                }
                catch (Exception ex)
                {
                    error = "写入卸载登记项失败：" + ex.Message + "\n\n文件已释放到：\n" + root + "\n请以当前用户重新运行安装程序再试一次。";
                    return false;
                }

                // 如果之前装在别的目录：安装成功后顺手清理旧目录（仅当它确实是我们以前的安装目录）
                if (!string.IsNullOrEmpty(oldDir) && !string.Equals(oldDir.TrimEnd('\\', '/'), root, StringComparison.OrdinalIgnoreCase))
                {
                    report(96, "清理旧版本文件…");
                    try
                    {
                        string oldNorm = oldDir.TrimEnd('\\', '/');
                        if (!string.Equals(oldNorm, root, StringComparison.OrdinalIgnoreCase) && IsOurInstallDir(oldNorm))
                            TryDeleteDirectory(oldNorm);
                    }
                    catch { }
                }

                report(100, "安装完成");
                return true;
            }
            catch (Exception ex)
            {
                error = "安装出错：" + ex.Message;
                return false;
            }
        }

        private static bool TryDeleteDirectory(string dir)
        {
            if (!Directory.Exists(dir)) return true;
            for (int i = 0; i < 12; i++)
            {
                try
                {
                    Directory.Delete(dir, true);
                    return true;
                }
                catch
                {
                    Thread.Sleep(250);
                }
            }
            return !Directory.Exists(dir);
        }

        /// <summary>用系统自带的 WScript.Shell 创建 .lnk 快捷方式（不依赖第三方库，也不依赖 PowerShell）。</summary>
        private static void CreateShortcut(string linkPath, string targetExe, string workDir, string iconLocation)
        {
            string parent = Path.GetDirectoryName(linkPath);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) throw new InvalidOperationException("系统缺少 WScript.Shell 组件");
            object shell = Activator.CreateInstance(shellType);
            try
            {
                dynamic dShell = shell;
                dynamic sc = dShell.CreateShortcut(linkPath);
                try
                {
                    sc.TargetPath = targetExe;
                    sc.WorkingDirectory = workDir;
                    sc.IconLocation = iconLocation;
                    sc.Description = AppInfo.DisplayName;
                    sc.Save();
                }
                finally
                {
                    Marshal.FinalReleaseComObject(sc);
                }
            }
            finally
            {
                Marshal.FinalReleaseComObject(shell);
            }
        }
    }
}

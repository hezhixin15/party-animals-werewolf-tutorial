using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace MengshouUninstall
{
    /// <summary>
    /// 「猛兽派对 · 狼人杀教学演示」卸载程序（安装目录里的「卸载程序.exe」）：
    /// 普通运行：确认框 → 复制自身到 %TEMP% 后重启 → 删除安装目录 / 快捷方式 / 卸载登记项 → 提示完成；
    /// 参数：/S 静默（不弹任何框，失败原因写 %TEMP%\MengshouUninstall_error.txt）；
    ///       /run &lt;安装目录&gt; 为临时副本的自删模式（内部使用）。
    /// 安装形态为「仅当前用户」：程序在 %LOCALAPPDATA%\Programs\猛兽派对狼人杀教学演示，
    /// 卸载登记在 HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\MengshouParty-WolfTutorial
    /// （控制面板「程序和功能」与「设置 → 应用」都会读取它）。
    /// 由 SetupApp 写入安装目录：卸载程序.exe + Corridor3D.exe + 数据目录 + 使用说明.txt。
    /// </summary>
    internal static class Program
    {
        internal const string AppKey = "MengshouParty-WolfTutorial";
        private const string DisplayName = "猛兽派对 · 狼人杀教学演示";
        private const string ShortcutName = "猛兽派对 · 狼人杀教学演示.lnk";

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

        [STAThread]
        private static int Main(string[] args)
        {
            bool silent = HasArg(args, "/S");
            int runIdx = IndexOfArg(args, "/run");
            if (runIdx >= 0)
            {
                string dir = runIdx + 1 < args.Length ? args[runIdx + 1] : "";
                return RunFromTemp(dir, silent);
            }

            string installDir = AppContext.BaseDirectory.TrimEnd('\\', '/');
            if (!silent)
            {
                int r = MessageBoxW(IntPtr.Zero,
                    "确定要卸载《" + DisplayName + "》吗？\n\n" +
                    "将删除：\n· 程序目录：" + installDir + "\n· 桌面 / 开始菜单快捷方式\n· 控制面板「程序和功能」与「设置 → 应用」里的卸载项\n\n" +
                    "（你的其它文件不会受影响）",
                    DisplayName + " 卸载程序", 0x04 | 0x20 | 0x100);
                if (r != 6) return 0; // IDYES
            }

            // 复制自身到临时目录再启动，避免「卸载程序自己正在运行、删不掉自己所在的文件夹」
            try
            {
                string tempDir = Path.Combine(Path.GetTempPath(), "MengshouUninstall_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(tempDir);
                string tempExe = Path.Combine(tempDir, "uninstall_runner.exe");
                File.Copy(Environment.ProcessPath, tempExe, true);
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = tempExe,
                    Arguments = "/run \"" + installDir + "\"" + (silent ? " /S" : ""),
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(psi);
                return 0;
            }
            catch (Exception ex)
            {
                if (!silent) MessageBoxW(IntPtr.Zero, "卸载启动失败：" + ex.Message, DisplayName + " 卸载程序", 0x10);
                return 1;
            }
        }

        /// <summary>临时副本：删目录 → 删快捷方式 → 删注册表卸载项 → 提示完成 → 安排自删。</summary>
        private static int RunFromTemp(string installDir, bool silent)
        {
            string tempExe = Environment.ProcessPath;
            try
            {
                Thread.Sleep(600); // 等原进程退出、句柄释放
                installDir = (installDir ?? "").TrimEnd('\\', '/');

                // 游戏还开着就先拦下来，避免删到一半删不动（程序目录只会被删掉一部分）
                if (IsGameRunning())
                {
                    ReportError(silent,
                        "游戏正在运行（Corridor3D.exe）。\n请先关闭游戏窗口，再重新运行卸载程序。\n\n" +
                        "你的卸载登记和快捷方式都还保留着，关掉游戏后再卸载一次即可。");
                    return 1;
                }

                if (!string.IsNullOrEmpty(installDir) && Directory.Exists(installDir))
                {
                    // 关键：把「卸载程序.exe」留到最后删。如果中途有文件被占用删不掉，
                    // 卸载程序仍然留在目录里，用户关掉占用程序后可以从设置/控制面板或直接双击它再卸载一次。
                    string failedPath;
                    Exception last;
                    if (!TryDeleteInstallDir(installDir, out failedPath, out last))
                    {
                        ReportError(silent,
                            "无法删除安装目录中的部分文件（可能游戏正在运行，或有文件被占用）：\n" + (failedPath ?? installDir) +
                            "\n\n请先关闭游戏和占用文件的程序，再重新运行卸载程序。\n" +
                            "卸载登记和快捷方式都已保留，重新运行「卸载程序.exe」即可完成卸载。\n\n" + last.Message);
                        return 1;
                    }
                }

                // 快捷方式
                try
                {
                    string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    if (!string.IsNullOrEmpty(desktop)) SafeDelete(Path.Combine(desktop, ShortcutName));
                    string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                    if (!string.IsNullOrEmpty(programs)) SafeDelete(Path.Combine(programs, ShortcutName));
                }
                catch { }

                // 卸载登记项（HKCU）
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall", true))
                    {
                        if (k != null) k.DeleteSubKeyTree(AppKey, false);
                    }
                }
                catch { }

                // 清掉上一次失败可能留下的错误记录
                try
                {
                    string errFile = Path.Combine(Path.GetTempPath(), "MengshouUninstall_error.txt");
                    if (File.Exists(errFile)) File.Delete(errFile);
                }
                catch { }

                if (!silent)
                {
                    MessageBoxW(IntPtr.Zero,
                        "《" + DisplayName + "》已从电脑中卸载。",
                        DisplayName + " 卸载程序", 0x40);
                }
                return 0;
            }
            catch (Exception ex)
            {
                if (!silent) MessageBoxW(IntPtr.Zero, "卸载出错：" + ex.Message, DisplayName + " 卸载程序", 0x10);
                return 1;
            }
            finally
            {
                ScheduleSelfDelete(tempExe);
            }
        }

        /// <summary>
        /// 删除安装目录：先删除「卸载程序.exe」以外的全部文件 → 删空子目录 → 删卸载程序.exe → 删根目录。
        /// 任何一步失败都立即返回 false（此时卸载程序仍在，可重试卸载）。
        /// </summary>
        private static bool TryDeleteInstallDir(string dir, out string failedPath, out Exception lastError)
        {
            failedPath = null;
            lastError = null;
            string uninstPath = Path.Combine(dir, "卸载程序.exe");
            string[] files;
            try
            {
                files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
            }
            catch (Exception ex)
            {
                failedPath = dir;
                lastError = ex;
                return false;
            }

            // 1) 普通文件（跳过卸载程序.exe）
            foreach (string f in files)
            {
                if (string.Equals(f, uninstPath, StringComparison.OrdinalIgnoreCase)) continue;
                if (!DeleteFileWithRetry(f, out lastError))
                {
                    failedPath = f;
                    return false;
                }
            }

            // 2) 空子目录（由深到浅）
            try
            {
                string[] dirs = Directory.GetDirectories(dir, "*", SearchOption.AllDirectories);
                Array.Sort(dirs, delegate(string a, string b) { return b.Length.CompareTo(a.Length); });
                foreach (string d in dirs)
                {
                    if (!Directory.Exists(d)) continue;
                    bool ok = false;
                    for (int i = 0; i < 10; i++)
                    {
                        try { Directory.Delete(d, false); ok = true; break; }
                        catch (Exception ex) { lastError = ex; Thread.Sleep(250); }
                    }
                    if (!ok)
                    {
                        failedPath = d;
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                failedPath = dir;
                lastError = ex;
                return false;
            }

            // 3) 最后删卸载程序.exe 和根目录
            if (File.Exists(uninstPath) && !DeleteFileWithRetry(uninstPath, out lastError))
            {
                failedPath = uninstPath;
                return false;
            }
            for (int i = 0; i < 10; i++)
            {
                try
                {
                    if (Directory.Exists(dir)) Directory.Delete(dir, false);
                    return !Directory.Exists(dir);
                }
                catch (Exception ex)
                {
                    lastError = ex;
                    Thread.Sleep(200);
                }
            }
            failedPath = dir;
            return !Directory.Exists(dir);
        }

        private static bool DeleteFileWithRetry(string file, out Exception lastError)
        {
            lastError = null;
            if (!File.Exists(file)) return true;
            for (int i = 0; i < 10; i++)
            {
                try
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                    File.Delete(file);
                    if (!File.Exists(file)) return true;
                }
                catch (Exception ex)
                {
                    lastError = ex;
                }
                Thread.Sleep(250);
            }
            return !File.Exists(file);
        }

        private static bool IsGameRunning()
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

        /// <summary>非静默弹错误框；静默模式把原因写到 %TEMP%\MengshouUninstall_error.txt（供脚本排查）。</summary>
        private static void ReportError(bool silent, string message)
        {
            if (!silent)
            {
                MessageBoxW(IntPtr.Zero, message, DisplayName + " 卸载程序", 0x10);
                return;
            }
            try
            {
                File.WriteAllText(Path.Combine(Path.GetTempPath(), "MengshouUninstall_error.txt"), message, Encoding.UTF8);
            }
            catch { }
        }

        private static void SafeDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        /// <summary>用隐藏的 cmd 等本进程退出后删除临时副本及其临时目录。</summary>
        private static void ScheduleSelfDelete(string tempExe)
        {
            try
            {
                string dir = Path.GetDirectoryName(tempExe);
                string delCmd = "del /f /q \"" + tempExe + "\" > nul 2>&1 & rmdir /s /q \"" + dir + "\" > nul 2>&1";
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    // 等 2 秒让本进程完全退出 → 删临时 exe 与目录 → 再等 1 秒重试一次（防止退出瞬间文件还被占用）
                    Arguments = "/c ping 127.0.0.1 -n 3 > nul & " + delCmd + " & ping 127.0.0.1 -n 2 > nul & " + delCmd,
                    WorkingDirectory = Path.GetTempPath(),
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process.Start(psi);
            }
            catch { }
        }

        private static bool HasArg(string[] args, string flag)
        {
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static int IndexOfArg(string[] args, string flag)
        {
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }
    }
}

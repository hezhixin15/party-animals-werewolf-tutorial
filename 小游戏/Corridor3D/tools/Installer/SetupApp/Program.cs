using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;
using MengshouShared;

namespace MengshouSetup
{
    /// <summary>
    /// 安装程序入口。
    /// 双击运行：WinForms 界面（选择安装目录、快捷方式选项、进度条）。
    /// 命令行（供脚本 / 自动化测试使用，界面上不暴露）：
    ///   /S                       静默安装（默认目录 %LOCALAPPDATA%\Programs\猛兽派对狼人杀教学演示，建两种快捷方式）
    ///   /DIR=&lt;路径&gt;              指定安装目录（可与 /S 连用）
    ///   /NODESKTOP /NOSTARTMENU  静默安装时不建对应快捷方式
    /// 退出码：0 成功；1 失败（静默模式失败时把原因写到 %TEMP%\MengshouSetup_error.txt）。
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool silent = HasArg(args, "/S") || HasArg(args, "--silent");
            string dirArg = GetArgValue(args, "/DIR") ?? GetArgValue(args, "--dir");
            bool noDesktop = HasArg(args, "/NODESKTOP");
            bool noStartMenu = HasArg(args, "/NOSTARTMENU");

            if (silent)
            {
                InstallOptions opt = new InstallOptions
                {
                    Dir = string.IsNullOrWhiteSpace(dirArg) ? AppInfo.DefaultInstallDir : dirArg,
                    DesktopShortcut = !noDesktop,
                    StartMenuShortcut = !noStartMenu
                };
                string error;
                List<string> warnings;
                bool ok = Installer.Install(opt, (p, s) => { }, out error, out warnings);
                if (!ok)
                {
                    try
                    {
                        File.WriteAllText(
                            Path.Combine(Path.GetTempPath(), "MengshouSetup_error.txt"),
                            error ?? InstallerLoc.T("setup.unknown_error"), Encoding.UTF8);
                    }
                    catch { }
                    return 1;
                }
                return 0;
            }

            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(string.IsNullOrWhiteSpace(dirArg) ? null : dirArg, noDesktop, noStartMenu));
            return 0;
        }

        private static bool HasArg(string[] args, string flag)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>支持 /DIR=C:\xxx、"C:\xxx"、/DIR C:\xxx 三种写法。</summary>
        private static string GetArgValue(string[] args, string flag)
        {
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string prefix = flag + "=";
                if (a.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return a.Substring(prefix.Length).Trim().Trim('"');
                if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
                    return args[i + 1].Trim().Trim('"');
            }
            return null;
        }
    }
}

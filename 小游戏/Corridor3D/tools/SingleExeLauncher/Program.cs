using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;

/// <summary>
/// 「猛兽派对 · 狼人杀教学演示」单文件版启动器（自解压壳，WinExe 无控制台窗口）：
/// 1) 把内嵌的 payload.zip（= Build/Windows64 整目录 + 使用说明.txt）解到
///    %LOCALAPPDATA%\MengshouParty\Corridor3D（首次约数秒；之后命中缓存直接启动）；
/// 2) 启动 Corridor3D.exe，透传全部命令行参数并返回其退出码（便于 -autotest / -autoshot 验证）。
/// 重新制作单文件包时递增 PayloadVersion，让旧缓存失效。
/// </summary>
internal static class Program
{
    private const string PayloadVersion = "2026-12-20.5";
    private const string GameExeName = "Corridor3D.exe";
    private const string ResourceName = "payload.zip";

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    [STAThread]
    private static int Main(string[] args)
    {
        string cacheRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MengshouParty");
        try
        {
            string baseDir = Path.Combine(cacheRoot, "Corridor3D");
            string marker = Path.Combine(baseDir, ".payload-" + PayloadVersion);
            string gameExe = Path.Combine(baseDir, GameExeName);
            if (!File.Exists(marker) || !File.Exists(gameExe))
                Extract(baseDir, marker);

            var psi = new ProcessStartInfo
            {
                FileName = gameExe,
                WorkingDirectory = baseDir,
                UseShellExecute = false
            };
            foreach (string a in args) psi.ArgumentList.Add(a);
            using (Process p = Process.Start(psi))
            {
                if (p == null) return 1;
                p.WaitForExit();
                return p.ExitCode;
            }
        }
        catch (Exception ex)
        {
            MessageBoxW(IntPtr.Zero,
                "启动失败：" + ex.Message + "\n\n可以删除缓存目录后重试：\n" + cacheRoot + "\n\n" + ex,
                "猛兽派对 · 狼人杀教学演示", 0x10);
            return 1;
        }
    }

    /// <summary>解压内嵌 payload 到临时目录 → 写版本标记 → 原子替换成正式缓存目录。</summary>
    private static void Extract(string baseDir, string marker)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(baseDir));
        string staging = baseDir + ".tmp-" + Process.GetCurrentProcess().Id;
        if (Directory.Exists(staging)) Directory.Delete(staging, true);
        Directory.CreateDirectory(staging);

        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
        {
            if (s == null) throw new InvalidOperationException("找不到内嵌的游戏资源包 payload.zip");
            using (var zip = new ZipArchive(s, ZipArchiveMode.Read))
            {
                string root = Path.GetFullPath(staging) + Path.DirectorySeparatorChar;
                foreach (ZipArchiveEntry e in zip.Entries)
                {
                    string dest = Path.GetFullPath(Path.Combine(staging, e.FullName));
                    if (!dest.StartsWith(root, StringComparison.Ordinal)) continue; // 防目录穿越
                    if (e.FullName.EndsWith("/", StringComparison.Ordinal)) { Directory.CreateDirectory(dest); continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    e.ExtractToFile(dest, true);
                }
            }
        }
        File.WriteAllText(Path.Combine(staging, Path.GetFileName(marker)), "ok");
        if (Directory.Exists(baseDir)) Directory.Delete(baseDir, true);
        Directory.Move(staging, baseDir);
    }
}

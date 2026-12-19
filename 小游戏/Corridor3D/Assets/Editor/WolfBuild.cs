using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// 一键打包 Windows 独立可执行程序（x64，Mono 后端）：
/// 输出到 工程根/Build/Windows64/Corridor3D.exe；结果与摘要写到 工程根/Temp/wolf_build_log.txt。
/// 用法：编辑器里执行 <see cref="BuildWindows"/>，或命令行 -executeMethod WolfBuild.BuildWindowsFromCommandLine。
/// 也支持带 -autotest &lt;报告路径&gt; 参数运行打出来的 exe 做 24 关回归（见 AutoTestRunner）。
/// </summary>
public static class WolfBuild
{
    public const string ScenePath = "Assets/Scenes/Corridor3D.scene";
    public const string OutputDir = "Build/Windows64";
    public const string ExeName = "Corridor3D.exe";

    /// <summary>命令行入口（-batchmode -quit -executeMethod WolfBuild.BuildWindowsFromCommandLine）。</summary>
    public static void BuildWindowsFromCommandLine()
    {
        string r = BuildWindows();
        if (!r.StartsWith("result=Succeeded")) EditorApplication.Exit(1);
    }

    /// <summary>
    /// 命令行一步完成：重烘多语言字体（主字体 + 韩语/泰语回退）→ 重新打包 Windows 版。
    /// 日志写 Temp/wolf_font_log.txt 与 Temp/wolf_build_log.txt；任一步失败退出码 1。
    /// </summary>
    public static void RebuildFontAndBuildWindowsFromCommandLine()
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string fr = WolfSceneSetup.RebuildFont();
        File.WriteAllText(Path.Combine(projectRoot, "Temp/wolf_font_log.txt"), fr + "\n");
        if (fr.Contains("FAILED") || fr.Contains("NOT_FOUND") || fr.Contains("SHADER_NOT_FOUND"))
        {
            EditorApplication.Exit(1);
            return;
        }
        BuildWindowsFromCommandLine();
    }

    /// <summary>构建 Windows 64 位独立程序（Mono 脚本后端；当前引擎未安装 IL2CPP 的 Windows 变体）。</summary>
    public static string BuildWindows()
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string outDir = Path.Combine(projectRoot, OutputDir);
        string exe = Path.Combine(outDir, ExeName);
        string logPath = Path.Combine(Application.dataPath, "../Temp/wolf_build_log.txt");
        try
        {
            Directory.CreateDirectory(outDir);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary s = report.summary;
            string line = "result=" + s.result + " errors=" + s.totalErrors + " warnings=" + s.totalWarnings
                + " sizeBytes=" + s.totalSize + " time=" + s.totalTime + " output=" + s.outputPath
                + " backend=" + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Standalone);
            File.WriteAllText(logPath, line + "\n");
            return line;
        }
        catch (Exception e)
        {
            string line = "EXCEPTION " + e;
            File.WriteAllText(logPath, line + "\n");
            return "EXCEPTION " + e.Message;
        }
    }
}

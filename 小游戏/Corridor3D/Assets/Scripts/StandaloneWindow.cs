using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// 打包后的 Windows 独立程序窗口形态：
/// Player Settings 配成「窗口化 1600×900 + 可缩放」，启动后再自动最大化——
/// 首次打开就是放大的普通窗口（标题栏右上角有 最小化 / 还原 / 关闭），
/// 点「还原」回到 1600×900 小窗，拖边框可自由缩放，Alt+Enter 仍可切全屏。
/// 只在独立程序里生效：编辑器 Play 不执行；命令行显式传了 -screen-width / -screen-height / -screen-fullscreen 时尊重命令行、不自动最大化。
/// </summary>
public class StandaloneWindow : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Application.isEditor || Application.isBatchMode) return;
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-screen-fullscreen" || args[i] == "-screen-width" || args[i] == "-screen-height") return;
        }
        var go = new GameObject("StandaloneWindow");
        DontDestroyOnLoad(go);
        go.AddComponent<StandaloneWindow>();
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern IntPtr GetActiveWindow();
    private const int SW_MAXIMIZE = 3;
    private const int NormalWidth = 1600;
    private const int NormalHeight = 900;

    private IEnumerator Start()
    {
        // 先重置回固定的「小窗」尺寸再最大化：不依赖 Unity 记忆的上次窗口大小，
        // 这样无论上次是不是最大化后直接关闭，点标题栏「还原」都稳定回到 1600×900。
        int w = Mathf.Min(NormalWidth, Screen.currentResolution.width);
        int h = Mathf.Min(NormalHeight, Screen.currentResolution.height);
        Screen.SetResolution(w, h, FullScreenMode.Windowed);
        yield return null;
        yield return null;
        IntPtr hwnd = System.Diagnostics.Process.GetCurrentProcess().MainWindowHandle;
        if (hwnd == IntPtr.Zero) hwnd = GetActiveWindow();
        if (hwnd != IntPtr.Zero) ShowWindow(hwnd, SW_MAXIMIZE);
        Destroy(gameObject);
    }
#else
    private IEnumerator Start()
    {
        yield return null;
        Destroy(gameObject);
    }
#endif
}

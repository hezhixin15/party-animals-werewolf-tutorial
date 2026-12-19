# -*- coding: utf-8 -*-
"""把 Build/Windows64 打包成「单文件 exe」分享包（自解压壳 + 内嵌 payload.zip）。

用法（在任意目录）：python tools/build_single_exe.py [--version 2026-12-19.2]
产物：Build/猛兽派对_狼人杀教学_单文件.exe

流程：
1. 读取 Build/Windows64（Corridor3D.exe + Corridor3D_Data + TuanjiePlayer.dll + MonoBleedingEdge + TuanjieCrashHandler64.exe）
   连同 使用说明.txt 压成 tools/SingleExeLauncher/payload.zip（根目录直接放 Corridor3D.exe）
2. dotnet publish tools/SingleExeLauncher（net8.0 win-x64 自包含、单文件、裁剪）→ Temp/.tmp-single-publish
3. 输出 exe 复制为 Build/猛兽派对_狼人杀教学_单文件.exe

重新打包游戏后要重跑本脚本；如果游戏内容变了但 exe 路径同名，记得把 Program.cs 的
PayloadVersion 加一（或传 --version 并同步改 Program.cs），否则已解压过缓存的机器会继续用旧缓存。
"""
import io
import os
import shutil
import subprocess
import sys
import time
import zipfile

HERE = os.path.dirname(os.path.abspath(__file__))          # .../Corridor3D/tools
PROJECT = os.path.dirname(HERE)                             # .../Corridor3D
BUILD_SRC = os.path.join(PROJECT, "Build", "Windows64")
LAUNCHER_DIR = os.path.join(HERE, "SingleExeLauncher")
PAYLOAD_ZIP = os.path.join(LAUNCHER_DIR, "payload.zip")
PUBLISH_TMP = os.path.join(PROJECT, "Temp", ".tmp-single-publish")
OUT_EXE = os.path.join(PROJECT, "Build", "猛兽派对_狼人杀教学_单文件.exe")

README = """《猛兽派对》狼人杀教学演示（Windows 64 位）
==========================================
启动：双击 Corridor3D.exe（本目录的所有文件要放在一起，不要只拿走 exe）。
      若你是通过“单文件版 exe”启动的：首次会花几秒自动解压到本机缓存，之后直接启动。
环境：Windows 10/11 64 位；免安装，无需额外运行库。
窗口：首次打开默认最大化；点标题栏右上角的「还原」变成 1600×900 小窗，可拖边框缩放；Alt+Enter 切全屏。
操作：WASD 移动 · 滑动鼠标转视角 · Shift 冲刺 · Space 跳 · F 互动 · ESC 暂停菜单 · R 重开本关 · H 隐藏提示
      选角：24 个角色全部可训练（变脸杀手、花生侠 + 22 个角色试炼），点任意角色卡开始教学。
关闭：标题栏右上角 ×，或 Alt+F4。
提示：若提示“Windows 已保护你的电脑”，点“更多信息 → 仍要运行”（程序未做数字签名）。
"""


def build_payload():
    if not os.path.isfile(os.path.join(BUILD_SRC, "Corridor3D.exe")):
        sys.exit("找不到 %s\\Corridor3D.exe，请先打包游戏（WolfBuild.BuildWindows）" % BUILD_SRC)
    if os.path.exists(PAYLOAD_ZIP):
        os.remove(PAYLOAD_ZIP)
    count = 0
    with zipfile.ZipFile(PAYLOAD_ZIP, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        z.writestr("使用说明.txt", README.encode("utf-8-sig"))
        for dirpath, _, files in os.walk(BUILD_SRC):
            for fn in files:
                if fn.endswith(".pdb"):
                    continue
                full = os.path.join(dirpath, fn)
                rel = os.path.relpath(full, BUILD_SRC).replace("\\", "/")
                z.write(full, rel)
                count += 1
    print("payload.zip: %d files, %.1f MB" % (count, os.path.getsize(PAYLOAD_ZIP) / 1048576.0))


def publish():
    if os.path.exists(PUBLISH_TMP):
        shutil.rmtree(PUBLISH_TMP)
    cmd = [
        "dotnet", "publish", os.path.join(LAUNCHER_DIR, "SingleExeLauncher.csproj"),
        "-c", "Release", "-r", "win-x64", "--self-contained", "true",
        "-o", PUBLISH_TMP, "-v", "minimal", "-nologo",
    ]
    print("run:", " ".join(cmd))
    t0 = time.time()
    r = subprocess.run(cmd, cwd=PROJECT)
    print("dotnet publish exit=%d, %.1fs" % (r.returncode, time.time() - t0))
    if r.returncode != 0:
        sys.exit("dotnet publish 失败")
    src = os.path.join(PUBLISH_TMP, "MengshouSingleExe.exe")
    if not os.path.isfile(src):
        sys.exit("找不到发布产物：%s" % src)
    os.makedirs(os.path.dirname(OUT_EXE), exist_ok=True)
    shutil.copyfile(src, OUT_EXE)
    print("单文件 exe: %s\n大小: %.1f MB" % (OUT_EXE, os.path.getsize(OUT_EXE) / 1048576.0))


if __name__ == "__main__":
    build_payload()
    publish()

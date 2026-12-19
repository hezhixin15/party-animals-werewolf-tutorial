# -*- coding: utf-8 -*-
"""把 Build/Windows64 打成 Windows 安装程序（单文件 exe：图形界面安装 + 自带卸载程序 + 卸载登记）。

用法（在任意目录）：python tools/build_installer.py
产物：Build/PartyAnimals_WerewolfTutorial_Setup.exe
      安装后目录：%LOCALAPPDATA%\\Programs\\猛兽派对狼人杀教学演示（含 Corridor3D.exe、数据、卸载程序.exe、使用说明.txt）
      卸载登记：HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\MengshouParty-WolfTutorial
                （控制面板「程序和功能」与「设置 → 应用」都读取它）

流程：
1. 确认图标 tools/Installer/app.ico 存在（不存在则调用 make_icon.py，需要 Pillow）
2. dotnet publish tools/Installer/UninstallApp（net8.0 win-x64 自包含、单文件、裁剪）→ 改名「卸载程序.exe」
3. 将 Build/Windows64（跳过 *.pdb）+ 卸载程序.exe + 使用说明.txt 压成 tools/Installer/SetupApp/payload.zip
4. dotnet publish tools/Installer/SetupApp（net8.0-windows WinForms 自包含、单文件、压缩）→ 输出安装程序 exe

重新打包游戏后重跑本脚本即可；安装程序每次都会带上最新的卸载程序与游戏本体。
"""
import os
import shutil
import subprocess
import sys
import time
import zipfile

HERE = os.path.dirname(os.path.abspath(__file__))          # .../Corridor3D/tools
PROJECT = os.path.dirname(HERE)                             # .../Corridor3D
BUILD_SRC = os.path.join(PROJECT, "Build", "Windows64")
INST_DIR = os.path.join(HERE, "Installer")
ICON = os.path.join(INST_DIR, "app.ico")
UNINST_PROJ_DIR = os.path.join(INST_DIR, "UninstallApp")
SETUP_PROJ_DIR = os.path.join(INST_DIR, "SetupApp")
PAYLOAD_ZIP = os.path.join(SETUP_PROJ_DIR, "payload.zip")
PUBLISH_ROOT = os.path.join(PROJECT, "Temp", ".tmp-installer-publish")
PUBLISH_UNINST = os.path.join(PUBLISH_ROOT, "uninstall")
PUBLISH_SETUP = os.path.join(PUBLISH_ROOT, "setup")
STAGE = os.path.join(PROJECT, "Temp", ".tmp-installer-stage")
UNINST_EXE = os.path.join(STAGE, "卸载程序.exe")
OUT_EXE = os.path.join(PROJECT, "Build", "PartyAnimals_WerewolfTutorial_Setup.exe")
APP_VERSION = "1.0.0"

INSTALL_README = """《猛兽派对》狼人杀教学演示（Windows 64 位 · 安装版 v%s）
==================================================
启动：双击桌面或开始菜单里的「猛兽派对 · 狼人杀教学演示」，也可以直接运行本目录的 Corridor3D.exe。
卸载：任选一种方式——
      1) 设置 → 应用 → 搜索「猛兽派对」，找到「猛兽派对 · 狼人杀教学演示」→ 卸载
      2) 控制面板 → 程序和功能 → 找到「猛兽派对 · 狼人杀教学演示」→ 卸载
      3) 双击本目录里的「卸载程序.exe」
      卸载会删除本目录、桌面/开始菜单快捷方式，以及控制面板/设置里的卸载登记项。
窗口：首次打开默认最大化；点标题栏右上角的「还原」变成 1600×900 小窗，可拖边框缩放；Alt+Enter 切全屏。
操作：WASD 移动 · 滑动鼠标转视角 · Shift 冲刺 · Space 跳 · F 互动 · ESC 暂停菜单 · R 重开本关 · H 隐藏提示
      选角：24 个角色全部可训练（变脸杀手、花生侠 + 22 个角色试炼），点任意角色卡开始教学。
环境：Windows 10/11 64 位；无需额外运行库；安装到当前用户目录，不需要管理员权限。
提示：若提示“Windows 已保护你的电脑”，点“更多信息 → 仍要运行”（程序未做数字签名）。
""" % APP_VERSION


def run(cmd, cwd=None):
    print("run:", " ".join(cmd))
    t0 = time.time()
    r = subprocess.run(cmd, cwd=cwd or PROJECT)
    print("exit=%d, %.1fs" % (r.returncode, time.time() - t0))
    if r.returncode != 0:
        sys.exit("命令失败：%s" % " ".join(cmd))


def ensure_icon():
    if os.path.isfile(ICON):
        return
    print("图标不存在，调用 make_icon.py 生成…")
    run([sys.executable, os.path.join(INST_DIR, "make_icon.py")], cwd=PROJECT)
    if not os.path.isfile(ICON):
        sys.exit("找不到图标：%s" % ICON)


def reset_dir(path):
    if os.path.exists(path):
        shutil.rmtree(path)
    os.makedirs(path, exist_ok=True)


def publish_uninstaller():
    reset_dir(PUBLISH_UNINST)
    reset_dir(STAGE)
    run([
        "dotnet", "publish", os.path.join(UNINST_PROJ_DIR, "UninstallApp.csproj"),
        "-c", "Release", "-r", "win-x64", "--self-contained", "true",
        "-o", PUBLISH_UNINST, "-v", "minimal", "-nologo",
    ])
    src = os.path.join(PUBLISH_UNINST, "MengshouUninstall.exe")
    if not os.path.isfile(src):
        sys.exit("找不到卸载程序发布产物：%s" % src)
    shutil.copyfile(src, UNINST_EXE)
    print("卸载程序.exe: %.1f MB" % (os.path.getsize(UNINST_EXE) / 1048576.0))


def build_payload():
    if not os.path.isfile(os.path.join(BUILD_SRC, "Corridor3D.exe")):
        sys.exit("找不到 %s\\Corridor3D.exe，请先打包游戏（WolfBuild.BuildWindows）" % BUILD_SRC)
    if os.path.exists(PAYLOAD_ZIP):
        os.remove(PAYLOAD_ZIP)
    count = 0
    with zipfile.ZipFile(PAYLOAD_ZIP, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        z.writestr("使用说明.txt", INSTALL_README.encode("utf-8-sig"))
        z.write(UNINST_EXE, "卸载程序.exe")
        # 字体授权（Noto Sans SC / KR / Thai，SIL OFL 1.1）随安装目录一起分发
        ofl_path = os.path.join(PROJECT, "Assets", "Fonts", "OFL.txt")
        if os.path.isfile(ofl_path):
            z.write(ofl_path, "OFL.txt")
        for dirpath, _, files in os.walk(BUILD_SRC):
            for fn in files:
                if fn.endswith(".pdb"):
                    continue
                if fn in ("使用说明.txt", "卸载程序.exe"):
                    continue
                full = os.path.join(dirpath, fn)
                rel = os.path.relpath(full, BUILD_SRC).replace("\\", "/")
                z.write(full, rel)
                count += 1
    print("payload.zip: %d 个游戏文件 + 卸载程序.exe + 使用说明.txt, %.1f MB" % (
        count, os.path.getsize(PAYLOAD_ZIP) / 1048576.0))


def publish_setup():
    reset_dir(PUBLISH_SETUP)
    run([
        "dotnet", "publish", os.path.join(SETUP_PROJ_DIR, "SetupApp.csproj"),
        "-c", "Release", "-r", "win-x64", "--self-contained", "true",
        "-o", PUBLISH_SETUP, "-v", "minimal", "-nologo",
    ])
    src = os.path.join(PUBLISH_SETUP, "MengshouSetup.exe")
    if not os.path.isfile(src):
        sys.exit("找不到安装程序发布产物：%s" % src)
    os.makedirs(os.path.dirname(OUT_EXE), exist_ok=True)
    shutil.copyfile(src, OUT_EXE)
    extras = [f for f in os.listdir(PUBLISH_SETUP) if f.lower() != "mengshousetup.exe"]
    if extras:
        print("警告：发布目录还有额外文件（安装程序应为单文件）：%s" % ", ".join(extras))
    print("安装程序: %s\n大小: %.1f MB" % (OUT_EXE, os.path.getsize(OUT_EXE) / 1048576.0))


if __name__ == "__main__":
    ensure_icon()
    publish_uninstaller()
    build_payload()
    publish_setup()

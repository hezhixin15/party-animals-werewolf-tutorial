# 《猛兽派对》狼人杀教学演示（非官方粉丝作品）

> **非官方声明**：本项目是玩家自制的非官方粉丝教学作品，与《猛兽派对》官方及其开发、发行方没有任何关联，也未获得官方授权或认可。《猛兽派对》名称、角色名称及相关设定的版权与商标归其权利人所有。
>
> **完全免费**：本项目没有内购、广告或付费内容，**不接受任何形式的捐赠与赞助**，也没有任何收款渠道；如遇他人以本项目名义收费或募捐，均为冒充。
>
> 仅供学习与交流使用。若权利人认为内容不妥，请通过 Issue 联系，我会立即处理或下架。

用 3D 走廊 + 可操控角色，把《猛兽派对》狼人杀模式的规则和 24 个身份的玩法做成可以亲手操作的互动教学。每个角色都有独立关卡：角色卡 → 讲解卡 → 任务演练 → 会议投票 → 3 道小测。

目前仅支持键盘鼠标操作（Windows 10 / 11 64 位）。

![选角界面](小游戏/Corridor3D/screenshots/s_built_exe_select.png)

## 下载与安装

到 **[Releases](https://github.com/<你的GitHub用户名>/party-animals-werewolf-tutorial/releases/latest)** 页面下载（任选一种）：

| 文件 | 大小 | 说明 |
|---|---|---|
| `PartyAnimals_WerewolfTutorial_Setup.exe` | 约 168.5 MB | **推荐**。双击安装到当前用户目录（无需管理员权限），自动创建桌面 / 开始菜单快捷方式；安装目录自带 `卸载程序.exe`，也可在「设置 → 应用」或控制面板「程序和功能」中卸载 |
| `猛兽派对_狼人杀教学_单文件.exe` | 约 51.6 MB | 单个 exe 双击即玩。首次启动会自动解压到 `%LOCALAPPDATA%\MengshouParty\Corridor3D`，之后直接启动 |
| `Corridor3D_Win64.zip` | 约 40 MB | 免安装压缩包，解压后双击 `Corridor3D.exe`（所有文件需放在同一目录） |

- 系统要求：Windows 10 / 11 64 位；无需安装额外运行库或 .NET。
- 程序未做数字签名，若弹出「Windows 已保护你的电脑」，点「更多信息 → 仍要运行」即可；个别杀毒软件可能对自解压程序误报。
- 安装版默认安装到 `%LOCALAPPDATA%\Programs\猛兽派对狼人杀教学演示`。安装界面见下图。

![安装界面](小游戏/Corridor3D/screenshots/t_installer_ui.png)

## 内容与特色

- **24 个角色全部可训练**：变脸杀手、花生侠 + 22 个角色试炼（11 个良民、7 个杀手、4 个中立）。
- **3D 走廊场景**：U 形走廊（14 米折返段）、6 个 NPC 依次编号 1~6 号、红色「紧急会议按钮」、会议发言 / 投票 / 唱票。
- **完整教学闭环**：选角 → 讲解卡（角色 / 阵营 / 技能 / 目标 / 教学简化）→ 2~3 步任务 → 结算卡 → 3 道小测（可跳过单题或跳过全部）。
- **阵亡也能学**：主播侠、尖叫侠被袭击后有冲撞、倒地、灰化演出，随后自动进入会议，阵亡玩家投票按钮不可选、只能旁观唱票。
- **支持 1K / 2K / 4K**：TMP 动态字体 96px 采样、4096 单图集；界面按 1920×1080 等比缩放。
- **10 种界面语言**：简体中文、Português (Brasil)、日本語、ไทย、繁體中文（台灣）、Español (España)、한국어、Français、Deutsch、English。首次按系统语言自动选择（不支持的系统语言回退英语）；游戏中按 ESC，点右上角地球图标下的「语言管理」可随时切换并记住选择；安装程序与卸载程序同样支持这 10 种语言。
- **开源字体**：界面使用 Noto Sans SC / Noto Sans KR / Noto Sans Thai（均 SIL OFL 1.1），可自由随项目分发。

## 操作

| 按键 | 作用 |
|---|---|
| WASD / 方向键 | 移动 |
| 滑动鼠标 | 转动视角（Q / E 可键盘转向） |
| Shift / Space | 冲刺 / 跳跃 |
| F | 互动：对话、拉紧急会议按钮（2 米内）；工程侠 / 普通杀手在井盖旁长按约 1 秒钻入 |
| V | 技能键：调查 / 出刀 / 暗杀 / 击杀 / 感染 / 安放炸弹 / 开雷达 / 吞噬（靠近目标 2 米内） |
| C | 变脸杀手复制 / 变身；试炼中为隐身 / 翻滚 / 静音等技能 |
| Tab | 工程侠 / 普通杀手查看井盖位置 |
| 鼠标左键 / 右键 | 炸弹杀手传递炸弹 / 雷达侠收起设备 |
| ESC | 暂停菜单：继续游戏 / 重新开始此关卡 / 选择其他角色；右上角地球图标「语言管理」切换 10 种界面语言 |
| R | 重新开始本关 |
| H | 显示 / 隐藏任务提示 |

## 三个示例关卡

| 角色 | 玩法 |
|---|---|
| 变脸杀手 | 复制 3 号外观 → 变身 → 对 5 号行骗栽赃 2 号 → 被 2 号撞见两个「3 号」→ 拉响紧急会议按钮 → 会议上投票 → 小测 |
| 花生侠 | 正前方只有 3 号 NPC，按 V 调查直接判定「有嫌疑」→ 走到他身后的红色按钮按 F 拉会 → 投 3 号 → 小测 |
| 主播侠 | 走到按钮旁按 F 被 2 号冲撞扑倒 → 自动进入会议（你已阵亡，只能旁观）→ 队友聊「1 号看到 2 号刀人」并票 2 号 → 点「查看投票结果」看唱票 → 小测 |

其余 21 个角色（保安侠、单刀侠、复仇侠、工程侠、隐身杀手、炸弹杀手、阿呆、死神、哈卡……）各有独立关卡，完整速查见 [用户要求记录.md](小游戏/Corridor3D/Assets/Docs/用户要求记录.md)。

## 安装版的卸载

安装完成后，文件夹里包含 `Corridor3D.exe`、`Corridor3D_Data/`、`MonoBleedingEdge/`、`TuanjiePlayer.dll`、`TuanjieCrashHandler64.exe`、`使用说明.txt` 和 **`卸载程序.exe`**。以下任一方式均可卸载：

1. 设置 → 应用 → 搜索「猛兽派对」→ 卸载
2. 控制面板 → 程序和功能 → 卸载
3. 直接双击安装目录里的 `卸载程序.exe`

卸载会删除程序目录、桌面 / 开始菜单快捷方式和系统卸载登记项。游戏正在运行时卸载会被拒绝，请先关闭游戏。

## 从源码运行与构建

1. 使用 **团结引擎 1.6.14（Unity 2022.3.61t15）** 打开工程目录 `小游戏/Corridor3D`。
2. 打开场景 `Assets/Scenes/Corridor3D.scene`，点击 Play 即可（首次进入是选角界面）。

**重新打包（Windows 64 位，Mono 后端）**：

- 游戏本体：编辑器执行 `WolfBuild.BuildWindows()`，或命令行 `Tuanjie.exe -batchmode -quit -projectPath <工程路径> -executeMethod WolfBuild.BuildWindowsFromCommandLine`，输出到 `小游戏/Corridor3D/Build/Windows64/`。
- 单文件版：`python tools/build_single_exe.py`（需要 .NET 8 SDK；若改了游戏内容，需把 `tools/SingleExeLauncher/Program.cs` 里的 `PayloadVersion` 加一）。
- 安装程序：`python tools/build_installer.py`（会一起生成 `卸载程序.exe`）。
- 图标：`python tools/Installer/make_icon.py`（需要 Pillow）。
- 改了界面文案后：在编辑器执行 `WolfSceneSetup.RebuildFont()` 重烘字体（当前预烘 707 字）。

**自动回归**：`Corridor3D.exe -autotest <报告路径>` 会自动走完 24 关（选角 → 讲解 → 任务 → 结算 / 小测），退出码 0 表示全部通过；`-autoshot <png>` 启动约 2.5 秒后截整帧并退出。两个参数只在命令行显式传入时生效。

## 目录结构

| 路径 | 内容 |
|---|---|
| `小游戏/Corridor3D/Assets/Scripts/` | 玩法脚本：状态机 `TutorialDirector`、24 角色数据 `TutorialCatalog` / `TrialCatalog`、UI `WolfUI`、NPC `NpcController` 等 |
| `小游戏/Corridor3D/Assets/Editor/` | 编辑器工具：`WolfSceneSetup`（场景 / 字体）、`WolfBuild`（打包） |
| `小游戏/Corridor3D/Assets/Fonts/` | 开源字体 `NotoSansSC-Regular.otf`、`NotoSansKR-Regular.ttf`、`NotoSansThai-Regular.ttf` 与 `OFL.txt` |
| `小游戏/Corridor3D/Assets/Resources/` | 预烘的 TMP 字体资产 `NotoSansSC SDF.asset` |
| `小游戏/Corridor3D/Assets/Docs/` | 教学演示说明、用户要求记录、场景参数、角色规则 |
| `小游戏/Corridor3D/tools/` | 单文件版与安装程序的打包脚本、图标生成 |
| `小游戏/Corridor3D/screenshots/` | 实机截图 |

## 文档

- [教学演示说明.md](小游戏/Corridor3D/Assets/Docs/教学演示说明.md)：运行、操作、代码结构、扩展指南、打包说明
- [用户要求记录.md](小游戏/Corridor3D/Assets/Docs/用户要求记录.md)：全部需求与落地索引、22 个试炼速查、安装程序说明
- [场景改造与每关场景.md](小游戏/Corridor3D/Assets/Docs/场景改造与每关场景.md)：场景参数与各关运行时改动
- [狼人杀角色规则.md](小游戏/Corridor3D/Assets/Docs/狼人杀角色规则.md)：24 个角色的规则整理

## 字体与许可

- 界面字体：**Noto Sans SC Regular**（Copyright 2014-2020 Adobe）、**Noto Sans KR Regular**、**Noto Sans Thai Regular**，均采用 SIL Open Font License 1.1，授权全文见 [OFL.txt](小游戏/Corridor3D/Assets/Fonts/OFL.txt)。
- 代码：MIT License，见 [LICENSE](LICENSE)。
- 文档、文案与截图：CC BY-NC-SA 4.0（署名-非商业性使用-相同方式共享）。
- 《猛兽派对》的名称、角色名称与相关设定版权归其权利人所有，**不在上述许可范围内**，本项目与权利人无关联。

## 用 AI 帮你背角色介绍（可选）

仓库里的 [狼人杀人物介绍.xlsx](狼人杀/狼人杀人物介绍.xlsx)（或整理版 [狼人杀角色规则.md](小游戏/Corridor3D/Assets/Docs/狼人杀角色规则.md)）可以发给 AI 当题库，配合下面这段提示词：

```text
你现在扮演面试官，只根据我提供的文档内容向我提问。
每次只问一道题；我答错或说不知道时，请直接告诉我正确答案并解释，然后记下这道题。
等我说“可以了”再问下一题。全部考完后，根据我的答题情况打一个 0~100 分的评分，并指出薄弱点；
然后重新开始一轮，专门考上一轮答错或不会的题。现在开始第一题。
```

## 关于 AI 辅助

本项目部分代码、界面文案和多语言翻译由 AI 辅助生成，并经过人工测试与校对；如发现错译、错字或行为与规则不符，欢迎提 Issue 指出。

## 反馈与贡献

欢迎提 Issue 反馈 Bug 或建议，也欢迎 PR 修正文案、补充角色教学。提交内容请使用自己原创的文字 / 素材或开源许可素材，不要上传官方美术、音频、Logo 或未获授权的资料。本项目不接收任何捐赠或赞助。

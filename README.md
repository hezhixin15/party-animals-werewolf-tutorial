# Party Animals · Werewolf Tutorial (Unofficial Fan Project)

<p align="center">
  <strong>English</strong> &nbsp;|&nbsp;
  <a href="README.zh-CN.md">简体中文</a> &nbsp;|&nbsp;
  <a href="README.pt-BR.md">Português (Brasil)</a> &nbsp;|&nbsp;
  <a href="README.ja.md">日本語</a> &nbsp;|&nbsp;
  <a href="README.th.md">ไทย</a> &nbsp;|&nbsp;
  <a href="README.zh-TW.md">繁體中文（台灣）</a> &nbsp;|&nbsp;
  <a href="README.es-ES.md">Español (España)</a> &nbsp;|&nbsp;
  <a href="README.ko.md">한국어</a> &nbsp;|&nbsp;
  <a href="README.fr.md">Français</a> &nbsp;|&nbsp;
  <a href="README.de.md">Deutsch</a>
</p>

> **Unofficial disclaimer**: This project is an unofficial fan-made tutorial. It is not affiliated with, endorsed by, or authorized by the developers or publishers of *Party Animals*. The *Party Animals* name, character names and related settings are the property of their respective rights holders.
>
> **Completely free**: This project has no in-app purchases, no ads and no paid content. It **does not accept donations or sponsorships of any kind** and has no payment channel whatsoever. Anyone charging money or soliciting donations under this project's name is impersonating the author.
>
> For learning and exchange only. If the rights holder considers any content inappropriate, please open an Issue and it will be handled or taken down immediately.

A 3D corridor plus a controllable character turn the rules of the *Party Animals* werewolf mode and the gameplay of all **24 identities** into an interactive tutorial you can actually play. Every character has its own level: role card → briefing card → mission practice → meeting vote → 3 quiz questions.

Keyboard and mouse only.

## Download

Go to the **[Releases](https://github.com/hezhixin15/party-animals-werewolf-tutorial/releases/latest)** page and download one of these:

| File | Size | Notes |
|---|---|---|
| `PartyAnimals_WerewolfTutorial_Setup.exe` | 168.5 MB | **Recommended.** Double-click to install into the current user folder (no administrator rights needed); desktop and Start menu shortcuts are created automatically; the install folder ships with `卸载程序.exe` and can also be removed from Settings → Apps or Control Panel → Programs and Features |
| `PartyAnimals_WerewolfTutorial_Portable.exe` | 58.5 MB | Single file, no installation — just double-click it. On first launch it unpacks itself into `%LOCALAPPDATA%\MengshouParty\Corridor3D`, then starts directly |
| `Corridor3D_Win64.zip` | 46.9 MB | Portable archive — extract it and run `Corridor3D.exe` (keep every file in the same folder) |

- System requirements: Windows 10 / 11 64-bit; no extra runtime or .NET installation needed.
- After installing, double-click the “猛兽派对 · 狼人杀教学演示” shortcut on your desktop to start.
- The program is not digitally signed. If Windows shows “Windows protected your PC”, click “More info → Run anyway”. Some antivirus tools may report a false positive on the self-extracting launcher.
- SHA-256 checksums for every attachment are provided in `SHA256SUMS.txt` inside the Release.

## Features

- **All 24 roles are playable**: the Face-Shifter, the Peanut Pal, plus 22 role trials (11 villagers, 7 killers, 4 neutrals).
- **3D corridor stage**: a U-shaped corridor (14 m switchback section), six NPCs numbered 1–6, a red “Emergency Meeting Button”, and a full meeting flow with speeches, voting and vote counting.
- **Complete teaching loop**: pick a role → briefing card (role / faction / skill / objective / teaching simplifications) → 2–3 mission steps → results card → 3 quiz questions (you can skip a single question or the whole quiz).
- **You learn even when you die**: the Streamer and the Screamer get tackled, knocked down and greyed out, after which the meeting starts automatically; a dead player's vote buttons are disabled, so you can only watch the vote being counted.
- **10 interface languages**: 简体中文, Português (Brasil), 日本語, ไทย, 繁體中文（台灣), Español (España), 한국어, Français, Deutsch and English. The language is picked from your system locale on first launch (unsupported locales fall back to English); press ESC in game and click the globe icon labelled “语言管理” to switch at any time — your choice is remembered. The installer and uninstaller support the same 10 languages.
- **Sharp on 1K / 2K / 4K**: TMP dynamic font sampled at 96 px with a 4096 atlas; the UI scales proportionally from a 1920×1080 base.
- **Open-source fonts**: the interface uses Noto Sans SC / KR / Thai (all under the SIL OFL 1.1), which may be redistributed freely with the project.

## Controls

| Key | Action |
|---|---|
| WASD / arrow keys | Move |
| Move the mouse | Turn the camera (Q / E also rotate) |
| Shift / Space | Sprint / jump |
| F | Interact: talk, pull the Emergency Meeting Button (within 2 m); the Engineer and the Common Killer drill into a manhole by holding F for about a second |
| V | Skill key: investigate / stab / assassinate / kill / infect / plant a bomb / deploy radar / devour (target must be within 2 m) |
| C | Copy or transform as the Face-Shifter; in trials it is stealth / roll / silence |
| Tab | Show manhole positions (Engineer / Common Killer) |
| Mouse left / right | Pass the bomb / put the radar device away |
| ESC | Pause menu: resume, restart this level, choose another role; the globe icon in the top-right opens “语言管理” for the 10 interface languages |
| R | Restart the current level |
| H | Show / hide the task hints |

## Fonts and licensing

- **This project uses a custom “non-commercial only” license**: see [LICENSE](LICENSE). You are free to study, modify, remix and share it publicly — the only restriction is that it **must not be used for commercial purposes** (paid products, ad monetization, in-app purchases, crowdfunding, company use and paid customization all count as commercial use).
- Interface fonts: **Noto Sans SC / KR / Thai**, SIL Open Font License 1.1, full text in [OFL.txt](小游戏/Corridor3D/Assets/Fonts/OFL.txt). The fonts are distributed under their own license and are not affected by the non-commercial clause above.
- Resources shipped with Unity / Tuanjie Engine (the TMP LiberationSans font, the EmojiOne sprite sheet, etc.) are distributed under their own licenses as well; the attribution files are kept in `Assets/TextMesh Pro/`.
- The *Party Animals* name, character names and related settings belong to their rights holders and are **not covered by the license above**; this project has no affiliation with them.

## Practice the character list with AI (optional)

The repository ships `狼人杀/狼人杀人物介绍.xlsx`, the character reference table. You can hand it to an AI and paste this prompt:

```text
You are now the interviewer. Only ask me questions based on the document I give you.
Ask one question at a time. If I answer incorrectly or say I don't know, tell me the
correct answer, explain it, and note the question down. Wait until I say "go on"
before asking the next question. Once every question is done, score my answers out
of 100 and point out my weak spots; then start a new round that only asks the
questions I got wrong or could not answer. Begin with the first question.
```

## Feedback and contributions

Issues and pull requests are welcome — report bugs, suggest improvements, fix wording or add missing role tutorials. Please only submit text, artwork and code you created yourself or material under an open-source license; do not upload official artwork, audio, logos or unlicensed material. This project does not accept donations or sponsorships.

Part of this project's code and translations were generated with AI assistance.

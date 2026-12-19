# -*- coding: utf-8 -*-
"""把根目录 README.zh-CN.md 的正文翻译成 8 种语言，生成各自的 README.<code>.md。

用法（在仓库根目录）：python 小游戏/Corridor3D/tools/i18n/translate_readme.py

做法与注意：
- 翻译走 clients5 Google 端点；结果缓存在 Temp/i18n/readme_cache.json，可重复执行（改中文源后请删缓存）。
- **按块翻译**：表格整块、引用块整块、其余逐行。逐格翻译会丢内容，整块翻译能保留 markdown 结构。
- **保护**：代码块、行内代码、链接地址、HTML 标签、品牌名「猛兽派对 / Party Animals」、
  文件名与路径用占位符挡住，译后还原；还原用宽松正则（Google 可能增删占位符周围的空格）。
- 品牌名在非中文版本统一写成英文 Party Animals。
"""
import io
import json
import os
import re
import sys
import time
import urllib.parse
import urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(HERE))))
CACHE = os.path.join(ROOT, "Temp", "i18n", "readme_cache.json")

LANGS = [
    ("pt-BR", "README.pt-BR.md", "pt"),
    ("ja", "README.ja.md", "ja"),
    ("th", "README.th.md", "th"),
    ("zh-TW", "README.zh-TW.md", "zh-TW"),
    ("es-ES", "README.es-ES.md", "es"),
    ("ko", "README.ko.md", "ko"),
    ("fr", "README.fr.md", "fr"),
    ("de", "README.de.md", "de"),
]
ORDER = [("README.md", "English"), ("README.zh-CN.md", "简体中文")] + [
    ("README.pt-BR.md", "Português (Brasil)"), ("README.ja.md", "日本語"), ("README.th.md", "ไทย"),
    ("README.zh-TW.md", "繁體中文（台灣）"), ("README.es-ES.md", "Español (España)"),
    ("README.ko.md", "한국어"), ("README.fr.md", "Français"), ("README.de.md", "Deutsch")]

TITLES = {
    "pt-BR": "Demonstração do Tutorial de Lobisomem de Party Animals (Projeto de Fã Não Oficial)",
    "ja": "Party Animals 人狼チュートリアル（ファン制作・非公式）",
    "th": "บทเรียน Werewolf ของ Party Animals (โครงการแฟน ไม่เป็นทางการ)",
    "zh-TW": "《猛獸派對》狼人殺教學演示（非官方粉絲作品）",
    "es-ES": "Tutorial de Hombres Lobo de Party Animals (Proyecto de Fan No Oficial)",
    "ko": "Party Animals 늑대인간 튜토리얼 (비공식 팬 프로젝트)",
    "fr": "Tutoriel Loup-Garou de Party Animals (Projet de fan non officiel)",
    "de": "Party Animals Werwolf-Tutorial (inoffizielles Fanprojekt)",
}

# 需要在译文里保持原样的品牌名 / 技术标识 / 文件名
PROTECT = [
    "PartyAnimals_WerewolfTutorial_Setup.exe",
    "PartyAnimals_WerewolfTutorial_Portable.exe",
    "Corridor3D_Win64.zip", "Corridor3D.exe", "SHA256SUMS.txt", "卸载程序.exe",
    "狼人杀人物介绍.xlsx", "语言管理",
    "《猛兽派对》", "《猛獸派對》", "猛兽派对", "猛獸派對",
    "Party Animals",
    "Noto Sans SC", "Noto Sans KR", "Noto Sans Thai", "SIL OFL 1.1",
    "TextMesh Pro", "LiberationSans", "EmojiOne", "CC BY 4.0", "MIT", "OFL",
    "Unity", "Tuanjie", "TMP", "Windows", "ESC", "WASD", "Shift", "Space", "Tab",
    "LICENSE", "OFL.txt", "Assets/TextMesh Pro/",
    "小游戏/Corridor3D/Assets/Fonts/OFL.txt",
]
PROTECT.sort(key=len, reverse=True)


def gt(text, tl):
    url = "https://clients5.google.com/translate_a/t?client=dict-chrome-ex&sl=zh-CN&tl=%s&q=%s" % (
        tl, urllib.parse.quote(text))
    last = None
    for attempt in range(5):
        try:
            req = urllib.request.Request(url, headers={
                "User-Agent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120 Safari/537.36"})
            with urllib.request.urlopen(req, timeout=45) as r:
                raw = r.read().decode("utf-8", "replace")
            data = json.loads(raw)
            if isinstance(data, str):
                return data
            if isinstance(data, list):
                if len(data) == 1 and isinstance(data[0], list):
                    data = data[0]
                parts = []
                for x in data:
                    if isinstance(x, str):
                        parts.append(x)
                    elif isinstance(x, list) and x and isinstance(x[-1], str):
                        parts.append(x[-1])
                if parts:
                    return "".join(parts)
            raise ValueError("unexpected response")
        except Exception as e:
            last = e
            time.sleep(2.0 + 2.0 * attempt)
    raise last


def shield(text):
    saved = []

    def put(v):
        saved.append(v)
        return " ZQP%dQZ " % (len(saved) - 1)

    text = re.sub(r"```.*?```", lambda m: put(m.group(0)), text, flags=re.S)
    text = re.sub(r"`[^`\n]+`", lambda m: put(m.group(0)), text)

    def link_repl(m):
        return "%s(%s)" % (m.group(1), put(m.group(2)))
    text = re.sub(r"\[([^\]\n]*)\]\(([^)\n]*)\)", link_repl, text)
    text = re.sub(r"<[^>\n]+>", lambda m: put(m.group(0)), text)
    for p in PROTECT:
        if p in text:
            text = text.replace(p, put(p))
    return text, saved


def unshield(text, saved):
    for i, v in enumerate(saved):
        text = re.sub(r"\s*ZQP\s*%d\s*QZ\s*" % i, lambda m: v, text)
    return text


def tr(text, tl):
    if not text.strip():
        return text
    shielded, saved = shield(text)
    try:
        out = gt(shielded, tl)
    except Exception as e:
        sys.stderr.write("translate failed: %s (%s)\n" % (e, text[:60]))
        return text
    out = unshield(out, saved)
    if tl != "zh-TW":
        for zh_name in ("《猛兽派对》", "《猛獸派對》", "猛兽派对", "猛獸派對"):
            out = out.replace(zh_name, "Party Animals")
    return out


def split_body(text):
    lines = text.split("\n")
    end = next(i for i, l in enumerate(lines) if l.strip() == "</p>")
    return "\n".join(lines[end + 1:]).strip()


def is_table_sep(line):
    return bool(re.match(r"^\|[\s:\-|]+\|$", line.strip()))


def blocks(body):
    """把正文切成 (kind, text) 块：table / quote / line。"""
    lines = body.split("\n")
    out = []
    i = 0
    while i < len(lines):
        line = lines[i]
        s = line.strip()
        if s.startswith("```"):
            # 代码块整体
            j = i + 1
            while j < len(lines) and not lines[j].strip().startswith("```"):
                j += 1
            j = min(j + 1, len(lines))
            out.append(("code", "\n".join(lines[i:j])))
            i = j
            continue
        if s.startswith("|"):
            j = i
            while j < len(lines) and lines[j].strip().startswith("|"):
                j += 1
            out.append(("table", "\n".join(lines[i:j])))
            i = j
            continue
        if s.startswith(">"):
            j = i
            while j < len(lines) and (lines[j].strip().startswith(">") or not lines[j].strip()):
                if lines[j].strip() and not lines[j].strip().startswith(">"):
                    break
                j += 1
            out.append(("quote", "\n".join(lines[i:j])))
            i = j
            continue
        out.append(("line", line))
        i += 1
    return out


def translate_blocks(body, tl):
    out = []
    for kind, text in blocks(body):
        if kind == "code":
            out.append(text)
            continue
        if kind == "table":
            trans = tr(text, tl)
            # 表格结构丢失时（行数不对）退回逐行翻译
            if trans.count("\n") != text.count("\n"):
                lines = []
                for l in text.split("\n"):
                    if is_table_sep(l):
                        lines.append(l)
                    else:
                        lines.append(tr(l, tl))
                trans = "\n".join(lines)
            out.append(trans)
            continue
        if kind == "quote":
            lines = []
            for l in text.split("\n"):
                if l.strip().startswith(">"):
                    m = re.match(r"^(\s*>\s*)(.*)$", l)
                    if m and m.group(2).strip():
                        lines.append(m.group(1) + tr(m.group(2), tl))
                    else:
                        lines.append(l)
                else:
                    lines.append(l)
            out.append("\n".join(lines))
            continue
        # 单行
        s = text.strip()
        if not s:
            out.append(text)
            continue
        if s.startswith("#"):
            m = re.match(r"^(#{1,6}\s+)(.*)$", text)
            out.append(m.group(1) + tr(m.group(2), tl) if m else text)
            continue
        m = re.match(r'^(\s*(?:[-*+]|\d+\.)\s+)(.*)$', text)
        if m:
            prefix, bodytext = m.group(1), m.group(2)
            out.append(prefix + tr(bodytext, tl) if bodytext.strip() else text)
            continue
        out.append(tr(text, tl))
    return "\n".join(out)


def lang_bar(current):
    parts = []
    for path, name in ORDER:
        parts.append("<strong>%s</strong>" % name if path == current else '<a href="%s">%s</a>' % (path, name))
    return '<p align="center">\n  ' + " &nbsp;|&nbsp;\n  ".join(parts) + "\n</p>\n"


def main():
    zh = io.open(os.path.join(ROOT, "README.zh-CN.md"), encoding="utf-8").read()
    body = split_body(zh)
    cache = json.load(io.open(CACHE, encoding="utf-8")) if os.path.exists(CACHE) else {}
    for code, fname, tl in LANGS:
        if code in cache:
            translated = cache[code]
            print("[%s] cached" % code)
        else:
            translated = translate_blocks(body, tl)
            cache[code] = translated
            os.makedirs(os.path.dirname(CACHE), exist_ok=True)
            json.dump(cache, io.open(CACHE, "w", encoding="utf-8"), ensure_ascii=False)
            print("[%s] translated" % code)
        page = "# %s\n\n%s\n%s\n" % (TITLES[code], lang_bar(fname), translated)
        io.open(os.path.join(ROOT, fname), "w", encoding="utf-8", newline="\n").write(page)
        print("  wrote %s (%d chars)" % (fname, len(page)))


if __name__ == "__main__":
    main()

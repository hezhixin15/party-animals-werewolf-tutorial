# -*- coding: utf-8 -*-
"""Apply human-curated overrides (overrides.tsv) to Assets/Resources/Loc/loc_<lang>.json.

overrides.tsv: one line per entry, "zh-key<TAB>lang<TAB>text".
Also sentence-cases Latin-script languages. Idempotent.
"""
import io
import json
import os

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
LOC_DIR = os.path.join(ROOT, "Assets", "Resources", "Loc")
TSV = os.path.join(HERE, "overrides.tsv")
LANGS = ["en", "pt-BR", "ja", "th", "zh-TW", "es-ES", "ko", "fr", "de"]
LATIN = ("en", "pt-BR", "es-ES", "fr", "de")


def cap_first(v):
    if v and "a" <= v[0] <= "z":
        return v[0].upper() + v[1:]
    return v


def load_overrides():
    table = {}
    for line in io.open(TSV, encoding="utf-8"):
        line = line.rstrip("\n")
        if not line or line.startswith("#"):
            continue
        parts = line.split("\t")
        if len(parts) != 3:
            raise ValueError("bad tsv line: %r" % line[:60])
        k, lang, val = parts
        table.setdefault(k, {})[lang] = val
    return table


def main():
    overrides = load_overrides()
    print("override keys:", len(overrides))
    for lang in LANGS:
        path = os.path.join(LOC_DIR, "loc_%s.json" % lang)
        data = json.load(io.open(path, encoding="utf-8"))
        hit = 0
        for it in data["items"]:
            k = it["k"]
            if k in overrides and lang in overrides[k]:
                it["v"] = overrides[k][lang]
                hit += 1
            elif lang in LATIN:
                it["v"] = cap_first(it["v"])
        json.dump(data, io.open(path, "w", encoding="utf-8"), ensure_ascii=False)
        print("polished", lang, "overrides applied:", hit, "/", len(data["items"]))


if __name__ == "__main__":
    main()

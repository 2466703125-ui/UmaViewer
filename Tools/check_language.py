"""Check the shipped UI dictionaries without starting Unity."""
import json
import re
from pathlib import Path
from string import Formatter

assets = Path(__file__).resolve().parents[1] / "Assets"
scripts = assets / "Scripts"


def unique(pairs):
    result = {}
    for key, value in pairs:
        assert key not in result, f"Duplicate entry: {key}"
        assert isinstance(value, str) and value.strip(), f"Empty caption: {key}"
        result[key] = value
    return result


def load(language):
    path = assets / "Resources" / "Localization" / (language + ".json")
    return json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=unique)


def fields(text):
    return sorted((field, spec) for _, field, spec, _ in Formatter().parse(text) if field is not None)


en = load("en")
zh = load("zh-CN")
assert en.keys() == zh.keys(), en.keys() ^ zh.keys()
for key in en:
    assert fields(en[key]) == fields(zh[key]), key

outfits = json.loads((assets / "Resources/Localization/outfits.json").read_text(encoding="utf-8"))
for key, translations in outfits.items():
    assert len(translations) == 3 and all(value.strip() for value in translations), key
    assert translations[0] != translations[2], key
for key in ("2", "5", "7", "8", "51", "101", "102", "100101", "0003_00_02", "casual"):
    assert len(set(outfits[key])) == 3, key
names = json.loads((assets / "Resources/Localization/names-ja.json").read_text(encoding="utf-8"))
assert names["6"]["1001"] == "スペシャルウィーク" and names["59"]


# IDs overlap between named NPCs and the Mob tab. Neither table may shadow the other.
def name_table(pairs):
    if all(isinstance(value, dict) for _, value in pairs):
        assert sorted(key for key, _ in pairs) == ["59", "6"]
        return dict(pairs)
    return unique(pairs)


cn = json.loads((assets / "Resources/Localization/names-zh-CN.json").read_text(encoding="utf-8"),
                object_pairs_hook=name_table)
assert cn["6"]["1003"] == "东海帝王" and cn["6"]["9001"] == "骏川手纲"
assert cn["59"]["9001"] == "玳瑁甲胄" and cn["59"]["9100"] == "柯巴之瞳"
for key, expected in {"1042": "采珠", "1090": "极峰", "1091": "强击", "1101": "大森逊",
                      "1127": "超常骏骥", "1131": "放声欢呼",
                      "9005": "安心泽刺刺美", "9007": "美丽安心泽", "9041": "高多芬柏布"}.items():
    assert cn["6"][key] == expected, key

# 1139 uses the viewer's built-in name. Mob coverage includes use_live = 0.
assert names["6"].keys() - cn["6"].keys() <= {"1139"}
assert names["59"].keys() == cn["59"].keys()
assert cn["59"]["9923"] == "BC篇序章用3"
for key, original in names["59"].items():
    translated = cn["59"][key]
    assert re.search(r"[\u3400-\u9fff]", translated) and not re.search(r"[ぁ-ヿ]", translated), key
    if original.startswith("UM_"):
        assert original in translated, key
    elif original.startswith("ウマ娘_"):
        assert translated == "赛马娘_" + key, key
for category, table in cn.items():
    for key, value in table.items():
        assert key.isdecimal() and value.lower() != "nan" and value == value.strip(), (category, key)
print(f"Checked {len(outfits)} outfit labels, {len(cn['6'])} Chinese character and {len(cn['59'])} Mob names.")

for path in scripts.rglob("*.cs"):
    text = path.read_text(encoding="utf-8-sig", errors="replace")
    for key in re.findall(r'UiLocale\.(?:Get\(|Bind\([^,\n]+,)\s*"([^"]+)"', text):
        assert key in en, (path, key)

for filename, weight in (("ViewerSansSC-Regular.ttf", 400), ("ViewerSansSC-Medium.ttf", 500),
                         ("NotoSansCJKsc-Bold.otf", 700)):
    with (assets / "Resources" / "Fonts" / filename).open("rb") as font:
        font.seek(4)
        count = int.from_bytes(font.read(2), "big")
        font.seek(12)
        tables = [font.read(16) for _ in range(count)]
        table = next(t for t in tables if t[:4] == b"OS/2")
        font.seek(int.from_bytes(table[8:12], "big") + 4)
        assert int.from_bytes(font.read(2), "big") == weight, filename

print(f"Checked {len(en)} bilingual captions, format arguments, literal keys and font weights.")

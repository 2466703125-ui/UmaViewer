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
print(f"Checked {len(outfits)} outfit labels in three languages and the offline name tables.")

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

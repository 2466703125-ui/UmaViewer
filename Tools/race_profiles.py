"""Regenerate the offline Sapporo targets from takamotoki's JRA v1 ZIP and reviewed records."""
import argparse
import csv
import io
import json
from collections import Counter, defaultdict
from datetime import date
from pathlib import Path
from zipfile import ZipFile

TOOLS = Path(__file__).resolve().parent
RES = TOOLS.parent / "Assets/Resources"
PROFILES = RES / "SapporoRaceProfiles.json"
DATASET = "https://www.kaggle.com/datasets/takamotoki/jra-horse-racing-dataset"
# Japanese registration names can be reused. Disambiguate the seven duplicates
# in this snapshot by foaling year, accounting for Japan's 2001 age change.
YEARS = {1008: 2004, 1040: 1984, 1074: 1994, 1090: 2009, 1129: 2015, 1137: 2014, 1148: 2018}
GRADE = {"G1": 1, "Jpn1": 1, "Pre-G": 1, "G2": 2, "G3": 3, "L": 4, "OP": 5,
         "Class3": 6, "Class2": 7, "Class1": 8, "Maiden": 9, "Local": 10}


def names(language):
    raw = json.loads((RES / f"Localization/names-{language}.json").read_text(encoding="utf-8-sig"))
    return {int(k): v for k, v in raw["6"].items()}


def category(grade, condition):
    if grade:
        return "G3" if grade == "G" else grade
    if "オープン" in condition:
        return "OP"
    for text, group in [("1500万", "Class3"), ("1600万", "Class3"), ("1000万", "Class2"),
                        ("500万", "Class1"), ("1勝", "Class1")]:
        if text in condition:
            return group
    return "Maiden"


def record(horse, day, race, grade, place, kind, start, metres, value, source, support="", **details):
    date.fromisoformat(day)
    if kind not in {"mph", "kmh", "leader", "split", "first", "last", "race"} or grade not in GRADE:
        raise ValueError((horse, kind, grade))
    if kind in ("mph", "kmh"):
        speed = value * 1.609344 if kind == "mph" else value
        details["measured"], details["unit"] = value, kind
        kind = "peak"
    else:
        speed = metres * 3.6 / value
        details["seconds"] = value
    if not 35 < speed <= 80 or not source.startswith("https://"):
        raise ValueError((horse, race, speed, source))
    row = dict(id=horse, date=day, race=race, grade=grade, place=place, kind=kind,
               start=start, metres=metres, kmh=round(speed, 5), source=source, **details)
    if support and support != "-":
        row["support"] = support
    return row


def supplemental():
    with (TOOLS / "race_evidence.tsv").open(encoding="utf-8-sig") as f:
        for r in csv.DictReader(f, delimiter="\t"):
            yield record(int(r["id"]), r["date"], r["race"], r["grade"], int(r["place"]), r["kind"],
                         int(r["start"]), float(r["metres"]), float(r["value"]), r["source"], r["support"])


def winners(archive, horses):
    by_name = {name: i for i, name in horses.items()}
    with ZipFile(archive) as z, z.open("19860105-20210731_race_result.csv") as f:
        rows = csv.reader(io.TextIOWrapper(f, encoding="utf-8-sig"))
        fields = next(rows)
        if [fields[i] for i in (1, 2, 5, 7, 30, 31, 32, 37, 42, 46, 48, 51, 57)] != [
                "レースID", "レース日付", "競馬場名", "競争条件", "レース名", "リステッド・重賞競走",
                "障害区分", "距離(m)", "着順", "馬名", "馬齢", "タイム", "上り"]:
            raise ValueError("Expected takamotoki JRA v1 race results")
        for r in rows:
            if not r or r[42] != "1" or r[32] or r[46] not in by_name:
                continue
            horse = by_name[r[46]]
            year = int(r[2][:4])
            birth = year - int(r[48]) + int(year < 2001)
            if horse in YEARS and birth != YEARS[horse]:
                continue
            yield horse, r


def sections(horse, r):
    metres = int(r[37])
    minutes, seconds = r[51].split(":")
    elapsed = int(minutes) * 60 + float(seconds)
    base = horse, r[2], r[30].strip(), category(r[31], r[7]), 1
    link = "https://db.netkeiba.com/race/" + r[1] + "/"
    if not r[57]:
        yield record(*base, "race", 0, metres, elapsed, link)
        return
    # Only the retained winners in this snapshot. Some early meetings
    # reported individual final FOUR furlongs rather than three.
    four = (r[5] in ("京都", "阪神") and r[2] < "1993-04") or (r[5] == "東京" and r[2] < "1990")
    tail = 800 if four else 600
    finish = float(r[57])
    if (four and not 40 <= finish < 56) or (not four and not 28 < finish < 44):
        raise ValueError(f"Verify sectional length for {r[1]} {r[46]}")
    evidence = dict(source=link, distance=metres, total=elapsed, last=finish)
    yield record(*base, "last", metres-tail, tail, finish, **evidence)
    # A fast front runner's run-in may be slower than its average. Both
    # clocks belong to the SAME runner. Do not use race-wide lap columns.
    yield record(*base, "first", 0, metres-tail, round(elapsed-finish, 2), **evidence)


def best_grade(records):
    champions = [r for r in records if r["place"] == 1]
    if not champions:
        return records
    tier = min(GRADE[r["grade"]] for r in champions)
    return [r for r in champions if GRADE[r["grade"]] == tier]


def choose(records):
    peaks = [r for r in records if r["kind"] == "peak"]
    short = [r for r in records if r["kind"] in ("split", "leader")]
    # Don't lower the target to a shorter sample if a top-tier win
    # demonstrably sustained a higher speed over a longer distance.
    candidates = peaks + short + best_grade(records)
    return max(candidates, key=lambda r: (r["kmh"], -r["metres"], r["date"]))


def generate(archive):
    horses = {i: n for i, n in names("ja").items() if 1000 <= i < 2000 or i in (2004, 9046, 9047, 9048)}
    grouped = defaultdict(list)
    for horse, row in winners(archive, horses):
        grouped[horse].append(row)
    results = defaultdict(list)
    for horse, rows in grouped.items():
        tier = min(GRADE[category(r[31], r[7])] for r in rows)
        for row in rows:
            if GRADE[category(row[31], row[7])] == tier:
                results[horse].extend(sections(horse, row))
    for extra in supplemental():
        results[extra["id"]].append(extra)
    if set(results) != set(horses):
        raise ValueError(f"Review roster mismatch {set(results) ^ set(horses)}")
    items = []
    for i in sorted(horses):
        winner = choose(results[i])
        if winner["place"] != 1 and i != 1052 and winner["kind"] not in ("peak", "split"):
            raise ValueError(f"No verified win for {i}")
        items.append(dict(name=horses[i], **winner))
    print(len(items), "profiles", Counter(x["kind"] for x in items))
    return items


def render(items):
    header = {"source": DATASET, "credit": "takamotoki, JRA Horse Racing Dataset v1, netkeiba",
              "license": "https://creativecommons.org/licenses/by/4.0/",
              "changes": "Selected results, supplemental timings and derived speeds. See Tools/race_evidence.tsv."}
    return (json.dumps(header, ensure_ascii=False, indent=2)[:-2] + ',\n  "items": [\n' +
            ",\n".join("    " + json.dumps(item, ensure_ascii=False) for item in items) + "\n  ]\n}\n")


# The archive is central racing. These fixtures from the supplemental
# evidence are classified by where they were run, not by grade or horse.
LOCAL_TRACKS = {
    "帝王賞": "大井", "東京大賞典": "大井", "川崎記念": "川崎", "かしわ記念": "船桥",
    "マイルチャンピオンシップ南部杯": "盛冈", "高知 4才4": "高知", "YSダービージョッキー特別F8": "高知",
}
OVERSEAS = {
    "Hong Kong Sprint": "香港", "Hong Kong Mile": "香港", "Hong Kong Vase": "香港", "QEII Cup": "香港",
    "Prix de l’Arc de Triomphe": "法国", "King George VI and Queen Elizabeth Diamond Stakes": "英国",
    "Breeders’ Cup Classic": "美国", "Breeders’ Cup Distaff": "美国", "Peter Pan Stakes": "美国",
}
# The dataset groups JpnI with G1. Use the contemporary JRA label in
# the report, retaining the original evidence and the same target speeds.
JPN_I_RESULTS = {
    ("2007-05-27", "東京優駿"): "https://www.jra.go.jp/datafile/seiseki/g1/derby/result/derby2007.html",
    ("2009-04-12", "桜花賞"): "https://www.jra.go.jp/datafile/seiseki/g1/ouka/result/ouka2009.html",
}


def report_entry(target):
    row = dict(target)
    race = row.get("race")
    if not race:
        row["circuit"] = "none"
    elif race in LOCAL_TRACKS:
        row.update(circuit="local", area=LOCAL_TRACKS[race])
    elif race in OVERSEAS:
        row.update(circuit="overseas", area=OVERSEAS[race])
    else:
        row["circuit"] = "central"
        result = JPN_I_RESULTS.get((row["date"], race))
        if result:
            row.update(grade="Jpn1", support=result)
    return row


def report(items, path):
    localized = {1139: "赌城大道", **names("zh-CN")}
    targets = {r["id"]: r for r in items}
    rows = []
    for i, name in sorted(names("ja").items()):
        target = targets.get(i, dict(id=i, name=name, kmh=66, kind="default", date=""))
        rows.append(dict(zh=localized[i], **report_entry(target)))
    template = (TOOLS / "race_profiles.html").read_text(encoding="utf-8")
    data = json.dumps(rows, ensure_ascii=False).replace("<", "\\u003c")
    path.write_text(template.replace("__RACES__", data), encoding="utf-8")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("--check", action="store_true")
    parser.add_argument("--report", type=Path, help="Write a standalone searchable Chinese timing sheet")
    args = parser.parse_args()
    items = generate(args.archive)
    content = render(items)
    if args.check:
        if PROFILES.read_text(encoding="utf-8") != content:
            raise SystemExit("Race profiles need updating")
    else:
        PROFILES.write_text(content, encoding="utf-8", newline="\n")
    if args.report:
        report(items, args.report)

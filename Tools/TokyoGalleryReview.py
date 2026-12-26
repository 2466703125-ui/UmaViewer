"""Publish a self-contained index next to original-resolution Player captures."""
from pathlib import Path
import sys, csv, json, struct, os

q = Path(sys.argv[1])
tag = sys.argv[2]
d = q/tag
prior = Path(sys.argv[3])/'full4'


def images(folder):
    result = []
    for file in sorted(folder.glob("*.png")):
        with file.open("rb") as f:
            head = f.read(24)
        assert head[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack('>2I',head[16:])==(2560,1440),file
        result.append(file.stem)
    return result


data = {"tag":tag, "base":Path(os.path.relpath(prior,q)).as_posix(),
        "photos":images(d), "before":images(prior),
        "review":json.loads((d/"review.json").read_text())}
points = []
last = 0
with (d/"avatar.csv").open(encoding='utf-8-sig') as stream:
    for r in csv.DictReader(stream):
        if r['run']!='visit-keio-b1-jr':
            continue
        leg = int(r['leg'])
        point = [round(float(r[k]),2) for k in ['distance','u','n','height','speed']] + [leg]
        if not points or leg!=last or point[0]-points[-1][0]>=1.5:
            points.append(point)
        last = leg
points.append(point)
assert last==156 and point[0]>2040
data["walk"] = points
data["stops"] = []
with (d/"stops.csv").open(encoding='utf-8-sig') as stream:
    for r in csv.DictReader(stream):
        data["stops"].append(r["stop"])
data["landmarks"] = [[1,"京王站"],[6,"正门"],[11,"富士 2F"],[16,"纪念 60"],[35,"地下餐饮"],[59,"映像厅"],[119,"东侧梯厅"],[136,"富士西翼"],[141,"西门"],[156,"JR 站"]]
source = Path(__file__).with_name("TokyoGallery.html").read_text(encoding="utf-8-sig")
(q/"东京看台与车站巡览.html").write_text(source.replace("/*RUN_DATA*/",json.dumps(data, ensure_ascii=False,separators=(',',':'))),encoding='utf8')
print(len(data["photos"]), "QHD Player images and", len(points),"actual walk samples")

"""Yodo observation loci. Translations of 137 mm between adjacent
oblique frames approximate a run at 8.22 m/s sampled at 60 Hz. All coordinates in metres."""
from pathlib import Path
import math, csv, sys

def site(u, n, h):
    a = math.radians(8.75)
    c, s = math.cos(a), math.sin(a)
    return ((u-153)*c+(n+171)*s, h+.14, (n+171)*c-(u-153)*s)

def write(q):
    stop = q / 'Ground' / 'shots.csv'
    original = Path(__file__).with_name('KyotoField') / 'Ground' / 'shots.csv'
    with original.open(encoding='utf-8-sig') as f:
        rows = list(csv.reader(f))
    def view(name, eye, target, angle):
        rows.append(['Surface-'+name, *(round(v, 6) for v in (*eye, *target)), angle])
    for name,eye,aim in [
        ('window',(62.6,34.9,6.6),(78.3,29.28,6.17)),
        ('inside',(63.4,32.2,6.31),(67.9,29.28,6.49)),
        ('outside',(71.3,25.35,6.49),(68.75,29.28,6.35)),
        ('station',(-90.,36.54,11.4),(-68.,30.88,10.72)),
        ('passage',(55.4,35.12,6.73),(59.7,27.42,5.99)),
        ('treads',(56.7,32.52,5.95),(57.78,29.8,4.9))]:
        view(name,site(*eye),site(*aim),58)
    for name,x,z,h in [('deck',0.,0.,4.94),('sand',-189.35,107.55,0.),('grass',-158.93,134.87,0.)]:
        # Oblique translation passes include handrail and wall intersection.
        for i in range(14):
            if name=='deck':
                eye=site(59.1+i*.137,32.16,6.32)
                aim=site(65.2+i*.137,30.22,4.82)
            else:
                eye=(x+i*.137,h+1.74,z)
                aim=(x+4.2+i*.137,h,z-.47)
            view('move-%s-%02d'%(name,i),eye,aim,53)
    with stop.open('w',newline='',encoding='utf8') as f:
        csv.writer(f).writerows(rows)
    print('Surface shots',len(rows)-1)

if __name__ == '__main__':
    write(Path(sys.argv[1]))

"""Compare previously shipped HNG2 sections with the rebuilt venue, independent of gzip metadata."""
from pathlib import Path
import csv, gzip, hashlib, struct, sys
def chunks(path):
    seen={}
    with gzip.open(path,'rb') as f:
        magic,count=struct.unpack('<4si',f.read(8))
        assert magic==b'HNG2'
        for _ in range(count):
            data=f.read(20)
            ln,limit,n,ni,authored=struct.unpack('<5i',data)
            name=f.read(ln)
            label=name.decode('utf8')
            h=hashlib.sha256(data+name)
            h.update(f.read(28*n+4*ni))
            for _ in (0,1):
                part=f.read(8);h.update(part)
                m,t=struct.unpack('<ii',part)
                h.update(f.read(12*m+4*t))
            assert label not in seen,label
            seen[label]=h.hexdigest()
        assert not f.read(1)
    return seen
def compare(before,after,dest):
    a=chunks(before);b=chunks(after)
    extra=b.keys()-a.keys()
    changes=[k for k in a if b.get(k)!=a[k]]
    print('old',len(a),'new',len(b),'added',len(extra),'changed',len(changes),changes[:10])
    with Path(dest).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.writer(f);w.writerow(('section','original','new','match'))
        w.writerows((k,v,b.get(k),b.get(k)==v) for k,v in a.items())
    assert len(a)==207 and len(extra)==70 and all(k.startswith('06 Infield') for k in extra)
    assert not changes,changes
if __name__=='__main__':compare(*sys.argv[1:])

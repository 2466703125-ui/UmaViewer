using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

// No bundle changes. Clone the verified surfaces for this view only. The
// walk scene collects the very same triangles after these cuts are made.
internal sealed partial class HanshinDetail {
    static void InfieldOpenings(MeshFilter f, bool[] removed, bool tokyo){
        var m=f.sharedMesh;
        var v=m.vertices;
        var index=m.triangles;
        void Open(int first,float u,float n,float h){
            V centre=tokyo?FuchuLane(u,n,h):SapporoWalkSurface.HanshinCoord(u,n,h);
            var b=new Bounds(f.transform.TransformPoint(v[index[first*3]]),V.zero);
            for(int j=0;j<6;j++)b.Encapsulate(f.transform.TransformPoint(v[index[first*3+j]]));
            if(V.Distance(centre,b.center)>.18f)
                throw new InvalidDataException("Unexpected infield sill "+f.name+" #"+first+" "+b.center+" vs "+centre);
            removed[first]=removed[first+1]=true;
        }
        // Replace the sloping roadbed as well as the portal. Warped quads
        // cut through the tactile band if the prefab's old diagonal survives.
        void Deck(int a,int b){
            for(int i=a;i<=b;i++)removed[i]=true;
        }
        if(tokyo){
            if(f.name=="base_lm01"){
                Open(2632,-211.18f,154.69f,-1.608f);Open(2638,-188.27f,154.915f,-1.608f);
                Open(4152,-164.82f,57.88f,-1.073f);Open(4040,-55.595f,-88.56f,-3.365f);
                Open(3778,-20.964f,48.651f,-2.746f); // steep slab and its cheek triangles
                removed[38]=removed[39]=true;
                Deck(1909,1912);Deck(2753,2760);Deck(3933,3934);Deck(4022,4023);Deck(4175,4184);
            }else if(f.name=="base_lm00"){
                Open(2511,178.995f,93.972f,-2.234f);Open(840,347.246f,231.016f,-3.972f);
                Open(718,364.476f,229.61f,-4.03f);
                Deck(74,75);Deck(78,79);Deck(82,83);Deck(711,714);Deck(2175,2180);
            }
        }else if(f.name=="base_lm00"){
            Open(2300,14.848f,94.815f,-2.414f);Open(2387,306.028f,87.23f,-1.839f);
            Open(1815,296.456f,205.99f,-1.299f);
            Deck(1569,1572);Deck(1781,1792);Deck(2289,2290);Deck(2406,2415);
        }else if(f.name=="base_lm01"){
            Open(2341,-3.94f,94.572f,-2.341f);Open(2183,-254.348f,-8.714f,-1.501f);
            Open(2185,-368.67f,8.634f,-1.779f);Open(2348,-153.15f,-28.41f,-1.99f);
            Deck(50,53);Deck(2116,2119);Deck(2160,2163);Deck(2231,2234);Deck(2308,2309);
        }else if(f.name=="base01"){
            Open(5994,15.991f,186.063f,-2.781f);Open(6016,-17.709f,185.415f,-2.781f);
        }
    }
    void OpenHanshinLinks(MeshFilter[] surfaces){
        foreach(var gate in new[]{("base_lm00",2461),("base_lm01",2527),("base01",10427)}){
            var f=surfaces.Single(x=>x.name==gate.Item1);
            var m=f.sharedMesh;
            if(!m.isReadable||m.subMeshCount!=1||m.GetIndexCount(0)!=gate.Item2*3)
                throw new InvalidDataException("Changed Hanshin infield topology "+gate.Item1);
            var remove=new bool[gate.Item2];
            InfieldOpenings(f,remove,false);
            var copy=Own(Instantiate(m));copy.name=m.name+" Nigawa retained";
            // Backstretch hedge foundations hang 29 cm below the terrain.
            // Lower only the sill and the ends of the two walls sharing it.
            if(f.name=="base_lm01"){
                var v=copy.vertices;
                var a=SapporoWalkSurface.HanshinCoord(-256.929f,-9.976f,-2.486f);
                var b=SapporoWalkSurface.HanshinCoord(-251.767f,-7.452f,-2.486f);
                int lowered=0;
                for(int i=0;i<v.Length;i++){
                    V p=f.transform.TransformPoint(v[i]);
                    if(Mathf.Min((p-a).sqrMagnitude,(p-b).sqrMagnitude)>.0036f)continue;
                    v[i]=f.transform.InverseTransformPoint(p-V.up*.655f);lowered++;
                }
                if(lowered<2||lowered>16)throw new InvalidDataException("Hanshin hedge sill");
                copy.vertices=v;
            }
            copy.SetTriangles(m.triangles.Where((_,i)=>!remove[i/3]).ToArray(),0);
            fuchuBase.Add((f,m));f.sharedMesh=copy;
        }
    }
}

internal sealed partial class HanshinArchitecture {
    // Roof heights below grade must not block rain on the track above.
    // Hanshin's smaller atlas stops west of the stands. Keep a sparse
    // continuation for the off-atlas entries used by the local runner.
    readonly Dictionary<Vector2Int,float> linkShelter=new Dictionary<Vector2Int,float>();
    bool BeyondAtlas(V p)=>linkShelter.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x*2),Mathf.FloorToInt(p.z*2)),out float top)&&p.y+.34f<top;
    void InfieldCover(byte[] rgba,int w,int h,float ox,float oz,float dx,float dz){
        var file=Resources.Load<TextAsset>(Fuchu?"TokyoLinkCover":"HanshinLinkCover");
        if(!file)throw new InvalidDataException("Missing infield soffits");
        V Pos(float u,float n)=>Fuchu?HanshinDetail.FuchuLane(u,n,0):SapporoWalkSurface.HanshinCoord(u,n);
        try{
            using(var r=new BinaryReader(new MemoryStream(file.bytes))){
                while(r.BaseStream.Position<r.BaseStream.Length){
                    V a=Pos(r.ReadSingle(),r.ReadSingle()),b=Pos(r.ReadSingle(),r.ReadSingle());
                    float width=r.ReadSingle()+.075f,top=r.ReadSingle();
                    V d=b-a;float size=d.magnitude;d/=size;
                    int code=Mathf.Clamp(Mathf.CeilToInt((top+7)/(Fuchu?.30f:.20f)),0,255);
                    V lo=V.Min(a,b)-V.one*width,hi=V.Max(a,b)+V.one*width;
                    bool Inside(V p){
                        V q=p-a;float t=V.Dot(q,d);
                        return t>-.19f&&t<size+.19f&&(q-t*d).sqrMagnitude<width*width;
                    }
                    if(!Fuchu&&(lo.x< -ox||lo.z< -oz)){
                        for(int j=Mathf.FloorToInt(lo.z*2);j<=hi.z*2;j++)
                            for(int i=Mathf.FloorToInt(lo.x*2);i<=hi.x*2;i++)
                                if(Inside(new V(i*.5f+.25f,0,j*.5f+.25f)))linkShelter[new Vector2Int(i,j)]=top;
                    }
                    for(int j=Mathf.Max(0,(int)((lo.z+oz)/dz));j<h&&j<=(hi.z+oz)/dz;j++)
                        for(int i=Mathf.Max(0,(int)((lo.x+ox)/dx));i<w&&i<=(hi.x+ox)/dx;i++){
                            int k=(j*w+i)*4;
                            if(rgba[k]<code&&Inside(new V(dx*(i+.5f)-ox,0,dz*(j+.5f)-oz)))rgba[k]=(byte)code;
                        }
                }
            }
        }finally{Resources.UnloadAsset(file);}
    }
}

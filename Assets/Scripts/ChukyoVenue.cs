using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class HanshinDetail {
    internal bool Chukyo { get; private set; }
    internal (string zh,string en,V point,float heading)[] ChukyoStops;
    ChukyoTrack chukyoTrack;

    void BuildChukyo(Transform root){
        Chukyo=true;
        var paths=ChukyoLayout.Load();
        var original=root.GetComponentsInChildren<MeshFilter>(true);
        OpenChukyoEnds(original,paths);
        TrimChukyoStand(root);
        StandFocus=new V(-83,14,70);
        BoardFocus=new V(-92.82374f,8.76f,-78.16676f);
        RailFocus=new V(-89,1,18.2f);
        TreeFocus=new V(113,3,-88);
        chukyoTrack=new ChukyoTrack(root);
        ArrangeChukyo(false,0);
        Architecture=HanshinArchitecture.MakeChukyo(this,root,paths,original);
        ChukyoPaving(original);
        ChukyoStops=new (string zh,string en,V point,float heading)[]{
            ("草地终点","Turf finish",new V(-96,0,21.5f),-95.5f),
            ("砂地直道","Dirt finish",new V(-96,0,-6.6f),-95),
            ("冲刺上坡","Final climb",new V(236,-1.864f,53.3f),-95),
            ("对面直道","Back stretch",new V(75,.978f,-251),90),
            ("计时大屏","Turf Vision",new V(-92,0,-46),180)
        }.Concat(ChukyoStandStops()).Concat(paths.places.Select(p=>(p.zh,p.en,new V(p.x,p.y,p.z),p.heading))).ToArray();
        Debug.Log($"[Chukyo] stands and infield triangles={Architecture.Tris} landings={ChukyoStops.Length} native caps={paths.caps.Length} rails={WalkRailTops.Count}");
    }
    internal void ArrangeChukyo(bool dirt,int distance){
        chukyoTrack.Arrange(dirt,distance);
        WalkRailTops.Clear();
        WalkRailTops.AddRange(chukyoTrack.RailTops);
    }
    internal void ChukyoFrame(Camera camera,int weather,int period){
        if(chukyoTrack==null)return;
        if(weather!=lastWeather||period!=lastTime){
            chukyoTrack.SetWeather(weather,period);
            lastWeather=weather;lastTime=period;
        }
        chukyoTrack.UpdateForCamera(camera);
        Architecture?.ChukyoHedgeFrame(camera);
    }
    void RestoreChukyo(){
        chukyoTrack?.Dispose();
        chukyoTrack=null;
    }
    void OpenChukyoEnds(MeshFilter[] original,ChukyoLayout layout){
        if(layout.caps.Length!=6)throw new InvalidDataException("Expected six Chukyo ramp ends");
        foreach(var group in layout.caps.GroupBy(c=>c.mesh)){
            var f=original.Single(o=>o.name==group.Key);
            var source=f.sharedMesh;
            if(!source||source.subMeshCount!=1||!source.isReadable)
                throw new InvalidDataException("Unreadable Chukyo ramp "+group.Key);
            var v=source.vertices;
            var t=source.triangles;
            var remove=new HashSet<int>();
            foreach(var cap in group){
                if(t.Length!=cap.count*3||cap.first<0||cap.first+1>=cap.count)
                    throw new InvalidDataException("Changed Chukyo topology "+group.Key);
                var b=new Bounds(f.transform.TransformPoint(v[t[cap.first*3]]),V.zero);
                for(int k=cap.first*3;k<(cap.first+2)*3;k++)b.Encapsulate(f.transform.TransformPoint(v[t[k]]));
                V foot=new V(b.center.x,b.min.y,b.center.z);
                if(b.size.y<3.96f||V.Distance(foot,new V(cap.x,cap.y,cap.z))>.05f)
                    throw new InvalidDataException("Chukyo ramp moved "+foot);
                cap.crown=b.max.y;
                remove.Add(cap.first);remove.Add(cap.first+1);
            }
            var copy=Own(Instantiate(source));copy.name=source.name+" Chukyo ramps";
            copy.SetTriangles(t.Where((i,j)=>!remove.Contains(j/3)).ToArray(),0);
            fuchuBase.Add((f,source));f.sharedMesh=copy;
        }
    }
    internal void HideChukyo(Renderer r){
        if(!r)return;
        hiddenFuchu.Add((r,r.enabled));r.enabled=false;
    }
}

internal sealed partial class HanshinArchitecture {
    internal bool ChukyoField {get;private set;}
    ChukyoLayout chukyoPlan;
    internal static HanshinArchitecture MakeChukyo(HanshinDetail detail,Transform root,ChukyoLayout plan,MeshFilter[] native){
        var g=new GameObject("中京・ペガサス / ツインハット / 馬場内遊園地");
        g.transform.SetParent(detail.transform,false);
        var a=g.AddComponent<HanshinArchitecture>();
        a.ChukyoField=true;a.venue=root;a.chukyoPlan=plan;
        a.LoadChukyoStand();
        a.LoadChukyoLinks();
        a.LoadChukyoHurdles();
        a.LoadChukyoContext();
        a.LoadChukyoHouses(detail,native);
        a.LoadChukyoHedges(detail,native);
        a.LoadChukyoOutbuildings(detail,native);
        a.LoadChukyoPark(detail,native);
        return a;
    }
}

internal sealed partial class SapporoWalkSurface {
    // Keep live switch rails, posts and ground on the same geometry revision as
    // the renderer. Split vertical ground returns from the six original floors.
    void ChukyoBase(HanshinDetail detail,MeshFilter[] sources,out int ground,out int buildings,out int rails){
        ground=buildings=rails=0;
        foreach(var f in sources){
            if(!f.sharedMesh||f.transform.IsChildOf(detail.transform))continue;
            string n=f.name;
            bool road=n=="turf_lm00"||n=="turf_lm01"||n=="dirt_lm00"||n=="dirt_lm01";
            bool apron=n=="base_lm00"||n=="base_lm01";
            bool house=n=="base01"||n=="base02"||n=="base03"||n=="base04";
            if(apron||house){
                ChukyoSplit(f,apron);
                if(apron)ground++;else buildings++;
            }else if(road){
                Node(n,f.transform,FloorLayer).AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;ground++;
            }else if(n.StartsWith("fence0")||n.StartsWith("rachi_move")||n.StartsWith("rachi_string")){
                Node(n,f.transform,RailLayer).AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;rails++;
            }else if(n=="halon_base"){
                Node(n,f.transform,WallLayer).AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
            }
        }
        if(ground!=6||buildings!=4||rails<16)
            throw new InvalidDataException($"Missing Chukyo surface {ground}/{buildings}/{rails}");
    }
    void ChukyoSplit(MeshFilter f,bool apron){
        var m=f.sharedMesh;
        var v=m.vertices;var t=m.triangles;
        var floors=new List<int>();var walls=new List<int>();
        var mx=f.transform.localToWorldMatrix;
        for(int i=0;i<t.Length;i+=3){
            var a=mx.MultiplyPoint3x4(v[t[i]]);
            var b=mx.MultiplyPoint3x4(v[t[i+1]]);
            var c=mx.MultiplyPoint3x4(v[t[i+2]]);
            var normal=V.Cross(b-a,c-a);
            if(normal.sqrMagnitude<1e-13f)continue;
            float top=Mathf.Max(a.y,Mathf.Max(b.y,c.y));
            bool up=normal.normalized.y>.81f;
            var part=up&&(apron||top<.48f)?floors:walls;
            part.Add(t[i]);part.Add(t[i+1]);part.Add(t[i+2]);
        }
        void Add(List<int> indices,int layer,string name){
            if(indices.Count==0)return;
            var copy=Own(new Mesh{name=name,indexFormat=m.indexFormat});
            copy.vertices=v;copy.SetTriangles(indices,0);
            Node(name,f.transform,layer).AddComponent<MeshCollider>().sharedMesh=copy;
        }
        Add(floors,FloorLayer,f.name);
        Add(walls,WallLayer,f.name+" returns");
    }
}

public sealed partial class CourseScene {
    void ChukyoView(int slot){
        if(slot==0){focus=hanshin.StandFocus;yaw=-21;pitch=8;radius=127;}
        if(slot==1){focus=hanshin.RailFocus;yaw=-98;pitch=5;radius=9;}
        if(slot==2){focus=hanshin.BoardFocus;yaw=180;pitch=4;radius=46;}
        if(slot==3){focus=hanshin.TreeFocus;yaw=128;pitch=16;radius=60;}
        Place();hanshinClimate.SyncCamera();
    }
}

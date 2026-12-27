using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

[Serializable] internal sealed class ChukyoLayout {
    [Serializable] internal sealed class Cap {
        public string mesh; public int count,first; public float x,y,z;
        [NonSerialized] public float crown;
    }
    [Serializable] internal sealed class Stop {
        public string zh,en; public float x,y,z,heading;
    }
    [Serializable] internal sealed class Section {
        public float x,y,z,rx,rz;
        public V P=>new V(x,y,z);
        public V R=>new V(rx,0,rz);
    }
    [Serializable] internal sealed class Way {
        public string name;
        public bool @public,closeSide;
        public Section[] sections;
        public float Rise=>@public?2.91f:3.1f;
        public bool Cross=>name.EndsWith("junction",StringComparison.Ordinal);
    }
    public Stop[] places;
    public Cap[] caps;
    public Way[] paths;
    public static ChukyoLayout Load(){
        var data=Resources.Load<TextAsset>("Chukyo/Links/Wayfinding");
        if(!data)throw new InvalidDataException("Missing Chukyo survey");
        try{return JsonUtility.FromJson<ChukyoLayout>(data.text);}
        finally{Resources.UnloadAsset(data);}
    }
}

internal sealed partial class HanshinArchitecture {
    // Write roof heights to the common canopy red channel before the GPU
    // and face-light copies diverge. The upper grass stays above this layer.
    void AddChukyoShelter(byte[] rgba){
        AddChukyoHouseShelter(rgba);
        foreach(var path in chukyoPlan.paths){
            for(int k=1;k<path.sections.Length;k++){
                var a=path.sections[k-1];var b=path.sections[k];
                var d=V.ProjectOnPlane(b.P-a.P,Y);
                var lo=V.Min(a.P,b.P)-V.one*4;var hi=V.Max(a.P,b.P)+V.one*4;
                for(int j=Mathf.FloorToInt((lo.z+288)/.375f);j<=(hi.z+288)/.375f;j++)
                for(int i=Mathf.FloorToInt((lo.x+960)/.375f);i<=(hi.x+960)/.375f;i++){
                    if((uint)i>=MapWidth||(uint)j>=MapHeight)continue;
                    var p=new V((i+.5f)*.375f-960,0,(j+.5f)*.375f-288);
                    float t=V.Dot(p-a.P,d)/d.sqrMagnitude;
                    if(t<-.02f||t>1.02f)continue;
                    V c=V.Lerp(a.P,b.P,t);
                    if(V.ProjectOnPlane(p-c,Y).magnitude>V.Lerp(a.R,b.R,t).magnitude+.16f)continue;
                    int ix=(j*MapWidth+i)*4;
                    int code=Mathf.CeilToInt((c.y+path.Rise+7)/.30f);
                    rgba[ix]=(byte)Mathf.Clamp(Mathf.Max(rgba[ix],code),0,255);
                }
            }
        }
    }
    // The original end caps reached up to the lawn. Retain a solid lintel
    // between that surveyed edge and the new soffit at each genuine mouth.
    void LoadChukyoLinks(){
        int portals=0;
        foreach(var path in chukyoPlan.paths){
            var s=new Sector();
            bool park=path.@public;
            var wall=Color(park?0xd7e3e2:0xe1d6be,51);
            var pave=Color(park?0x9caaaf:0x80695b,park?50:53);
            var stripe=Color(park?0x16777d:0x287055,55);
            var basecoat=Color(park?0x375e6c:0x463a36,55);
            var gold=Color(0xe8bd61,55);
            var top=Color(0xc3c6bc,53);
            float h=path.Rise;
            void Portal(ChukyoLayout.Section end,ChukyoLayout.Section inside){
                foreach(var cap in chukyoPlan.caps){
                    if(V.Distance(end.P,new V(cap.x,cap.y,cap.z))>.05f)continue;
                    float rise=cap.crown-end.y;
                    if(rise<h)throw new InvalidDataException("Insufficient Chukyo portal height");
                    var outward=V.Cross(end.R,Y).normalized;
                    if(V.Dot(outward,inside.P-end.P)>0)outward=-outward;
                    V w=end.R+end.R.normalized*.009f;
                    V foot=end.P+Y*h;
                    V ledge=end.P+Y*rise;
                    s.view.Quad(foot-w,foot+w,ledge+w,ledge-w,wall,outward);
                    s.wall.Quad(foot-w,foot+w,ledge+w,ledge-w,wall,outward);
                    void Band(float bottom,float height,Color32 col){
                        V u=foot+Y*bottom+outward*.011f,v=u+Y*height;
                        s.view.Quad(u-w,u+w,v+w,v-w,col,outward);
                    }
                    Band(0,.118f,stripe);
                    Band(.143f,.032f,gold);
                    portals++;
                }
            }
            var sections=path.sections;
            Portal(sections[0],sections[1]);
            Portal(sections[sections.Length-1],sections[sections.Length-2]);
            for(int k=1;k<path.sections.Length;k++){
                var a=path.sections[k-1];var b=path.sections[k];
                V p=a.P,q=b.P;
                var d=(q-p).normalized;
                var across=(a.R+b.R).normalized;
                V A(float side,float y)=>p+a.R*side+Y*y;
                V B(float side,float y)=>q+b.R*side+Y*y;
                void Panel(V u,V v,V w,V x,V normal,Color32 col,int physics){
                    s.view.Quad(u,v,w,x,col,normal);
                    if(physics!=0)(physics==1?s.floor:s.wall).Quad(u,v,w,x,col,normal);
                }
                Panel(A(-1,0),A(1,0),B(1,0),B(-1,0),Y,pave,1);
                Panel(A(-1,h),A(1,h),B(1,h),B(-1,h),-Y,top,2);
                float dist=V.Distance(p,q);
                int lamps=Mathf.Max(1,Mathf.RoundToInt(dist/4.8f));
                for(int j=0;j<lamps;j++){
                    V loc=V.Lerp(p,q,(j+.5f)/lamps)+Y*(h-.08f);
                    s.view.Box(loc,across,V.Cross(across,Y),1.42f,.25f,.115f,Color(0x485654,54));
                    s.view.Box(loc-Y*.061f,across,V.Cross(across,Y),1.24f,.205f,.032f,Color(0xffedc3,57));
                }
                foreach(int side in new[]{-1,1}){
                    if(path.Cross&&(!path.closeSide||side<0))continue;
                    V inner=-across*side;
                    Panel(A(side,0),B(side,0),B(side,h),A(side,h),inner,wall,2);
                    void Band(float low,float high,Color32 color){
                        V off=inner*.008f;
                        Panel(A(side,low)+off,B(side,low)+off,B(side,high)+off,A(side,high)+off,inner,color,0);
                    }
                    Band(.005f,.37f,basecoat);
                    Band(1.025f,1.188f,stripe);
                    Band(1.205f,1.233f,gold);
                    Band(h-.21f,h-.16f,basecoat);
                    // Recessed drainage and a continuous tactile lane in the
                    // public passage. No transverse strips across a junction.
                    float m=side*.94f;
                    Panel(A(m,.006f),B(m,.006f),B(side*.98f,.006f),A(side*.98f,.006f),Y,basecoat,0);
                    if(park&&side<0){
                        for(int j=0;j<4;j++){
                            float z=-.47f+.025f*j;
                            Panel(A(z,.008f),B(z,.008f),B(z+.019f,.008f),A(z+.019f,.008f),Y,gold,0);
                        }
                    }
                    // Alternating race-colour panels between movement joints.
                    int n=Mathf.FloorToInt(dist/5);
                    for(int j=0;j<n;j++){
                        V c=V.Lerp(A(side,1.92f),B(side,1.92f),(j+.5f)/n)+inner*.017f;
                        V u=V.ProjectOnPlane(B(side,0)-A(side,0),Y).normalized;
                        V v=Y*.235f;
                        void Badge(float x,Color32 color){
                            V pos=c+u*x;
                            Panel(pos-u*.23f,pos+v,pos+u*.23f,pos-v,inner,color,0);
                        }
                        Badge(-.54f,stripe);Badge(0,gold);Badge(.54f,stripe);
                    }
                }
            }
            Flush("Chukyo | "+path.name,s);
        }
        if(portals!=6)throw new InvalidDataException("Changed Chukyo tunnel connections");
    }
}

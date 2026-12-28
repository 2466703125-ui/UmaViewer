using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

internal sealed partial class HanshinArchitecture
{
    // Model-space metres in left-handed Unity X/Y/Z. Stations 1–6 are
    // on the turf loop and 7 is in the second-turn starting pocket.
    // The source table comes from Tools/ChukyoHurdles.py and the local survey.
    static readonly (float x,float y,float z,float dx,float dz,float span,
        float crossSlope,float slope,float height,float depth)[] ChukyoFences = {
        // BEGIN SURVEY
            (8.74003522f, 0.80245397f, -261.63971244f, 0.99999978f, 0.00065990f, 30.54820742f, 0.00001475f, 0.00263274f, 1.30000000f, 1.55000000f),
            (140.75264182f, 1.07288741f, -261.36023654f, 0.99999968f, 0.00080330f, 30.18479658f, 0.00005038f, -0.00316312f, 1.30000000f, 1.55000000f),
            (272.75880849f, 0.62271082f, -261.08316590f, 0.99999986f, 0.00052840f, 29.82423450f, 0.00020140f, -0.00528080f, 1.30000000f, 1.55000000f),
            (498.18883802f, -0.77206822f, -106.07572568f, 0.09912740f, 0.99507475f, 28.33948909f, 0.00002832f, -0.00468545f, 1.20000000f, 1.15000000f),
            (256.64209817f, -2.22859109f, 64.47747761f, -0.99603966f, -0.08891010f, 29.95850041f, 0.00000026f, 0.01649595f, 1.30000000f, 1.55000000f),
            (119.17787743f, -0.32075738f, 52.20923518f, -0.99604221f, -0.08888150f, 29.95897635f, 0.00000005f, 0.00207342f, 1.20000000f, 1.80000000f),
            (-271.31459729f, 0.12915000f, -140.24064095f, 0.67189747f, -0.74064417f, 30.38016467f, 0.00000000f, 0.00000000f, 1.30000000f, 1.55000000f),
        // END SURVEY
    };

    readonly List<GameObject> chukyoHurdleViews=new List<GameObject>();
    readonly List<(Mesh mesh,bool floor)> chukyoHurdleSolids=new List<(Mesh,bool)>();
    internal bool ChukyoDeployed { get; private set; }

    internal void LoadChukyoHurdles()
    {
        if (!ChukyoDeployed && Array.IndexOf(Environment.GetCommandLineArgs(),"-chukyo-hurdles")>=0)
            ToggleChukyoHurdles();
    }

    // Called only in free camera, before a walker builds its private PhysX scene.
    // Keep one owned copy per venue. Distance culling affects fine fibres only.
    internal void ToggleChukyoHurdles()
    {
        if (chukyoHurdleViews.Count==0) {
            if (!mat) throw new InvalidOperationException("Load the Chukyo exterior material before hurdles");
            int firstMesh=WalkMeshes.Count,firstObject=transform.childCount;
            for (int i=0;i<ChukyoFences.Length;i++) BuildChukyoHurdle(i);
            for (int i=firstObject;i<transform.childCount;i++) chukyoHurdleViews.Add(transform.GetChild(i).gameObject);
            chukyoHurdleSolids.AddRange(WalkMeshes.GetRange(firstMesh,WalkMeshes.Count-firstMesh));
        } else if (ChukyoDeployed) {
            foreach (var item in chukyoHurdleSolids) WalkMeshes.Remove(item);
        } else WalkMeshes.AddRange(chukyoHurdleSolids);
        ChukyoDeployed=!ChukyoDeployed;
        foreach (var go in chukyoHurdleViews) go.SetActive(ChukyoDeployed);
        Debug.Log($"[ChukyoHurdles] deployed={ChukyoDeployed} sections={chukyoHurdleSolids.Count} physicalStreams={WalkMeshes.Count}");
    }

    void BuildChukyoHurdle(int index)
    {
        var f=ChukyoFences[index];
        bool mobile=index==3 || index==5;
        string name="Chukyo | hurdle "+(index+1);
        var s=new Sector();
        var trim=new Sector();
        var rng=new System.Random(100070+index);
        V d=new V(f.dx,0,f.dz), side=new V(f.dz,0,-f.dx);
        V origin=new V(f.x,f.y,f.z);
        V P(float x,float z,float y) => origin+x*side+z*d+Y*(y+f.crossSlope*x+f.slope*z);
        // All substantial surfaces, including the padded face, rear rails,
        // brace rods and castors, share the rendered outline with the walker.
        void Block(float x,float z,float y,float w,float depth,float h,Color32 c)
        {
            V p=P(x,z,y);
            s.view.Box(p,side,d,w,depth,h,c);
            s.wall.Box(p,side,d,w,depth,h,c);
        }
        void Bar(V a,V b,float r,Color32 c)
        {
            s.view.Tube(a,b,r,8,c);
            s.wall.Tube(a,b,r,8,c);
        }
        void Face(V a,V b,V c,V e,V outwards,Color32 colour)
        {
            s.view.Quad(a,b,c,e,colour,outwards);
            s.wall.Quad(a,b,c,e,colour,outwards);
        }
        Color32 chalk=Color(0xe9eee3,11), ferrule=Color(0x83938a,2), wheel=Color(0x293534,4);
        Color32 green=Color(0x1c7055,11), coral=Color(0xc64a39,11), fabric=Color(0x49855b,11);
        float half=f.span*.5f,front=-f.depth*.5f,rear=-front,top=f.height-.5f;
        int parts=Mathf.RoundToInt(f.span/2.5f);
        float width=f.span/parts;
        int[] leaves={0x63733c,0x627941,0x4a6231,0x74874c,0x899358,0x586534};
        for (int i=0;i<parts;i++) {
            float a=-half+i*width+.006f,b=-half+(i+1)*width-.006f,m=(a+b)*.5f;
            // Padded modules across the turf, one brush at the take-off
            // face, an open rear and a white/red trailing pole.
            Block(m,(front+.075f)*.5f,top*.5f-.004f,b-a,.075f-front,top+.012f,
                  (i&1)==0?green:Color(0x237a57,11));
            Block(m,.097f,top*.59f,b-a,.044f,top*.79f,fabric);
            foreach (float level in new[]{.065f,top-.062f}) {
                trim.view.Box(P(m,front-.005f,level),side,d,b-a,.011f,.036f,chalk);
            }
            for (int k=0;k<3;k++) {
                float x=Mathf.Lerp(a,b,(k+.5f)/3f);
                trim.view.Quad(P(x-.22f,front-.012f,.092f),P(x-.10f,front-.012f,.092f),
                    P(x+.22f,front-.012f,top-.086f),P(x+.10f,front-.012f,top-.086f),chalk,-d);
            }
            // A splayed 0.5 m brush crown follows both the pitch and cross fall.
            // Its dense core is solid. Only the fine, flexible leaf ends use LOD.
            float z0=-.20f,z1=.07f,u0=-.285f,u1=.215f;
            V p0=P(a,z0,top),p1=P(b,z0,top),p2=P(b,z1,top),p3=P(a,z1,top);
            V t0=P(a,u0,f.height),t1=P(b,u0,f.height),t2=P(b,u1,f.height),t3=P(a,u1,f.height);
            Face(p0,p1,t1,t0,-d,Color(0x485929,4));
            Face(p2,p3,t3,t2,d,Color(0x526432,4));
            Face(p3,p0,t0,t3,-side,Color(0x394e29,4));
            Face(p1,p2,t2,t1,side,Color(0x394e29,4));
            Face(t0,t1,t2,t3,Y,Color(0x657741,4));
            for (int k=0;k<48;k++) {
                float x=Mathf.Lerp(a+.025f,b-.025f,(k+(float)rng.NextDouble())/48);
                float tip=f.height+(float)rng.NextDouble()*.015f-.010f;
                float lean=(float)rng.NextDouble()*.05f-.025f;
                Color32 leaf=Color(leaves[rng.Next(leaves.Length)],4);
                foreach (int sign in new[]{-1,1}) {
                    float z=sign<0?z0:z1;
                    float u=(sign<0?u0:u1)+sign*(.006f+.031f*(float)rng.NextDouble());
                    V basePoint=P(x,z,top-.002f);
                    V end=P(x+lean,u,tip);
                    trim.view.Tri(basePoint-side*.033f,basePoint+side*.033f,end,leaf,d*sign);
                    trim.view.Tri(end-side*.026f,end+side*.026f,P(x-lean,-.035f,tip+.002f),leaf,Y);
                }
            }
            float back=rear-.058f;
            for (int k=0;k<4;k++) {
                float l=Mathf.Lerp(a,b,k*.25f),r=Mathf.Lerp(a,b,(k+1)*.25f);
                Bar(P(l,back,.414f),P(r,back,.414f),.055f,(k&1)==0?chalk:coral);
            }
            foreach (float x in new[]{a+.085f,b-.085f}) {
                Block(x,front+.027f,top*.5f,.08f,.054f,top,chalk);
                Bar(P(x,.098f,.14f),P(x,back,.4f),.032f,ferrule);
                Bar(P(x,.10f,top-.05f),P(x,back,.4f),.035f,chalk);
                if (mobile) {
                    Bar(P(x,back,.08f),P(x,back,.417f),.028f,ferrule);
                    Bar(P(x-.038f,rear-.098f,.092f),P(x+.038f,rear-.098f,.092f),.091f,wheel);
                    trim.view.Tube(P(x-.044f,rear-.098f,.092f),P(x+.044f,rear-.098f,.092f),.041f,8,ferrule);
                } else Block(x,(rear+.08f)*.5f,.041f,.118f,rear-.08f,.09f,Color(0xb4b19a,10));
            }
        }
        Flush(name,s);
        Flush(name+" | fine brush",trim,true);
    }
}

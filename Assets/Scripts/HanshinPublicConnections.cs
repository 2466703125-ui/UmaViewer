using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
using System.Linq;

// The modern JRA plan shows the public central concourse linked to raised
// pedestrian floors. The native race-facing asset's two adjacent UP ramps
// end at a glass guardrail because their rear public approach is omitted.
// Reconstruct two stair connections exactly at the two measured ledges;
// clone the surveyed guardrail, header and lobby panel triangles, and restore
// the original mesh on disabling the enhancement. Never remove a tunnel
// retaining wall or a track boundary.
internal sealed partial class HanshinArchitecture {
    MeshFilter stairSource; Mesh originalStandMesh,repairedStandMesh;
    public int PublicStairOpenings,PublicStairSteps;
    void RestoreNativeStairMesh(){if(stairSource&&originalStandMesh&&stairSource.sharedMesh==repairedStandMesh)stairSource.sharedMesh=originalStandMesh;}
    void OnEnable(){ApplyLine(false);lastDetailEye=new V(float.PositiveInfinity,0,0);if(stairSource&&repairedStandMesh&&originalStandMesh&&stairSource.sharedMesh==originalStandMesh)stairSource.sharedMesh=repairedStandMesh;}
    void OnDisable(){ApplyLine(true);RestoreNativeStairMesh();}
    bool IsPublicStairPanel(Face f){
        if(!SeamsEnabled||Mathf.Abs(f.normal.y)>.15f||f.lo.x<.525f||f.hi.x>.635f||f.lo.y<.728f||f.hi.y>.805f)return false;
        bool guard=f.Low>=2.63f&&f.Low<=2.82f&&f.High>=4.19f&&f.High<=4.35f;
        bool header=f.Low>=4.18f&&f.Low<=4.35f&&f.High>=8.22f&&f.High<=8.42f;
        bool In(V p,float lo,float hi,float n0,float n1){float u=V.Dot(p,U),n=V.Dot(p,N);return u>=lo&&u<=hi&&n>=n0&&n<=n1;}
        return (guard||header)&&(f.p.All(p=>In(p,153.53f,161.99f,242.40f,242.80f))||f.p.All(p=>In(p,177.23f,185.20f,241.76f,242.47f)));
    }
    // base04's lobby drawing is an inaccessible solid box. Match its exact
    // three paired faces in the gate, four in the returns and the two
    // wing bulkheads. Require all 18 triangles before replacing ANY on the runtime-only clone.
    bool fittedPanels;
    static int LobbyPanel(V a,V b,V c){
        if(a.y<4.20f||a.y>13.91f)return -1;
        float n=V.Dot(a,N);if(n<235||n>255.69f)return -1;
        float u=V.Dot(a,U);if(u<153.5f||u>185.2f)return -1;
        V Local(V x)=>new V(V.Dot(x,U),V.Dot(x,N),x.y);
        var p=Local(a);var q=Local(b);var r=Local(c);
        V lo=V.Min(p,V.Min(q,r)),hi=V.Max(p,V.Max(q,r));
        bool Pair(float x,float z,float y,float X,float Z,float Y)=>
            (lo-new V(x,z,y)).sqrMagnitude<.004f&&(hi-new V(X,Z,Y)).sqrMagnitude<.004f;
        if(Pair(161.29f,235.18f,11.11f,178.11f,255.27f,11.11f)||
           Pair(161.29f,235.61f,11.11f,178.11f,255.62f,11.11f))return 0;
        if(Pair(169.87f,255.27f,4.26f,178.11f,255.47f,8.32f))return 1;
        if(Pair(177.33f,242.35f,4.28f,178.11f,255.27f,8.32f))return 2;
        if(Pair(176.91f,235.57f,8.32f,177.32f,242.35f,10.51f))return 3;
        if(Pair(176.91f,235.57f,10.51f,177.32f,242.35f,13.86f))return 4;
        if(Pair(161.87f,235.89f,8.32f,162f,242.68f,10.51f))return 5;
        if(Pair(161.87f,235.89f,10.51f,162f,242.68f,13.86f))return 6;
        if(Pair(153.643f,235.725f,4.282f,153.775f,242.515f,8.322f))return 7;
        if(Pair(184.673f,235.088f,4.282f,185.096f,241.865f,8.322f))return 8;
        return -1;
    }
    void FitLobby(List<Face> faces){
        if(!Nigawa)return;
        int Identify(Face f)=>LobbyPanel(f.p[0],f.p[1],f.p[2]);
        var counts=new int[9];
        foreach(var f in faces){int k=Identify(f);if(k>=0)counts[k]++;}
        if(counts.Any(k=>k!=2)){Debug.LogWarning("[Hanshin] unexpected central panels "+string.Join("/",counts));return;}
        fittedPanels=true;
        Debug.Log("[Hanshin] fitted interior faces="+faces.RemoveAll(f=>Identify(f)>=0));
    }
    void BuildPublicConnections(MeshFilter source) {
        if(!SeamsEnabled||!source||!source.sharedMesh||!source.sharedMesh.isReadable)return;
        var native=source.sharedMesh;var verts=native.vertices;var uv=native.uv;
        var matrix=transform.worldToLocalMatrix*source.transform.localToWorldMatrix;
        var v=verts.Select(p=>matrix.MultiplyPoint3x4(p)).ToArray();
        int Which(int a,int b,int c){
            V p=v[a],q=v[b],r=v[c];V normal=V.Cross(q-p,r-p).normalized;
            if(Mathf.Abs(normal.y)>.15f||uv.Length!=verts.Length)return -1;
            float low=Mathf.Min(p.y,Mathf.Min(q.y,r.y)),high=Mathf.Max(p.y,Mathf.Max(q.y,r.y));
            bool guard=low>=2.63f&&low<=2.82f&&high>=4.19f&&high<=4.35f;
            bool header=low>=4.18f&&low<=4.35f&&high>=8.22f&&high<=8.42f;
            if(!guard&&!header)return -1;
            Vector2 lo=Vector2.Min(uv[a],Vector2.Min(uv[b],uv[c])),hi=Vector2.Max(uv[a],Vector2.Max(uv[b],uv[c]));
            if(lo.x<.525f||hi.x>.635f||lo.y<.728f||hi.y>.805f)return -1;
            bool In(V x,float l,float h,float n0,float n1){float u=V.Dot(x,U),n=V.Dot(x,N);return u>=l&&u<=h&&n>=n0&&n<=n1;}
            if(new[]{p,q,r}.All(x=>In(x,153.53f,161.99f,242.40f,242.80f)))return 0;
            if(new[]{p,q,r}.All(x=>In(x,177.23f,185.20f,241.76f,242.47f)))return 1;
            return -1;
        }
        // Work from the original coordinates, before the stair and lobby
        // cuts renumber triangles. The same clone is restored on F8.
        int horseFaces=0;
        bool GateCorner(V p){
            float u=V.Dot(p,U),n=V.Dot(p,N);
            return (Mathf.Abs(p.y+2.59723f)<.012f||Mathf.Abs(p.y-3.9547f)<.012f)&&
                ((Mathf.Abs(u-162.589f)<.012f&&Mathf.Abs(n-235.299f)<.012f)||
                 (Mathf.Abs(u-175.728f)<.012f&&Mathf.Abs(n-235.004f)<.012f));
        }
        var remaining=new List<int>[native.subMeshCount];int[] removed={0,0};
        var parts=new List<V>[2]{new List<V>(),new List<V>()};
        for(int j=0;j<native.subMeshCount;j++){
            var tri=native.GetTriangles(j);var dst=remaining[j]=new List<int>(tri.Length);
            for(int i=0;i<tri.Length;i+=3){
                int a=tri[i],b=tri[i+1],c=tri[i+2],which=Which(a,b,c);
                if(Nigawa&&GateCorner(v[a])&&GateCorner(v[b])&&GateCorner(v[c])){horseFaces++;continue;}
                if(fittedPanels&&LobbyPanel(v[a],v[b],v[c])>=0)continue;
                if(which>=0){removed[which]++;parts[which].Add(v[a]);parts[which].Add(v[b]);parts[which].Add(v[c]);}
                else{dst.Add(a);dst.Add(b);dst.Add(c);}
            }
        }
        if(Nigawa&&horseFaces!=2)throw new InvalidOperationException("Hanshin central closure "+horseFaces);
        // Exact native asset identity check. No approximate cut on another
        // venue/revision. If there is any variation, keep the stock railing.
        if(removed[0]!=4||removed[1]!=4){Debug.LogWarning($"[HanshinSeams] public stair openings skipped: expected measured guardrail and upper panel (4 faces per ledge), got {removed[0]}/{removed[1]}");return;}
        var s=new Sector();
        for(int j=0;j<2;j++){
            // Lower corner positions give the true sill edge, y and span.
            var side=parts[j].Distinct().Where(p=>p.y<2.84f).OrderBy(p=>V.Dot(p,U)).ToArray();
            if(side.Length!=2)throw new InvalidOperationException("measured stair sill not a two-point edge");
            V l=side[0],r=side[1];float width=V.Distance(l,r);
            V axis=V.ProjectOnPlane(r-l,Y).normalized,back=V.Cross(axis,Y).normalized;if(V.Dot(back,N)<0)back=-back;
            float opening=4.25f,shoulder=(width-opening)*.5f;
            if(width<7.4f||width>8.6f)throw new InvalidOperationException("unexpected native ledge width");
            V centre=(l+r)*.5f,la=centre-axis*(opening*.5f),ra=centre+axis*(opening*.5f);
            la.y=Mathf.Lerp(l.y,r.y,shoulder/width);ra.y=Mathf.Lerp(l.y,r.y,1-shoulder/width);
            // Split the old guardrail into two actual visible guard panels
            // with end posts, leaving just the matching public stair opening.
            void Guard(V a,V b){
                V p=(a+b)*.5f;float w=V.Distance(a,b);
                s.view.Box(p+Y*.73f,axis,back,w,.15f,1.46f,Color(0x73939a,5));
                s.wall.Box(p+Y*.73f,axis,back,w,.15f,1.46f,Color(0));
                s.view.Beam(a+Y*1.48f,b+Y*1.48f,.072f,.085f,Color(Steel,3));
                s.view.Beam(a,a+Y*1.50f,.09f,.09f,Color(Trim,3));
                s.view.Beam(b,b+Y*1.50f,.09f,.09f,Color(Trim,3));
            }
            Guard(l,la);Guard(ra,r);
            // Upper native glass begins at 4.28m, leaving only 1.53m
            // headroom above the raised 2.75m floor. Replace EXACTLY that
            // measured panel with a real header at 5.32m and side posts.
            // The opening is now 2.57m high, with closed glass above it.
            void UpperSide(V a,V b){
                V p=(a+b)*.5f;p.y=(4.28f+8.32f)*.5f;
                float w=V.Distance(a,b);
                s.view.Box(p,axis,back,w,.20f,4.04f,Color(0x5e7983,5));
                s.wall.Box(p,axis,back,w,.20f,4.04f,Color(0));
            }
            UpperSide(l,la);UpperSide(ra,r);
            V head=centre;head.y=(5.32f+8.32f)*.5f;
            s.view.Box(head,axis,back,opening,.22f,3.0f,Color(0x627f87,5));
            s.wall.Box(head,axis,back,opening,.22f,3.0f,Color(0));
            head.y=5.34f;s.view.Box(head,axis,back,opening+.10f,.30f,.19f,Color(0xb3bab3,7));s.wall.Box(head,axis,back,opening+.10f,.30f,.19f,Color(0));
            foreach(V frame in new[]{la,ra}){V p=frame;p.y=(2.74f+5.24f)*.5f;s.view.Box(p,axis,back,.13f,.24f,2.50f,Color(Trim,3));s.wall.Box(p,axis,back,.13f,.24f,2.50f,Color(0));}
            // Flight extends toward the rear open public floor. The lower
            // corner is on verified reconstructed plaza grade y=0, upper
            // tread exactly matches the native existing upper sill.
            float h=(la.y+ra.y)*.5f,baseY=0.00f;
            int count=Mathf.CeilToInt((h-baseY)/.18f);float run=count*.39f;
            V lowL=la+back*run,lowR=ra+back*run;lowL.y=lowR.y=baseY;
            V topL=la-back*.018f,topR=ra-back*.018f;
            // The bottom is seated on the real tiled ground; each visible
            // tread and riser has corresponding exact physical geometry.
            for(int k=0;k<count;k++){
                float f0=k/(float)count,f1=(k+1)/(float)count;
                V a=V.Lerp(lowL,topL,f0),b=V.Lerp(lowR,topR,f0),c=V.Lerp(lowR,topR,f1),d=V.Lerp(lowL,topL,f1);
                float oldA=a.y,oldB=b.y;a.y=d.y;b.y=c.y;
                WalkQuad(s,a,b,c,d,0xb3b8ae,1);
                V aa=a,bb=b;aa.y=oldA;bb.y=oldB;
                s.view.Quad(aa,bb,b,a,Color(0x919d98,7),back);
                // Only riser below the actual tread; no box enclosing the
                // entire flight's free headroom.
                // Treads are physical floor supports, as on native proven stairs.
                // The short 0.172m riser is visual concrete, NOT a full-body wall mesh.
                // The floor solver already enforces MaxStep and real tread heights.
                V ad=a,dd=d,bd=b,cd=c;
                ad.y=Mathf.Max(-.05f,oldA-.24f);bd.y=Mathf.Max(-.05f,oldB-.24f);
                dd.y=Mathf.Max(-.05f,d.y-.24f);cd.y=Mathf.Max(-.05f,c.y-.24f);
                s.view.Quad(a,d,dd,ad,Color(0x959d98,7),-axis);
                s.view.Quad(b,c,cd,bd,Color(0x959d98,7),axis);
                s.view.Quad(ad,dd,cd,bd,Color(0x929991,7),-Y);
                // Preserve a real collidable underside only where there is
                // standing headroom below; low treads use their real support
                // surfaces to avoid catching the capsule on its own nosing.
                if(Mathf.Min(ad.y,bd.y)>1.90f)s.wall.Quad(ad,dd,cd,bd,Color(0),-Y);
                s.wall.Quad(a,d,dd,ad,Color(0),-axis);s.wall.Quad(b,c,cd,bd,Color(0),axis);
                PublicStairSteps++;
            }
            // Real handrails, solid supports on each side and raised landing
            // joint. No floating structures or one-sided stair cuts.
            for(int sideSign=-1;sideSign<=1;sideSign+=2){
                V a=sideSign<0?lowL:lowR,b=sideSign<0?topL:topR;
                V inset=axis*(-sideSign*.055f);
                Rail(s,a+inset+Y*.85f,b+inset+Y*.85f,.038f,true,1.40f);
                for(int i=1;i<=3;i++){
                    V p=V.Lerp(a,b,i/4f);p+=inset;
                    float above=p.y-.26f;if(above<.10f)continue;
                    V center=p;center.y=above*.5f;
                    s.view.Box(center,axis,back,.24f,.32f,above,Color(0x8d9993,7));
                    s.wall.Box(center,axis,back,.24f,.32f,above,Color(0));
                }
            }
            PublicStairOpenings++;
        }
        if(fittedPanels){
            // Twin openings in the second-floor transverse link. Preserve
            // lower facing and returns exactly on each oblique native axis.
            void Portal(V a,V b){
                V side=(b-a).normalized,cross=V.Cross(side,Y);
                float length=V.Distance(a,b),mid=V.Dot((a+b)*.5f,N);
                float d=(240.10f-mid)/V.Dot(side,N)+length*.5f;
                float left=d-1.36f,right=d+1.36f;
                void Panel(float l,float r,float bottom,float top,float width,int paint,int kind){
                    V centre=a+side*((l+r)*.5f)+Y*((bottom+top)*.5f);
                    s.view.Box(centre,side,cross,r-l,width,top-bottom,Color(paint,kind));
                    s.wall.Box(centre,side,cross,r-l,width,top-bottom,Color(0));
                }
                Panel(0,length,4.282f,5.55f,.16f,0x5a737c,5);
                Panel(0,left,5.55f,8.322f,.168f,0xd2c4ad,7);
                Panel(right,length,5.55f,8.322f,.168f,0xd2c4ad,7);
                Panel(left,right,8.082f,8.322f,.25f,0x255057,3);
                Panel(left,left+.106f,5.55f,8.082f,.249f,0xad8150,10);
                Panel(right-.106f,right,5.55f,8.082f,.249f,0xad8150,10);
                Panel(left+.106f,right-.106f,8.046f,8.082f,.188f,0xffe8c3,9);
            }
            Portal(Coord(153.775f,235.725f,0),Coord(153.643f,242.515f,0));
            Portal(Coord(184.673f,235.088f,0),Coord(185.096f,241.865f,0));
        }
        // Commit native clone after successful construction so an exception
        // cannot leave a partially opened guardrail, and restore on F8.
        originalStandMesh=native;stairSource=source;repairedStandMesh=Own(Instantiate(native));
        repairedStandMesh.name=native.name+" Hanshin public stair guardrail openings";
        for(int j=0;j<remaining.Length;j++)repairedStandMesh.SetTriangles(remaining[j],j,false);
        source.sharedMesh=repairedStandMesh;
        Flush("Hanshin central public stairs and real guardrail openings",s);
        Debug.Log($"[HanshinSeams] opened {PublicStairOpenings} native public guardrail spans / {PublicStairSteps} physical stairs, original mesh restored on F8");
    }
}

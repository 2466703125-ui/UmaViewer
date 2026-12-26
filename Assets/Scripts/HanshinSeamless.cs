using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

// Building reconstruction uses the native terrain's real footprint and
// exposed upper bands. This is a measured seam repair, not a global plane,
// a double-sided material hack, or a new invisible whole-building collider.
internal sealed partial class HanshinArchitecture {
    static bool SeamsEnabled=>!Environment.GetCommandLineArgs().Contains("-hanshin-seams-baseline");
    readonly Sector seamFoundations=new Sector();
    public int SeamGroundPatches,SeamGroundTriangles,SeamRetainingFaces,SeamSlabs,SeamTerraceBases,SeamRoofSpans,SeamBoundarySpans;
    public float SeamGroundArea;
    [Serializable] sealed class GroundRepair {
        public int surfaces,patches;
        public float area,overlap;
        public float[] top,edge;
        public int[] sideFlags;
    }
    V RepairVertex(float[] data,int j)=>Coord(data[j],data[j+2],data[j+1]);
    void CloseConcourseGround(){
        var data=Resources.Load<TextAsset>("HanshinConcourseRepair");
        var map=data?JsonUtility.FromJson<GroundRepair>(data.text):null;
        if(map==null||map.patches<2||map.patches>100||map.top==null||map.top.Length%9!=0||
           map.edge==null||map.edge.Length%12!=0||map.sideFlags.Length!=map.edge.Length/12||map.area<1000||map.area>7500)
            throw new InvalidOperationException("Missing/invalid surveyed concourse gap map");
        var s=new Sector();
        for(int j=0;j<map.top.Length;j+=9){
            V a=RepairVertex(map.top,j),b=RepairVertex(map.top,j+3),c=RepairVertex(map.top,j+6);
            s.view.Tri(a,b,c,Color(0xb0a99c,1),Y);s.floor.Tri(a,b,c,Color(0),Y);
            // Physical slab underside, still bounded by the exact missing patch.
            s.view.Tri(a-Y*.32f,c-Y*.32f,b-Y*.32f,Color(0x74766e,7),-Y);
        }
        for(int j=0,k=0;j<map.edge.Length;j+=12,k++){
            V a=RepairVertex(map.edge,j),b=RepairVertex(map.edge,j+3),c=RepairVertex(map.edge,j+6),d=RepairVertex(map.edge,j+9);
            // The four deep apron returns across the gate used to abut
            // the closed leaves. They now end within the solid side pockets.
            if(Nigawa&&a.y< -2.58f&&b.y< -2.58f&&
               V.Dot(a,U)>166.5f&&V.Dot(b,U)<171.8f&&
               Mathf.Abs(V.Dot(a,N)-235.29f)<.08f&&Mathf.Abs(V.Dot(b,N)-235.29f)<.08f)continue;
            V normal=V.Cross(b-a,Y).normalized;int side=map.sideFlags[k];
            // A boundary normal points towards the lower adjacent surface,
            // and there is concrete behind it, down to the supported apron.
            if(side<0)normal=-normal;
            s.view.Quad(a,b,c,d,Color(0x96958b,7),normal);
            if(side!=0){s.wall.Quad(a,b,c,d,Color(0),normal);SeamRetainingFaces++;}
        }
        SeamGroundPatches=map.patches;SeamGroundTriangles=map.top.Length/9;SeamGroundArea=map.area;
        Flush("Hanshin surveyed missing concourse floor and retaining faces",s);
        Debug.Log($"[HanshinSeams] exact native terrain projected faces={map.surfaces}, missing patches={map.patches} area={map.area:F2}m2 seam overlap below grade={map.overlap:F2}m2 retaining faces={SeamRetainingFaces}");
    }
    // A true closed thin slab: unlike a quad with backface culling disabled,
    // it has a lower skin, thickness, cap faces and actual physical underside.
    void Slab(Sector s,V a,V b,V c,V d,float depth,int rgb,bool floor,bool sides=true,int mode=1){
        V drop=Y*depth,aa=a-drop,bb=b-drop,cc=c-drop,dd=d-drop;
        s.view.Quad(a,b,c,d,Color(rgb,mode),Y);
        if(floor)s.floor.Quad(a,b,c,d,Color(0),Y);
        s.view.Quad(aa,dd,cc,bb,Color(0x92968e,7),-Y);
        s.wall.Quad(aa,dd,cc,bb,Color(0),-Y);
        if(sides){
            V centre=(a+b+c+d)*.25f;
            void Edge(V p,V q){V n=V.ProjectOnPlane((p+q)*.5f-centre,Y).normalized;if(n.sqrMagnitude<.9f)return;
                s.view.Quad(p,q,q-drop,p-drop,Color(0x9ba095,7),n);s.wall.Quad(p,q,q-drop,p-drop,Color(0),n);}
            Edge(a,b);Edge(b,c);Edge(c,d);Edge(d,a);
        }
        SeamSlabs++;
    }
    // Close the original modeled seating and newly built stairs below their
    // actual tread surfaces. Adjacent aisles are never filled by a row-wide
    // collision box above the floor. All side panels sit below exact tread y.
    void CloseTerrace(Patch patch,int rows,bool seats){
        if(!SeamsEnabled)return;
        var s=seamFoundations;
        V across=V.ProjectOnPlane(patch.b-patch.a,Y).normalized;
        V back=V.ProjectOnPlane(patch.d-patch.a,Y).normalized;
        if(across.sqrMagnitude<.9f||back.sqrMagnitude<.9f)return;
        for(int row=0;row<rows;row++){
            float t0=(float)row/rows,t1=(float)(row+1)/rows;
            V a=patch.Point(0,t0),b=patch.Point(1,t0),c=patch.Point(1,t1),d=patch.Point(0,t1);
            float oldA=a.y,oldB=b.y;a.y=d.y+.012f;b.y=c.y+.012f;c.y+=.012f;d.y+=.012f;
            V aa=a,bb=b,cc=c,dd=d;
            if(seats){aa.y=bb.y=cc.y=dd.y=-.075f;}
            else{aa.y=oldA-.21f;bb.y=oldB-.21f;cc.y=c.y-.23f;dd.y=d.y-.23f;}
            // Current front riser already has a thin visual skin; the
            // following foundation closes its otherwise open bottom.
            void Side(V p,V q,V qq,V pp,V n){
                s.view.Quad(p,q,qq,pp,Color(0x9da29c,7),n);
                s.wall.Quad(p,q,qq,pp,Color(0),n);
            }
            Side(a,d,dd,aa,-across);Side(b,c,cc,bb,across);
            if(row==0)Side(a,b,bb,aa,-back);
            if(row==rows-1)Side(d,c,cc,dd,back);
            s.view.Quad(aa,dd,cc,bb,Color(0x8d9289,7),-Y);
            if(!seats)s.wall.Quad(aa,dd,cc,bb,Color(0),-Y);
        }
        // The three narrow stairs are low decks/stringers. Support their
        // higher end rather than allowing a floating slab; keep most of the
        // underneath lateral passage open.
        if(!seats && patch.Rise>.5f){
            for(int j=1;j<=2;j++)for(int side=0;side<=1;side++){
                V p=patch.Point(side==0?.091f:.909f,j/3f);
                if(p.y<.6f)continue;
                V foot=p;foot.y=-.05f;
                V top=p-Y*.22f;
                if(top.y>foot.y+.15f){
                    V center=(foot+top)*.5f;
                    s.view.Box(center,across,back,.21f,.24f,top.y-foot.y,Color(0x8b9491,7));
                    s.wall.Box(center,across,back,.21f,.24f,top.y-foot.y,Color(0));
                }
            }
        }
        SeamTerraceBases++;
    }
    // Existing original roofs, balconies and the central elevated concourse
    // are one-sided upward surfaces in the race-facing asset. Add real
    // underside + welded perimeter fascia only on those structural patches.
    void CloseNativeSlabs(List<Face> faces){
        var s=new Sector();
        bool Central(Face f)=>V.Dot(f.Centre,U)>152&&V.Dot(f.Centre,U)<186&&V.Dot(f.Centre,N)>235&&V.Dot(f.Centre,N)<256&&f.Low>2.58f&&f.High<2.9f;
        bool Upper(Face f)=>V.Dot(f.Centre,U)>10&&V.Dot(f.Centre,U)<357&&V.Dot(f.Centre,N)>213&&V.Dot(f.Centre,N)<259&&f.Low>4.0f&&f.High<36.8f;
        var fs=faces.Where(f=>f.normal.y>.81f&&f.area>.09f&&(Central(f)||Upper(f))&&f.High-f.Low<1.18f).ToArray();
        var edges=new Dictionary<string,(V a,V b,int count,float depth)>();
        foreach(var f in fs){
            float depth=f.High>28.5f?.20f:f.High>4?.24f:.25f;
            V a=f.p[0],b=f.p[1],c=f.p[2],drop=Y*depth;
            s.view.Tri(a-drop,c-drop,b-drop,Color(0x828985,7),-Y);
            s.wall.Tri(a-drop,c-drop,b-drop,Color(0),-Y);
            for(int k=0;k<3;k++){
                V p=f.p[k],q=f.p[(k+1)%3];var kp=PointKey(p);var kq=PointKey(q);
                string key=string.CompareOrdinal(kp,kq)<0?kp+"|"+kq:kq+"|"+kp;
                if(edges.TryGetValue(key,out var old))edges[key]=(old.a,old.b,old.count+1,old.depth);
                else edges[key]=(p,q,1,depth);
            }
        }
        foreach(var e in edges.Values)if(e.count==1 && V.Distance(e.a,e.b)>.015f){
            V n=V.Cross(e.b-e.a,Y).normalized; // convention: original triangle faces up
            V a=e.a,b=e.b,drop=Y*e.depth;
            // V.Cross(edge,Y) points away from an upward-wound original triangle.
            s.view.Quad(a,b,b-drop,a-drop,Color(0x9b9e97,7),n);
            s.wall.Quad(a,b,b-drop,a-drop,Color(0),n);
        }
        SeamSlabs+=fs.Length;
        Flush("Hanshin original balcony and concourse undersides",s);
    }
    // The two service gates stay closed. The central horseway runs below
    // the vestibule. Preserve the rear panel on the pedestrian floor.
    void CloseTunnelBacks(){
        var s=new Sector();
        void Back(float ua,float na,float ub,float nb,float low,float high){
            V a=Coord(ua,na,low),b=Coord(ub,nb,low),x=V.ProjectOnPlane(b-a,Y).normalized;
            V n=V.Cross(x,Y).normalized;if(V.Dot(n,N)<0)n=-n;
            float w=V.Distance(a,b);V centre=(a+b)*.5f+Y*((high-low)*.5f)+n*.12f;
            s.view.Box(centre,x,n,w,.24f,high-low,Color(0x98a29f,7));
            s.wall.Box(centre,x,n,w,.24f,high-low,Color(0));
            var top=(a+b)*.5f+Y*(high-low+.045f)+n*.12f;
            s.view.Box(top,x,n,w+.04f,.29f,.09f,Color(0xc2c4b9,7));
            // Visible access/service panel on reconstructed BACK of tunnel,
            // only decorative detail; no virtual doorway hiding an air wall.
            V p=(a+b)*.5f+n*.25f;p.y=.99f;
            for(int k=-1;k<=1;k+=2){
                s.view.Box(p+x*(k*.72f),x,n,1.39f,.09f,2.08f,Color(0x586c72,3));
                s.view.Box(p+x*(k*.10f)-Y*.02f+n*.066f,x,n,.045f,.08f,.31f,Color(Steel,3));
            }
            s.view.Box(p+Y*1.10f+n*.055f,x,n,2.96f,.10f,.12f,Color(0xa0aba4,3));
        }
        Back(146.71f,234.99f,153.07f,235.12f,-2.60f,4.19f);
        Back(162.59f,235.30f,175.73f,235.00f,Nigawa?-.17f:-2.60f,3.95f);
        Back(185.91f,234.40f,192.14f,234.00f,-2.60f,3.94f);
        Flush("Hanshin lower tunnel rear service walls - actual geometry",s);
    }
    struct EdgePoint{internal float u,n,y;internal EdgePoint(float u,float n,float y){this.u=u;this.n=n;this.y=y;}}
    static EdgePoint EP(V p)=>new EdgePoint(V.Dot(p,U),V.Dot(p,N),p.y);
    static bool CrossU(EdgePoint a,EdgePoint b,float u,out EdgePoint point){
        point=default;
        if(u<Mathf.Min(a.u,b.u)-.002f||u>Mathf.Max(a.u,b.u)+.002f)return false;
        float t=Mathf.Abs(b.u-a.u)>.00001f?Mathf.Clamp01((u-a.u)/(b.u-a.u)):0;
        point=new EdgePoint(u,Mathf.Lerp(a.n,b.n,t),Mathf.Lerp(a.y,b.y,t));return true;
    }
    // Complete the deep upper building behind its authentic front gallery.
    // For each storey, every join is sampled from actual native triangles.
    // Do not place a new slab through the native central atrium/doorways.
    void CompleteBuildingFloors(List<Face> faces){
        var s=new Sector();const float rear=258.10f;
        foreach(float y in new[]{8.65f,14.16f,19.70f,25.20f,28.05f}){
            var candidates=faces.Where(f=>f.normal.y>.8f&&f.area>.45f&&f.High-f.Low<1.25f&&Mathf.Abs(f.Centre.y-y)<.56f&&
                V.Dot(f.Centre,N)>213&&V.Dot(f.Centre,N)<260).ToArray();
            if(candidates.Length==0)continue;
            EdgePoint? Get(float u){
                EdgePoint? best=null;
                foreach(var f in candidates)for(int j=0;j<3;j++)if(CrossU(EP(f.p[j]),EP(f.p[(j+1)%3]),u,out var p)){
                    if(p.n<213||p.n>rear-.20f||p.y<y-1.1f||p.y>y+1.1f)continue;
                    if(!best.HasValue||p.n>best.Value.n)best=p;
                }
                return best;
            }
            // Continuous independent sections. Side caps are only at exposed
            // ends; shared cross-sections meet exactly. Entire new floor is
            // inside the original/new visible building shell.
            for(float u=12.05f;u<326.65f;u+=5.0f){
                float v=Mathf.Min(u+5,326.65f);
                EdgePoint? aa=Get(u),bb=Get(v);if(!aa.HasValue||!bb.HasValue)continue;
                EdgePoint a=aa.Value,b=bb.Value;
                // At the measured 8.32 m lobby the sloping upper rows end at
                // 9.27 m. Two former 5 m omissions occurred at this switch.
                // Return the rear edges to lobby elevation on a graded apron.
                if(Nigawa && y<9 && u>207&&u<267&&Mathf.Abs(a.n-b.n)<6){
                    float RearY(EdgePoint e)=>Mathf.Lerp(8.308f,e.y-.012f,Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Abs(e.u-237.05f)-20)/10)));
                    V start=Coord(a.u,a.n-.025f,a.y-.012f),end=Coord(b.u,b.n-.025f,b.y-.012f);
                    V m0=Coord(a.u,238.5f,RearY(a)),m1=Coord(b.u,238.5f,RearY(b));
                    Slab(s,start,end,m1,m0,.25f,0xb8b9ae,true,false);
                    Slab(s,m0,m1,Coord(b.u,rear,m1.y),Coord(a.u,rear,m0.y),.25f,0xb8b9ae,true,false);
                    continue;
                }
                if(Mathf.Abs(a.y-b.y)>.87f||Mathf.Abs(a.n-b.n)>11)continue;
                V p=Coord(a.u,a.n-.025f,a.y-.012f),q=Coord(b.u,b.n-.025f,b.y-.012f);
                V r=Coord(b.u,rear,b.y-.012f),t=Coord(a.u,rear,a.y-.012f);
                // Stair cores occupy a full five-metre structural bay.
                // Leave both apron strips and expose the cut fascia.
                bool inner=y>13&&(Mathf.Abs(u-122.05f)<.08f||Mathf.Abs(u-232.05f)<.08f);
                bool wing=Mathf.Abs(u-42.05f)<.08f||Mathf.Abs(u-292.05f)<.08f;
                if(Nigawa&&y<26&&(inner||wing)){
                    V j0=Coord(u,244,p.y),j1=Coord(v,244,q.y),k0=Coord(u,253,p.y),k1=Coord(v,253,q.y);
                    Slab(s,p,q,j1,j0,.25f,0xb8b9ae,true,false);
                    Slab(s,k0,k1,r,t,.25f,0xb8b9ae,true,false);
                    foreach(var pair in new[]{(j0,j1),(j1,k1),(k1,k0),(k0,j0)}){
                        var n=V.Cross(Y,pair.Item2-pair.Item1).normalized;
                        s.view.Quad(pair.Item1,pair.Item2,pair.Item2-Y*.25f,pair.Item1-Y*.25f,Color(0x827f72,7),n);
                        s.wall.Quad(pair.Item1,pair.Item2,pair.Item2-Y*.25f,pair.Item1-Y*.25f,Color(0),n);
                    }
                }else Slab(s,p,q,r,t,.25f,0xb8b9ae,true,false);
                // The rear wall/spandrel joins the slab rear edge. End at
                // genuine discontinuities with a visible concrete fascia,
                // not an invisible collision slab across atrium openings.
                if(!Get(u-5).HasValue){
                    s.view.Quad(p,t,t-Y*.25f,p-Y*.25f,Color(0x9da49e,7),-U);
                    s.wall.Quad(p,t,t-Y*.25f,p-Y*.25f,Color(0),-U);
                }
                if(!Get(v+5).HasValue){
                    s.view.Quad(q,r,r-Y*.25f,q-Y*.25f,Color(0x9da49e,7),U);
                    s.wall.Quad(q,r,r-Y*.25f,q-Y*.25f,Color(0),U);
                }
            }
        }
        // End walls close the deep building side gaps but leave the ground
        // passage in both ends physically open. They are visible structural
        // walls above a 4.5m concourse, anchored to the existing rear shell.
        foreach(var side in new[]{-1,1}){
            float u=side<0?12.04f:326.66f;float front=side<0?242.0f:248.1f;
            // Native end already contains its facade; fill ONLY the rear-side
            // strip past that facade, not the original race-side galleries.
            Box(s,Coord(u,(front+258.08f)*.5f,18.86f),.32f,258.08f-front,28.6f,0xb0b3a9,7);
            for(int f=0;f<5;f++)Box(s,Coord(u+side*.19f,(front+258.08f)*.5f,6.0f+f*5.45f),.11f,258.05f-front,.17f,0x88938d,3,false);
        }
        // Fill roof between actual upper fascia y=33.34 and reconstructed
        // rear lip. The front edge uses native roof/top-spandrel vertices,
        // NOT an invented uniform rectangular roof across the venue.
        var roofEdges=new List<(EdgePoint a,EdgePoint b)>();
        foreach(var f in faces)for(int k=0;k<3;k++){
            var a=EP(f.p[k]);var b=EP(f.p[(k+1)%3]);
            if(Mathf.Abs(a.y-33.34f)<.09f&&Mathf.Abs(b.y-33.34f)<.09f&&
                a.n>216&&a.n<258&&b.n>216&&b.n<258&&Mathf.Abs(a.u-b.u)>.15f)roofEdges.Add((a,b));
        }
        EdgePoint? Roof(float u){
            EdgePoint? best=null;
            foreach(var e in roofEdges)if(CrossU(e.a,e.b,u,out var p)&&(!best.HasValue||p.n>best.Value.n))best=p;
            return best;
        }
        for(float u=12.05f;u<326.65f;u+=4.8f){
            float v=Mathf.Min(u+4.8f,326.65f);EdgePoint? aa=Roof(u),bb=Roof(v);
            if(!aa.HasValue||!bb.HasValue){
                // The far ends have taller native towers, not continuous
                // 33.34m vertices. The measured tower rear edges anchor the
                // short transition to the adjacent actual roof segment.
                if(u<30){if(!aa.HasValue)aa=new EdgePoint(u,252f,33.34f);if(!bb.HasValue)bb=new EdgePoint(v,252f,33.34f);}
                else if(v>317){if(!aa.HasValue)aa=new EdgePoint(u,249.6f,33.34f);if(!bb.HasValue)bb=new EdgePoint(v,249.6f,33.34f);}
                else continue;
            }
            var a=aa.Value;var b=bb.Value;
            if(a.n>rear-.10f||b.n>rear-.10f)continue;
            V p=Coord(a.u,a.n-.035f,33.34f),q=Coord(b.u,b.n-.035f,33.34f),r=Coord(b.u,rear,33.36f),t=Coord(a.u,rear,33.36f);
            Slab(s,p,q,r,t,.24f,0x89908c,false,false);
            // Standing-seam metal roof strips, not fake open roof panels.
            s.view.Beam(p+Y*.017f,t+Y*.017f,.038f,.025f,Color(0x78827e,3));
            SeamRoofSpans++;
        }
        Flush("Hanshin connected upper floors end wings and closed roof",s);
    }
    // Closed lower wing follows the original lower eastern end x<=346,
    // height ~12.53m (unlike the original uniform high rear approximation).
    void LowerEastWing(){
        var s=new Sector();const float u0=326.7f,u1=346,rear=258.4f,front=248.7f;
        float u=(u0+u1)*.5f,w=u1-u0;
        Box(s,Coord(u,rear-.15f,2.37f),w,.38f,4.74f,0xaeb3ad,7);
        // A visible service entry; the absent service interior is not a
        // fictitious walk-through access route beyond the model.
        for(int k=-1;k<=1;k+=2){
            Box(s,Coord(u+k*.75f,rear+.09f,1.33f),1.46f,.12f,2.66f,0x536a71,5,false);
            Box(s,Coord(u+k*.10f,rear+.17f,1.10f),.05f,.10f,.31f,0xc0c9c1,3,false);
        }
        Box(s,Coord(u,rear-.10f,4.91f),w,.42f,.34f,0xb6bbb1,7);
        for(int f=0;f<2;f++){
            float y=5.07f+3.52f*f;
            Box(s,Coord(u,rear-.25f,y+1.58f),w,.36f,3.13f,0x627982,5);
            Box(s,Coord(u,rear-.02f,y+3.36f),w,.48f,.37f,0xb5bab2,7);
            for(int k=0;k<=12;k++)Box(s,Coord(u0+(w*k/12),rear+.025f,y+1.58f),.075f,.12f,3.13f,0x84928e,3,false);
        }
        Box(s,Coord(u1,(front+rear)*.5f,7.92f),.32f,rear-front,9.2f,0xb0b5ad,7);
        V a=Coord(u0,front,12.53f),b=Coord(u1,front,12.53f),c=Coord(u1,rear+.20f,12.53f),d=Coord(u0,rear+.20f,12.53f);
        Slab(s,a,b,c,d,.25f,0x8c9792,false);
        Flush("Hanshin matched low eastern rear wing",s);
    }
    // The back of the previous reconstruction had an artificial razor-flat
    // terrace edge. Extend only narrow planted surrounds behind the genuine
    // public plaza, with a visibly solid perimeter and tapered soil. The
    // two native side approaches remain open.
    void CloseRearBoundary(){
        var s=new Sector();
        void Fence(V a,V b){
            // A physically visible steel perimeter fence above a concrete
            // curb, with real thin mesh/rails; no large hidden collision box.
            V x=V.ProjectOnPlane(b-a,Y).normalized;
            float len=V.Distance(a,b);if(len<.05f)return;
            V n=V.Cross(x,Y).normalized;V mid=(a+b)*.5f;
            s.view.Box(mid+Y*.15f,x,n,len,.24f,.30f,Color(0xa0a69a,7));
            s.wall.Box(mid+Y*.15f,x,n,len,.24f,.30f,Color(0));
            V lo=a+Y*.37f,hi=a+Y*1.70f,q=b+Y*.37f,t=b+Y*1.70f;
            s.view.Beam(lo,q,.046f,.051f,Color(0x6b7d73,3));s.view.Beam(hi,t,.056f,.060f,Color(0x73857a,3));
            int posts=Mathf.CeilToInt(len/2.0f);
            for(int i=0;i<=posts;i++){V p=V.Lerp(a,b,i/(float)posts);
                s.view.Box(p+Y*.90f,x,n,.076f,.10f,1.61f,Color(0x647a6d,3));}
            // The actual fence screen is visible as fine vertical steel bars.
            // The collision corresponds exactly to the thin visible screen
            // envelope. It is safely traversable ONLY through real openings.
            int bars=Mathf.CeilToInt(len/.16f);
            for(int i=0;i<bars;i++){
                V p=V.Lerp(a,b,(i+.5f)/bars);
                s.view.Beam(p+Y*.39f,p+Y*1.68f,.019f,.020f,Color(0x7f9184,3));
            }
            s.wall.Box(mid+Y*1.025f,x,n,len,.053f,1.35f,Color(0));
            SeamBoundarySpans++;
        }
        // Rear north verge continuous from the actual added paving, then a
        // natural tapered bank beyond the visible property boundary.
        const float rear=353f;
        for(float u=-2;u<360;u+=12f){
            float v=Mathf.Min(360,u+12);
            V a=Coord(u,rear,.012f),b=Coord(v,rear,.012f),c=Coord(v,rear+6f,.08f),d=Coord(u,rear+6f,.08f);
            Slab(s,a,b,c,d,.50f,0x6f8259,true,false);
            // Outside boundary the planted grade gradually falls to earth;
            // this is not meant as new public road or walkable world.
            Slab(s,d,c,Coord(v,rear+14f,-1.65f),Coord(u,rear+14f,-1.65f),.46f,0x71835e,false,false);
            Fence(Coord(u,rear-1.0f,.012f),Coord(v,rear-1.0f,.012f));
        }
        // The native ground survey gives left open approach through n~290
        // and east approach through n~260. Start boundary AFTER those rather
        // than walling off the actual existing side routes.
        foreach(int side in new[]{-1,1}){
            float x=side<0?-2:360,start=side<0?299:265;
            for(float n=start;n<352;n+=9f){
                float end=Mathf.Min(352,n+9);
                V a=Coord(x,n,0),b=Coord(x,end,0),c=Coord(x+side*6f,end,-.18f),d=Coord(x+side*6f,n,-.18f);
                Slab(s,a,b,c,d,.50f,0x71855c,false,false);
                Slab(s,d,c,Coord(x+side*12f,end,-1.8f),Coord(x+side*12f,n,-1.8f),.45f,0x738663,false,false);
                Fence(Coord(x-side*.96f,n,0),Coord(x-side*.96f,end,0));
            }
        }
        Flush("Hanshin landscaped visible rear limits",s);
    }
    void CloseSeams(List<Face> faces){
        if(!SeamsEnabled)return;
        CloseConcourseGround();CloseNativeSlabs(faces);CloseTunnelBacks();
        Flush("Hanshin solid original seat and stair foundations",seamFoundations);
        CompleteBuildingFloors(faces);LowerEastWing();CloseRearBoundary();SupportNativeJambs(faces);InnerStructuralFrames();GroundTransition(faces);CloseNativeGlazingBack(faces);SupportNativeWestCanopy(faces);
        Debug.Log($"[HanshinSeams] repaired floor area={SeamGroundArea:F1}m2 slabs={SeamSlabs} foundations={SeamTerraceBases} roofSpans={SeamRoofSpans} boundarySpans={SeamBoundarySpans}");
    }
}

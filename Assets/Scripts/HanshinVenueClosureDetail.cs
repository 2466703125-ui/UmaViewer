using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class HanshinArchitecture {
    public int NativeJambs,InteriorSupports,BoundaryTrees;
    // Native blue door-case side faces were actually surveyed at eight
    // locations. They have no back or base in the race-facing asset.
    // Give only this measured UV strip a real slim column/foundation.
    void SupportNativeJambs(List<Face> faces){
        var chosen=faces.Where(f=>Mathf.Abs(f.normal.y)<.16f&&f.Low>1.6f&&f.High<7.2f&&f.area>.25f&&
            f.lo.x>.818f&&f.hi.x<.851f&&f.lo.y>.591f&&f.hi.y<.601f&&
            V.Dot(f.Centre,U)>12&&V.Dot(f.Centre,U)<326&&V.Dot(f.Centre,N)>211&&V.Dot(f.Centre,N)<239).ToArray();
        var groups=chosen.GroupBy(f=>Mathf.RoundToInt(V.Dot(f.Centre,U)*3));
        var s=new Sector();
        foreach(var group in groups){
            var ps=group.SelectMany(f=>f.p).ToArray();if(ps.Length<6)continue;
            float a=ps.Min(p=>V.Dot(p,N)),b=ps.Max(p=>V.Dot(p,N));
            float u=ps.Average(p=>V.Dot(p,U)),low=ps.Min(p=>p.y),high=ps.Max(p=>p.y);
            if(b-a<.30f||b-a>1.15f||high-low<1.7f||high-low>5.5f)continue;
            // Match the existing jamb narrow shape, and extend it only down
            // to the repaired grade. Do not infill the original 9.7m doorway.
            Box(s,Coord(u,(a+b)*.5f,(low-.045f)*.5f),.27f,b-a+.035f,low+.045f,0x969e97,7);
            Box(s,Coord(u,(a+b)*.5f,(low+high)*.5f),.22f,b-a+.025f,high-low,0x35576e,3);
            Box(s,Coord(u,(a+b)*.5f,.12f),.39f,b-a+.13f,.25f,0xa2aaa0,7);
            NativeJambs++;
        }
        Flush("Hanshin actual jamb base and structural thickness",s);
    }
    void InnerStructuralFrames(){
        var s=new Sector();
        const float rear=258.0f,lo=12.0f,hi=326.7f;
        // 24-column explicit grid already used for the rear exterior. These
        // supports sit INSIDE the new deep building, off the real central
        // passage and both new public stair routes.
        float bay=(hi-lo)/24f;
        for(int i=1;i<24;i++){
            float u=lo+i*bay;
            if(u>144&&u<195)continue;
            // Transfer columns under the rear spine clear the return
            // landings and the seat blocks. Trim beams to their new bearing.
            bool fitted=Nigawa;
            float n=fitted?255.98f:247.6f;
            Box(s,Coord(u,n,16.50f),.61f,.65f,33.0f,0xb4b7ae,7);
            Box(s,Coord(u,n,.14f),.81f,.85f,.27f,0x9da69d,7);
            InteriorSupports++;
            foreach(float y in new[]{8.18f,13.77f,19.30f,24.8f,27.75f,33.08f}){
                // The old 27.75 m intermediate beam was only 1.60 m above
                // the 6F gallery. Transfer it above the occupied height.
                float head=fitted&&y==27.75f?30.43f:y;
                Box(s,Coord(u,(n+rear)*.5f,head-.13f),.35f,rear-n,.35f,0x919992,7);
                // Real visible lighting housings and two recessed strips,
                // not independently blazing magical lights. The shader
                // follows the existing day/night environment balance.
                for(int k=0;k<2;k++){
                    V p=Coord(u-bay*.39f+k*bay*.68f,fitted?256.76f:247.0f,head-.37f);
                    if(fitted){
                        V a=Coord(u,256.76f,head-.31f);
                        s.view.Beam(a,p,.124f,.122f,Color(0x666a67,3));
                    }
                    s.view.Box(p,U,N,1.20f,.26f,.095f,Color(0xc6c8b7,3));
                    s.view.Box(p-Y*.052f,U,N,1.04f,.18f,.025f,Color(0xe2e2d4,9));
                }
            }
        }
        // The ground floor central service wall is below its native actual
        // raised concourse. Ceiling has visible structural load path and
        // luminaires; two side openings and the stairs remain clear.
        foreach(float u in new[]{160.6f,177.6f}){
            for(int k=0;k<3;k++){
                V p=Coord(u,245.5f+k*3.30f,2.40f);
                s.view.Box(p,U,N,.63f,.21f,.063f,Color(0xbfc5b9,3));
                s.view.Box(p-Y*.038f,U,N,.53f,.16f,.015f,Color(0xe0e2d2,9));
            }
        }
        Flush("Hanshin inner structural columns beams and luminaires",s);
    }
    // Smooth, genuinely closed outward tree crowns; each crown consists of
    // multiple smaller volumes and distinct branches, not one sprite or
    // flat landscape screen. Added landscaping is OUTSIDE the actual fence.
    void Crown(Batch b,V center,V radius,int seed,int rgb){
        const int rings=7,sides=12;int start=b.p.Count;
        float phase=(seed*1.3784f)%6.283f;
        for(int j=0;j<=rings;j++)for(int i=0;i<sides;i++){
            float lat=(j/(float)rings-.5f)*Mathf.PI,a=i*Mathf.PI*2/sides+phase;
            V n=new V(Mathf.Cos(lat)*Mathf.Cos(a),Mathf.Sin(lat),Mathf.Cos(lat)*Mathf.Sin(a));
            float scale=1+.065f*Mathf.Sin(i*1.7f+j*2.35f+phase);
            V point=center+V.Scale(n,radius)*scale;
            V normal=new V(n.x/Mathf.Max(.1f,radius.x),n.y/Mathf.Max(.1f,radius.y),n.z/Mathf.Max(.1f,radius.z)).normalized;
            b.p.Add(point);b.norm.Add(normal);
            var col=Color(rgb,4);float shade=.91f+.09f*n.y+.06f*Mathf.Sin(i*1.6f+j+phase);
            col.r=(byte)Mathf.Clamp(col.r*shade,0,255);col.g=(byte)Mathf.Clamp(col.g*shade,0,255);col.b=(byte)Mathf.Clamp(col.b*shade,0,255);b.color.Add(col);
        }
        void Tri(int a,int c,int d){
            V normal=V.Cross(b.p[c]-b.p[a],b.p[d]-b.p[a]);if(normal.sqrMagnitude<1e-8f)return;
            if(V.Dot(normal,b.norm[a]+b.norm[c]+b.norm[d])<0)(c,d)=(d,c);
            b.ix.AddRange(new[]{a,c,d});
        }
        for(int j=0;j<rings;j++)for(int i=0;i<sides;i++){
            int a=start+j*sides+i,c=start+j*sides+(i+1)%sides,d=a+sides,e=c+sides;
            Tri(a,c,d);Tri(c,e,d);
        }
    }
    void GroundTransition(List<Face> faces){
        var s=new Sector();
        // Query the real native distant terrain wherever an upward mesh
        // actually exists. The added marginal landscape ends on that terrain
        // rather than extending a flat plane across the entire environment.
        var distant=new List<Face>();
        foreach(var f in venue.GetComponentsInChildren<MeshFilter>())if(f&&f.sharedMesh&&f.sharedMesh.isReadable&&
           (f.name=="base04_far"||f.name=="base01_far"||f.name=="base_lm00"||f.name=="base_lm01")){
            distant.AddRange(Faces(f).Where(x=>x.normal.y>.35f&&x.area>1&&x.Low<9&&V.Dot(x.Centre,N)>322));
        }
        bool FarGround(float u,float n,out float h){
            V target=Coord(u,n);h=-20;bool found=false;
            foreach(var f in distant){
                V a=f.p[0],b=f.p[1],c=f.p[2],d=target-a;float ax=V.Dot(b-a,U),az=V.Dot(b-a,N),bx=V.Dot(c-a,U),bz=V.Dot(c-a,N);
                float det=ax*bz-az*bx;if(Mathf.Abs(det)<.001f)continue;
                float du=V.Dot(d,U),dn=V.Dot(d,N),k=(du*bz-dn*bx)/det,l=(dn*ax-du*az)/det;
                if(k<-.004f||l<-.004f||k+l>1.004f)continue;
                float y=a.y+k*(b.y-a.y)+l*(c.y-a.y);
                if(y< -12||y>12)continue;if(y>h){h=y;found=true;}
            }
            return found;
        }
        // Connect the actual rear public landscape to the existing distant
        // native ground along its measured extent where possible. If the
        // distant art is a mountain billboard with no terrain, taper into a
        // planted embankment rather than visible sky beneath it.
        int matched=0;
        V[] Section(float u){
            float end=455f,h=-1.10f;
            for(float n=404;n<=520;n+=4f)if(FarGround(u,n,out float alt)){end=n;h=alt;matched++;break;}
            var pos=new V[7];float start=367f;
            float wav=.42f*Mathf.Sin(u*.080f)+.34f*Mathf.Sin(u*.031f+1.8f);
            pos[0]=Coord(u,start,-1.65f);
            pos[1]=Coord(u,375f,1.45f+wav);
            pos[2]=Coord(u,382f,3.75f+wav);
            pos[3]=Coord(u,392f,2.8f+wav*.76f);
            pos[4]=Coord(u,Mathf.Lerp(392,end,.42f),1.6f+wav*.52f);
            pos[5]=Coord(u,Mathf.Lerp(392,end,.74f),Mathf.Lerp(1.5f,h,.57f)+wav*.20f);
            pos[6]=Coord(u,end,h-.02f);
            return pos;
        }
        V[] prev=null;
        for(float u=-13;u<=374;u+=7f){
            var next=Section(u);
            if(prev!=null)for(int j=0;j<next.Length-1;j++){
                V a=prev[j],b=next[j],c=next[j+1],d=prev[j+1];s.view.Quad(a,b,c,d,Color(0x678254,4),Y);
                // Soil volume closes the lower edge. This beyond-fence
                // landscape is not a new playable invisible collider.
                if(j==next.Length-2)s.view.Quad(d,c,c-Y*2.7f,d-Y*2.7f,Color(0x647853,4));
            }
            prev=next;
        }
        // Side strips blend the two original side approaches beyond their
        // measured open boundaries. There are no new obstacles on paths.
        foreach(int side in new[]{-1,1}){
            float edge=side<0?-14:372,start=side<0?299:265;
            for(float n=start;n<367;n+=8f){
                float m=Mathf.Min(367,n+8);V a=Coord(edge,n,-1.8f),b=Coord(edge,m,-1.8f),c=Coord(edge+side*11,m,2.4f),d=Coord(edge+side*11,n,2.4f);
                s.view.Quad(a,b,c,d,Color(0x6f8455,4),Y);
                s.view.Quad(d,c,Coord(edge+side*31,m,.15f),Coord(edge+side*31,n,.15f),Color(0x667c51,4),Y);
            }
        }
        // Native photographic reference shows layered green belts at the
        // boundary. Their precise species/positions are an approximation in
        // the omitted backdrop, not a claim of a surveyed modern tree plan.
        var rnd=new System.Random(1225);
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)rnd.NextDouble());
        for(int row=0;row<2;row++)for(float u=-9+row*3;u<372;u+=R(5.0f,7.8f)){
            float n=380+row*10+R(-1.7f,1.7f),y=row==0?3.40f:2.88f,h=R(6.9f,11.5f),w=R(2.0f,3.7f);
            // Preserve RNG progression and clear both sides of the raised public link.
            if(Nigawa && u>150&&u<172)continue;
            V p=Coord(u,n,y),canopy=p+Y*h*.63f;
            s.view.Tube(p,p+Y*h*.62f,h*.021f,8,Color(0x72604a,3));
            int[] pal={0x4d7046,0x537946,0x5b8050,0x66894e};
            for(int k=0;k<7;k++){
                float a=k*2.399963f+R(-.4f,.4f);V offset=U*(Mathf.Cos(a)*w*.45f)+N*(Mathf.Sin(a)*w*.45f)+Y*R(-h*.08f,h*.22f);
                V c=canopy+offset;
                s.view.Tube(p+Y*h*.28f,c-Y*h*.14f,h*.012f,6,Color(0x74614a,3));
                Crown(s.view,c,new V(w*R(.54f,.83f),h*R(.21f,.30f),w*R(.54f,.85f)),BoundaryTrees*31+k,pal[(BoundaryTrees+k)%pal.Length]);
            }
            BoundaryTrees++;
        }
        Flush("Hanshin graded rear transition and layered tree belt",s);
        Debug.Log($"[HanshinSeams] landscape native ground samples={matched} far faces={distant.Count} closed graded boundary trees={BoundaryTrees}");
    }

    // True back pane of the actual measured facade glass. It is recessed
    // behind the native pane with physical depth, not a global Cull Off
    // switch. Keep real stair openings OPEN and omit their old mullions.
    void CloseNativeGlazingBack(List<Face> faces){
        var s=new Sector();
        bool Glass(Face f)=>Mathf.Abs(f.normal.y)<.15f&&Mathf.Abs(V.Dot(f.normal,N))>.9f&&V.Dot(f.Centre,N)>213&&V.Dot(f.Centre,N)<260&&f.Low>2.7f&&
            f.lo.x>.5001f&&f.hi.x<.664f&&((f.lo.y>.947f&&f.hi.y<.9998f)||(f.lo.y>.814f&&f.hi.y<.867f)||(f.lo.y>.746f&&f.hi.y<.800f));
        int count=0;
        var clear=new Sector();
        var pane=Resources.Load<Shader>("HanshinViewingGlass");
        bool trackWindow=Nigawa&&pane&&pane.isSupported;
        foreach(var f in faces.Where(f=>Glass(f)&&!IsPublicStairPanel(f))){
            V outward=V.Dot(f.normal,N)>0?-f.normal:f.normal,inside=-outward*.098f;
            V a=f.p[0],b=f.p[1],c=f.p[2];
            // Lower glazing in front of the indoor smart seats, identifiable
            // by the native 4.28 to 8.32 m strip. Keep both collision skins.
            float u=V.Dot(f.Centre,U),n=V.Dot(f.Centre,N);
            bool smart=n>216&&n<231.56f&&(u<145.3f||u>194)&&
                Mathf.Abs(f.Low-4.282f)<.06f&&Mathf.Abs(f.High-8.322f)<.06f;
            bool facing=trackWindow&&(smart||n<235.3f&&f.Low>10&&f.High<25.15f);
            (facing?clear:s).view.Tri(a+inside,b+inside,c+inside,Color(0x607d88,5),-outward);
            s.wall.Tri(a+inside,b+inside,c+inside,Color(0),-outward);
            foreach(var k in new[]{0,1,2}){
                V x=f.p[k],z=f.p[(k+1)%3];
                // Suppress the diagonal shared by two triangles of a pane.
                if(facing&&Mathf.Abs(x.y-z.y)>.12f&&Mathf.Abs(V.Dot(z-x,U))>.8f)continue;
                s.view.Quad(x,z,z+inside,x+inside,Color(0x829597,3));
                if(facing&&Mathf.Abs(x.y-z.y)<.1f&&Mathf.Abs(x.y-f.Low)<.1f){
                    int bays=Mathf.CeilToInt(V.Distance(x,z)/2.18f);
                    V foot=x+inside*1.5f-Y*(smart?0:1.27f),top=x+inside*1.5f+Y*(f.High-f.Low);
                    if(smart){
                        // The aisle guard is on the straight line N=231.83.
                        // Splay the inaccessible sill to the original west/east arc.
                        V innerA=x+inside*1.25f,innerB=z+inside*1.25f;
                        innerA.y=innerB.y=5.526f;
                        V a1=Coord(V.Dot(innerA,U),231.762f,5.526f);
                        V b1=Coord(V.Dot(innerB,U),231.762f,5.526f);
                        s.view.Quad(innerA,innerB,b1,a1,Color(0x8a8d83,7),Y);
                        s.view.Quad(innerA-Y*.147f,a1-Y*.147f,b1-Y*.147f,innerB-Y*.147f,Color(0x99978d,7),-Y);
                        s.view.Beam(innerA,innerB,.182f,.144f,Color(0x656669,3));
                    }
                    for(int j=0;j<bays;j++){
                        V offset=(z-x)*(j/(float)bays);
                        s.view.Beam(foot+offset,top+offset,.087f,.103f,Color(0x54666d,3));
                    }
                    s.view.Beam(x+inside*1.5f,z+inside*1.5f,.22f,.091f,Color(0x976b48,10));
                }
            }
            count++;
        }
        if(clear.view.ix.Count>0)Flush("Hanshin inward facing observation windows",clear,false,Own(new Material(pane)));
        // Single-sided opaque spandrels need a visible inner lining. Retain
        // original solid faces so a view through glazing is never a portal.
        if(Nigawa)foreach(var f in faces){
            float front=V.Dot(f.Centre,N);
            if(front<213||front>235.3f||f.Low<8.20f||f.High>29.18f||
                Mathf.Abs(V.Dot(f.normal,N))<.91f||f.lo.x<0||f.hi.x>.20f||
                f.lo.y<.569f||f.hi.y>.60f||f.area<.32f)continue;
            V inner=V.Dot(f.normal,N)>0?f.normal:-f.normal;
            V d=inner*.115f;
            s.view.Tri(f.p[0]+d,f.p[1]+d,f.p[2]+d,Color(0xa99b83,7),inner);
        }
        Flush("Hanshin closed native glass backs and pane thickness",s);
        Debug.Log("[HanshinSeams] exact native recessed glass panels="+count);
    }
    // A QA camera ray identified these four actual downward-facing polygons
    // of a native broad western canopy (n 253.7..296.3, y 18.5..31.4).
    // Their missing tops and supports made an apparent floating black sheet.
    void SupportNativeWestCanopy(List<Face> faces){
        var fcs=faces.Where(f=>f.normal.y<-.70f&&f.area>4&&f.Low>13&&f.High>22&&f.lo.x>.50f&&f.hi.x<.735f&&
            f.lo.y>.54f&&f.hi.y<.635f&&f.p.Max(p=>V.Dot(p,N))>267&&V.Dot(f.Centre,U)>25&&V.Dot(f.Centre,U)<132).ToArray();
        if(fcs.Length!=4){Debug.LogWarning("[HanshinSeams] western canopy exact patch count "+fcs.Length+"; retain original");return;}
        var s=new Sector();var edges=new Dictionary<string,(V a,V b,int count)>();
        V thickness=Y*.32f;
        foreach(var f in fcs){
            V a=f.p[0],b=f.p[1],c=f.p[2];
            s.view.Tri(a+thickness,b+thickness,c+thickness,Color(0x858f8d,3),Y);
            s.wall.Tri(a+thickness,b+thickness,c+thickness,Color(0),Y);
            for(int i=0;i<3;i++){
                V p=f.p[i],q=f.p[(i+1)%3];string kp=PointKey(p),kq=PointKey(q);
                string key=string.CompareOrdinal(kp,kq)<0?kp+"|"+kq:kq+"|"+kp;
                if(edges.TryGetValue(key,out var e))edges[key]=(e.a,e.b,e.count+1);else edges[key]=(p,q,1);
            }
        }
        foreach(var e in edges.Values)if(e.count==1){
            s.view.Quad(e.a,e.b,e.b+thickness,e.a+thickness,Color(0x788785,3));
            s.wall.Quad(e.a,e.b,e.b+thickness,e.a+thickness,Color(0));
            s.view.Beam(e.a-Y*.14f,e.b-Y*.14f,.36f,.47f,Color(0x788987,3));
        }
        var unique=fcs.SelectMany(f=>f.p).GroupBy(PointKey).Select(g=>g.First()).ToArray();
        V[] front=unique.Where(p=>V.Dot(p,N)>290).OrderBy(p=>V.Dot(p,U)).ToArray(),
            middle=unique.Where(p=>V.Dot(p,N)>267&&V.Dot(p,N)<287).OrderBy(p=>V.Dot(p,U)).ToArray();
        if(front.Length==2&&middle.Length==2){
            V left=front[0],right=front[1];
            s.view.Beam(left-Y*.25f,right-Y*.25f,.42f,.62f,Color(0x82938f,3));
            // Six actual steel load paths on the courtyard side. No whole
            // courtyard wall or phantom collider is added; the ground stays
            // open and the thick natural canopy has visible support.
            for(int i=0;i<4;i++){
                float t=i/3f;V p=V.Lerp(left,right,t),a=p-Y*.46f,middleP=V.Lerp(middle[0],middle[1],t)-Y*.26f;
                float u=V.Dot(a,U),n=V.Dot(a,N),h=a.y;
                Box(s,Coord(u,n,.26f),1.12f,1.22f,.52f,0xb8beb4,7);
                Box(s,Coord(u,n,h*.5f),.66f,.72f,h,0xa9b4ad,3);
                s.view.Beam(a-Y*2.3f,middleP,.27f,.34f,Color(0x8d9b97,3));
                s.view.Beam(a,middleP,.30f,.42f,Color(0x82938f,3));
                s.view.Beam(a-Y*2.3f,a+U*.80f,.18f,.24f,Color(0x9eaaa3,3));
            }
            for(int i=0;i<2;i++){
                V p=middle[i]-Y*.45f;
                Box(s,Coord(V.Dot(p,U),V.Dot(p,N),p.y*.5f),.60f,.68f,p.y,0xa3b0a8,3);
                Box(s,Coord(V.Dot(p,U),V.Dot(p,N),.24f),.94f,1.04f,.48f,0xb1b9ae,7);
            }
        }
        Flush("Hanshin actual west canopy thick roof and load bearing columns",s);
        Debug.Log("[HanshinSeams] closed and supported exact four native west canopy underside faces");
    }
}

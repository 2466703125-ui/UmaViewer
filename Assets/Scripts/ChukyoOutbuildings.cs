using System;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class HanshinDetail
{
    // The main stand and pony houses already have a reversible triangle cut.
    // Read the original index space without editing their restoration list.
    internal Mesh ChukyoOuterSource(MeshFilter f)
    {
        foreach(var entry in fuchuBase)
            if(entry.filter==f) return entry.original;
        return f.sharedMesh;
    }
}

internal sealed partial class HanshinArchitecture
{
    internal void LoadChukyoOutbuildings(HanshinDetail d,MeshFilter[] native)
    {
        var shader=Resources.Load<Shader>("ChukyoOuter");
        if(!shader || !shader.isSupported){
            Debug.LogWarning("[ChukyoOuter] original finishes retained, shader unavailable");
            return;
        }
        var skins=Own(new Material(shader){name="Chukyo perimeter and play court"});
        int first=Tris;
        var outer=new OuterWorks(this,skins);
        int[] counts={4967,9710,30725,9689};
        for(int index=1;index<=4;index++){
            string id="base0"+index;
            var f=native.SingleOrDefault(x=>x.name==id);
            Mesh source=f?d.ChukyoOuterSource(f):null;
            if(!source || !source.isReadable || source.subMeshCount!=1 || source.GetIndexCount(0)!=counts[index-1]*3){
                Debug.LogWarning("[ChukyoOuter] retained unfamiliar source "+id);
                continue;
            }
            outer.Build(index,source,f.transform.localToWorldMatrix);
        }
        Debug.Log($"[ChukyoOuter] surfaces={outer.faces} fitted bays={outer.bays} triangles={Tris-first}");
    }

    // Each section takes its metre scale, handedness and roof slopes from the
    // player's surveyed mesh. No copies of the native mesh or atlas ship here.
    sealed class OuterWorks
    {
        readonly HanshinArchitecture owner;
        readonly Material skins;
        readonly Color32 steel=Color(0x87969a,8),light=Color(0xd9ded7,8),
            frame=Color(0x405459,8),eave=Color(0x176154,8),dark=Color(0x1e3035,8),
            baseBand=Color(0x9a9e99,2),lamp=Color(0xf9eed3,9),glass=Color(0x325870,7);
        internal int faces,bays;
        Sector s;
        Batch B=>s.view;
        V[] v;
        int[] indices;
        internal OuterWorks(HanshinArchitecture item,Material material){owner=item;skins=material;}
        V P(int k,int corner)=>v[indices[3*k+corner]];
        void Send(string label,bool fine=false)
        {
            owner.Flush("Chukyo | outer "+label,s,fine,skins);
            s=new Sector();
        }

        // A local origin is at the sill-side lower-left of the source plane.
        // Small fittings are kept within the facade relief. Large lintels and
        // projecting cabinets register exactly the same boxes for collision.
        struct WallPlane
        {
            internal V o,u,n;
            internal float width,h;
            internal WallPlane(V a,V b,V normal,float height){
                o=a; n=new V(normal.x,0,normal.z).normalized;
                u=(b-a).normalized; width=V.Distance(a,b);h=height;
                if(V.Dot(V.Cross(u,Y),n)<0){o=b;u=-u;}
            }
            internal V At(float x,float y,float z)=>o+x*u+y*Y+z*n;
        }
        void Bar(WallPlane q,float x,float y,float z,float w,float h,float d,Color32 colour,bool solid=false)
        {
            V p=q.At(x,y,z);
            B.Box(p,q.u,q.n,w,d,h,colour);
            if(solid)s.wall.Box(p,q.u,q.n,w,d,h,colour);
        }
        void Sheet(WallPlane q,float x,float y,float z,float w,float h,Color32 colour,bool solid=false)
        {
            V o=q.At(x,y,z),a=q.u*(w*.5f),b=Y*(h*.5f);
            B.Quad(o-a-b,o+a-b,o+a+b,o-a+b,colour,q.n);
            if(solid)s.wall.Quad(o-a-b,o+a-b,o+a+b,o-a+b,colour,q.n);
        }
        void Window(WallPlane q,float centre,float y,float w,float h,int count,bool entry=false)
        {
            bays++;
            float l=centre-w*.5f,pitch=w/count;
            Sheet(q,centre,y,.040f,w+.16f,h+.16f,dark,true);
            // Individual glazing lights. Alternate blind heights by room and
            // retain a clear band below them. The top catches more sky.
            for(int i=0;i<count;i++){
                float x=l+(i+.5f)*pitch;
                int key=(bays*7+i*2)%9;
                Color32 top=Color(key<4?0x769baa:0x537d92,7);
                Color32 foot=Color(key<4?0x324e57:0x293f50,7);
                Sheet(q,x,y,.046f,pitch,h,top);
                B.color[B.color.Count-4]=B.color[B.color.Count-3]=foot;
                if(!entry && key%3!=0){
                    float drop=h*(key%3==1?.27f:.43f);
                    Sheet(q,x,y+h*.5f-drop*.5f,.050f,pitch-.038f,drop,Color(key<4?0x95a99f:0xafb9ac,7));
                    Sheet(q,x,y+h*.5f-drop,.053f,pitch-.03f,.026f,steel);
                }
            }
            for(int i=0;i<=count;i++){
                float x=l+pitch*i;
                Bar(q,x,y,.057f,i==0||i==count?.062f:.039f,h+.045f,.027f,frame);
                Sheet(q,x-.012f,y,.072f,.013f,h,light);
            }
            Bar(q,centre,y+h*(entry?.22f:.19f),.060f,w,.044f,.026f,steel);
            if(count==1)Bar(q,centre,y-h*.25f,.060f,w,.038f,.027f,steel);
            Bar(q,centre,y+h*.5f,.060f,w+.09f,.062f,.029f,light);
            Bar(q,centre,y-h*.5f,.061f,w+.09f,.071f,.036f,steel);
            Sheet(q,centre,y-h*.5f+.022f,.081f,w+.09f,.023f,light);
            if(entry){
                Sheet(q,centre,y-h*.5f+.24f,.061f,w-.07f,.42f,frame);
                Bar(q,centre,y,.068f,.076f,h,.019f,light);
                for(int j=-1;j<=1;j+=2)
                    Bar(q,centre+j*.133f,y-.10f,.080f,.032f,.56f,.023f,light);
                Bar(q,centre,y+h*.5f+.15f,.12f,w+.46f,.105f,.30f,eave,true);
                Bar(q,centre,y+h*.5f+.075f,.186f,w*.6f,.035f,.038f,lamp);
            }
        }
        void Shutter(WallPlane q,float centre,float w,float height)
        {
            float y=height*.5f;
            Sheet(q,centre,y,.040f,w+.19f,height+.09f,dark,true);
            Sheet(q,centre,y,.046f,w,height,Color(0x9ca9a8,5));
            foreach(float x in new[]{centre-w*.5f,centre+w*.5f})
                Bar(q,x,y,.056f,.086f,height,.033f,steel);
            Bar(q,centre,height+.105f,.081f,w+.29f,.255f,.185f,frame,true);
            Bar(q,centre,.086f,.056f,w,.082f,.021f,frame);
            Bar(q,centre,.77f,.056f,.36f,.05f,.024f,dark);
            Bar(q,centre,height+.105f,.183f,.52f,.112f,.032f,light);
        }
        void Fan(WallPlane q,float x,float h,float w)
        {
            Sheet(q,x,h,.017f,w+ .09f,1.02f,dark);
            for(int j=0;j<10;j++)
                Bar(q,x,h-.415f+.092f*j,.028f,w,.047f,.033f,steel);
            foreach(float z in new[]{x-w*.5f,x+w*.5f})
                Bar(q,z,h,.03f,.055f,.98f,.035f,frame);
            Bar(q,x,h+.495f,.03f,w+.12f,.063f,.047f,light);
        }

        // Only a triangle with the full horizontal bottom edge makes a bay.
        // Its partner completes the cladding without doubling the fittings.
        bool Bottom(int k,out WallPlane q)
        {
            V a=P(k,0),b=P(k,1),c=P(k,2);
            q=default;
            for(int j=0;j<3;j++){
                if(Mathf.Abs(a.y-b.y)<.065f && c.y>a.y+1.82f && V.Distance(a,b)>1.8f){
                    V n=V.Cross(b-a,c-a).normalized;
                    if(Mathf.Abs(n.y)>.045f)return false;
                    b.y=a.y;
                    q=new WallPlane(a,b,n,c.y-a.y);
                    return true;
                }
                (a,b,c)=(b,c,a);
            }
            return false;
        }
        void Face(int k,Color32 colour,float offset=.008f)
        {
            V a=P(k,0),b=P(k,1),c=P(k,2);
            V n=V.Cross(b-a,c-a).normalized;
            if(n.sqrMagnitude<.5f)return;
            V outwards=n*offset;
            B.Tri(a+outwards,b+outwards,c+outwards,colour,n);
            faces++;
        }
        void Skin(int lo,int hi,Color32 wall,Color32 roof)
        {
            for(int i=lo;i<=hi;i++){
                V n=V.Cross(P(i,1)-P(i,0),P(i,2)-P(i,0)).normalized;
                Face(i,n.y>.45f?roof:wall);
            }
        }
        void FinishEdge(WallPlane q,Color32 trim)
        {
            float centre=q.width*.5f;
            if(q.o.y<1){
                Sheet(q,centre,.23f,.012f,q.width,.46f,baseBand);
                Bar(q,centre,.476f,.021f,q.width,.039f,.025f,steel);
            }
            Bar(q,centre,q.h-.115f,.017f,q.width+.02f,.206f,.045f,trim);
            Bar(q,centre,q.h-.018f,.038f,q.width+.055f,.049f,.082f,light);
            Bar(q,.054f,q.h*.49f,.020f,.112f,q.h*.98f,.042f,light);
        }
        void West(int k)
        {
            if(!Bottom(k,out WallPlane q))return;
            bool upper=q.o.y>3;
            FinishEdge(q,k==89?eave:steel);
            if(k==89){
                Window(q,q.width*.24f,1.32f,2.38f,2.53f,4,true);
                Shutter(q,q.width*.68f,5.65f,3.20f);
                Fan(q,q.width-.96f,2.91f,1.13f);
            } else {
                int count=Mathf.Max(1,Mathf.RoundToInt(q.width/5.9f));
                float pitch=q.width/count;
                for(int i=0;i<count;i++){
                    if(i>0)Bar(q,i*pitch,q.h*.47f,.017f,.18f,q.h*.94f,.048f,light);
                    Window(q,(i+.5f)*pitch,Mathf.Min(2.74f,q.h-1.17f),pitch*.72f,1.52f,Mathf.Max(2,Mathf.RoundToInt(pitch*.77f)));
                }
                if(!upper)Bar(q,q.width*.5f,1.22f,.019f,q.width,.117f,.029f,steel);
            }
        }
        void Hall(int k)
        {
            if(!Bottom(k,out WallPlane q))return;
            FinishEdge(q,steel);
            bool upper=q.o.y>3;
            if(upper){
                int count=Mathf.Max(2,Mathf.RoundToInt(q.width/3.2f));
                for(int i=0;i<count;i++)
                    Window(q,q.width*(i+.5f)/count,2.65f,.98f,3.05f,1);
            }else if(q.width>10){
                Window(q,q.width*.19f,1.48f,2.34f,2.84f,4,true);
                Shutter(q,q.width*.73f,q.width*.31f,3.12f);
                Fan(q,q.width*.425f,2.4f,1.78f);
            }else{
                Shutter(q,q.width*.50f,q.width*.62f,3.35f);
                Fan(q,q.width*.50f,4.52f,2.17f);
            }
        }

        void East(int k)
        {
            if(!Bottom(k,out WallPlane q))return;
            FinishEdge(q,eave);
            float w=q.width;
            Bar(q,w*.5f,.52f,.013f,w,.97f,.024f,baseBand);
            for(int j=1;j<=4;j++)
                Bar(q,j*w/5,4.28f,.019f,.081f,6.46f,.038f,eave);
            Bar(q,w*.5f,5.29f,.024f,w,.08f,.037f,steel);
            for(int j=0;j<5;j++)
                Fan(q,w*(j+.5f)/5,6.29f,Mathf.Min(2.65f,w*.139f));
            // Intermittent service doors and recessed ventilation blades.
            if(w>19){
                Shutter(q,w*.3f,4.22f,4.10f);
                Shutter(q,w*.7f,4.22f,4.10f);
            } else {
                Window(q,w*.30f,1.40f,2.21f,2.68f,2,true);
                Fan(q,w*.70f,3.66f,2.49f);
                Fan(q,w*.70f,2.49f,2.49f);
                Bar(q,w*.5f,4.60f,.023f,w*.84f,.109f,.045f,Color(0xc1a466,8));
            }
        }
        void Garage(int k)
        {
            if(!Bottom(k,out WallPlane q))return;
            float w=q.width;
            Bar(q,w*.5f,.265f,.017f,w,.52f,.032f,baseBand);
            if(k==221||k==216||k==55||k==66)
                Shutter(q,w*.5f,w*.65f,3.58f);
            else {
                for(int i=0;i<5;i++){
                    float x=w*(i+.5f)/5;
                    if(i==1 && k==131)Window(q,x,1.54f,1.96f,2.91f,2,true);
                    else if(i==2||i==3)Window(q,x,2.87f,1.89f,1.28f,2);
                    else Fan(q,x,3.05f,1.82f);
                    if(i>0)Bar(q,w*i/5,2.26f,.024f,.065f,4.47f,.038f,steel);
                }
                Bar(q,w*.5f,1.96f,.018f,w,.10f,.025f,eave);
            }
        }
        void Fence(int k)
        {
            if(!Bottom(k,out WallPlane q))return;
            float w=q.width;
            // The original brace geometry remains, with new cap, splice,
            // plinth, rails, channel and reflectors on the corrugated panel.
            Bar(q,w*.5f,q.h-.025f,.017f,w,.079f,.082f,steel);
            Bar(q,w*.5f,.184f,.014f,w,.37f,.022f,baseBand);
            Bar(q,.045f,q.h*.5f,.020f,.105f,q.h,.047f,eave);
            for(int j=1;j<3;j++){
                float level=q.h*j/3;
                Bar(q,w*.5f,level,.021f,w,.067f,.032f,Color(0x326453,8));
                Bar(q,.042f,level,.043f,.06f,.035f,.017f,steel);
            }
        }

        // The stage is a segmented arc leaning back slightly. Retain its
        // surveyed bend at each joint instead of replacing it by a flat wall.
        void StagePortal(int k,int bay)
        {
            if(!Bottom(k,out WallPlane q)&&!Bottom(k+1,out q))return;
            V drift=new V(-.153f,0,-.097f);
            V At(float t,float h,float depth)=>q.At(t*q.width,h,depth)+drift*(h/q.h);
            void Tile(float l,float r,float bottom,float top,float z,Color32 c)
            {
                B.Quad(At(l,bottom,z),At(r,bottom,z),At(r,top,z),At(l,top,z),c,q.n);
            }
            void Rail(float x,float y,float u,float v0,float d,float w,float thick,Color32 c)
                =>B.Beam(At(x,y,d),At(u,v0,d),w,thick,c);
            bool door=bay<2||bay>=6;
            Tile(0,1,.01f,q.h,.018f,Color(0xd8d8ce,1));
            Tile(0,1,4.23f,4.67f,.024f,Color(0x226557,8));
            Tile(0,1,4.68f,5.92f,.023f,Color(0xceb99b,2));
            Tile(0,1,5.99f,6.29f,.036f,Color(0x236352,8));
            Rail(0,6.28f,1,6.28f,.08f,.115f,.115f,light);
            Rail(0,6.19f,1,6.19f,.065f,.065f,.086f,frame);
            Rail(0,4.67f,1,4.67f,.051f,.041f,.062f,light);
            Rail(0,4.21f,1,4.21f,.14f,.188f,.25f,frame);
            Rail(.18f,4.09f,.82f,4.09f,.143f,.058f,.084f,lamp);
            Rail(.019f,.03f,.019f,5.99f,.034f,.078f,.078f,steel);
            if(door){
                Tile(.027f,.974f,.02f,4.10f,.025f,dark);
                Tile(.061f,.928f,.071f,3.86f,.031f,frame);
                Tile(.093f,.892f,2.97f,3.74f,.036f,glass);
                foreach(float t in new[]{.09f,.49f,.894f})
                    Rail(t,.04f,t,3.85f,.035f,.042f,.039f,steel);
                for(int j=0;j<7;j++)
                    Rail(.13f,.55f+j*.071f,.871f,.55f+j*.071f,.043f,.026f,.024f,dark);
                foreach(float t in new[]{.42f,.57f})
                    Rail(t,1.15f,t,1.69f,.053f,.025f,.029f,light);
            }else{
                Tile(.038f,.988f,.035f,4.11f,.023f,Color(0x7d6349,10));
                for(int j=0;j<10;j++){
                    float t=.051f+j*.094f;
                    Tile(t,t+.085f,.12f,4.08f,.030f,Color(j%3==0?0xc59e73:0xd0aa7e,10));
                    Rail(t,.07f,t,4.12f,.034f,.016f,.014f,Color(0x88684a,10));
                }
                Tile(.038f,.983f,.03f,.21f,.036f,frame);
            }
        }

        // Both service stairs start on a sealed 0.705-m high concrete plinth
        // in base03. Keep this non-public entrance closed. The screen matches
        // its solid and stays on the existing side of the ground-level path.
        void StageFlight(int first)
        {
            V across=new V(.550f,0,-.835f).normalized;
            var points=new V[6];
            V nearLeft=default,nearRight=default;
            for(int group=0;group<4;group++){
                for(int i=0;i<6;i++)points[i]=P(first+group*2+i/3,i%3);
                float ymin=points.Min(x=>x.y);
                var low=points.Where(p=>p.y<ymin+.02f).OrderBy(p=>V.Dot(p,across));
                var high=points.Where(p=>p.y>ymin+.02f).OrderBy(p=>V.Dot(p,across));
                V a=low.First(),b=low.Last(),c=high.First(),d=high.Last();
                if(group==0){nearLeft=a;nearRight=b;}
                for(int j=0;j<7;j++){
                    float t=j/7f,r=(j+1)/7f;
                    V p=V.Lerp(a,c,t),q=V.Lerp(b,d,t),g=V.Lerp(a,c,r),h=V.Lerp(b,d,r);
                    V po=p,qo=q;
                    p.y=q.y=g.y=h.y=g.y+.018f;
                    B.Quad(p,q,h,g,Color(j%2==0?0xaba898:0xb4b0a0,2),Y);
                    B.Quad(po,qo,q,p,Color(0x767566,2),V.Cross(across,Y));
                    B.Beam(p+Y*.007f,q+Y*.007f,.022f,.032f,Color(0xe2c182,8));
                }
                foreach(int side in new[]{0,1}){
                    V l=side==0?a:b,r=side==0?c:d;
                    B.Tube(l+Y*.84f,r+Y*.84f,.037f,8,steel);
                    B.Tube(l,l+Y*.84f,.029f,8,steel);
                }
            }
            V dir=-V.Cross(across,Y);
            var plane=new WallPlane(nearLeft,nearRight,dir,1.14f);
            float m=plane.width*.5f;
            Bar(plane,m,.50f,-.035f,plane.width,.99f,.061f,eave,true);
            Bar(plane,m,1.02f,-.033f,plane.width,.056f,.083f,steel,true);
            foreach(float t in new[]{.021f,.5f,.979f})
                Bar(plane,plane.width*t,.51f,.012f,.043f,1.02f,.044f,steel);
            Bar(plane,m,.83f,.021f,plane.width,.078f,.022f,Color(0xe6b753,8));
        }

        void ClimbingNet(int first,V centre)
        {
            // Derive the curved cable profile from the eight original strips.
            var points=new V[9];
            for(int i=0;i<8;i++){
                var span=new V[6];
                for(int j=0;j<6;j++)span[j]=P(first+i*2+j/3,j%3);
                float h=span.Min(x=>x.y);
                var lower=span.Where(x=>Mathf.Abs(x.y-h)<.002f).Distinct().ToArray();
                points[i+1]=lower.Aggregate(V.zero,(a,b)=>a+b)/lower.Length;
            }
            points[0]=centre+Y*4.358f;
            for(int side=0;side<4;side++){
                V R(int j)=>centre+Quaternion.Euler(0,side*90,0)*(points[j]-centre);
                for(int j=0;j<8;j++){
                    V a=R(j),b=R(j+1),d=(b-a).normalized;
                    B.Tube(a,b,.036f,8,Color(0xc6372e,11),false);
                    if(j>0){
                        B.Tube(a-d*.054f,a+d*.054f,.054f,8,Color(j%2==1?0x762d29:0xe4a456,8));
                        B.Tube(a-d*.047f,a-d*.029f,.056f,8,light,false);
                    }
                }
                V p=R(8);
                B.Tube(p+Y*.013f,p+Y*.19f,.12f,10,steel);
                B.Tube(p+Y*.125f,p+Y*.162f,.123f,10,frame,false);
            }
            B.Tube(centre+Y*.02f,centre+Y*4.43f,.074f,12,frame);
            B.Tube(centre+Y*4.27f,centre+Y*4.48f,.108f,12,Color(0xe6a445,8));
        }
        void PlayCourt()
        {
            ClimbingNet(3554,new V(134.263f,0,-88.947f));
            ClimbingNet(6606,new V(143.111f,0,-89.109f));
            for(int k=17512;k<=18070;k++){
                var a=P(k,0);var b=P(k,1);var c=P(k,2);
                float high=Mathf.Max(a.y,Mathf.Max(b.y,c.y));
                float low=Mathf.Min(a.y,Mathf.Min(b.y,c.y));
                if(high-low<1.98f || a.x<122 || a.x>147 || a.z> -91 || a.z< -113)continue;
                if((a-b).sqrMagnitude>13 || (b-c).sqrMagnitude>13)continue;
                Face(k,Color(0x9c7352,10),.004f);
            }
            // Metal shade shells and canvas shelters by the play area.
            for(int k=5016;k<=6491;k++){
                if(P(k,0).y>=2.91f && P(k,1).y>=2.91f && P(k,2).y>=2.91f)
                    Face(k,Color(0xd5d6c7,6));
            }
            for(int k=18071;k<=19614;k++){
                if(P(k,0).y>=2.91f && P(k,1).y>=2.91f && P(k,2).y>=2.91f)
                    Face(k,Color(0xd5d6c7,6));
            }
            for(int k=9420;k<=9775;k++){
                if(P(k,0).y>=4.44f && P(k,1).y>=4.44f && P(k,2).y>=4.44f)
                    Face(k,Color(0x758174,6));
            }
        }
        internal void Build(int index,Mesh source,Matrix4x4 model)
        {
            indices=source.triangles;
            v=source.vertices;
            for(int k=0;k<v.Length;k++)v[k]=model.MultiplyPoint3x4(v[k]);
            s=new Sector();
            var facade=Color(0xc3c9c6,1);
            var roof=Color(0x6c817e,6);
            var corrugated=Color(0x355c50,4);
            if(index==1){
                Skin(38,49,facade,roof);
                Skin(70,97,facade,roof);
                for(int k=70;k<=97;k++)West(k);
                Send("west service wing");
                Skin(98,518,Color(0xb7c0c1,2),roof);
                Skin(612,617,Color(0xb7c0c1,2),roof);
                for(int k=386;k<=518;k++)Hall(k);
                for(int k=612;k<=617;k++)Hall(k);
                Send("west hall");
            }
            if(index==2){
                Skin(227,322,corrugated,roof);
                for(int k=227;k<=322;k++)Fence(k);
                Send("west wind screen");
                for(int k=327;k<=856;k++){
                    V a=P(k,0),b=P(k,1),c=P(k,2);
                    if(V.Cross(b-a,c-a).sqrMagnitude<8)continue;
                    Face(k,corrugated);
                    Fence(k);
                    if((k-327)%150==1)Send("back straight "+k);
                }
                Send("back straight end");
            }
            if(index==3){
                PlayCourt();
                Send("play court");
                for(int k=14126;k<=14467;k++){
                    if(k>=14155&&k<=14170)continue;
                    if(k>=14294&&k<=14301 || k>=14425&&k<=14432)continue;
                    V a=P(k,0),b=P(k,1),c=P(k,2);
                    V n=V.Cross(b-a,c-a).normalized;
                    bool bank=k>=14171 && k<=14279;
                    Face(k,bank?Color(0xc7b58c,2):n.y>.4f?Color(0xc0b9a5,2):Color(0xbeb296,1));
                }
                for(int i=0;i<8;i++)StagePortal(14155+i*2,i);
                StageFlight(14294);
                StageFlight(14425);
                Send("event stage");
            }
            if(index==4){
                // The restored train and deck use a separate coordinate frame.
                // Keep the existing arched roof and its original support bays.
                var timber=Color(0x99664d,10);
                var enamel=Color(0xd4d6d0,6);
                var support=Color(0xb3bec5,8);
                for(int k=0;k<=7;k++)Face(k,timber,.003f);
                for(int k=9305;k<=9320;k++)Face(k,timber,.003f);
                for(int k=1648;k<=1937;k++)Face(k,enamel,.005f);
                for(int k=1984;k<=2051;k++)Face(k,enamel,.005f);
                for(int k=2184;k<=2195;k++)Face(k,enamel,.005f);
                for(int k=2196;k<=2267;k++)Face(k,support,.003f);
                for(int k=9321;k<=9416;k++)Face(k,support,.003f);
                Send("panorama shed");
                Skin(8,15,facade,roof);
                Skin(52,69,facade,roof);
                Skin(130,171,facade,roof);
                Skin(176,221,facade,roof);
                Skin(8955,8976,Color(0xbfc4bb,1),roof);
                foreach(int k in new[]{55,66,131,216,219,221})Garage(k);
                Send("service court");
                Skin(2668,2679,facade,roof);
                Skin(2700,2711,facade,roof);
                Skin(2732,2739,facade,roof);
                foreach(int k in new[]{2673,2679,2705,2711,2733,2737})West(k);
                Send("equipment kiosks");
                Skin(2742,2761,Color(0x346655,4),roof);
                for(int k=2742;k<=2761;k++)East(k);
                Send("east equipment");
            }
        }
    }
}

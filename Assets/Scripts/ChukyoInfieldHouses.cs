using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class HanshinDetail {
    // The building faces in the source share one atlas and two large mesh
    // buffers with public paths, hedges and play structures. Keep the rest
    // in place and let RestoreTokyo undo the two temporary swaps.
    internal void TrimChukyoHouses(MeshFilter[] sources){
        void Trim(string name,int count,params (int begin,int end,float area,V lo,V hi)[] spans){
            var filter=sources.Single(o=>o.name==name);
            var m=filter.sharedMesh;
            if(!m||!m.isReadable||m.subMeshCount!=1||m.GetIndexCount(0)!=count*3)
                throw new InvalidDataException("Changed Chukyo service buildings "+name);
            int[] t=m.triangles;
            var points=m.vertices;
            var matrix=filter.transform.localToWorldMatrix;
            V P(int i)=>matrix.MultiplyPoint3x4(points[t[i]]);
            int start=0;
            var retained=new List<int>(t.Length);
            foreach(var cut in spans){
                V lo=P(3*cut.begin),hi=lo;
                double area=0;
                for(int k=3*cut.begin;k<3*cut.end;k+=3){
                    V a=P(k),b=P(k+1),c=P(k+2);
                    area+=V.Cross(b-a,c-a).magnitude*.5;
                    lo=V.Min(lo,V.Min(a,V.Min(b,c)));
                    hi=V.Max(hi,V.Max(a,V.Max(b,c)));
                }
                if(cut.begin<start||V.Distance(lo,cut.lo)>.025f||V.Distance(hi,cut.hi)>.025f||Math.Abs(area-cut.area)>.10)
                    throw new InvalidDataException($"Chukyo {name}[{cut.begin},{cut.end}) moved {lo} {hi} area {area}");
                for(int k=start*3;k<cut.begin*3;k++)retained.Add(t[k]);
                start=cut.end;
            }
            for(int k=start*3;k<t.Length;k++)retained.Add(t[k]);
            var copy=Own(Instantiate(m));
            copy.name=m.name+" retained around Chukyo buildings";
            copy.SetTriangles(retained,0);
            fuchuBase.Add((filter,m));
            filter.sharedMesh=copy;
        }
        Trim("base03",30725,
            (22197,22237,490.377f,new V(118.272f,0,-60.444f),new V(141.247f,4,-48.892f)),
            (22237,22319,760.245f,new V(305.358f,0,-56.358f),new V(338.536f,6.193f,-45.504f)),
            (22319,22359,991.370f,new V(239.834f,0,-121.485f),new V(259.346f,5,-89.359f)),
            (22359,22439,2087.414f,new V(238.210f,0,-62.139f),new V(295.355f,6,-36.848f)));
        Trim("base02",9710,
            (1179,1351,3339.226f,new V(-363.764f,0,-199.490f),new V(-315.701f,8,-122.806f)),
            (1351,1393,851.390f,new V(-96.018f,-.05f,-99.327f),new V(-73.528f,7.048f,-84.822f)),
            (1495,1527,210.315f,new V(-160.384f,0,-124.597f),new V(-149.715f,4.280f,-113.928f)));
    }
}

internal sealed partial class HanshinArchitecture {
    // Roofs are assembled while the depth buffer is still writable. Drop
    // staging geometry as soon as the renderer and walk surface own it.
    List<ChukyoHouse> chukyoHouses;
    void AddChukyoHouseShelter(byte[] rgba){
        chukyoHouses=ChukyoHouse.Build();
        foreach(var house in chukyoHouses)house.Project(rgba);
    }
    void LoadChukyoHouses(HanshinDetail detail,MeshFilter[] native){
        var shader=Resources.Load<Shader>("ChukyoHouse");
        if(!shader||!shader.isSupported||chukyoHouses==null)
            throw new InvalidDataException("Chukyo house materials or canopy pass missing");
        detail.TrimChukyoHouses(native);
        int start=Tris;
        foreach(var h in chukyoHouses){
            var material=Own(new Material(shader){name="Chukyo "+h.label});
            material.SetVector("_Building",new Vector4(h.u.x,h.u.z,h.top,h.yellow?1:0));
            var s=h.sector;
            // No proxy walls. Each visible reveal, pull, sill, post and pipe
            // has exactly the same triangles in the independent collision mesh.
            s.wall.p.AddRange(s.view.p);
            s.wall.ix.AddRange(s.view.ix);
            material.SetVector("_HouseOrigin",new Vector4(h.Origin.x,h.Origin.z,0,0));
            h.Deck();
            Flush("Chukyo | "+h.label,s,false,material);
        }
        Debug.Log($"[ChukyoHouse] {chukyoHouses.Count} groups {Tris-start} visible triangles");
        chukyoHouses=null;
    }

    sealed class ChukyoHouse {
        internal readonly Sector sector=new Sector();
        internal readonly V u;
        readonly V center,n;
        internal readonly string label;
        internal readonly float top;
        internal readonly bool yellow;
        Batch G=>sector.view;
        internal V Origin=>center;
        // Colors carry a surface ID in the fourth byte.
        static readonly Color32
            ivory=Color(0xece9da,1),cream=Color(0xe6b862,1),plaster=Color(0xd4dad6,1),
            oak=Color(0x956138,2),cedar=Color(0x634430,2),wood=Color(0x815036,2),
            graphite=Color(0x374141,3),aluminium=Color(0xbec8c5,3),dark=Color(0x253032,3),
            green=Color(0x387967,3),mint=Color(0x689786,3),pearl=Color(0xe2e6df,3),
            brass=Color(0xba9455,3),bronze=Color(0x674733,3),slate=Color(0x596263,4),
            zinc=Color(0x687879,4),patina=Color(0x396956,4),sky=Color(0x446578,5),
            brick=Color(0x916245,6),concrete=Color(0x888b83,7),lamp=Color(0xffedbc,8),
            cladding=Color(0x568979,9),ribs=Color(0xb8c5c1,9),vent=Color(0x263738,10);
        readonly List<(V a,V b,V c,V d)> roofs=new List<(V,V,V,V)>();
        ChukyoHouse(string name,V o,float angle,float height,bool gold=false){
            label=name;center=o;top=height;yellow=gold;
            float a=angle*Mathf.Deg2Rad;
            u=new V(Mathf.Cos(a),0,Mathf.Sin(a));n=new V(-u.z,0,u.x);
        }
        V P(float x,float z,float y=0)=>center+u*x+n*z+Y*y;
        void Box(float x,float z,float y,float w,float depth,float h,Color32 paint)=>
            G.Box(P(x,z,y),u,n,w,depth,h,paint);
        void Beam(V a,V b,float w,float h,Color32 paint)=>G.Beam(a,b,w,h,paint);
        void Tube(V a,V b,float r,Color32 paint)=>G.Tube(a,b,r,10,paint);

        // Four projected roof envelopes, using the same directions, height
        // scale and texel centers as the main Chukyo shelter bake.
        internal void Project(byte[] rgba){
            var dirs=new[]{V.zero,new V(-.28f/.94f,0,-.18f/.94f),new V(.92f/.23f,0,.32f/.23f),new V(-.96f/.19f,0,-.24f/.19f)};
            for(int ch=0;ch<4;ch++)foreach(var roof in roofs){
                V Pixel(V v){
                    v-=dirs[ch]*v.y;
                    return new V((v.x+960)/.375f-.5f,v.y,(v.z+288)/.375f-.5f);
                }
                var a=Pixel(roof.a);var b=Pixel(roof.b);var c=Pixel(roof.c);var d=Pixel(roof.d);
                var lo=V.Min(V.Min(a,b),V.Min(c,d));var hi=V.Max(V.Max(a,b),V.Max(c,d));
                V dx=b-a,dz=d-a;
                float det=dx.x*dz.z-dx.z*dz.x;
                if(Mathf.Abs(det)<.0001f)continue;
                for(int j=Mathf.CeilToInt(lo.z);j<=hi.z;j++)
                for(int i=Mathf.CeilToInt(lo.x);i<=hi.x;i++){
                    if((uint)i>=MapWidth||(uint)j>=MapHeight)continue;
                    float x=((i-a.x)*dz.z-(j-a.z)*dz.x)/det;
                    float z=(dx.x*(j-a.z)-dx.z*(i-a.x))/det;
                    if(x<0||z<0||x>1||z>1)continue;
                    int h=Mathf.RoundToInt((a.y+x*dx.y+z*dz.y+7)/.30f);
                    int k=(j*MapWidth+i)*4+ch;
                    rgba[k]=(byte)Mathf.Clamp(Mathf.Max(rgba[k],h),0,255);
                }
            }
        }

        enum Front { Lodge, Annex, Office, Entry, Stalls, Depot, Store }
        // Side 1 runs across the front (+N), side 2 faces +U. Negative
        // sides face the opposite direction. The openings are actual cuts.
        void Face(float x,float z,int side,float span,float h,int count,Front type,int door=-1){
            V o=P(x,z);
            V r=Math.Abs(side)==1?u:n;
            V f=(Math.Abs(side)==1?n:u)*Math.Sign(side);
            bool lodge=type==Front.Lodge,wooden=type==Front.Annex||lodge;
            bool stall=type==Front.Stalls,shop=type==Front.Store||type==Front.Depot;
            bool industrial=type==Front.Depot;
            var finish=lodge?cream:type==Front.Entry?cladding:shop?ribs:stall?plaster:ivory;
            var trim=wooden?cedar:shop?graphite:green;
            var frame=wooden?bronze:aluminium;
            V Q(float a,float y,float d=0)=>o+r*a+f*d+Y*y;
            void B(float a,float y,float d,float w,float height,float depth,Color32 color)=>
                G.Box(Q(a,y,d),r,f,w,depth,height,color);
            void Skin(float left,float right,float bottom,float high,float depth,Color32 paint){
                if(right-left<.0005f||high-bottom<.0005f)return;
                G.Quad(Q(left,bottom,depth),Q(right,bottom,depth),Q(right,high,depth),Q(left,high,depth),paint,f);
            }
            void Glaze(float left,float right,float bottom,float high,float depth){
                int start=G.p.Count;
                Skin(left,right,bottom,high,depth,sky);
                // R/G encode pane coordinates. B stores one seed per frame
                // so the blinds remain stationary as the camera turns.
                int seed=Mathf.Abs(Mathf.RoundToInt(left*41.6f+x*13.5f+z*17.1f+bottom*103.2f))%254+1;
                for(int i=start;i<G.p.Count;i++){
                    V p=G.p[i]-o;
                    byte tx=(byte)(V.Dot(p,r)<(left+right)*.5f?0:255);
                    byte ty=(byte)(p.y<(bottom+high)*.5f?0:255);
                    G.color[i]=new Color32(tx,ty,(byte)seed,5);
                }
            }
            float half=span*.5f;
            float pitch=span/count;
            void Plinth(float left,float right){
                float mid=(left+right)*.5f;
                B(mid,.144f,-.056f,right-left,.552f,.182f,lodge?brick:concrete);
                B(mid,.423f,.016f,right-left,.057f,.054f,wooden?bronze:graphite);
            }
            float ledge=h-(wooden?.18f:.56f);
            B(0,h-.071f,.012f,span+.079f,.14f,.12f,wooden?bronze:metalCap(type));
            B(0,ledge,.025f,span+.09f,.085f,.075f,trim);
            if(!wooden){
                B(0,h-.30f,.008f,span+.048f,.391f,.058f,trim);
                B(0,ledge+.09f,.046f,span+.102f,.032f,.044f,pearl);
            }
            for(int k=0;k<count;k++){
                float a=-half+k*pitch,b=a+pitch,c=(a+b)*.5f;
                bool entry=k==door;
                bool loading=(industrial||stall)||(shop&&entry);
                float width=loading?Mathf.Min(pitch-.68f,industrial?5.94f:stall?3.94f:3.18f)
                    :entry?Mathf.Min(pitch-.49f,wooden?1.23f:2.11f)
                    :Mathf.Min(pitch*.63f,wooden?1.09f:2.27f);
                float baseY=entry||loading?.014f:wooden?1.096f:1.015f;
                float lintel=loading?h-(industrial?2.48f:stall?.99f:2.14f)
                    :Mathf.Min(ledge-.31f,entry?(wooden?2.56f:3.06f):wooden?2.075f:2.467f);
                float l=c-width*.5f,t=c+width*.5f;
                if(entry||loading){
                    Plinth(a,l);Plinth(t,b);
                    B(c,-.062f,-.056f,width,.156f,.177f,graphite);
                }else Plinth(a,b);
                Skin(a,l,.409f,h,0,finish);
                Skin(t,b,.409f,h,0,finish);
                Skin(l,t,.409f,baseY,0,finish);
                Skin(l,t,lintel,h,0,finish);
                const float inset=-.135f;
                for(int j=-1;j<=1;j+=2){
                    float e=c+j*width*.5f;
                    G.Quad(Q(e,baseY),Q(e,lintel),Q(e,lintel,inset),Q(e,baseY,inset),trim,-j*r);
                    B(e,(lintel+baseY)*.5f,.018f,.098f,lintel-baseY+.07f,.091f,trim);
                }
                G.Quad(Q(l,lintel),Q(t,lintel),Q(t,lintel,inset),Q(l,lintel,inset),dark,-Y);
                G.Quad(Q(l,baseY),Q(t,baseY),Q(t,baseY,inset),Q(l,baseY,inset),frame,Y);
                B(c,lintel+.04f,.068f,width+.34f,.124f,.219f,trim);
                B(c,lintel+.112f,.067f,width+.39f,.036f,.25f,wooden?slate:aluminium);
                if(loading){
                    // Recessed steel roller or sliding half-door with upper lights.
                    float split=lintel-.73f;
                    Skin(l,t,baseY,split,inset,stall?wood:cladding);
                    if(stall)Skin(l,t,split,lintel,inset,vent);
                    else Glaze(l,t,split,lintel,inset);
                    B(c,split,-.077f,width,.116f,.122f,trim);
                    B(c,baseY+.06f,-.095f,width,.117f,.109f,graphite);
                    for(int j=1;j<8;j++)B(l+width*j/8,split+.36f,-.087f,.047f,.715f,.068f,aluminium);
                    if(stall){
                        for(int j=-1;j<=1;j+=2){
                            float a0=c+j*(width*.5f-.088f);
                            Beam(Q(c+.048f*j,.125f,-.082f),Q(a0,split-.106f,-.082f),.091f,.111f,cedar);
                            B(a0,(baseY+split)*.5f,-.066f,.12f,split-baseY,.117f,cedar);
                        }
                        B(c,(baseY+split)*.5f,-.054f,.148f,split-baseY,.127f,cedar);
                    }else{
                        for(float y=baseY+.31f;y<split-.08f;y+=.305f)
                            B(c,y,-.109f,width-.025f,.032f,.066f,mint);
                    }
                }else{
                    float transom=entry?1.108f:baseY;
                    if(entry){
                        Skin(l,t,baseY,transom,inset,wooden?oak:green);
                        B(c,.125f,-.075f,width-.05f,.147f,.051f,aluminium);
                        B(c,transom,-.056f,width,.098f,.093f,trim);
                    }
                    Glaze(l,t,transom,lintel,inset);
                    // The pane is set behind the two gasket rails.
                    int panes=width>1.6f?(entry?2:3):2;
                    for(int j=0;j<=panes;j++)
                        B(l+.032f+(width-.064f)*j/panes,(lintel+transom)*.5f,-.088f,
                          j==0||j==panes?.06f:.045f,lintel-transom,.089f,frame);
                    foreach(float y in new[]{transom+.029f,Mathf.Lerp(transom,lintel,entry?.66f:.73f),lintel-.031f})
                        B(c,y,-.086f,width-.052f,.052f,.071f,frame);
                    if(!entry){
                        B(c,baseY-.017f,.032f,width+.242f,.107f,.313f,wooden?oak:pearl);
                        B(c,baseY-.061f,.19f,width+.24f,.042f,.025f,frame);
                    }
                }
                if(entry||loading){
                    float end=c+(loading||!wooden?.121f:width*.5f-.15f);
                    B(end,1.163f,-.076f,.107f,.469f,.142f,graphite);
                    foreach(float y in new[]{1.02f,1.31f})Tube(Q(end,y,-.01f),Q(end,y,.085f),.024f,aluminium);
                    Tube(Q(end,.991f,.084f),Q(end,1.344f,.084f),.022f,wooden?brass:aluminium);
                    if(!loading||k%2==0){
                        float p=c-width*.5f-.238f;
                        B(p,2.141f,.042f,.216f,.325f,.09f,trim);
                        B(p,2.141f,.117f,.156f,.207f,.106f,lamp);
                        foreach(float y in new[]{2.021f,2.26f})B(p,y,.135f,.191f,.042f,.162f,graphite);
                    }
                }
                if(!wooden&&h>4.6f){
                    float centerY=(lintel+ledge)*.5f;
                    float depth=Mathf.Min(.91f,ledge-lintel-.41f);
                    if(depth>.29f){
                        B(c,centerY,.031f,width+.08f,depth,.11f,trim);
                        if(shop)B(c,centerY,.092f,width-.096f,depth-.107f,.024f,vent);
                        else Glaze(l+.048f,t-.048f,centerY-depth*.5f+.054f,centerY+depth*.5f-.054f,.104f);
                        for(int j=1;j<4;j++)B(l+width*j*.25f,centerY,.099f,.046f,depth-.04f,.075f,pearl);
                    }
                }
                if(k>0&&!wooden){
                    B(a,(ledge+.431f)*.5f,.023f,stall?.264f:.12f,ledge-.431f,stall?.195f:.075f,stall?graphite:pearl);
                }
            }
            if(wooden&&span>3){
                // Bonded corner stones; the projecting ends return around both faces.
                for(int i=0;i<Mathf.FloorToInt((ledge-.47f)/.284f);i++){
                    float w=i%2==0?.403f:.269f;
                    for(int j=-1;j<=1;j+=2)
                        B(j*(half-w*.5f),.598f+i*.284f,.014f,w,.268f,.052f,i%3==1?brick:Color(0xb17b52,6));
                }
            }
        }
        static Color32 metalCap(Front type)=>type==Front.Depot||type==Front.Store?graphite:green;

        // A folded metal skin with a continuous lower soffit, fascia, hip
        // flashings and raised seams. The proportions come from the stock
        // roof lines, not from ground UVs.
        void Roof(float a,float b,float z0,float z1,float eave,float ridge,Color32 paint,float pitch=.59f){
            float mid=(z0+z1)*.5f;
            for(int side=-1;side<=1;side+=2){
                float z=side>0?z1:z0;
                V p=P(a,z,eave),q=P(b,z,eave),r=P(b,mid,ridge),s=P(a,mid,ridge);
                roofs.Add((p,q,r,s));
                G.Quad(p,q,r,s,paint,Y);
                V t=Y*.143f;
                G.Quad(p-t,q-t,r-t,s-t,concrete,-Y);
                G.Quad(p,q,q-t,p-t,graphite,n*side);
                G.Quad(p,s,s-t,p-t,graphite,-u);
                G.Quad(q,r,r-t,q-t,graphite,u);
                int count=Mathf.Max(2,Mathf.RoundToInt((b-a)/pitch));
                for(int i=0;i<=count;i++){
                    float x=Mathf.Lerp(a,b,i/(float)count);
                    Beam(P(x,z,eave+.012f),P(x,mid,ridge+.012f),.032f,.041f,paint);
                }
                Beam(p-.07f*Y,q-.07f*Y,.117f,.202f,paint);
                Beam(p-.069f*Y,s-.069f*Y,.135f,.21f,paint);
                Beam(q-.069f*Y,r-.069f*Y,.135f,.21f,paint);
                // Half-round gutter with folded lips and brackets.
                var gutter=side*n*.087f-Y*.135f;
                Tube(p+gutter,q+gutter,.076f,slate);
                Beam(p+gutter+n*side*.069f+Y*.041f,q+gutter+n*side*.069f+Y*.041f,.038f,.049f,aluminium);
                int loops=Mathf.Max(2,(int)((b-a)/1.72f));
                for(int j=0;j<loops;j++){
                    V c=V.Lerp(p,q,(j+.5f)/loops)+gutter;
                    Tube(c-u*.024f,c+u*.024f,.086f,graphite);
                }
            }
            Beam(P(a,mid,ridge+.044f),P(b,mid,ridge+.044f),.225f,.076f,paint);
        }
        void Drain(float x,float z,float reach,int side,float height){
            V p=P(x,z+.102f*side,.035f),q=p+Y*(height-.502f);
            V a=q+n*side*(reach-.023f)+Y*.208f;
            Tube(p,q,.057f,slate);
            Tube(q,a,.059f,slate);
            Tube(a,a+Y*.108f,.062f,slate);
            for(float y=.36f;y<height-.51f;y+=1.235f){
                Tube(p+Y*y,p+Y*(y+.052f),.074f,aluminium);
                Box(x,z+.052f*side,y+.061f,.195f,.115f,.062f,graphite);
            }
            Tube(p-.082f*Y,p+.238f*Y,.083f,graphite);
        }
        void RidgeEnd(float x,int side,float depth,float low,float apex,Color32 paint){
            G.Tri(P(x,-depth,low),P(x,depth,low),P(x,0,apex),paint,u*side);
            Beam(P(x+.024f*side,-depth,low),P(x+.024f*side,0,apex),.081f,.115f,graphite);
            Beam(P(x+.024f*side,0,apex),P(x+.024f*side,depth,low),.081f,.115f,graphite);
        }
        void RoofVent(float x,float z,float y,float w,float d){
            Box(x,z,y+.034f,w+.28f,d+.27f,.241f,slate);
            Box(x,z,y+.34f,w,d,.388f,vent);
            for(int k=0;k<4;k++)Box(x,z,y+.18f+.097f*k,w+.098f,d+.099f,.034f,aluminium);
            Box(x,z,y+.552f,w+.225f,d+.226f,.095f,pearl);
        }
        void Lodge(){
            const float a=10.8775f,b=4.794f;
            for(int j=-1;j<=1;j+=2){
                Face(0,b*j,j,a*2,3,7,Front.Lodge,j<0?3:-1);
                Face(a*j,0,2*j,b*2,3,3,Front.Lodge,j<0?0:2);
                for(int k=-1;k<=1;k+=2)Drain(k*(a-.395f),b*j,.515f,j,3.12f);
            }
            // Overlapping slate courses wrap the four sloping faces of the
            // shallow mansard. Real projecting lips cast narrow shadow lines.
            Box(0,0,3.039f,a*2+.985f,b*2+.959f,.163f,bronze);
            for(int i=0;i<5;i++){
                float y=3.101f+i*.174f,dx=.48f-.092f*i;
                for(int j=-1;j<=1;j+=2){
                    V A=P((a+dx)*j,(b+dx)*j,y),B=P(-(a+dx)*j,(b+dx)*j,y);
                    V C=P(-(a+dx-.111f)*j,(b+dx-.111f)*j,y+.183f);
                    V D=P((a+dx-.111f)*j,(b+dx-.111f)*j,y+.183f);
                    G.Quad(A,B,C,D,slate,n*j);
                    G.Quad(A,P((a+dx)*j,-(b+dx)*j,y),P((a+dx-.111f)*j,-(b+dx-.111f)*j,y+.183f),D,slate,u*j);
                    Beam(A,B,.056f,.046f,graphite);
                    Beam(A,P((a+dx)*j,-(b+dx)*j,y),.056f,.046f,graphite);
                }
            }
            for(int j=-1;j<=1;j+=2)for(int k=-1;k<=1;k+=2)
                Beam(P((a+.497f)*j,(b+.497f)*k,3.10f),P(a*j,b*k,3.994f),.15f,.095f,zinc);
            Roof(-a-.06f,a+.06f,-b-.055f,b+.055f,4.006f,4.135f,zinc);
            RoofVent(-5.1f,.92f,4.09f,1.54f,.883f);
            RoofVent(4.12f,.92f,4.09f,1.54f,.883f);
        }
        void PonyOffice(){
            const float a=8.5185f,b=14.57f,c=2.8395f;
            for(int j=-1;j<=1;j+=2){
                Face(a*j,0,j*2,b*2,4.87f,8,Front.Office,j<0?3:-1);
                Face((a+c)*.5f*j,b,1,a-c,4.87f,2,Front.Office);
                Face(c*j,b+1.0575f,j*2,2.115f,4.69f,1,Front.Office,0);
                for(int k=-1;k<=1;k+=2)Drain(j*(a-.324f),b*k,.33f,k,4.974f);
            }
            Face(0,-b,-1,a*2,4.87f,5,Front.Office,2);
            Face(0,b+2.115f,1,c*2,4.69f,2,Front.Entry);
            Roof(-a-.33f,a+.33f,-b-.33f,b+.33f,4.974f,5.221f,patina);
            Roof(-c-.215f,c+.215f,b,b+2.401f,4.76f,4.816f,patina);
            RoofVent(-4,1.3f,5.19f,2.4f,1.7f);
            RoofVent(4,1.3f,5.19f,2.4f,1.7f);
        }
        void Stable(){
            // The service wing and the stalls share an end wall, but the
            // projecting entrance block has two short, exposed returns.
            const float a=18.2575f,b=10.821f;
            float e=-a-6.302f,w=e-12.605f;
            for(int j=-1;j<=1;j+=2){
                Face(0,b*j,j,2*a,4.36f,8,Front.Stalls);
                Face(e+3.151f,b*j,j,6.302f,5.86f,2,Front.Entry,1);
                Face(e,9.7635f*j,-2,2.115f,5.86f,1,Front.Office);
                Face(w+6.3025f,8.7065f*j,j,12.605f,5.86f,4,Front.Office);
                for(int i=-1;i<=1;i++)Drain((a-.38f)*i,j*b,.52f,j,4.41f);
                Drain(w+.354f,j*8.7065f,.345f,j,5.96f);
            }
            Face(w,0,-2,17.413f,5.86f,5,Front.Office,2);
            Face(a,0,2,2*b,4.36f,5,Front.Office,2);
            RidgeEnd(a,1,b,4.36f,5.97f,cladding);
            RidgeEnd(-a,-1,b,4.36f,5.97f,cladding);
            Roof(-a-.015f,a+.459f,-b-.52f,b+.52f,4.41f,6.05f,slate,.52f);
            Roof(w-.31f,e-.023f,-9.0515f,9.0515f,5.96f,6.148f,patina);
            Roof(e-.233f,-a+.118f,-b-.31f,b+.31f,6.02f,6.219f,patina);
            for(int j=-1;j<=1;j+=2)RoofVent(j*8.812f,0,6.03f,3.46f,1.051f);
        }

        void RidingDesk(){
            const float a=6.646f,b=3.9825f;
            for(int j=-1;j<=1;j+=2){
                Face(0,b*j,j,2*a,5.83f,4,Front.Office,1);
                Face(a*j,0,2*j,b*2,5.83f,3,Front.Entry,1);
                Drain(a-.38f,j*b,.195f,j,5.982f);
                // Measured footprints of the two open shelters. Keep the
                // full gap between posts, including the west pass-through.
                foreach(float x in new[]{-12.31f,8.09f,18.932f}){
                    float h=x<0?5.16f:4.29f;
                    Box(x,3.387f*j,h*.49f-.032f,.5f,.5f,h+.205f,pearl);
                    Box(x,3.387f*j,.182f,.512f,.512f,.407f,concrete);
                    Box(x,3.387f*j,h-.21f,.65f,.661f,.33f,green);
                    Beam(P(x,3.387f*j,h-.86f),P(x,2.63f*j,h-.187f),.112f,.14f,aluminium);
                }
                Beam(P(8.09f,3.387f*j,4.171f),P(18.932f,3.387f*j,4.171f),.234f,.299f,graphite);
                Beam(P(-12.31f,3.387f*j,5.031f),P(-a,3.387f*j,5.031f),.234f,.299f,graphite);
            }
            Roof(-a-.191f,a+.185f,-b-.195f,b+.195f,5.982f,6.16f,patina);
            Roof(-12.96f,-a+.014f,-b,b,5.24f,5.425f,patina);
            Roof(7.40f,19.68f,-b,b,4.392f,4.65f,patina);
            foreach(float x in new[]{-12.31f,-9.67f,8.09f,11.69f,15.29f,18.932f}){
                float h=x<0?5.015f:4.159f;
                Box(x,0,h,.163f,7.68f,.285f,green);
                Box(x,0,h-.19f,.228f,1.86f,.106f,lamp);
            }
        }
        void WorkshopInside(){
            // The west end is a full-width opening. Present a separate
            // interior skin to casts starting on the inside of the building.
            const float a=15.9f,b=35.55f;
            var ochre=Color(0xdca044,3);
            var enamel=Color(0x526862,9);
            Box(a-.222f,0,4,.138f,b*2-.382f,7.92f,plaster);
            for(int j=-1;j<=1;j+=2){
                Box(-.114f,(b-.222f)*j,4,2*a-.204f,.138f,7.92f,plaster);
                Box(-.114f,(b-.329f)*j,.784f,2*a-.236f,.113f,1.24f,concrete);
                Box(-.114f,(b-.332f)*j,1.42f,2*a-.22f,.156f,.075f,green);
            }
            for(int i=0;i<9;i++){
                float z=(i-4)*7.9f;
                Box(15.528f,z,2.88f,.18f,5.94f,5.424f,enamel);
                Box(15.377f,z,5.62f,.368f,6.24f,.293f,graphite);
                for(int j=-1;j<=1;j+=2)
                    Box(15.388f,z+3.045f*j,2.86f,.256f,.137f,5.406f,aluminium);
                for(int j=1;j<16;j++)
                    Box(15.43f,z,.207f+j*.327f,.043f,5.915f,.035f,mint);
                Box(15.354f,z,3.999f,.186f,5.768f,.635f,graphite);
                for(int j=-2;j<=2;j++)Box(15.238f,z+j*1.093f,3.999f,.067f,.998f,.473f,Color(0x829a9c,3));
                Box(15.355f,z,.251f,.142f,5.912f,.107f,dark);
            }
            for(int i=0;i<=9;i++){
                float z=-35.081f+i*7.796f;
                Box(15.334f,z,3.924f,.412f,.26f,7.686f,green);
                Box(15.105f,z,3.924f,.072f,.451f,7.691f,graphite);
                Box(15.018f,z,.695f,.272f,.526f,1.021f,ochre);
                for(int j=0;j<3;j++)Box(14.875f,z,.39f+j*.275f,.048f,.529f,.109f,graphite);
                Beam(P(15.12f,z,5.971f),P(13.45f,z,7.618f),.18f,.163f,green);
            }
            // Spare fence rails stored clear of the centre approach.
            for(int side=-1;side<=1;side+=2){
                for(int rack=0;rack<2;rack++){
                    float x=rack==0?-7.681f:4.63f;
                    float z=33.78f*side;
                    for(int i=-1;i<=1;i++){
                        float rx=x+4.232f*i;
                        Box(rx,z,1.529f,.184f,.231f,2.739f,green);
                        Box(rx,z,.273f,.376f,1.914f,.173f,graphite);
                        for(int k=0;k<3;k++)Box(rx,z-.194f*side,.574f+k*.873f,.173f,1.52f,.115f,ochre);
                    }
                    for(int k=0;k<3;k++)for(int l=0;l<3;l++){
                        float h=.725f+k*.873f,rz=z-side*(.26f+.221f*l);
                        Tube(P(x-5.03f,rz,h),P(x+5.03f,rz,h),.095f,k==1?mint:pearl);
                    }
                }
            }
        }
        internal void Deck(){
            if(label!="West workshop")return;
            // The existing pavement varies from 0.14 to 0.165. The ten
            // millimetres of nominal lift at the lip meet a gentle ramp.
            void Lay(float x0,float x1,float y0,float y1){
                V a=P(x0,-35.334f,y0),b=P(x1,-35.334f,y1),c=P(x1,35.334f,y1),d=P(x0,35.334f,y0);
                var paint=Color(0xa5a69e,11);
                G.Quad(a,b,c,d,paint,Y);
                sector.floor.Quad(a,b,c,d,paint,Y);
            }
            Lay(-15.95f,-14.948f,.162f,.198f);
            Lay(-14.948f,15.733f,.198f,.198f);
        }
        void Workshop(){
            WorkshopInside();
            const float a=15.9f,b=35.55f;
            // No stock rear face. Retain the full west opening and give
            // the exposed interior a deep steel truss and a finished soffit.
            Face(a,0,2,b*2,7.87f,9,Front.Depot);
            for(int j=-1;j<=1;j+=2){
                Face(0,b*j,j,2*a,7.87f,7,Front.Store,3);
                for(int i=-1;i<=1;i++)Drain(i*(a-.59f),b*j,.215f,j,7.995f);
            }
            Roof(-a-.09f,a+.249f,-b-.215f,b+.215f,7.995f,8.245f,patina,.73f);
            RidgeEnd(a,1,b,7.87f,8.109f,cladding);
            for(int i=0;i<=9;i++){
                float z=-35.34f+i*7.852f;
                Box(0,z,7.70f,31.785f,.24f,.395f,graphite);
                Box(0,z,6.626f,31.785f,.156f,.124f,green);
                for(int k=0;k<14;k++){
                    float x=-15.85f+2.262f*k;
                    Beam(P(x,z,k%2==0?6.65f:7.65f),P(x+2.262f,z,k%2==0?7.65f:6.65f),.107f,.122f,aluminium);
                }
                for(int k=-1;k<=1;k+=2)Box(k*6.83f,z,6.512f,2.78f,.324f,.13f,lamp);
            }
            for(int k=-1;k<=1;k++)RoofVent(3.6f,k*18.21f,8.22f-.124f*Mathf.Abs(k),2.81f,2.112f);
        }
        void MonitorStore(){
            const float a=11.245f,b=7.2525f;
            for(int j=-1;j<=1;j+=2){
                Face(0,b*j,j,2*a,6.951f,5,Front.Store,j==1?-1:2);
                Face(a*j,0,2*j,b*2,6.951f,4,Front.Store,1);
                for(int k=-1;k<=1;k+=2)Drain(k*(a-.331f),b*j,.236f,j,7.048f);
            }
            Roof(-a-.179f,a+.179f,-b-.236f,b+.236f,7.048f,7.225f,zinc);
            foreach(float x in new[]{-7.12f,-4.16f,6.46f})RoofVent(x,0,7.211f,2.11f,1.796f);
        }
        void FieldHut(){
            const float a=4.0335f,b=2.4785f;
            for(int j=-1;j<=1;j+=2){
                Face(0,b*j,j,a*2,3.37f,3,Front.Annex,j<0?1:-1);
                Face(a*j,0,2*j,b*2,3.37f,2,Front.Annex);
                RidgeEnd(a*j,j,b,3.37f,4.144f,cladding);
                Drain(j*(a-.32f),b*j,.392f,j,3.471f);
            }
            Roof(-a-.627f,a+.627f,-b-.392f,b+.392f,3.471f,4.27f,patina);
        }
        internal static List<ChukyoHouse> Build(){
            var all=new List<ChukyoHouse>();
            V Site(float u,float n)=>new V(.9961947f*u-.08715574f*n,0,.08715574f*u+.9961947f*n);
            ChukyoHouse Add(string title,V location,float angle,float height,bool gold=false){
                var h=new ChukyoHouse(title,location,angle,height,gold);
                all.Add(h);
                return h;
            }
            Add("Park lodge",new V(129.75957f,0,-54.66794f),3,3,true).Lodge();
            Add("Pony club",Site(239.3825f,-127.577f),5,4.87f).PonyOffice();
            Add("Stables",Site(270.8825f,-73.106f),5,4.36f).Stable();
            Add("Riding reception",Site(312.922f,-78.722f),4.82f,5.83f).RidingDesk();
            Add("West workshop",new V(-339.73235f,0,-161.14835f),14,7.87f).Workshop();
            Add("Monitor annex",new V(-84.77269f,0,-92.07495f),0,6.951f).MonitorStore();
            Add("Field hut",new V(-155.04995f,0,-119.26265f),135,3.37f).FieldHut();
            return all;
        }
    }
}

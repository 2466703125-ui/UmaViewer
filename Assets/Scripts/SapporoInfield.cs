using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

internal sealed partial class SapporoDetail
{
    const int Pine=0x245854, Ash=0xeeddb9, Cedar=0x8f5036, Copper=0xb9573d;
    Material lawn;
    int clumps, edges;
    internal bool InfieldReady => lawn && clumps>5000 && edges>20;

    void Infield()
    {
        var timer=System.Diagnostics.Stopwatch.StartNew();
        // Centres of the hip roofs on base02. One shelter is rotated 30 degrees.
        Pavilion(-137.09f,-46.56f);
        Pavilion(-131.32f,-13.65f,30);
        Pavilion(-112.53f,-12.37f);
        Pavilion(-98.55f,-66.38f);
        Pavilion(-91.78f,-29.87f);
        Pavilion(-82.20f,-21.70f);
        Pavilion(-73.90f,-14.76f);
        Pavilion(-67.48f,-24.78f);
        Pavilion(-41.41f,-34.84f);
        Flush("Park • picnic shelters",solid);
        Pavilion(-92.15f,-15.51f);
        Flush("Park • comparison shelter",solid);
        basicShelter=transform.GetChild(transform.childCount-1).gameObject;
        RoundHouse(-36.51f,-3.26f,true);
        RoundHouse(-58,9.86f,false);
        Flush("Park • rotunda and kiosk",solid);
        Concourse();
        Flush("Park • arcade",solid);
        ParkBuildings();
        Flush("Park • garden buildings",solid);
        TurfPark();
        Debug.Log($"[SapporoInfield] clumps={clumps} edges={edges} ms={timer.ElapsedMilliseconds}");
    }

    void Pavilion(float x,float z,float turn=0)
    {
        Quaternion q=Quaternion.Euler(0,-turn,0);
        V P(float a,float y,float b)=>At(x,y,z)+q*At(a,0,b);
        void Block(float a,float y,float b,float w,float h,float d,int paint) =>
            Solid(P(a,y,b),q*V.right*(w*.5f),q*V.forward*(d*.5f),V.up*(h*.5f),paint);
        shadows.Add((x,z,3.05f,3.05f));
        for(int i=0;i<4;i++)
        {
            int sx=i<2?1:-1, sz=i==0||i==3?1:-1;
            float a=sx*1.7f,b=sz*1.95f;
            Block(a,1.32f,b,.25f,2.22f,.25f,Cedar);
            Block(a,.15f,b,.38f,.3f,.38f,0x978a79);
            Block(a,.34f,b,.29f,.1f,.29f,Iron);
            Block(a,2.33f,b,.34f,.14f,.34f,Wood);
            Beam(P(a,1.77f,b),P(a-sx*.66f,2.43f,b),.13f,Wood);
            Beam(P(a,1.77f,b),P(a,2.43f,b-sz*.66f),.13f,Wood);
            V l=P(sx*2.21f,2.55f,sz*2.25f),r=i%2==0?P(sx*2.21f,2.55f,-sz*2.25f):P(-sx*2.21f,2.55f,sz*2.25f);
            V top=P(0,3.46f,0);
            Beam(l,r,.09f,0x883c2c,.17f);
            Beam(l-.10f*V.up,r-.10f*V.up,.10f,Ash,.04f);
            Beam(l,top,.115f,Copper);
            for(int j=1;j<10;j++)
            {
                V edge=V.Lerp(l,r,j*.1f);
                V slope=top-(l+r)*.5f;
                Beam(edge,edge+slope*(.98f-Abs(5-j)*.195f),.034f,0xa04b35);
                V end=V.Lerp(edge,top,.22f);
                Beam(edge-V.up*.10f,end-V.up*.28f,.085f,Wood);
            }
        }
        Block(0,3.49f,0,.31f,.09f,.31f,0x753c30);
        // Slatted table and seats, with timber A frames bolted to steel feet.
        for(int i=-3;i<=3;i++) Block(i*.115f,.76f,0,.108f,.064f,2.12f,i%2==0?0xad7244:0x9f6237);
        foreach(int sign in new[]{-1,1})
        {
            for(int i=-1;i<=1;i++) Block(sign*.82f+i*.128f,.455f,0,.12f,.065f,2.12f,0xb67846);
            Block(0,.36f,sign*.76f,2.05f,.115f,.1f,Cedar);
            Block(0,.67f,sign*.76f,.8f,.115f,.1f,Cedar);
            for(int side=-1;side<=1;side+=2)
            {
                Beam(P(side*.64f,.025f,sign*.76f),P(side*.21f,.72f,sign*.76f),.108f,Wood);
                Block(side*.62f,.055f,sign*.76f,.19f,.085f,.15f,Iron);
            }
        }
        Block(0,.31f,0,.12f,.12f,1.58f,Cedar);
    }

    void RoundHouse(float x,float z,bool dome)
    {
        float eave=dome?2.10f:3.44f,r=dome?9.51f:4.66f,wall=dome?8.80f:3.96f;
        V P(float i,float radius,float y)=>At(x+radius*Cos(i*PI/6),y,z+radius*Sin(i*PI/6));
        shadows.Add((x,z,r*1.22f,r*1.22f));
        for(int i=0;i<12;i++)
        {
            void Ring(float radius,float y,float w,float h,int color) =>
                Beam(P(i,radius,y),P(i+1,radius,y),w,color,h);
            Ring(r,eave,.14f,.18f,Pine);
            Ring(r+.03f,eave+.105f,.12f,.046f,Ash);
            if(i%3!=0) Ring(wall,.14f,.16f,.24f,0x95897e);
            Ring(wall,eave-.19f,.19f,.18f,Wood);
            var foot=P(i,wall,0);
            Tube(foot,foot+V.up*.76f,.245f,.225f,0x9a7760,8);
            Tube(foot+V.up*.75f,foot+V.up*.84f,.26f,.26f,Ash,8);
            Tube(foot+V.up*.84f,foot+V.up*eave,.164f,.16f,Cedar,8);
            V ridge=P(i,r,eave+.06f);
            if(dome)
            {
                V mid=P(i,7.38f,3.45f), shoulder=P(i,4.18f,4.39f);
                Beam(ridge,mid,.091f,0x9f8366);
                Beam(mid,shoulder,.091f,0x9f8366);
                Beam(shoulder,P(i,.74f,4.86f),.09f,0x9f8366);
                Ring(7.38f,3.43f,.07f,.08f,0xc7a980);
                Ring(4.18f,4.38f,.07f,.08f,0xc7a980);
                for(int s=0;s<2;s++)
                    Beam(foot+V.up*1.46f,V.Lerp(foot,P(i+(s==0?1:-1),wall,0),.15f)+V.up*2.10f,.115f,Wood);
            }
            else
            {
                Beam(ridge,P(i,.8f,3.5f),.062f,0x9f8366);
                if(i!=6) Ring(wall,1.1f,.19f,.092f,Ash);
                Ring(wall,2.73f,.18f,.16f,Pine);
                if(i!=6)
                {
                    V a=P(i,wall+.045f,1.16f),b=P(i+1,wall+.045f,1.16f);
                    Quad(a,b,b+V.up*1.5f,a+V.up*1.5f,Tint(Dark),Tint(0x739895));
                    Beam((a+b)/2,(a+b)/2+V.up*1.5f,.068f,Ash);
                }
            }
            float peak=dome?4.88f:3.5f;
            Ring(1.03f,peak,.15f,.11f,Pine);
            Ring(.94f,peak+.17f,.13f,.31f,Dark);
            Ring(1.17f,peak+.36f,.14f,.09f,Wood);
            Beam(P(i,.96f,peak),P(i,.96f,peak+.35f),.09f,Ash);
            var apex=At(x,peak+.78f,z);
            Quad(P(i,1.21f,peak+.4f),P(i+1,1.21f,peak+.4f),apex,apex,Tint(Pine,.78f+.18f*Cos(i*.524f)),Tint(0x629084));
        }
    }

    void Concourse()
    {
        // Colonnade coordinates include the two glazed end bays.
        float[] posts={-35.33f,-29.11f,-23.36f,-18.30f,-12.55f,-6.80f,-1.05f,5.16f,10.91f,16.66f};
        Box(8.39f,3.94f,-9.51f,.17f,.93f,55,Pine);
        Box(8.32f,4.57f,-9.51f,.29f,.15f,55.14f,Ash);
        Box(8.31f,3.57f,-9.51f,.28f,.13f,55.12f,Wood);
        for(int i=0;i<55;i++)
        {
            Box(17.04f,4.66f,i-36.5f,17.22f,.068f,.043f,0xad7961);
            Box(8.29f,3.99f,i-36.5f,.045f,.8f,.037f,0x47716c);
        }
        foreach(float z in new[]{-31.27f,-16.43f,-2.22f,12.25f})
        {
            Box(16.69f,4.82f,z,2.82f,.38f,2.82f,Iron);
            for(int i=0;i<4;i++)
            {
                V D(int k)=>At(k==0||k==3?-1:1,0,k<2?-1:1);
                V p=At(16.69f,5,z), a=D(i), b=D((i+1)%4);
                V l=p+a*1.35f,r=p+b*1.35f,u=p+a*.79f+V.up*.47f,v=p+b*.79f+V.up*.47f;
                Quad(l,r,v,u,Tint(0x446979),Tint(0xb4d9df));
                Beam(l,u,.065f,Steel);
                Beam(u,v,.078f,Steel);
                Beam((l+r)/2,(u+v)/2,.05f,Steel);
            }
        }
        for(int i=0;i<posts.Length;i++)
        {
            float z=posts[i];
            Box(8.81f,1.78f,z,.49f,3.5f,.49f,Wood);
            Box(8.81f,.44f,z,.63f,.86f,.63f,0xb4ada1);
            Box(8.81f,.89f,z,.67f,.075f,.67f,Ash);
            Box(8.81f,3.33f,z,.64f,.31f,.72f,Cedar);
            Box(10.26f,3.33f,z,2.95f,.26f,.21f,Cedar);
            Beam(At(8.81f,2.45f,z),At(9.79f,3.35f,z),.17f,Wood);
            shadows.Add((8.81f,z,.86f,.86f));
            if(i==0) continue;
            float mid=(posts[i-1]+z)/2,span=z-posts[i-1]-.52f;
            float x=i<=2?8.64f:11.84f;
            Box(x,1.66f,mid,.085f,3.26f,span,Iron);
            for(int k=0;k<6;k++)
            {
                float a=mid+span*(k/6f-.5f)+.036f,b=a+span/6-.072f;
                bool door=i>2 && (k==2||k==3);
                V l=At(x-.06f,door?.19f:.69f,a),r=At(x-.06f,l.y,b);
                Quad(l,r,At(r.x,2.55f,b),At(l.x,2.55f,a),Tint(0x14232b),Tint(0x52727c));
                Box(x-.06f,2.92f,(a+b)/2,.041f,.49f,b-a,0x527683);
                if(door) Box(x-.131f,1.14f,mid+(k==2?-.12f:.12f),.055f,.58f,.038f,Steel);
            }
            Box(x-.095f,2.61f,mid,.12f,.096f,span,Ash);
            Box(8.85f,3.29f,mid,.44f,.11f,.85f,Iron);
            Box(8.85f,3.21f,mid,.36f,.05f,.74f,0xffecba);
            for(int side=-1;side<=1;side+=2)
                Beam(At(8.81f,2.68f,mid+side*(span/2+.26f)),At(8.81f,3.42f,mid+side*(span/2-.61f)),.145f,Wood);
            if(i%2==1)
            {
                Box(7.9f,.25f,z,.61f,.48f,2.10f,0x985340);
                Box(7.9f,.49f,z,.69f,.095f,2.19f,Ash);
                for(int k=-4;k<=4;k++)
                {
                    Crown(At(7.9f,.61f,z+k*.215f),At(.32f,.18f,.23f),0x628338,7,4);
                    for(int j=0;j<3;j++) Crown(At(7.9f+R(-.22f,.22f),R(.72f,.82f),z+k*.215f+R(-.08f,.08f)),
                        At(.075f,.066f,.078f),j==0?White:j==1?0xffb930:0xef604f,5,3);
                }
            }
        }
    }

    // Local facade coordinates: u runs along the wall, w faces out.
    void GardenFront(V center,V outward,float length,int bays,float height)
    {
        V along=V.Cross(V.up,outward);
        V P(float u,float h,float w)=>center+u*along+h*V.up+w*outward;
        void Panel(float u,float y,float w,float width,float h,float depth,int color) =>
            Solid(P(u,y,w),along*(width*.5f),outward*(depth*.5f),V.up*(h*.5f),color);
        Panel(0,.16f,.04f,length,.31f,.09f,0x867c70);
        Panel(0,height-.15f,.08f,length+.04f,.24f,.19f,Pine);
        Panel(0,height-.01f,.125f,length+.08f,.06f,.25f,Ash);
        float pitch=length/bays;
        for(int i=0;i<bays;i++)
        {
            float u=-length/2+pitch*(i+.5f);
            bool entry=bays>2 && i==bays/2;
            float w=Min(1.78f,pitch-.42f),bottom=entry?.08f:.91f,top=2.16f;
            Panel(u,(bottom+top)/2,.06f,w+.14f,top-bottom+.12f,.105f,Ash);
            V l=P(u-w/2,bottom,.12f),r=P(u+w/2,bottom,.12f);
            Quad(l,r,P(u+w/2,top,.12f),P(u-w/2,top,.12f),Tint(0x142935),Tint(0x6f929d));
            Panel(u,(bottom+top)/2,.135f,.064f,top-bottom,.05f,Iron);
            Panel(u,1.83f,.135f,w,.065f,.05f,Iron);
            if(entry)
            {
                Panel(u,2.34f,.47f,w+.49f,.11f,.97f,Copper);
                Panel(u,.05f,.32f,w+.48f,.1f,.69f,0xb7ae98);
                for(int k=-1;k<=1;k+=2)
                {
                    Panel(u+k*.14f,1.05f,.18f,.047f,.51f,.07f,Steel);
                    Beam(P(u+k*(w/2+.16f),2,.06f),P(u+k*(w/2+.16f),2.34f,.79f),.07f,Iron);
                }
            }
            else Panel(u,.85f,.14f,w+.26f,.09f,.32f,0xb29d89);
        }
        for(int k=-1;k<=1;k+=2)
        {
            float u=k*(length/2-.098f);
            Tube(P(u,0,.12f),P(u,height,.12f),.058f,.058f,Steel);
            for(int j=0;j<3;j++) Tube(P(u,.25f+j,.12f),P(u,.3f+j,.12f),.073f,.073f,Iron);
        }
    }

    void ParkBuildings()
    {
        // Paired flat-roof wings flanking the small diagonal link.
        for(int s=-1;s<=1;s+=2)
        {
            float x=-115.675f+s*2.865f,z=-33.12f-s*2.71f;
            GardenFront(At(x+s*3.96f,0,z+s*.61f),V.right*s,6.42f,3,3.21f);
            GardenFront(At(x-s*.62f,0,z-s*3.825f),-V.forward*s,6.64f,3,3.21f);
            GardenFront(At(x+s*1.595f,0,z+s*3.825f),V.forward*s,4.71f,2,3.21f);
            for(int j=-2;j<=2;j++) Box(x+j,3.22f,z,.048f,.066f,7.56f,0xacaca1);
            Box(x,3.35f,z,1.42f,.36f,1.14f,Iron);
            for(int j=-3;j<=3;j++) Box(x,3.55f,z+j*.154f,1.51f,.065f,.108f,Steel);
            shadows.Add((x,z,5.6f,5.6f));
        }
        GardenFront(At(-42.86f,0,-66.10f),V.left,24.51f,9,2.56f);
        GardenFront(At(-38.8f,0,-53.84f),V.forward,8.12f,3,2.56f);
        GardenFront(At(-71,0,-63.41f),V.forward,6.2f,3,2.85f);
        GardenFront(At(-74.1f,0,-65.17f),V.left,3.49f,2,2.48f);
        // Keep both side passages beside the existing privacy screen open.
        Box(-71.17f,1.93f,-61.79f,4.19f,.11f,.34f,Pine);
        for(int j=-11;j<=11;j++)
            Box(-71.17f+j*.175f,1.08f,-61.64f,.147f,1.58f,.065f,j%3==0?Wood:Cedar);
        for(int j=-1;j<=1;j+=2)
        {
            Box(-71.17f+j*2,1.11f,-61.79f,.14f,1.77f,.32f,Iron);
            Planter(-71.17f+j*1.01f,.25f,-61.32f,1.95f,0x965537);
        }
        for(int j=-4;j<=4;j++)
        {
            float x=-71+j*.81f;
            Beam(At(x,2.69f,-67.1f),At(x,3.12f,-63.23f),.054f,Copper);
        }
        Box(-43.81f,2.8f,-66.05f,.13f,.27f,26.04f,Pine);
        for(int j=-12;j<=12;j++) Box(-38.93f,2.967f,-66.05f+j,9.7f,.065f,.042f,Steel);
        for(int k=-1;k<=1;k+=2)
        {
            float x=-71.05f+k*8.4f;
            Box(x,.474f,-59.77f,.32f,.08f,7.8f,Wood);
            for(int j=0;j<4;j++) Box(x,.28f,-56.1f-j*2.42f,.35f,.55f,.28f,Cedar);
        }
    }

    // Five samples per metre. Mark the turf layer first in bit 0 and any
    // raised paving or play surfaces in bit 1, independent of mesh order.
    void TurfPark()
    {
        const int nx=940,nz=630;
        var mask=new byte[nx,nz];
        int X(float x)=>Clamp(FloorToInt((x+172)*5),0,nx-1);
        int Z(float z)=>Clamp(FloorToInt((z+90)*5),0,nz-1);
        float WorldX(int x)=>x*.2f-171.9f;
        float WorldZ(int z)=>z*.2f-89.9f;
        var paths=new Dictionary<(V,V),int>();
        void Edge(V a,V b)
        {
            var key=a.x<b.x || (a.x==b.x && a.z<b.z)?(a,b):(b,a);
            paths.TryGetValue(key,out int count);
            paths[key]=count+1;
        }
        foreach(var source in transform.parent.GetComponentsInChildren<MeshFilter>())
        {
            Mesh mesh=source.sharedMesh;
            if(!mesh || !mesh.name.StartsWith("base_lm0") || !mesh.isReadable) continue;
            var verts=mesh.vertices;
            var uv=mesh.uv;
            if(verts.Length!=uv.Length) continue;
            var local=transform.worldToLocalMatrix*source.transform.localToWorldMatrix;
            for(int i=0;i<verts.Length;i++) verts[i]=local.MultiplyPoint3x4(verts[i]);
            int[] tri=mesh.triangles;
            for(int k=0;k<tri.Length;k+=3)
            {
                int ia=tri[k],ib=tri[k+1],ic=tri[k+2];
                V a=verts[ia],b=verts[ib],c=verts[ic];
                var lo=V.Min(a,V.Min(b,c));
                var hi=V.Max(a,V.Max(b,c));
                if(hi.x< -172 || lo.x>16 || lo.z>36 || hi.z< -90 || hi.y<-.001f) continue;
                var tile=(uv[ia]+uv[ib]+uv[ic])/3;
                bool grass=hi.y<.001f && lo.y>-.001f && tile.x>.75f && tile.x<.812f && tile.y>.938f;
                if(!grass && hi.y<.004f) continue;
                bool path=tile.x>.508f && tile.x<.554f && tile.y>.913f && tile.y<.931f &&
                          lo.z> -48 && hi.z< -8 && hi.x< -10 && lo.x> -151;
                if(path)
                {
                    Edge(a,b); Edge(b,c); Edge(c,a);
                }
                bool plaza=tile.x>.564f && tile.x<.624f && tile.y>.938f &&
                           Abs(lo.y-.01f)<.001f && Abs(hi.y-.01f)<.001f;
                if(grass || path || plaza)
                {
                    int offset=vertices.Count;
                    var tag=Tint(grass?White:0);
                    V lift=V.up*.002f;
                    Add(a+lift,tag); Add(b+lift,tag); Add(c+lift,tag);
                    Tri(offset,offset+1,offset+2);
                }
                V u=b-a,v=c-a;
                float det=u.x*v.z-u.z*v.x;
                if(Abs(det)<.0001f) continue;
                int x1=X(hi.x),z1=Z(hi.z);
                for(int i=X(lo.x);i<=x1;i++)
                for(int j=Z(lo.z);j<=z1;j++)
                {
                    float dx=WorldX(i)-a.x,dz=WorldZ(j)-a.z;
                    float s=(dx*v.z-dz*v.x)/det,t=(dz*u.x-dx*u.z)/det;
                    if(s>=0 && t>=0 && s+t<=1) mask[i,j]|=(byte)(grass?1:2);
                }
            }
        }
        var shader=Resources.Load<Shader>("SapporoLawn");
        if(!shader || !shader.isSupported) throw new System.InvalidOperationException("Missing park turf shader");
        lawn=new Material(shader);
        Flush("Park • mown turf and paving",lawn);
        foreach(var pair in paths)
        {
            if(pair.Value!=1) continue;
            var (a,b)=pair.Key;
            float len=(a-b).magnitude;
            if(len<4f) continue;
            edges++;
            int blocks=CeilToInt(len/.84f);
            for(int i=0;i<blocks;i++)
            {
                V l=V.Lerp(a,b,(i+.009f)/blocks),r=V.Lerp(a,b,(i+.991f)/blocks);
                Beam(l,r,.175f,i%3==0?0xcfb18c:0xb39876,.064f);
            }
        }
        Flush("Park • walk edging",solid);
        for(int i=1;i<nx-1;i++)
        for(int j=1;j<nz-1;j++)
        {
            if(mask[i,j]!=1 || (mask[i-1,j]|mask[i+1,j]|mask[i,j-1]|mask[i,j+1])>1 || R(0,1)>.068f) continue;
            float x=WorldX(i)+R(-.085f,.085f),z=WorldZ(j)+R(-.085f,.085f);
            if(x> -123 && x< -108.5f && z> -40 && z< -26.3f) continue;
            float h=R(.042f,.115f);
            var tip=Tint(R(0,1)<.25f?0x96aa45:0x799c3b,R(.74f,1.09f));
            tip.a=250;
            for(int k=0;k<5;k++)
            {
                float angle=1.257f*k+R(0,.7f);
                V radial=At(Cos(angle),0,Sin(angle));
                V root=At(x,0,z)+radial*.025f;
                V w=V.Cross(V.up,radial)*.014f;
                int start=vertices.Count;
                Add(root-w,Tint(0x324618)); Add(root+w,Tint(0x3d5b22));
                Add(root+(V.up*R(.65f,1.15f)+radial*R(.17f,.75f))*h,tip);
                Tri(start,start+1,start+2);
            }
            clumps++;
        }
        Flush("Park • grass tufts",solid);
    }
}

using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// Elm Terrace. The course meshes define the footprint and the two trackside
// stairs. Details on the park side are informed by JRA's Sapporo facility photo.
internal sealed partial class SapporoStudy
{
    readonly List<(MeshFilter filter,Mesh original,Mesh cut)> replacements
        =new List<(MeshFilter,Mesh,Mesh)>();

    // The stock furniture is part of a larger shared mesh. Only swap an instance
    // after checking the complete triangle counts for this version of the course.
    void PrepareReplacements()
    {
        foreach(var filter in transform.parent.parent.GetComponentsInChildren<MeshFilter>())
        {
            Mesh src=filter.sharedMesh;
            if(!src || !src.isReadable) continue;
            bool elm=src.name=="base01";
            if(!elm && src.name!="base02") continue;
            var mat=transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            var v=src.vertices;
            bool[] inside=new bool[v.Length];
            for(int i=0;i<v.Length;i++)
            {
                var p=mat.MultiplyPoint3x4(v[i]);
                inside[i]=p.y>=-.01f && p.y<4 && (elm ?
                    p.x>=-47.96f && p.x<=-20.94f && p.z>=31.06f && p.z<=41.86f :
                    InsideShelter(p));
            }
            var cut=Instantiate(src);
            owned.Add(cut);
            int removed=0;
            for(int sub=0;sub<src.subMeshCount;sub++)
            {
                var t=src.GetTriangles(sub);
                int n=0;
                for(int j=0;j<t.Length;j+=3)
                {
                    if(inside[t[j]] && inside[t[j+1]] && inside[t[j+2]]) {removed++; continue;}
                    t[n++]=t[j]; t[n++]=t[j+1]; t[n++]=t[j+2];
                }
                cut.SetTriangles(t,0,n,sub,false);
            }
            Debug.Log($"[Study] {src.name} replaced triangles={removed}");
            if(removed!=(elm?3504:62*Shelters.Length)) continue;
            // Keep these two cut meshes available for the optional walking
            // colliders. Retain the exact openings used by the terrace.
            cut.UploadMeshData(false);
            replacements.Add((filter,src,cut));
        }
        if(replacements.Count!=2)
            throw new System.InvalidOperationException("Unrecognized Sapporo park layout. Keeping original meshes.");
        if(isActiveAndEnabled) ApplyReplacements();
    }
    internal bool MatchesLayout(bool active) => replacements.Count==2 &&
        replacements.TrueForAll(r=>r.filter && r.filter.sharedMesh==(active?r.cut:r.original));
    void OnEnable() => ApplyReplacements();
    void ApplyReplacements()
    {
        SetVenue(true);
        foreach(var r in replacements)
            if(r.filter && r.filter.sharedMesh==r.original) r.filter.sharedMesh=r.cut;
    }
    void OnDisable()
    {
        EndSummer();
        SetVenue(false);
        foreach(var r in replacements)
            if(r.filter && r.filter.sharedMesh==r.cut) r.filter.sharedMesh=r.original;
    }

    // UVs run along the plank, including the sloped rafters and braces.
    void Plank(V a,V b,float w,float h,int rgb)
    {
        V dir=(b-a).normalized;
        V side=V.Cross(dir,Abs(dir.y)>.999f ? V.forward : V.up).normalized;
        V up=V.Cross(side,dir);
        V mid=(a+b)*.5f, length=(b-a)*.5f, width=side*w*.5f, height=up*h*.5f;
        Color32 color=RGB(rgb);
        float offset=Repeat(a.x*.43f+a.z*.73f+a.y,.98f);
        void Face(V c,V u,V v,V normal)
        {
            int i=points.Count;
            float x=u.magnitude,y=v.magnitude;
            Push(c-u-v,normal,color,offset,.04f);
            Push(c+u-v,normal,color,x+offset,.04f);
            Push(c+u+v,normal,color,x+offset,y+.04f);
            Push(c-u+v,normal,color,offset,y+.04f);
            Tri(i,i+1,i+2); Tri(i,i+2,i+3);
        }
        for(int sign=-1;sign<=1;sign+=2)
        {
            Face(mid+height*sign,length,width,up*sign);
            Face(mid+width*sign,length,height,side*sign);
            Face(mid+length*sign,width,height,dir*sign);
        }
    }
    void Slab(float x,float y,float z,float w,float h,float d,int c)
        =>Plank(new V(x-w*.5f,y,z),new V(x+w*.5f,y,z),d,h,c);

    const float CenterX=-34.45f;
    static readonly Vector4 TerracePad=new Vector4(CenterX,34.1f,13.55f,13.8f);
    const int Bronze=0x3b3832, Pine=0x114f47, Linen=0xf0ecda, Chestnut=0xb16a3b;
    void Terrace()
    {
        var root=Plot("Elm Terrace",TerracePad);
        const float mid=CenterX;
        for(int s=-1;s<=1;s+=2)
        {
            float z=35+3.62f*s;
            Plank(new V(mid,3.96f,35),new V(mid,2.98f,z),24.58f,.097f,Linen);
            for(int i=0;i<=48;i++)
            {
                float x=mid-12.24f+i*.51f;
                Plank(new V(x,4.03f,35),new V(x,3.05f,z),.032f,.057f,0xd2d5c9);
            }
            Slab(mid,2.81f,z,24.62f,.30f,.168f,Pine);
            Slab(mid,2.99f,z,24.66f,.065f,.23f,0xfffdf7);
            Slab(mid,2.67f,z,24.62f,.024f,.185f,0x192e29);
            for(int i=-5;i<=5;i++)
                Slab(mid+i*2.21f,2.82f,z,.022f,.26f,.18f,0x0c413a);
        }
        Slab(mid,4.04f,35,24.7f,.095f,.24f,0xe2e1d5);
        Flush(root,"Standing seams and fascia",Paint(8,0xffffff,.56f));
        for(int s=-1;s<=1;s+=2)
        {
            for(int i=0;i<6;i++)
            {
                float x=mid+(i-2.5f)*4.64f, pz=35+s*3.1f;
                Tube(new V(x,.5f,pz),new V(x,1.30f,pz),.275f,.27f,32,0x93887b);
                Tube(new V(x,1.3f,pz),new V(x,1.34f,pz),.278f,.262f,32,0xa49c8e);
                Tube(new V(x,.505f,pz),new V(x,.55f,pz),.29f,.29f,32,0x70685e);
            }
        }
        Flush(root,"Concrete column bases",Paint(10,0xffffff,1,"raked_dirt"));
        for(int s=-1;s<=1;s+=2)
        {
            float z=35+s*3.10f;
            Slab(mid,2.76f,z,24.51f,.24f,.20f,0x995326);
            for(int j=0;j<4;j++)
                Slab(mid,3.78f-j*.228f,35+s*(.18f+j*.84f),24.47f,.104f,.118f,0x925330);
            for(int i=0;i<6;i++)
            {
                float x=mid+(i-2.5f)*4.64f;
                Plank(new V(x,1.32f,z),new V(x,2.73f,z),.32f,.32f,Chestnut);
                Plank(new V(x,3.7f,35),new V(x,2.735f,35+s*3.58f),.19f,.20f,0xb4713e);
                Plank(new V(x,2.15f,z),new V(x,3.04f,z-s*1.07f),.15f,.15f,0x8b4d28);
                for(int k=-1;k<=1;k+=2)
                    if(i+k>=0 && i+k<=5)
                        Plank(new V(x,2.18f,z),new V(x+k*.61f,2.67f,z),.133f,.125f,Chestnut);
            }
        }
        for(int i=-3;i<=3;i++)
        for(int s=-1;s<=1;s+=2) DiningSet(mid+3.5f*i,35+s*1.43f,false);
        foreach(float x in Pots)
        {
            for(int j=0;j<4;j++)
                Slab(x,.587f+j*.133f,40.46f,1.64f,.128f,.6f,0xac6332);
            Slab(x,1.04f,40.46f,1.70f,.07f,.668f,0x8c4825);
            Slab(x,1.08f,40.46f,1.56f,.03f,.54f,0x39261a);
        }
        Flush(root,"Ash furniture and posts",Paint(7,0xffffff,.9f,"japanese_cedar_planks"));
        for(int i=-3;i<=3;i++)
        for(int s=-1;s<=1;s+=2) DiningSet(mid+3.5f*i,35+s*1.43f,true);
        for(int i=0;i<6;i++)
        for(int s=-1;s<=1;s+=2)
        {
            float x=mid+(i-2.5f)*4.64f, z=35+3.1f*s;
            Slab(x,1.38f,z,.35f,.105f,.35f,Bronze);
            Slab(x,2.57f,z,.36f,.16f,.36f,Bronze);
            for(int j=-1;j<=1;j+=2)
            {
                V p=new V(x+j*.093f,2.58f,z+s*.18f);
                Tube(p,p+V.forward*s*.018f,.023f,.023f,6);
            }
        }
        void Rail(float a,float b,float z)
        {
            Tube(new V(a,1.39f,z),new V(b,1.39f,z),.031f,.031f,12,0x50483b);
            int count=CeilToInt((b-a)/1.49f);
            for(int i=0;i<=count;i++)
            {
                float x=Lerp(a,b,(float)i/count);
                Slab(x,.946f,z,.04f,.89f,.04f,Bronze);
                Slab(x,.531f,z,.118f,.053f,.11f,Bronze);
            }
            for(int j=1;j<4;j++) Slab((a+b)*.5f,.5f+j*.22f,z,b-a,.012f,.012f,0x676461);
        }
        Rail(mid-13.34f,mid-2.04f,31.24f);
        Rail(mid+2.04f,mid+13.34f,31.24f);
        for(int s=-1;s<=1;s+=2)
        {
            float x=mid+s*13.34f;
            Slab(x,1.39f,35.86f,.063f,.055f,9.27f,Bronze);
            for(int j=0;j<=7;j++) Slab(x,.95f,31.24f+j*1.318f,.046f,.89f,.046f,Bronze);
            float a=mid+2.04f*s;
            V post=new V(a,.94f,30.04f);
            Tube(post,new V(a,1.39f,31.24f),.031f,.031f,12,0x50483b);
            Tube(post-V.up*.916f,post,.028f,.028f,12,0x50483b);
        }
        Slab(mid-4.9f,1.018f,31.205f,2.5f,.625f,.021f,0x9e2e37);
        for(int i=-1;i<=1;i+=2)
            Slab(mid-4.9f,1.018f+i*.265f,31.19f,2.42f,.011f,.016f,0xdab980);
        Sign(mid-4.9f);
        Slab(mid,.026f,29.65f,26,.012f,.142f,0x282923);
        for(int i=-260;i<=260;i++)
            Slab(mid+.05f*i,.034f,29.65f,.019f,.007f,.138f,0x8a8c83);
        for(int s=-1;s<=1;s+=2)
            Slab(mid,.034f,29.65f+s*.076f,26,.008f,.017f,0x9da092);
        Flush(root,"Hardware",Paint(8,0xccc5b7,.47f));
        foreach(float x in Pots)
            Border(new V(x,1.09f,40.46f),.747f,.224f,31,.74f);
        Flush(root,"Planter flowers",Paint(5,0xffffff));
        // One park entrance and two entrances facing the home straight.
        void Steps(float x,float z,int sign,float width)
        {
            for(int i=0;i<4;i++)
            {
                float h=.122f*(i+1);
                float c=z+sign*(3.5f-i)*.32f;
                Slab(x,.018f+h*.5f,c,width,h,.32f,0xc0b7a5);
                Slab(x,.014f+h,c,width+.022f,.028f,.341f,0xe7dfd0);
                Slab(x,.029f+h,c+.102f*sign,width-.05f,.003f,.029f,0x99958b);
            }
        }
        Steps(mid,31.09f,-1,3.95f);
        Steps(-40.23f,40.89f,1,2.045f);
        Steps(-28.67f,40.89f,1,2.045f);
        Slab(mid,.249f,35.99f,27,.48f,9.80f,0xc2b9ad);
        for(int i=-13;i<=13;i++)
            Slab(mid+i,.43f,31.074f,.995f,.134f,.077f,0xd2cebe);
        Flush(root,"Cut stone steps",Paint(10,0xffffff,.96f,"raked_dirt"));
        Bake(root);
        Slab(mid,.495f,35.99f,27,.021f,9.80f,0xc5af94);
        Flush(root,"Terrace floor",Paint(9,0xffffff,1,"raked_dirt"));
        for(int x=-1;x<=1;x+=2)
        for(int z=-1;z<=1;z+=2)
            Push(new V(mid+x*13.55f,.018f,34.1f+z*13.8f),V.up,RGB(0xb78b6b));
        Tri(0,1,2); Tri(1,2,3);
        Flush(root,"Plaza pavers",Paint(11,0xffffff,1,"raked_dirt"));
    }

    // Stroke lettering on the entrance plaque, independent of UI fonts.
    void Sign(float x)
    {
        string[] strokes={"2068 35","068","60428","","02 17","2068 35","60253 48","60253 48","6028 35","2068","2068 35"};
        for(int i=0;i<strokes.Length;i++)
        foreach(var line in strokes[i].Split(' '))
        {
            V Point(char c)=>new V(x+(i-5)*.193f+((c-'0')%3-1)*.065f,1.018f+(1-(c-'0')/3)*.109f,31.187f);
            for(int k=1;k<line.Length;k++)
                Plank(Point(line[k-1]),Point(line[k]),.017f,.017f,0xffe2a7);
        }
    }

    static readonly float[] Pots={-46.45f,-44.15f,-41.85f,-38.05f,-35.65f,-33.25f,-30.85f,-27.05f,-24.75f,-22.45f};

    // One four-person seating group, with room between tables and a centre aisle.
    void DiningSet(float x,float z,bool frame)
    {
        V center=new V(x,.51f,z);
        if(frame)
        {
            Tube(center,center+V.up*.045f,.31f,.28f,24,0x87857d);
            Tube(center,center+V.up*.70f,.059f,.054f,16,0xb8b8ab);
            Slab(x,1.165f,z,1.18f,.049f,.69f,Bronze);
        }
        else
            for(int j=-3;j<=3;j++) Slab(x,1.226f,z+j*.118f,1.36f,.073f,.114f,0xdba46b);
        for(int s=-1;s<=1;s+=2)
        for(int r=-1;r<=1;r+=2)
        {
            V p=center+new V(r*.366f,0,s*.668f);
            V front=V.forward*s;
            if(frame)
            {
                for(int k=-1;k<=1;k+=2)
                for(int l=-1;l<=1;l+=2)
                {
                    V off=V.right*k*.18f+front*l*.169f;
                    V foot=p+off*1.14f;
                    V top=p+off+V.up*.4f;
                    Tube(foot,top,.018f,.018f,8,0x685443);
                    if(l>0) Tube(top,top+V.up*.43f+front*.061f,.02f,.02f,8,0x78503a);
                }
                Slab(p.x,.897f,p.z,.408f,.039f,.39f,Bronze);
            }
            else
            {
                for(int j=-2;j<=2;j++)
                    Slab(p.x,.935f,p.z+j*.084f,.456f,.047f,.079f,0xb16c32);
                for(int j=0;j<3;j++)
                    Slab(p.x,1.139f+j*.095f,p.z+s*(.179f+j*.015f),.456f,.084f,.041f,0xad622b);
            }
        }
    }
}

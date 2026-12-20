using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoStudy
{
    // Detached from the static blocks so the two tree meshes never duplicate
    // facades, pitched roofs, parking, or fixtures. Only the meshes survive setup.
    sealed class CityPlanting
    {
        public readonly List<(V p,float height,float radius,int tint,int ring)> trees=new();
        public readonly List<(V p,float w,float d,float h)> equipment=new();
    }

    sealed class CitySector
    {
        public MeshFilter filter;
        public Mesh full,distant;
        public Bounds bounds;
        public bool outer,reduced;
    }

    readonly List<CitySector> citySectors=new();
    int cityLevel=-1,reducedCitySectors;
    V cityEye;
    internal int ReducedCitySectors=>ClimateActive?reducedCitySectors:0;

    internal void UpdateCityLod(V cameraPosition,int level)
    {
        if(citySectors.Count==0) return;
        bool changed=level!=cityLevel;
        if(!changed && (level>=3 || (cameraPosition-cityEye).sqrMagnitude<4)) return;
        cityLevel=level;
        cityEye=cameraPosition;
        V eye=district.transform.InverseTransformPoint(cameraPosition);
        float distance=level==0?140:level==1?265:440;
        reducedCitySectors=0;
        foreach(var sector in citySectors)
        {
            // Measure to the nearest edge, including altitude. Restore the full
            // mesh 32 m closer on approach to avoid oscillation during an orbit.
            float range=distance+(sector.outer?320:0);
            if(!changed && sector.reduced) range-=32;
            bool reduce=level<3 && sector.bounds.SqrDistance(eye)>range*range;
            if(reduce) reducedCitySectors++;
            if(sector.reduced==reduce) continue;
            sector.filter.sharedMesh=reduce?sector.distant:sector.full;
            sector.reduced=reduce;
        }
    }

    Mesh DistantCityMesh()
    {
        // City.shader derives its normals from world position. Keep only the
        // attributes it reads and allow Unity to release the CPU-side copy.
        var mesh=new Mesh {name="Sapporo city • distant crowns"};
        owned.Add(mesh);
        if(points.Count>65535) mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertices(points); mesh.SetColors(colors); mesh.SetUVs(0,coords);
        mesh.SetTriangles(faces,0); mesh.UploadMeshData(true);
        points.Clear(); normals.Clear(); colors.Clear(); coords.Clear(); faces.Clear();
        return mesh;
    }

    // An illustrative backdrop. Keep its random sequence independent of the
    // course, so changing a street never rearranges the gardens on the track.
    void BuildCity(GameObject parent)
    {
        var random=new System.Random(31781);
        float R(float lo,float hi)=>Lerp(lo,hi,(float)random.NextDouble());
        var walls=new[]{0xb7b0a0,0xb4bbb8,0x95887b,0xb7a499,0x969ea0,0xa5a8a6,0xaca297};
        var roofs=new[]{0x536576,0x73534c,0x747c7b,0x485964,0x918778,0x606660,0x647979};
        var green=new[]{0x385a42,0x4f7047,0x506b3b,0x59784b,0x405c47};
        int Pick(int[] palette)=>palette[random.Next(palette.Length)];
        int buildings=0,trees=0,sectors=0,fullTriangles=0,distantTriangles=0;
        var city=new Material(SummerShader("City"));
        owned.Add(city);
        var fronts=new List<(V c,float w,float d,int floors)>();
        var lamps=new List<V>();
        var parking=new V(-76,0,286.5f);
        bool InParking(V c)=>Abs(c.x-parking.x)<37 && Abs(c.z-parking.z)<37;
        var plantings=new Dictionary<Vector3Int,CityPlanting>();
        var ringSamples=new List<(float spread,float height,Color32 tint)>();
        CityPlanting Planting(V p,bool avenue)
        {
            int span=avenue?220:610;
            var cell=new Vector3Int(FloorToInt((p.x+75)/span),avenue?1:0,FloorToInt((p.z+37)/span));
            if(!plantings.TryGetValue(cell,out var group)) plantings.Add(cell,group=new CityPlanting());
            return group;
        }

        // Reuse the course's orthographic occluder pass. Only static blocks
        // and street trees participate. No extra per-frame camera or DXR work.
        var mask=new RenderTexture(1024,1024,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear)
            {name="Sapporo city shade",wrapMode=TextureWrapMode.Clamp};
        owned.Add(mask);
        var caster=Paint(0,0);
        caster.SetTexture("_Shade",null);
        caster.SetVector("_Center",new Vector4(-42,-80,0,0));
        caster.SetFloat("_Span",2688);
        using(var cmd=new CommandBuffer {name="City daylight"})
        {
            bool shadows=mask.Create();
            if(shadows)
            {
                cmd.SetRenderTarget(mask);
                cmd.ClearRenderTarget(false,true,Color.clear);
            }
            MeshFilter Batch(string label="Sapporo city • blocks")
            {
                if(points.Count==0) return null;
                var filter=Flush(parent,label,city).GetComponent<MeshFilter>();
                if(shadows) cmd.DrawMesh(filter.sharedMesh,Matrix4x4.identity,caster,0,1);
                sectors++;
                return filter;
            }
            void Tree(float x,float z,float h,float y=-.17f)
            {
                V p=new V(x,y,z);
                int tint=Pick(green);
                float radius=h*R(.24f,.44f);
                bool near=Abs(x+75)<586 && Abs(z+37)<395;
                if(near && InParking(p)) return;
                // Draw random values in the original street order. Both mesh
                // variants are built later, without consuming any more draws.
                int ring=-1;
                if(!near)
                {
                    ring=ringSamples.Count;
                    for(int i=0;i<6;i++)
                        ringSamples.Add((R(.8f,1.16f),R(.5f,.79f),RGB(tint,R(.82f,1.05f))));
                }
                Planting(p,near).trees.Add((p,h,radius,tint,ring));
                trees++;
            }
            void DrawTree(V p,float h,float radius,int tint,int ring,bool reduced)
            {
                if(ring<0)
                {
                    // The avenue trees have five overlapping crowns. A wider
                    // central crown fills their outline in the distant version.
                    int trunk=points.Count;
                    Push(p+V.up*h*.63f,V.up,RGB(0x58442e),4);
                    for(int j=0;j<5;j++)
                    {
                        Push(p+Radial(j*2*PI/5)*.19f,V.up,RGB(0x483524),4);
                        Tri(trunk+1+j,trunk+1+(j+1)%5,trunk);
                    }
                    void Crown(V centre,float width,float height,float phase)
                    {
                        int start=points.Count;
                        Push(centre+V.up*height,V.up,RGB(tint,1.21f),5);
                        Push(centre-V.up*height,V.down,RGB(tint,.64f),5);
                        for(int j=0;j<8;j++)
                        {
                            V axis=Radial(phase+j*PI/4);
                            float ragged=Sin(phase*4+5.2f*j);
                            V side=axis*(width*(.94f+.13f*ragged));
                            Push(centre+side*.82f+V.up*(height*(.46f+.17f*ragged)),axis,RGB(tint,1.07f+ragged*.09f),5);
                            Push(centre+side-V.up*(height*(.32f+.08f*ragged)),axis,RGB(tint,.84f+ragged*.06f),5);
                            int a=start+2+2*j,b=start+2+2*((j+1)%8);
                            Tri(start,b,a); Tri(a,b,b+1); Tri(a,b+1,a+1); Tri(start+1,a+1,b+1);
                        }
                    }
                    Crown(p+V.up*(h*.65f),radius*(reduced?1.08f:.88f),h*.37f,p.x);
                    if(reduced) return;
                    for(int j=0;j<4;j++)
                    {
                        float t=p.z+1.57f*j;
                        Crown(p+Radial(t)*(.51f*radius)+V.up*(h*(.63f+.071f*Cos(p.x+t))),
                            radius*.61f,h*.228f,t);
                    }
                    return;
                }
                int n=points.Count;
                Push(p+V.up*h,V.up,RGB(tint,1.12f),5);
                Push(p+V.up*h*.29f,V.down,RGB(tint,.61f),5);
                int sides=reduced?4:6;
                for(int i=0;i<sides;i++)
                {
                    float angle=reduced?i*PI/2:i*PI/3;
                    V dir=Radial(angle+p.x);
                    var sample=ringSamples[ring+i];
                    Push(p+dir*radius*sample.spread+V.up*h*sample.height,dir,sample.tint,5);
                    int a=n+2+i,b=n+2+(i+1)%sides;
                    Tri(n,b,a); Tri(n+1,a,b);
                }
                // A narrow three-sided trunk, rooted below the verge.
                int root=points.Count;
                for(int i=0;i<3;i++)
                {
                    Push(p+Radial(i*PI*2/3)*.23f,V.up,RGB(0x544b38),4);
                    Tri(root+i,root+(i+1)%3,n+1);
                }
            }
            void House(float x,float z,float width,float depth,int floors,bool pitched,float y=-.18f)
            {
                V c=new V(x,y,z);
                int wall=Pick(walls), roof=pitched?Pick(roofs):0x939b9b;
                float h=floors*3.12f+.31f;
                float plantHeight=!pitched && floors>3?R(1.4f,2.8f):0;
                if(InParking(c)) return;
                CityBuilding(c,width,depth,h,wall,roof,pitched,floors>5?2:1);
                if(plantHeight>0)
                    Planting(c,false).equipment.Add((c+new V(.12f*width,h-.02f,-.19f*depth),
                        width*.29f,depth*.37f,plantHeight));
                fronts.Add((c,width,depth,floors));
                buildings++;
            }
            void Lamp(V basePoint,V arm)
            {
                V pole=basePoint-.11f*V.up;
                CityBuilding(pole,.15f,.15f,6.2f,0x61696c,0x737777,false,4);
                V head=pole+6.04f*V.up;
                CityBuilding(head+arm*.78f,.24f+Abs(arm.x)*1.55f,.24f+Abs(arm.z)*1.55f,
                    .16f,0x595d62,0x706e6b,false,4);
                lamps.Add(head+arm*1.38f);
            }
            // Grid coordinates match the ring roads in City.shader. The centre
            // eleven by six blocks contain the stock geometry and the new stand.
            for(int sx=-9;sx<=19;sx+=8)
            for(int sz=-11;sz<=16;sz+=8)
            {
                for(int i=sx;i<sx+8;i++)
                for(int j=sz;j<sz+8;j++)
                {
                    if(i>=0 && i<11 && j>=0 && j<6) continue;
                    float cx=-560+(i+.5f)*88,cz=-318+(j+.5f)*93;
                    float range=new Vector2(cx+42,cz+80).magnitude;
                    if(range>1240) continue;
                    // Fixtures stand on the outside verge, never on the course.
                    if(range<1050)
                    {
                        bool ringX=j==6 || j==-1,ringZ=i==11 || i==-1;
                        for(int k=-1;k<=1;k+=2)
                        {
                            if(ringX || j%3==0 && j!=0)
                                Lamp(new V(cx+k*22,0,cz-(j==-1?-40: ringX?40:42.5f)),j==-1?V.forward:V.back);
                            if(ringZ || i%3==0 && i!=0)
                                Lamp(new V(cx-(i==-1?-37.5f:ringZ?37.5f:40),0,cz+k*23),i==-1?V.right:V.left);
                        }
                    }
                    float edge=SmoothStep(0,1,InverseLerp(866,1230,range+72*Sin(i*1.4f+j*.68f)));
                    float centre=Clamp01(1-new Vector2(cx+436,cz-369).magnitude/650);
                    bool open=R(0,1)<.1f+.77f*edge;
                    bool offices=!open && R(0,1)<.11f+centre*.59f;
                    int nx=offices?2:random.Next(3,5), nz=offices?2:3;
                    float dx=68f/nx,dz=72f/nz;
                    for(int u=0;u<nx;u++)
                    for(int v=0;v<nz;v++)
                    {
                        float x=cx-34+(u+.5f)*dx,z=cz-36+(v+.5f)*dz;
                        if(open || R(0,1)<.13f+.37f*edge)
                        {
                            int grove=random.Next(1,5);
                            for(int k=0;k<grove;k++) Tree(x+R(-6,6),z+R(-7,7),R(5,13));
                            continue;
                        }
                        int floors=offices?random.Next(4,9+RoundToInt(centre*10)):random.Next(1,5);
                        House(x+R(-1.3f,1.3f),z+R(-1.3f,1.3f),dx*R(.55f,.84f),dz*R(.49f,.78f),
                            floors,floors<=3 && R(0,1)<.74f);
                        if(R(0,1)<.45f) Tree(x-.45f*dx,z-.45f*dz,R(4,8));
                    }
                }
                Batch();
            }
            // Replace the baked western silhouettes with roofed buildings on
            // the existing flat apron, following the diagonal rail clearance.
            for(int i=0;i<6;i++)
            {
                House(-431+i*23,-266,16,13,random.Next(2,5),false,-.05f);
                if(i<4) House(-431+i*23,-237,17,12,2,true,-.05f);
                float z=-201+i*22;
                House(-469,z,22,14,3,false,-.05f);
                House(-432,z,15,13,2,true,-.05f);
                if(i>=2) House(-502,z,14,14,2,true,-.05f);
            }
            // Infill outside the clipped north-west corner of the original mesh.
            for(int i=0;i<10;i++)
            for(int j=0;j<10;j++)
            {
                float x=-535+i*24,z=-24+j*26;
                if(x>Min(-290,-443+.57f*z)) continue;
                if(R(0,1)<.66f) House(x,z,R(12,19),R(13,18),random.Next(2,6),R(0,1)<.46f);
                else Tree(x,z,R(7,13));
            }
            for(int i=0;i<120;i++)
            {
                float x=-537+i*7.75f;
                Tree(x,R(-308,-302),R(4,11));
                if(x< -273 || x> -52) Tree(x,R(224,229),R(4,10));
                if(i<64) Tree(R(396,399),-294+i*8,R(5,10));
            }
            CityParking(parking);
            for(int k=-1;k<=1;k+=2)
            {
                Lamp(parking+new V(k*31,0,-14),-k*V.right);
                Lamp(parking+new V(k*31,0,14),-k*V.right);
                for(int t=-3;t<=3;t++) Tree(parking.x+k*38,parking.z+t*10,6+Cos(t));
            }
            Batch();
            // Bake daylight once with the full geometry. Switching levels only
            // swaps a mesh on the same renderer and never changes DXR casters.
            foreach(var pair in plantings)
            {
                var group=pair.Value;
                foreach(var tree in group.trees)
                    DrawTree(tree.p,tree.height,tree.radius,tree.tint,tree.ring,false);
                foreach(var unit in group.equipment)
                    CityBuilding(unit.p,unit.w,unit.d,unit.h,0x8d9696,0xa3a7a6,false,4);
                int triangles=faces.Count/3;
                var filter=Batch("Sapporo city • tree sector");
                if(group.trees.Count==0) continue;
                foreach(var tree in group.trees)
                    DrawTree(tree.p,tree.height,tree.radius,tree.tint,tree.ring,true);
                fullTriangles+=triangles;
                distantTriangles+=faces.Count/3;
                var full=filter.sharedMesh;
                citySectors.Add(new CitySector {
                    filter=filter,full=full,distant=DistantCityMesh(),bounds=full.bounds,outer=pair.Key.y==0
                });
            }
            if(shadows)
            {
                Graphics.ExecuteCommandBuffer(cmd);
                city.SetTexture("_Shade",mask);
            }
        }
        // Tuck the centre below the lowest underpass (-3.30 m) and feather
        // the outskirts into the mountain base beyond the last city block.
        const int step=24,count=128;
        for(int j=0;j<=count;j++)
        for(int i=0;i<=count;i++)
        {
            float x=-42+(i-count/2)*step,z=-80+(j-count/2)*step;
            float r=new Vector2(x+42,z+80).magnitude;
            float y=Lerp(-.09f,-4.1f,SmoothStep(0,1,InverseLerp(1280,1490,r)));
            bool core=x>Max(-410,-395+.62f*z) && x<364 && z> -282 && z<156;
            if(core || (x> -265 && x< -200 && z<194 && z>120)) y=-3.6f;
            int n=points.Count;
            Push(new V(x,y,z),V.up,RGB(0xffffff));
            if(i==0 || j==0) continue;
            Tri(n-count-2,n-1,n); Tri(n-count-2,n,n-count-1);
        }
        Flush(parent,"Sapporo city • streets",city);
        int lit=CityLights(parent,fronts,lamps);
        Debug.Log($"[City] buildings={buildings} trees={trees} batches={sectors+2} windows={lit} lamps={lamps.Count} "+
            $"lodSectors={citySectors.Count} detailTriangles={fullTriangles}/{distantTriangles}");
    }

    // A public car park across the avenue behind the stand. All markings
    // and vehicle silhouettes share the existing opaque city batch.
    void CityParking(V centre)
    {
        var random=new System.Random(914);
        var paint=new[]{0xd8d7ce,0x777e86,0xb2b6b8,0x3c536a,0x9d4e42,0x343c42,0xe1e1da};
        void Surface(V p,float width,float depth,int tint)
        {
            int n=points.Count;
            V a=V.right*(width*.5f),b=V.forward*(depth*.5f);
            var color=RGB(tint);
            Push(p-a-b,V.up,color,6); Push(p+a-b,V.up,color,6);
            Push(p+a+b,V.up,color,6); Push(p-a+b,V.up,color,6);
            Tri(n,n+2,n+1); Tri(n,n+3,n+2);
        }
        const int asphalt=0x53585b,line=0xe0dfcd;
        Surface(centre-.055f*V.up,66,68,asphalt);
        Surface(centre+new V(0,-.055f,38.7f),8,9.4f,asphalt);
        Surface(centre+new V(0,-.055f,-37.4f),8,6.8f,asphalt);
        for(int row=-1;row<=1;row++)
        for(int side=-1;side<=1;side+=2)
        {
            V band=centre+new V(4*side,-.026f,row*20);
            Surface(band+side*12.15f*V.right,24.3f,.14f,line);
            for(int j=0;j<=9;j++)
            {
                V lane=band+side*j*2.7f*V.right;
                Surface(lane,.105f,10.6f,line);
                if(j==9) continue;
                for(int dir=-1;dir<=1;dir+=2)
                {
                    if(random.NextDouble()>.58) continue;
                    int color=paint[random.Next(paint.Length)];
                    float length=3.55f+.95f*(float)random.NextDouble();
                    V p=lane+new V(side*1.35f,-.055f,dir*2.78f);
                    CityBuilding(p,1.59f,length-.54f,.29f,0x25292b,0x25292b,false,4);
                    CityBuilding(p+V.up*.27f,1.81f,length,.64f,color,color,false,4);
                    CityBuilding(p+new V(0,.9f,-dir*.17f),1.57f,length*.63f,
                        random.NextDouble()<.25?.84f:.57f,0x34404a,color,false,4);
                }
            }
        }
    }

    // Sparse panes, the fixtures and their pools of light share one additive
    // draw. They receive depth from the scene and don't enter its shadow map.
    int CityLights(GameObject parent,List<(V c,float w,float d,int floors)> fronts,List<V> lamps)
    {
        var random=new System.Random(5157);
        var shades=new[]{0xffc27b,0xffcf96,0xffe1b7,0xffad62,0xc6e0fa};
        void Patch(V p,V right,V up,V normal,Color32 color)
        {
            int n=points.Count;
            Push(p-right-up,normal,color,-1,-1); Push(p+right-up,normal,color,1,-1);
            Push(p+right+up,normal,color,1,1); Push(p-right+up,normal,color,-1,1);
            Tri(n,n+1,n+2); Tri(n,n+2,n+3);
        }
        foreach(var (c,w,d,floors) in fronts)
        {
            bool office=floors>5;
            float pitch=office?2.18f:3.06f;
            float halfPane=office?.90f:.78f;
            float occupancy=.38f+.56f*(float)random.NextDouble();
            for(int side=0;side<4;side++)
            {
                bool alongX=side<2;
                V right=alongX?V.right:V.forward;
                V normal=(side%2==0?1:-1)*(alongX?V.forward:V.right);
                float mid=alongX?c.x:c.z,extent=(alongX?w:d)*.5f;
                // The glass in City.shader is aligned to world-space bays.
                int first=CeilToInt((mid-extent+halfPane)/pitch-.5f);
                int end=FloorToInt((mid+extent-halfPane)/pitch-.5f);
                if(first>end) continue;
                V face=c+normal*((alongX?d:w)*.5f+.035f);
                for(int floor=0;floor<floors;floor++)
                {
                    if(random.NextDouble()>occupancy) continue;
                    int start=random.Next(first,end+1);
                    int last=office?Min(end,start+random.Next(0,3)):start;
                    var color=RGB(shades[random.Next(shades.Length)],.43f+.57f*(float)random.NextDouble());
                    color.a=(byte)random.Next(256);
                    for(int bay=start;bay<=last;bay++)
                    {
                        V p=face+right*((bay+.5f)*pitch-mid)+V.up*((floor+.5f)*3.12f);
                        Patch(p,right*halfPane,V.up*(office?.91f:.65f),normal,color);
                    }
                }
            }
        }
        int windows=points.Count/4;
        foreach(V lamp in lamps)
        {
            Patch(lamp,V.zero,V.zero,V.down,RGB(0xffd59a));
            Patch(new V(lamp.x,-.012f,lamp.z),V.right*7,V.forward*7,V.up,RGB(0xffbe75));
        }
        var material=new Material(SummerShader("CityLights"));
        owned.Add(material);
        Flush(parent,"Sapporo city • evening lights",material);
        return windows;
    }

    void CityBuilding(V c,float w,float d,float h,int wall,int roof,bool pitched,int kind)
    {
        V a=V.right*w*.5f,b=V.forward*d*.5f,up=V.up*h;
        if(pitched && d>w) (a,b)=(b,-a);
        int n=points.Count;
        for(int i=0;i<4;i++)
        {
            V p=c+((i==0 || i==3)?-a:a)+(i<2?-b:b);
            Push(p,V.up,RGB(wall,.78f),kind);
            Push(p+up,V.up,RGB(wall),kind,h);
            int t=n+i*2,u=n+(i+1)%4*2;
            Tri(t,t+1,u); Tri(u,t+1,u+1);
        }
        c+=up;
        n=points.Count;
        var color=RGB(roof);
        Push(c-a-b,V.up,color,3); Push(c+a-b,V.up,color,3);
        Push(c+a+b,V.up,color,3); Push(c-a+b,V.up,color,3);
        if(!pitched)
        {
            Tri(n,n+2,n+1); Tri(n,n+3,n+2);
            return;
        }
        V rise=V.up*Min(3.25f,b.magnitude*.45f);
        Push(c-a+rise,V.up,color,3); Push(c+a+rise,V.up,color,3);
        Tri(n,n+4,n+1); Tri(n+1,n+4,n+5);
        Tri(n+4,n+3,n+5); Tri(n+5,n+3,n+2);
        Tri(n+3,n+4,n); Tri(n+1,n+5,n+2);
    }
}

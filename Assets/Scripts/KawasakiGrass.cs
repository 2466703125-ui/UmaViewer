// Kawasaki infield only. As in Sapporo the blades wrap at the root, not the
// camera. The two grids fade inside their tile edge. No per-frame CPU work.
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

internal sealed partial class HanshinArchitecture
{
    // R8 map at eight samples/metre. Cover both bends and leave a guard
    // margin on every side so a clamped off-site lookup is always unplanted.
    const int KwX = -288, KwZ = -80, KwWidth = 4224, KwHeight = 1408, KwRate = 8;

    void KawasakiGrass()
    {
        var shader=Resources.Load<Shader>("KawasakiGrass");
        if (!shader || !shader.isSupported || !SystemInfo.SupportsTextureFormat(TextureFormat.R8))
        {
            Debug.LogWarning("[KawasakiGrass] Blade pass unavailable, keeping filtered grass surface.");
            return;
        }
        var material=Own(new Material(shader));
        material.SetTexture("_PlantMask",KawasakiPlantMask());
        material.SetVector("_PlantRect",new Vector4(KwX,KwZ,(float)KwRate/KwWidth,(float)KwRate/KwHeight));
        material.SetTexture("_FieldDepth",Roof);
        material.SetFloat("_FieldActive",2);
        // Separate name: this decorative mesh must not be used as an
        // architectural ray-tracing caster or a navigation surface.
        var go=new GameObject("Kawasaki infield grass");
        go.transform.SetParent(transform,false);
        var patch=KawasakiGrassPatch();
        go.AddComponent<MeshFilter>().sharedMesh=patch;
        var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        Debug.Log($"[KawasakiGrass] world-anchored blades={patch.vertexCount/3} mask={KwWidth}x{KwHeight}");
    }

    Texture2D KawasakiPlantMask()
    {
        var map=Own(new Texture2D(KwWidth,KwHeight,TextureFormat.R8,false,true) {
            name="Kawasaki planted turf", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear });
        var pixels=map.GetRawTextureData<byte>();
        // A single row doubles as a scanline fill pattern for turf and paving.
        using(var row=new NativeArray<byte>(KwWidth,Allocator.TempJob))
        {
            for(int y=0;y<KwHeight;y++) NativeArray<byte>.Copy(row,0,pixels,y*KwWidth,KwWidth);
            for(int pass=0;pass<2;pass++)
            {
                FillRow(row,(byte)(pass==0?255:0));
                foreach(var item in WalkMeshes)
                {
                    if(!item.floor)continue;
                    var mesh=item.mesh;
                    string label=mesh.name;
                    bool turf=label.StartsWith("Kawasaki | KPark | turf and verges",System.StringComparison.Ordinal)
                           || label.StartsWith("Kawasaki | KVerge | rail shoulder",System.StringComparison.Ordinal);
                    if(turf!=(pass==0))continue;
                    // Underground walkways do not punch holes in the grass above.
                    if(mesh.bounds.max.y<-.008f||mesh.bounds.min.y>.14f)continue;
                    var p=mesh.vertices;var ix=mesh.triangles;
                    for(int j=0;j<ix.Length;j+=3)
                    {
                        V a=p[ix[j]],b=p[ix[j+1]],c=p[ix[j+2]];
                        if(Mathf.Max(a.y,Mathf.Max(b.y,c.y))<-.008f ||
                           Mathf.Min(a.y,Mathf.Min(b.y,c.y))>.14f)continue;
                        if(a.z>b.z)(a,b)=(b,a);
                        if(b.z>c.z)(b,c)=(c,b);
                        if(a.z>b.z)(a,b)=(b,a);
                        int first=Mathf.Max(0,Mathf.CeilToInt((a.z-KwZ)*KwRate-.5f));
                        int end=Mathf.Min(KwHeight,Mathf.CeilToInt((c.z-KwZ)*KwRate-.5f));
                        int split=Mathf.CeilToInt((b.z-KwZ)*KwRate-.5f);
                        for(int y=first;y<end;y++)
                        {
                            float z=KwZ+(y+.5f)/KwRate;
                            float u=Edge(a,c,z),v=y<split?Edge(a,b,z):Edge(b,c,z);
                            int left=Mathf.Max(0,Mathf.CeilToInt(Mathf.Min(u,v)));
                            int right=Mathf.Min(KwWidth,Mathf.CeilToInt(Mathf.Max(u,v)));
                            if(left<right)NativeArray<byte>.Copy(row,0,pixels,y*KwWidth+left,right-left);
                        }
                    }
                }
            }
        }
        map.Apply(false,true);
        return map;

        static void FillRow(NativeArray<byte> row,byte value)
        {
            for(int i=0;i<row.Length;i++)row[i]=value;
        }
        static float Edge(V a,V b,float z) =>
            (a.x-KwX+(z-a.z)*(b.x-a.x)/(b.z-a.z))*KwRate-.5f;
    }

    struct KwLeaf
    {
        public V offset;
        public Color32 colour;
        public V root; // local x,z and repeat interval
    }

    Mesh KawasakiGrassPatch()
    {
        const int fine=144,broad=116,count=3*(fine*fine*4+broad*broad*3);
        var mesh=Own(new Mesh{name="Kawasaki nested grass ribbons"});
        var buffers=Mesh.AllocateWritableMeshData(1);
        var data=buffers[0];
        data.SetVertexBufferParams(count,new VertexAttributeDescriptor(VertexAttribute.Position),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,3));
        var leaves=data.GetVertexData<KwLeaf>();
        data.SetIndexBufferParams(count,IndexFormat.UInt32);
        var indices=data.GetIndexData<uint>();
        for(int i=0;i<count;i++)indices[i]=(uint)i;
        int current=0;
        var rng=new System.Random(10103);
        Layer(fine,4,12.75f,true);
        Layer(broad,3,25,false);
        const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
        // The vertex stream contains root-relative offsets. Supply the full
        // planted bounds explicitly for both mesh and submesh culling.
        float w=(float)KwWidth/KwRate,h=(float)KwHeight/KwRate;
        var planted=new Bounds(new V(KwX+w*.5f,0,KwZ+h*.5f),new V(w,.38f,h));
        data.subMeshCount=1;
        data.SetSubMesh(0,new SubMeshDescriptor(0,count){vertexCount=count,bounds=planted},flags);
        Mesh.ApplyAndDisposeWritableMeshData(buffers,mesh,flags);
        mesh.bounds=planted;
        mesh.UploadMeshData(true);
        return mesh;

        float Rand()=>(float)rng.NextDouble();
        void Layer(int cells,int blades,float period,bool shortLeaf)
        {
            float pitch=period/cells;
            for(int z=0;z<cells;z++)
            for(int x=0;x<cells;x++)
            {
                float px=(x+Rand())*pitch,pz=(z+Rand())*pitch;
                float phi=Rand()*6.2831853f;
                float age=Rand();
                for(int j=0;j<blades;j++)
                {
                    phi+=2.4f+.44f*(Rand()-.5f);
                    float a=Mathf.Cos(phi),b=Mathf.Sin(phi);
                    float h=(.048f+.043f*Rand())*(shortLeaf?.78f:1f);
                    float width=(.0042f+.0047f*Rand())*(shortLeaf?.85f:1f);
                    float lean=h*(.27f+.62f*Rand());
                    float spread=(.14f+.37f*Rand())*Mathf.Min(.095f,pitch);
                    var root=new V(px+a*spread,pz+b*spread,period);
                    var side=new V(-b*width,0,a*width);
                    var dark=new Color32((byte)(69+age*19),(byte)(108+age*14),51,0);
                    var light=new Color32((byte)(124+age*39),(byte)(163+Rand()*21),(byte)(65+age*19),255);
                    leaves[current++]=new KwLeaf{offset=V.down*.002f-side,root=root,colour=dark};
                    leaves[current++]=new KwLeaf{offset=V.down*.002f+side,root=root,colour=dark};
                    leaves[current++]=new KwLeaf{offset=new V(a*lean,h,b*lean),root=root,colour=light};
                }
            }
        }
    }
}

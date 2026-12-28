using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// HanshinBlender.py exports metre-space interleaved streams. Surface flags are
// per face, so the private PhysX world uses precisely the visible deck tops.
internal sealed partial class HanshinArchitecture {
    internal bool Nigawa { get; private set; }
    internal int FieldSections,FieldTreads,FieldWalls;
    internal Texture2D GroveLight { get; private set; }
    internal Texture2D ApronLight { get; private set; }
    internal Texture2D Roof { get; private set; }
    readonly List<(MeshRenderer renderer,float range2)> fieldDetail=new List<(MeshRenderer,float)>();
    static readonly VertexAttributeDescriptor[] Layout={
        new VertexAttributeDescriptor(VertexAttribute.Position),
        new VertexAttributeDescriptor(VertexAttribute.Normal),
        new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4)
    };
    // Red channel of the same height atlas used for shelter in the rain and snow passes.
    byte[] shelter;
    internal bool Sheltered(V head){
        if(Yodo)return KyotoCover(head,false)>.5f;
        if(Fuchu||ChukyoField||KawasakiField)return FuchuCover(head,false)>.5f;
        if(!Nigawa||shelter==null)return false;
        int x=Mathf.FloorToInt((head.x+60)*2048/768),z=Mathf.FloorToInt((head.z+40)*2);
        return (uint)x<2048&&(uint)z<1024?shelter[z*2048+x]*.2f-7f>head.y+.34f:BeyondAtlas(head);
    }
    // Sample a tent-filtered patch around the head, not the camera. Keep the
    // rain particle test above binary but let the skin cross a soffit smoothly.
    internal float FaceCover(V head){
        if(Yodo)return KyotoCover(head,true);
        if(Fuchu||ChukyoField||KawasakiField)return FuchuCover(head,true);
        if(!Nigawa||shelter==null)return 0;
        float x=(head.x+60)*(2048f/768)-.5f,z=(head.z+40)*2-.5f;
        int ix=Mathf.FloorToInt(x),iz=Mathf.FloorToInt(z);
        if(ix< -2||ix>2048||iz< -2||iz>1024)return BeyondAtlas(head)?1:0;
        float sum=0,threshold=(head.y+.34f+7f)*5f;
        for(int j=iz-1;j<=iz+2;j++){
            if((uint)j>=1024)continue;
            float w=2-Mathf.Abs(z-j);
            for(int i=ix-1;i<=ix+2;i++)
                if((uint)i<2048&&shelter[j*2048+i]>threshold)
                    sum+=w*(2-Mathf.Abs(x-i));
        }
        return Mathf.SmoothStep(0,1,sum/16);
    }
    void UpdateField(V eye){
        foreach(var pair in fieldDetail){
            var r=pair.renderer;if(!r)continue;
            float dist=r.bounds.SqrDistance(eye);
            bool show=dist<pair.range2*(r.enabled?1.08f:1);
            if(show!=r.enabled)r.enabled=show;
        }
    }
    static byte[] Bytes(BinaryReader r,int size){
        if(size<0||size>48000000)throw new InvalidDataException("Hanshin chunk length");
        var data=r.ReadBytes(size);
        if(data.Length!=size)throw new EndOfStreamException();
        return data;
    }
    void ReadPhysical(BinaryReader r,string label,string group,bool floor){
        int count=r.ReadInt32(),indices=r.ReadInt32();
        if(count==0&&indices==0)return;
        var mesh=Own(new Mesh{name=label+(floor?" floors":" solids"),indexFormat=IndexFormat.UInt32});
        mesh.SetVertexBufferParams(count,new VertexAttributeDescriptor(VertexAttribute.Position));
        mesh.SetVertexBufferData(Bytes(r,count*12),0,0,count*12);
        var raw=Bytes(r,indices*4);
        if(!floor&&group==GateSkin)raw=ClearGate(raw,group,true);
        indices=raw.Length/4;
        var ix=new int[indices];Buffer.BlockCopy(raw,0,ix,0,indices*4);
        mesh.SetTriangles(ix,0,true);
        WalkMeshes.Add((mesh,floor));
        if(floor)FieldTreads+=indices/3;else FieldWalls+=indices/3;
    }
    static BinaryReader Open(TextAsset file) => new BinaryReader(
        new GZipStream(new MemoryStream(file.bytes,false),CompressionMode.Decompress),Encoding.UTF8);
    void LoadNigawa(){
        if(!SeamsEnabled || Array.IndexOf(Environment.GetCommandLineArgs(),"-hanshin-field-baseline")>=0)return;
        var file=Resources.Load<TextAsset>("HanshinNigawa");
        var atlas=Resources.Load<TextAsset>("HanshinCanopy");
        if(!file||!atlas){Debug.LogWarning("[HanshinNigawa] field files absent, retaining previous stage");return;}
        using(var r=Open(atlas)){
            Roof=Own(new Texture2D(2048,1024,TextureFormat.RGBA32,false,true){
                name="Hanshin covered surfaces and sun depths",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear});
            var depth=Bytes(r,2048*1024*4);OpenCourtSky(depth);shelter=new byte[2048*1024];
            for(int i=0;i<shelter.Length;i++)shelter[i]=depth[4*i];
            Roof.LoadRawTextureData(depth);Roof.Apply(false,true);
            mat.SetTexture("_FieldDepth",Roof);mat.SetFloat("_FieldActive",1);
        }
        var grove=Resources.Load<TextAsset>("HanshinGroveLight");
        if(grove){
            using(var r=Open(grove)){
                GroveLight=Own(new Texture2D(2048,1024,TextureFormat.RGBA32,false,true){
                    name="Hanshin grove shadows",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear});
                GroveLight.LoadRawTextureData(Bytes(r,2048*1024*4));
                GroveLight.Apply(false,true);
            }
            Resources.UnloadAsset(grove);
        }
        var apron=Resources.Load<TextAsset>("HanshinApronLight");
        if(apron){
            using(var r=Open(apron)){
                ApronLight=Own(new Texture2D(4096,1024,TextureFormat.RGBA32,false,true){
                    name="Hanshin apron visibility and elevation",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear});
                ApronLight.LoadRawTextureData(Bytes(r,4096*1024*4));ApronLight.Apply(false,true);
            }
            Resources.UnloadAsset(apron);
        }
        var contact=Resources.Load<TextAsset>("HanshinStandOcclusion");
        if(contact){
            using(var r=Open(contact)){
                var mask=Own(new Texture2D(4096,3840,TextureFormat.R8,false,true){
                    name="Hanshin interior contact shadows",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear});
                mask.LoadRawTextureData(Bytes(r,4096*3840));mask.Apply(false,true);
                mat.SetTexture("_StandOcclusion",mask);
            }
            Resources.UnloadAsset(contact);
        }else mat.SetTexture("_StandOcclusion",Texture2D.blackTexture);
        var lamps=Resources.Load<TextAsset>("HanshinInteriorLight");
        if(lamps){
            using(var r=Open(lamps)){
                var map=Own(new Texture2D(1600,1536,TextureFormat.RGBA32,false,true){
                    name="Hanshin six-storey diffuse and luminous ceilings",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear});
                map.LoadRawTextureData(Bytes(r,1600*1536*4));map.Apply(false,true);
                mat.SetTexture("_InteriorLight",map);
            }
            Resources.UnloadAsset(lamps);
        }else mat.SetTexture("_InteriorLight",Texture2D.blackTexture);
        ReadDistrict(file,null);
        HorseLayer(null);
        Resources.UnloadAsset(file);Resources.UnloadAsset(atlas);
        Nigawa=true;
        Debug.Log($"[HanshinNigawa] loaded {FieldSections} sections, physical floor={FieldTreads}, solid={FieldWalls}, LOD={fieldDetail.Count}");
    }
    void ReadDistrict(TextAsset file,Material tokyoGlass,bool overlay=false){
        using(var r=Open(file)){
            if(Encoding.ASCII.GetString(Bytes(r,4))!="HNG2")throw new InvalidDataException("Hanshin field revision");
            int count=r.ReadInt32();
            if(count<1||count>1024)throw new InvalidDataException("Hanshin section count");
            for(int i=0;i<count;i++){
                int nameLength=r.ReadInt32(),limit=r.ReadInt32(),nv=r.ReadInt32(),ni=r.ReadInt32();
                r.ReadInt32(); // authoring vertex count before hard-edge split
                string group=Encoding.UTF8.GetString(Bytes(r,nameLength));
                // The updated parade court replaces all three streams,
                // including both the walkable top and solid underside.
                if(!overlay&&Fuchu&&ParadeLayer(group)){
                    Bytes(r,nv*28+ni*4);
                    for(int k=0;k<2;k++){
                        int v=r.ReadInt32(),n=r.ReadInt32();Bytes(r,v*12+n*4);
                    }
                    continue;
                }
                string label=KawasakiField?"Kawasaki | "+group:Yodo?"Kyoto | "+group:ChukyoField?"Chukyo | "+group:tokyoGlass?"Tokyo | "+group:(group[1]<='5'&&limit==0?"Hanshin Nigawa ":"Hanshin District ")+group;
                var mesh=Own(new Mesh{name=label});
                mesh.SetVertexBufferParams(nv,Layout);
                mesh.SetVertexBufferData(Bytes(r,nv*28),0,0,nv*28);
                var indexData=ClearGate(Bytes(r,ni*4),group,false);
                ni=indexData.Length/4;
                mesh.SetIndexBufferParams(ni,IndexFormat.UInt32);
                mesh.SetIndexBufferData(indexData,0,0,ni*4);
                mesh.subMeshCount=1;mesh.SetSubMesh(0,new SubMeshDescriptor(0,ni));
                mesh.RecalculateBounds();mesh.UploadMeshData(true);
                var go=new GameObject(label);go.transform.SetParent(transform,false);
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var rend=go.AddComponent<MeshRenderer>();rend.sharedMaterial=tokyoGlass&&group.StartsWith(KawasakiField?"K03 | Glass":Yodo?"03 Kyoto | Glass":"03 Tokyo | Glass",StringComparison.Ordinal)?tokyoGlass:mat;
                rend.shadowCastingMode=ShadowCastingMode.Off;rend.receiveShadows=false;
                if(limit>0)fieldDetail.Add((rend,limit*limit));
                ReadPhysical(r,label,group,true);ReadPhysical(r,label,group,false);
                Tris+=ni/3;FieldSections++;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class HanshinDetail {
    // Binding and the original renderer and mesh references share the existing
    // Tokyo rollback path. No source mesh is modified in place.
    Binding chukyoLayout;
    internal (string zh,string en,V point,float heading)[] ChukyoStandStops() =>
        chukyoLayout.places.Select(p=>(p.zh,p.en,new V(p.x,p.y,p.z),p.heading)).ToArray();

    internal void TrimChukyoStand(Transform root){
        var file=Resources.Load<TextAsset>("Chukyo/Stand/Binding");
        if(!file)throw new InvalidDataException("Chukyo stand binding missing");
        try{chukyoLayout=JsonUtility.FromJson<Binding>(file.text);}
        finally{Resources.UnloadAsset(file);}
        var surfaces=root.GetComponentsInChildren<MeshFilter>(true);
        foreach(var cut in chukyoLayout.trim){
            var f=surfaces.Single(a=>a.name==cut.mesh);
            var m=f.sharedMesh;
            if(!m||!m.isReadable||m.subMeshCount!=1||m.GetIndexCount(0)!=3*cut.count)
                throw new InvalidDataException("Changed Chukyo stand topology "+cut.mesh);
            var source=m.triangles;
            var keep=new List<int>(source.Length);
            int first=0;
            for(int i=0;i<cut.spans.Length;i+=2){
                int lo=cut.spans[i],hi=cut.spans[i+1];
                if(lo<first||hi<lo||hi>=cut.count)throw new InvalidDataException("Invalid Chukyo trim "+cut.mesh);
                for(int k=first*3;k<lo*3;k++)keep.Add(source[k]);
                first=hi+1;
            }
            for(int k=first*3;k<source.Length;k++)keep.Add(source[k]);
            var copy=Own(Instantiate(m));copy.name=m.name+" Chukyo retained";
            copy.SetTriangles(keep,0);
            fuchuBase.Add((f,m));f.sharedMesh=copy;
        }
        foreach(var f in surfaces){
            if(!f.name.StartsWith("audience",StringComparison.Ordinal))continue;
            var r=f.GetComponent<Renderer>();
            if(r&&r.enabled){hiddenFuchu.Add((r,true));r.enabled=false;}
        }
    }
}

internal sealed partial class HanshinArchitecture {
    Material chukyoGlass;
    void ChukyoIllumination(){
        var file=Resources.Load<TextAsset>("Chukyo/Stand/Lights");
        if(!file)throw new InvalidDataException("Chukyo illumination data");
        try{
            using(var stream=Open(file)){
                if(stream.ReadInt32()!=0x314b4843)throw new InvalidDataException("Chukyo light grid");
                var origin=new Vector4(stream.ReadSingle(),stream.ReadSingle(),stream.ReadSingle(),0);
                var axis=new Vector4(stream.ReadSingle(),stream.ReadSingle(),1,0);
                var field=Own(new Texture3D(512,148,104,TextureFormat.RGBA32,false){
                    name="Chukyo volume lighting",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear});
                field.SetPixelData(Bytes(stream,512*148*104*4),0);
                field.Apply(false,true);
                mat.SetVector("_ChukyoStandFrame",axis);
                mat.SetVector("_ChukyoStandOrigin",origin);
                mat.SetTexture("_FuchuLux",field);
                mat.SetTexture("_FuchuWalkway",Texture2D.blackTexture);
            }
        }finally{Resources.UnloadAsset(file);}
    }
    // Below the slab behind the closed B1 gallery glass. The pane itself
    // already supplies the solid boundary. Keep the ramp mouth unobstructed.
    void ChukyoRampPlinth(){
        var s=new Sector();
        var x=new V(.9961947f,0,.08715574f);
        var n=new V(-x.z,0,x.x);
        var origin=new V(-131.970057f,0,62.736784f)+n*63.77f;
        V Foot(float u)=>origin+x*u-Y*4.08f;
        V Edge(float u)=>origin+x*u+Y*(-4.055f+4.145f*(u-7)/38);
        s.view.Quad(Foot(9.99f),Foot(23.01f),Edge(23.01f),Edge(9.99f),Color(0xcdcac2,7),-n);
        Flush("Chukyo | B1 ramp plinth",s);
    }
    internal void LoadChukyoStand(){
        var shader=Resources.Load<Shader>("HanshinArchitecture");
        var glass=Resources.Load<Shader>("HanshinViewingGlass");
        if(!shader||!shader.isSupported||!glass||!glass.isSupported)
            throw new InvalidDataException("Chukyo stand shader unsupported");
        mat=Own(new Material(shader));
        mat.EnableKeyword("CHUKYO_SURFACES");
        ChukyoFinishes.Bind(mat,false);
        mat.SetTexture("_ChukyoTimber",Resources.Load<Texture2D>("SapporoStudy/japanese_cedar_planks_diff_1k"));
        chukyoGlass=Own(new Material(glass));
        var district=Resources.Load<TextAsset>("Chukyo/Stand/District");
        var cover=Resources.Load<TextAsset>("Chukyo/Stand/Cover");
        try{
            if(!district||!cover)throw new InvalidDataException("Chukyo stand assets missing");
            using(var r=Open(cover)){
                var tex=Bytes(r,MapWidth*MapHeight*4);
                AddChukyoShelter(tex);
                shelter=new byte[MapWidth*MapHeight];
                for(int i=0;i<shelter.Length;i++)shelter[i]=tex[i*4];
                Roof=Own(new Texture2D(MapWidth,MapHeight,TextureFormat.RGBA32,false,true){
                    name="Chukyo shelter and directional depths",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear});
                Roof.LoadRawTextureData(tex);Roof.Apply(false,true);
                mat.SetTexture("_FieldDepth",Roof);mat.SetFloat("_FieldActive",2);
            }
            ChukyoIllumination();
            ReadDistrict(district,chukyoGlass,true);
            ChukyoRampPlinth();
            Debug.Log($"[ChukyoStand] groups={FieldSections} floors={FieldTreads} walls={FieldWalls} tri={Tris}");
        }finally{
            if(district)Resources.UnloadAsset(district);
            if(cover)Resources.UnloadAsset(cover);
        }
    }
}

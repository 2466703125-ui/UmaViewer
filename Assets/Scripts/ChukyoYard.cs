using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// The local Player keeps the original support mesh, including all six ramp mouths.
// This visual copy follows its triangle planes and only profiles the hardware lips.
internal sealed partial class HanshinDetail
{
    internal static bool ChukyoLawn(Vector2 uv)
    {
        float u=uv.x*2048, v=(1-uv.y)*2048;
        return u>285 && u<407 && v>1784 && v<1905;
    }
    static int ChukyoFinish(Vector2 uv,V normal)
    {
        if(Mathf.Abs(normal.y)<.7f) return 8;
        float u=uv.x*2048,v=(1-uv.y)*2048;
        if(ChukyoLawn(uv)) return 1;
        if(u>698 && u<1023 && v>1125 && v<1267) return 2;
        if(u>1872 && v>850 && v<1030) return 3;
        if(u>1574 && u<1681 && v>850 && v<1030) return 4;
        if(u>1678 && u<1874 && v>850 && v<1030) return 5;
        if(u>1027 && u<1436 && v>1808) return 6;
        if(u<223 && v<780) return 7;
        return 0;
    }

    // The six ramps have their own islands, including two pieces of one
    // ramp in separate meshes. Classify whole faces, never an albedo sample.
    // UV.w 0 and 1 are reserved for the flat skin and raised edges.
    static int RampIsland(Vector2 centre)
    {
        float u=centre.x*2048, v=(1-centre.y)*2048;
        if(u>=1331.12f && u<=1363.23f && v>=319.24f && v<=421.85f) return 2;
        if(u>=197.68f && u<=212.66f && v>=689.74f && v<=730.81f) return 3;
        if(u>=33.07f && u<=48.23f && v>=233.91f && v<=360.14f) return 4;
        if(u>=158.37f && u<=172.31f && v>=663.22f && v<=746.82f) return 5;
        if(u>=1316.15f && u<=1423.46f && v>=895.08f && v<=934.60f) return 6;
        if(u>=1427.97f && u<=1535.29f && v>=975.77f && v<=1017.55f) return 7;
        return 0;
    }

    struct VergePoint
    {
        internal V p;
        internal Vector2 uv;
        internal VergePoint(V point,Vector2 coord){p=point;uv=coord;}
        internal float Row=>(1-uv.y)*2048;
    }
    // Clip raised edges in the surveyed strip's transverse coordinates. This keeps
    // the mitres joined even around the curved and downhill parts of the course.
    static void ClipVerge(List<VergePoint> input,List<VergePoint> output,float row,bool upper)
    {
        output.Clear();
        if(input.Count==0)return;
        var last=input[input.Count-1];
        bool keepLast=upper?last.Row>=row:last.Row<=row;
        foreach(var item in input){
            bool keep=upper?item.Row>=row:item.Row<=row;
            if(keep!=keepLast){
                float t=(row-last.Row)/(item.Row-last.Row);
                output.Add(new VergePoint(V.Lerp(last.p,item.p,t),Vector2.Lerp(last.uv,item.uv,t)));
            }
            if(keep)output.Add(item);
            last=item;keepLast=keep;
        }
    }
    void ChukyoPaving(MeshFilter[] all)
    {
        var shader=Resources.Load<Shader>("ChukyoPaving");
        if(!shader||!shader.isSupported)throw new InvalidDataException("Chukyo paving shader");
        var mat=Own(new Material(shader){name="Chukyo | promenade, lawns and utility lanes"});
        ChukyoFinishes.Bind(mat);
        Texture2D Field(string key,TextureFormat format,int channels){
            var field=Resources.Load<TextAsset>("Chukyo/Paving/"+key);
            if(!field)throw new InvalidDataException("Chukyo apron occlusion data");
            var contact=Own(new Texture2D(4096,2048,format,true,true){
                wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Trilinear,anisoLevel=2});
            try{
                using(var r=new BinaryReader(new GZipStream(new MemoryStream(field.bytes),CompressionMode.Decompress))){
                    var bytes=r.ReadBytes(4096*2048*channels);
                    if(bytes.Length!=4096*2048*channels)throw new InvalidDataException("Short Chukyo apron field");
                    contact.SetPixelData(bytes,0);contact.Apply(true,true);
                }
            }finally{Resources.UnloadAsset(field);}
            return contact;
        }
        mat.SetTexture("_Occlusion",Field("Shade",TextureFormat.RG16,2));
        mat.SetTexture("_MeadowRim",Field("MeadowRim",TextureFormat.R8,1));
        int[] faces=new int[9], ramps=new int[6];
        int cuts=0,meshes=0,yard=0;
        float[] edges={1134.4f,1134.72f,1135.12f,1135.42f,1146.58f,1146.88f,1147.28f,1147.6f,1253.6f,1254.0f,1254.35f,1263.56f,1264.06f};
        float[] heights={.0004f,.009f,.009f,.002f,.002f,.009f,.009f,.0004f,.0004f,.006f,.011f,.011f,.0004f};
        foreach(var f in all){
            if(f.name!="base_lm00" && f.name!="base_lm01")continue;
            var src=f.sharedMesh;
            var original=f.GetComponent<MeshRenderer>();
            if(!src||!src.isReadable||!original||!original.sharedMaterial.mainTexture)
                throw new InvalidDataException("Missing Chukyo apron source");
            mat.SetTexture("_BaseMap",original.sharedMaterial.mainTexture);
            var v=src.vertices;var uv=src.uv;var idx=src.triangles;
            var pos=new List<V>();var st=new List<Vector4>();var indices=new List<int>();
            var tri=new List<VergePoint>(3);var tmp=new List<VergePoint>(6);var segment=new List<VergePoint>(6);
            var mx=f.transform.localToWorldMatrix;
            var local=transform.worldToLocalMatrix;
            for(int k=0;k<idx.Length;k+=3){
                tri.Clear();
                for(int j=0;j<3;j++){
                    int id=idx[k+j];
                    tri.Add(new VergePoint(mx.MultiplyPoint3x4(v[id]),uv[id]));
                }
                var a=tri[0];var b=tri[1];var c=tri[2];
                V normal=V.Cross(b.p-a.p,c.p-a.p);
                if(normal.sqrMagnitude<1e-14f)continue;
                Vector2 centre=(a.uv+b.uv+c.uv)/3;
                int type=ChukyoFinish(centre,normal.normalized);
                int island=type==8?0:RampIsland(centre);
                if(island>0)ramps[island-2]++;
                else if(type==7 && f.name=="base_lm00"){
                    float u=centre.x*2048,vRow=(1-centre.y)*2048;
                    if(u>40 && u<166 && vRow>251 && vRow<371){island=8;yard++;}
                }
                faces[type]++;
                int start=pos.Count;
                foreach(var t in tri){
                    pos.Add(local.MultiplyPoint3x4(t.p));
                    st.Add(new Vector4(t.uv.x,t.uv.y,type,island));
                }
                indices.Add(start);indices.Add(start+1);indices.Add(start+2);
                if(type!=2)continue;
                for(int j=1;j<edges.Length;j++){
                    if(j==8)continue;
                    ClipVerge(tri,tmp,edges[j-1],true);
                    ClipVerge(tmp,segment,edges[j],false);
                    if(segment.Count<3)continue;
                    start=pos.Count;
                    foreach(var t in segment){
                        float mix=Mathf.InverseLerp(edges[j-1],edges[j],t.Row);
                        V p=t.p+V.up*Mathf.Lerp(heights[j-1],heights[j],mix);
                        pos.Add(local.MultiplyPoint3x4(p));
                        st.Add(new Vector4(t.uv.x,t.uv.y,type,1));
                    }
                    for(int i=2;i<segment.Count;i++){
                        indices.Add(start);indices.Add(start+i-1);indices.Add(start+i);cuts++;
                    }
                }
            }
            var copy=Own(new Mesh{name="Chukyo paving profiles "+f.name,indexFormat=IndexFormat.UInt32});
            copy.SetVertices(pos);copy.SetUVs(0,st);copy.SetTriangles(indices,0);copy.UploadMeshData(true);
            var go=new GameObject("Chukyo | Ground "+f.name);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=copy;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            HideChukyo(original);meshes++;
        }
        if(meshes!=2||yard!=36||faces[1]<200||faces[2]<200)throw new InvalidDataException("Chukyo site UV classification changed");
        int[] expected={9,7,3,2,4,6};
        for(int i=0;i<ramps.Length;i++)if(ramps[i]!=expected[i])
            throw new InvalidDataException($"Chukyo ramp {i} changed, found {ramps[i]} faces");
        Debug.Log("[ChukyoPaving] yard="+yard+" ramps="+string.Join("/",ramps)+", original groups="+string.Join("/",faces)+" bevel faces="+cuts);
    }
}

internal static class ChukyoFinishes
{
    internal static void Bind(Material mat,bool all=true)
    {
        void Layers(string key,string file){
            string[] suffix={"diff","nor_gl","arm"};
            for(int i=0;i<3;i++){
                string path="Chukyo/Paving/"+file+"_"+suffix[i]+"_2k";
                var map=Resources.Load<Texture2D>(path);
                if(!map)throw new InvalidDataException("Missing Chukyo detail material "+path);
                mat.SetTexture(key+i,map);
            }
        }
        Layers("_Aggregate","concrete_floor_02");
        if(!all)return;
        Layers("_Grass","leafy_grass");
        Layers("_Asphalt","asphalt_02");
        mat.SetTexture("_Sand",Resources.Load<Texture2D>("SapporoStudy/raked_dirt_diff_1k"));
    }
}

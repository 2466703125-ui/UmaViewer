#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Isolated render regression: no game DB, network, music, keys or downloaded mesh.
// The skinned, clothed training mannequin is generated here, never a replacement player model.
public static class SapporoRunnerWeatherProof
{
    const int W=400,H=500;
    static readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
    static readonly Color back=new Color(.19f,.245f,.32f);
    static T Own<T>(T o) where T:UnityEngine.Object{owned.Add(o);return o;}
    static SkinnedMeshRenderer Part(Transform model,string label,Vector3 pos,Vector3 size,Color color,float zAngle=0)
    {
        var proto=GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var mesh=Own(UnityEngine.Object.Instantiate(proto.GetComponent<MeshFilter>().sharedMesh));
        UnityEngine.Object.DestroyImmediate(proto);
        var anchor=new GameObject(label+" joint").transform;anchor.SetParent(model,false);anchor.localPosition=pos;
        anchor.localRotation=Quaternion.Euler(0,0,zAngle);anchor.localScale=size;
        var node=new GameObject(label);node.transform.SetParent(model,false);
        var skin=node.AddComponent<SkinnedMeshRenderer>();
        var weights=new BoneWeight[mesh.vertexCount];
        for(int i=0;i<weights.Length;i++) weights[i]=new BoneWeight{boneIndex0=0,weight0=1};
        // Vertex coordinates are in anchor's normalized ellipsoid space; mesh bind is identity.
        mesh.bindposes=new[]{Matrix4x4.identity};mesh.boneWeights=weights;mesh.RecalculateBounds();
        skin.sharedMesh=mesh;skin.bones=new[]{anchor};skin.rootBone=anchor;skin.updateWhenOffscreen=true;
        skin.localBounds=new Bounds(Vector3.up,new Vector3(3,3,3));
        var m=Own(new Material(Shader.Find("Universal Render Pipeline/Lit")));
        m.name=label;m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.12f);
        skin.sharedMaterial=m;return skin;
    }
    // Optional local comparison only; never writes or redistributes the user's PMX.
    // Use its bind-pose vertices, default-visible materials and original PNG maps.
    static void LocalModel(Transform root,string path)
    {
        var model=LibMMD.Reader.ModelReader.LoadMmdModel(path,new LibMMD.Reader.ModelConfig{GlobalToonPath=""});
        var low=model.Vertices.Min(v=>v.Coordinate.y);var high=model.Vertices.Max(v=>v.Coordinate.y);
        float scale=1.90f/(high-low);
        var mesh=Own(new Mesh{name="Local PMX in bind pose",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32});
        mesh.vertices=model.Vertices.Select(v=>(v.Coordinate-new Vector3(0,low,0))*scale).ToArray();
        mesh.normals=model.Vertices.Select(v=>v.Normal.normalized).ToArray();
        mesh.uv=model.Vertices.Select(v=>new Vector2(v.UvCoordinate.x,1-v.UvCoordinate.y)).ToArray();
        var weights=new BoneWeight[mesh.vertexCount];for(int i=0;i<weights.Length;i++)weights[i]=new BoneWeight{weight0=1};
        mesh.boneWeights=weights;mesh.bindposes=new[]{Matrix4x4.identity};
        var r=root.gameObject.AddComponent<SkinnedMeshRenderer>();r.bones=new[]{root};r.rootBone=root;r.sharedMesh=mesh;
        var allowed=model.Parts.Where(p=>p.Material.DiffuseColor.a>.05f && p.TriangleIndexNum>0).ToArray();
        mesh.subMeshCount=allowed.Length;var mats=new Material[allowed.Length];var cache=new Dictionary<string,Texture2D>();
        var baseDir=Path.GetFullPath(Path.GetDirectoryName(path))+Path.DirectorySeparatorChar;
        for(int i=0;i<allowed.Length;i++)
        {
            var p=allowed[i];var sm=p.Material;
            var m=Own(new Material(Shader.Find("Universal Render Pipeline/Unlit")));m.name=sm.Name+" "+sm.NameEn;
            m.SetFloat("_Cull",sm.DrawDoubleFace?0:2);m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.42f);
            m.EnableKeyword("_ALPHATEST_ON");m.renderQueue=2450;
            m.SetColor("_BaseColor",new Color(.86f,.86f,.86f,sm.DiffuseColor.a));
            m.SetFloat("_Smoothness",.07f);var rel=sm.Texture?.TexturePath;
            if(!string.IsNullOrEmpty(rel) && !Path.IsPathRooted(rel))
            {
                var f=Path.GetFullPath(Path.Combine(baseDir,rel));
                if(f.StartsWith(baseDir,StringComparison.OrdinalIgnoreCase) && f.EndsWith(".png",StringComparison.OrdinalIgnoreCase) && File.Exists(f))
                {
                    if(!cache.TryGetValue(f,out var tex)){tex=Own(new Texture2D(2,2,TextureFormat.RGBA32,true));
                        if(!tex.LoadImage(File.ReadAllBytes(f)))throw new Exception("Failed to read authorized PMX PNG");cache.Add(f,tex);}
                    m.SetTexture("_BaseMap",tex);
                }
            }
            var tris=new int[p.TriangleIndexNum];Array.Copy(model.TriangleIndexes,p.BaseShift,tris,0,tris.Length);
            mesh.SetTriangles(tris,i,false);mats[i]=m;
        }
        mesh.RecalculateBounds();r.sharedMaterials=mats;r.localBounds=mesh.bounds;
        Debug.Log("[RunnerWeather] Local bind-pose model: "+model.Name+"; visible submeshes="+mats.Length+"; mapped PNGs="+cache.Count);
    }
    static Color32[] Capture(Camera cam,string dir,string name)
    {
        cam.Render();
        var before=RenderTexture.active;RenderTexture.active=cam.targetTexture;
        var tex=new Texture2D(W,H,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,W,H),0,0);tex.Apply();
        var pixels=tex.GetPixels32();File.WriteAllBytes(Path.Combine(dir,name+".png"),tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);RenderTexture.active=before;return pixels;
    }
    static int Pixels(Color32[] a,Color32[] b,int lo=0,int hi=H)
    {
        int count=0;for(int i=W*lo;i<W*hi;i++)if(Math.Abs(a[i].r-b[i].r)+Math.Abs(a[i].g-b[i].g)+Math.Abs(a[i].b-b[i].b)>6)count++;
        return count;
    }
    static void Test(bool ok,string message){if(!ok)throw new Exception("Runner weather proof failed: "+message);}
    public static void Run()
    {
        var dir=Directory.CreateDirectory(Path.GetFullPath(Path.Combine(Application.dataPath,"../../Sapporo-CharacterWeather-QA"))).FullName;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Proof mannequin").transform;
        var args=Environment.GetCommandLineArgs();int ix=Array.IndexOf(args,"-proof-pmx");
        bool local=ix>=0 && ix+1<args.Length;
        if(local){dir=Directory.CreateDirectory(Path.Combine(dir,"Neo-PMX")).FullName;LocalModel(root,args[ix+1]);}
        else {
        var navy=new Color(.25f,.39f,.55f);var sky=new Color(.61f,.72f,.75f);
        var red=new Color(.62f,.27f,.21f);var shoe=new Color(.83f,.77f,.68f);
        Part(root,"track jacket",new Vector3(0,1.12f,0),new Vector3(.53f,.64f,.31f),sky);
        Part(root,"shorts",new Vector3(0,.83f,0),new Vector3(.51f,.28f,.31f),navy);
        Part(root,"hair helmet",new Vector3(0,1.64f,0),new Vector3(.39f,.42f,.35f),navy);
        Part(root,"face visor",new Vector3(0,1.64f,-.16f),new Vector3(.32f,.15f,.063f),red);
        for(int i=-1;i<2;i+=2)
        {
            Part(root,"sleeve"+i,new Vector3(i*.31f,1.13f,0),new Vector3(.17f,.49f,.16f),sky,i*16);
            Part(root,"glove"+i,new Vector3(i*.37f,.92f,-.03f),new Vector3(.15f,.19f,.17f),navy,i*12);
            Part(root,"legging"+i,new Vector3(i*.14f,.48f,0),new Vector3(.18f,.67f,.19f),red);
            Part(root,"boot"+i,new Vector3(i*.14f,.13f,-.045f),new Vector3(.21f,.25f,.31f),shoe);
        }
        }
        var cam=new GameObject("proof camera").AddComponent<Camera>();
        cam.transform.position=local?new Vector3(.96f,1.09f,3.5f):new Vector3(.6f,1.09f,-3.5f);cam.transform.LookAt(new Vector3(0,.94f,0));
        cam.orthographic=true;cam.orthographicSize=1.02f;cam.clearFlags=CameraClearFlags.SolidColor;
        cam.backgroundColor=back;cam.nearClipPlane=.05f;cam.farClipPlane=20;cam.allowHDR=false;cam.allowMSAA=false;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;
        var key=new GameObject("key").AddComponent<Light>();key.type=LightType.Directional;
        key.transform.rotation=Quaternion.Euler(32,150,0);key.intensity=1.4f;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.62f,.67f,.73f);
        var rt=Own(new RenderTexture(W,H,24,RenderTextureFormat.ARGB32));rt.antiAliasing=1;rt.Create();cam.targetTexture=rt;
        var coat=new SapporoRunnerWeather(root,cam,1);
        try{
            Test(local?coat.PartCount>0:coat.PartCount==11,"expected 11 visible parts, excluding visor but got "+coat.PartCount);
            for(int k=0;k<4;k++)cam.Render();
            var clear=Capture(cam,dir,"01-clear");
            for(int n=0;n<120;n++)coat.State.Advance(2,1f/60,0,1);
            Test(coat.State.Wet==1 && coat.State.Mud==0,"rain at rest");
            var rain=Capture(cam,dir,"02-rain-stationary");
            for(int n=0;n<180;n++)coat.State.Advance(2,1f/60,.095f,1);
            Test(coat.State.Mud>.9f,"wet dirt accumulation");
            var mud=Capture(cam,dir,"03-rain-running");
            int wetPixels=Pixels(clear,rain),mudPixels=Pixels(rain,mud);
            int mudHigh=Pixels(rain,mud,(int)(H*.55f),H);
            Test(wetPixels>400 && mudPixels>150 && mudHigh<50,"visible wet/dirt separation: "+wetPixels+"/"+mudPixels+"/"+mudHigh);
            for(int n=0;n<300;n++)coat.State.Advance(0,1f/60,0,0);
            var reset=Capture(cam,dir,"04-clear-restored");int resetPixels=Pixels(clear,reset);Test(coat.State.Wet==0 && coat.State.Mud==0 && coat.State.Snow==0 && resetPixels<50,"restore original image: "+resetPixels);
            for(int n=0;n<220;n++)coat.State.Advance(3,1f/60,.095f,1);
            var snow=Capture(cam,dir,"05-snow-slush");int snowPixels=Pixels(rain,snow);
            Test(coat.State.Snow==1 && coat.State.Mud>0 && snowPixels>400,"snow/slush separation");
            for(int n=0;n<360;n++)coat.State.Advance(1,1f/60,.095f,1);
            int overcastPixels=Pixels(clear,Capture(cam,dir,"06-overcast-restored"));
            Test(coat.State.Snow==0 && coat.State.Wet==0 && coat.State.Mud==0 && overcastPixels<50,"overcast restore: "+overcastPixels);
            for(int n=0;n<120;n++)coat.State.Advance(2,1f/60,.095f,0);
            Test(coat.State.Mud==0,"paving cannot add mud");
            string report="PASS real URP on "+(local?"user local, fully-clothed Neo Universe PMX bind pose (not the running game models).":"skinned test runner (not a game asset).")+"\nGPU: "+SystemInfo.graphicsDeviceName+
                "\nGraphics API: "+SystemInfo.graphicsDeviceType+"\nEligible mesh slots: "+coat.PartCount+
                "\nChanged pixels (RGB L1 > 6 / "+W*H+"): rain vs clear="+wetPixels+", muddy vs stationary rain="+
                mudPixels+", upper frame mud leakage="+mudHigh+", snow vs rain="+snowPixels+
                "\nRestored clear/overcast pixel differences (>6 RGB L1): "+resetPixels+"/"+overcastPixels+". All effect weights zero.\n";
            File.WriteAllText(Path.Combine(dir,"render-test.txt"),report);Debug.Log(report);
        }finally{
            coat.Dispose();cam.targetTexture=null;rt.Release();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            for(int i=owned.Count-1;i>=0;i--)if(owned[i]) UnityEngine.Object.DestroyImmediate(owned[i]);owned.Clear();
        }
    }
}
#endif

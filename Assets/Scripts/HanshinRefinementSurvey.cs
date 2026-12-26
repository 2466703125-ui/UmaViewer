using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class CourseScene {
    // Internal, explicitly selected baseline survey. Read only local geometry.
    internal IEnumerator HanshinRefinementSurvey(){
        testing=true;
        string folder=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","Refinement");Directory.CreateDirectory(folder);
        bool updated=Environment.GetCommandLineArgs().Contains("-hanshin-refine-after");string prefix=updated?"after-":"before-";
        if(!HanshinNativeActive){Debug.LogError("[RefineSurvey] missing Hanshin");Application.Quit(3);yield break;}
        if(!updated){
        var original=course.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh&&!f.transform.IsChildOf(hanshin.transform)&&!f.transform.IsChildOf(sky.transform)).ToArray();
        string P(V p)=>FormattableString.Invariant($"{p.x:F5},{p.y:F5},{p.z:F5}");
        using(var file=new StreamWriter(Path.Combine(folder,"mesh-inventory.csv"))){
            file.WriteLine("name,parent,mesh,active,centerx,centery,centerz,sizex,sizey,sizez,vcount,submeshes,materials");
            foreach(var f in original){
                var r=f.GetComponent<Renderer>();if(!r)continue;var mesh=f.sharedMesh;
                string family=f.transform.parent?f.transform.parent.name:"";
                string mats=string.Join("|",r.sharedMaterials.Select(m=>m?m.name+"#"+m.shader.name+"#"+m.mainTexture?.name:"null"));
                var bb=r.bounds;
                file.WriteLine($"{f.name},{family},{mesh.name},{r.enabled&&!r.forceRenderingOff&&r.gameObject.activeInHierarchy},{P(bb.center)},{P(bb.size)},{mesh.vertexCount},{mesh.subMeshCount},{mats}");
            }
        }
        foreach(var f in original.Where(f=>f.name.StartsWith("fence0")||f.name.StartsWith("rachi")||f.name=="base04"||f.name=="base01"||f.name=="base02"||f.name=="base03"||f.name=="base_lm00"||f.name=="base_lm01"||f.name.StartsWith("turf_lm")||f.name.StartsWith("dirt_lm"))){
            var mesh=f.sharedMesh;if(!mesh.isReadable)continue;
            var r=f.GetComponent<Renderer>();var verts=mesh.vertices;var uv=mesh.uv;var uv2=mesh.uv2;
            using(var file=new StreamWriter(Path.Combine(folder,f.name+"-triangles.csv"))){
                file.WriteLine("sub,ax,ay,az,au,av,bx,by,bz,bu,bv,cx,cy,cz,cu,cv");
                string Vertex(int i){var a=f.transform.TransformPoint(verts[i]);var t=uv.Length>i?uv[i]:Vector2.zero;return FormattableString.Invariant($"{P(a)},{t.x:F6},{t.y:F6}");}
                for(int s=0;s<mesh.subMeshCount;s++){
                    var ix=mesh.GetTriangles(s);for(int k=0;k<ix.Length;k+=3)file.WriteLine($"{s},{Vertex(ix[k])},{Vertex(ix[k+1])},{Vertex(ix[k+2])}");
                }
            }
            Debug.Log($"[RefineSurvey] {f.name} submeshes={mesh.subMeshCount} bounds={r.bounds} material={string.Join("|",r.sharedMaterials.Select(m=>m?m.name:"null"))}");
            if(f.name=="base04"){
                var textures=r.sharedMaterials.Select(m=>m?m.mainTexture:null).Where(t=>t&&t.dimension==UnityEngine.Rendering.TextureDimension.Tex2D).Distinct().ToArray();
                foreach(var tex in textures){
                    var rt=RenderTexture.GetTemporary(Mathf.Min(tex.width,2048),Mathf.Min(tex.height,2048),0,RenderTextureFormat.ARGB32);
                    var prev=RenderTexture.active;
                    try{Graphics.Blit(tex,rt);RenderTexture.active=rt;
                        var copy=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);copy.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);File.WriteAllBytes(Path.Combine(folder,"atlas-"+tex.name+".png"),copy.EncodeToPNG());Destroy(copy);}
                    finally{RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);}
                }
            }
        }
        }
        if(updated){
            if(!hanshinClimate.RefinedSky||hanshinClimate.GlazingTriangles<100||hanshinClimate.AudienceParts<10){Debug.LogError("[RefineSurvey] missing real refinement");Close();Application.Quit(3);yield break;}
            Debug.Log($"[RefineSurvey] sky={hanshinClimate.RefinedSky}, glass={hanshinClimate.GlazingTriangles}, crowd={hanshinClimate.AudienceParts}");
        }
        foreach(var c in FindObjectsOfType<Canvas>(true))c.enabled=false;
        var canv=FindObjectsOfType<Canvas>(true);
        var frames=new CheckFrames(cam,true);
        void Shot(string label){Place();hanshinClimate.SyncCamera();hanshin.Nature?.UpdateForCamera(cam,true);frames.Draw();var t=frames.Capture();File.WriteAllBytes(Path.Combine(folder,prefix+label+".png"),t.EncodeToPNG());Destroy(t);}
        void Perf(string label){
            // Synchronous actual 1440x810 camera render + readback. Not player FPS.
            for(int k=0;k<4;k++){frames.Draw();var t=frames.Capture();Destroy(t);}
            var samples=new List<double>();for(int k=0;k<15;k++){var sw=System.Diagnostics.Stopwatch.StartNew();frames.Draw();var t=frames.Capture();sw.Stop();Destroy(t);samples.Add(sw.Elapsed.TotalMilliseconds);}
            samples.Sort();Debug.Log($"[RefineSurvey] actual draw/readback {label} median={samples[samples.Count/2]:F2}ms p90={samples[13]:F2}ms");
        }
        try{
            hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);hanshinClimate.SetQuality(2);hanshinClimate.SetAA(0);
            for(int i=0;i<4;i++){HanshinView(i);yield return null;Shot("view"+i);if(i==1)Perf("rail-clear");}
            if(updated){HanshinView(0);hanshinClimate.ShowAudience(true);yield return null;Shot("audience-visible");hanshinClimate.ShowAudience(false);}
            Overview();yield return null;Shot("overview");
            HanshinView(1);hanshinClimate.SetWeather(1,true);yield return null;Shot("cloudy");
            hanshinClimate.SetWeather(2,true);yield return null;Shot("rain");Perf("rail-rain");
            hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(3,true);yield return null;Shot("night");
            hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);
            if(CanUseLocalRunnerForProof()){
                ToggleWalk();
                if(walking&&walker!=null){Travel(0);for(int k=0;k<20;k++){MoveWalk(Vector2.zero,1f/60);Place();yield return null;}
                    yaw=heading+135;pitch=12;walkRadius=3.8f;MoveWalk(Vector2.zero,1f/60);Shot("runner");if(updated){hanshinClimate.ShowWalkerShadow(false);Shot("runner-shadow-off");hanshinClimate.ShowWalkerShadow(true);}StopWalk();}
            }
        }finally{frames.Dispose();foreach(var c in canv)if(c)c.enabled=true;}
        Close();yield return null;Debug.Log("[RefineSurvey] completed");Application.Quit(0);
    }
}

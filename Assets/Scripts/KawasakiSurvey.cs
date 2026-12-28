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
    internal IEnumerator KawasakiSurvey(){
        testing=true;Debug.unityLogger.logEnabled=true;yield return null;
        var args=Environment.GetCommandLineArgs();string folder=Path.Combine(args[Array.IndexOf(args,"-kawasaki-qa")+1],"Survey");Directory.CreateDirectory(folder);

        if(!course||selected!="10103"){Debug.LogError("[KawasakiSurvey] missing Kawasaki");Application.Quit(3);yield break;}
        {
        var original=course.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh&&!f.transform.IsChildOf(sky.transform)).ToArray();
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
        foreach(var f in original.Where(f=>!f.name.ToLowerInvariant().Contains("tree")&&!f.name.ToLowerInvariant().Contains("crowd")&&f.sharedMesh.vertexCount>2).GroupBy(f=>f.name).Select(g=>g.First())){
            var mesh=f.sharedMesh;if(!mesh.isReadable)continue;
            var r=f.GetComponent<Renderer>();var verts=mesh.vertices;var uv=mesh.uv;var uv2=mesh.uv2;
            if(f.name.IndexOfAny(Path.GetInvalidFileNameChars())>=0 || mesh.GetTopology(0)!=MeshTopology.Triangles)continue;
            using(var file=new StreamWriter(Path.Combine(folder,f.name+"-triangles.csv"))){
                file.WriteLine("sub,ax,ay,az,au,av,bx,by,bz,bu,bv,cx,cy,cz,cu,cv");
                string Vertex(int i){var a=f.transform.TransformPoint(verts[i]);var t=uv.Length>i?uv[i]:Vector2.zero;return FormattableString.Invariant($"{P(a)},{t.x:F6},{t.y:F6}");}
                for(int s=0;s<mesh.subMeshCount;s++){
                    var ix=mesh.GetTriangles(s);for(int k=0;k<ix.Length;k+=3)file.WriteLine($"{s},{Vertex(ix[k])},{Vertex(ix[k+1])},{Vertex(ix[k+2])}");
                }
            }
            Debug.Log($"[KawasakiSurvey] {f.name} submeshes={mesh.subMeshCount} bounds={r.bounds} material={string.Join("|",r.sharedMaterials.Select(m=>m?m.name:"null"))}");
        }
        }
        File.WriteAllText(Path.Combine(folder,"markers.txt"),"goal="+goal.ToString("F5")+" center="+center.ToString("F5"));
        foreach(var c in FindObjectsOfType<Canvas>(true))c.enabled=false;
        using(var frames=new CheckFrames(cam,true)){
            void Shot(string id){Place();frames.Draw();var t=frames.Capture();File.WriteAllBytes(Path.Combine(folder,id+".png"),t.EncodeToPNG());Destroy(t);}
            Overview();Shot("stock-overview");Finish();Shot("stock-finish");
            focus=goal;pitch=9;radius=90;
            foreach(int a in new[]{0,90,180,270}){yaw=a;Shot("stock-"+a);yield return null;}
        }
        Debug.Log("[KawasakiSurvey] completed");Close();Application.Quit(0);
    }
}

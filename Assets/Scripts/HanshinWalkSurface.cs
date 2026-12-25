using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

// Use the established isolated PhysX query logic with the actual Hanshin
// geometry, not any of SapporoWalkStand's surveyed coordinates.
internal sealed partial class SapporoWalkSurface {
 public SapporoWalkSurface(HanshinDetail detail,GameObject finish,GameObject stalls){
 scene=SceneManager.CreateScene("Hanshin walk "+(++serial),new CreateSceneParameters(LocalPhysicsMode.Physics3D));
 try{world=scene.GetPhysicsScene();int ground=0,buildings=0,rails=0;foreach(var f in detail.transform.parent.GetComponentsInChildren<MeshFilter>()){
 if(!f.sharedMesh||f.transform.IsChildOf(detail.transform))continue;
 string n=f.name;
 bool floor=n=="turf_lm00"||n=="turf_lm01"||n=="dirt_lm00"||n=="dirt_lm01"||n=="base_lm00"||n=="base_lm01";
 bool rail=n.StartsWith("fence0")||n.StartsWith("rachi")&&!n.Contains("shadow");
 bool building=n=="base01"||n=="base02"||n=="base03"||n=="base04";
 if(floor){Node(n,f.transform,FloorLayer).AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;ground++;}
 else if(rail){Node(n,f.transform,RailLayer).AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;rails++;}
 else if(building){if(n=="base04"&&f.sharedMesh.isReadable)HanshinStand(f);else Node(n,f.transform,WallLayer).AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;buildings++;}}
 if(ground!=6||buildings!=4||rails<8)throw new InvalidOperationException($"incomplete Hanshin collision geometry {ground}/{buildings}/{rails}");
 // The additional top-edge span comes from the same triangles as the
 // enhanced render rail, so collision and a visible shoe contact agree.
 int topCount=0;foreach(var span in detail.WalkRailTops){V a=detail.transform.TransformPoint(span.a),b=detail.transform.TransformPoint(span.b);V p=(a+b)*.5f;
 if(!world.Raycast(p+V.up*.08f,V.down,out var hit,1.4f,Floors,QueryTriggerInteraction.Ignore)||p.y-hit.point.y<.55f)continue;
 var min=TopCell(V.Min(a,b)-V.one*.12f);var max=TopCell(V.Max(a,b)+V.one*.12f);
 for(int x=min.x;x<=max.x;x++)for(int z=min.y;z<=max.y;z++){var cell=new Vector2Int(x,z);if(!tops.TryGetValue(cell,out var list))tops.Add(cell,list=new List<(V,V,bool)>());list.Add((a,b,true));}topCount++;}
 AddGate(finish);AddGate(stalls);Debug.Log($"[HanshinWalk] grounds={ground} buildings={buildings} railParts={rails} railTops={topCount}");
 }catch{Dispose();throw;}}
 void HanshinStand(MeshFilter f){var mesh=f.sharedMesh;var vertices=mesh.vertices;var ts=mesh.triangles;var floor=new List<int>();var wall=new List<int>();var m=f.transform.localToWorldMatrix;
 for(int i=0;i<ts.Length;i+=3){var a=m.MultiplyPoint3x4(vertices[ts[i]]);var b=m.MultiplyPoint3x4(vertices[ts[i+1]]);var c=m.MultiplyPoint3x4(vertices[ts[i+2]]);
 V normal=V.Cross(b-a,c-a).normalized;
 // The actual continuous walk/landing faces; roofs above the occupied
 // decks and steep walls are not made into walkable floors.
 var dst=normal.y>.87f&&Mathf.Max(a.y,Mathf.Max(b.y,c.y))<=25.7f?floor:wall;
 dst.Add(ts[i]);dst.Add(ts[i+1]);dst.Add(ts[i+2]);}
 void Add(string n,List<int> ind,int layer){if(ind.Count==0)return;var part=Own(new Mesh{name=n,indexFormat=mesh.indexFormat});part.vertices=vertices;part.SetTriangles(ind,0);Node(n,f.transform,layer).AddComponent<MeshCollider>().sharedMesh=part;}
 Add("Hanshin building shell",wall,WallLayer);Add("Hanshin actual landings",floor,FloorLayer);
 Debug.Log("[HanshinWalk] standWalkTriangles="+floor.Count/3);}
 internal bool HanshinSpawn(V around,out V result){for(int r=0;r<=24;r++){for(int j=0;j<(r==0?1:24);j++){float a=j*Mathf.PI/12;V p=around+new V(Mathf.Cos(a),0,Mathf.Sin(a))*r*.4f;p.y=0;if(Snap(p,out result))return true;}}result=around;return false;}
 // Deterministic physical checks: continuous floor following and a native
 // rail blocking the runner, with the crossing corridor using an actual span.
 internal bool HanshinCollisionCheck(HanshinDetail detail,out V start,out V bearing){
 start=bearing=V.zero;foreach(var span in detail.WalkRailTops){V top=detail.transform.TransformPoint((span.a+span.b)*.5f);if(V.Distance(top,detail.RailFocus)>65)continue;
 V dir=V.Cross(detail.transform.TransformDirection((span.b-span.a).normalized),V.up);if(dir.sqrMagnitude<.8f)continue;
 for(int side=-1;side<=1;side+=2){V a=top-dir*2.1f*side;a.y=0;if(!Snap(a,out var f))continue;
 V travel=dir*4.8f*side;V blocked=Move(f,travel,out bool wall);
 if(!wall||V.Distance(f,blocked)<.25f||V.Distance(f,blocked)>3.2f)continue;
 V along=detail.transform.TransformDirection((span.b-span.a).normalized);V run=Move(f,along*1.8f,out _);
 if(V.Distance(run,f)<.6f)continue;
 start=f;bearing=dir*side;Debug.Log($"[HanshinWalk] collision check rail blocked travel={V.Distance(f,blocked):F2}, parallel={V.Distance(f,run):F2} start={f}");return true;}}
 return false;}
}
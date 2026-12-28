using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

// Use the established isolated PhysX query logic with the actual Hanshin
// geometry, not any of SapporoWalkStand's surveyed coordinates.
internal sealed partial class SapporoWalkSurface {
 public SapporoWalkSurface(HanshinDetail detail,GameObject finish,GameObject stalls,float bodyScale=1){
 hanshinCollision=true;yodoVault=detail.Kyoto;SetHanshinBodyScale(bodyScale);
 scene=SceneManager.CreateScene((detail.Kawasaki?"Kawasaki walk ":detail.Kyoto?"Kyoto walk ":detail.Chukyo?"Chukyo walk ":detail.Tokyo?"Tokyo walk ":"Hanshin walk ")+(++serial),new CreateSceneParameters(LocalPhysicsMode.Physics3D));
 try{
 world=scene.GetPhysicsScene();int ground=0,buildings=0,rails=0;
 if(detail.Kawasaki){
    KawasakiPhysics(detail,finish,stalls);
    return;
 }
 var sources=detail.transform.parent.GetComponentsInChildren<MeshFilter>();
 if(detail.Chukyo){
   ChukyoBase(detail,sources,out ground,out buildings,out rails);
 }else{
 bool Original(MeshFilter f)=>f&&f.sharedMesh&&!f.transform.IsChildOf(detail.transform);
 bool Terrain(string n)=>n=="turf_lm00"||n=="turf_lm01"||n=="dirt_lm00"||n=="dirt_lm01"||n=="base_lm00"||n=="base_lm01";
 foreach(var f in sources)if(Original(f)&&Terrain(f.name)){
   Node(f.name,f.transform,FloorLayer).AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;ground++;
 }
 foreach(var f in sources){
   if(!Original(f)||Terrain(f.name))continue;
   string n=f.name;
   bool rail=n.StartsWith("fence0")||n.StartsWith("rachi")&&!n.Contains("shadow");
   bool building=n=="base01"||n=="base02"||n=="base03"||n=="base04";
   if(rail){Node(n,f.transform,RailLayer).AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;rails++;}
   else if(building){
      if(detail.Kyoto)KyotoBuilding(f,detail);
      else if(detail.Tokyo)TokyoBuilding(f);
      else if(f.sharedMesh.isReadable)HanshinSplitBuilding(f,n=="base04");
      else Node(n,f.transform,WallLayer).AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
      buildings++;
   }
 }
 if(ground!=6||buildings!=4||rails<8)throw new InvalidOperationException($"incomplete Hanshin collision geometry {ground}/{buildings}/{rails}");
 if(detail.Tokyo){TokyoPlantings(detail);TokyoDoors(detail.Architecture);}
 }
 if(detail.Nature&&detail.Nature.Wood)
    Node(detail.Nature.Wood.name,detail.Nature.transform,WallLayer).AddComponent<MeshCollider>().sharedMesh=detail.Nature.Wood;
 if(detail.Architecture)foreach(var item in detail.Architecture.WalkMeshes){
   int layer=item.floor?FloorLayer:WallLayer;
   if(detail.Kyoto&&!item.floor&&item.mesh.name.StartsWith("Kyoto | 08 Hedge | Low ",StringComparison.Ordinal))
       layer=BushLayer;
   var part=Node(item.mesh.name,detail.Architecture.transform,layer).AddComponent<MeshCollider>();
   part.sharedMesh=item.mesh;
   if(detail.Kyoto&&item.floor&&item.mesh.name.Contains("Kyoto bank 09 table"))yodoTable=part;
 }
 // The additional top-edge span comes from the same triangles as the
 // enhanced render rail, so collision and a visible shoe contact agree.
 int topCount=0;foreach(var span in detail.WalkRailTops){V a=detail.transform.TransformPoint(span.a),b=detail.transform.TransformPoint(span.b);V p=(a+b)*.5f;
 if(!world.Raycast(p+V.up*.08f,V.down,out var hit,1.4f,Floors,QueryTriggerInteraction.Ignore)||p.y-hit.point.y<.55f)continue;
 var min=TopCell(V.Min(a,b)-V.one*.12f);var max=TopCell(V.Max(a,b)+V.one*.12f);
 for(int x=min.x;x<=max.x;x++)for(int z=min.y;z<=max.y;z++){var cell=new Vector2Int(x,z);if(!tops.TryGetValue(cell,out var list))tops.Add(cell,list=new List<(V,V,bool)>());list.Add((a,b,true));}topCount++;}
 AddGate(finish);AddGate(stalls);Debug.Log($"[HanshinWalk] grounds={ground} buildings={buildings} railParts={rails} railTops={topCount}");
 }catch{Dispose();throw;}}
 bool hanshinAudit,hanshinGapFailure;string lastHanshinArc="";
 internal void DescribeHanshinBlock(V a,V b,int mask,float sole,string label){
    V d=b-a;float len=d.magnitude;
    if(len>.0001f&&world.CapsuleCast(a+Lower-V.up*sole,a+Upper,Radius,d/len,out var h,len,mask,QueryTriggerInteraction.Ignore)){
      lastHanshinArc=$"{label} {h.collider.name} at {h.point:F3}";return;
    }
    var found=new Collider[12];
    int n=world.OverlapCapsule(b+Lower-V.up*sole,b+Upper,Radius,found,mask,QueryTriggerInteraction.Ignore);
    lastHanshinArc=n>0?$"{label} overlap {found[0].name} body {b:F3}":$"{label} {a:F3} to {b:F3}";
 }
 internal void SetHanshinBodyScale(float scale){
   if(!hanshinCollision)return;
   scale=Mathf.Clamp(scale,.84f,1.13f);
   hanshinRadius=Mathf.Clamp(.28f*scale,.235f,.318f);
   hanshinHeight=Mathf.Clamp(1.76f*scale,1.49f,1.99f);
 }
 // Treat genuine low paving as support, not a building-wide wall. Only
 // classify upward triangles with evidence: close to actual ground, the
 // measured tile atlas, or the old actual stand landing classification.
 void HanshinSplitBuilding(MeshFilter f,bool stand){
   var mesh=f.sharedMesh;var vertices=mesh.vertices;var uv=mesh.uv;var ts=mesh.triangles;
   var floor=new List<int>();var wall=new List<int>();var bush=new List<int>();var m=f.transform.localToWorldMatrix;
   int recovered=0;
   for(int i=0;i<ts.Length;i+=3){
     var a=m.MultiplyPoint3x4(vertices[ts[i]]);var b=m.MultiplyPoint3x4(vertices[ts[i+1]]);var c=m.MultiplyPoint3x4(vertices[ts[i+2]]);
     V normal=V.Cross(b-a,c-a).normalized,mid=(a+b+c)/3;
     float high=Mathf.Max(a.y,Mathf.Max(b.y,c.y));
     bool old=stand&&normal.y>.87f&&high<=25.7f;
     bool near=false,paved=false;
     if(normal.y>.80f&&!old){
       if(world.Raycast(mid+V.up*.31f,V.down,out var hit,.66f,Floors,QueryTriggerInteraction.Ignore))
         near=Mathf.Abs(mid.y-hit.point.y)<=.255f;
       if(uv.Length==vertices.Length&&high<3.8f){
         var lo=Vector2.Min(uv[ts[i]],Vector2.Min(uv[ts[i+1]],uv[ts[i+2]]));
         var hi=Vector2.Max(uv[ts[i]],Vector2.Max(uv[ts[i+1]],uv[ts[i+2]]));
         // Native gray tile and entrance paving, excluding painted foliage,
         // decorative elevated roofs and glass/seat wall faces.
         paved=lo.x>.799f&&hi.x<.931f&&lo.y>.652f&&hi.y<.868f;
       }
     }
     bool support=old||near||paved;if(support&&!old)recovered++;
     // Small clipped bush island on the native base atlas. A different
     // island is used by the full-height hedges and must remain solid.
     bool Green(int j)=>uv[j].x>.696f&&uv[j].x<.80f&&uv[j].y>.874f&&uv[j].y<.937f;
     bool shrub=uv.Length==vertices.Length&&Green(ts[i])&&Green(ts[i+1])&&Green(ts[i+2]);
     var dst=support?floor:shrub?bush:wall;dst.Add(ts[i]);dst.Add(ts[i+1]);dst.Add(ts[i+2]);
   }
   void Add(string n,List<int> ind,int layer){
      if(ind.Count==0)return;var part=Own(new Mesh{name=n,indexFormat=mesh.indexFormat});part.vertices=vertices;part.SetTriangles(ind,0);
      Node(n,f.transform,layer).AddComponent<MeshCollider>().sharedMesh=part;
   }
   Add(f.name+" clipped shrubs",bush,BushLayer);
   Add(stand?"Hanshin building shell":f.name+" actual walls",wall,WallLayer);
   Add(stand?"Hanshin actual landings":f.name+" actual paving",floor,FloorLayer);
   Debug.Log($"[HanshinWalk] split {f.name} floor={floor.Count/3} recovered={recovered} solids={wall.Count/3}");
 }
 bool HanshinFloor(V proposed,out V feet,bool continuous){
   feet=proposed;
   if(disposed)return false;
   // Use the current support height. A 2-metre ray origin in the old
   // solver could jump from the passage below to an occupied upper slab.
   float origin=proposed.y+MaxStep+.050f;
   // The old ground is buried inside the new table. It cannot support a landing.
   if(yodoTable && proposed.y<yodoTable.bounds.max.y-MaxStep && OnYodoTable(proposed,out var upperDeck)
       && upperDeck.y>origin)return false;
   if(world.Raycast(new V(proposed.x,origin,proposed.z),V.down,out var hit,Mathf.Max(4,origin+8),Floors,QueryTriggerInteraction.Ignore)&&hit.normal.y>.8f){
      feet=hit.point;return true;
   }
   if(continuous)return false;
   // Explicit spawn/travel probes may supply y=0 on a native raised course.
   // Fall back only if there was no support below that requested elevation.
   origin=Mathf.Max(2.0f,proposed.y+.4f);
   if(world.Raycast(new V(proposed.x,origin,proposed.z),V.down,out hit,Mathf.Max(4,origin+8),Floors,QueryTriggerInteraction.Ignore)&&hit.normal.y>.8f){
      feet=hit.point;return true;
   }
   return false;
 }
 // A stationary capsule may rest with a toe on the upper tread and its
 // centre over the lower step. Confirm that support at the original foot
 // elevation and radius. This is never a free lift to the next landing.
 bool HanshinTread(V proposed,V low,out V valid){
   valid=low;
   float drop=proposed.y-low.y;
   if(drop<.02f||drop>MaxStep||!Clear(proposed,Walls))return false;
   for(int i=0;i<16;i++){
      float a=i*(Mathf.PI/8);
      V toe=proposed+new V(Mathf.Cos(a),0,Mathf.Sin(a))*Radius;
      if(!HanshinFloor(toe,out var edge,true)||Mathf.Abs(edge.y-proposed.y)>.008f)continue;
      V stance=new V(proposed.x,edge.y,proposed.z);
      if(!Clear(stance,Walls))continue;
      valid=stance;return true;
   }
   return false;
 }
 bool HanshinLand(V previous,V candidate,out V next){
   next=candidate;
   if(!HanshinFloor(candidate,out var low,true)||Mathf.Abs(low.y-previous.y)>MaxStep)return false;
   // A clear centre cast wins on the way down. Retaining a heel at the
   // previous level for ~0.20 m used to skip an entire tread on the next step.
   // Validate overhead clearance for a true upward transition.
   if(low.y>previous.y+.02f && !Headroom(candidate,low.y-previous.y))return false;
   if(Clear(low,Walls)){next=low;return true;}
   // A real riser can still intersect the rounded heel. Only keep the high
   // support while the body overlaps it and a matching tread is underfoot.
   if(low.y<previous.y-.02f){
      V d=V.ProjectOnPlane(candidate-previous,V.up).normalized;
      if(d.sqrMagnitude<.5f||!Clear(candidate,Walls))return false;
      bool KeepsFoot(V point)=>HanshinFloor(point,out var edge,true)&&Mathf.Abs(edge.y-previous.y)<.04f;
      if(KeepsFoot(candidate-d*Radius)||KeepsFoot(candidate+d*Radius)){next=candidate;return true;}
      // At a rounded corner the heel can be lateral. On an occupied
      // descent only, sample the actual support within the capsule disc.
      // A 30-degree interval covers sharp corners where one down-sweep
      // lands on the shared edge between a riser and an end cap.
      V tangent=V.Cross(V.up,d);
      const float h=.8660254f;
      bool Across(V ray)=>KeepsFoot(candidate+ray*Radius)||KeepsFoot(candidate-ray*Radius);
      if(Across(tangent)||Across(h*d+.5f*tangent)||Across(h*d-.5f*tangent)||
         Across(.5f*d+h*tangent)||Across(.5f*d-h*tangent)){
         next=candidate;return true;
      }
   }
   return false;
 }
 bool HanshinStepUp(V feet,V step,out V next){
   next=feet;float length=step.magnitude;if(length<.00001f)return false;
   V dir=step/length;
   // Probe to the toe of the actual capsule. The old 0.75 radius failed at
   // the first 17 cm concrete riser for short strides and smaller characters.
   if(!world.CapsuleCast(feet+Lower,feet+Upper,Radius,dir,out var obstacle,length+Skin,Walls,QueryTriggerInteraction.Ignore)
      ||obstacle.collider.gameObject.layer==RailLayer||obstacle.point.y>feet.y+MaxStep+Skin)return false;
   float probe=Mathf.Max(length,V.Dot(obstacle.point-feet,dir)+Skin);
   if(probe>length+Radius+2*Skin)return false;
   bool floor=HanshinFloor(feet+dir*probe,out var top,true);
   float rise=top.y-feet.y;
   if((!floor||rise<.022f||rise>MaxStep)&&obstacle.collider.gameObject.layer==WallLayer){
      // The closest point on a cylindrical foot is not necessarily on the
      // centreline. For oblique impacts look across the actual contact.
      V centre=feet+dir*obstacle.distance;
      V toe=V.ProjectOnPlane(obstacle.point-centre,V.up);
      if(toe.sqrMagnitude<1e-6f||toe.magnitude>Radius+Skin||V.Dot(dir,toe.normalized)<.08f)return false;
      V sample=centre+toe.normalized*Mathf.Min(Radius,toe.magnitude+Skin);
      if(!HanshinFloor(sample,out top,true)||Mathf.Abs(top.y-obstacle.point.y)>.045f)return false;
      rise=top.y-feet.y;
   }else if(!floor)return false;
   if(rise<.022f||rise>MaxStep||!Headroom(feet,rise+Skin))return false;
   V lifted=feet+V.up*(rise+Skin+.006f),target=feet+step+V.up*rise;
   if(!Clear(lifted,Walls)||!SweepClear(lifted,target+V.up*(Skin+.006f),Walls)||!Clear(target,Walls))return false;
   next=target;return true;
 }
 bool ValidatedHanshinArc(ref RailPass plan,in SapporoWalker.JumpState jump,bool lowObstacle){
   hanshinGapFailure=false;
   if(CheckArc(plan,jump,lowObstacle))return true;
   // Sapporo keeps the original solver. A real missing/steep ground strip
   // in Hanshin can be crossed only while airborne, with two real supports.
   return hanshinCollision&&hanshinGapFailure&&TryHanshinGapBridge(ref plan,jump,lowObstacle);
 }
 bool TryHanshinGapBridge(ref RailPass path,in SapporoWalker.JumpState jump,bool lowObstacle){
   V destination=path.At(path.Seconds);destination.y=path.Start.y;
   if(!Snap(destination,out var exit)||Mathf.Abs(exit.y-path.Start.y)>.52f)return false;
   int protectedLayer=lowObstacle?1<<RailLayer:Solid;
   const float sole=.12f;
   V ground=path.Start,body=ground+V.up*jump.Height;
   if(!Clear(body,Walls,sole))return false;
   float unsupported=0,maxUnsupported=0,whole=0;
   int count=Mathf.CeilToInt(Mathf.Max(path.Seconds*60,path.Length/.06f));
   for(int i=1;i<=count;i++){
      float t=path.Seconds*i/count,u=(float)i/count;
      V target=path.At(t);
      target.y=Mathf.Lerp(path.Start.y,exit.y,u);
      float distance=V.ProjectOnPlane(target-ground,V.up).magnitude;
      V raised=target+V.up*jump.HeightAt(t);
      // A real short depression/steep bank is not a virtual floor. Verify
      // any terrain under the airborne sole as well as actual walls/rails,
      // and never bridge large voids or use this mode for walking.
      bool supported=HanshinFloor(target,out var actual,true)&&Mathf.Abs(actual.y-target.y)<.25f;
      if(!supported){unsupported+=distance;whole+=distance;maxUnsupported=Mathf.Max(maxUnsupported,unsupported);}
      else unsupported=0;
      if(maxUnsupported>1.27f||whole>1.55f){
         if(hanshinAudit)lastHanshinArc=$"unsupported gap {maxUnsupported:F2}m at {target:F3}";
         return false;
      }
      float origin=Mathf.Max(target.y+1.6f,raised.y+.13f);
      if(world.Raycast(new V(target.x,origin,target.z),V.down,out var raw,origin-target.y+2.8f,Floors,QueryTriggerInteraction.Ignore)&&
         raw.point.y>raised.y+.065f){
         if(hanshinAudit)lastHanshinArc=$"visible ground {raw.collider.name} at {raw.point:F3} above jumping sole";
         return false;
      }
      if(!SweepClear(ground,target,protectedLayer)){
         if(hanshinAudit)DescribeHanshinBlock(ground,target,protectedLayer,0,"gap protected");
         return false;
      }
      if(!SweepClear(body,raised,Walls,sole)){
         if(hanshinAudit)DescribeHanshinBlock(body,raised,Walls,sole,"gap raised sweep");
         return false;
      }
      ground=target;body=raised;
   }
   if(whole<.04f||!SweepClear(body,exit,Walls))return false;
   path.GapBridge=true;path.BridgeEndY=exit.y;return true;
 }
 // A runner may clear a clipped shrub on the far side of a running rail.
 // Test the actual airborne capsule, including the shoes. Unrelated walls,
 // tall hedges and the complete ground footprint remain protected.
 // A run-up and a deliberate jump are both required. Change the impulse
 // only when an obstacle face lies ahead, and test the whole ballistic
 // trajectory (including the ground, adjacent rails, wings and landing).
 // A rejected candidate leaves the ordinary jump untouched.
 internal void HanshinTakeoff(V start,V dir,ref SapporoWalker.JumpState jump){
    if(!hanshinCollision||jump.Speed<8 || jump.Landing.Planned||jump.Pass.Active)return;
    if(!world.CapsuleCast(start+Lower,start+Upper,Radius,dir,out var hit,
        jump.Speed*.49f,Walls,QueryTriggerInteraction.Ignore))return;
    string id=hit.collider.name;
    bool courseJump=(id.StartsWith("Kyoto | ",StringComparison.Ordinal)||id.StartsWith("Tokyo | ",StringComparison.Ordinal)||id.StartsWith("Chukyo | ",StringComparison.Ordinal))&&id.IndexOf("hurdle",StringComparison.OrdinalIgnoreCase)>=0;
    if(!courseJump&&(!id.StartsWith("Hanshin District 06 Infield | ",StringComparison.Ordinal)||
       !(id.EndsWith("brush solids",StringComparison.Ordinal)||id.EndsWith("bamboo solids",StringComparison.Ordinal))))return;
    var arc=jump;
    arc.SetSteeplePeak(1.92f);
    float seconds=-arc.After;
    var plan=new RailPass{Start=start,Direction=dir,Length=arc.Speed*seconds,Seconds=seconds};
    if(!CheckArc(plan,arc,true))return;
    arc.Pass=plan;
    jump=arc;
 }
 bool TryPlantingVault(V feet,V dir,ref SapporoWalker.JumpState jump){
    float time=-jump.After;
    if(time<.40f||jump.Speed>6.1f||jump.Pass.Seconds>0)return false;
    if(!world.CapsuleCast(feet+Lower,feet+Upper,Radius,dir,out var rail,1.16f,1<<RailLayer,QueryTriggerInteraction.Ignore)||
       V.Dot(rail.normal,dir)>-.40f||!world.CapsuleCast(feet+Lower,feet+Upper,Radius,dir,out _,2.2f,1<<BushLayer,QueryTriggerInteraction.Ignore))return false;
    V side=V.Cross(V.up,dir);
    for(int lateral=0;lateral<=6;lateral++){
       float offset=lateral==0?0:((lateral+1)/2)*.22f*(lateral%2==0?-1:1);
       for(float span=1.38f;span<=2.98f;span+=.16f){
          V delta=dir*span+side*offset;
          if(span<rail.distance+2*Radius+.35f||delta.magnitude>6.7f*time)continue;
          V dest=feet+delta;
          if(!HanshinFloor(dest,out V end,true)||Mathf.Abs(end.y-feet.y)>.28f||!Clear(end,Walls,.055f))continue;
          if(!HanshinFloor(end+dir*.32f,out V beyond,true)||Mathf.Abs(beyond.y-end.y)>.16f||!SweepClear(end,beyond,Walls))continue;
          var path=new RailPass{Start=feet,Direction=dir,Length=span,Seconds=time,Assisted=true,
                               Offset=side*offset,OverBrush=true,BridgeEndY=end.y};
          if(!BrushArc(path,jump))continue;
          jump.Pass=path;return true;
       }
    }
    return false;
 }
 bool BrushArc(RailPass path,in SapporoWalker.JumpState jump){
    V ground=path.Start,body=ground+V.up*jump.Height;
    const float sole=.095f;
    if(!Clear(body,Walls,sole))return false;
    int samples=Mathf.CeilToInt(Mathf.Max(path.Seconds*90,path.Length/.043f));
    for(int k=1;k<=samples;k++){
        float t=path.Seconds*k/samples;
        V q=path.At(t);q.y=Mathf.Lerp(path.Start.y,path.BridgeEndY,t/path.Seconds);
        V air=q+V.up*jump.HeightAt(t);
        if(!world.Raycast(q+V.up*1.55f,V.down,out var h,2.1f,Floors,QueryTriggerInteraction.Ignore)||
           h.point.y>air.y+.023f||h.point.y<q.y-.35f)return false;
        if(!SweepClear(ground,q,Solid&~(1<<BushLayer))||!SweepClear(body,air,Walls,sole))return false;
        ground=q;body=air;
    }
    return true;
 }
 bool TryHanshinLowAssist(V feet,V dir,float distance,ref SapporoWalker.JumpState jump){
   // A held direction from rest can jump a real low seat/curb/planter.
   // The original solver only attempted non-rail obstacles with speed>0.
   // This is a fully sampled capsule trajectory with a valid far-side floor;
   // it is not a height bypass or collision toggle.
   float seconds=-jump.After;
   if(seconds<.23f||jump.Progress>.37f)return false;
   float limit=Mathf.Min(distance+1.85f,seconds*3.9f);
   for(float d=distance+2*Radius+.19f;d<=limit;d+=.08f){
      if(!Snap(feet+dir*d,out var exit)||Mathf.Abs(exit.y-feet.y)>.23f)continue;
      var plan=new RailPass{Start=feet,Direction=dir,Length=d,Seconds=seconds,Assisted=true};
      if(!ValidatedHanshinArc(ref plan,jump,true))continue;
      jump.Pass=plan;return true;
   }
   return false;
 }
 bool TryHanshinDrop(V feet,V motion,float dt,ref SapporoWalker.JumpState jump,out V next){
   next=feet;float length=motion.magnitude;if(length<.00001f)return false;
   V dir=motion/length;
   // Do not start a fall while pressed against a wall.
   if(world.CapsuleCast(feet+Lower,feet+Upper,Radius,dir,out var hit,.31f,Walls,QueryTriggerInteraction.Ignore))return false;
   for(float d=.33f;d<=1.0f;d+=.055f){
      V q=feet+dir*d;
      if(!HanshinFloor(q,out var low,true))continue;
      float drop=feet.y-low.y; if(drop<=MaxStep||drop>1.35f||!Clear(low,Walls))continue;
      if(PlanLanding(feet,low,ref jump,true,length/Mathf.Max(.001f,dt))){next=jump.Landing.At(dt);return true;}
   }
   return false;
 }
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

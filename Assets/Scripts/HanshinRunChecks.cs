using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class CourseScene {
 // Opt-in regression test using the original scene and character controller.
 internal IEnumerator HanshinRunChecks(){
   testing=true;
   int fail=0;
   void Expect(bool ok,string note){if(!ok)fail++;Debug.Log($"[RunnerTwitch] {(ok?"PASS":"FAIL")} {note}");}
   if(!CanUseLocalRunnerForProof()){Expect(false,"local-only prerequisite");Application.Quit(3);yield break;}
   string path=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","RunFix");Directory.CreateDirectory(path);
   using(var log=new StreamWriter(Path.Combine(path,"pose-samples.csv"))){
     log.WriteLine("track,id,sequence,frame,dt,phase,gait,kmh,rootYaw,viewYaw,bank,lean,hipX,hipY,hipZ,hipStep,waistStep,spineStep,chestStep,headStep,bodyStep,rootStep,groundY,jump,wall,hipYaw,spineYaw,chestYaw");
     panel.Show();
     var sorted=Courses.Keys.OrderBy(x=>x).ToArray();
     var main=UmaViewerMain.Instance;var builder=UmaViewerBuilder.Instance;
     foreach(string id in new[]{"10009","10001"}){
       panel.Click("Tracks");yield return null;
       int from=Array.IndexOf(sorted,selected)/8,to=Array.IndexOf(sorted,id)/8;
       while(from!=to){panel.Click(from<to?"Next":"Prev");from+=from<to?1:-1;yield return null;}
       panel.Click("Option"+Array.IndexOf(sorted,id));yield return null;
       Expect(selected==id&&course&&ExplorationPreview,"native "+id);
       panel.Click("Weather1");yield return null;
       foreach(int character in new[]{1052,1006,1001}){
         var c=main.Characters.FirstOrDefault(x=>x.Id==character&&!x.IsMob);
         string body=$"bdy{character}_00",head=$"chr{character}_00";
         bool installed=main.AbList.TryGetValue(UmaDatabaseController.BodyPath+body+"/pfb_"+body,out var a)&&File.Exists(a.ReadPath)
                     &&main.AbList.TryGetValue(UmaDatabaseController.HeadPath+head+"/pfb_"+head,out var h)&&File.Exists(h.ReadPath);
         if(c==null||!installed){Debug.Log($"[RunnerTwitch] SKIP {id} {character} unavailable local head/body");continue;}
         if(walking)StopWalk();builder.UnloadUma();yield return builder.LoadUma(c,"00",false);if(!walking)ToggleWalk();
         Expect(walking&&AttachWalker()&&walker.Animated&&walker.CanRace,"local role "+id+" "+character);
         if(!walking||walker==null||!walker.Animated){continue;}
         if(!surface.HanshinOpenRun(feet,out var open,out var forward)){Expect(false,"actual 170m unobstructed route");continue;}
         Transform root=walker.Model.transform;
         var b=walker.Model.GetHumanBones();
         string[] names={"Hip","Waist","Spine","Chest","Head"};
         Transform[] bones=names.Select(s=>b.Find(t=>t&&t.name==s)).ToArray();
         if(bones.Any(t=>!t)){Expect(false,"missing sampled bones "+character);continue;}
         var previous=new Quaternion[5];V lastHip=V.zero,lastRoot=V.zero;Quaternion lastRot=root.rotation;
         int frame=0;
         float maxHip=0,maxSpine=0,maxRoot=0,maxChest=0,maxBody=0,phaseJump=0;
         float minSpeed=100,maxSpeed=0;
         int large=0;
         void Start(string seq){frame=0;maxHip=maxSpine=maxRoot=maxChest=maxBody=phaseJump=0;minSpeed=100;maxSpeed=0;large=0;for(int k=0;k<5;k++)previous[k]=Quaternion.Inverse(root.rotation)*bones[k].rotation;lastHip=root.InverseTransformPoint(bones[0].position);lastRoot=root.position;lastRot=root.rotation;}
         float signed(float v)=>Mathf.DeltaAngle(0,v);
         void Sample(string seq,float dt,bool inspect){
           frame++;
           var now=new Quaternion[5];var step=new float[5];for(int k=0;k<5;k++){now[k]=Quaternion.Inverse(root.rotation)*bones[k].rotation;step[k]=Quaternion.Angle(now[k],previous[k]);}
           V hip=root.InverseTransformPoint(bones[0].position);
           float bodyStep=V.Distance(hip,lastHip),rootStep=Quaternion.Angle(root.rotation,lastRot);
           if(inspect){
             maxHip=Mathf.Max(maxHip,step[0]);maxSpine=Mathf.Max(maxSpine,step[2]);maxChest=Mathf.Max(maxChest,step[3]);maxRoot=Mathf.Max(maxRoot,rootStep);maxBody=Mathf.Max(maxBody,bodyStep);
             minSpeed=Mathf.Min(minSpeed,walkSpeed);maxSpeed=Mathf.Max(maxSpeed,walkSpeed);
             if(step[0]>23||step[2]>27||step[3]>30||rootStep>8||bodyStep>.13f)large++;
           }
           log.WriteLine(FormattableString.Invariant($"{id},{character},{seq},{frame},{dt:F6},{walker.StridePhase:F6},{walker.Gait:F5},{walkSpeed*3.6f:F5},{heading:F4},{yaw:F4},{turnBank:F4},{torsoLean:F4},{hip.x:F5},{hip.y:F5},{hip.z:F5},{step[0]:F4},{step[1]:F4},{step[2]:F4},{step[3]:F4},{step[4]:F4},{bodyStep:F5},{rootStep:F5},{feet.y:F5},{walker.Jump.Active},{walker.PushingWall},{signed(now[0].eulerAngles.y):F3},{signed(now[2].eulerAngles.y):F3},{signed(now[3].eulerAngles.y):F3}"));
           for(int k=0;k<5;k++)previous[k]=now[k];lastHip=hip;lastRoot=root.position;lastRot=root.rotation;
         }
         void Step(Vector2 keys,float dt,bool look=false,float dx=0){
           UpdateWalkLook(look,keys,dt);if(dx!=0)OrbitWalk(new Vector2(dx,0),0);float p=walker.StridePhase;
           MoveWalk(keys,dt); if(walker.Gait>1.98f && !walker.Jump.Active && !walker.PushingWall && walkSpeed>5)
             phaseJump=Mathf.Max(phaseJump,Mathf.Abs(Mathf.DeltaAngle(360*p,360*walker.StridePhase)/360));
         }
         void Result(string seq){Debug.Log($"[RunnerTwitch] {id} {character} {seq} hipStep={maxHip:F3} spineStep={maxSpine:F3} chestStep={maxChest:F3} rootStep={maxRoot:F3} hipMove={maxBody:F4} phaseStep={phaseJump:F4} speed={minSpeed*3.6f:F3}..{maxSpeed*3.6f:F3} spikes={large}");}
         void Straight(string seq,int fps,bool variable,bool reset){
           if(reset)HanshinProofPose(open,forward);
           else {feet=open;heading=yaw=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;ResetWalkLook();walkCursorFree=false;}
           if(racing)ToggleRace();if(!pace.Jogging)pace.Shift(walkSpeed);
           float dt=1f/fps;for(int k=0;k<2*fps;k++)Step(Vector2.up,dt);
           Start(seq);for(int i=0;i<12*fps;i++){
             float d=variable?(i%37==0?.083f:i%7==0?.010f:dt):dt;
             Step(Vector2.up,d);Sample(seq,d,true);}
           Result(seq);
           Expect(Math.Abs(walkSpeed-SapporoWalker.Jog)<.025f&&walker.JogWeight>.98f&&maxRoot<.6f&&large==0,$"{id} {character} {seq} stable root and continuous gait");
         }
         // Recreate the video, with steady jog before a 360-degree C orbit
         // and gentle steering when not holding free-look.
         Straight("fresh60",60,false,true);
         Straight("fresh30",30,false,true);
         Straight("fresh144",144,false,true);
         HanshinProofPose(open,forward);if(!pace.Jogging)pace.Shift(0);
         for(int k=0;k<90;k++)Step(Vector2.up,1f/60);
         Start("orbit");
         for(int i=0;i<240;i++){
           Step(Vector2.up,1f/60,true,360f/240/2.4f);Sample("orbit",1f/60,true);
         }
         for(int i=0;i<65;i++){Step(Vector2.up,1f/60);Sample("orbit-return",1f/60,true);}
         Result("orbit-return");
         Expect(maxRoot<.6f&&walkSpeed>5.6f,"free orbit does not jerk character heading");
         // A physical rail on either track. Hanshin uses its surveyed span;
         // Sapporo uses its existing validated white rail locator.
         V approach=V.zero,bearing=V.zero;
         bool rail=id=="10009"?surface.HanshinCollisionCheck(hanshin,out approach,out bearing):
           surface.Snap(new V(68,0,113),out approach);
         if(id=="10001")bearing=V.forward;
         Expect(rail,"physical rail available");if(!rail)continue;
         int crossed=0,jumps=0;
         for(int episode=0;episode<12;episode++){
           int fps=episode%3==0?30:episode%3==1?60:144;float dt=1f/fps;
           // Use same actor and existing gait, unlike a freshly attached model.
           // Reposition to opposite side of physical span only after stopping,
           // retain animation and wall/jump state between episodes.
           V side=approach,dir=bearing;
           if(episode%2==1){for(float d=3.5f;d<7;d+=.3f)if(surface.Snap(approach+bearing*d,out side)){dir=-bearing;break;}}
           if(!surface.Snap(side,out feet)){continue;}
           heading=yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
           ResetWalkLook();walkCursorFree=false;
           if(racing)ToggleRace();if(!pace.Jogging)pace.Shift(walkSpeed);
           for(int i=0;i<fps*2;i++)Step(Vector2.up,dt);
           float before=V.Dot(feet-side,dir);
           if(TryWalkJump(Vector2.up)){
             jumps++;
             for(int i=0;i<fps*2;i++){
               Step(Vector2.up,dt);
               Sample("vault-"+episode,dt,false);
               if(i==fps/3&&episode%3==2){WalkShift(true,true,false);} // changing walk/run during flight
             }
           }
           if(V.Dot(feet-side,dir)>before+2.0f)crossed++;
           // Walk/jog alternations while still moving after rail contact.
           for(int n=0;n<3;n++){
             WalkShift(true,true,false);
             for(int i=0;i<fps/2;i++){Step(Vector2.up,dt);Sample("switch-"+episode,dt,false);}
           }
           for(int i=0;i<3*fps;i++)Step(Vector2.zero,dt);
           Straight("after-"+episode,fps,episode%3==0,false);
         }
         Debug.Log($"[RunnerTwitch] {id} {character} repeated rail jumps={jumps} crosses={crossed}");
         Expect(jumps>=8&&crossed>=4,"repeated rail jump and switch "+id+" "+character);
         if(id=="10001"&&character==1001&&Environment.GetCommandLineArgs().Contains("-full-motion-regression")){
           Travel(0);if(!racing)ToggleRace();while(pace.Gear<4)pace.Shift(0);UpdateWalkCapture(false,false,true);
           foreach(int fps in new[]{30,60,144}){pace=default;pace.SetRunner(walker.Profile,0);pace.Shift(0);pace.ToggleMode(0);while(pace.Gear<4)pace.Shift(0);Travel(0);UpdateWalkCapture(false,false,true);CheckWalkFollow(fps,Expect);CheckWalkJump(fps,Expect);}
         }
         yield return null;log.Flush();
         StopWalk();
       }
       Expect(!walking&&walker==null,"walk disposed "+id);
     }
   }
   Close();yield return null;Debug.Log("[RunnerTwitch] failures="+fail);Application.Quit(fail==0?0:3);
 }
}

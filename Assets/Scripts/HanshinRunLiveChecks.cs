using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

[DefaultExecutionOrder(1500)]
internal sealed class RunnerLateProof:MonoBehaviour {
 internal Action Observe;
 void LateUpdate()=>Observe?.Invoke();
}
public sealed partial class CourseScene {
 Action runLiveStep;
 internal IEnumerator HanshinRunLiveChecks(){
   testing=true;
   int fail=0;
   void Expect(bool ok,string note){if(!ok)fail++;Debug.Log($"[RunnerLive] {(ok?"PASS":"FAIL")} {note}");}
   if(!CanUseLocalRunnerForProof()){Expect(false,"local-only prerequisite");Application.Quit(3);yield break;}
   string path=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","RunFix");Directory.CreateDirectory(path);
   var probe=new GameObject("Opt-in runtime locomotion monitor").AddComponent<RunnerLateProof>();
   var sorted=Courses.Keys.OrderBy(x=>x).ToArray();panel.Show();
   var builder=UmaViewerBuilder.Instance;var main=UmaViewerMain.Instance;
   var canvases=FindObjectsOfType<Canvas>(true).Where(c=>c.enabled).ToArray();
   var saveRate=Time.captureFramerate;
   Time.captureFramerate=60;
   using(var log=new StreamWriter(Path.Combine(path,"live-samples.csv"))){
   log.WriteLine("track,id,phase,frame,dt,gait,progress,kmh,bank,lean,rootYaw,hipTurn,spineTurn,chestTurn,headTurn,ikHip,ikSpine,ikChest,ikHead,poseX,poseY,poseZ,wall,jump");
   try {
   foreach(string id in new[]{"10009","10001"}){
     panel.Click("Tracks");yield return null;int f=Array.IndexOf(sorted,selected)/8,t=Array.IndexOf(sorted,id)/8;
     while(f!=t){panel.Click(f<t?"Next":"Prev");f+=f<t?1:-1;yield return null;}
     panel.Click("Option"+Array.IndexOf(sorted,id));yield return null;
     Expect(selected==id&&course&&ExplorationPreview,"native "+id);
     panel.Click("Weather1");yield return null;
     foreach(int character in new[]{1052,1006}){
       if(walking)StopWalk();
       var c=main.Characters.FirstOrDefault(x=>x.Id==character&&!x.IsMob);string body=$"bdy{character}_00",head=$"chr{character}_00";
       bool local=main.AbList.TryGetValue(UmaDatabaseController.BodyPath+body+"/pfb_"+body,out var ba)&&File.Exists(ba.ReadPath)&&main.AbList.TryGetValue(UmaDatabaseController.HeadPath+head+"/pfb_"+head,out var ha)&&File.Exists(ha.ReadPath);
       if(c==null||!local){Expect(false,"local video role missing "+character);continue;}
       builder.UnloadUma();yield return builder.LoadUma(c,"00",false);if(!walking)ToggleWalk();
       if(!walking||walker==null||!walker.Animated){Expect(false,"actor + gait");continue;}
       foreach(var cv in canvases)if(cv)cv.enabled=false;
       V railStart=V.zero,railDirection=V.forward;
       bool rail=id=="10009"?surface.HanshinCollisionCheck(hanshin,out railStart,out railDirection):surface.Snap(new V(68,0,113),out railStart);
       bool clear=surface.HanshinOpenRun(feet,out var open,out var bearing);
       if(!rail||!clear){Expect(false,"actual path and rail");continue;}
       var root=walker.Model.transform;var bodyBones=walker.Model.GetHumanBones();
       var bones=new[]{"Hip","Spine","Chest","Head"}.Select(n=>bodyBones.Find(b=>b&&b.name==n)).ToArray();
       if(bones.Any(b=>!b)){Expect(false,"bones");continue;}
       Quaternion[] post=new Quaternion[4],prev=new Quaternion[4],late=new Quaternion[4];
       int measured=0,large=0,flips=0,ikCount=0,ikZero=0,ikAlternations=0,gazeWrong=0,gazeTotal=0,gaitOff=0,gapFrames=0;
       bool lastIk=false,sampled=false,hadFinal=false;
       float maxSpine=0,maxChest=0,maxHip=0,maxHead=0,maxIkSpine=0,maxIkHead=0,span=0,maxGap=0;
       string sequence="begin";int frame=0;
       bool steady=false;float dt=1f/60;
       Func<int,Quaternion> localRot=k=>Quaternion.Inverse(root.rotation)*bones[k].rotation;
       probe.Observe=()=>{
         if(!sampled){if(hadFinal){gapFrames++;for(int k=0;k<4;k++)maxGap=Mathf.Max(maxGap,Quaternion.Angle(prev[k],localRot(k)));}return;}sampled=false;hadFinal=true;
         var step=new float[4];var correction=new float[4];
         for(int k=0;k<4;k++){late[k]=localRot(k);step[k]=Quaternion.Angle(prev[k],late[k]);correction[k]=Quaternion.Angle(post[k],late[k]);prev[k]=late[k];}
         bool ik=correction[1]>.08f||correction[2]>.08f||correction[3]>.08f;
         if(steady){
           if(measured>0&&ik!=lastIk)ikAlternations++;
           measured++;if(ik)ikCount++;else ikZero++;lastIk=ik;if(Mathf.Abs(walkSpeed-SapporoWalker.Jog)<.025f&&walker.Gait!=2)gaitOff++;
           if(step[1]>18||step[2]>18||step[0]>20||step[3]>22)large++;
           maxHip=Mathf.Max(maxHip,step[0]);maxSpine=Mathf.Max(maxSpine,step[1]);maxChest=Mathf.Max(maxChest,step[2]);maxHead=Mathf.Max(maxHead,step[3]);
           maxIkSpine=Mathf.Max(maxIkSpine,correction[1]);maxIkHead=Mathf.Max(maxIkHead,correction[3]);
           span=Mathf.Max(span,Mathf.Abs(Mathf.DeltaAngle(0,late[1].eulerAngles.y)));
         }
         V hp=root.InverseTransformPoint(bones[0].position);
         log.WriteLine(FormattableString.Invariant($"{id},{character},{sequence},{frame},{dt:F6},{walker.Gait:F7},{walker.StridePhase:F7},{walkSpeed*3.6f:F4},{turnBank:F4},{torsoLean:F4},{heading:F4},{step[0]:F4},{step[1]:F4},{step[2]:F4},{step[3]:F4},{correction[0]:F4},{correction[1]:F4},{correction[2]:F4},{correction[3]:F4},{hp.x:F5},{hp.y:F5},{hp.z:F5},{walker.PushingWall},{walker.Jump.Active}"));
       };
       IEnumerator Frames(string seq,int frames,Func<int,Vector2> buttons,Func<int,bool> around=null,Func<int,float> mouse=null,bool check=false,Action<int> beforeMove=null){
         sequence=seq;steady=check;
         for(int n=0;n<4;n++)prev[n]=localRot(n);
         frame=0;
         runLiveStep=()=>{
           int i=frame++;if(i>=frames)return;
           beforeMove?.Invoke(i);
           Vector2 keys=buttons(i);
           bool look=around?.Invoke(i)??false;
           UpdateWalkLook(look,keys,dt);
           float dx=mouse?.Invoke(i)??0;
           if(dx!=0)OrbitWalk(new Vector2(dx,0),0);
           int previousGaze=walker.Model.RunnerGazeSamples;MoveWalk(keys,dt);Place();gazeTotal++;if(walker.Model.RunnerGazeSamples!=previousGaze+1)gazeWrong++;
           // Read exactly the evaluated graph pose before other LateUpdates.
           for(int k=0;k<4;k++)post[k]=localRot(k);
           sampled=true;
         };
         while(frame<frames)yield return null;
         runLiveStep=null;yield return null;steady=false;
       }
       HanshinProofPose(open,bearing);if(!pace.Jogging)pace.Shift(0);
       yield return Frames("warmup",100,_=>Vector2.up);
       yield return Frames("fresh",90,_=>Vector2.up,check:true);
       // Real C look, release and keyboard automatic-follow.
       yield return Frames("orbit",90,_=>Vector2.up,_=>true,_=>180f/(90*2.4f),true);
       yield return Frames("orbitReturn",45,_=>Vector2.up,check:true);
       yield return Frames("steer",90,i=>new Vector2(i<45?.30f:-.3f,1),check:true);
       yield return Frames("coast",120,_=>Vector2.zero);
       for(int trial=0;trial<3;trial++){
         V a=railStart,d=railDirection;
         if(trial%2==1){for(float x=3.2f;x<6.8f;x+=.2f)if(surface.Snap(railStart+railDirection*x,out a)){d=-railDirection;break;}}
         feet=a;heading=yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;ResetWalkLook();walkCursorFree=false;pace.Stop();
         if(racing)ToggleRace();if(!pace.Jogging)pace.Shift(walkSpeed);
         yield return Frames("railApproach"+trial,100,_=>Vector2.up);
         float pre=V.Dot(feet-a,d);
         bool jumped=TryWalkJump(Vector2.up);
         yield return Frames("railVault"+trial,100,_=>Vector2.up,beforeMove:i=>{if(i==24)WalkShift(true,true,false);if(i==56)WalkShift(true,true,false);});
         Expect(jumped&&V.Dot(feet-a,d)>pre+1.0f,"runtime actual rail crossing "+id+" "+character+" "+trial);
         yield return Frames("railSwitch"+trial,80,_=>Vector2.up,beforeMove:i=>{if(i==0||i==35)WalkShift(true,true,false);});
         yield return Frames("railCoast"+trial,100,_=>Vector2.zero);
         // No fresh model or ResetStride; retain locomotion state exactly.
         feet=open;heading=yaw=Mathf.Atan2(bearing.x,bearing.z)*Mathf.Rad2Deg;ResetWalkLook();walkCursorFree=false;pace.Stop();
         if(!pace.Jogging)pace.Shift(walkSpeed);
         yield return Frames("resume"+trial,100,_=>Vector2.up);
         yield return Frames("after"+trial,100,_=>Vector2.up,check:true);
         yield return Frames("stop"+trial,100,_=>Vector2.zero);
       }
       Debug.Log($"[RunnerLive] {id} {character} samples={measured} torsoSpikes={large} maxHip={maxHip:F3} maxSpine={maxSpine:F3} maxChest={maxChest:F3} maxHead={maxHead:F3} automaticPostPoseIK={ikCount} noAutomaticPostPoseIK={ikZero} ikTransitions={ikAlternations} ikSpine={maxIkSpine:F3} ikHead={maxIkHead:F3} maxSpineYaw={span:F3}");
       Expect(large==0&&measured>=400,"rendered frame torso continuity "+id+" "+character);
       Debug.Log($"[RunnerLive] {id} {character} singleGaze={gazeTotal-gazeWrong}/{gazeTotal} gaitEdgeOff={gaitOff} heldFrames={gapFrames} heldPoseDrift={maxGap:F3}");
       Expect(gazeWrong==0&&gaitOff==0&&maxGap<1.0f,"single gaze pose ownership, exact jog blend and held-pose stability");
       probe.Observe=null;runLiveStep=null;StopWalk();foreach(var cv in canvases)if(cv)cv.enabled=true;log.Flush();
     }
   }
   }
   finally{runLiveStep=null;probe.Observe=null;Destroy(probe.gameObject);Time.captureFramerate=saveRate;foreach(var cv in canvases)if(cv)cv.enabled=true;}
   }
   Close();yield return null;Debug.Log("[RunnerLive] failures="+fail);Application.Quit(fail==0?0:3);
 }
}

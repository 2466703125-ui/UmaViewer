using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

// A course-specific adapter to the uploaded exploration controller. All
// steering, gait, camera-follow, look-around, gear queues, coasting, selection
// and speedometer remain the original SapporoExplore implementation.
public sealed partial class CourseScene {
 bool ExplorationPreview=>NaturalPreview||HanshinNativeActive;
 (string zh,string en,V point,float heading)[] ActiveWalkSpots{
 get{
 if(!HanshinNativeActive)return WalkSpots;
 if(KyotoActive)return hanshin.KyotoStops;
 if(ChukyoActive)return hanshin.ChukyoStops;
 if(KawasakiActive)return hanshin.KawasakiStops;
 if(TokyoActive)return hanshin.TokyoStops;
 // Hanshin Circuit.csv, sampled on the two home straights. The goal
 // transform follows the selected gate and can sit between the two rails.
 const float heading=-73.35f;
 var original=new[]{("草地直道","Turf",new V(281.0440f,0,75.8536f),heading),
 ("砂地跑道","Dirt",new V(267.6215f,0,54.0068f),heading),
 ("内场公园","Infield",new V(hanshin.BoardFocus.x,0,hanshin.BoardFocus.z)+new V(-6,0,10),-20f),
 ("看台入口","Grandstand",new V(hanshin.StandFocus.x,0,hanshin.StandFocus.z)+new V(-3,0,-13),0f)};
 if(!hanshin.Architecture||!hanshin.Architecture.Nigawa)return original;
 return original.Concat(new[]{
   ("仁川地下道","Underpass",new V(639,-5.60f,378),-90f),
   ("二层正门","Main gate",SapporoWalkSurface.HanshinCoord(161,371,5.55f),-162.26f),
   ("遛马观景廊","Parade ring",SapporoWalkSurface.HanshinCoord(176,331,5.55f),139f),
   ("三层看台","Level 3",SapporoWalkSurface.HanshinCoord(228.36f,265,8.308f),-162.26f),
   ("二层服务厅","2F Info",SapporoWalkSurface.HanshinCoord(175.9f,254,5.55f),-162.26f),
   ("四层指定席","4F Seats",SapporoWalkSurface.HanshinCoord(201.8f,240.74f,14.79f),17.74f),
   ("五层长廊","5F Gallery",SapporoWalkSurface.HanshinCoord(138,240.74f,20.32f),17.74f),
   ("六层团体室","6F Groups",SapporoWalkSurface.HanshinCoord(143.03f,240.74f,25.85f),17.74f),
   ("东电梯厅","East lifts",SapporoWalkSurface.HanshinCoord(71.06f,242.32f,5.55f),17.74f),
   ("西电梯厅","West lifts",SapporoWalkSurface.HanshinCoord(307.32f,242.32f,14.79f),17.74f),
   ("西翼坐席","West seats",SapporoWalkSurface.HanshinCoord(280.5f,237.71f,9.26f),-162.26f),
   ("看台前广场","Apron",SapporoWalkSurface.HanshinCoord(151,206,0),44f),
   ("颁奖区","Winner",SapporoWalkSurface.HanshinCoord(258,193,0),17.74f),
   ("中央马道","Chute",SapporoWalkSurface.HanshinCoord(168.91f,204,0),17.74f),
   ("计时大屏","Display",new V(156.54f,-.886f,87.14f),-157.4f),
   ("看台后庭","Rear court",SapporoWalkSurface.HanshinCoord(75,303,0),-162.26f),
   ("外圈弯道","Outer turn",new V(-420.9008f,.367f,-7.724f),8f),
   ("水沟障碍","Water",new V(111.6532f,-1.09894f,79.492f),-73.16f),
   ("斜穿竹栅","Bamboo",new V(144.059f,-.079f,-49.713f),54.78f),
   ("九号岔口","Fork",new V(-145.9523f,-1.115f,84.434f),39.48f),
   ("内场马道","Inner",SapporoWalkSurface.HanshinCoord(-25,94.3f,-1.447f),107.74f),
   ("直道马道","Outer",SapporoWalkSurface.HanshinCoord(47,186.69f,-2.034f),-72.26f),
   ("内场连廊","Crossing",SapporoWalkSurface.HanshinCoord(271,80.68f,-.75f),107.74f),
   ("看台坡道","Stand ramp",SapporoWalkSurface.HanshinCoord(278,193.25f,-.22f),107.74f),
   ("后直马道","Back road",SapporoWalkSurface.HanshinCoord(-347,9.4f,-.85f),-72.26f),
   ("内场岔口","Spur",SapporoWalkSurface.HanshinCoord(-258.6f,6.3f,-1.554f),178f),
   ("地下马道","Horseway",SapporoWalkSurface.HanshinCoord(139,257,-4.19f),-72.26f),
   ("亮相圈马道","Paddock ramp",SapporoWalkSurface.HanshinCoord(157,300.72f,.043f),-72.26f)
 }).ToArray();
 }}
 void HanshinProofPose(V p,V dir){
 feet=p;walkerPlaced=true;walkSpeed=turnBank=torsoLean=sprintView=0;
 pace=default;pace.SetRunner(walker.Profile,0);walker.Jump=default;walker.ResetStride();ResetWalkLook();
 heading=yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
 pitch=WalkHomePitch;radius=walkRadius=WalkHomeRadius;walkCursorFree=false;
 MoveWalk(Vector2.zero,0);Place();}
 IEnumerator SharedRunnerShot(string path,string name,bool close=false){
 var savedView=(focus,yaw,pitch,radius);if(close&&walker!=null){focus=walker.Model.transform.position+V.up*(.88f*walker.Model.BodyScale);yaw=heading+180;pitch=4;radius=2.35f;}
 var canvases=FindObjectsOfType<Canvas>(true).Where(c=>c.enabled).ToArray();
 foreach(var c in canvases)c.enabled=false;
 var frames=new CheckFrames(cam,true);
 float time=Time.timeScale;
 try{Time.timeScale=0;Place();if(HanshinNativeActive)hanshinClimate.SyncCamera();frames.Draw();var image=frames.Capture();
 File.WriteAllBytes(Path.Combine(path,name+".png"),image.EncodeToPNG());Destroy(image);}
 finally{frames.Dispose();Time.timeScale=time;foreach(var c in canvases)if(c)c.enabled=true;(focus,yaw,pitch,radius)=savedView;Place();}
 yield return null;
 }
 bool SharedCoatPair(string path,SapporoRunnerWeather coat){
 int changed=0,inside=0,drawn=0;
 var saved=coat.State;var view=(focus,yaw,pitch,radius);float t=Time.timeScale;
 var cv=FindObjectsOfType<Canvas>(true).Where(c=>c.enabled).ToArray();foreach(var c in cv)c.enabled=false;
 var f=new CheckFrames(cam,true);
 try{
 Time.timeScale=0;walker.Freeze(true);focus=walker.Model.transform.position+V.up*(.88f*walker.Model.BodyScale);yaw=heading+180;pitch=4;radius=2.35f;Place();
 Color32[] Shot(string n,out int width,out int height){f.Draw();var im=f.Capture();width=im.width;height=im.height;File.WriteAllBytes(Path.Combine(path,n+".png"),im.EncodeToPNG());var pixels=im.GetPixels32();Destroy(im);return pixels;}
 coat.State=default;var a=Shot("sapporo-rain-without-coat",out int w,out int h);int before=coat.DrawnSlots;
 coat.State=saved;var b=Shot("sapporo-rain-with-coat",out int w2,out int h2);drawn=coat.DrawnSlots-before;
 for(int i=0;i<Mathf.Min(a.Length,b.Length);i++){int delta=Mathf.Abs(a[i].r-b[i].r)+Mathf.Abs(a[i].g-b[i].g)+Mathf.Abs(a[i].b-b[i].b);
 if(delta>8){changed++;int x=i%w,y=i/w;if(x>w*.30f&&x<w*.70f&&y>h*.05f&&y<h*.95f)inside++;}}
 Debug.Log($"[SapporoMergedWeather] real-coat same frame drawnSlots={drawn} changed={changed} roleRegion={inside}");
 }finally{coat.State=saved;walker.Freeze(false);f.Dispose();Time.timeScale=t;foreach(var c in cv)if(c)c.enabled=true;(focus,yaw,pitch,radius)=view;Place();}
 return drawn>0&&inside>500&&inside>changed*.55f;
 }
 bool CanUseLocalRunnerForProof()=>!Config.Instance.DownloadMissingResources && Config.Instance.WorkMode!=WorkMode.Standalone;
 internal IEnumerator HanshinVerifyCommonExplore(string path,Action<bool,string> expect){
 if(!CanUseLocalRunnerForProof()){expect(false,"local-only configuration required for runner proof");yield break;}
 panel.Show();panel.Click("Explore");yield return null;panel.Click("Walk");yield return null;
 bool ready=walking&&walker!=null&&walker.Animated&&walker.CanRace&&surface!=null;
 expect(ready,"Hanshin uses original Explore page and common animated race controller");if(!ready)yield break;
 panel.Click("Travel1");yield return null;
 expect(walking&&walkSpot==1&&surface.MudFactorAt(feet)>.95f,"original Travel button locates actual Hanshin dirt");
 panel.Click("Travel0");yield return null;
 expect(walkSpot==0&&surface.MudFactorAt(feet)>.25f,"original Travel button locates actual Hanshin turf");
 bool barrier=surface.HanshinCollisionCheck(hanshin,out var start,out var bearing);expect(barrier,"Hanshin actual geometry blocks rails and supports parallel motion");
 if(barrier){
 HanshinProofPose(start,bearing);pace.Shift(0);
 for(int i=0;i<95;i++)MoveWalk(Vector2.up,1f/60);
 float stopped=V.Dot(feet-start,bearing);
 bool began=TryWalkJump(Vector2.up);float peak=0;
 for(int i=0;i<125;i++){MoveWalk(Vector2.up,1f/60);peak=Mathf.Max(peak,walker.Jump.Height);}
 float crossed=V.Dot(feet-start,bearing);Debug.Log($"[HanshinMergedWalk] rail approach={stopped:F2} crossed={crossed:F2} peak={peak:F2}");
 expect(began&&crossed>2.55f&&peak>.28f,"common jump controller crosses native Hanshin rail");
 yield return SharedRunnerShot(path,"hanshin-common-cross");
 }
 if(!surface.HanshinOpenRun(feet,out start,out bearing)){expect(false,"170m collision-validated route");yield break;}
 HanshinProofPose(start,bearing);ToggleRace();
 for(int i=1;i<=4;i++){if(i>1){WalkShift(true,false,false);WalkShift(false,true,false);}
 for(int k=0;k<110;k++)MoveWalk(Vector2.up,1f/60);
 Debug.Log($"[HanshinMergedWalk] common gear={pace.Gear} kmh={walkSpeed*3.6f:F2}");
 expect(pace.Gear==i&&walkSpeed>2,"common gear "+i+" running");}
 expect(walkSpeed>9,"original acceleration on Hanshin");
 yield return SharedRunnerShot(path,"hanshin-common-run");
 bool jump=TryWalkJump(Vector2.up),air=false;for(int i=0;i<90;i++){MoveWalk(Vector2.up,1f/60);air|=walker.Jump.Airborne;if(i==23)yield return SharedRunnerShot(path,"hanshin-common-jump");}
 expect(jump&&air,"common airborne motion");
 for(int i=0;i<300;i++)MoveWalk(Vector2.zero,1f/60);
 expect(walkSpeed<.2f,"common nonlinear coasting stops");
 // Leave the original native Explore page without breaking the character
 // session: the next real track button exercises its normal Close/StopWalk.
 panel.Show();panel.Click("Back");yield return null;
 if(FaceWeatherCheck)
 {
 int originalWeather=weather;
   // A CPU-accelerated gait check has many motion steps per rendered frame.
   // Rebase the preview springs and settle at normal frame cadence before an image.
   walker.Model.ResetDynamicBone();for(int i=0;i<30;i++){MoveWalk(Vector2.zero,1f/60);Place();yield return null;}
   panel.Click("Weather1");yield return new WaitForSecondsRealtime(2.2f);
   expect(SharedFacePair(path,"hanshin-overcast-face",true),"same-frame Hanshin overcast face matches its climate");yield return null;
   panel.Click("Weather2");yield return new WaitForSecondsRealtime(2.2f);
 expect(SharedFacePair(path,"hanshin-rain-face",true),"same-frame Hanshin rain face matches its climate");yield return null;
 panel.Click("Weather0");yield return new WaitForSecondsRealtime(2.2f);
 expect(SharedFacePair(path,"hanshin-clear-face",false),"Hanshin sunny face is original");yield return null;panel.Click("Weather"+originalWeather);yield return new WaitForSecondsRealtime(2.2f);
 }
 }
 internal IEnumerator VerifySapporoMergedWeather(string path,Action<bool,string> expect){
 expect(NaturalPreview&&selected=="10001","Sapporo original natural mode after track switch");
 if(!NaturalPreview||!CanUseLocalRunnerForProof()){expect(false,"Sapporo natural or local-only prerequisite");yield break;}
 panel.Show();panel.Click("Weather0");yield return null;panel.Click("Explore");yield return null;panel.Click("Walk");yield return null;
 if(!walking||walker==null||walker.WeatherCoat==null){expect(false,"real local Sapporo weather actor available");yield break;}
 var coat=walker.WeatherCoat;expect(coat.PartCount>0,"actual Sapporo runner weather material slots="+coat.PartCount);
 panel.Click("Travel1");yield return null;expect(walkSpot==1&&surface.MudFactorAt(feet)>.95f,"original Sapporo dirt route");
 panel.Click("Back");yield return null;
 if(FaceWeatherCheck){panel.Click("Weather1");yield return new WaitForSecondsRealtime(2.0f);Place();expect(SharedFacePair(path,"sapporo-overcast-face",true),"same-frame Sapporo overcast face matches its climate");yield return null;}
 panel.Click("Weather2");yield return null;
 for(int i=0;i<66;i++)MoveWalk(Vector2.zero,1f/30);
 yield return new WaitForSecondsRealtime(1.5f);Place();
 var wet=coat.State;Debug.Log($"[SapporoMergedWeather] stationary wet={wet.Wet:F3} mud={wet.Mud:F3} snow={wet.Snow:F3}");
 expect(wet.Wet>.99f&&wet.Mud<.01f,"rain while standing wets actual role, does not add mud");
 // Compare actual same camera and pose under the same weather/light, not
 // a clear-vs-storm exposure comparison. Face exclusion stays untouched.
 expect(SharedCoatPair(path,coat),"real rendered weather coat changes actor region under identical frame");yield return null;
 if(FaceWeatherCheck){expect(SharedFacePair(path,"sapporo-rain-face",true),"same-frame rain face darkens its skin only");yield return null;}
 V origin=feet;ToggleRace();for(int i=0;i<350&&V.Distance(feet,origin)<17;i++)MoveWalk(Vector2.up,1f/60);
 float moved=V.Distance(feet,origin);var mud=coat.State;Debug.Log($"[SapporoMergedWeather] dirt travel={moved:F2} wet={mud.Wet:F3} mud={mud.Mud:F3}");
 expect(moved>=12&&mud.Mud>.55f,"mud accumulates with actual dirt motion");
 yield return SharedRunnerShot(path,"sapporo-mud-role",true);
 panel.Click("Weather3");yield return null;for(int i=0;i<105;i++)MoveWalk(Vector2.zero,1f/30);yield return new WaitForSecondsRealtime(1.5f);Place();
 var snow=coat.State;Debug.Log($"[SapporoMergedWeather] snow={snow.Snow:F3} wet={snow.Wet:F3} mud={snow.Mud:F3}");
 expect(snow.Snow>=.99f&&Mathf.Abs(snow.Wet-.44f)<.04f,"actual role snow cover and slush");
 yield return SharedRunnerShot(path,"sapporo-snow-role",true);
 if(FaceWeatherCheck){expect(SharedFacePair(path,"sapporo-snow-face",true),"same-frame snow face darkens its skin");yield return null;}
 panel.Click("Weather0");yield return null;
 for(int i=0;i<160;i++)MoveWalk(Vector2.zero,1f/30);
 var clear=coat.State;Debug.Log($"[SapporoMergedWeather] cleared wet={clear.Wet:F3} mud={clear.Mud:F3} snow={clear.Snow:F3}");
 expect(clear.Wet==0&&clear.Mud==0&&clear.Snow==0,"coat fully clears on sunny day");
 yield return SharedRunnerShot(path,"sapporo-cleared-role",true);
 if(FaceWeatherCheck){expect(SharedFacePair(path,"sapporo-clear-face",false),"sunny face uses original shading and no face pass");yield return null;}
 panel.Show();panel.Click("Explore");yield return null;panel.Click("Walk");yield return null;expect(!walking&&walker==null,"original Explore exit releases role");panel.Click("Back");yield return null;
 }
}
internal sealed partial class SapporoWalkSurface {
 internal bool HanshinTravelSpot(V anchor,int index,out V destination){
 if(index>=4){
     // Explicit layer, no y=0 fallback through roofs or into the station street.
     return Snap(anchor,out destination)&&Mathf.Abs(anchor.y-destination.y)<.08f;
 }
 for(int ring=0;ring<=48;ring++)for(int i=0;i<(ring==0?1:24);i++){
 float a=i*Mathf.PI/12;V p=anchor+new V(Mathf.Cos(a),0,Mathf.Sin(a))*ring*1.5f;p.y=0;
 if(!Snap(p,out var hit)||!world.Raycast(hit+V.up*.22f,V.down,out var face,.54f,Floors|Platforms,QueryTriggerInteraction.Ignore))continue;
 string n=face.collider.gameObject.name;
 bool good=index==0?n.StartsWith("turf_"):index==1?n.StartsWith("dirt_"):n.StartsWith("base_lm")||n=="Hanshin actual landings";
 if(good){destination=hit;return true;}}
 destination=anchor;return false;}
 internal bool HanshinOpenRun(V around,out V point,out V bearing){
 for(int r=2;r<=48;r+=2)for(int j=0;j<20;j++){
 float a=j*Mathf.PI/10;V p=around+new V(Mathf.Cos(a),0,Mathf.Sin(a))*r;p.y=0;
 if(!Snap(p,out var f))continue;
 for(int k=0;k<16;k++){var dir=Quaternion.Euler(0,k*22.5f,0)*V.forward;V end=Move(f,dir*170,out bool hit);if(!hit&&V.Distance(end,f)>=168){point=f;bearing=dir;return true;}}}
 point=bearing=V.zero;return false;}
}

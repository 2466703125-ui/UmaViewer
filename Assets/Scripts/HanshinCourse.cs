using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

public sealed partial class CourseScene {
 HanshinClimate hanshinClimate; HanshinDetail hanshin;
 bool enhancedHanshin=true,enhancedTokyo=true,enhancedChukyo=true,enhancedKawasaki=true;
 bool ChukyoActive=>selected=="10007"&&HanshinNativeActive;
 bool KawasakiActive=>selected=="10103"&&HanshinNativeActive;
 static bool DetailedVenue(string id)=>id=="10006"||id=="10007"||id=="10008"||id=="10009"||id=="10103";
 string VenueLabel(bool zh){
    switch(selected){
       case "10006":return zh?"东京":"Tokyo";
       case "10007":return zh?"中京":"Chukyo";
       case "10008":return zh?"京都":"Kyoto";
       case "10009":return zh?"阪神":"Hanshin";
       case "10103":return zh?"川崎":"Kawasaki";
       default:return zh?"札幌":"Sapporo";
    }
 }
 bool VenueEnabled(string id){
    switch(id){
       case "10006":return enhancedTokyo;
       case "10007":return enhancedChukyo;
       case "10008":return enhancedKyoto;
       case "10009":return enhancedHanshin;
       case "10103":return enhancedKawasaki;
       default:return false;
    }
 }
 bool hanshinEnabled{
    get=>VenueEnabled(selected);
    set{
       switch(selected){
          case "10006":enhancedTokyo=value;break;
          case "10007":enhancedChukyo=value;break;
          case "10008":enhancedKyoto=value;break;
          case "10009":enhancedHanshin=value;break;
          case "10103":enhancedKawasaki=value;break;
       }
    }
 }
 bool TokyoActive=>selected=="10006"&&HanshinNativeActive;
 bool HanshinNativeActive=>DetailedVenue(selected)&&course&&hanshin&&hanshinClimate&&hanshinEnabled&&hanshinClimate.Rendering;
 // Called from the original SwitchTo, not a new track list or selector.
 // The existing 'weather' remains the logical user-selected value, while
 // the enhanced venue keeps native daylight geometry resident.
 bool HanshinNativeWeather(string id,int request){
 if(!DetailedVenue(id)||selected!=id||!course||!hanshinEnabled)return false;
 if(HanshinNativeActive){
   weather=request;hanshinClimate.SetWeather(request);panel.Refresh();return true;
 }
 if(weather==0&&HanshinAttach(request)){weather=request;panel.Refresh();return true;}
 return false;}
 bool HanshinNativePrepare(string id,ref int nextWeather,out int requested){
 requested=nextWeather;
 if(id=="10008" && Environment.GetCommandLineArgs().Contains("-kyoto-survey"))return false;
 if(!DetailedVenue(id)||!VenueEnabled(id))return false;
 if(id=="10103" && Environment.GetCommandLineArgs().Contains("-kawasaki-survey"))return false;
 nextWeather=0;return true;}
 void HanshinNativeLoaded(bool enhanced,int request){
 if(!enhanced||!DetailedVenue(selected)||!course)return;
 if(HanshinAttach(request))weather=request;else {hanshinEnabled=false;if(weather!=request)SwitchTo(selected,request);}
 }
 internal bool HanshinAttach(int requested=-1){
 if(!course||!DetailedVenue(selected)||!cam||!hanshinEnabled)return false;
 if(hanshin&&hanshin.transform.parent==course.transform&&hanshinClimate)return true;
 if(hanshin){hanshin.SetVisible(false);Destroy(hanshin.gameObject);}
 try{
   hanshin=selected=="10103"?HanshinDetail.MakeKawasaki(course.transform,sky,gateObject,startObject):
           selected=="10008"?HanshinDetail.MakeKyoto(course.transform):HanshinDetail.Make(course.transform,0,Shader.GetGlobalColor(FogId),selected);
   var args=Environment.GetCommandLineArgs();
   bool qa=args.Contains("-kawasaki-check")||args.Contains("-kyoto-check")||args.Contains("-chukyo-check")||args.Contains("-tokyo-check")||args.Any(s=>s.StartsWith("-hanshin-")&&s.EndsWith("-check"));
   hanshinClimate=HanshinClimate.Make(hanshin,course.transform,cam,precipitation,sky,requested<0?weather:requested,qa);
   hanshin.SetVisible(true);UpdateVisionCourse();
   Debug.Log("[HanshinNative] enhanced after original course selection: "+selected);
   return true;
 }catch(Exception ex){
   if(hanshin){hanshin.SetVisible(false);Destroy(hanshin.gameObject);}
   hanshin=null;hanshinClimate=null;
   Debug.LogWarning("[HanshinNative] preserving original course: "+ex);return false;
 }}
 void HanshinNativeClose(){
 if(DetailedVenue(selected)&&walking)StopWalk();
 if(hanshin)hanshin.SetVisible(false);
 hanshin=null;hanshinClimate=null;
 }
 void HanshinNativeToggle(){
 if(!course||!DetailedVenue(selected))return;
 int current=weather;
 if(hanshinEnabled){
  var h=hanshin;HanshinNativeClose();if(h)Destroy(h.gameObject);
  hanshinEnabled=false;weather=0;if(current!=0)SwitchTo(selected,current);else panel.Refresh();
 }
 else{hanshinEnabled=true;SwitchTo(selected,current);}
 }
 bool HanshinNativeKeys(){
 if(!course||!DetailedVenue(selected)||EditingText())return false;
 if(Input.GetKeyDown(KeyCode.F8))HanshinNativeToggle();
 if(!HanshinNativeActive)return false;
 hanshinClimate.Keys();
 if(ChukyoActive&&!walking&&Input.GetKeyDown(KeyCode.F5)){
   hanshin.Architecture.ToggleChukyoHurdles();
   panel.Refresh();
 }
 if(Input.GetKeyDown(KeyCode.Y)||Input.GetKeyDown(KeyCode.Alpha0)||Input.GetKeyDown(KeyCode.Keypad0)){
   bool back=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
   SwitchTo(selected,(weather+(back?3:1))%4);
 }
 if(Input.GetKeyDown(KeyCode.V))ToggleWalk();
 if(walking&&Input.GetKeyDown(KeyCode.R))ToggleRace();
 if(walking&&Input.GetKeyDown(KeyCode.K))CycleSpeedometer(false);
 if(walking&&Input.GetKeyDown(KeyCode.L))CycleSpeedometer(true);
 if(walking&&Input.GetKeyDown(KeyCode.B))Travel((walkSpot+1)%ActiveWalkSpots.Length);
 if(walking&&KyotoActive&&Input.GetKeyDown(KeyCode.F9))YodoGuide();
 if(!walking&&Input.GetKeyDown(KeyCode.F9)){hanshinView=(hanshinView+1)%4;HanshinView(hanshinView);}
 // Original CourseScene.LateUpdate proceeds to NavigateWalk or NavigateCourse.
 return false;
 }
 int hanshinView=-1;
 void HanshinView(int view){
 if(KyotoActive){KyotoView(view);return;}
 if(ChukyoActive){ChukyoView(view);return;}
 if(KawasakiActive){KawasakiView(view);return;}
 if(TokyoActive){TokyoView(view);return;}
 if(view==0){focus=hanshin.StandFocus; yaw=10;pitch=5;radius=28;}
 if(view==1){focus=hanshin.RailFocus;yaw=62;pitch=6;radius=7.6f;}
 if(view==2){focus=hanshin.BoardFocus;yaw=164;pitch=8;radius=66;}
 if(view==3){focus=hanshin.TreeFocus;yaw=42;pitch=12;radius=31;}
 Place();}
 internal bool HanshinProofReady(bool nativeSelector)=>course&&cam&&(nativeSelector||HanshinNativeActive);
 internal IEnumerator HanshinNativeSelectorChecks(){
 bool merged=Environment.GetCommandLineArgs().Contains("-hanshin-merged-check");testing=true;
 int fail=0;
 void Expect(bool ok,string text){if(!ok){fail++;Debug.LogError("[HanshinNativeCheck] FAILED "+text);}else Debug.Log("[HanshinNativeCheck] "+text);}
 var batch=Environment.GetCommandLineArgs().Contains("-batchmode");
 string path=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","NativeSelector");Directory.CreateDirectory(path);
 // Capture the actual loaded camera and the real Scene canvas. During a batch
 // screenshot only, put an overlay Canvas on the course camera, then restore.
 IEnumerator Capture(string n){
 if(!cam)yield break;Canvas.ForceUpdateCanvases();yield return null;
 var canv=UmaViewerUI.Instance.SceneList.GetComponentInParent<Canvas>().rootCanvas;
 var mode=canv.renderMode;var old=canv.worldCamera;float plane=canv.planeDistance;
 var f=new CheckFrames(cam,batch);
 try{
 if(batch&&mode==RenderMode.ScreenSpaceOverlay){canv.renderMode=RenderMode.ScreenSpaceCamera;canv.worldCamera=cam;canv.planeDistance=Mathf.Max(cam.nearClipPlane+.1f,.6f);Canvas.ForceUpdateCanvases();}
 if(batch)f.Draw();else yield return new WaitForEndOfFrame();
 var shot=f.Capture();File.WriteAllBytes(Path.Combine(path,n+".png"),shot.EncodeToPNG());Destroy(shot);
 }finally{canv.renderMode=mode;canv.worldCamera=old;canv.planeDistance=plane;f.Dispose();Canvas.ForceUpdateCanvases();}
 yield return null;}
 IEnumerator NativeSelect(string id){
 panel.Click("Tracks");yield return null;
 var sorted=Courses.Keys.OrderBy(x=>x).ToArray();int from=Array.IndexOf(sorted,selected)/8,to=Array.IndexOf(sorted,id)/8;
 while(from!=to){panel.Click(from<to?"Next":"Prev");from+=from<to?1:-1;yield return null;}
 yield return Capture("list-"+id);
 panel.Click("Option"+Array.IndexOf(sorted,id));yield return null;
 }
 panel.Show();yield return new WaitForSecondsRealtime(.7f);
 Expect(selected=="10001"&&course&&details&&FindObjectsOfType<HanshinDetail>().Length==0,"original selector opens Sapporo unchanged");
 yield return NativeSelect("10009");
 Expect(HanshinNativeActive&&weather==0&&selected=="10009"&&FindObjectsOfType<HanshinDetail>().Length==1,"selected Hanshin through original course list");
 Expect(radius>750&&pitch>50,"original overview camera preserved");
 yield return Capture("hanshin-main");
 int gate=Array.FindIndex(Choices,g=>g.title.Contains("大阪杯"));Expect(gate>=0,"original Osaka Hai event exists");
 if(gate>=0){
 panel.Click("Gates");yield return null;
 int from=gateIndex/8,to=gate/8;while(from!=to){panel.Click(from<to?"Next":"Prev");from+=from<to?1:-1;yield return null;}
 yield return Capture("osaka-gate-list");panel.Click("Option"+gate);yield return null;
 }
 Expect(CurrentRoute!=null&&CurrentRoute.distance==2000&&gateObject&&startObject,"native Osaka Hai 2000m gate and start");
 var savedCourse=course;var savedGate=gateObject;var savedStart=startObject;
 panel.Click("StartView");yield return null;var position=cam.transform.position;
 panel.Click("Weather2");yield return null;
 Expect(course==savedCourse&&gateObject==savedGate&&startObject==savedStart&&weather==2&&hanshinClimate.Weather==2&&cam.transform.position==position,"native rain button preserves course gate start and camera");
 yield return new WaitForSecondsRealtime(2.35f);Expect(hanshinClimate.Climate.y>.985f,"native rain completed smooth transition");
 yield return Capture("osaka-rain-start");
 panel.Click("StartToggle");yield return null;Expect(!startObject&&gateObject,"native start visibility off");
 panel.Click("StartToggle");yield return null;Expect(startObject&&gateObject,"native start visibility on");
 if(merged)yield return HanshinVerifyCommonExplore(path,Expect);
 yield return NativeSelect("10001");
 Expect(selected=="10001"&&course&&details&&DisplayWeather==2&&!walking&&FindObjectsOfType<HanshinClimate>(true).Length==0,"original Sapporo selection unaffected after Hanshin");
 if(merged)yield return VerifySapporoMergedWeather(path,Expect);
 int expected=weather;
 yield return NativeSelect("10009");
 Expect(HanshinNativeActive&&weather==expected&&hanshinClimate.Weather==expected&&FindObjectsOfType<HanshinDetail>(true).Length==1,"re-enter Hanshin without duplicate stage");
 panel.Click("Weather2");yield return null;
 HanshinNativeToggle();yield return null;Expect(!HanshinNativeActive&&course&&weather==2,"F8 restores native rain");
 HanshinNativeToggle();yield return null;Expect(HanshinNativeActive&&weather==2,"F8 reenables enhanced rain");
 panel.Click("Weather0");yield return null;Expect(weather==0&&hanshinClimate.Weather==0,"native clear weather button");
 var tab=UmaViewerUI.Instance.SceneList.transform.parent;
 var unload=tab.GetComponentsInChildren<UnityEngine.UI.Button>().First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentMethodName(i)=="UnloadProp"));
 unload.onClick.Invoke();yield return null;yield return null;
 Expect(!course&&!startObject&&FindObjectsOfType<HanshinDetail>(true).Length==0&&FindObjectsOfType<HanshinClimate>(true).Length==0,"original Unload Scene cleaned all");
 Expect(panel.Misses==0,"native button pointer hits="+panel.Misses);
 Debug.Log("[HanshinNativeCheck] failures="+fail);Application.Quit(fail==0?0:3);}
 internal IEnumerator HanshinDXRChecks(){
 HanshinView(1);hanshinClimate.SyncCamera();
 if(!hanshinClimate||!hanshinClimate.Rendering){Application.Quit(3);yield break;}
 foreach(var cv in FindObjectsOfType<Canvas>())cv.enabled=false;
 var frames=new CheckFrames(cam,Environment.GetCommandLineArgs().Contains("-batchmode"));
 string path=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","DXR");Directory.CreateDirectory(path);
 int fail=0;IEnumerator Capture(string n){if(Environment.GetCommandLineArgs().Contains("-batchmode")){hanshinClimate.SyncCamera();frames.Draw();yield return null;}else yield return new WaitForEndOfFrame();var shot=frames.Capture();File.WriteAllBytes(Path.Combine(path,n+".png"),shot.EncodeToPNG());Destroy(shot);}
 yield return Capture("raster");hanshinClimate.SetQuality(3);hanshinClimate.SetRays(true);
 if(!SapporoQuality.SupportsRays){yield return null;if(hanshinClimate.RayActive)fail++;Debug.Log("[HanshinRayCheck] hardware unavailable: verified raster fallback");}
 else{
   float timeout=Time.realtimeSinceStartup+45;while(!hanshinClimate.RayActive&&Time.realtimeSinceStartup<timeout){frames.Draw();yield return null;}
   if(!hanshinClimate.RayActive){fail++;Debug.LogError("[HanshinRayCheck] DXR failed to start");}
   else{
   for(int k=0;k<16;k++){frames.Draw();yield return null;}var pass=hanshinClimate.Ray;
   var rb=UnityEngine.Rendering.AsyncGPUReadback.Request(pass.Output,0,TextureFormat.RGBAFloat);while(!rb.done)yield return null;
   int valid=0,occluded=0;
   if(!rb.hasError){var a=rb.GetData<Color>();for(int k=0;k<a.Length;k++){var p=a[k];if(p.a>0&&p.a<1300&&!float.IsNaN(p.r)){valid++;if(p.r<.8f)occluded++;}}}
   Debug.Log($"[HanshinRayCheck] instances={pass.InstanceCount} visibility={pass.Output.width}x{pass.Output.height} samples={pass.Samples} valid={valid} shadow={occluded}");
   if(valid<1000||occluded<10)fail++;yield return Capture("dxr");
   hanshinClimate.SetTime(3,true);hanshinClimate.SetWeather(2,true);for(int k=0;k<16;k++)yield return null;yield return Capture("rain-night");
   hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);hanshinClimate.Photo(64);timeout=Time.realtimeSinceStartup+65;
   while(pass.PhotoCount<64&&Time.realtimeSinceStartup<timeout&&!pass.Failed){frames.Draw();yield return null;}
   Debug.Log($"[HanshinRayCheck] photo={pass.PhotoCount} pathFrames={pass.PathFrameCount}");if(pass.PhotoCount!=64||pass.PathFrameCount<1)fail++;yield return Capture("photo64");
   }
 }
 hanshinClimate.SetRays(false);yield return null;if(hanshinClimate.Ray!=null||hanshinClimate.RayActive)fail++;
 frames.Dispose();Close();yield return null;yield return null;if(FindObjectsOfType<HanshinClimate>(true).Length!=0)fail++;
 Debug.Log("[HanshinRayCheck] failures="+fail);Application.Quit(fail==0?0:3);}
 internal IEnumerator HanshinStudioChecks(){
 HanshinView(1);hanshinClimate.SyncCamera();
 if(!hanshinClimate||!hanshinClimate.Rendering){Debug.LogError("[HanshinStudio] no climate");Application.Quit(3);yield break;}
 foreach(var cv in FindObjectsOfType<Canvas>())cv.enabled=false;
 var frames=new CheckFrames(cam,Environment.GetCommandLineArgs().Contains("-batchmode"));
 string path=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","Studio");Directory.CreateDirectory(path);
 var saved=course; var cameraPos=cam.transform.position; int fail=0;
 IEnumerator Capture(string name){for(int i=0;i<9;i++){hanshinClimate.SyncCamera();frames.Draw();yield return null;}if(!Environment.GetCommandLineArgs().Contains("-batchmode"))yield return new WaitForEndOfFrame();var shot=frames.Capture();File.WriteAllBytes(Path.Combine(path,name+".png"),shot.EncodeToPNG());Destroy(shot);}
 hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);hanshinClimate.SetWeather(2);bool partial=false;float started=Time.unscaledTime;while(Time.unscaledTime-started<2.3f){partial|=hanshinClimate.Climate.y>.05f&&hanshinClimate.Climate.y<.95f;yield return null;}if(!partial||hanshinClimate.Climate.y<.99f||course!=saved)fail++;Debug.Log($"[HanshinStudio] gradual rain={partial} wet={hanshinClimate.Climate.y:F2}");
 for(int h=0;h<4;h++)for(int w=0;w<4;w++){hanshinClimate.SetTime(h,true);hanshinClimate.SetWeather(w,true);yield return Capture($"light{h}-weather{w}");
 if(!hanshinClimate.Rendering||course!=saved||cam.transform.position!=cameraPos||hanshinClimate.Period!=h||hanshinClimate.Weather!=w){fail++;Debug.LogError("[HanshinStudio] invalid weather "+w+" hour "+h);}
 else Debug.Log($"[HanshinStudio] time={h} weather={w} OK");}
 hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);
 for(int mode=1;mode<=3;mode++){
 hanshinClimate.SetAA(mode);yield return Capture("AA-"+mode);
 bool taa=hanshinClimate.Temporal,fsr=hanshinClimate.Upscaled;
 Debug.Log($"[HanshinStudio] AA={mode} taa={taa} fsr={fsr}");if((mode!=3&&!taa)||(mode!=1&&!fsr))fail++;}
 hanshinClimate.SetAA(0);hanshin.SetVisible(false);yield return null; if(hanshinClimate.Rendering)fail++;
 hanshin.SetVisible(true);yield return null; if(!hanshinClimate.Rendering)fail++;
 frames.Dispose();Close();yield return null;yield return null;if(FindObjectsOfType<HanshinClimate>(true).Length!=0)fail++;
 Debug.Log("[HanshinStudio] failures="+fail);Application.Quit(fail==0?0:3);}
 internal IEnumerator HanshinChecks(){
 string path=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","Hanshin");Directory.CreateDirectory(path);
 foreach(var cv in FindObjectsOfType<Canvas>())cv.enabled=false;
 string[] views={"grandstand","rail","screen","trees","overview"};int fail=0;
 for(int i=0;i<views.Length;i++){
 if(i<4)HanshinView(i);else{Overview();Place();}
 foreach(bool on in new[]{false,true}){hanshin.SetVisible(on);
 for(int k=0;k<7;k++)yield return null;yield return new WaitForEndOfFrame();var image=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(Path.Combine(path,views[i]+(on?"-new":"-old")+".png"),image.EncodeToPNG());Destroy(image);}
 }
 for(int w=0;w<4;w++){if(w>0){SwitchTo("10009",w);yield return null;HanshinAttach();}if(!hanshin||hanshin.Weather!=w||hanshin.Spans<700||hanshin.Ground!=4||hanshin.Tiers<30||hanshin.Boards!=1||hanshin.Flags<1||hanshin.Trees==0){fail++;Debug.LogError("[HanshinCheck] missing geometry w="+w);}
 else Debug.Log("[HanshinCheck] weather="+w+" OK");}
 Close();yield return null;yield return null;if(FindObjectsOfType<HanshinDetail>(true).Length!=0){fail++;Debug.LogError("[HanshinCheck] leaked stage");}
 Debug.Log("[HanshinCheck] failures="+fail);Application.Quit(fail==0?0:3);}
}
[DefaultExecutionOrder(100)]
internal sealed class HanshinCourseDriver:MonoBehaviour {
 CourseScene scene;string check;bool started;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Boot(){
 var args=Environment.GetCommandLineArgs();
 string flag=args.FirstOrDefault(x=>x=="-hanshin-native-check"||x=="-hanshin-merged-check"||x=="-hanshin-studio-check"||x=="-hanshin-dxr-check"||x=="-hanshin-run-check"||x=="-hanshin-run-live-check"||x=="-hanshin-refine-survey"||x=="-hanshin-architecture-audit"||x=="-hanshin-vision-check"||x=="-hanshin-front-check"||x=="-hanshin-wings-check"||x=="-hanshin-levels-check"||x=="-hanshin-clearance-check"||x=="-hanshin-field-check"||x=="-hanshin-seams-check"||x=="-hanshin-shadow-check"||x=="-hanshin-perf-check");
 if(flag==null)return;
 Debug.unityLogger.logEnabled=true;
 var go=new GameObject("Hanshin • proof (not a selector)");DontDestroyOnLoad(go);go.AddComponent<HanshinCourseDriver>().check=flag;}
 void Update(){if(started)return;try{if(!scene)scene=FindObjectOfType<CourseScene>();if(!scene||!scene.HanshinProofReady(check=="-hanshin-native-check"||check=="-hanshin-merged-check"||check=="-hanshin-run-check"||check=="-hanshin-run-live-check"||check=="-hanshin-shadow-check"||check=="-hanshin-perf-check"))return;
 started=true;
 StartCoroutine(check=="-hanshin-vision-check"?scene.HanshinVisionChecks():check=="-hanshin-front-check"?scene.HanshinFrontChecks():check=="-hanshin-wings-check"?scene.HanshinWingsChecks():check=="-hanshin-levels-check"?scene.HanshinLevelsChecks():check=="-hanshin-clearance-check"?scene.HanshinClearanceChecks():check=="-hanshin-field-check"?scene.HanshinFieldChecks():check=="-hanshin-shadow-check"?scene.HanshinShadowChecks():check=="-hanshin-perf-check"?scene.HanshinPerformanceChecks():check=="-hanshin-seams-check"?scene.HanshinSeamChecks():check=="-hanshin-architecture-audit"?scene.HanshinArchitectureAudit():check=="-hanshin-refine-survey"?scene.HanshinRefinementSurvey():check=="-hanshin-run-live-check"?scene.HanshinRunLiveChecks():check=="-hanshin-run-check"?scene.HanshinRunChecks():check=="-hanshin-native-check"||check=="-hanshin-merged-check"?scene.HanshinNativeSelectorChecks():check=="-hanshin-dxr-check"?scene.HanshinDXRChecks():scene.HanshinStudioChecks());}
 catch(Exception ex){Debug.LogException(ex);Application.Quit(4);}}
}

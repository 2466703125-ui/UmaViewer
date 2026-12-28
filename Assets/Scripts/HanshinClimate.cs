using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using V=UnityEngine.Vector3;

// Independent per-camera climate for Hanshin. Original game mats, settings and
// precipitation remain untouched; they are hidden only while this stage is active.
[DefaultExecutionOrder(1200)]
internal sealed class HanshinClimate:MonoBehaviour {
 Camera cam; UniversalAdditionalCameraData data; CameraOverrideOption depth,opaque;
 HanshinDetail detail; Transform venue; GameObject originalRain,originalSky;
 HanshinVenueFinish finish; bool showAudience;
 KawasakiRunnerMask runnerMask;
 internal int RunnerMaskDraws=>runnerMask?.Draws??0;
 bool rainOriginal,used,menu=false,hideUi,stats,disposed;
 Material air,drops; MeshRenderer overlay,falling;
 readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
 SapporoReconstruction reconstruction; HanshinRayLight ray;bool wantsRays;string rayStatus="关闭";int exposure;
 internal HanshinRayLight Ray=>ray;
 internal KyotoRunnerMask MaskRunner(Transform root)=>new KyotoRunnerMask(root,cam,air);
 int quality=2,aa,period=1,weather;
 Vector3 climate,target,initial; Vector4 day,dayFrom;
 float change,timeChange,frameMs; readonly Vector3[] forecast={V.zero,new V(.82f,0,0),new V(.96f,1,0),new V(.85f,0,1)};
 static readonly Vector4[] hours={new Vector4(1,0,0,0),Vector4.zero,new Vector4(0,1,0,.54f),new Vector4(0,0,1,1)};
 // Kansai-facing art direction. Keep daylight azimuth separate from Sapporo's geographic poses.
 static readonly V[] rays={new V(.92f,.23f,.32f).normalized,new V(-.28f,.94f,-.18f).normalized,new V(-.96f,.19f,-.24f).normalized,new V(.22f,.65f,-.73f).normalized};
 V sun,sunFrom;
 internal int Weather=>weather; internal int Period=>period; internal Vector3 Climate=>climate;
 // Rain and snow already carry their own cloud cover in climate.x.
 // Recover just the overcast preset's share, including interrupted fades.
 internal float OvercastWeight=>Mathf.Clamp01((climate.x-forecast[2].x*climate.y-forecast[3].x*climate.z)/forecast[1].x);
 internal Vector4 Daylight=>day;
 internal bool Temporal=>reconstruction?.Temporal==true;internal bool Upscaled=>reconstruction?.Upscaled==true;
 internal bool RayActive=>ray!=null&&!ray.Failed&&ray.Output&&ray.Samples>0;
 internal bool Rendering=>used&&overlay&&overlay.enabled;
 internal Transform Venue=>venue;
 internal int GlazingTriangles=>finish?.GlassTriangles??0;
 internal bool RefinedSky=>finish?.SkyReady==true;
 internal int AudienceParts=>finish?.AudienceParts??0;
 internal void ShowAudience(bool on){showAudience=on;finish?.Audience(on);}
 internal void ShowWalkerShadow(bool on){finish?.ShowShadow(on);}
 internal void ProofShadowMode(bool legacy,bool biasOnly){finish?.ProofShadowMode(legacy,biasOnly);}
 T Own<T>(T x)where T:UnityEngine.Object {owned.Add(x);return x;}
 public static HanshinClimate Make(HanshinDetail d,Transform parent,Camera camera,GameObject nativeRain,GameObject nativeSky,int weather,bool check){
 var g=new GameObject("Hanshin • weather and camera lighting");g.transform.SetParent(d.transform,false);
 var c=g.AddComponent<HanshinClimate>();c.detail=d;c.venue=parent;c.cam=camera;c.originalRain=nativeRain;c.originalSky=nativeSky;c.hideUi=check;c.weather=weather;c.climate=c.initial=c.target=c.forecast[weather];c.sun=c.sunFrom=rays[1];
 try{c.Build();c.EnableCamera();return c;}catch{g.SetActive(false);Destroy(g);throw;}}
 void Build(){
 data=cam.GetComponent<UniversalAdditionalCameraData>();if(!data)throw new InvalidOperationException("Hanshin requires the URP course camera");
 var a=Resources.Load<Shader>("HanshinClimate");var b=Resources.Load<Shader>("HanshinPrecipitation");if(!a||!b||!a.isSupported||!b.isSupported)throw new InvalidOperationException("Hanshin climate shader missing");
 air=Own(new Material(a));drops=Own(new Material(b));
 finish=new HanshinVenueFinish(venue,transform,originalSky,air,detail.Tokyo||detail.Kyoto||detail.Chukyo||detail.Kawasaki);
 overlay=Part("Atmosphere",Own(new Mesh{vertices=new[]{new V(-1,-1,0),new V(3,-1,0),new V(-1,3,0)},triangles=new[]{0,1,2},bounds=new Bounds(V.zero,V.one*500000)}),air);
 var m=Own(new Mesh{name="Local weather volume",indexFormat=IndexFormat.UInt32});const int n=24576;var p=new List<V>(n*4);var uv=new List<Vector2>(n*4);var cols=new List<Color32>(n*4);var inds=new List<int>(n*6);var rnd=new System.Random(10009);
 for(int k=0;k<n;k++){var v=new V((float)rnd.NextDouble(),(float)rnd.NextDouble(),(float)rnd.NextDouble());var c=new Color32((byte)rnd.Next(256),(byte)rnd.Next(256),(byte)rnd.Next(256),255);
 int i=p.Count;for(int j=0;j<4;j++){p.Add(v);uv.Add(new Vector2(j==0||j==3?-1:1,j<2?-1:1));cols.Add(c);}
 inds.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});}
 m.SetVertices(p);m.SetUVs(0,uv);m.SetColors(cols);m.SetTriangles(inds,0,false);m.bounds=new Bounds(V.zero,V.one*500000);m.UploadMeshData(true);
 falling=Part("Weather volume",m,drops);falling.enabled=false;
 foreach(var mat in new[]{air,drops}){
     mat.SetVector("_StandCenter",detail.StandFocus);
     if(detail.Architecture&&detail.Architecture.Roof){
         if(mat==air&&detail.Architecture.GroveLight)mat.SetTexture("_GroveLight",detail.Architecture.GroveLight);
         if(mat==air&&detail.Architecture.ApronLight)mat.SetTexture("_ApronLight",detail.Architecture.ApronLight);
         mat.SetTexture("_FieldDepth",detail.Architecture.Roof);mat.SetFloat("_FieldActive",detail.Kyoto?3:(detail.Tokyo||detail.Chukyo||detail.Kawasaki)?2:1);
         if(mat==air&&detail.Kawasaki){
             mat.SetFloat("_KawasakiSite",1);
             var glass=detail.Architecture.KawasakiGlazing;
             if(glass&&finish.SkyReady){
                 glass.SetTexture("_Sky",air.GetTexture("_Sky"));
                 glass.SetTexture("_CloudNoise",air.GetTexture("_CloudNoise"));
                 glass.SetFloat("_WeatherSky",1);
             }
         }
     }
 }
 Debug.Log("[HanshinClimate] initialized camera and 24576 rain/snow particles");}
 MeshRenderer Part(string name,Mesh mesh,Material mat){var g=new GameObject(name);g.transform.SetParent(transform,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return r;}
 void EnableCamera(){if(used||!data||!overlay)return;used=true;depth=data.requiresDepthOption;opaque=data.requiresColorOption;data.requiresDepthOption=data.requiresColorOption=CameraOverrideOption.On;
 if(originalRain){rainOriginal=originalRain.activeSelf;originalRain.SetActive(false);}
 if(detail.Kawasaki)runnerMask=new KawasakiRunnerMask(cam,detail.Architecture,air);
 finish?.Enable(showAudience);overlay.enabled=true;SetAA(aa);ApplyFrame();if(wantsRays)SetRays(true);}
 internal void SetWeather(int w,bool instant=false){weather=Mathf.Clamp(w,0,3);initial=climate;target=forecast[weather];change=Time.unscaledTime;if(instant)initial=climate=target;}
 internal void SetTime(int slot,bool instant=false){period=(slot+4)%4;dayFrom=day;sunFrom=sun;timeChange=Time.unscaledTime;if(instant){day=dayFrom=hours[period];sun=sunFrom=rays[period];}}
 internal void SetQuality(int n){quality=Mathf.Clamp(n,0,3);detail.DetailDistance=new[]{130,195,260,360}[quality];ApplyFrame();}
 internal void SetAA(int mode){aa=Mathf.Clamp(mode,0,3);reconstruction?.Dispose();reconstruction=used&&aa!=0?new SapporoReconstruction(cam,aa):null;}
 internal void SetRays(bool on){
 wantsRays=on;ray?.Dispose();ray=null;air.SetFloat("_Trace",0);exposure=0;
 if(!on||!used){rayStatus="关闭";return;}
 if(!SapporoQuality.SupportsRays){rayStatus="此设备未启用DX12/DXR，使用光栅";Debug.Log("[HanshinDXR] raster fallback");return;}
 try{
 var all=venue.GetComponentsInChildren<MeshFilter>();
 var terrain=Array.Find(all,f=>f.name=="base_lm00"&&f.sharedMesh);
 if(!terrain)throw new InvalidOperationException("missing actual Hanshin receiver");
 bool Cast(MeshFilter f){if(!f||!f.sharedMesh||f==terrain)return false;string n=f.name;
 if(detail.Kawasaki)return n.StartsWith("Kawasaki | ") && f.TryGetComponent<Renderer>(out var site) && site.enabled;
 if(n=="base_lm01"||n=="turf_lm00"||n=="turf_lm01"||n=="dirt_lm00"||n=="dirt_lm01"||n=="base01"||n=="base02"||n=="base03"||n=="base04"||n=="monitor_A")return true;
 if(n.StartsWith("fence0")&&!n.EndsWith("_H")||n.StartsWith("rachi")&&!n.Contains("shadow")&&!n.EndsWith("_H"))return true;
 return n.StartsWith("Chukyo | ")||n.StartsWith("Kyoto | ")||n.StartsWith("Tokyo | ")||n.StartsWith("Hanshin Nigawa ")||n.StartsWith("Circuit ·")||n.StartsWith("Hanshin · four")||n.StartsWith("Infield · wind")||n.StartsWith("Outer planting")||n.StartsWith("Hanshin original seat blocks")||n.StartsWith("Hanshin surveyed fascia")||n.StartsWith("Hanshin rear elevation")||n.StartsWith("Hanshin paddock oval")||n.StartsWith("Hanshin original Turf Vision")||n.StartsWith("Hanshin surveyed missing concourse")||
      n.StartsWith("Hanshin original balcony")||n.StartsWith("Hanshin lower tunnel")||n.StartsWith("Hanshin solid original seat")||
      n.StartsWith("Hanshin connected upper")||n.StartsWith("Hanshin matched low eastern")||n.StartsWith("Hanshin landscaped visible")||
      n.StartsWith("Hanshin central public stairs")||n.StartsWith("Hanshin actual jamb")||n.StartsWith("Hanshin inner structural")||
      n.StartsWith("Hanshin graded rear transition")||n.StartsWith("Hanshin closed native glass backs")||n.StartsWith("Hanshin actual west canopy");}
 var casters=new List<MeshFilter>();foreach(var f in all)if(Cast(f))casters.Add(f);
 ray=new HanshinRayLight(cam,air,transform,casters,terrain,null){Stride=quality==3?2:quality==2?3:4,StandCenter=detail.StandFocus,Sun=sun,Day=day};rayStatus="启动中";
 if(ray.InstanceCount<20)throw new InvalidOperationException("incomplete DXR geometry");
 }catch(Exception e){ray?.Dispose();ray=null;air.SetFloat("_Trace",0);rayStatus="光栅回退";Debug.LogWarning("[HanshinDXR] fallback "+e.Message);}}
 internal void Photo(int n){if(ray==null||ray.Failed)return;exposure=n;ray.PhotoSamples=n;}
 internal void SetPanel(bool visible)=>hideUi=!visible;
 void OnEnable(){EnableCamera();}
 void LateUpdate(){if(!used||!cam)return;
 float wt=Mathf.SmoothStep(0,1,(Time.unscaledTime-change)/2.1f);
 climate=V.Lerp(initial,target,wt);float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-timeChange)/1.6f);day=Vector4.Lerp(dayFrom,hours[period],t);sun=V.Slerp(sunFrom,rays[period],t);
 frameMs=Mathf.Lerp(frameMs,Time.unscaledDeltaTime*1000,.08f);ApplyFrame();}
 internal void SyncCamera()=>ApplyFrame();
 void ApplyFrame(){if(!used||!air||!cam)return;if(detail.Architecture){detail.Architecture.UpdateDetail(cam.transform.position);detail.Architecture.VisionWeather(weather);}if(detail.Nature)detail.Nature.UpdateForCamera(cam);if(detail.Kyoto)detail.KyotoFrame(cam,weather,period);else if(detail.Chukyo)detail.ChukyoFrame(cam,weather,period);else if(detail.Tokyo)detail.TokyoFrame(cam,weather,period);finish?.Frame(climate,day,sun);float tan=Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f);
 air.SetVector("_Forward",cam.transform.forward);air.SetVector("_Right",cam.transform.right*tan*cam.aspect);air.SetVector("_Up",cam.transform.up*tan);air.SetVector("_SunDir",sun);air.SetFloat("_Reflections",new[]{0,6,10,16}[quality]);
 foreach(var mat in new[]{air,drops}){mat.SetVector("_Climate",climate);mat.SetVector("_Day",day);}
 falling.enabled=(climate.y+climate.z)>.003f;
 if(ray!=null){if(ray.Failed){ray.Dispose();ray=null;air.SetFloat("_Trace",0);rayStatus="光栅回退";}else{ray.Sun=sun;ray.Day=day;ray.Stride=exposure>0?2:quality==3?2:quality==2?3:4;rayStatus=RayActive?$"DXR {ray.Output.width}×{ray.Output.height} · {ray.Samples}帧":"启动中";}} }
 static readonly string[] W={"晴","阴","雨","雪"},T={"清晨","正午","黄昏","夜晚"},Q={"低","中","高","极高"},A={"原始","TAA","TAA+FSR","FSR"};
 GUIStyle box,button;
 void OnGUI(){if(!used||hideUi)return;
 if(box==null){box=new GUIStyle(GUI.skin.box){font=UiLocale.FontFor(LabelWeight.Medium),fontSize=15,alignment=TextAnchor.MiddleLeft};button=new GUIStyle(GUI.skin.button){font=UiLocale.FontFor(LabelWeight.Medium),fontSize=14};}
 if(!menu)return;
 GUILayout.BeginArea(new Rect(15,110,310,380),box);GUILayout.BeginHorizontal();GUILayout.Label(detail.Kawasaki?"川崎 · 画质与时间":detail.Kyoto?"京都 · 画质与时间":detail.Chukyo?"中京 · 画质与时间":detail.Tokyo?"东京 · 画质与时间":"阪神 · 画质与时间",button);if(GUILayout.Button("–",button,GUILayout.Width(42)))menu=false;GUILayout.EndHorizontal();
 void Row(string title,string[] items,int selected,Action<int> select){GUILayout.Label(title,box);GUILayout.BeginHorizontal();for(int k=0;k<items.Length;k++){var old=GUI.backgroundColor;if(k==selected)GUI.backgroundColor=new Color(.35f,.82f,.63f);if(GUILayout.Button(items[k],button))select(k);GUI.backgroundColor=old;}GUILayout.EndHorizontal();}
 Row("时段",T,period,i=>SetTime(i));Row("近景细节与湿面反射",Q,quality,SetQuality);Row("抗锯齿 / 超分辨率",A,aa,SetAA);
 GUILayout.BeginHorizontal();if(GUILayout.Button("DXR F4",button))SetRays(!wantsRays);if(GUILayout.Button(exposure>0?"结束摄影":"摄影64帧",button))Photo(exposure>0?0:64);GUILayout.EndHorizontal();GUILayout.Label(rayStatus,box);
 GUILayout.Label("V 探索 · R 赛跑 · Shift 换挡 · 空格跳",box);
 bool audience=GUILayout.Toggle(showAudience,"  显示原版看台观众");if(audience!=showAudience)ShowAudience(audience);
 stats=GUILayout.Toggle(stats,"  帧率及帧间隔");if(stats)GUILayout.Label($"{(1000/Mathf.Max(1,frameMs)):F1} FPS   {frameMs:F1} ms",box);GUILayout.EndArea();}
 internal void Keys(){if(hideUi||!Application.isFocused)return;if(Input.GetKeyDown(KeyCode.F4))SetRays(!wantsRays);if(Input.GetKeyDown(KeyCode.P))Photo(exposure>0?0:64);if(Input.GetKeyDown(KeyCode.F10)||Input.GetKeyDown(KeyCode.F1))menu=!menu;if(Input.GetKeyDown(KeyCode.F2))stats=!stats;if(Input.GetKeyDown(KeyCode.J))SetAA((aa+1)%4);if(Input.GetKeyDown(KeyCode.T))SetTime(period+1);}
 void OnDisable(){if(!used)return;used=false;runnerMask?.Dispose();runnerMask=null;ray?.Dispose();ray=null;reconstruction?.Dispose();reconstruction=null;if(data){data.requiresDepthOption=depth;data.requiresColorOption=opaque;}if(originalRain)originalRain.SetActive(rainOriginal);finish?.Disable();if(overlay)overlay.enabled=false;}
 void OnDestroy(){OnDisable();if(disposed)return;disposed=true;finish?.Dispose();finish=null;foreach(var x in owned)if(x)Destroy(x);}
}

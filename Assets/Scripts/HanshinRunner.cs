using System;
using UnityEngine;
using V=UnityEngine.Vector3;

// Runner shares the established character rig, locomotion and physics queries.
// The Hanshin driver owns camera, controls and lifetime separately.
[DefaultExecutionOrder(1100)]
internal sealed class HanshinRunner:MonoBehaviour {
 Camera cam; Action<Camera> sync; HanshinDetail detail; SapporoWalkSurface surface; SapporoWalker walker;SapporoPace pace;SapporoSpeedometer speedometer;
 V feet;float heading,viewHeading,pitch=15,radius=4.3f,speed,bank,lean;
 bool qa,active,ended; public bool Active=>active;public bool Animated=>walker?.Animated==true;public bool CanRace=>walker?.CanRace==true;
 public float Speed=>speed;public V Feet=>feet; public int Gear=>pace.Gear; public bool Jumping=>walker!=null&&walker.Jump.Active;
 public static HanshinRunner Begin(HanshinDetail detail,GameObject finish,GameObject stalls,Camera cam,UmaContainerCharacter model,SapporoSpeedometer meter,Action<Camera> sync,bool check){
 if(!model||model.IsMini||!model.Body||!model.Head||!model.UmaAnimator)throw new InvalidOperationException("Load a full-size local character");
 var obj=new GameObject("Hanshin • third-person runner");obj.transform.SetParent(detail.transform,false);var r=obj.AddComponent<HanshinRunner>();r.cam=cam;r.sync=sync;r.detail=detail;r.qa=check;r.speedometer=meter;
 try{r.surface=new SapporoWalkSurface(detail,finish,stalls);r.walker=new SapporoWalker(model,cam);r.pace.SetRunner(r.walker.Profile,0);
 if(!r.surface.HanshinSpawn(detail.RailFocus,out r.feet))throw new InvalidOperationException("No spawn near Hanshin rail");
 r.heading=r.viewHeading=cam.transform.eulerAngles.y;r.active=true;r.Place();Debug.Log($"[HanshinWalk] model={model.CharaEntry?.Id} animated={r.Animated} race={r.CanRace} feet={r.feet}");return r;
 }catch{Destroy(obj);throw;}}
 public void Race(){if(CanRace)pace.ToggleMode(speed);}
 public void Shift()=>pace.Shift(speed);
 public bool Jump(V dir){if(!active||!surface.Headroom(feet,SapporoWalker.JumpState.Peak(speed)))return false;
 var rail=dir!=V.zero&&(pace.Gear>0||pace.Jogging)&&walker.Gait>1?
  (surface.AtRail(feet,dir)?SapporoWalker.RailRun.Contact:SapporoWalker.RailRun.Approach):SapporoWalker.RailRun.None;
 float contact=dir!=V.zero&&walker.PushingWall?(walker.Gait>1?SapporoWalker.Jog:SapporoWalker.Walk):0;
 bool jumped=walker.TryJump(speed,rail,contact);if(jumped)walker.Jump.AimTop=dir!=V.zero;return jumped;}
 public bool PositionForCheck(){if(!surface.HanshinCollisionCheck(detail,out var f,out var d))return false;feet=f;heading=viewHeading=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;Place();return true;}
 public bool CheckRailJump(){
 if(!PositionForCheck())return false;var dir=Quaternion.Euler(0,heading,0)*V.forward;var start=feet;pace=default;pace.SetRunner(walker.Profile,0);speed=0;walker.Jump=default;pace.Shift(0);
 for(int i=0;i<95;i++)Tick(Vector2.up,1f/60);var blocked=V.Dot(feet-start,dir);bool began=Jump(dir);
 float peak=0;for(int i=0;i<125;i++){Tick(Vector2.up,1f/60);peak=Mathf.Max(peak,walker.Jump.Height);}
 float crossed=V.Dot(feet-start,dir);Debug.Log($"[HanshinWalkCheck] rail jump started={began} approach={blocked:F2} progress={crossed:F2} peak={peak:F2}");
 return began&&crossed>2.55f&&peak>.28f;}
 public bool FindOpenRun(){var around=feet;for(int r=2;r<=48;r+=2)for(int j=0;j<20;j++){float a=j*Mathf.PI/10;V p=around+new V(Mathf.Cos(a),0,Mathf.Sin(a))*r;p.y=0;
 if(!surface.Snap(p,out var f))continue;for(int k=0;k<16;k++){var dir=Quaternion.Euler(0,k*22.5f,0)*V.forward;
 V end=surface.Move(f,dir*170,out bool hit);if(hit||V.Distance(end,f)<168)continue;
 feet=f;speed=0;pace=default;pace.SetRunner(walker.Profile,0);heading=viewHeading=k*22.5f;walker.Jump=default;Place();return true;}}
 return false;}
 public void Tick(Vector2 axes,float dt){
 if(!active||walker==null||!walker.Model)return;
 float amount=Mathf.Clamp01(axes.magnitude);float distance=0;bool wall=false;
 int steps=Mathf.Max(1,Mathf.CeilToInt(dt*60));float step=dt/steps;
 for(int k=0;k<steps&&step>0;k++){float before=speed;
 float target=amount>0?viewHeading+Mathf.Atan2(axes.x,axes.y)*Mathf.Rad2Deg:heading;
 float angle=Mathf.DeltaAngle(heading,target);
 float cap=Mathf.Lerp(680,Mathf.Rad2Deg*8.4f/Mathf.Max(1,before),Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,SapporoWalker.Jog,before)));
 bool airborne=walker.Jump.Airborne;if(airborne)cap=Mathf.Min(35,2.8f*Mathf.Rad2Deg/Mathf.Max(1,before));
 float turn=Mathf.Clamp(angle,-cap*step,cap*step);float requested=airborne?walker.Jump.Speed:amount==0?pace.Coast(speed,step):pace.Step(speed,step)*amount*Mathf.InverseLerp(115,25,Mathf.Abs(angle-turn));
 if(!airborne)requested=Mathf.MoveTowards(before,requested,(requested<before?22:13)*step);
 V dir=Quaternion.Euler(0,heading+turn,0)*V.forward;
 bool drive=amount>0&&Mathf.Abs(angle-turn)<25;
 V wish=walker.Jump.FastRun&&drive?Quaternion.Euler(0,heading+angle,0)*V.forward:V.zero;
 V next=airborne?surface.MoveAir(feet,dir,step,drive,wish,ref walker.Jump,out bool hit):surface.MoveGround(feet,dir*(requested*step),step,ref walker.Jump,out hit,wish!=V.zero&&walker.Jump.UntilTakeoff>0,Mathf.Abs(angle-turn)>12&&before<.1f);
 if(walker.Jump.UntilTakeoff>0&&walker.Jump.UntilTakeoff<=step+.000001f&&!surface.Headroom(next,SapporoWalker.JumpState.Peak(requested)))walker.Jump=default;
 if(hit&&drive&&walker.Jump.Rail==SapporoWalker.RailRun.Approach&&walker.Jump.BeforeApex&&walker.Jump.Pass.Seconds==0&&surface.AtRail(next,dir))walker.Jump.Rail=SapporoWalker.RailRun.Contact;
 V delta=next-feet;delta.y=0;float travel=delta.magnitude;distance+=travel;feet=next;speed=travel/step;walker.Jump.Step(step,speed);
 if(!airborne&&hit&&speed<.03f)pace.Stop();wall|=hit;heading+=turn;
 bank=Mathf.Lerp(bank,Mathf.Clamp(speed*turn*Mathf.Deg2Rad/step*.72f,-14,14)*Mathf.InverseLerp(3,10,speed),1-Mathf.Exp(-step*11));
 lean=Mathf.Lerp(lean,Mathf.Clamp((speed-before)/step*.45f,-8,6)*Mathf.InverseLerp(0,4,speed),1-Mathf.Exp(-step*12));}
 walker.Pose(feet,heading,distance,speed,dt,bank,lean,pace.Coasting,driveGait:amount==0?0:pace.Gear>0?3:pace.Jogging?2:1,obstructed:wall);
 if(!qa)speedometer?.Show(speed,pace.Gear,walker.GaitAt(speed),null);Place();}
 void Place(){if(!cam||surface==null)return;var rot=Quaternion.Euler(pitch,viewHeading,0);var target=feet+V.up*(1.30f+(walker?.Jump.Height??0));float dist=surface.CameraDistance(target,-(rot*V.forward),radius);cam.transform.SetPositionAndRotation(target-rot*V.forward*dist,rot);sync?.Invoke(cam);}
 void LateUpdate(){if(!active||qa||!Application.isFocused||walker==null||!walker.Model||UmaViewerBuilder.Instance.CurrentUMAContainer!=walker.Model)return;
 if(UnityEngine.EventSystems.EventSystem.current&&UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject){var s=UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;if(s.GetComponent<UnityEngine.UI.InputField>()||s.GetComponent<TMPro.TMP_InputField>())return;}
 if(Input.GetMouseButton(1)){viewHeading+=Input.GetAxisRaw("Mouse X")*3.1f;pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2.3f,-15,65);}
 radius=Mathf.Clamp(radius-Input.mouseScrollDelta.y*.38f,2,9);
 float Axis(KeyCode p,KeyCode n)=>(Input.GetKey(p)?1:0)-(Input.GetKey(n)?1:0);
 var axes=new Vector2(Axis(KeyCode.D,KeyCode.A),Axis(KeyCode.W,KeyCode.S));
 if(Input.GetKeyDown(KeyCode.R))Race();
 if(Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.RightShift))Shift();
 if(Input.GetKeyDown(KeyCode.Space))Jump(axes==Vector2.zero?V.zero:Quaternion.Euler(0,viewHeading,0)*new V(axes.x,0,axes.y).normalized);
 if(Input.GetKeyDown(KeyCode.K))speedometer?.Cycle(false);
 Tick(axes,Mathf.Min(.09f,Time.unscaledDeltaTime));}
 void OnDisable(){Dispose();}
 public void Stop(){Dispose();Destroy(gameObject);}
 void OnDestroy()=>Dispose();
 void Dispose(){if(ended)return;ended=true;active=false;speedometer?.Dispose();walker?.Dispose();walker=null;surface?.Dispose();surface=null;}
}
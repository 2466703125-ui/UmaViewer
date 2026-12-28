using System;
using System.IO;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// The existing preview and locomotion must never write the same bones in
// one frame. Park the preview controller, leaving its override slots intact.
internal sealed partial class SapporoWalker : IDisposable
{
    internal readonly UmaContainerCharacter Model;
    readonly Vector3 savedPosition;
    readonly Quaternion savedRotation;
    readonly Animator animator;
    readonly SapporoWalkerShadow shadow;
    internal RenderTexture ShadowMask=>shadow?.Mask;
    internal void ProofShadowEnabled(bool enabled){if(shadow!=null)shadow.ProofEnabled=enabled;}
    internal readonly SapporoRunnerWeather WeatherCoat;
    internal KyotoRunnerMask KyotoMask;
    readonly bool applyMotion;
    readonly AnimatorCullingMode culling;
    readonly RuntimeAnimatorController preview;
    readonly AnimationClip fallbackIdle;
    readonly AnimatorStateInfo[] states;
    readonly bool wasEnabled;
    readonly bool physics;
    bool latched;
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    readonly AnimationClipPlayable[] inputs=new AnimationClipPlayable[7];
    readonly float[] lengths=new float[7];
    readonly int personalIndex=-1;
    // All grounded clips share the contact phase, even during a wall slide.
    const float WallBlendSeconds=.30f, WallSprintSeconds=1f, WallExitSeconds=.22f, WallGrace=.065f;
    const float WallJogSpeed=20f/3.6f;
    float wallBlend,wallHold,wallSeconds,cadence;
    readonly int gaitCount;
    readonly Transform spine;
    Transform[] authoredJoints;
    Quaternion[] authoredRotations;
    bool haveAuthoredPose;
    readonly LimbSide leftSide,rightSide;
    readonly bool adjustStand;
    // Indices are shared by the mixer and the contact calibration below.
    // Idle, walk, short step, race, sprint.
    // At the measured 1.15 m per cycle this gives about 115 steps/min.
    // Keep the stride tied to ground travel so the planted foot stays put.
    internal const float Walk=1.10f, Jog=5.7f;
    internal readonly SapporoRaceProfile Profile;
    readonly float[] contact={0,.492f,.533f,.525f,.525f};
    readonly float[] cycle={0,1.15f,3.77f,6.58f,9.75f};
    internal int RunningType {get; private set;}
    internal bool CanRace=>Animated && RunningType!=0;
    const float StandSeconds=3f, SettleSeconds=.6f, LeaveSeconds=.22f;
    float gait,phase,recovery,idleTime,stillTime,personalTime,personalBlend;
    internal bool Animated=>graph.IsValid();
    internal float Gait=>gait;
    internal bool PushingWall=>wallHold>0;
    internal float PersonalWeight=>Animated && personalIndex>=0 ? mixer.GetInputWeight(personalIndex) : 0;
    internal float JogWeight=>Animated ? mixer.GetInputWeight(2) : 0;
    internal float FastRunWeight=>Animated && RunningType!=0 ?
        mixer.GetInputWeight(3)+mixer.GetInputWeight(4) : 0;

    internal enum RailRun { None, Approach, Contact }

    // Zero is toe-off, Duration is the first landing contact. Keep the
    // support stroke separate from the ballistic part of the trajectory.
    internal struct JumpState
    {
        const float Gravity=24f;
        internal SapporoWalkSurface.RailPass Pass;
        internal SapporoWalkSurface.Landing Landing;
        internal bool AimTop;
        internal float TimeInAir=>time;
        float flatDuration;
        float time,load,push,absorb,settle,stroke;
        internal float Duration {get; private set;}
        internal float Speed {get; private set;}
        internal float Run {get; private set;}
        internal bool Active=>load>0 || Landing.Drop;
        internal float UntilTakeoff=>Mathf.Max(0,-time);
        internal bool Airborne=>Duration>0 && time<Duration;
        internal float Progress=>Duration>0?Mathf.Clamp01(time/Duration):0;
        internal float After=>time-Duration;
        internal float Height=>HeightAt(0);
        internal float HeightAt(float ahead)
        {
            float t=time+ahead;
            if(t<=0 || t>=Duration || Landing.Drop) return 0;
            return Landing.Planned ? .5f*Gravity*t*(flatDuration-t)-Landing.Lift(t) :
                .5f*Gravity*t*(Duration-t);
        }
        internal bool LandAt(Vector3 start,Vector3 end,bool drop,float speed)
        {
            float rise=end.y-start.y;
            float wait;
            if(drop)
            {
                if(Active || rise>=0) return false;
                float fall=Mathf.Sqrt(-2*rise/Gravity);
                float distance=Vector3.ProjectOnPlane(end-start,Vector3.up).magnitude;
                wait=Mathf.Clamp(distance/Mathf.Max(speed,1.45f)-fall*.6f,.065f,.20f);
                Duration=wait+fall;
            }
            else
            {
                if(!Airborne || !BeforeApex || Apex(Duration)<rise+.025f) return false;
                if(Run>0 && !FastRun)
                    ContactStride=Mathf.Max(ContactStride,Mathf.Min(Jog,Run*Jog/.76f));
                flatDuration=Duration;
                float half=Duration*.5f;
                Duration=half+Mathf.Sqrt(half*half-2*rise/Gravity);
                wait=Mathf.Max(0,flatDuration-Duration-time);
            }
            Landing=new SapporoWalkSurface.Landing { Start=start,End=end,Begin=time,
                Seconds=Duration-time,Wait=wait,Drop=drop };
            return true;
        }

        static float Apex(float duration)=>.125f*Gravity*duration*duration;
        internal static float Peak(float speed)=>Apex(Flight(speed));
        internal float RemainingHeight=>BeforeApex?Apex(Duration):Height;
        internal float PlantSpeed {get; private set;}
        internal float SwingRemaining;
        internal float Load=>load;
        internal float Preparation=>Mathf.Clamp01(1+time/load);
        internal float Drive=>Mathf.Clamp01(1+time/push);
        internal float Catch=>Mathf.Clamp01(After/absorb);
        internal float Recover=>Mathf.Clamp01((After-absorb)/settle);
        internal float Weight=>Ease(Preparation*1.65f)*(1-Ease(Recover));
        internal float Bend=>time<0?Ease((time+load)/(load-push))*(1-Ease(Drive)):
            Ease(Catch)*(1-Ease(Recover));
        internal float Tip=>Mathf.Lerp(.024f,.012f,Run);
        internal static float Ease(float x)=>Mathf.SmoothStep(0,1,x);
        // H = g*T*T/8. Keep a small running penalty, with clearance
        // above the ~0.82 m rails even at the fastest runner's top gear.
        // Invoked only on a verified approach to a fixed Hanshin brush fence.
        internal void SetSteeplePeak(float peak)=>Duration=Mathf.Sqrt(8*peak/Gravity);
        static float Flight(float v)=>.64f-.034f*Mathf.InverseLerp(Jog,18,v);

        // The power curves reach the same vertical speed as the parabola
        // at both seams. The pelvis is still decelerating after contact.
        internal float Offset(float scale)
        {
            if(!Active) return 0;
            float tip=Tip*scale;
            if(Airborne) return tip+Height;
            float depth=stroke*scale;
            if(time < -push) return -depth*Ease((time+load)/(load-push));
            if(After>=absorb) return -depth*(1-Ease(Recover));
            float v=.5f*Gravity*(time<0?Flight(Speed):Landing.Planned?2*Duration-flatDuration:Duration);
            float x=time<0?Drive:1-Catch;
            float power=Mathf.Max(1.1f,v*(time<0?push:absorb)/(depth+tip));
            // Match velocity without a last-millisecond spike at either seam.
            float shape=Mathf.Pow(x,2*power-1)*(1+(power-1)*(1-x));
            return -depth+(depth+tip)*shape;
        }

        internal RailRun Rail;
        internal bool RailJog=>Rail==RailRun.Contact;
        internal bool FastRun=>Active && Run>.76f;
        // Pose only. Never turn a failed fast jump into an assisted rail pass.
        internal bool BlockedRun;
        // Preserve the step that pushed into a wall, independently of whether
        // the collision is a running rail eligible for a vault.
        internal float ContactStride;
        internal bool BeforeApex=>Progress<.5f;
        internal float PoseSpeed(float actual,bool driving)
        {
            // A second obstacle can slow the touchdown before the next ground
            // step reports contact. Carry the held jog through that frame too.
            if(Landing.Planned && !Landing.Drop && After<.04f)
                return RailJog?Jog:ContactStride;
            if(RailJog && (UntilTakeoff>0 || Airborne || (driving && actual<Jog && !Landing.Planned))) return Jog;
            if(ContactStride>0 && (UntilTakeoff>0 || Airborne || (driving && !Landing.Planned)))
                return Mathf.Max(actual,ContactStride);
            if(Pass.Assisted && Airborne) return Run==0?0:Speed;
            return actual;
        }

        internal bool Begin(float speed,RailRun rail=default,float contactStride=0)
        {
            if(Active) return false;
            Speed=speed;
            Rail=rail;
            ContactStride=contactStride;
            speed=RailJog?Jog:Mathf.Max(speed,contactStride);
            Run=.76f*Mathf.InverseLerp(0,Jog,speed)+.24f*Mathf.InverseLerp(Jog,18,speed);
            load=Mathf.Lerp(.215f,.12f,Run);
            push=Mathf.Lerp(.105f,.068f,Run);
            absorb=Mathf.Lerp(.097f,.053f,Run);
            settle=Mathf.Lerp(.172f,.098f,Run);
            stroke=Mathf.Lerp(.176f,.087f,Run);
            time=-load;
            return true;
        }

        // At racing speed, shorten a near plant and give the other foot
        // time to swing through if the current step is already committed.
        // Only the preparation changes. Flight still uses takeoff speed.
        internal void AlignPlant(float remaining,float race)
        {
            float toPlant=remaining/Mathf.Max(.1f,Speed);
            load=Mathf.Lerp(load,Mathf.Clamp(toPlant,.085f,.18f),race);
            push=Mathf.Min(push,.62f*load);
            time=-load;
            PlantSpeed=Mathf.Min(RailJog?Jog:Mathf.Max(Speed,ContactStride),remaining/load);
        }

        internal void Step(float dt,float speed)
        {
            if(!Active) return;
            time+=dt;
            if(Landing.Drop)
            {
                if(time>=Duration) this=default;
                return;
            }
            if(Duration==0)
            {
                Speed=speed;
                if(time<-.000001f) return;
                time=Mathf.Max(0,time);
                Duration=Flight(speed);
            }
            if(Landing.Planned || Pass.ExitSpeed>0) Speed=speed;
            else if(!Pass.Assisted && Speed-speed>.02f) Speed=speed;
            if(After>=absorb+settle) this=default;
        }
    }

    internal JumpState Jump;
    bool leadLeft;
    internal float StridePhase=>phase;
    float entryPhase,pushPhase,strikePhase,entryRate;
    float ScaleStride(float metres)=>metres*Mathf.Max(.75f,Model.BodyScale)/.983f;
    internal float JogMetres=>ScaleStride(cycle[2]);
    float StrideMetres()
    {
        int lower=Mathf.Clamp((int)gait,1,gaitCount-2);
        return ScaleStride(Mathf.Lerp(cycle[lower],cycle[lower+1],gait-lower));
    }

    internal bool TryJump(float speed,RailRun rail,float contactStride)
    {
        if(!Animated || !Jump.Begin(speed,rail,contactStride)) return false;
        speed=Jump.RailJog?Jog:Mathf.Max(speed,contactStride);
        // Use the next support foot. Never rewind a stride to meet a
        // contact that has already passed when Space was pressed.
        entryPhase=phase;
        float metres=StrideMetres();
        entryRate=speed/metres;
        float race=Mathf.InverseLerp(Jog,12,speed);
        float sprint=Mathf.InverseLerp(Jog,18,speed);
        float support=.5f*Mathf.Ceil((phase+.06f*race)*2);
        float next=support+Mathf.Lerp(.006f,.022f,sprint);
        leadLeft=Mathf.Repeat(support,1)>.25f;
        Jump.AlignPlant((next-phase)*metres,race);
        pushPhase=next+Mathf.Clamp(phase+entryRate*Jump.Load-next,-.048f,.018f);
        strikePhase=support+Mathf.Lerp(.415f,.454f,sprint);
        return true;
    }

    // Retain the authored counter-swing of shoulders and hips. Stretch
    // mid-stride more than the two ends so foot speed matches the ground.
    float JumpPhase(float rate)
    {
        if(Jump.UntilTakeoff>0)
        {
            float t=Jump.Preparation;
            float advance=pushPhase-entryPhase;
            float baseStep=Mathf.Min(entryRate*Jump.Load,1.2f*advance);
            // Keep the initial footfall close to normal speed. Make up
            // any missing travel while the incoming shoe clears the turf.
            float blend=t*t*t*(10+t*(-15+6*t));
            return entryPhase+t*baseStep+(advance-baseStep)*blend;
        }
        if(Jump.Airborne)
        {
            float t=Jump.Progress;
            float advance=strikePhase-pushPhase;
            float adjust=Mathf.Clamp(entryRate*Jump.Duration-advance,0,.8f*advance);
            return pushPhase+t*advance+adjust*t*(1-t)*(1-2*t);
        }
        return strikePhase+Jump.After*rate;
    }

    // The common home loop turns both knees in and hides the hands under
    // flared skirts. Work in the runner's frame so banking and turns carry
    // the pose with them. Retain the clip's weight shift and foot stagger.
    sealed partial class LimbSide
    {
        readonly Transform thigh,knee,ankle,toe,arm,elbow,wrist;
        readonly float side;
        readonly Quaternion restToe;

        internal LimbSide(System.Collections.Generic.List<Transform> bones,bool left)
        {
            side=left?-1:1;
            string suffix=left?"_L":"_R";
            Transform Bone(string name)
            {
                string fullName=name+suffix;
                return bones.Find(b=>b && b.name==fullName);
            }
            thigh=Bone("Thigh"); knee=Bone("Knee"); ankle=Bone("Ankle"); toe=Bone("Toe");
            restToe=toe?toe.localRotation:Quaternion.identity;
            arm=Bone("Arm"); elbow=Bone("Elbow"); wrist=Bone("Wrist");
        }

        static void Aim(Transform joint,Transform end,Vector3 direction,float weight)
        {
            var turn=Quaternion.FromToRotation(end.position-joint.position,direction);
            joint.rotation=Quaternion.Slerp(Quaternion.identity,turn,weight)*joint.rotation;
        }

        Vector3 planted;
        float soleAngle;

        internal void Plant(Transform root)
        {
            if(!toe || !ankle) return;
            var inverse=Quaternion.Inverse(root.rotation);
            planted=inverse*(toe.position-root.position);
            var shoe=inverse*(toe.position-ankle.position);
            soleAngle=Mathf.Atan2(-shoe.y,shoe.z)*Mathf.Rad2Deg;
        }

        static float Ease(float x)=>JumpState.Ease(x);
        static Vector3 Pitch(float angle,float width)=>
            Quaternion.AngleAxis(angle,Vector3.right)*new Vector3(width,-1,0);

        // Solve a supported leg in world space. The foot pivots around the
        // forefoot while the pelvis moves. Preserve both segment lengths.
        void Support(Vector3 goal,Quaternion frame,ref Vector3 upper,ref Vector3 lower,float weight,Vector3 bend=default)
        {
            var delta=goal-thigh.position;
            float a=Vector3.Distance(thigh.position,knee.position);
            float b=Vector3.Distance(knee.position,ankle.position);
            float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(a-b)+.0001f,a+b-.0001f);
            var axis=delta.normalized;
            var pole=bend.sqrMagnitude>.0001f?bend.normalized:
                Vector3.ProjectOnPlane(frame*new Vector3(side*.11f,0,1),axis).normalized;
            float x=(d*d+a*a-b*b)/(2*d);
            var mid=x*axis+Mathf.Sqrt(Mathf.Max(0,a*a-x*x))*pole;
            upper=Vector3.Slerp(upper,mid.normalized,weight);
            lower=Vector3.Slerp(lower,(axis*d-mid).normalized,weight);
        }

        void JumpLeg(Quaternion frame,Vector3 floor,bool lead,JumpState jump,float scale,float running)
        {
            if(!thigh || !knee || !ankle || !toe) return;
            float t=jump.Progress,run=Ease(jump.Run/.9f);
            float stride=Ease(Mathf.Max(jump.Run/.147f,jump.Speed/Walk));
            float rise=Ease(t/.45f),reach=Ease((t-.42f)/.5f);
            float lift=lead?21+rise*24-reach*30:-5+rise*11-reach*4;
            float fold=lead?23-rise*8-reach*19:18+Ease(t/.58f)*27-reach*17;
            var upper=frame*Pitch(-lift,side*.085f).normalized;
            var lower=frame*Pitch(fold,side*.055f).normalized;
            var foot=frame*Pitch((lead?Mathf.Lerp(69,36,reach):74)-90,side*.06f).normalized;
            // At a run keep the animated stride, including its forward lean,
            // knee drive and ankle roll. Add clearance around the apex only.
            if(running>0)
            {
                float tuck=Ease(t/.44f)*(1-Ease((t-.50f)/.39f));
                var axis=frame*Vector3.right;
                var thighDir=Quaternion.AngleAxis((lead?-13:-4)*tuck,axis)*(knee.position-thigh.position).normalized;
                var shinDir=Quaternion.AngleAxis((lead?14:7)*tuck,axis)*(ankle.position-knee.position).normalized;
                upper=Vector3.Slerp(upper,thighDir,running);
                lower=Vector3.Slerp(lower,shinDir,running);
                foot=Vector3.Slerp(foot,(toe.position-ankle.position).normalized,running);
            }
            // Blend at the ankle target, before aiming the leg. At speed only
            // the push leg plants on ascent and only the lead leg on descent.
            float off=(1-Ease(t/(lead?.30f:.36f)))*(lead?1-stride:1);
            float land=Ease((t-(lead?.70f:.79f))/(lead?.30f:.21f))*(lead?1:1-stride);
            float support=off+land,clearance=.039f*scale;
            if(support>0)
            {
                bool leaving=off>0;
                float heel=leaving?Ease((jump.Drive-.32f)/.68f):1-Ease(jump.Catch*1.7f);
                float roll=leaving?Mathf.Lerp(Mathf.Lerp(soleAngle,46,stride),76,heel):46+21*heel;
                var flat=leaving?planted:new Vector3(side*.12f,.042f,lead?.045f:.002f)*scale;
                if(!leaving && !lead) flat.y+=.044f*scale*(1-Ease(jump.Catch*2.6f));
                // A shoe cannot stay locked for the entire run-up at 18 m/s.
                // Pass the support beneath the hips during the short contact.
                float step=leaving?-Mathf.Lerp(.115f,.35f,run)*scale+Mathf.Lerp(jump.Speed,jump.PlantSpeed,running)*jump.UntilTakeoff:
                    Mathf.Lerp(.09f,.18f,run)*scale-jump.Speed*jump.After;
                float swing=leaving?Ease((step/scale-.28f)/.39f):Ease((-step/scale-.32f)/.32f);
                // Don't pull the incoming leg to ground while the knee is
                // still driving forward on a long approach.
                if(leaving) swing=Mathf.Max(swing,Ease((jump.SwingRemaining-.12f)/.14f));
                // Release the constraint once the foot passes its contact
                // patch. Otherwise the end of the stride is pulled forward.
                support*=1-running*swing;
                foot=Vector3.Slerp(foot,frame*Pitch(roll-90,side*.06f).normalized,support);
                // Keep the incoming shoe clear during the dip. It is still
                // swinging forward until the last part of the plant.
                float liftToe=(.052f+(leaving?.073f*running*jump.Bend:0))*run*swing;
                clearance+=liftToe*scale;
                var moving=new Vector3(side*.07f*scale,(.041f+liftToe)*scale,
                    Mathf.Clamp(step,-.42f*scale,.35f*scale));
                var pivot=floor+frame*Vector3.Lerp(flat,moving,stride);
                // Once airborne, release the pivot with the body so a
                // distant ground target cannot snap the knee straight.
                pivot.y+=jump.Height;
                var shoe=(frame*Pitch(roll-90,side*.06f)).normalized;
                var goal=pivot-shoe*Vector3.Distance(ankle.position,toe.position);
                Support(goal,frame,ref upper,ref lower,support);
            }
            // Blending the solved knee with a straight knee can push the
            // foot through the grass. Keep the lock through recovery.
            float weight=Mathf.Lerp(1-Ease((jump.Recover-.78f)/.22f),jump.Weight,stride);
            if(jump.After>=0)
            {
                float release=lead?Mathf.Clamp(.54f/Mathf.Max(1,jump.Speed),.029f,.081f):.031f;
                weight*=1-stride*Ease((jump.After-release)/.062f);
            }
            Aim(thigh,knee,upper,weight);
            Aim(knee,ankle,lower,weight);
            Aim(ankle,toe,foot,weight);
            toe.localRotation=Quaternion.Slerp(toe.localRotation,restToe,weight*(1-running));
            float bottom=Mathf.Min(toe.position.y-clearance,ankle.position.y-.100f*scale);
            if(bottom<floor.y)
            {
                // At speed a partially blended running pose can drop the
                // heel below ground during the handoff to the next step.
                var shoe=ankle.rotation;
                Support(ankle.position+Vector3.up*(floor.y-bottom),frame,ref upper,ref lower,1);
                Aim(thigh,knee,upper,1);
                Aim(knee,ankle,lower,1);
                ankle.rotation=shoe;
            }
        }

        Vector3 relaxedArm,relaxedForearm;

        internal void RememberArms(Quaternion frame)
        {
            if(!arm || !elbow || !wrist) return;
            var local=Quaternion.Inverse(frame);
            relaxedArm=local*(elbow.position-arm.position).normalized;
            relaxedForearm=local*(wrist.position-elbow.position).normalized;
        }

        internal void JumpPose(Quaternion frame,Vector3 floor,bool lead,JumpState jump,float scale,float stride)
        {
            JumpLeg(frame,floor,lead,jump,scale,stride);
            // Running arms already carry the correct opposite-leg timing.
            // For a standing jump, let the starting gesture relax beside the
            // skirt with a small elbow-led lift as the legs extend.
            if(!arm || !elbow || !wrist || stride>=1) return;
            float t=jump.Progress;
            float balance=Mathf.Sin(t*Mathf.PI);
            float open=.35f+.11f*balance+.055f*jump.Bend;
            var upper=new Vector3(side*open,-1,-.09f-.07f*jump.Bend);
            var fore=new Vector3(side*(open+.10f),-.97f,.24f+balance*(lead?.06f:.2f));
            float release=Ease((jump.Preparation+.96f*t)*.69f);
            if(jump.Run==0f)
            {
                // Continue the flight clock through the standing push and catch.
                // The arm opposite the leading knee starts slightly earlier.
                float beat=t-.18f*(1-jump.Drive)+.17f*jump.Catch-(lead?.06f:0);
                float accent=lead?.86f:1;
                float elbowLift=Ease((beat+.16f)/.44f)*(1-Ease((beat-.32f)/.71f));
                float handLift=Ease((beat+.11f)/.50f)*(1-Ease((beat-.43f)/.73f));
                upper+=new Vector3(side*.22f,.075f,.16f)*(accent*elbowLift);
                fore+=new Vector3(side*.03f,.59f,.49f)*(accent*handLift);

                // Open the elbows on descent. The wrists follow through contact,
                // then the existing recovery blend returns both arms to idle.
                float follow=accent*(1-.38f*Ease(jump.Recover*1.7f));
                upper+=new Vector3(side*.22f,.02f,-.29f)*(follow*Ease((beat-.55f)/.49f));
                fore+=new Vector3(side*.11f,0,-.17f)*(follow*Ease((beat-.74f)/.425f));
            }
            if(relaxedArm.sqrMagnitude>.5f)
            {
                upper=Vector3.Slerp(relaxedArm,upper,release);
                fore=Vector3.Slerp(relaxedForearm,fore,release);
            }
            float weight=(1-stride)*(1-Ease(jump.Recover));
            Aim(arm,elbow,frame*upper,weight);
            Aim(elbow,wrist,frame*fore,weight);
        }

        internal void Apply(Quaternion frame,float weight)
        {
            if(thigh && knee && ankle && toe)
            {
                // Carry the turnout through the thigh, then restore the
                // original pitch and roll of the shoe after aiming both links.
                var foot=Quaternion.Inverse(frame)*(toe.position-ankle.position);
                float yaw=Mathf.Atan2(foot.x,foot.z)*Mathf.Rad2Deg;
                var turn=Quaternion.AngleAxis(Mathf.DeltaAngle(yaw,side*6)*weight,frame*Vector3.up);
                var sole=turn*ankle.rotation;
                thigh.rotation=turn*thigh.rotation;
                Aim(thigh,knee,frame*new Vector3(side*.07f,-1,.014f),weight);
                Aim(knee,ankle,frame*new Vector3(side*.065f,-1,-.125f),weight);
                ankle.rotation=sole;
            }
            if(arm && elbow && wrist)
            {
                // A soft elbow with the forearm a little farther out. Leave
                // some motion from the original breathing cycle in the arms.
                Aim(arm,elbow,frame*new Vector3(side*.345f,-1,-.15f),weight*.94f);
                Aim(elbow,wrist,frame*new Vector3(side*.54f,-1,.20f),weight*.94f);
            }
        }
    }

    static AnimationClip Clip(string path)
    {
        if(!UmaViewerMain.Instance.AbList.TryGetValue(path,out var entry) || !File.Exists(entry.ReadPath)) return null;
        return entry.Get<AnimationClip>();
    }

    bool LoadRaceSet(int type,AnimationClip[] clips)
    {
        string prefix=$"3d/motion/racemain/body/type{type:D2}/anm_rac_type{type:D2}_";
        try
        {
            var jog=Clip(prefix+"run02_pitch");
            var run=Clip(prefix+"run02_stride");
            var sprint=Clip(prefix+"run03_stride");
            if(!jog || !run || !sprint || !jog.isLooping || !run.isLooping || !sprint.isLooping) return false;
            clips[2]=jog;
            clips[3]=run;
            clips[4]=sprint;
            RunningType=type;
            // Metres per full cycle and left toe contact, measured on a
            // 0.983-scale model. The event jog starts on the opposite foot.
            if(type==2) { cycle[2]=3.82f; cycle[3]=6.19f; cycle[4]=9.76f; contact[3]=.533f; }
            if(type==3) { cycle[2]=3.79f; cycle[3]=6.53f; }
            if(type==4) { cycle[2]=3.83f; cycle[3]=6.59f; }
            return true;
        }
        catch(Exception e)
        {
            Debug.LogWarning($"[Walk] Race motion type {type} unavailable: {e.Message}");
            return false;
        }
    }

    internal SapporoWalker(UmaContainerCharacter model,Camera cam)
    {
        Model=model;
        savedPosition=model.transform.position;
        savedRotation=model.transform.rotation;
        animator=model.UmaAnimator;
        preview=animator.runtimeAnimatorController;
        states=new AnimatorStateInfo[animator.layerCount];
        if(preview && animator.isInitialized)
            for(int i=0;i<states.Length;i++) states[i]=animator.GetCurrentAnimatorStateInfo(i);
        wasEnabled=animator.enabled;
        physics=model.EnablePhysics;
        applyMotion=animator.applyRootMotion;
        culling=animator.cullingMode;
        try
        {
            model.SetForwardGaze(true);
            shadow=new SapporoWalkerShadow(model.transform,cam);
            WeatherCoat=new SapporoRunnerWeather(model.transform,cam,model.BodyScale);
            const string common="3d/motion/event/body/type00/anm_eve_type00_";
            var body=model.PreviewBody??model.CharaEntry;
            int id=body?.Id??0;
            Profile=SapporoRaceProfile.For(body!=null && !body.IsMob?id:0);
            var personal=Clip($"3d/motion/event/body/chara/chr{id}_00/anm_eve_chr{id}_00_idle01_loop");
            var home=Clip(common+"homestand01_loop");
            var stand=home;
            if(!stand) stand=Clip(common+"idle01_loop");
            if(!stand) stand=personal;
            fallbackIdle=personal ? personal : stand;
            if(!stand && model.OverrideController) stand=model.OverrideController["clip_2"];
            var walk=Clip(common+"walk01_loop");
            var clips=new AnimationClip[inputs.Length];
            clips[0]=stand;
            clips[1]=walk;
            var data=body!=null && body!=model.CharaEntry?UmaDatabaseController.ReadCharaData(body):model.CharaData;
            int type=1;
            if(data!=null && data.Table.Columns.Contains("race_running_type") &&
                int.TryParse(data["race_running_type"].ToString(),out int style) && style>=1 && style<=4) type=style;
            if(!LoadRaceSet(type,clips) && (type==1 || !LoadRaceSet(1,clips)))
            {
                clips[2]=Clip(common+"run01_loop");
                // The fallback event clip starts on the opposite foot.
                contact[2]=.025f;
                cycle[2]=3.94f;
            }
            if(!stand || !walk || !clips[2])
            {
                Debug.LogWarning($"[Walk] Incomplete local motion set stand={!!stand} walk={!!walk} jog={!!clips[2]}");
                return;
            }
            var bones=model.GetHumanBones();
            authoredJoints=bones.FindAll(b=>b).ToArray();
            authoredRotations=new Quaternion[authoredJoints.Length];
            spine=bones.Find(b=>b && b.name=="Spine");
            adjustStand=home;
            leftSide=new LimbSide(bones,true);
            rightSide=new LimbSide(bones,false);
            animator.runtimeAnimatorController=null;
            animator.enabled=true;
            animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            graph=PlayableGraph.Create("Sapporo locomotion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            // The optional personal pose never participates in gait interpolation.
            gaitCount=RunningType==0?3:5;
            int count=gaitCount;
            if(personal && personal!=stand)
            {
                personalIndex=count;
                clips[count++]=personal;
            }
            mixer=AnimationMixerPlayable.Create(graph,count);
            for(int i=0;i<count;i++)
            {
                lengths[i]=Mathf.Max(.01f,clips[i].length);
                inputs[i]=AnimationClipPlayable.Create(graph,clips[i]);
                graph.Connect(inputs[i],0,mixer,i);
            }
            AnimationPlayableOutput.Create(graph,"Body",animator).SetSourcePlayable(mixer);
            graph.Play();
            Debug.Log($"[Walk] {model.name} race type={RunningType} clips={count} spine={!!spine} profile={Profile.id} max={Profile.kmh:F2} {Profile.kind}");
        }
        catch { Dispose(); throw; }
    }

    internal void ResetStride()
    {
        Jump=default;
        leadLeft=false;
        wallBlend=wallHold=wallSeconds=cadence=0;
        gait=phase=recovery=idleTime=stillTime=personalTime=personalBlend=0;
    }

    void BlendIdle(float dt)
    {
        idleTime=Mathf.Repeat(idleTime+dt,lengths[0]);
        inputs[0].SetTime(idleTime);
        float idle=Mathf.Clamp01(1-gait);
        if(personalIndex>=0)
        {
            // Let the coast finish. A new step cancels the wait even during the fade.
            stillTime=gait==0 && !Jump.Active ? Mathf.Min(StandSeconds,stillTime+dt) : 0;
            bool settled=stillTime>=StandSeconds;
            personalBlend=Mathf.MoveTowards(personalBlend,settled?1:0,dt/(settled?SettleSeconds:Jump.Active?.12f:LeaveSeconds));
            personalTime=personalBlend>0 ? Mathf.Repeat(personalTime+dt,lengths[personalIndex]) : 0;
            inputs[personalIndex].SetTime(personalTime);
            float weight=idle*Mathf.SmoothStep(0,1,personalBlend);
            mixer.SetInputWeight(personalIndex,weight);
            idle-=weight;
        }
        mixer.SetInputWeight(0,idle);
    }

    // Physical travel is measured in world-space floats. At an exact
    // locomotion target this introduces a few millimetres/second of rounding
    // noise, enough to repeatedly activate adjacent clips at zero-ish weight.
    // Snap the animation blend only in a tiny dead band; never change ground
    // velocity, stride distance, collision, gear targets or the speedometer.
    float AnimationSpeed(float speed)
    {
        const float epsilon=.025f;
        if(Mathf.Abs(speed-Walk)<epsilon)return Walk;
        if(Mathf.Abs(speed-Jog)<epsilon)return Jog;
        if(Mathf.Abs(speed-Profile.Run)<epsilon)return Profile.Run;
        if(Mathf.Abs(speed-Profile.Sprint)<epsilon)return Profile.Sprint;
        return speed;
    }

    void RestoreAuthoredPose()
    {
        if(!haveAuthoredPose)return;
        for(int i=0;i<authoredJoints.Length;i++)
            if(authoredJoints[i])authoredJoints[i].localRotation=authoredRotations[i];
    }

    void RememberAuthoredPose()
    {
        for(int i=0;i<authoredJoints.Length;i++)
            if(authoredJoints[i])authoredRotations[i]=authoredJoints[i].localRotation;
        haveAuthoredPose=true;
    }
    internal float GaitAt(float speed)
    {
        if(speed<=Walk) return speed/Walk;
        if(speed<=Jog) return 1+Mathf.InverseLerp(Walk,Jog,speed);
        if(speed<=Profile.Run) return 2+Mathf.InverseLerp(Jog,Profile.Run,speed);
        return 3+Mathf.InverseLerp(Profile.Run,Profile.Sprint,speed);
    }

    // Keep the last contact briefly across mesh seams. The speedometer, turn
    // limits and jumps always receive actual ground velocity, never this gait.
    bool UpdateWallStride(int driveGait,bool obstructed,float dt,ref float desired,out float brakeStep)
    {
        brakeStep=0;
        if(dt<=0 || (!obstructed && wallBlend==0)) return false;
        wallHold=driveGait==0 ? 0 : obstructed ? WallGrace : Mathf.Max(0,wallHold-dt);
        // A turn in place can temporarily request no travel at all.
        bool pushing=wallHold>0 || (driveGait!=0 && wallBlend>0 && desired==0);
        if(pushing)
        {
            // Sample the incoming pose once. Ground velocity may already be zero.
            if(wallBlend==0)
                wallSeconds=Mathf.Lerp(WallBlendSeconds,WallSprintSeconds,Mathf.InverseLerp(2,3.65f,gait));
            float previous=wallBlend;
            wallBlend=Mathf.MoveTowards(previous,1,dt/wallSeconds);
            // Keep the walk. All running gears settle on the same short
            // stride used for the open-ground jog, even on a partial slide.
            desired=driveGait;
            if(gait>2 && desired>=2 && previous<1)
            {
                // Spend the same fraction of the remaining stride and cadence
                // change each frame. A steering interruption never rewinds a leg.
                brakeStep=(wallBlend-previous)/(1-previous);
                desired=Mathf.Lerp(gait,desired,brakeStep);
            }
        }
        else if(driveGait==0 && desired<=1)
        {
            // Finish lowering the last foot before clearing the wall cadence.
            if(gait<=1) wallBlend=0;
        }
        else
        {
            wallBlend=Mathf.MoveTowards(wallBlend,0,dt/WallExitSeconds);
            if(wallBlend>0 && driveGait!=0)
                desired=Mathf.Lerp(desired,Mathf.Max(desired,Mathf.Min(gait,driveGait)),wallBlend);
        }
        return pushing;
    }

    void AdvanceStride(float distance,float metres,float dt,bool pushing,float brakeStep)
    {
        if(dt<=0) return;
        if(gait<1 && !Jump.Active)
        {
            // Relative toe excursion at 1/4, 1/2, 3/4 and full walk.
            metres*=gait*(.16f+gait*(.64f+.2f*gait));
        }
        if(!pushing && (wallBlend==0 || Jump.Active))
        {
            cadence=distance/metres/dt;
            phase=Mathf.Repeat(phase+distance/metres,1);
            return;
        }
        if(pushing)
        {
            // A continuous walk/jog input sustains the step through glancing
            // contacts and a full stop alike. Carry the incoming foot forward.
            float walkRate=1/lengths[1];
            float target=Mathf.Lerp(walkRate,WallJogSpeed/JogMetres,gait-1);
            cadence=Mathf.Max(cadence,walkRate);
            cadence=brakeStep>0 ? Mathf.Lerp(cadence,target,brakeStep) : Mathf.MoveTowards(cadence,target,dt*3);
        }
        else cadence=Mathf.MoveTowards(cadence,distance/metres/dt,dt*5);
        phase=Mathf.Repeat(phase+cadence*dt,1);
    }

    internal void Pose(Vector3 feet,float heading,float distance,float speed,float dt,float bank,float lean,
        bool coasting,int driveGait=0,bool obstructed=false,SapporoWalkSurface kawasakiSteps=null)
    {
        if(kawasakiTail)kawasakiTail.ResetPose();
        var floor=feet;
        shadow.GroundY=floor.y;
        var rotation=Quaternion.Euler(0,heading,-bank);
        float scale=Model.BodyScale;
        if(Jump.Active && !Jump.Landing.Drop)
        {
            feet.y+=Jump.Offset(scale);
            feet-=rotation*Vector3.forward*(Jump.Bend*(1-Jump.Run)*.082f*scale);
        }
        bool teleport=(Model.transform.position-feet).sqrMagnitude>4;
        Model.transform.SetPositionAndRotation(feet,rotation);
        if(Animated)
        {
            float desired=Mathf.Min(gaitCount-1,GaitAt(AnimationSpeed(speed)));
            // Both the clip mix and the standing corrections shorten a slow
            // step. Open the legs progressively before reaching a full walk.
            if(desired<1 && !Jump.Active) desired=Mathf.Sqrt(desired);
            // Come out of the sprint tuck and shorten the first strides while
            // still moving quickly. Use the same contact phase through a restart.
            recovery=Mathf.MoveTowards(recovery,coasting?1:0,dt*(coasting?2.5f:4f));
            float lift=recovery*Mathf.InverseLerp(Jog,Profile.Run,speed);
            desired-=.25f*lift;
            lean-=3f*lift;
            bool pushing=UpdateWallStride(driveGait,obstructed,dt,ref desired,out float brakeStep);
            float blendRate=pushing ? 2/WallBlendSeconds : wallBlend==0 && speed<.05f ? 18 : 10;
            gait=Mathf.MoveTowards(gait,desired,dt*blendRate);
            BlendIdle(dt);
            float metres=StrideMetres();
            if(gait==0) phase=cadence=0;
            else if(Jump.Active && !Jump.Landing.Drop && (Jump.UntilTakeoff>0 || Jump.Airborne || Jump.After<dt))
            {
                float at=JumpPhase(speed/metres);
                Jump.SwingRemaining=Jump.UntilTakeoff>0?Mathf.Max(0,pushPhase-at):0;
                phase=Mathf.Repeat(at,1);
            }
            else AdvanceStride(distance,metres,dt,pushing,brakeStep);

            // One set of clips and one contact phase on and off the rail.
            for(int i=1;i<gaitCount;i++)
            {
                inputs[i].SetTime(Mathf.Repeat(phase+contact[i],1)*lengths[i]);
                mixer.SetInputWeight(i,Mathf.Max(0,1-Mathf.Abs(i-gait)));
            }
            // Remove our previous post-graph gaze/jump/lean corrections. A
            // newly blended clip need not key every joint; never let an old
            // procedural correction compound after a vault or mode change.
            RestoreAuthoredPose();
            graph.Evaluate(0);
            RememberAuthoredPose();
            float standing=mixer.GetInputWeight(0);
            if(standing>0 && adjustStand)
            {
                leftSide.Apply(rotation,standing);
                rightSide.Apply(rotation,standing);
            }
            if(Jump.Active && !Jump.Landing.Drop)
            {
                float tuck=Mathf.Sin(Jump.Progress*Mathf.PI);
                lean+=Jump.Bend*Mathf.Lerp(17,1.5f,Jump.Run)+tuck*Mathf.Lerp(5,-3,Jump.Run);
                lean+=5*(1-Jump.Run)*Jump.Drive*(1-JumpState.Ease(Jump.Progress*3));
            }
            if(spine && lean!=0) spine.Rotate(rotation*Vector3.right,lean,Space.World);
            if(Jump.Active && !Jump.Landing.Drop)
            {
                float stride=JumpState.Ease(Mathf.InverseLerp(.12f,1.85f,gait));
                leftSide.JumpPose(rotation,floor,leadLeft,Jump,scale,stride);
                rightSide.JumpPose(rotation,floor,!leadLeft,Jump,scale,stride);
            }
            else if(gait<2)
            {
                leftSide.RememberArms(rotation);
                rightSide.RememberArms(rotation);
            }
            Model.StandingGazeWeight=Mathf.Clamp01(1-gait);
        }
        Model.transform.SetPositionAndRotation(feet,rotation);
        if(kawasakiSteps!=null&&Animated&&!Jump.Active)FitKawasakiSteps(kawasakiSteps,rotation,feet,scale);
        if(!Jump.Active && gait<1)
        {
            leftSide.Plant(Model.transform);
            rightSide.Plant(Model.transform);
        }
        Model.SolveRunnerGaze();
        if(teleport) Model.ResetDynamicBone();
    }

    internal void Freeze(bool freeze)
    {
        if(freeze==latched || !Model) return;
        latched=freeze;
        Model.EnablePhysics=physics && !freeze;
    }

    void RestorePreview()
    {
        animator.applyRootMotion=applyMotion;
        animator.cullingMode=culling;
        animator.runtimeAnimatorController=preview;
        animator.enabled=wasEnabled;
        if(!preview || !animator.isActiveAndEnabled) return;

        // A newly selected runner can enter the track before the preview's
        // first transition. motion_1 still contains an empty placeholder.
        // Resume the actual idle directly, leaving custom clips untouched.
        bool pending=states.Length==0 || states[0].fullPathHash==0 || states[0].IsName("motion_1");
        var idle=preview==Model.OverrideController ? Model.OverrideController["clip_2"] : null;
        if(pending && idle && idle.name=="clip_2" && fallbackIdle && UmaViewerUI.Instance &&
           UmaViewerUI.Instance.ModelSettings && !UmaViewerUI.Instance.ModelSettings.IsTPose)
        {
            idle=fallbackIdle;
            Model.OverrideController["clip_2"]=idle;
        }
        bool startIdle=pending && idle && (idle.name.EndsWith("_idle01_loop",StringComparison.Ordinal) ||
            idle.name.Contains("_homestand"));
        if(startIdle)
        {
            animator.ResetTrigger("next");
            animator.ResetTrigger("next_s");
            animator.ResetTrigger("next_e");
            animator.Play("motion_2",0,0);
        }
        for(int i=startIdle?1:0;i<states.Length;i++)
            if(states[i].fullPathHash!=0) animator.Play(states[i].fullPathHash,i,states[i].normalizedTime);
        animator.Update(0);
    }

    public void Dispose()
    {
        Freeze(false);
        KyotoMask?.Dispose();
        if(kawasakiTail)
        {
            kawasakiTail.enabled=false;
            UnityEngine.Object.Destroy(kawasakiTail);
        }
        WeatherCoat?.Dispose();
        shadow?.Dispose();
        if(Animated) graph.Destroy();
        if(Model)
        {
            Model.transform.SetPositionAndRotation(savedPosition,savedRotation);
            Model.SetForwardGaze(false);
            if(animator) RestorePreview();
            Model.ResetDynamicBone();
        }
    }
}

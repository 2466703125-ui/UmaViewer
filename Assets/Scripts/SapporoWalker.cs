using System;
using System.IO;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// The existing preview and locomotion must never write the same bones in
// one frame. Park the preview controller, leaving its override slots intact.
internal sealed class SapporoWalker : IDisposable
{
    internal readonly UmaContainerCharacter Model;
    readonly Vector3 savedPosition;
    readonly Quaternion savedRotation;
    readonly Animator animator;
    readonly SapporoWalkerShadow shadow;
    readonly bool applyMotion;
    readonly AnimatorCullingMode culling;
    readonly RuntimeAnimatorController preview;
    readonly AnimatorStateInfo[] states;
    readonly bool wasEnabled;
    readonly bool physics;
    bool latched;
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    readonly AnimationClipPlayable[] inputs=new AnimationClipPlayable[5];
    readonly float[] lengths=new float[5];
    readonly Transform spine;
    // Indices are shared by the mixer and the contact calibration below.
    // Idle, walk, short step, race, sprint.
    internal const float Walk=1.62f, Jog=5.7f;
    internal readonly SapporoRaceProfile Profile;
    readonly float[] contact={0,.492f,.533f,.525f,.525f};
    readonly float[] cycle={0,1.15f,3.77f,6.58f,9.75f};
    internal int RunningType {get; private set;}
    internal bool CanRace=>Animated && RunningType!=0;
    float gait,phase,idleTime;
    internal bool Animated=>graph.IsValid();
    internal float Gait=>gait;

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
            const string common="3d/motion/event/body/type00/anm_eve_type00_";
            var body=model.PreviewBody??model.CharaEntry;
            int id=body?.Id??0;
            Profile=SapporoRaceProfile.For(body!=null && !body.IsMob?id:0);
            var idle=Clip($"3d/motion/event/body/chara/chr{id}_00/anm_eve_chr{id}_00_idle01_loop");
            if(!idle) idle=Clip(common+"idle01_loop");
            if(!idle && model.OverrideController) idle=model.OverrideController["clip_2"];
            var walk=Clip(common+"walk01_loop");
            var clips=new AnimationClip[]{idle,walk,null,null,null};
            var data=body!=null && body!=model.CharaEntry?UmaDatabaseController.ReadCharaData(body):model.CharaData;
            int type=1;
            if(data!=null && data.Table.Columns.Contains("race_running_type") &&
                int.TryParse(data["race_running_type"].ToString(),out int style) && style>=1 && style<=4) type=style;
            if(!LoadRaceSet(type,clips) && (type==1 || !LoadRaceSet(1,clips)))
            {
                clips[2]=Clip(common+"run01_loop");
                contact[2]=.025f;
                cycle[2]=3.94f;
            }
            if(!idle || !walk || !clips[2])
            {
                Debug.LogWarning($"[Walk] Incomplete local motion set idle={!!idle} walk={!!walk} jog={!!clips[2]}");
                return;
            }
            spine=model.GetHumanBones().Find(b=>b.name=="Spine");
            animator.runtimeAnimatorController=null;
            animator.enabled=true;
            animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            graph=PlayableGraph.Create("Sapporo locomotion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            int count=RunningType==0?3:5;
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
        gait=phase=idleTime=0;
    }

    internal float GaitAt(float speed)
    {
        if(speed<=Walk) return speed/Walk;
        if(speed<=Jog) return 1+Mathf.InverseLerp(Walk,Jog,speed);
        if(speed<=Profile.Run) return 2+Mathf.InverseLerp(Jog,Profile.Run,speed);
        return 3+Mathf.InverseLerp(Profile.Run,Profile.Sprint,speed);
    }

    internal void Pose(Vector3 feet,float heading,float distance,float speed,float dt,float bank,float lean)
    {
        bool teleport=(Model.transform.position-feet).sqrMagnitude>4;
        var rotation=Quaternion.Euler(0,heading,-bank);
        Model.transform.SetPositionAndRotation(feet,rotation);
        if(Animated)
        {
            int count=mixer.GetInputCount();
            float desired=Mathf.Min(count-1,GaitAt(speed));
            // Speed already ramps up/down. Only limit abrupt changes on
            // impacts, so the legs settle rather than freeze in midair.
            gait=Mathf.MoveTowards(gait,desired,dt*(speed<.05f?18:10));
            idleTime=Mathf.Repeat(idleTime+dt,lengths[0]);
            int lower=Mathf.Clamp((int)gait,1,count-2);
            float metres=Mathf.Lerp(cycle[lower],cycle[lower+1],gait-lower)*Mathf.Max(.75f,Model.BodyScale)/.983f;
            phase=gait==0?0:Mathf.Repeat(phase+distance/metres,1);
            inputs[0].SetTime(idleTime);
            mixer.SetInputWeight(0,Mathf.Clamp01(1-gait));
            for(int i=1;i<count;i++)
            {
                inputs[i].SetTime(Mathf.Repeat(phase+contact[i],1)*lengths[i]);
                mixer.SetInputWeight(i,Mathf.Max(0,1-Mathf.Abs(i-gait)));
            }
            graph.Evaluate(0);
            // Pitch just the animated torso on push-off and braking. Keep
            // the feet at ground level and the look target horizontal.
            if(spine && lean!=0) spine.Rotate(rotation*Vector3.right,lean,Space.World);
        }
        Model.transform.SetPositionAndRotation(feet,rotation);
        if(teleport) Model.ResetDynamicBone();
    }

    internal void Freeze(bool freeze)
    {
        if(freeze==latched || !Model) return;
        latched=freeze;
        Model.EnablePhysics=physics && !freeze;
    }

    public void Dispose()
    {
        Freeze(false);
        shadow?.Dispose();
        if(Animated) graph.Destroy();
        if(animator)
        {
            animator.applyRootMotion=applyMotion;
            animator.cullingMode=culling;
            animator.runtimeAnimatorController=preview;
            animator.enabled=wasEnabled;
            if(preview && wasEnabled)
                for(int i=0;i<states.Length;i++)
                    if(states[i].fullPathHash!=0) animator.Play(states[i].fullPathHash,i,states[i].normalizedTime);
        }
        if(Model)
        {
            Model.transform.SetPositionAndRotation(savedPosition,savedRotation);
            Model.SetForwardGaze(false);
            Model.ResetDynamicBone();
        }
    }
}

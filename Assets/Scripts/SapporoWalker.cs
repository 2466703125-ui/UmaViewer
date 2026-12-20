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
    readonly AnimationClipPlayable[] inputs=new AnimationClipPlayable[3];
    readonly float[] lengths=new float[3];
    float gait,phase,idleTime;
    internal bool Animated=>graph.IsValid();
    internal float Gait=>gait;

    static AnimationClip Clip(string path)
    {
        if(!UmaViewerMain.Instance.AbList.TryGetValue(path,out var entry) || !File.Exists(entry.ReadPath)) return null;
        return entry.Get<AnimationClip>();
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
            int id=model.CharaEntry?.Id??0;
            var idle=Clip($"3d/motion/event/body/chara/chr{id}_00/anm_eve_chr{id}_00_idle01_loop");
            if(!idle) idle=Clip(common+"idle01_loop");
            if(!idle && model.OverrideController) idle=model.OverrideController["clip_2"];
            var walk=Clip(common+"walk01_loop");
            var run=Clip(common+"run01_loop");
            if(!idle || !walk || !run)
            {
                Debug.LogWarning($"[Walk] Incomplete local motion set idle={!!idle} walk={!!walk} run={!!run}");
                return;
            }
            animator.runtimeAnimatorController=null;
            animator.enabled=true;
            animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            graph=PlayableGraph.Create("Sapporo locomotion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer=AnimationMixerPlayable.Create(graph,3);
            var clips=new[]{idle,walk,run};
            for(int i=0;i<3;i++)
            {
                lengths[i]=Mathf.Max(.01f,clips[i].length);
                inputs[i]=AnimationClipPlayable.Create(graph,clips[i]);
                graph.Connect(inputs[i],0,mixer,i);
            }
            AnimationPlayableOutput.Create(graph,"Body",animator).SetSourcePlayable(mixer);
            graph.Play();
            Debug.Log($"[Walk] {model.name} clips={lengths[0]:F2}/{lengths[1]:F2}/{lengths[2]:F2}");
        }
        catch { Dispose(); throw; }
    }

    internal void Pose(Vector3 feet,float heading,float speed,float dt)
    {
        bool teleport=(Model.transform.position-feet).sqrMagnitude>4;
        Model.transform.SetPositionAndRotation(feet,Quaternion.Euler(0,heading,0));
        if(Animated)
        {
            float pace=speed/Mathf.Max(.75f,Model.BodyScale);
            gait=Mathf.MoveTowards(gait,Mathf.Min(1,pace/.95f)+Mathf.InverseLerp(1.8f,4.6f,pace),dt*9);
            float run=Mathf.Clamp01(gait-1);
            idleTime=Mathf.Repeat(idleTime+dt,lengths[0]);
            phase=Mathf.Repeat(phase+pace*dt/Mathf.Lerp(1.48f,3.94f,run),1);
            inputs[0].SetTime(idleTime);
            inputs[1].SetTime(phase*lengths[1]);
            inputs[2].SetTime(phase*lengths[2]);
            mixer.SetInputWeight(0,Mathf.Clamp01(1-gait));
            mixer.SetInputWeight(1,1-Mathf.Abs(1-gait));
            mixer.SetInputWeight(2,run);
            graph.Evaluate(0);
        }
        Model.transform.SetPositionAndRotation(feet,Quaternion.Euler(0,heading,0));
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

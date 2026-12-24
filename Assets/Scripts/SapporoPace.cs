using DG.Tweening;
using UnityEngine;

// Desired pace on the straight, including the run-out after releasing input.
// The movement controller owns cornering, collisions and actual ground speed.
internal struct SapporoPace
{
    SapporoRaceProfile runner;
    internal SapporoRaceProfile Profile=>runner??SapporoRaceProfile.For(0);
    const float ModeSeconds=2f, ShiftSeconds=1.5f, ReturnSeconds=1.8f, JogSeconds=1.2f;

    // Gear is the selection, stage is the current target. Shifts made
    // while running queue behind that target, even during a recovery.
    internal int Gear {get;private set;}
    internal bool Jogging {get;private set;}
    internal float GearKmh=>Profile.GearKmh(Gear);
    int stage;
    float start,goal,elapsed,duration;
    float releaseSpeed,releaseElapsed;
    internal bool Coasting=>releaseSpeed>0;
    Ease ease;
    bool directRun;

    internal void SetRunner(SapporoRaceProfile profile,float speed)
    {
        if(runner==profile) return;
        runner=profile;
        // Keep queued shifts, but never carry another runner's target over.
        if(duration>0 && stage>0) Begin(speed,stage,ShiftSeconds);
    }

    void Begin(float speed,int next,float seconds,Ease curve=Ease.InOutSine)
    {
        stage=next;
        start=speed;
        goal=stage>0?Profile.GearKmh(stage)/3.6f:Jogging?SapporoWalker.Jog:SapporoWalker.Walk;
        duration=seconds;
        elapsed=0;
        ease=curve;
        directRun=false;
    }

    internal void ToggleMode(float speed)
    {
        Gear=Gear==0?1:0;
        if(duration>0) Begin(speed,Gear,ModeSeconds);
    }

    internal void Shift(float speed)
    {
        if(Gear==0)
        {
            Jogging=!Jogging;
            if(duration>0) Begin(speed,0,Jogging?JogSeconds:.9f);
            return;
        }
        Gear=Gear==4?1:Gear+1;
        if(Gear==1 && duration>0 && stage>1) Begin(speed,1,ReturnSeconds);
    }

    // Travel and impacts discard momentum, but preserve the selected gear.
    internal void Stop()=>duration=releaseSpeed=0;

    internal float Coast(float speed,float dt)
    {
        if(speed<=0) { Stop(); return 0; }
        if(releaseSpeed==0)
        {
            duration=0;
            releaseSpeed=speed;
            releaseElapsed=0;
        }
        // Keep momentum through the first strides, then take a couple of
        // short steps. Both speed and deceleration agree at the handoff.
        const float settleSpeed=2.6f, settleSeconds=1.3f;
        // At higher release speeds allow progressively more time per m/s
        // to shed the extra momentum. These are gameplay tuning values.
        float excess=Mathf.Max(0,releaseSpeed-settleSpeed);
        float runOut=excess*(.19f+.0002f*excess*excess);
        releaseElapsed+=dt;
        float target;
        if(releaseElapsed<runOut)
        {
            float t=releaseElapsed/runOut;
            // Integral of a sin² braking pulse plus a linear ramp to the
            // short-step deceleration. Sample in elapsed time, independent of FPS.
            float tail=.5f*runOut*(settleSpeed/settleSeconds);
            float pulse=t-Mathf.Sin(2*Mathf.PI*t)/(2*Mathf.PI);
            target=releaseSpeed-tail*t*t-(excess-tail)*pulse;
        }
        else
        {
            // A release from walking speed or a short tap still stops promptly.
            float entry=Mathf.Min(releaseSpeed,settleSpeed);
            float blend=Mathf.InverseLerp(SapporoWalker.Walk,settleSpeed,entry);
            float seconds=Mathf.Lerp(.25f*entry,settleSeconds,blend);
            float t=(releaseElapsed-runOut)/seconds;
            if(t>=1) { Stop(); return 0; }
            target=entry*(1-t)*(1-t)*(1+(2-blend)*t);
        }
        // Never recover speed lost against a rail while input is released.
        return Mathf.Min(speed,target);
    }

    internal float Step(float speed,float dt)
    {
        if(duration==0)
        {
            // Only Shift during an active run queues stages. Reapplying input
            // after a coast targets the selected gear from the actual speed.
            float seconds=Gear>1?ShiftSeconds:Gear==1?ModeSeconds:Jogging?JogSeconds:.5f;
            Begin(speed,Gear,seconds,Ease.OutQuad);
            if(Gear>1 && speed<goal)
            {
                const float sprintSeconds=3f, maxPush=12f;
                duration=Mathf.Max(Mathf.Lerp(ModeSeconds,sprintSeconds,(Gear-1)/3f),2*goal/maxPush);
                // A brief release needs a shorter, softer push. Only shorten
                // for a coast, so a rail landing keeps a gradual first stride.
                if(Coasting) duration=Mathf.Max(.18f,duration*Mathf.Sqrt((goal-speed)/goal));
                directRun=true;
            }
            else if(Coasting)
            {
                duration=speed>goal ? Mathf.Clamp((speed-goal)*.12f,.18f,ModeSeconds)
                    : Mathf.Max(.18f,seconds*Mathf.InverseLerp(goal,0,speed));
            }
            releaseSpeed=0;
        }
        else if(elapsed>=duration && stage<Gear)
            Begin(speed,stage+1,ShiftSeconds);
        elapsed+=dt;
        if(elapsed>=duration-.00001f)
        {
            elapsed=duration;
            return goal;
        }
        if(directRun)
        {
            // Integrate a smoothstep falloff in acceleration. No pauses at
            // intermediate speeds, and zero acceleration at the target.
            float t=elapsed/duration;
            return start+(goal-start)*t*(2-t*t*(2-t));
        }
        return DOVirtual.EasedValue(start,goal,elapsed/duration,ease);
    }
}

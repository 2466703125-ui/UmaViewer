using DG.Tweening;
using UnityEngine;

// Desired pace on the straight. The movement controller still owns braking,
// cornering, contact with rails and the actual ground speed.
internal struct SapporoPace
{
    static readonly float[] Speeds={0,SapporoWalker.Run,52f/3.6f,59f/3.6f,SapporoWalker.Sprint};
    const float ModeSeconds=2f, ShiftSeconds=1.5f, ReturnSeconds=1.8f, JogSeconds=1.2f;

    // Gear is the runner's selection. Stage is the leg of the ramp currently
    // being traversed, so quick taps cannot skip the intermediate speeds.
    internal int Gear {get;private set;}
    internal bool Jogging {get;private set;}
    internal int GearKmh=>Mathf.RoundToInt(Speeds[Gear]*3.6f);
    int stage;
    float start,goal,elapsed,duration;
    Ease ease;

    void Begin(float speed,int next,float seconds,Ease curve=Ease.InOutSine)
    {
        stage=next;
        start=speed;
        goal=stage>0?Speeds[stage]:Jogging?SapporoWalker.Jog:SapporoWalker.Walk;
        duration=seconds;
        elapsed=0;
        ease=curve;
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
        Gear=Gear==Speeds.Length-1?1:Gear+1;
        if(Gear==1 && duration>0 && stage>1) Begin(speed,1,ReturnSeconds);
    }

    // Reset the ramp, but keep the chosen pace across stops and travel.
    internal void Stop()=>duration=0;

    internal float Step(float speed,float dt)
    {
        if(duration==0)
        {
            // A standing start pushes off promptly and eases into speed.
            // On a brief release, resume from the closest remaining stage.
            int next=Gear==0?0:1;
            while(next<Gear && speed>=Speeds[next]-.01f) next++;
            float seconds=next>1?ShiftSeconds:next==1?ModeSeconds:Jogging?JogSeconds:.5f;
            Begin(speed,next,seconds,Ease.OutQuad);
        }
        else if(elapsed>=duration && stage<Gear)
            Begin(speed,stage+1,ShiftSeconds);
        elapsed+=dt;
        if(elapsed>=duration-.00001f)
        {
            elapsed=duration;
            return goal;
        }
        return DOVirtual.EasedValue(start,goal,elapsed/duration,ease);
    }
}

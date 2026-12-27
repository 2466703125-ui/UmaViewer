using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalkSurface {
    bool yodoVault;

    // Space with a direction only. The body is always swept against every
    // real surface including the top of the very barrier we are clearing.
    // Neither ordinary running nor a failed candidate changes the collider.
    void TryYodoVault(V start,V dir,ref SapporoWalker.JumpState jump){
        float speed=jump.Speed;
        if(!world.CapsuleCast(start+Lower,start+Upper,Radius,dir,out var hit,
              Mathf.Max(1.58f,speed*.435f),Walls,QueryTriggerInteraction.Ignore))return;
        int layer=hit.collider.gameObject.layer;
        bool bush=layer==BushLayer;
        if(!bush&&layer!=RailLayer)return;
        if(!bush&&V.Dot(dir,hit.normal)>-.30f)return;
        var arc=jump;
        arc.SetSteeplePeak(bush?1.72f:1.39f);
        float seconds=-arc.After;
        if(seconds<.5f)return;
        bool running=speed>SapporoWalker.Jog+.12f;
        float first=hit.distance+2*Radius+.42f;
        float limit=hit.distance+(bush?3.70f:2.43f);
        if(running)first=limit=speed*seconds;
        for(float length=first;length<=limit+.001f;length+=.105f){
            if(!Snap(start+dir*length,out var end)||Mathf.Abs(end.y-start.y)>.19f||
               !Clear(end,Walls,.06f)||!SweepClear(end+V.up*1.46f,end,Walls)||
               !Snap(end+dir*.29f,out var ahead)||Mathf.Abs(ahead.y-end.y)>.15f||
               !SweepClear(end,ahead,Walls))continue;
            var pass=new RailPass{Start=start,Direction=dir,Length=length,Seconds=seconds,
                Assisted=!running,OverBrush=!running,GapBridge=running,BridgeEndY=end.y,
                PlantFraction=Mathf.Lerp(bush?.246f:.184f,.028f,Mathf.Clamp01(hit.distance/1.18f))};
            if(bush&&!SweepClear(end,end-dir*.16f,Walls))continue;
            if(!BrushArc(pass,arc))continue;
            arc.Pass=pass;
            jump=arc;
            return;
        }
    }
}

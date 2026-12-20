using System;
using UnityEngine;

// The wall clock includes presentation waits and stalls. These are application
// frame intervals, not GPU timings. Only format labels four times a second.
internal sealed class SapporoMeter
{
    readonly float[] intervals=new float[240],sorted=new float[240];
    int cursor,count;
    double previous,next;
    GUIStyle label;
    string text;

    public void Reset()
    {
        previous=next=count=cursor=0;
        text=null;
    }

    public void Tick()
    {
        double now=Time.realtimeSinceStartupAsDouble;
        double dt=now-previous;
        if(previous>0 && dt>0 && Application.isFocused)
        {
            intervals[cursor]=(float)(dt*1000);
            cursor=(cursor+1)%intervals.Length;
            count=Math.Min(count+1,intervals.Length);
        }
        else Reset();
        previous=now;
    }

    public void Draw(SapporoDetail details)
    {
        if(count<2 || Event.current.type!=EventType.Repaint) return;
        if(previous>=next)
        {
            next=previous+.25;
            int n=0;
            double sum=0;
            while(n<count && sum<1000)
            {
                float ms=intervals[(cursor-1-n+intervals.Length)%intervals.Length];
                sorted[n++]=ms;
                sum+=ms;
            }
            Array.Sort(sorted,0,n);
            float p95=sorted[(int)Math.Ceiling(n*.95)-1];
            var output=details.LightPass?.Output;
            string mode=details.RayActive && output?$"DXR {output.width}×{output.height}":"Raster";
            text=$"{1000*n/sum:F1} FPS    {sum/n:F1} ms    P95 {p95:F1} ms    {mode}";
        }
        if(label==null) label=new GUIStyle(GUI.skin.box) {
            font=UiLocale.FontFor(LabelWeight.Medium),fontSize=15,alignment=TextAnchor.MiddleCenter
        };
        float w=Mathf.Min(Screen.width-12,440);
        GUI.Box(new Rect((Screen.width-w)/2,Mathf.Max(62,Screen.height*.087f),w,32),text,label);
    }
}

using System.IO;
using System.Linq;
using UnityEngine;

// Explicit opt-in to the existing real, local-only merged-course regression.
// No independent launch or resource loading is performed by this check.
public sealed partial class CourseScene
{
    static bool FaceWeatherCheck=>System.Environment.GetCommandLineArgs().Contains("-face-weather-check");
    bool SharedFacePair(string path,string label,bool dim)
    {
        var pass=walker?.WeatherCoat?.FaceLight;
        var face=walker?.Model.FaceRenderer;
        if(pass==null || pass.PartCount==0 || !face)
        {Debug.LogWarning("[RunnerFaceCheck] no valid face slots");return false;}
        var savedView=(focus,yaw,pitch,radius);
        var canvas=FindObjectsOfType<Canvas>(true).Where(x=>x.enabled).ToArray();
        float oldTime=Time.timeScale;
        var frames=new CheckFrames(cam,true);
        bool bypass=pass.Bypass;
        try
        {
            foreach(var c in canvas)c.enabled=false;
            Time.timeScale=0;
            walker.Freeze(true);
            // A stable close-up, same installed actor, pose, camera, day,
            // climatology, lighting, precipitation and coat for both captures.
            focus=face.bounds.center;
            var head=walker.Model.HeadToonBaseTransform;
            if(head && Vector3.Distance(head.position,focus)>.45f*walker.Model.BodyScale)
                focus=head.position+Vector3.up*(.095f*walker.Model.BodyScale);
            yaw=heading+180;pitch=0;radius=.95f;
            Place();
            if(HanshinNativeActive)hanshinClimate.SyncCamera();
            Vector2 lo=Vector2.one,hi=Vector2.zero;
            var b=face.bounds;
            foreach(float x in new[]{-1f,1f})
            foreach(float y in new[]{-1f,1f})
            foreach(float z in new[]{-1f,1f})
            {
                var p=cam.WorldToViewportPoint(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z)));
                lo=Vector2.Min(lo,new Vector2(p.x,p.y));hi=Vector2.Max(hi,new Vector2(p.x,p.y));
            }
            Color32[] Shot(string suffix,out int w,out int h)
            {
                frames.Draw();
                var image=frames.Capture();w=image.width;h=image.height;
                File.WriteAllBytes(Path.Combine(path,label+"-"+suffix+".png"),image.EncodeToPNG());
                var pixels=image.GetPixels32();Destroy(image);return pixels;
            }
            pass.Bypass=true;
            var before=Shot("original-face",out int width,out int height);
            int oldDraw=pass.DrawnSlots;
            pass.Bypass=false;
            var after=Shot("ambient-face",out _,out _);
            int draws=pass.DrawnSlots-oldDraw;
            float gain=pass.Gain;
            int lowerX=Mathf.Clamp(Mathf.FloorToInt(lo.x*width)-4,0,width-1);
            int upperX=Mathf.Clamp(Mathf.CeilToInt(hi.x*width)+4,0,width-1);
            int lowerY=Mathf.Clamp(Mathf.FloorToInt(lo.y*height)-4,0,height-1);
            int upperY=Mathf.Clamp(Mathf.CeilToInt(hi.y*height)+4,0,height-1);
            int dark=0,lit=0,facePixels=0,outside=0;
            for(int i=0;i<Mathf.Min(before.Length,after.Length);i++)
            {
                int x=i%width,y=i/width;
                var a=before[i];var c=after[i];
                int d=a.r+a.g+a.b-c.r-c.g-c.b;
                bool inFace=x>=lowerX && x<=upperX && y>=lowerY && y<=upperY;
                if(inFace)
                {facePixels++;if(d>12)dark++;else if(d< -12)lit++;}
                else if(Mathf.Abs(d)>12)outside++;
            }
            Debug.Log($"[RunnerFaceCheck] {label} gain={gain:F3} slots={pass.PartCount} draws={draws} faceRegion={facePixels} darkened={dark} brightened={lit} outsideDelta={outside}");
            // In sun there must be no face draw at all. In rain at least
            // hundreds of nearby skin pixels must physically darken, not
            // simply a changed material parameter or whole-screen exposure.
            if(!dim)return gain==1 && draws==0;
            return gain<.95f && draws>0 && dark>100 && dark>lit*1.8f;
        }
        finally
        {
            pass.Bypass=bypass;
            walker?.Freeze(false);
            frames.Dispose();Time.timeScale=oldTime;
            foreach(var c in canvas)if(c)c.enabled=true;Canvas.ForceUpdateCanvases();
            (focus,yaw,pitch,radius)=savedView;Place();
        }
    }
}

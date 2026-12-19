using System.Collections;
using System.IO;
using UnityEngine;

public sealed partial class CourseScene
{
    bool studyMode;
    static readonly (string name, Vector3 point,float heading,float angle,float distance)[] StudyViews={
        ("cedar",new Vector3(-92.15f,1.52f,-15.51f),88,6,7.7f),
        ("bench",new Vector3(-92.1f,.75f,-15.46f),64,15,3.2f),
        ("trees",new Vector3(-91.5f,2.25f,-16.2f),42,12,13.5f),
        ("track",new Vector3(33.94f,.35f,85.42f),118,12,3.25f),
        ("soil",new Vector3(34,.05f,84.8f),49,16,2.95f),
        ("elm",new Vector3(-35.98f,1.72f,31.8f),36,2,9.65f),
        ("dining",new Vector3(-34.45f,1.62f,35),74,5,5.4f),
        ("balcony",new Vector3(-34.45f,1.9f,37.9f),150,11,16.2f),
        ("border",new Vector3(-95.83f,.58f,-13.12f),59,10,3.35f)
    };

    void StudyView(int i)
    {
        if(!details) return;
        var v=StudyViews[i];
        (focus,yaw,pitch,radius)=(v.point,v.heading,v.angle,v.distance);
        Place();
    }

    IEnumerator CheckStudy()
    {
        var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Views/Study"));
        Directory.CreateDirectory(dir);
        SwitchTo("10001",0);
        yield return new WaitForSecondsRealtime(.7f);
        foreach(var c in FindObjectsOfType<Canvas>()) c.enabled=false;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=-1;
        Debug.Log($"[Study] {SystemInfo.graphicsDeviceName} {Screen.width}x{Screen.height}");
        int failed=0;
        for(int i=0;i<StudyViews.Length;i++)
        foreach(bool enabled in new[]{false,true})
        {
            StudyView(i);
            details.SetStudy(enabled);
            if(details.StudyActive!=enabled || !details.StudyLayoutOK){Application.Quit(3);yield break;}
            if(i==0 && enabled)
            {
                details.gameObject.SetActive(false);
                if(!details.StudyLayoutOK) failed++;
                details.gameObject.SetActive(true);
                if(!details.StudyLayoutOK) failed++;
            }
            string label=StudyViews[i].name+(enabled?"-new":"-old");
            for(int n=0;n<15;n++) yield return null;
            double start=Time.realtimeSinceStartupAsDouble;
            int count=0;
            do {count++;yield return null;} while(Time.realtimeSinceStartupAsDouble-start<1.5);
            double fps=count/(Time.realtimeSinceStartupAsDouble-start);
            Debug.Log($"[Study] {label} fps={fps:F1}");
            yield return new WaitForEndOfFrame();
            var screenshot=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir,label+".png"),screenshot.EncodeToPNG());
            Destroy(screenshot);
        }
        studyMode=true;
        for(int w=1;w<=3;w++)
        {
            SwitchTo("10001",w);
            yield return null;
            if(!details || !details.StudyActive || !details.StudyLayoutOK) failed++;
        }
        SwitchTo("10009",0);
        yield return null;
        if(!course || FindObjectsOfType<SapporoStudy>(true).Length!=0) failed++;
        Close();
        Debug.Log("[StudyCheck] failed="+failed);
        Application.Quit(failed==0?0:3);
    }
}

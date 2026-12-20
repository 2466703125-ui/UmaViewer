using System.Collections;
using System.IO;
using UnityEngine;

public sealed partial class CourseScene
{
    bool studyMode, emptyStands;
    static readonly (string name, Vector3 point,float heading,float angle,float distance)[] StudyViews={
        ("cedar",new Vector3(-92.15f,1.52f,-15.51f),88,6,7.7f),
        ("bench",new Vector3(-92.1f,.75f,-15.46f),64,15,3.2f),
        ("trees",new Vector3(-91.5f,2.25f,-16.2f),42,12,13.5f),
        ("track",new Vector3(33.94f,.35f,85.42f),118,12,3.25f),
        ("soil",new Vector3(34,.05f,84.8f),49,16,2.95f),
        ("elm",new Vector3(-35.98f,1.72f,31.8f),36,2,9.65f),
        ("dining",new Vector3(-34.45f,1.62f,35),74,5,5.4f),
        ("balcony",new Vector3(-34.45f,1.9f,37.9f),150,11,16.2f),
        ("border",new Vector3(-95.83f,.58f,-13.12f),59,10,3.35f),
        ("home",new Vector3(24,9,142),-38,6,94),
        ("circuit",new Vector3(-51,0,-63),171,59,654),
        ("bend",new Vector3(261.51f,.51f,-57),187,8,12),
        ("back",new Vector3(-103,.59f,-268),-94,6,14),
        ("chute",new Vector3(-318,.5f,61),117,32,87),
        ("field",new Vector3(-94,1.8f,-21),69,25,92),
        ("deck",new Vector3(-108,5.53f,165.3f),52,19,12),
        ("yard",new Vector3(322,4,-49),51,8,15),
        ("market",new Vector3(-80,2,20),-127,15,45)
    };

    void StudyView(int i)
    {
        StopWalk();
        if(!details) return;
        var v=StudyViews[i];
        (focus,yaw,pitch,radius)=(v.point,v.heading,v.angle,v.distance);
        Place();
    }

    IEnumerator CheckStudy(bool full)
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
        for(int i=0;i<(full?StudyViews.Length:9);i++)
        foreach(bool enabled in new[]{false,true})
        {
            if(!details) { Debug.LogError("[StudyCheck] no details"); Application.Quit(3); yield break; }
            StudyView(i);
            // Both sides of the terrace comparison use the same unobstructed view.
            bool hide=StudyViews[i].name=="deck";
            details.HideAudience(hide);
            if(!details.AudienceMatches(hide)) failed++;
            details.SetStudy(enabled);
            Place();
            if(!details || details.StudyActive!=enabled || !details.StudyLayoutOK)
            {
                Debug.LogError("[StudyCheck] layout mismatch at "+StudyViews[i].name);
                Application.Quit(3);yield break;
            }
            if(i==0 && enabled)
            {
                details.HideAudience(true);
                details.gameObject.SetActive(false);
                if(!details.StudyLayoutOK || !details.AudienceMatches(false)) failed++;
                details.gameObject.SetActive(true);
                if(!details.StudyLayoutOK || !details.AudienceMatches(true)) failed++;
                details.HideAudience(false);
            }
            string label=StudyViews[i].name+(enabled?"-new":"-old");
            for(int n=0;n<15;n++) yield return null;
            double start=Time.realtimeSinceStartupAsDouble;
            int count=0;
            do {count++;yield return null;} while(Time.realtimeSinceStartupAsDouble-start<(full?.65:1.5));
            double fps=count/(Time.realtimeSinceStartupAsDouble-start);
            Debug.Log($"[Study] {label} fps={fps:F1}");
            yield return new WaitForEndOfFrame();
            var screenshot=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir,label+".png"),screenshot.EncodeToPNG());
            Destroy(screenshot);
        }
        studyMode=true;
        emptyStands=true;
        for(int w=1;w<=3;w++)
        {
            SwitchTo("10001",w);
            yield return null;
            if(!details || !details.StudyActive || !details.StudyLayoutOK || !details.AudienceMatches(true)) failed++;
        }
        SwitchTo("10009",0);
        yield return null;
        if(!course || FindObjectsOfType<SapporoStudy>(true).Length!=0) failed++;
        Close();
        Debug.Log("[StudyCheck] failed="+failed);
        Application.Quit(failed==0?0:3);
    }
}

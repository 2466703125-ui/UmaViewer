using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

public sealed partial class CourseScene
{
    static IEnumerator CapturePanel(string name)
    {
        yield return new WaitForSecondsRealtime(0.4f);
        yield return new WaitForEndOfFrame();
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        var dir = Path.GetFullPath(Path.Combine(Application.dataPath,"../Checks"));
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir,name+".png"),frame.EncodeToPNG());
        Destroy(frame);
        // Resume input in Update. At end-of-frame the Canvas has already rendered.
        yield return null;
    }

    IEnumerator CheckPanel()
    {
        yield return new WaitForSecondsRealtime(1);
        panel.Click("Wide");
        yield return CapturePanel("start");
        panel.Click("Tracks");
        yield return CapturePanel("tracks");
        panel.Click("Next");
        yield return null;
        panel.Click("Option8");
        yield return null;
        panel.Click("Gates");
        yield return CapturePanel("gates");
        panel.Click("Option2");
        yield return CapturePanel("gate");
        int failed = 0;
        if (selected!="10009" || !gateObject || gateIndex!=2) failed++;
        if (!startObject || CurrentRoute.distance!=1600) failed++;
        panel.Click("StartView");
        yield return CapturePanel("hanshin-start");
        panel.Click("StartToggle");
        yield return null;
        if (startObject || !gateObject) failed++;
        panel.Click("StartToggle");
        yield return null;
        if (!startObject || !gateObject) failed++;
        panel.Click("Goal");
        yield return null;
        var position = cam.transform.position;
        for (int w=1;w<=3;w++)
        {
            panel.Click("Weather"+w);
            yield return CapturePanel("weather"+w);
            if (!course || weather!=w || !gateObject || !startObject || position!=cam.transform.position) failed++;
        }
        panel.Click("Toggle");
        if (gateObject || gateVisible || !startObject) failed++;
        yield return null;
        panel.Click("Fold");
        yield return CapturePanel("fold");
        panel.Click("Fold");
        yield return null;
        panel.Click("Toggle");
        if (!gateObject) failed++;
        yield return null;
        panel.Click("Tracks");
        yield return null;
        panel.Click("Prev");
        yield return null;
        panel.Click("Option0");
        yield return null;
        if (selected!="10001" || weather!=3 || gateIndex!=0 || !gateObject) failed++;
        panel.Click("Toggle");
        yield return null;
        panel.Click("Gates");
        yield return CapturePanel("short-list");
        panel.Click("Back");
        var tab = UmaViewerUI.Instance.SceneList.transform.parent;
        var unload = tab.GetComponentsInChildren<UnityEngine.UI.Button>().First(b =>
            Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentMethodName(i)=="UnloadProp"));
        unload.onClick.Invoke();
        if (course || startObject) failed++;
        SwitchTo("10006",0);
        yield return null;
        panel.Click("Gates");
        yield return CapturePanel("tokyo-list");
        panel.Click("Option4");
        yield return null;
        if (!startObject || Choices[gateIndex].title!="日本德比") failed++;
        panel.Click("StartView");
        yield return CapturePanel("tokyo-derby");
        var derby = startObject.transform.position;
        panel.Click("Gates");
        yield return null;
        panel.Click("Option7");
        yield return null;
        if (!startObject || startObject.transform.position!=derby) failed++;
        panel.Click("Gates");
        yield return null;
        panel.Click("Next");
        yield return CapturePanel("tokyo-events");
        panel.Click("Option9");
        yield return CapturePanel("tokyo-ura");
        if (startObject || !gateObject || CurrentGate.routes.Length!=7) failed++;
        panel.Click("Back");
        yield return null;
        if (startObject || !gateObject) failed++;
        panel.Click("Distances");
        yield return null;
        panel.Click("Option4");
        yield return CapturePanel("ura-2400");
        if (!startObject || !gateObject || CurrentRoute.distance!=2400 || startObject.transform.position!=derby) failed++;
        panel.Click("Distances");
        yield return null;
        panel.Click("Option1");
        yield return CapturePanel("ura-1600");
        if (CurrentRoute.distance!=1600 || startObject.transform.position==derby) failed++;
        panel.Click("Weather2");
        yield return null;
        if (CurrentRoute.distance!=1600 || !startObject) failed++;
        panel.Click("Weather0");
        yield return null;
        panel.Click("Gates");
        yield return null;
        panel.Click("Option13");
        yield return null;
        if (!startObject || CurrentRoute.distance!=1400) failed++;
        panel.Click("StartView");
        yield return CapturePanel("tokyo-wbc");
        if (CurrentGate.Direction!="逆" || gates.Any(g=>g.track=="10009" && g.Direction!="顺")) failed++;
        SwitchTo("10003",0);
        yield return null;
        panel.Click("Gates");
        yield return CapturePanel("niigata-gates");
        panel.Click("Option0");
        yield return CapturePanel("niigata-routes");
        if (CurrentGate.Direction!="" || CurrentGate.routes.First(r=>r.distance==1000).Direction!="" ||
            CurrentGate.routes.Any(r=>r.distance!=1000 && r.Direction!="逆")) failed++;
        panel.Click("Back");
        yield return null;
        ExitCourse();
        failed += panel.Misses;
        Debug.Log($"[Courses] pointer misses={panel.Misses} failed={failed}");
        int loaded=0, checkedGates=0, starts=0, skipped=0;
        foreach (var id in ids)
        {
            for (int w=0;w<4;w++)
            {
                SwitchTo(id,w);
                yield return null;
                if (!course) {failed++;continue;}
                loaded++;
                if (w!=0) continue;
                int count = Choices.Length;
                for (int i=0;i<count;i++)
                {
                    SetGate(i,true);
                    yield return null;
                    if (!gateObject || !gateObject.activeInHierarchy ||
                        !gateObject.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled && r.sharedMaterial && r.sharedMaterial.shader.isSupported))
                    {
                        Debug.LogError("[Courses] failed gate " + Choices[i].path);
                        failed++;
                    }
                    else checkedGates++;
                    var option = Choices[i];
                    if (option.Multiple)
                    {
                        if (startObject) failed++;
                        else skipped++;
                    }
                    for (int j=0;j<option.routes.Length;j++)
                    {
                        if (option.Multiple) { SelectRoute(j); yield return null; }
                        var route = option.routes[j];
                        if (!startObject || !startObject.activeInHierarchy ||
                            startObject.transform.position!=route.startPoint ||
                            !startObject.GetComponentsInChildren<MeshRenderer>().Any(r=>r.enabled && r.sharedMaterial && r.sharedMaterial.shader.isSupported))
                        {
                            failed++;
                            Debug.LogError("[Courses] failed start "+option.path);
                        }
                        else
                        {
                            starts++;
                            if ((i==1 && (id=="10201" || id=="10101" || id=="10103" || id=="10001")) ||
                                (id=="10202" && i==0) || (id=="10006" && option.title=="二月锦标赛"))
                            {
                                StartView();
                                yield return CapturePanel("start-"+id);
                                GateView();
                            }
                        }
                    }

                    if (i==1 && (id=="10201" || id=="10101" || id=="10001"))
                        yield return CapturePanel(id);
                }
                SetGate(0,false);
            }
            Debug.Log($"[Courses] {id} loaded={loaded} gates={checkedGates} starts={starts} skipped={skipped} failed={failed}");
        }
        ExitCourse();
        if (starts!=gates.Sum(g=>g.routes.Length) || skipped!=gates.Count(g=>g.Multiple)) failed++;
        Application.Quit(failed==0?0:3);
    }
}

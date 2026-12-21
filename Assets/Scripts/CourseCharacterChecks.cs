using System.Collections;
using System.Linq;
using System.IO;
using UnityEngine;

public sealed partial class CourseScene
{
    // Observe the actual rig across late updates, including the frames in
    // which focus loss prevents the navigation controller from stepping.
    IEnumerator CheckStanding()
    {
        var ui=UmaViewerUI.Instance;
        if(!ui.SelectCharacterPannel.activeSelf) ui.ToggleUIPanel(ui.SelectCharacterPannel);
        yield return null;
        int failed=0;
        foreach(var id in new[]{"1001","1002_30","1002"})
        {
            ui.CharactersList.content.GetComponentsInChildren<UmaUIContainer>(true)
                .First(x=>x.Id==id.Substring(0,4)).Button.onClick.Invoke();
            yield return null;
            var outfit=id=="1002_30"
                ? ui.CostumeList.content.GetComponentsInChildren<UmaUIContainer>(true).First(x=>x.Id=="30")
                : ui.CostumeList.content.GetChild(0).GetComponent<UmaUIContainer>();
            outfit.Button.onClick.Invoke();
            // A replacement outfit can initialise its IK before the next
            // navigation update attaches the manual graph.
            if(id=="1002_30") yield return null;
            if(!walking || !AttachWalker() || !walker.Animated)
            {
                Debug.LogError("[StandCheck] Unable to attach "+id);
                Application.Quit(3);
                yield break;
            }
            Travel(0);
            var model=walker.Model;
            var bones=model.GetHumanBones();
            var head=model.HeadBone.transform;
            var armL=bones.First(b=>b.name=="Arm_L");
            var armR=bones.First(b=>b.name=="Arm_R");
            var handL=bones.First(b=>b.name=="Wrist_L");
            var handR=bones.First(b=>b.name=="Wrist_R");
            void Check(string stage,bool level,bool armsDown=false)
            {
                float drop=Mathf.Max(armL.position.y-handL.position.y,armR.position.y-handR.position.y)/model.BodyScale;
                float span=Vector3.Distance(handL.position,handR.position)/model.BodyScale;
                float roll=Vector3.Angle(model.transform.up,head.up);
                float aim=Vector3.Angle(model.transform.forward,head.forward);
                // Special Week raises both hands during her personal idle.
                // Use the wrist span as well to distinguish that from a T-pose.
                bool ok=span<1.05f && (!armsDown || drop>.18f) && (!level || (roll<2 && aim<2));
                if(!ok) failed++;
                Debug.Log($"[StandCheck] {(ok?"PASS":"FAIL")} {id} {stage} drop={drop:F3} span={span:F3} tilt={roll:F2} aim={aim:F2}");
            }
            void Capture(string stage)
            {
                using var frames=new CheckFrames(Camera.main,true);
                frames.Draw();
                var image=frames.Capture();
                var dir=Directory.CreateDirectory(Path.Combine(Application.dataPath,"../Checks"));
                File.WriteAllBytes(Path.Combine(dir.FullName,$"stand-{id}-{stage}.png"),image.EncodeToPNG());
                Destroy(image);
            }
            yaw=heading+180;
            pitch=0;
            radius=walkRadius=2.8f;
            for(int i=0;i<6;i++)
            {
                yield return null;
                for(int j=0;j<25;j++) MoveWalk(Vector2.zero,1f/60);
                Place();
                yield return new WaitForEndOfFrame();
                Check("neutral-"+i,true,true);
                if(i==1) Capture("track");
            }
            foreach(bool personal in new[]{false,true})
            {
                if(personal)
                {
                    yield return null;
                    for(int j=0;j<105;j++) MoveWalk(Vector2.zero,1f/60);
                    yield return new WaitForEndOfFrame();
                    Check("personal",true);
                }
                var left=handL.position;
                var right=handR.position;
                bool resize=personal && id=="1002_30" && !Screen.fullScreen;
                int width=Screen.width,height=Screen.height;
                if(resize) Screen.SetResolution(width==1280?1440:1280,width==1280?810:720,false);
                OnApplicationFocus(false);
                float maxDrift=0;
                for(int i=0;i<6;i++)
                {
                    yield return null;
                    SuspendNavigation();
                    yield return new WaitForEndOfFrame();
                    Check((personal?"paused-":"suspended-")+i,true,!personal);
                    maxDrift=Mathf.Max(maxDrift,Mathf.Max(Vector3.Distance(left,handL.position),Vector3.Distance(right,handR.position)));
                    if(i==1 && personal) Capture("suspended");
                }
                bool stable=maxDrift<.02f && (!resize || Screen.width!=width);
                if(!stable) failed++;
                Debug.Log($"[StandCheck] {(stable?"PASS":"FAIL")} {id} suspended personal={personal} hand drift={maxDrift:F4}m width={width}->{Screen.width}");
                if(resize) Screen.SetResolution(width,height,false);
                OnApplicationFocus(true);
                yield return null;
                MoveWalk(Vector2.zero,1f/60);
                yield return new WaitForEndOfFrame();
                Check("resumed",true,!personal);
            }
            if(id!="1002") continue;
            yield return null;
            panel.Click("Gallery");
            Check("gallery-click",false,true);
            if(!model.UmaAnimator.GetCurrentAnimatorStateInfo(0).IsName("motion_2"))
            {
                failed++;
                Debug.LogError("[StandCheck] FAIL missing preview idle on gallery click");
            }
            for(int i=0;i<10;i++)
            {
                yield return new WaitForEndOfFrame();
                Check("gallery-"+i,false,true);
                if(i==0) Capture("gallery");
                yield return null;
            }
            yield return new WaitForSecondsRealtime(.5f);
            Check("gallery-later",false,true);
            if(course || walking || panel.Misses!=0 || UmaViewerBuilder.Instance.CurrentUMAContainer!=model) failed++;
        }
        Debug.Log("[StandCheck] failed="+failed);
        Application.Quit(failed==0?0:3);
    }

    // Check the actual contribution of Suzuka's two translucent layers to
    // the rendered skirt. A renderer can be enabled yet submit no pixels.
    IEnumerator CheckSummerCostume()
    {
        var ui=UmaViewerUI.Instance;
        if(!ui.SelectCharacterPannel.activeSelf) ui.ToggleUIPanel(ui.SelectCharacterPannel);
        yield return null;
        ui.CharactersList.content.GetComponentsInChildren<UmaUIContainer>(true)
            .First(x=>x.Id=="1002").Button.onClick.Invoke();
        yield return null;
        var outfit=ui.CostumeList.content.GetComponentsInChildren<UmaUIContainer>(true).FirstOrDefault(x=>x.Id=="30");
        if(!outfit) { Debug.LogError("[CostumeCheck] Missing 1002_30"); Application.Quit(3); yield break; }
        int failed=0;
        foreach(bool track in new[]{true,false})
        {
            if(!track) { panel.Click("Gallery"); yield return null; }
            outfit.Button.onClick.Invoke();
            yield return new WaitForSecondsRealtime(.6f);
            yield return new WaitForEndOfFrame();
            var model=UmaViewerBuilder.Instance.CurrentUMAContainer;
            if(!model || !model.Body || walking!=track || model.VarCostumeIdLong!="30")
            {
                Debug.LogError($"[CostumeCheck] Missing model or wrong mode track={track}");
                failed++;
                continue;
            }
            var layers=model.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .Where(r=>r.name.StartsWith("M_Body_Alpha")).ToArray();
            var eye=Camera.main;
            var target=model.transform.position+Vector3.up*.74f*model.BodyScale;
            eye.transform.position=target+model.transform.forward*(3.2f*model.BodyScale);
            eye.transform.LookAt(target);
            eye.fieldOfView=36;
            using var frames=new CheckFrames(eye,true);
            frames.Draw();
            var full=frames.Capture();
            var previouslyOff=layers.Select(r=>r.forceRenderingOff).ToArray();
            try
            {
                foreach(var r in layers) r.forceRenderingOff=true;
                frames.Draw();
            }
            finally { for(int i=0;i<layers.Length;i++) layers[i].forceRenderingOff=previouslyOff[i]; }
            var reference=frames.Capture();
            var a=full.GetPixels32();
            var b=reference.GetPixels32();
            int changed=0,total=0;
            int cx=full.width/2,cy=full.height/2;
            // Below the waist bow. The bow alone can survive a broken composite on DX12.
            for(int y=cy-full.height/6;y<cy-full.height/12;y++)
                for(int x=cx-full.height/6;x<cx+full.height/6;x++)
                {
                    int i=y*full.width+x;
                    if(Mathf.Abs(a[i].r-b[i].r)+Mathf.Abs(a[i].g-b[i].g)+Mathf.Abs(a[i].b-b[i].b)>20) changed++;
                    total++;
                }
            bool ok=layers.Length==2 && changed>total*.12f;
            if(!ok) failed++;
            else
            {
                var dir=Directory.CreateDirectory(Path.Combine(Application.dataPath,"../Checks"));
                File.WriteAllBytes(Path.Combine(dir.FullName,track?"1002-30-track.png":"1002-30-gallery.png"),full.EncodeToPNG());
            }
            Debug.Log($"[CostumeCheck] {(ok?"PASS":"FAIL")} 1002_30 track={track} skirt pixels={changed}/{total}");
            Destroy(full);
            Destroy(reference);
        }
        Debug.Log("[CostumeCheck] failed="+failed);
        Application.Quit(failed==0?0:3);
    }

    // Hidden test players don't present a back buffer. Read the preview camera directly.
    static IEnumerator CaptureCharacter(string name)
    {
        // Allow the idle animation to blend in after the timed button handler.
        yield return new WaitForSecondsRealtime(0.45f);
        yield return new WaitForEndOfFrame();
        var frame = Screenshot.GrabFrame(Camera.main, 640, 640, false);
        var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Checks"));
        Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), frame.EncodeToPNG());
        Destroy(frame);
        yield return null;
    }

    IEnumerator CheckCharacters()
    {
        var ui = UmaViewerUI.Instance;
        var builder = UmaViewerBuilder.Instance;
        var loading = UmaSceneController.instance.LoadingProgressPanel;
        int failed = 0;
        yield return new WaitForSecondsRealtime(0.8f);
        ui.ShowMessage("资源缺失提示测试", UIMessageType.Warning);
        yield return null;
        ui.ShowMessage("", UIMessageType.Close);
        foreach (var scenario in new[]{"course","alone","switch","costume"})
        {
            if (scenario=="course") { panel.Show(); SwitchTo("10001",0); }
            else ExitCourse();
            if (!ui.SelectCharacterPannel.activeSelf) ui.ToggleUIPanel(ui.SelectCharacterPannel);
            yield return null;
            string id = scenario=="switch"?"1002":"1001";
            ui.CharactersList.content.GetComponentsInChildren<UmaUIContainer>(true).First(x=>x.Id==id).Button.onClick.Invoke();
            yield return null;
            var outfit = ui.CostumeList.content.GetChild(scenario=="costume"?1:0).GetComponent<UmaUIContainer>();
            Debug.Log($"[ModelCheck] click {scenario} id={id} outfit={outfit.Id}");
            outfit.Button.onClick.Invoke();
            yield return null;
            float deadline = Time.realtimeSinceStartup + 5;
            while ((!builder.CurrentUMAContainer || loading.activeInHierarchy) && Time.realtimeSinceStartup<deadline)
                yield return null;
            yield return CaptureCharacter("character-"+scenario);
            var model = builder.CurrentUMAContainer;
            int meshes = model ? model.GetComponentsInChildren<SkinnedMeshRenderer>().Count(r=>r.enabled && r.sharedMesh) : 0;
            bool ok = !course && model && model.Body && model.Head && meshes>0 && !loading.activeInHierarchy;
            Debug.Log($"[ModelCheck] {scenario} ok={ok} activeProgress={loading.activeInHierarchy} meshes={meshes} course={!!course} model={model?.name}");
            if (!ok) failed++;
        }
        Debug.Log("[ModelCheck] failed="+failed);
        Application.Quit(failed==0?0:3);
    }

    IEnumerator CheckPreviewSwitching()
    {
        var ui = UmaViewerUI.Instance;
        var builder = UmaViewerBuilder.Instance;
        yield return new WaitForSecondsRealtime(0.8f);
        if (!ui.SelectCharacterPannel.activeSelf) ui.ToggleUIPanel(ui.SelectCharacterPannel);
        yield return null;
        int failed = 0;
        var seen = new System.Collections.Generic.HashSet<string>();
        foreach (string id in new[] { "1001", "1002", "1003", "1001", "1002", "1003" })
        {
            bool returning = !seen.Add(id);
            var character = ui.CharactersList.content.GetComponentsInChildren<UmaUIContainer>(true)
                .First(x => x.Id == id);
            var menu = System.Diagnostics.Stopwatch.StartNew();
            character.Button.onClick.Invoke();
            menu.Stop();
            Debug.Log($"[SwitchCheck] menu {id} returning={returning} ms={menu.ElapsedMilliseconds}");
            yield return null;
            var steps = id == "1001" && !returning
                ? new[] { "body:00", "head:30", "head:00", "body:0002_00_00", "head:30", "head:00", "body:00" }
                : new[] { "body:00" };
            string body = null;
            foreach (string step in steps)
            {
                bool head = step.StartsWith("head:");
                string variant = step.Substring(5);
                if (!head) body = variant;
                var list = head ? ui.HeadCostumeList : ui.CostumeList;
                var item = list.content.GetComponentsInChildren<UmaUIContainer>(true).FirstOrDefault(x => x.Id == variant);
                if (!item)
                {
                    Debug.LogError($"[SwitchCheck] missing {id} {step}");
                    failed++;
                    continue;
                }
                int requests = 0, opened = 0, bodies = 0;
                void Progress(int done, int total, string label)
                {
                    if (label == "Loading") requests = total;
                }
                void Opened(UmaDatabaseEntry entry)
                {
                    if (!entry.IsAssetBundle) return;
                    opened++;
                    if (entry.Name.StartsWith(UmaDatabaseController.BodyPath)) bodies++;
                }
                UmaAssetManager.OnLoadProgressChange += Progress;
                UmaAssetManager.OnLoadedBundleUpdate += Opened;
                int start = Time.frameCount;
                var timer = System.Diagnostics.Stopwatch.StartNew();
                item.Button.onClick.Invoke();
                while (UmaAssetManager.LoadCoroutine != null && timer.ElapsedMilliseconds < 8000)
                    yield return null;
                timer.Stop();
                UmaAssetManager.OnLoadProgressChange -= Progress;
                UmaAssetManager.OnLoadedBundleUpdate -= Opened;
                int frames = Time.frameCount - start;
                yield return null;
                var model = builder.CurrentUMAContainer;
                bool ok = model && model.Body && model.Head && model.VarCostumeIdLong == body
                    && model.Body.name.StartsWith(body == "00" ? $"pfb_bdy{id}_00" : $"pfb_bdy{body}_")
                    && builder.CurrentHead != null && builder.CurrentHead.id.ToString() == id
                    && model.Head.name.StartsWith($"pfb_chr{id}_{(head ? variant : "00")}")
                    && (!head || bodies == 0) && (!returning || opened == 0)
                    && model.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r => r.enabled && r.sharedMesh)
                    && requests == 0 && frames == 0;
                Debug.Log($"[SwitchCheck] {id} {step} ok={ok} ms={timer.ElapsedMilliseconds} frames={frames} requests={requests} opened={opened} bodies={bodies} body={model?.Body?.name} head={model?.Head?.name}");
                if (!ok) failed++;
                else if (head || returning)
                    yield return CaptureCharacter($"preview-{id}-{body}-{(head ? variant : "00")}");
            }
        }
        Debug.Log("[SwitchCheck] failed=" + failed);
        Application.Quit(failed == 0 ? 0 : 3);
    }
}

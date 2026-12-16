using System.Collections;
using System.Linq;
using System.IO;
using UnityEngine;

public sealed partial class CourseScene
{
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

using System.Collections;
using System.Linq;
using UnityEngine;

public sealed partial class CourseScene
{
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
            yield return CapturePanel("character-"+scenario);
            var model = builder.CurrentUMAContainer;
            int meshes = model ? model.GetComponentsInChildren<SkinnedMeshRenderer>().Count(r=>r.enabled && r.sharedMesh) : 0;
            bool ok = !course && model && model.Body && model.Head && meshes>0 && !loading.activeInHierarchy;
            Debug.Log($"[ModelCheck] {scenario} ok={ok} activeProgress={loading.activeInHierarchy} meshes={meshes} course={!!course} model={model?.name}");
            if (!ok) failed++;
        }
        Debug.Log("[ModelCheck] failed="+failed);
        Application.Quit(failed==0?0:3);
    }
}

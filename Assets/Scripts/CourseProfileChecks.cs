using System.Collections;
using System.Linq;
using UnityEngine;

public sealed partial class CourseScene
{
    // The test survives a real reload, but only runs under -profile-test.
    static int step;
    static string firstHash;
    static int firstCatalogSize;
    static int failures;

    IEnumerator CheckProfiles()
    {
        yield return new WaitForSecondsRealtime(0.6f);
        var main = UmaViewerMain.Instance;
        var ui = UmaViewerUI.Instance;
        var selector = ui.OtherSettings.RegionDropdown;
        var song = main.Lives.First(s => s.MusicId == 1001);
        var jp = step == 1;
        string hash = main.AbList["livesettings"].Url;
        if (step == 0) { firstHash = hash; firstCatalogSize = main.AbList.Count; }
        bool valid = selector.value == (jp ? 1 : 0) &&
            song.SongName == (jp ? "うまぴょい伝説" : "賽馬娘蹦跳傳說") &&
            (hash != firstHash) == jp && (main.AbList.Count != firstCatalogSize) == jp;
        if (!ui.SelectCharacterPannel.activeSelf) ui.ToggleUIPanel(ui.SelectCharacterPannel);
        yield return null;
        ui.CharactersList.content.GetComponentsInChildren<UmaUIContainer>(true).First(x=>x.Id=="1001").Button.onClick.Invoke();
        yield return null;
        ui.CostumeList.content.GetChild(0).GetComponent<UmaUIContainer>().Button.onClick.Invoke();
        yield return null;
        float limit = Time.realtimeSinceStartup + 20;
        while (UmaAssetManager.LoadCoroutine != null && Time.realtimeSinceStartup < limit) yield return null;
        var model = UmaViewerBuilder.Instance.CurrentUMAContainer;
        valid &= model && model.Body && model.Head && model.GetComponentsInChildren<SkinnedMeshRenderer>()
            .Any(r=>r.enabled && r.sharedMesh && r.sharedMaterial && r.sharedMaterial.shader.isSupported);
        ui.OtherSettings.gameObject.SetActive(true);
        yield return null;
        var scroll = selector.GetComponentInParent<UnityEngine.UI.ScrollRect>();
        if (scroll) scroll.verticalNormalizedPosition = 0;
        yield return CapturePanel("profile-"+step);
        panel.Show();
        SwitchTo("10001",0);
        valid &= course != null;
        Debug.Log($"[ProfileCheck] step={step} song={song.SongName} entries={main.AbList.Count} lives={main.Lives.Count} model={model?.name} course={!!course} valid={valid}");
        if (!valid) failures++;
        if (++step == 3)
        {
            Debug.Log("[ProfileCheck] failures="+failures);
            Application.Quit(failures==0 ? 0 : 3);
            yield break;
        }
        selector.value = step == 1 ? 1 : 0;
    }
}

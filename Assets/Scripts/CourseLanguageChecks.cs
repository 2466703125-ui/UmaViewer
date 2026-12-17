using System.Collections;
using System.Linq;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public sealed partial class CourseScene
{
    // A hidden Windows player does not present its back buffer. Render the UI
    // into a temporary target so layout checks work without a desktop capture.
    static void CaptureLanguagePanel(string file)
    {
        var canvas = UmaViewerUI.Instance.OtherSettings.LanguageDropdown.GetComponentInParent<Canvas>(true).rootCanvas;
        var oldMode = canvas.renderMode;
        var oldCamera = canvas.worldCamera;
        var oldDistance = canvas.planeDistance;
        var last = RenderTexture.active;
        var camera = new GameObject("LanguageTestCamera").AddComponent<Camera>();
        camera.enabled = false;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.39f,.55f,.74f);
        camera.cullingMask = (1 << canvas.gameObject.layer) | (1 << LayerMask.NameToLayer("UI"));
        var rt = RenderTexture.GetTemporary(Screen.width,Screen.height,24);
        var frame = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture = rt;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = rt;
            frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
            frame.Apply();
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath,"../Checks"));
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir,file+".png"),frame.EncodeToPNG());
            var labels = canvas.GetComponentsInChildren<TextMeshProUGUI>(true)
                .Where(t=>!t.GetComponentInParent<UmaUIContainer>(true))
                .Select(t=>$"{t.gameObject.activeInHierarchy} {t.name} {t.fontSize:F1} {t.font?.name} {t.isTextOverflowing} {t.text}");
            File.WriteAllLines(Path.Combine(dir,file+".txt"),labels);
        }
        finally
        {
            canvas.worldCamera = oldCamera;
            canvas.planeDistance = oldDistance;
            canvas.renderMode = oldMode;
            camera.targetTexture = null;
            RenderTexture.active = last;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(frame);
            Destroy(camera.gameObject);
        }
    }

    IEnumerator CheckLanguages()
    {
        yield return new WaitForSecondsRealtime(1f);
        var ui = UmaViewerUI.Instance;
        var other = ui.OtherSettings;
        var scene = SceneManager.GetActiveScene();
        var originalUi = other.InterfaceDropdown.value;
        var originalNames = other.LanguageDropdown.value;
        int failed = 0;
        var row = other.LanguageDropdown.transform.parent;
        var list = other.LanguageDropdown.GetComponentInParent<ScrollRect>(true);
        for (var p = row; p && p != list?.transform; p = p.parent) p.gameObject.SetActive(true);
        panel.Show();
        SwitchTo("10001",0);
        yield return new WaitForSecondsRealtime(.5f);
        var previous = course;
        foreach (var index in new[]{0,1,0})
        {
            other.InterfaceDropdown.value = index;
            yield return new WaitForSecondsRealtime(.3f);
            bool ok = previous && course == previous && SceneManager.GetActiveScene()==scene &&
                other.LanguageDropdown.value == originalNames && (int)Config.Instance.UiLanguage == index &&
                other.InterfaceDropdown.transform.parent.GetSiblingIndex()==row.GetSiblingIndex()+1;
            ok &= other.InterfaceDropdown.captionText.text == (index == 0 ? "简体中文" : "English") &&
                other.RegionDropdown.captionText.text == UiLocale.Get(ResourceProfiles.Selected == 0 ? "tw" : "jp");
            if (index == 1)
                ok &= UiLocale.Message("[Live错误] 角色 12 动作初始化失败: test") ==
                    "[Live] Motion setup failed for performer 12: test";
            if (!ok) failed++;
            Debug.Log($"[LocaleCheck] course={ok} locale={index} labels={FindObjectsOfType<UiCaption>(true).Length} region={other.RegionDropdown.captionText.text}");
            CaptureLanguagePanel("language-"+index);
            if (list)
            {
                Canvas.ForceUpdateCanvases();
                list.StopMovement();
                list.verticalNormalizedPosition = 0;
                yield return null;
            }
            other.InterfaceDropdown.Show();
            yield return new WaitForSecondsRealtime(.25f);
            CaptureLanguagePanel("language-dropdown-"+index);
            other.InterfaceDropdown.Hide();
            yield return new WaitForSecondsRealtime(.25f);
            CaptureLanguagePanel("language-settings-"+index);
            if (list) list.verticalNormalizedPosition = 1;
        }
        other.LanguageDropdown.value = (originalNames + 1) % 3;
        yield return null;
        if (!previous || course != previous || SceneManager.GetActiveScene() != scene) failed++;
        other.LanguageDropdown.value = originalNames;
        ExitCourse();
        if (!ui.SelectCharacterPannel.activeSelf) ui.ToggleUIPanel(ui.SelectCharacterPannel);
        yield return null;
        var item = ui.CharactersList.content.GetComponentsInChildren<UmaUIContainer>(true).First(x=>x.Id=="1001");
        item.Button.onClick.Invoke();
        yield return null;
        ui.CostumeList.content.GetChild(0).GetComponent<UmaUIContainer>().Button.onClick.Invoke();
        yield return null;
        float until = Time.realtimeSinceStartup + 25;
        while (UmaAssetManager.LoadCoroutine!=null && Time.realtimeSinceStartup<until) yield return null;
        var model = UmaViewerBuilder.Instance.CurrentUMAContainer;
        yield return new WaitForSecondsRealtime(.3f);
        CaptureLanguagePanel("language-model");
        var args = System.Environment.GetCommandLineArgs();
        int add = System.Array.IndexOf(args,"-add-profile-test");
        if (add >= 0 && add+1 < args.Length)
        {
            var region = ResourceProfiles.Selected;
            yield return ResourceProfiles.Choose(1-region, args[add+1], other.RegionDropdown);
            bool saved = other.RegionDropdown.interactable && ResourceProfiles.Selected == region &&
                model && model == UmaViewerBuilder.Instance.CurrentUMAContainer && scene == SceneManager.GetActiveScene();
            if (!saved) failed++;
            Debug.Log($"[SetupCheck] second profile preserved model={saved}");
        }
        var names = new System.Collections.Generic.HashSet<string>();
        var clothes = ui.CostumeList.content.GetComponentsInChildren<UmaUIContainer>(true);
        var school = clothes.First(c=>c.Id=="0002_00_00");
        var signature = clothes.First(c=>c.Id=="00");
        var azure = clothes.First(c=>c.Id=="0050_00_00");
        var npc = clothes.First(c=>c.Id=="0007_00_00");
        foreach (var index in new[]{0,2,1,0})
        {
            other.LanguageDropdown.value = index;
            yield return new WaitForSecondsRealtime(.25f);
            var name = item.Name;
            if (Config.Instance.Language == Language.Cn)
            {
                var roster = UmaViewerMain.Instance;
                var teio = ui.CharactersList.content.GetComponentsInChildren<UmaUIContainer>(true)
                    .FirstOrDefault(c => c.Id == "1003");
                var mob = ui.MobCharactersList.content.GetComponentsInChildren<UmaUIContainer>(true)
                    .FirstOrDefault();
                bool namesOk = teio && teio.Name == "1003 东海帝王" && mob && mob.Name == "珠宝软玉"
                    && new CharaEntry { Id = 9001 }.GetName() == "骏川手纲"
                    && new CharaEntry { Id = 1139 }.GetName() == "赌城大道"
                    && new CharaEntry { Id = 1090 }.GetName() == "极峰"
                    && new CharaEntry { Id = 1091 }.GetName() == "强击"
                    && new CharaEntry { Id = 9007 }.GetName() == "美丽安心泽"
                    && new CharaEntry { Id = 9923, IsMob = true }.GetName() == "BC篇序章用3"
                    && new CharaEntry { Id = 10001, IsMob = true }.GetName() == "再次需求"
                    && new CharaEntry { Id = 10253, IsMob = true }.GetName() == "赛马娘 UM_10253_00"
                    && new CharaEntry { Id = 10328, IsMob = true }.GetName() == "赛马娘_10328"
                    && roster.MobCharacters.All(c => c.Id != 10001 && c.Id != 10253 && c.Id != 10328)
                    && roster.MobCharacters.Any(c => c.Id == 9001 && c.GetName() == "玳瑁甲胄")
                    && roster.MobCharacters.All(c => c.Id != 9100 || c.GetName() == "柯巴之瞳");
                Debug.Log($"[NameCheck] ok={namesOk} teio={teio?.Name} mob={mob?.Name} count={roster.MobCharacters.Count}");
                if (!namesOk) failed++;
            }
            names.Add(name);
            string uniform = school.Name, silks = signature.Name;
            bool translated = azure.Name == new[]{"荣耀蔚蓝 [A]","Glorious Azure [A]","グロリアスアジュール [A]"}[index] &&
                npc.Name == new[]{"路人决胜服 1","NPC Silks 1","NPC勝負服1"}[index] && uniform == new[]{"夏季校服","Summer Uniform","夏制服"}[index] &&
                silks == new[]{"特别梦想家","Special Dreamer","スペシャルドリーマー"}[index];
            Debug.Log($"[OutfitCheck] index={index} uniform={uniform} silks={silks} translated={translated}");
            var parent = ui.CharactersList;
            parent.StopMovement();
            parent.verticalNormalizedPosition = .7f;
            yield return null;
            float scroll = parent.verticalNormalizedPosition;
            other.InterfaceDropdown.value = 1-other.InterfaceDropdown.value;
            yield return new WaitForSecondsRealtime(.25f);
            CaptureLanguagePanel("clothes-"+index+"-"+Config.Instance.UiLanguage);
            bool ok = translated && uniform == school.Name && silks == signature.Name &&
                model && model.Body && model.Head && model==UmaViewerBuilder.Instance.CurrentUMAContainer &&
                SceneManager.GetActiveScene()==scene && name==item.Name && ui.SelectCharacterPannel.activeSelf &&
                Mathf.Abs(parent.verticalNormalizedPosition-scroll) < .01f;
            if (!ok) failed++;
            Debug.Log($"[LocaleCheck] model={ok} language={index} name={name} ui={Config.Instance.UiLanguage}");
        }
        if (names.Count < 3) failed++;
        other.LanguageDropdown.value = originalNames;
        other.InterfaceDropdown.value = originalUi;
        Debug.Log($"[LocaleCheck] failed={failed}");
        Application.Quit(failed==0?0:3);
    }
}

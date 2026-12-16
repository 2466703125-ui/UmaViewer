#if UNITY_STANDALONE || UNITY_EDITOR
using SFB;
#endif

#if UNITY_EDITOR
using UnityEditor;
#endif

using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using TMPro;
using UnityEngine;

using UnityEngine.UI;

public class UISettingsOther : MonoBehaviour
{
    public Button UpdateDBButton;
    public TMP_Dropdown RegionDropdown;
    public TMP_Dropdown WorkModeDropdown;
    public TMP_Dropdown LanguageDropdown;
    public TMP_Dropdown FrameRateDropdown;
    public TMP_Dropdown InterfaceDropdown { get; private set; }
    private IEnumerator _updateResVerCoroutine;

    public void ApplySettings()
    {
        EnsureLanguageOptions();
        UiLocale.Bind(LanguageDropdown.transform.parent.GetChild(0).GetComponentInChildren<TextMeshProUGUI>(true), "names");
        if (!InterfaceDropdown)
            InterfaceDropdown = AddRow("InterfaceLanguage", "interface", LanguageDropdown,
                new List<string> { "简体中文", "English" }, ChangeInterface);
        if (!FrameRateDropdown)
            FrameRateDropdown = AddRow("FrameRate", "fps", InterfaceDropdown,
                new List<string> { "60 FPS", "30 FPS" }, ChangeFrameRate);
        InterfaceDropdown.SetValueWithoutNotify((int)Config.Instance.UiLanguage);
        InterfaceDropdown.RefreshShownValue();
        WorkModeDropdown.SetValueWithoutNotify((int)Config.Instance.WorkMode);
        if (ResourceProfiles.Enabled)
        {
            AddProfileButtons();
            RefreshServers();
            WorkModeDropdown.interactable = false;
        }
        else RegionDropdown.SetValueWithoutNotify((int)Config.Instance.Region);
        LanguageDropdown.SetValueWithoutNotify(LanguageToDropdownValue(Config.Instance.Language));
        FrameRateDropdown?.SetValueWithoutNotify(FrameRateToDropdownValue(Config.Instance.GetTargetFrameRate()));
        FrameRateDropdown?.RefreshShownValue();
        UmaViewerMain.ApplyFrameRateLimit();
        UpdateDBButton.interactable = (Config.Instance.WorkMode == WorkMode.Standalone);
    }

    private void EnsureLanguageOptions()
    {
        if (LanguageDropdown == null)
            return;

        var options = new List<string>
        {
            "简体中文",
            "English",
            "日本語"
        };

        bool optionsMatch = LanguageDropdown.options.Count == options.Count;
        if (optionsMatch)
        {
            for (int i = 0; i < options.Count; i++)
            {
                if (LanguageDropdown.options[i].text != options[i])
                {
                    optionsMatch = false;
                    break;
                }
            }
        }

        if (!optionsMatch)
        {
            LanguageDropdown.ClearOptions();
            LanguageDropdown.AddOptions(options);
        }
    }

    private int LanguageToDropdownValue(Language language)
    {
        switch (language)
        {
            case Language.Cn:
                return 0;
            case Language.En:
                return 1;
            case Language.Jp:
            default:
                return 2;
        }
    }

    private Language DropdownValueToLanguage(int value)
    {
        switch (value)
        {
            case 0:
                return Language.Cn;
            case 1:
                return Language.En;
            case 2:
            default:
                return Language.Jp;
        }
    }

    TMP_Dropdown AddRow(string rowName, string labelKey, TMP_Dropdown after,
        List<string> options, UnityEngine.Events.UnityAction<int> change)
    {
        var source = (RectTransform)LanguageDropdown.transform.parent;
        var parent = (RectTransform)source.parent;
        var row = Instantiate(source, parent);
        row.name = rowName;
        row.SetSiblingIndex(after.transform.parent.GetSiblingIndex() + 1);
        var dropdown = row.GetComponentInChildren<TMP_Dropdown>(true);
        dropdown.name = rowName + "Dropdown";
        dropdown.onValueChanged = new TMP_Dropdown.DropdownEvent();
        dropdown.ClearOptions();
        dropdown.AddOptions(options);
        dropdown.onValueChanged.AddListener(change);
        UiLocale.Bind(row.GetChild(0).GetComponentInChildren<TextMeshProUGUI>(true), labelKey);
        parent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, parent.rect.height + source.rect.height);
        LayoutRebuilder.MarkLayoutForRebuild(parent);
        return dropdown;
    }

    public void ChangeInterface(int index)
    {
        var language = (InterfaceLanguage)index;
        if (Config.Instance.UiLanguage == language) return;
        Config.Instance.UiLanguage = language;
        Config.Instance.UpdateConfig(false);
        UiLocale.Refresh();
    }

    private int FrameRateToDropdownValue(int frameRate)
    {
        return frameRate == 30 ? 1 : 0;
    }

    private int DropdownValueToFrameRate(int value)
    {
        return value == 1 ? 30 : 60;
    }

    public void ChangeFrameRate(int value)
    {
        var frameRate = DropdownValueToFrameRate(value);
        if (Config.Instance.TargetFrameRate != frameRate)
        {
            Config.Instance.TargetFrameRate = frameRate;
            Config.Instance.UpdateConfig(false);
        }
        UmaViewerMain.ApplyFrameRateLimit();
    }

    public void ChangeLanguage(int lang)
    {
        Language language = DropdownValueToLanguage(lang);
        if (Config.Instance.Language != language)
        {
            Config.Instance.Language = language;
            Config.Instance.UpdateConfig(false);

            UmaViewerMain.Instance.RefreshNames();
        }
    }

    private void ChangeProfile(int value)
    {
        RegionDropdown.SetValueWithoutNotify(ResourceProfiles.Selected);
        if (value != ResourceProfiles.Selected)
            UmaSceneController.instance.StartCoroutine(ResourceProfiles.Switch(value, RegionDropdown));
    }

    public void ChangeRegion(int region)
    {
        if ((int)Config.Instance.Region != region)
        {
            Config.Instance.Region = (Region)region;
            Config.Instance.UpdateConfig(false);
            StartCoroutine(UmaViewerUI.Instance.ApplyGraphicsSettings());
        }
    }

    public void ChangeWorkMode(int mode)
    {
        if ((int)Config.Instance.WorkMode != mode)
        {
            Config.Instance.WorkMode = (WorkMode)mode;
            Config.Instance.UpdateConfig(true);
        }
    }

    public void UpdateGameDB()
    {
        if (_updateResVerCoroutine != null && Config.Instance.WorkMode != WorkMode.Standalone) return;
        Popup.Create($"Automatic database update is no longer supported until all issues with new files are resolved. Please run the game to obtain required files.", -1, 200,
            "Ok", null, "Ok");
    }

    Transform twRow;
    void AddProfileButtons()
    {
        if (twRow) return;
        var row = transform.Find("ChangeDataPath") as RectTransform;
        if (!row) { UnityEngine.Debug.LogError("Missing data path row"); return; }
        var parent = (RectTransform)row.parent;
        twRow = Instantiate(row, parent);
        twRow.name = "TaiwanDataPath";
        twRow.SetSiblingIndex(row.GetSiblingIndex() + 1);
        var twButton = twRow.GetComponentInChildren<Button>(true);
        twButton.onClick = new Button.ButtonClickedEvent();
        twButton.onClick.AddListener(() => PickProfile(0));
        UiLocale.Bind(row.GetComponentInChildren<Text>(true), "data.jp");
        UiLocale.Bind(twRow.GetComponentInChildren<Text>(true), "data.tw");
        parent.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, parent.rect.height + row.rect.height);
        LayoutRebuilder.MarkLayoutForRebuild(parent);
    }

    internal void RefreshServers()
    {
        RegionDropdown.onValueChanged = new TMP_Dropdown.DropdownEvent();
        RegionDropdown.ClearOptions();
        UiLocale.Style(RegionDropdown.captionText, LabelWeight.Medium);
        UiLocale.Style(RegionDropdown.itemText, LabelWeight.Medium);
        RegionDropdown.AddOptions(ResourceProfiles.NeedsSetup
            ? new List<string> { UiLocale.Get("data.empty") }
            : new List<string> { UiLocale.Get("tw"), UiLocale.Get("jp") });
        RegionDropdown.SetValueWithoutNotify(Mathf.Max(0, ResourceProfiles.Selected));
        RegionDropdown.interactable = ResourceProfiles.Available(0) && ResourceProfiles.Available(1);
        RegionDropdown.RefreshShownValue();
        RegionDropdown.onValueChanged.AddListener(ChangeProfile);
    }

    internal void ShowSetup()
    {
        Popup.Create(UiLocale.Get("data.setup"), 680, 245,
            UiLocale.Get("data.jp"), () => PickProfile(1), UiLocale.Get("data.tw"), () => PickProfile(0));
    }

    void PickProfile(int index)
    {
        var title = UiLocale.Get(index == 1 ? "data.jp" : "data.tw");
        string folder = ResourceProfiles.Folder(index);
        if (!Directory.Exists(folder)) folder = "";
        string chosen = null;
#if UNITY_EDITOR
        chosen = EditorUtility.OpenFolderPanel(title, folder, "");
#elif UNITY_STANDALONE
        var paths = StandaloneFileBrowser.OpenFolderPanel(title, folder, false);
        if (paths != null && paths.Length != 0) chosen = paths[0];
#endif
        if (!string.IsNullOrWhiteSpace(chosen))
            UmaSceneController.instance.StartCoroutine(ResourceProfiles.Choose(index, chosen, RegionDropdown));
    }

    public void ChangeDataPath()
    {
        if (ResourceProfiles.Enabled) { PickProfile(1); return; }
#if UNITY_EDITOR
        var path = new[] { EditorUtility.OpenFolderPanel(UiLocale.TextFor("Select Folder"), Config.Instance.MainPath, "") };
#elif UNITY_STANDALONE
        var path = StandaloneFileBrowser.OpenFolderPanel(UiLocale.TextFor("Select Folder"), Config.Instance.MainPath, false);
#endif
#if UNITY_EDITOR || UNITY_STANDALONE
        if (path != null && path.Length > 0 && !string.IsNullOrEmpty(path[0]) && path[0] != Config.Instance.MainPath)
        {
            Config.Instance.MainPath = path[0];
            Config.Instance.UpdateConfig(true);
        }
#endif
    }

    public void OpenConfig()
    {
#if UNITY_STANDALONE || UNITY_EDITOR
        if (File.Exists(Config.configPath))
        {
            Process.Start(new ProcessStartInfo()
            {
                FileName = Config.configPath,
                UseShellExecute = true
            });
        }
#else
        UmaViewerUI.Instance.ShowMessage("Not supported on this platform", UIMessageType.Warning);
#endif
    }

    public void UnloadAllBundle() => UmaAssetManager.UnloadAllBundle(true);
}

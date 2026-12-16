using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public enum InterfaceLanguage { Chinese, English }
public enum LabelWeight { Regular, Medium, Bold }

public static class UiLocale
{
    static Dictionary<string,string> zh, en;
    static readonly Dictionary<string,string> keys = new Dictionary<string,string>(StringComparer.Ordinal);
    static readonly Font[] fonts = new Font[3];
    static readonly TMP_FontAsset[] tmp = new TMP_FontAsset[3];
    static readonly string[] paths = { "ViewerSansSC-Regular", "ViewerSansSC-Medium", "NotoSansCJKsc-Bold" };
    public static bool Chinese => Config.Instance != null && Config.Instance.UiLanguage == InterfaceLanguage.Chinese;
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Setup()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
    }

    static void OnScene(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects()) Localize(root);
    }

    static void Load()
    {
        if (en != null) return;
        en = JsonConvert.DeserializeObject<Dictionary<string,string>>(Resources.Load<TextAsset>("Localization/en").text);
        zh = JsonConvert.DeserializeObject<Dictionary<string,string>>(Resources.Load<TextAsset>("Localization/zh-CN").text);
        foreach (var pair in en) keys[pair.Value] = pair.Key;
        foreach (var pair in zh) if (!keys.ContainsKey(pair.Value)) keys[pair.Value] = pair.Key;
        keys["Language:"] = "names";
        keys["FrameRate"] = "fps";
    }

    public static string Get(string id)
    {
        Load();
        if (Chinese && zh.TryGetValue(id,out var value)) return value;
        return en.TryGetValue(id,out var original) ? original : id;
    }

    public static string Key(string source)
    {
        if (string.IsNullOrEmpty(source)) return null;
        Load();
        source = source.Trim();
        if (source == "Speed: 1.0") return "initialSpeed";
        if (source.StartsWith("H - show/hide this", StringComparison.Ordinal)) return "helpMove";
        if (source.StartsWith("Space Toggle:", StringComparison.Ordinal)) return "helpPivot";
        return keys.TryGetValue(source,out var id) ? id : null;
    }

    public static string TextFor(string source)
    {
        var id = Key(source);
        return id == null ? source : Get(id);
    }

    public static Font FontFor(LabelWeight weight)
    {
        int i = (int)weight;
        if (!fonts[i]) fonts[i] = Resources.Load<Font>("Fonts/" + paths[i]);
        return fonts[i];
    }

    public static TMP_FontAsset TmpFont(LabelWeight weight)
    {
        if (weight == LabelWeight.Bold) return UmaUIContainer.GetRuntimeCjkFont();
        int i = (int)weight;
        if (!tmp[i])
        {
            tmp[i] = TMP_FontAsset.CreateFontAsset(FontFor(weight), 64, 7,
                GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            tmp[i].name = paths[i] + " Dynamic";
            tmp[i].fallbackFontAssetTable = new List<TMP_FontAsset> { UmaUIContainer.GetRuntimeCjkFont() };
        }
        return tmp[i];
    }

    public static void Style(Component label, LabelWeight weight)
    {
        if (label is TMP_Text t)
        {
            t.font = TmpFont(weight);
            t.fontStyle &= ~FontStyles.Bold;
            t.fontWeight = FontWeight.Regular;
            if (!t.enableAutoSizing && t.fontSize > 12)
            {
                t.fontSizeMax = t.fontSize;
                t.fontSizeMin = Mathf.Max(11, t.fontSize * 0.62f);
                t.enableAutoSizing = true;
            }
        }
        else if (label is Text u)
        {
            u.font = FontFor(weight);
            u.fontStyle = FontStyle.Normal;
            if (!u.resizeTextForBestFit && u.fontSize > 12)
            {
                u.resizeTextMaxSize = u.fontSize;
                u.resizeTextMinSize = Mathf.Max(11, Mathf.RoundToInt(u.fontSize * 0.65f));
                u.resizeTextForBestFit = true;
            }
        }
    }

    public static string Message(string message)
    {
        if (string.IsNullOrEmpty(message)) return message;
        var key = Key(message);
        if (key != null) return Get(key);
        // Upstream Live emits already formatted diagnostics. Preserve the slot number
        // and exception detail while translating the known message template.
        if (!Chinese && (message.StartsWith("[Live",StringComparison.Ordinal) ||
            message.StartsWith("未找到伴奏音轨",StringComparison.Ordinal)))
        {
            var number = System.Text.RegularExpressions.Regex.Match(message, @"[0-9]+");
            if (number.Success)
            {
                var template = message.Substring(0,number.Index) + "{0}" + message.Substring(number.Index + number.Length);
                int end = template.IndexOf(": ",number.Index,StringComparison.Ordinal);
                var id = Key(end < 0 ? template : template.Substring(0,end));
                if (id != null) return string.Format(Get(id),number.Value) + (end < 0 ? "" : template.Substring(end));
            }
        }
        foreach (var pair in Chinese ? en : zh)
            if (pair.Key.StartsWith("msg.") && message.StartsWith(pair.Value,StringComparison.Ordinal))
                return Get(pair.Key) + message.Substring(pair.Value.Length);
        return message;
    }

    static LabelWeight Weight(Component label)
    {
        if (label.GetComponentInParent<Selectable>(true) is Button)
            return label is TMP_Text t && (t.enableAutoSizing ? t.fontSizeMax : t.fontSize) >= 25
                ? LabelWeight.Bold : LabelWeight.Medium;
        return LabelWeight.Regular;
    }

    // Bind only recognized interface captions. Do not translate data rows or editable text.
    static void Caption(Component label, string source)
    {
        if (string.IsNullOrEmpty(source) || label.GetComponent<UiCaption>()?.IsBound == true ||
            label.GetComponentInParent<UmaUIContainer>(true)) return;
        if (source.StartsWith("Made by ",StringComparison.Ordinal))
        {
            Bind(label,"creditsLine",source.Substring(8));
            return;
        }
        var id = Key(source);
        if (id == null) return;
        var input = label.GetComponentInParent<InputField>(true);
        var tmpInput = label.GetComponentInParent<TMP_InputField>(true);
        if ((input && input.textComponent == label) || (tmpInput && tmpInput.textComponent == label)) return;
        Bind(label,id);
    }

    public static void Bind(Component label, string id, params object[] args)
    {
        if (!label) return;
        var binding = label.GetComponent<UiCaption>() ?? label.gameObject.AddComponent<UiCaption>();
        binding.Set(label,id,args);
    }

    public static void Set(Component label,string source)
    {
        var id = Key(source);
        if (id != null) Bind(label,id);
        else Bind(label,null,source);
    }

    internal static void StyleCaption(Component label,string id)
    {
        var weight = Weight(label);
        if (id != null && (id.StartsWith("nav.") || id == "settings" || id == "colors" ||
            id == "camera" || id == "model" || id == "sound" || id == "animation" ||
            id == "environment" || id == "shot" || id == "loaded" || id == "other" || id == "about"))
            weight = LabelWeight.Bold;
        Style(label,weight);
    }

    static void DropdownLabels(TMP_Dropdown d)
    {
        if (!d.captionText || !d.itemText) return;
        foreach (var o in d.options) o.text = TextFor(o.text);
        Style(d.captionText,LabelWeight.Medium);
        Style(d.itemText,LabelWeight.Medium);
        d.RefreshShownValue();
    }

    public static void Localize(GameObject root)
    {
        foreach (var t in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            if (!t.GetComponentInParent<TMP_Dropdown>(true)) Caption(t,t.text);
        foreach (var u in root.GetComponentsInChildren<Text>(true))
            if (!u.GetComponentInParent<Dropdown>(true)) Caption(u,u.text);
        foreach (var d in root.GetComponentsInChildren<TMP_Dropdown>(true)) DropdownLabels(d);
        foreach (var d in root.GetComponentsInChildren<Dropdown>(true))
        {
            if (!d.captionText || !d.itemText) continue;
            foreach (var o in d.options) o.text = TextFor(o.text);
            Style(d.captionText,LabelWeight.Medium);
            Style(d.itemText,LabelWeight.Medium);
            d.RefreshShownValue();
        }
    }

    public static void Refresh()
    {
        foreach (var binding in Object.FindObjectsOfType<UiCaption>(true)) binding.Refresh();
        foreach (var d in Object.FindObjectsOfType<TMP_Dropdown>(true)) DropdownLabels(d);
        foreach (var d in Object.FindObjectsOfType<Dropdown>(true))
        {
            foreach (var o in d.options) o.text = TextFor(o.text);
            d.RefreshShownValue();
        }
        Changed?.Invoke();
    }
}

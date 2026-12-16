using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public class UmaUIContainer : MonoBehaviour
{
    private const string ChineseFontSourceResourcePath = "Fonts/NotoSansCJKsc-Bold";
    private const float ChineseFontSize = 20f;
    private static TMP_FontAsset _runtimeChineseFont;
    private static bool _chineseFontMissingLogged;

    public enum TextType
    {
        Text = 0,
        TextMesh = 1
    }

    [FormerlySerializedAs("TextComponentType")]
    [SerializeField]
    private TextType textComponentType = TextType.TextMesh;

    public TextMeshProUGUI TextMesh;
    public Text Text;

    public Button Button;
    public Slider Slider;
    public Toggle Toggle;
    public Image Image;
    public Image ToggleImage;
    public string Id;

    public TextType TextComponentType
    {
        get => textComponentType;
        set
        {
            textComponentType = value;
            if (textComponentType == TextType.TextMesh)
                ApplyListFont();
            RefreshTextComponent();
        }
    }

    public string Name
    {
        get
        {
            if (UseTextMesh)
                return TextMesh.text;

            if (Text != null)
                return Text.text;

            return string.Empty;
        }

        set
        {
            if (UseTextMesh)
            {
                TextMesh.text = value ?? string.Empty;
                return;
            }

            if (Text != null)
                Text.text = value ?? string.Empty;
        }
    }

    public float FontSize
    {
        get
        {
            if (UseTextMesh)
                return TextMesh.fontSize;

            if (Text != null)
                return Text.fontSize;

            return 0f;
        }

        set
        {
            if (UseTextMesh)
            {
                TextMesh.fontSize = value;
                if (TextMesh.enableAutoSizing) TextMesh.fontSizeMax = value;
                return;
            }

            if (Text != null)
                Text.fontSize = Mathf.RoundToInt(value);
        }
    }

    private bool UseTextMesh => textComponentType == TextType.TextMesh && TextMesh != null;
    private void Awake()
    {
        if (textComponentType == TextType.TextMesh)
            ApplyListFont();
        RefreshTextComponent();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        RefreshTextComponent();
    }
#endif

    public void UseTextMeshPro()
    {
        textComponentType = TextType.TextMesh;
        ApplyListFont();
        RefreshTextComponent();
    }

    string outfitId;
    CostumeEntry outfit;
    public void BindOutfit(string id, CostumeEntry entry)
    {
        outfitId = id;
        outfit = entry;
        if (TextMesh) UseTextMeshPro();
        Component label = UseTextMesh ? (Component)TextMesh : Text;
        if (label) UiLocale.Style(label, LabelWeight.Medium);
        if (UseTextMesh)
        {
            var rect = TextMesh.rectTransform;
            rect.offsetMin = new Vector2(8, 6);
            rect.offsetMax = new Vector2(-Image.rectTransform.sizeDelta.x - 6, -6);
            TextMesh.fontSizeMax = 18;
            TextMesh.fontSizeMin = 12;
            TextMesh.enableWordWrapping = true;
            TextMesh.overflowMode = TextOverflowModes.Ellipsis;
            TextMesh.lineSpacing = 0;
        }
        else if (Text) Text.lineSpacing = 1;
        RefreshName();
    }

    CharaEntry boundCharacter;
    bool includeId;

    public void BindCharacter(CharaEntry entry, bool showId = true)
    {
        boundCharacter = entry;
        includeId = showId;
        UseLocalizedText();
        RefreshName();
    }

    public void RefreshName()
    {
        if (outfitId != null)
        {
            Name = name = OutfitNames.Resolve(outfitId, outfit);
            return;
        }
        if (boundCharacter == null) return;
        Name = name = (includeId ? boundCharacter.Id + " " : "") + boundCharacter.GetName();
    }

    public void BindLabel(string source)
    {
        name = source;
        Component label = UseTextMesh ? (Component)TextMesh : Text;
        if (label) UiLocale.Set(label,source);
    }

    public void UseLocalizedText()
    {
        if (TextMesh) UseTextMeshPro();
        else UseLegacyText();
        if (UseTextMesh)
        {
            FontSize = ChineseFontSize;
            UiLocale.Style(TextMesh, LabelWeight.Bold);
        }
        else if (Text) UiLocale.Style(Text,LabelWeight.Bold);
    }

    public void UseLegacyText()
    {
        textComponentType = TextType.Text;
        RefreshTextComponent();
    }

    private void RefreshTextComponent()
    {
        bool useTmp =
            textComponentType == TextType.TextMesh &&
            TextMesh != null;

        if (TextMesh != null)
            TextMesh.gameObject.SetActive(useTmp);

        if (Text != null)
            Text.gameObject.SetActive(!useTmp);
    }

    private void ApplyListFont()
    {
        if (TextMesh) UiLocale.Style(TextMesh, LabelWeight.Medium);
    }

    public static TMP_FontAsset GetRuntimeCjkFont()
    {
        if (_runtimeChineseFont != null)
            return _runtimeChineseFont;

        Font sourceFont = Resources.Load<Font>(ChineseFontSourceResourcePath);
        if (sourceFont == null)
        {
            if (!_chineseFontMissingLogged)
            {
                Debug.LogError($"Chinese font not found at Resources/{ChineseFontSourceResourcePath}.");
                _chineseFontMissingLogged = true;
            }
            return null;
        }

        _chineseFontMissingLogged = false;

        _runtimeChineseFont = TMP_FontAsset.CreateFontAsset(sourceFont, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);

        if (_runtimeChineseFont != null)
            _runtimeChineseFont.name = "Noto Sans CJK SC Bold Dynamic";

        return _runtimeChineseFont;
    }
}

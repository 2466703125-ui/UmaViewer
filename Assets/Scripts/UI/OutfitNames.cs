using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

// Order in outfits.json follows Language.En, Language.Jp, Language.Cn.
// The prefab variant is more specific than the shared dress_data row.
internal static class OutfitNames
{
    static Dictionary<string,string[]> names;

    public static string Resolve(string variant, CostumeEntry entry)
    {
        if (names == null)
            names = JsonConvert.DeserializeObject<Dictionary<string,string[]>>(
                Resources.Load<TextAsset>("Localization/outfits").text);
        int language = (int)Config.Instance.Language;
        if (variant == "90") return names["casual"][language];
        if (variant.Contains("_") && names.TryGetValue(variant, out var exact))
            return exact[language];
        if (entry != null)
        {
            if (names.TryGetValue(entry.DressId.ToString(), out var translated))
                return translated[language];
            if (entry.CharaId >= 9000) return names["signature"][language];
            if (!string.IsNullOrWhiteSpace(entry.DressName)) return entry.DressName;
        }
        if (variant == "00") return names["default"][language];
        return names["other"][language] + " " + variant;
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Use a stable key even when two English captions have the same Chinese translation.
public sealed class UiCaption : MonoBehaviour
{
    Component target;
    public bool IsBound => target != null;
    string key, rendered;
    object[] values;

    public void Set(Component label,string id,object[] args)
    {
        if (target != label || key != id) UiLocale.StyleCaption(label,id);
        target = label;
        key = id;
        values = args;
        rendered = null;
        Refresh();
    }

    public void Refresh()
    {
        if (!target) return;
        string current = target is TMP_Text tmp ? tmp.text : ((Text)target).text;
        if (rendered != null && current != rendered) return;
        rendered = key == null ? (string)values[0] : values.Length == 0
            ? UiLocale.Get(key) : string.Format(UiLocale.Get(key),values);
        if (target is TMP_Text text) text.text = rendered;
        else ((Text)target).text = rendered;
    }
}

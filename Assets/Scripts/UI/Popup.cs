using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Popup : MonoBehaviour
{
    [SerializeField] private TMP_Text Text;
    [SerializeField] private Button AcceptButton;
    [SerializeField] private Button RejectButton;
    [SerializeField] private RectTransform PopupBody;

    private System.Action _onAccept;
    private System.Action _onReject;

    public static Popup Create(string text, float width = -1, float height = -1, string acceptText = "Ok", System.Action onAccept = null, string rejectText = "", System.Action onReject = null)
    {
        var popup = Instantiate(Resources.Load<Popup>("Prefabs/FullScreenPopup"), UmaViewerUI.Instance.canvasScaler.transform);

        UiLocale.Set(popup.Text,text);

        if (!string.IsNullOrEmpty(acceptText))
        {
            popup._onAccept = onAccept;
            UiLocale.Set(popup.AcceptButton.GetComponentInChildren<TMP_Text>(), acceptText);
        }
        if (!string.IsNullOrEmpty(rejectText))
        {
            popup._onReject = onReject;
            UiLocale.Set(popup.RejectButton.GetComponentInChildren<TMP_Text>(), rejectText);
        }

        var sizeDelta = popup.PopupBody.sizeDelta;
        if (width != -1)
        {
            sizeDelta.x = width;
        }
        if(height != -1)
        {
            sizeDelta.y = height;
        }
        popup.PopupBody.sizeDelta = sizeDelta;

        return popup;
    }

    public void OnAcceptButtonClick()
    {
        _onAccept?.Invoke();
        Destroy(this.gameObject);
    }

    public void OnRejectButtonClick()
    {
        _onReject?.Invoke();
        Destroy(this.gameObject);
    }
}

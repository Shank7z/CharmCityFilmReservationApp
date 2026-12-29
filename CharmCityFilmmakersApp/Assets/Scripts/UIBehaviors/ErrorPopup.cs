using TMPro;
using UnityEngine;
using System.Collections;
using UnityEngine.UI;

public class ErrorPopup : MonoBehaviour
{
    public RectTransform rTransform;

    public CanvasGroup cg;
    public TextMeshProUGUI messageText;
    public TextMeshProUGUI button1Text;

    public RectTransform button1;
    public RectTransform button2;

    public float fadeSpeed = 3;

    private void Awake()
    {
        bool delete = name.StartsWith("DeleteResPopup");
        var background = transform.Find("Image")?.GetComponent<Image>();
        var scrim = transform.Find("Blocker")?.GetComponent<Image>();
        if (background == null || messageText == null) return;
        CcfDialogStyle.FitToCanvas((RectTransform)transform);
        CcfDialogStyle.Apply((RectTransform)transform, background, scrim, messageText,
            delete && button2 != null ? button2 : button1, delete ? button1 : button2,
            delete ? "Delete reservation?" : "Check reservation");
    }

    private CcfPopupTransition Transition()
    {
        return CcfPopupTransition.For(gameObject, transform.Find("Blocker")?.GetComponent<Image>());
    }

    public void Setup(Vector2 location, string message, string b1text)
    {
        rTransform.anchoredPosition = location;
        button1Text.text = b1text;
        messageText.text = message;
        Transition().Show();
    }
    public void ClosePopup()
    {
        Transition().Hide(() => Destroy(gameObject));
    }
}

// Shared layout for confirmation, validation and availability dialogs.
public static class CcfDialogStyle
{
    public static void FitToCanvas(RectTransform root)
    {
        var canvas = root.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        var canvasRect = (RectTransform)canvas.transform;
        Rect safe = CcfSafeAreaLayout.NormalizedSafeArea(Screen.safeArea, new Vector2Int(Screen.width, Screen.height));
        Vector2 available = Vector2.Scale(canvasRect.rect.size, safe.size) - Vector2.one * 48;
        root.anchorMin = root.anchorMax = safe.center;
        root.pivot = new Vector2(.5f, .5f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = new Vector2(Mathf.Clamp(available.x, 1, 900), Mathf.Clamp(available.y, 1, 480));
    }

    public static void Apply(RectTransform root, Image background, Image scrim, TMP_Text message,
        RectTransform primary, RectTransform secondary, string title)
    {
        if (background != null)
        {
            if (background.sprite == null && primary != null)
                background.sprite = primary.GetComponent<Image>()?.sprite;
            if (background.sprite != null) background.type = Image.Type.Sliced;
            background.color = CcfUiStyle.Surface;
            background.pixelsPerUnitMultiplier = 2;
            if (background.rectTransform != root) Stretch(background.rectTransform, Vector2.zero, Vector2.zero);
            var outline = background.GetComponent<Outline>();
            if (outline == null) outline = background.gameObject.AddComponent<Outline>();
            outline.effectColor = CcfUiStyle.DialogOutline;
            outline.effectDistance = new Vector2(6, -6);
        }
        if (scrim != null)
        {
            scrim.sprite = null; scrim.type = Image.Type.Simple;
            scrim.color = CcfUiStyle.DialogScrim; scrim.raycastTarget = true;
        }
        if (message != null)
        {
            Stretch(message.rectTransform, new Vector2(32, 140), new Vector2(-32, -100));
            message.fontSize = 36; message.enableAutoSizing = false;
            message.color = CcfUiStyle.Text; message.alignment = TextAlignmentOptions.TopLeft;
            message.raycastTarget = false;
        }
        foreach (var button in new[] { primary, secondary })
        {
            if (button == null || button.parent == root || !(button.parent is RectTransform container)) continue;
            Stretch(container, Vector2.zero, Vector2.zero);
            foreach (var layout in container.GetComponents<LayoutGroup>()) layout.enabled = false;
        }
        var heading = root.Find("DialogHeading")?.GetComponent<TextMeshProUGUI>();
        if (heading == null)
        {
            var go = new GameObject("DialogHeading", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(root, false); heading = go.GetComponent<TextMeshProUGUI>();
        }
        heading.font = message != null ? message.font : heading.font;
        heading.text = title; heading.fontSize = 44; heading.fontStyle = FontStyles.Bold;
        heading.color = CcfUiStyle.Text; heading.alignment = TextAlignmentOptions.MidlineLeft; heading.raycastTarget = false;
        var hr = heading.rectTransform;
        hr.anchorMin = new Vector2(0, 1); hr.anchorMax = Vector2.one;
        hr.offsetMin = new Vector2(32, -88); hr.offsetMax = new Vector2(-32, -20);
        StyleButton(primary, true, secondary != null);
        StyleButton(secondary, false, true);
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.localScale = Vector3.one; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = min; rect.offsetMax = max;
    }

    private static void StyleButton(RectTransform rect, bool primary, bool hasSecondary)
    {
        if (rect == null) return;
        rect.localScale = Vector3.one;
        rect.anchorMin = rect.anchorMax = primary ? new Vector2(1, 0) : Vector2.zero;
        rect.pivot = primary ? new Vector2(1, 0) : Vector2.zero;
        rect.sizeDelta = new Vector2(hasSecondary ? 370 : 300, 96);
        rect.anchoredPosition = new Vector2(primary ? -32 : 32, 24);
        var image = rect.GetComponent<Image>();
        if (image != null) { image.color = primary ? CcfUiStyle.Primary : CcfUiStyle.Raised; image.pixelsPerUnitMultiplier = 2; }
        var label = rect.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            Stretch(label.rectTransform, Vector2.zero, Vector2.zero);
            label.fontSize = 36; label.color = CcfUiStyle.Text; label.alignment = TextAlignmentOptions.Center;
        }
        var button = rect.GetComponent<Button>();
        if (button != null)
        {
            var colors = button.colors; colors.normalColor = colors.highlightedColor = colors.selectedColor = Color.white;
            colors.pressedColor = new Color(.8f, .8f, .8f, 1); button.colors = colors;
        }
    }

    public static void PrepareConflict(Transform overlay, Transform popupRoot)
    {
        if (overlay == null || popupRoot == null) return;
        overlay.SetParent(popupRoot, false);
        var overlayRect = (RectTransform)overlay;
        Stretch(overlayRect, Vector2.zero, Vector2.zero);
        overlay.SetAsLastSibling();
        foreach (var group in overlay.GetComponents<LayoutGroup>()) group.enabled = false;
        var panel = overlay.Find("ErrorPanel") as RectTransform;
        if (panel == null) return;
        panel.localScale = Vector3.one;
        panel.localRotation = Quaternion.identity;
        panel.pivot = new Vector2(.5f, .5f);
        panel.anchorMin = new Vector2(.08f, .5f);
        panel.anchorMax = new Vector2(.92f, .5f);
        panel.anchoredPosition = Vector2.zero;
        panel.sizeDelta = new Vector2(0, 480);
        var layout = panel.GetComponent<HorizontalLayoutGroup>();
        if (layout != null) layout.enabled = false;
        Apply(panel, panel.GetComponent<Image>(), overlay.GetComponent<Image>(),
            panel.Find("ErrorPopup")?.GetComponent<TMP_Text>(), panel.Find("Accept") as RectTransform,
            panel.Find("RequestOverride") as RectTransform, "Time unavailable");
    }
}




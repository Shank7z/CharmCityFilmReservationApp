using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Month and year navigation for the calendar header.
public sealed class CalendarMonthPicker : MonoBehaviour
{
    private TMP_FontAsset font;
    private RectTransform panel;
    private TextMeshProUGUI yearLabel;
    private readonly Image[] monthButtons = new Image[12];
    private readonly TextMeshProUGUI[] monthLabels = new TextMeshProUGUI[12];
    private DateTime selected;
    private int year;
    private bool selectingYear;
    private int firstYear;
    private static Sprite rounded;

    public static void Open(SingleMonthPage page)
    {
        var canvas = page.GetComponentInParent<Canvas>();
        if (canvas == null || page.monthStart.Year < 2 || page.monthStart.Year > 9998) return;
        var root = new GameObject("Calendar month selector", typeof(RectTransform));
        var rect = (RectTransform)root.transform;
        rect.SetParent(canvas.rootCanvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        root.AddComponent<CalendarMonthPicker>().Initialize(page);
    }

    private void Initialize(SingleMonthPage page)
    {
        font = page.monthText.font;
        selected = page.monthStart;
        year = selected.Year;

        var shade = CreateRect(transform, "Backdrop");
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        shade.offsetMin = shade.offsetMax = Vector2.zero;
        var scrim = shade.gameObject.AddComponent<Image>();
        scrim.color = CcfUiStyle.DialogScrim;
        var dismiss = shade.gameObject.AddComponent<Button>();
        dismiss.transition = Selectable.Transition.None;
        dismiss.onClick.AddListener(Close);

        panel = CreateRect(transform, "Month panel");
        panel.pivot = new Vector2(.5f, .5f);
        panel.sizeDelta = new Vector2(900, 700);
        var surface = Surface(panel, CcfUiStyle.Surface);
        var outline = surface.gameObject.AddComponent<Outline>();
        outline.effectColor = CcfUiStyle.DialogOutline;
        outline.effectDistance = new Vector2(5, -5);

        Label(panel, "Choose month", 36, 20, 620, 76, 44, TextAlignmentOptions.MidlineLeft);
        ButtonAt("×", 798, 20, 70, 76, Close);
        ButtonAt("‹", 36, 112, 110, 86, () => ChangeYear(-1));
        var yearButton = ButtonAt("", 150, 112, 600, 86, ToggleYearSelection);
        MobileReservationPicker.AddChevron((RectTransform)yearButton.transform);
        yearLabel = yearButton.GetComponentInChildren<TextMeshProUGUI>();
        yearLabel.fontSize = 40;
        ButtonAt("›", 754, 112, 110, 86, () => ChangeYear(1));

        for (int i = 0; i < 12; i++)
        {
            int month = i + 1;
            var button = ButtonAt(new DateTime(2000, month, 1).ToString("MMM"),
                36 + i % 3 * 280, 214 + i / 3 * 100, 268, 88,
                () => ChooseCell(month));
            monthButtons[i] = button.GetComponent<Image>();
            monthLabels[i] = button.GetComponentInChildren<TextMeshProUGUI>();
        }
        ButtonAt("Today", 36, 624, 828, 60, () => Select(DateTime.Today.Year, DateTime.Today.Month));
        RefreshYear();
        Fit();
    }

    private void ChangeYear(int delta)
    {
        if (selectingYear)
        {
            firstYear = Mathf.Clamp(firstYear + delta * 12, 2, 9987);
            RefreshYear();
            return;
        }
        year = Mathf.Clamp(year + delta, 2, 9998);
        RefreshYear();
    }

    private void ToggleYearSelection()
    {
        selectingYear = !selectingYear;
        firstYear = Mathf.Clamp(year - year % 12, 2, 9987);
        RefreshYear();
    }

    private void ChooseCell(int index)
    {
        if (!selectingYear)
        {
            Select(year, index);
            return;
        }
        year = firstYear + index - 1;
        selectingYear = false;
        RefreshYear();
    }

    private void RefreshYear()
    {
        yearLabel.text = selectingYear ? $"{firstYear}–{firstYear + 11}" : year.ToString();
        for (int i = 0; i < monthButtons.Length; i++)
        {
            monthLabels[i].text = selectingYear ? (firstYear + i).ToString() :
                new DateTime(2000, i + 1, 1).ToString("MMM");
            bool active = selectingYear ? firstYear + i == year :
                year == selected.Year && i + 1 == selected.Month;
            monthButtons[i].color = active
                ? CcfUiStyle.Primary : CcfUiStyle.Raised;
        }
    }

    private async void Select(int targetYear, int month)
    {
        var manager = CalendarManager.Instance;
        Close();
        if (manager == null) return;
        try { await manager.JumpToMonth(new DateTime(targetYear, month, 1)); }
        catch (Exception exception) { Debug.LogException(exception); }
    }

    private void Close()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void LateUpdate() => Fit();

    private void Fit()
    {
        if (panel == null) return;
        var root = (RectTransform)transform;
        Rect safe = CcfSafeAreaLayout.NormalizedSafeArea(Screen.safeArea,
            new Vector2Int(Screen.width, Screen.height));
        panel.anchorMin = panel.anchorMax = safe.center;
        panel.anchoredPosition = Vector2.zero;
        Vector2 available = Vector2.Scale(root.rect.size, safe.size) - Vector2.one * 48;
        float scale = Mathf.Clamp(Mathf.Min(available.x / 900, available.y / 700), .01f, 1);
        panel.localScale = new Vector3(scale, scale, 1);
    }

    private Button ButtonAt(string text, float x, float y, float width, float height,
        UnityEngine.Events.UnityAction action)
    {
        var rect = Place(panel, x, y, width, height);
        var image = Surface(rect, CcfUiStyle.Raised);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = colors.highlightedColor = colors.selectedColor = Color.white;
        colors.pressedColor = new Color(.8f, .8f, .8f, 1);
        button.colors = colors;
        button.onClick.AddListener(action);
        Label(rect, text, 0, 0, width, height, 34, TextAlignmentOptions.Center);
        return button;
    }

    private TextMeshProUGUI Label(Transform parent, string text, float x, float y,
        float width, float height, float size, TextAlignmentOptions alignment)
    {
        var rect = Place(parent, x, y, width, height);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = CcfUiStyle.Text;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    private static RectTransform CreateRect(Transform parent, string name)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static RectTransform Place(Transform parent, float x, float y, float width, float height)
    {
        var rect = CreateRect(parent, "Element");
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static Image Surface(RectTransform rect, Color color)
    {
        if (rounded == null)
        {
            const int size = 64;
            const float radius = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.hideFlags = HideFlags.HideAndDontSave;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - (x + .5f), (x + .5f) - (size - radius), 0);
                float dy = Mathf.Max(radius - (y + .5f), (y + .5f) - (size - radius), 0);
                byte alpha = (byte)(255 * Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + .5f));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            rounded = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
                100, 0, SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
            rounded.hideFlags = HideFlags.HideAndDontSave;
        }
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        if (rounded != null)
        {
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2;
        }
        return image;
    }
}

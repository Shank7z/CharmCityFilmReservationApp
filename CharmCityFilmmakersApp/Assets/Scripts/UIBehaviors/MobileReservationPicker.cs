using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A single, immediate-response picker for reservation dates, times and recurrence.
public class MobileReservationPicker : MonoBehaviour
{
    private const float Width = 920;
    private DropdownMenu menu;
    private ReservationPickerKind kind;
    private RectTransform panel, body;
    private Button monthHeading;
    private readonly Button[] dateCells = new Button[42];
    private readonly TextMeshProUGUI[] weekdays = new TextMeshProUGUI[7];
    private Vector2 lastAvailable = new Vector2(-1, -1);
    private TMP_FontAsset font;
    private Sprite sprite;
    private DateTime month, selectedDate;
    private bool monthSelection;
    private int hour, minute, period;
    private Button hourButton, minuteButton, amButton, pmButton;
    private Button minusButton, plusButton;
    private TextMeshProUGUI dialHint;
    private RectTransform dial, hand, indicator;
    private TextMeshProUGUI indicatorLabel;
    private readonly TextMeshProUGUI[] dialLabels = new TextMeshProUGUI[12];
    private bool minuteMode, dialTracking, dialDragged;
    private static Sprite circleSprite;
    private float panelHeight;
    private CcfPopupTransition transition;
    private bool closing;

    public static MobileReservationPicker Open(DropdownMenu menu, ReservationPickerKind kind)
    {
        var popup = menu.GetComponentInParent<ReservationPopup>();
        if (popup == null) return null;
        var root = new GameObject("Reservation picker", typeof(RectTransform));
        var rect = (RectTransform)root.transform;
        rect.SetParent(popup.transform, false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var picker = root.AddComponent<MobileReservationPicker>();
        picker.Initialize(menu, kind, popup);
        return picker;
    }

    private void Initialize(DropdownMenu source, ReservationPickerKind pickerKind, ReservationPopup popup)
    {
        menu = source; kind = pickerKind;
        font = source.displayText.font;
        sprite = (source.openDropdownButton.targetGraphic as Image)?.sprite;
        panelHeight = kind == ReservationPickerKind.Date ? 1060 : kind == ReservationPickerKind.Time ? 1320 : 540;

        var scrim = Place(transform, 0, 0, 0, 0);
        scrim.anchorMin = Vector2.zero; scrim.anchorMax = Vector2.one;
        scrim.offsetMin = scrim.offsetMax = Vector2.zero;
        var shade = scrim.gameObject.AddComponent<Image>();
        shade.color = CcfUiStyle.DialogScrim;
        var dismiss = scrim.gameObject.AddComponent<Button>();
        dismiss.transition = Selectable.Transition.None;
        dismiss.onClick.AddListener(Close);

        panel = CenterPanel(transform, Width, panelHeight);
        var surface = AddImage(panel, CcfUiStyle.Surface);
        var outline = surface.gameObject.AddComponent<Outline>();
        outline.effectColor = CcfUiStyle.DialogOutline; outline.effectDistance = new Vector2(5, -5);
        string context = source == popup.startDate || source == popup.startTime ? "Start" : "End";
        string title = kind == ReservationPickerKind.Date ? context + " date" :
            kind == ReservationPickerKind.Time ? context + " time" : "Repeat reservation";
        Label(panel, title, 40, 24, 690, 74, 44, CcfUiStyle.Text, TextAlignmentOptions.MidlineLeft);
        ButtonAt(panel, "×", 804, 20, 80, 80, Close);

        if (kind == ReservationPickerKind.Date)
        {
            selectedDate = menu.GetDate();
            month = new DateTime(selectedDate.Year, selectedDate.Month, 1);
            BuildDate();
        }
        else if (kind == ReservationPickerKind.Time)
        {
            var time = menu.GetTime();
            hour = time.Hour % 12 == 0 ? 12 : time.Hour % 12;
            minute = time.Minute; period = time.Hour < 12 ? 0 : 1;
            BuildTime();
        }
        else BuildRepeat();
        Fit();
        transition = CcfPopupTransition.For(gameObject, shade);
        transition.Show();
    }

    private void LateUpdate() => Fit();

    private void Fit()
    {
        if (panel == null) return;
        var available = ((RectTransform)transform).rect.size - Vector2.one * 32;
        if (available == lastAvailable) return;
        lastAvailable = available;
        float scale = Mathf.Clamp(Mathf.Min(available.x / Width, available.y / panelHeight), .1f, 1f);
        panel.localScale = new Vector3(scale, scale, 1);
    }

    public void Close()
    {
        if (this == null || closing) return;
        closing = true;
        if (!gameObject.activeInHierarchy)
        {
            if (menu != null) menu.PickerClosed(this);
            Destroy(gameObject);
            return;
        }
        transition.Hide(() =>
        {
            if (menu != null) menu.PickerClosed(this);
            Destroy(gameObject);
        });
    }

    private void OnDisable()
    {
        if (menu != null) menu.PickerClosed(this);
        if (Application.isPlaying) Destroy(gameObject);
    }

    private void BuildDate()
    {
        if (body == null)
        {
            body = Place(panel, 0, 110, Width, panelHeight - 110);
            ButtonAt(body, "‹", 40, 0, 90, 80, () => StepDate(-1));
            ButtonAt(body, "›", 790, 0, 90, 80, () => StepDate(1));
            monthHeading = ButtonAt(body, "", 140, 0, 640, 80,
                () => { monthSelection = !monthSelection; BuildDate(); });
            AddChevron((RectTransform)monthHeading.transform);
            string[] names = { "Su", "Mo", "Tu", "We", "Th", "Fr", "Sa" };
            for (int i = 0; i < 7; i++)
                weekdays[i] = Label(body, names[i], 40 + i * 120, 92, 112, 60, 28, CcfUiStyle.Muted);
            for (int i = 0; i < dateCells.Length; i++)
                dateCells[i] = ButtonAt(body, "", 0, 0, 112, 108, () => { });
        }
        var heading = monthHeading.GetComponentInChildren<TextMeshProUGUI>();
        heading.text = monthSelection ? month.Year.ToString() : month.ToString("MMMM yyyy");
        foreach (var label in weekdays) label.gameObject.SetActive(!monthSelection);
        int offset = (int)month.DayOfWeek;
        int days = DateTime.DaysInMonth(month.Year, month.Month);
        for (int i = 0; i < dateCells.Length; i++)
        {
            var button = dateCells[i];
            int day = i - offset + 1;
            bool visible = monthSelection ? i < 12 : day >= 1 && day <= days;
            button.gameObject.SetActive(visible);
            if (!visible) continue;
            var rect = (RectTransform)button.transform;
            int value = monthSelection ? i + 1 : day;
            rect.anchoredPosition = monthSelection
                ? new Vector2(40 + i % 3 * 282, -105 - i / 3 * 120)
                : new Vector2(40 + i % 7 * 120, -155 - i / 7 * 118);
            rect.sizeDelta = monthSelection ? new Vector2(266, 104) : new Vector2(112, 108);
            button.GetComponentInChildren<TextMeshProUGUI>().text = monthSelection
                ? new DateTime(2000, value, 1).ToString("MMM") : value.ToString();
            bool selected = monthSelection ? value == month.Month : value == selectedDate.Day &&
                month.Month == selectedDate.Month && month.Year == selectedDate.Year;
            button.GetComponent<Image>().color = selected ? CcfUiStyle.Primary : CcfUiStyle.Raised;
            button.onClick.RemoveAllListeners();
            if (monthSelection)
                button.onClick.AddListener(() => { month = new DateTime(month.Year, value, 1); monthSelection = false; BuildDate(); });
            else
            {
                var date = new DateTime(month.Year, month.Month, value);
                button.onClick.AddListener(() => { menu.SetPickerDate(date); Close(); });
            }
        }
    }

    private void StepDate(int delta)
    {
        if (monthSelection) ChangeYear(delta);
        else ChangeMonth(delta);
    }

    private void ChangeMonth(int delta)
    {
        if ((delta < 0 && month.Year == 1 && month.Month == 1) ||
            (delta > 0 && month.Year == 9999 && month.Month == 12)) return;
        month = month.AddMonths(delta); BuildDate();
    }

    private void ChangeYear(int delta)
    {
        if (month.Year + delta < 1 || month.Year + delta > 9999) return;
        month = new DateTime(month.Year + delta, month.Month, 1); BuildDate();
    }

    private void BuildTime()
    {
        hourButton = ButtonAt(panel, hour.ToString(), 40, 115, 150, 110, () => SetDialMode(false));
        Label(panel, ":", 190, 115, 40, 110, 48, CcfUiStyle.Text);
        minuteButton = ButtonAt(panel, minute.ToString("00"), 230, 115, 150, 110, () => SetDialMode(true));
        hourButton.GetComponentInChildren<TextMeshProUGUI>().fontSize = 54;
        minuteButton.GetComponentInChildren<TextMeshProUGUI>().fontSize = 54;
        amButton = ButtonAt(panel, "AM", 520, 125, 165, 90, () => { period = 0; RefreshDial(); });
        pmButton = ButtonAt(panel, "PM", 705, 125, 165, 90, () => { period = 1; RefreshDial(); });

        dial = Place(panel, 60, 250, 800, 800);
        dial.pivot = new Vector2(.5f, .5f);
        dial.anchoredPosition = new Vector2(460, -650);
        var rim = dial.gameObject.AddComponent<Image>();
        rim.sprite = Circle(); rim.color = CcfUiStyle.Border;
        var face = CenterPanel(dial, 784, 784);
        var faceImage = face.gameObject.AddComponent<Image>();
        faceImage.sprite = Circle(); faceImage.color = CcfUiStyle.Raised; faceImage.raycastTarget = false;

        hand = CenterPanel(dial, 5, 310);
        hand.anchorMin = hand.anchorMax = new Vector2(.5f, .5f);
        hand.pivot = new Vector2(.5f, 0); hand.anchoredPosition = Vector2.zero;
        var line = hand.gameObject.AddComponent<Image>(); line.color = CcfUiStyle.Accent; line.raycastTarget = false;
        indicator = CenterPanel(dial, 100, 100);
        var selected = indicator.gameObject.AddComponent<Image>();
        selected.sprite = Circle(); selected.color = CcfUiStyle.Accent; selected.raycastTarget = false;
        for (int i = 0; i < 12; i++)
            dialLabels[i] = Label(dial, "", 0, 0, 90, 90, 42, CcfUiStyle.Text);
        indicatorLabel = Label(indicator, "", 0, 0, 100, 100, 42, CcfUiStyle.Background);
        indicatorLabel.rectTransform.anchorMin = Vector2.zero;
        indicatorLabel.rectTransform.anchorMax = Vector2.one;
        indicatorLabel.rectTransform.offsetMin = indicatorLabel.rectTransform.offsetMax = Vector2.zero;
        indicatorLabel.alignment = TextAlignmentOptions.Center;
        indicator.SetAsLastSibling();
        var center = CenterPanel(dial, 20, 20);
        var dot = center.gameObject.AddComponent<Image>(); dot.sprite = Circle(); dot.color = CcfUiStyle.Accent; dot.raycastTarget = false;

        var events = dial.gameObject.AddComponent<EventTrigger>();
        AddDialEvent(events, EventTriggerType.PointerDown, data =>
        {
            dialDragged = false;
            dialTracking = SetDialPosition(data, true);
        });
        AddDialEvent(events, EventTriggerType.Drag, data =>
        {
            if (dialTracking) { dialDragged = true; SetDialPosition(data, false); }
        });
        AddDialEvent(events, EventTriggerType.PointerUp, data =>
        {
            if (!dialTracking) return;
            if (dialDragged) SetDialPosition(data, false);
            dialTracking = false;
            if (!minuteMode) SetDialMode(true);
        });

        dialHint = Label(panel, "", 155, 1055, 610, 95, 30, CcfUiStyle.Muted);
        minusButton = ButtonAt(panel, "−", 40, 1060, 100, 90, () => AdjustMinute(-1));
        plusButton = ButtonAt(panel, "+", 780, 1060, 100, 90, () => AdjustMinute(1));
        ButtonAt(panel, "Done", 40, 1190, 840, 100, () =>
        {
            menu.SetPickerTime(hour % 12 + period * 12, minute); Close();
        }, true);
        RefreshDial();
    }

    private static void AddDialEvent(EventTrigger trigger, EventTriggerType type, Action<PointerEventData> callback)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(data => callback((PointerEventData)data));
        trigger.triggers.Add(entry);
    }

    private bool SetDialPosition(PointerEventData data, bool requireRing)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(dial, data.position, data.pressEventCamera, out var point)) return false;
        float distance = point.magnitude;
        if (distance < 80 || (requireRing && distance > 420)) return false;
        float angle = Mathf.Repeat(Mathf.Atan2(point.x, point.y) * Mathf.Rad2Deg, 360);
        if (minuteMode)
        {
            float tick = Mathf.Round(angle / 30) * 30;
            if (requireRing && Mathf.Abs(Mathf.DeltaAngle(angle, tick)) <= 7) angle = tick;
            minute = Mathf.RoundToInt(angle / 6) % 60;
        }
        else { hour = Mathf.RoundToInt(angle / 30) % 12; if (hour == 0) hour = 12; }
        RefreshDial();
        return true;
    }

    private void SetDialMode(bool minutes)
    {
        minuteMode = minutes;
        RefreshDial();
    }

    private void AdjustMinute(int delta)
    {
        minute = (minute + delta + 60) % 60;
        RefreshDial();
    }

    private void RefreshDial()
    {
        hourButton.GetComponentInChildren<TextMeshProUGUI>().text = hour.ToString();
        minuteButton.GetComponentInChildren<TextMeshProUGUI>().text = minute.ToString("00");
        hourButton.GetComponent<Image>().color = minuteMode ? CcfUiStyle.Raised : CcfUiStyle.Primary;
        minuteButton.GetComponent<Image>().color = minuteMode ? CcfUiStyle.Primary : CcfUiStyle.Raised;
        amButton.GetComponent<Image>().color = period == 0 ? CcfUiStyle.Primary : CcfUiStyle.Raised;
        pmButton.GetComponent<Image>().color = period == 1 ? CcfUiStyle.Primary : CcfUiStyle.Raised;
        minusButton.gameObject.SetActive(minuteMode); plusButton.gameObject.SetActive(minuteMode);
        dialHint.text = minuteMode ? "Tap or drag to set minutes" : "Tap or drag to set the hour";
        float angle = minuteMode ? minute * 6f : (hour % 12) * 30f;
        float radians = angle * Mathf.Deg2Rad;
        indicator.anchoredPosition = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * 310;
        indicatorLabel.text = minuteMode ? minute.ToString("00") : hour.ToString();
        hand.localRotation = Quaternion.Euler(0, 0, -angle);
        for (int i = 0; i < 12; i++)
        {
            int value = minuteMode ? i * 5 : i == 0 ? 12 : i;
            float a = i * 30 * Mathf.Deg2Rad;
            var label = dialLabels[i];
            var rect = label.rectTransform;
            rect.anchoredPosition = new Vector2(400 + Mathf.Sin(a) * 310 - 45, -400 + Mathf.Cos(a) * 310 + 45);
            label.text = minuteMode ? value.ToString("00") : value.ToString();
            label.gameObject.SetActive(value != (minuteMode ? minute : hour));
            label.color = CcfUiStyle.Text;
        }
    }

    private static Sprite Circle()
    {
        if (circleSprite != null) return circleSprite;
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = x + .5f - size / 2f, dy = y + .5f - size / 2f;
            byte alpha = (byte)(255 * Mathf.Clamp01(size / 2f - Mathf.Sqrt(dx * dx + dy * dy)));
            pixels[y * size + x] = new Color32(255, 255, 255, alpha);
        }
        texture.SetPixels32(pixels); texture.Apply(false, true);
        circleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
        circleSprite.hideFlags = HideFlags.HideAndDontSave;
        return circleSprite;
    }

    private void BuildRepeat()
    {
        string[] options = { "Does not repeat", "Repeats weekly", "Repeats monthly" };
        for (int i = 0; i < options.Length; i++)
        {
            string value = options[i];
            ButtonAt(panel, value, 40, 125 + i * 125, 840, 110,
                () => { menu.SetPickerRepeat(value); Close(); }, menu.GetString() == value);
        }
    }

    private RectTransform CenterPanel(Transform parent, float width, float height)
    {
        var go = new GameObject("Picker panel", typeof(RectTransform));
        var rect = (RectTransform)go.transform; rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(width, height); rect.anchoredPosition = Vector2.zero;
        return rect;
    }

    public static void AddChevron(RectTransform parent)
    {
        for (int i = 0; i < 2; i++)
        {
            var go = new GameObject("Chevron", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, .5f);
            rect.sizeDelta = new Vector2(18, 4);
            rect.anchoredPosition = new Vector2(i == 0 ? -24 : -10, 0);
            rect.localRotation = Quaternion.Euler(0, 0, i == 0 ? -45 : 45);
            var image = go.GetComponent<Image>(); image.color = CcfUiStyle.Muted; image.raycastTarget = false;
        }
    }

    private RectTransform Place(Transform parent, float x, float y, float width, float height)
    {
        var go = new GameObject("Picker element", typeof(RectTransform));
        var rect = (RectTransform)go.transform; rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private Image AddImage(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>(); image.color = color;
        if (sprite != null) { image.sprite = sprite; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 2; }
        return image;
    }

    private Button ButtonAt(Transform parent, string text, float x, float y, float w, float h,
        UnityEngine.Events.UnityAction action, bool selected = false)
    {
        var rect = Place(parent, x, y, w, h);
        var image = AddImage(rect, selected ? CcfUiStyle.Primary : CcfUiStyle.Raised);
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white; colors.pressedColor = new Color(.8f, .8f, .8f, 1); button.colors = colors;
        button.onClick.AddListener(action);
        Label(rect, text, 0, 0, w, h, 34, CcfUiStyle.Text);
        return button;
    }

    private TextMeshProUGUI Label(Transform parent, string text, float x, float y, float w, float h,
        float size, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var rect = Place(parent, x, y, w, h);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font; label.text = text; label.fontSize = size; label.color = color;
        label.alignment = alignment; label.raycastTarget = false;
        return label;
    }
}

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class DaySchedulePopup : MonoBehaviour
{
    private const float HourHeight = 130, Gutter = 86;
    private const float TimelineHeight = HourHeight * 24;
    private RectTransform panel, body, viewport, content, headers, hours;
    private TextMeshProUGUI dateLabel;
    private GameObject state;
    private ScrollRect scroll;
    private DateTime date;
    private List<Reservations> reservations = new List<Reservations>();
    private TMP_FontAsset font;
    private Sprite sprite;
    private int loadVersion;
    private bool ready;
    private Button studioButton;
    private GameObject details;

    public static void Open(DateTime day)
    {
        var manager = CalendarManager.Instance;
        var canvas = manager != null && manager.pages.Count > 0
            ? manager.pages[0].GetComponentInParent<Canvas>() : null;
        if (canvas == null) return;
        var root = new GameObject("Day schedule", typeof(RectTransform));
        var rect = (RectTransform)root.transform;
        rect.SetParent(canvas.rootCanvas.transform, false);
        Stretch(rect, Vector2.zero, Vector2.zero);
        root.AddComponent<DaySchedulePopup>().Initialize(day);
    }

    private void Initialize(DateTime day)
    {
        var manager = CalendarManager.Instance;
        font = manager.pages[0].monthText.font;
        var source = manager.reservationPopup.startDate.openDropdownButton.targetGraphic as Image;
        sprite = source != null ? source.sprite : null;
        var shade = Create(transform, "Backdrop");
        Stretch(shade, Vector2.zero, Vector2.zero);
        shade.gameObject.AddComponent<Image>().color = CcfUiStyle.DialogScrim;

        panel = Create(transform, "Schedule panel");
        FitSafeArea();
        Surface(panel, CcfUiStyle.Surface);
        var outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = CcfUiStyle.DialogOutline;
        outline.effectDistance = new Vector2(4, -4);

        var title = Top(panel, "Title", 18, 12, 0, 66);
        title.anchorMax = new Vector2(1, 1);
        title.offsetMax = new Vector2(-100, -12);
        Label(title, "Day schedule", 40, CcfUiStyle.Text, TextAlignmentOptions.MidlineLeft, true);
        var close = Create(panel, "Close");
        close.anchorMin = close.anchorMax = new Vector2(1, 1);
        close.pivot = new Vector2(1, 1);
        close.anchoredPosition = new Vector2(-16, -12);
        close.sizeDelta = new Vector2(74, 66);
        Button(close, "×", Close, CcfUiStyle.Raised, 36);

        var controls = Top(panel, "Date controls", 16, 86, 16, 76);
        var prev = Fraction(controls, "Previous day", 0, .13f);
        Button(prev, "‹", () => Navigate(-1), CcfUiStyle.Raised, 42);
        var dateRect = Fraction(controls, "Date", .14f, .67f);
        dateLabel = Label(dateRect, "", 34, CcfUiStyle.Text, TextAlignmentOptions.Center, true);
        Button(Fraction(controls, "Next day", .68f, .81f), "›", () => Navigate(1), CcfUiStyle.Raised, 42);
        Button(Fraction(controls, "Today", .82f, 1), "Today", () => Load(DateTime.Today), CcfUiStyle.Raised, 28);

        var actions = Top(panel, "Actions", 16, 174, 16, 72);
        Label(Fraction(actions, "Hint", 0, .62f), "Tap free time to book", 25, CcfUiStyle.Muted,
            TextAlignmentOptions.MidlineLeft);
        studioButton = Button(Fraction(actions, "Studio booking", .63f, 1), "Book studio", BookStudio, CcfUiStyle.Primary, 28);

        var headerViewport = Top(panel, "Room headers", Gutter + 16, 258, 16, 80);
        headerViewport.gameObject.AddComponent<RectMask2D>();
        headers = Create(headerViewport, "Room headers content");
        TopStretch(headers, 80);
        var corner = At(panel, 12, 258, Gutter, 80);
        Label(corner, "Time", 28, CcfUiStyle.Muted, TextAlignmentOptions.Center, true);

        body = Create(panel, "Timeline");
        body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one;
        body.offsetMin = new Vector2(16, 16); body.offsetMax = new Vector2(-16, -344);
        var gutter = Create(body, "Time gutter");
        gutter.anchorMin = Vector2.zero; gutter.anchorMax = new Vector2(0, 1);
        gutter.pivot = new Vector2(0, 1);
        gutter.sizeDelta = new Vector2(Gutter, 0); gutter.anchoredPosition = Vector2.zero;
        gutter.gameObject.AddComponent<RectMask2D>();
        hours = Create(gutter, "Hours");
        TopLeft(hours, Gutter, TimelineHeight);

        viewport = Create(body, "Scroll viewport");
        viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one;
        viewport.offsetMin = new Vector2(Gutter, 0); viewport.offsetMax = Vector2.zero;
        var hit = viewport.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0);
        viewport.gameObject.AddComponent<RectMask2D>();
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport; scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        content = Create(viewport, "Timeline content");
        TopStretch(content, TimelineHeight);
        scroll.content = content;
        scroll.onValueChanged.AddListener(_ => SyncScroll());
        BuildGrid();
        Load(day);
    }

    private void LateUpdate()
    {
        if (panel != null) FitSafeArea();
        if (scroll != null) SyncScroll();
    }

    private void FitSafeArea()
    {
        Rect safe = CcfSafeAreaLayout.NormalizedSafeArea(Screen.safeArea, new Vector2Int(Screen.width, Screen.height));
        panel.anchorMin = safe.min; panel.anchorMax = safe.max;
        panel.offsetMin = new Vector2(12, 12); panel.offsetMax = new Vector2(-12, -12);
    }

    private void BuildGrid()
    {
        for (int room = 1; room <= CcfUiStyle.RoomCount; room++)
        {
            var heading = RoomRect(headers, room, 0, 1, 2, 76);
            Surface(heading, CcfUiStyle.RoomSurface(room));
            var headingLabel = Label(heading, CcfUiStyle.RoomName(room), 28, CcfUiStyle.Room(room), TextAlignmentOptions.Center, true);
            headingLabel.enableAutoSizing = true;
            headingLabel.fontSizeMin = 17;
            headingLabel.fontSizeMax = 28;
            var column = RoomRect(content, room, 0, 1, 0, TimelineHeight);
            Surface(column, CcfUiStyle.Background);
            var line = At(column, 0, 0, 5, TimelineHeight);
            Surface(line, CcfUiStyle.Room(room)).raycastTarget = false;
        }
        for (int h = 0; h < 24; h++)
        {
            var label = At(hours, 0, h * HourHeight, Gutter - 8, 58);
            Label(label, DateTime.Today.AddHours(h).ToString("htt").ToLowerInvariant(), 30,
                CcfUiStyle.Muted, TextAlignmentOptions.MidlineRight);
        }
    }

    private void SyncScroll()
    {
        if (headers == null || content == null) return;
        headers.anchoredPosition = Vector2.zero;
        hours.anchoredPosition = new Vector2(0, content.anchoredPosition.y);
    }

    private void Navigate(int days)
    {
        if ((days < 0 && date.Year <= 2) || (days > 0 && date.Year >= 9998)) return;
        Load(date.AddDays(days));
    }

    private async void Load(DateTime day, bool silent = false)
    {
        float previousPosition = scroll.verticalNormalizedPosition;
        date = day.Date;
        dateLabel.text = date.ToString("ddd, MMM d, yyyy");
        ready = false;
        studioButton.interactable = false;
        int version = ++loadVersion;
        if (!silent) ShowState("Loading schedule…", false);
        try
        {
            var result = await SupabaseFunctionality.Instance.RetrieveReservations(date, date.AddDays(1));
            if (this == null || version != loadVersion) return;
            reservations = result ?? new List<Reservations>();
            RenderBookings();
            ready = true;
            studioButton.interactable = date >= DateTime.Today;
            ClearState();
            float hour = date == DateTime.Today ? Mathf.Max(0, DateTime.Now.Hour - 1) : 8;
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, hour * HourHeight);
            scroll.StopMovement();
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - hour * HourHeight /
                Mathf.Max(1, TimelineHeight - viewport.rect.height));
            if (silent) scroll.verticalNormalizedPosition = previousPosition;
            SyncScroll();
        }
        catch (Exception exception)
        {
            if (this == null || version != loadVersion) return;
            Debug.LogException(exception);
            if (silent)
            {
                ready = true;
                studioButton.interactable = date >= DateTime.Today;
                ErrorPopupManager.Instance?.CreatePopup("Couldn’t refresh the schedule. Check your connection and try again.", "OK");
            }
            else ShowState("Couldn’t load the schedule.", true);
        }
    }

    private void RenderBookings()
    {
        // Keep the grid and replace only the booking and availability layers.
        for (int i = content.childCount - 1; i >= CcfUiStyle.RoomCount; i--)
        {
            content.GetChild(i).gameObject.SetActive(false);
            Destroy(content.GetChild(i).gameObject);
        }
        for (int room = 1; room <= CcfUiStyle.RoomCount; room++)
        {
            var data = DayScheduleData.Build(date, room, reservations);
            foreach (var gap in data.Available)
            {
                DateTime start = gap.Start;
                if (date == DateTime.Today && start < DateTime.Now)
                {
                    var now = DateTime.Now;
                    var next = date.AddMinutes(Math.Ceiling(now.TimeOfDay.TotalMinutes / 30) * 30);
                    if (next > start) start = next;
                }
                if (date < DateTime.Today || start >= gap.End) continue;
                var available = new DayScheduleData.Gap(start, gap.End);
                var rect = TimeBlock(room, available.Start, available.End, 0, 1);
                var image = Surface(rect, Color.Lerp(CcfUiStyle.Background, CcfUiStyle.Room(room), .06f));
                image.raycastTarget = true;
                var slot = rect.gameObject.AddComponent<DayScheduleSlot>();
                slot.Configure(available, (s, e) => Book(room, s, e));
            }
            foreach (var booking in data.Bookings)
            {
                var rect = TimeBlock(room, booking.Start, booking.End, booking.Lane, booking.LaneCount);
                var reservation = booking.Reservation;
                var button = Button(rect, "", () => ShowDetails(room, reservation),
                    Color.Lerp(CcfUiStyle.Surface, CcfUiStyle.Room(room), .55f), 26);
                var label = button.GetComponentInChildren<TextMeshProUGUI>();
                label.text = (string.IsNullOrWhiteSpace(reservation.title) ? "Reservation" : reservation.title) +
                    "\n" + reservation.startTime.ToString("h:mm tt") + " – " + reservation.endTime.ToString("h:mm tt");
                label.color = CcfUiStyle.Text;
                label.enableAutoSizing = true; label.fontSizeMin = 15; label.fontSizeMax = 26;
                label.overflowMode = TextOverflowModes.Truncate;
                Surface(At(rect, 0, 0, 5, Mathf.Max(2, (float)(booking.End - booking.Start).TotalHours * HourHeight - 4)),
                    CcfUiStyle.Room(room)).raycastTarget = false;
            }
        }
        for (int h = 0; h < 24; h++)
        {
            var rule = WideAt(content, h * HourHeight, 2);
            Surface(rule, CcfUiStyle.Border).raycastTarget = false;
        }
        if (date == DateTime.Today)
        {
            var now = WideAt(content, (float)DateTime.Now.TimeOfDay.TotalHours * HourHeight, 4);
            Surface(now, CcfUiStyle.Accent).raycastTarget = false;
        }
    }

    private RectTransform TimeBlock(int room, DateTime start, DateTime end, int lane, int lanes)
    {
        float y = (float)(start - date).TotalHours * HourHeight;
        float height = (float)(end - start).TotalHours * HourHeight;
        return RoomRect(content, room, lane, lanes, y + 2, Mathf.Max(2, height - 4));
    }

    private void BookStudio()
    {
        if (!ready || date < DateTime.Today) return;
        DateTime start = date.AddHours(9);
        if (date == DateTime.Today && start <= DateTime.Now)
            start = date.AddMinutes(Math.Ceiling(DateTime.Now.TimeOfDay.TotalMinutes / 30) * 30);
        if (!DayScheduleData.TryStudioSlot(date, reservations, start, out var slot))
        {
            ErrorPopupManager.Instance.CreatePopup("No shared studio availability remains on this date.", "OK");
            return;
        }
        Book(0, slot.Start, slot.End);
    }

    private void Book(int room, DateTime start, DateTime end)
    {
        if (!ready) return;
        var day = new DayArgs { date = date, reservationList = reservations };
        CalendarManager.Instance.ShowReservationSlot(day, room, start, end, this);
    }

    public void Resume()
    {
        Load(date, true);
    }

    private void ShowDetails(int room, Reservations r)
    {
        if (details != null) Destroy(details);
        var overlay = Create(panel, "Reservation details");
        Stretch(overlay, Vector2.zero, Vector2.zero);
        details = overlay.gameObject;
        Surface(overlay, CcfUiStyle.DialogScrim);
        var card = Create(overlay, "Details card");
        card.anchorMin = new Vector2(.08f, .5f); card.anchorMax = new Vector2(.92f, .5f);
        card.sizeDelta = new Vector2(0, 310); card.anchoredPosition = Vector2.zero;
        Surface(card, CcfUiStyle.Raised);
        Label(Top(card, "Details", 24, 12, 24, 60), CcfUiStyle.RoomName(room), 34,
            CcfUiStyle.Room(room), TextAlignmentOptions.MidlineLeft, true);
        var text = Top(card, "Booking", 24, 78, 24, 136);
        Label(text, (r.title ?? "Reservation") + "\n" + r.startTime.ToString("MMM d, h:mm tt") +
            " – " + r.endTime.ToString("MMM d, h:mm tt") + "\n" + (r.status ?? "Unknown"),
            28, CcfUiStyle.Text, TextAlignmentOptions.TopLeft);
        var close = Create(card, "Done");
        close.anchorMin = new Vector2(.55f, 0); close.anchorMax = new Vector2(.95f, 0);
        close.pivot = new Vector2(.5f, 0); close.sizeDelta = new Vector2(0, 70); close.anchoredPosition = new Vector2(0, 12);
        Button(close, "Done", () => { Destroy(details); details = null; }, CcfUiStyle.Primary, 30);
    }

    private void ShowState(string message, bool retry)
    {
        ClearState();
        var rect = Create(body, "Schedule state");
        Stretch(rect, new Vector2(Gutter, 0), Vector2.zero);
        state = rect.gameObject;
        Surface(rect, CcfUiStyle.Surface);
        var label = Create(rect, "Message");
        label.anchorMin = new Vector2(.05f, .5f); label.anchorMax = new Vector2(.95f, .5f);
        label.sizeDelta = new Vector2(0, 90);
        Label(label, message, 32, CcfUiStyle.Text, TextAlignmentOptions.Center);
        if (retry)
        {
            var button = Create(rect, "Retry");
            button.anchorMin = new Vector2(.25f, .5f); button.anchorMax = new Vector2(.75f, .5f);
            button.sizeDelta = new Vector2(0, 72); button.anchoredPosition = new Vector2(0, -80);
            Button(button, "Retry", () => Load(date), CcfUiStyle.Primary, 30);
        }
    }

    private void ClearState()
    {
        if (state != null) { state.SetActive(false); Destroy(state); state = null; }
    }

    private void Close()
    {
        loadVersion++;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private Image Surface(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        if (sprite != null && rect == panel)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2;
        }
        return image;
    }

    private Button Button(RectTransform rect, string text, UnityEngine.Events.UnityAction action, Color color, float size)
    {
        var image = Surface(rect, color);
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 2;
        }
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = colors.highlightedColor = colors.selectedColor = Color.white;
        colors.pressedColor = new Color(.8f, .8f, .8f, 1);
        button.colors = colors;
        button.onClick.AddListener(action);
        var label = Create(rect, "Label");
        Stretch(label, new Vector2(6, 2), new Vector2(-6, -2));
        Label(label, text, size, CcfUiStyle.Text, TextAlignmentOptions.Center);
        return button;
    }

    private TextMeshProUGUI Label(RectTransform rect, string text, float size, Color color,
        TextAlignmentOptions alignment, bool bold = false)
    {
        if (rect.GetComponent<Graphic>() != null)
        {
            var child = Create(rect, "Label");
            Stretch(child, Vector2.zero, Vector2.zero);
            rect = child;
        }
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font; label.text = text; label.fontSize = size; label.color = color;
        label.alignment = alignment; label.raycastTarget = false;
        if (bold) label.fontStyle = FontStyles.Bold;
        return label;
    }

    private static RectTransform Create(Transform parent, string name)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = min; rect.offsetMax = max;
    }

    private static void TopLeft(RectTransform rect, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(width, height);
    }

    private static void TopStretch(RectTransform rect, float height)
    {
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0, height);
    }

    private static RectTransform RoomRect(Transform parent, int room, int lane, int lanes, float y, float height)
    {
        var rect = Create(parent, "Room column");
        float left = (room - 1 + (float)lane / Mathf.Max(1, lanes)) / CcfUiStyle.RoomCount;
        float right = (room - 1 + (float)(lane + 1) / Mathf.Max(1, lanes)) / CcfUiStyle.RoomCount;
        rect.anchorMin = new Vector2(left, 1);
        rect.anchorMax = new Vector2(right, 1);
        rect.pivot = new Vector2(.5f, 1);
        rect.anchoredPosition = new Vector2(0, -y);
        rect.sizeDelta = new Vector2(-4, height);
        return rect;
    }

    private static RectTransform WideAt(Transform parent, float y, float height)
    {
        var rect = Create(parent, "Time rule");
        TopStretch(rect, height);
        rect.anchoredPosition = new Vector2(0, -y);
        return rect;
    }

    private static RectTransform At(Transform parent, float x, float y, float w, float h)
    {
        var rect = Create(parent, "Timeline item");
        TopLeft(rect, w, h); rect.anchoredPosition = new Vector2(x, -y);
        return rect;
    }

    private static RectTransform Top(Transform parent, string name, float left, float top, float right, float height)
    {
        var rect = Create(parent, name);
        rect.anchorMin = new Vector2(0, 1); rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, 1);
        rect.offsetMin = new Vector2(left, -top - height); rect.offsetMax = new Vector2(-right, -top);
        return rect;
    }

    private static RectTransform Fraction(Transform parent, string name, float left, float right)
    {
        var rect = Create(parent, name);
        rect.anchorMin = new Vector2(left, 0); rect.anchorMax = new Vector2(right, 1);
        rect.offsetMin = new Vector2(2, 0); rect.offsetMax = new Vector2(-2, 0);
        return rect;
    }
}

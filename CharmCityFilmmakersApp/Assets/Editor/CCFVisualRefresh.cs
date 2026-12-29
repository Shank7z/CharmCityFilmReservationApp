using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// One-time visual migration. Run on a copy or with version control available.
public static class CCFVisualRefresh
{
    private const string SpritePath = "Assets/ArtStuff/CCF-Rounded.png";
    private static Sprite rounded;
    private static TMP_FontAsset font;

    private static readonly string[] Prefabs =
    {
        "Assets/Prefabs/InputField.prefab", "Assets/Prefabs/MultiDropdown/Prefabs/Dropdown.prefab",
        "Assets/Prefabs/MultiDropdown/Prefabs/SelectorOption.prefab", "Assets/Prefabs/MultiDropdown/DropdownMenu.prefab",
        "Assets/Prefabs/CalendarBar.prefab", "Assets/Prefabs/CalendarDay.prefab",
        "Assets/Prefabs/MonthPage.prefab", "Assets/Prefabs/ReservationBar.prefab",
        "Assets/Prefabs/HourMarker.prefab", "Assets/Prefabs/ReservationListItem.prefab",
        "Assets/Prefabs/ReservationPopup.prefab", "Assets/Prefabs/ErrorPopups/ErrorPanel.prefab",
        "Assets/Prefabs/ErrorPopups/DeleteResPopup.prefab", "Assets/Screens/Login.prefab",
        "Assets/Screens/CalendarView.prefab", "Assets/Screens/CurrentReservationsScreen.prefab",
        "Assets/Screens/NavBar.prefab", "Assets/Screens/LoadingScreen.prefab", "Assets/Screens/SplashScreen.prefab"
    };

    [MenuItem("CCF/Apply visual refresh")]
    public static void Apply()
    {
        CreateRoundedSprite();
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (font == null) font = TMP_Settings.defaultFontAsset;
        foreach (string path in Prefabs)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Style(root, path);
                Record(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)) continue;
                string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
                if (Array.IndexOf(Prefabs, path) < 0) continue;
                Style(t.gameObject, path);
                Record(t.gameObject);
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("CCF visual refresh applied.");
    }

    public static void Run()
    {
        Apply();
        EditorApplication.Exit(0);
    }

    private static void CreateRoundedSprite()
    {
        if (!File.Exists(SpritePath))
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + .5f - 32) - 11, 0);
                float dy = Mathf.Max(Mathf.Abs(y + .5f - 32) - 11, 0);
                float alpha = Mathf.Clamp01(21.5f - Mathf.Sqrt(dx * dx + dy * dy));
                texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
            }
            texture.Apply();
            File.WriteAllBytes(SpritePath, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);
        }
        var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = new Vector4(24, 24, 24, 24);
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        rounded = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
    }

    private static void Record(GameObject root)
    {
        foreach (Component component in root.GetComponentsInChildren<Component>(true))
        {
            if (component == null) continue;
            EditorUtility.SetDirty(component);
            if (PrefabUtility.IsPartOfPrefabInstance(component))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }
    }

    private static Transform Find(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    private static void Paint(Image image, Color color, bool round = true)
    {
        if (image == null) return;
        if (round) { image.sprite = rounded; image.type = Image.Type.Sliced; image.rectTransform.localScale = Vector3.one; }
        image.color = color;
    }

    private static void Top(RectTransform rect, float left, float right, float top, float height)
    {
        if (rect == null) return;
        rect.localScale = Vector3.one;
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(1, 1);
        rect.pivot = new Vector2(.5f, 1);
        rect.sizeDelta = new Vector2(-left - right, height);
        rect.anchoredPosition = new Vector2((left - right) / 2, -top);
    }

    private static void Center(RectTransform rect, float y, float width, float height)
    {
        if (rect == null) return;
        rect.localScale = Vector3.one;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(0, y);
    }

    private static void ManualLayout(Transform transform)
    {
        if (transform == null) return;
        foreach (var layout in transform.GetComponents<LayoutGroup>()) layout.enabled = false;
        var fitter = transform.GetComponent<ContentSizeFitter>();
        if (fitter != null) fitter.enabled = false;
    }

    private static void Band(RectTransform rect, float top, float bottom, float inset = 24)
    {
        rect.localScale = Vector3.one;
        rect.anchorMin = new Vector2(0, 1 - bottom);
        rect.anchorMax = new Vector2(1, 1 - top);
        rect.offsetMin = new Vector2(inset, 0);
        rect.offsetMax = new Vector2(-inset, 0);
    }

    private static TextMeshProUGUI Label(Transform parent, string name, string value, float size,
        Color color, float left, float right, float top, float height)
    {
        Transform existing = parent.Find(name);
        var go = existing != null ? existing.gameObject :
            new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        if (existing == null) go.transform.SetParent(parent, false);
        var label = go.GetComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = value;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        Top(go.GetComponent<RectTransform>(), left, right, top, height);
        return label;
    }

    private static void Style(GameObject root, string path)
    {
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            text.rectTransform.localScale = Vector3.one;
            text.font = font;
            text.color = CcfUiStyle.Text;
            text.fontSize = Mathf.Clamp(text.fontSize, 28, 64);
            text.enableAutoSizing = false;
            if (text.name == "Placeholder") text.color = CcfUiStyle.Muted;
        }
        foreach (Selectable control in root.GetComponentsInChildren<Selectable>(true))
        {
            if ((control is TMP_InputField || control is InputField) && control.targetGraphic is Image fieldImage)
                fieldImage.pixelsPerUnitMultiplier = 2f;
            if (!(control.targetGraphic is Image image) || image.color.a < .1f) continue;
            bool primary = control.name.Contains("Confirm") || control.name.Contains("LoginButton") ||
                control.name == "Accept" || control.name == "Retry";
            Paint(image, primary ? CcfUiStyle.Primary : CcfUiStyle.Raised);
            var colors = control.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.88f, .83f, 1f);
            colors.pressedColor = new Color(.68f, .61f, .85f);
            colors.selectedColor = new Color(.88f, .83f, 1f);
            colors.disabledColor = new Color(.55f, .55f, .6f, .7f);
            control.colors = colors;
        }
        string file = Path.GetFileNameWithoutExtension(path);
        if (file == "Login" || file == "CurrentReservationsScreen")
            Paint(root.GetComponent<Image>(), CcfUiStyle.Background, false);
        if (file == "CalendarView")
        {
            var logo = root.transform.Find("Logo");
            if (logo != null) logo.gameObject.SetActive(false);
            var bg = Find(root.transform, "bg");
            if (bg != null) Paint(bg.GetComponent<Image>(), CcfUiStyle.Background, false);
            foreach (var page in root.GetComponentsInChildren<SingleMonthPage>(true))
                StyleMonth(page.transform);
        }
        if (file == "MonthPage") StyleMonth(root.transform);
        if (file == "CalendarDay")
        {
            Paint(root.GetComponent<Image>(), CcfUiStyle.Surface);
            var date = Find(root.transform, "Date")?.GetComponent<TMP_Text>();
            if (date != null) { date.fontSize = 34; date.alignment = TextAlignmentOptions.Center; }
            foreach (var bar in root.GetComponentsInChildren<BarManager>(true))
            {
                Paint(bar.GetComponent<Image>(), CcfUiStyle.MonthRoomSurface(bar.roomID));
                ((RectTransform)bar.transform).sizeDelta = new Vector2(0, 38);
                var label = bar.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    string[] shortNames = { "SND", "CONF", "WORK", "EDIT", "KRASH" };
                    if (bar.roomID >= 1 && bar.roomID <= shortNames.Length)
                        label.text = shortNames[bar.roomID - 1];
                    label.color = CcfUiStyle.MonthRoom(bar.roomID); label.fontSize = 23;
                    label.alignment = TextAlignmentOptions.Center;
                }
            }
        }
        if (file == "ReservationListItem") StyleCard(root);
        if (file == "CurrentReservationsScreen") StyleUpcoming(root);
        if (file == "ReservationPopup")
        {
            var area = Find(root.transform, "PopupArea");
            if (area != null) Paint(area.GetComponent<Image>(), CcfUiStyle.Surface);
            var popup = root.GetComponent<ReservationPopup>();
            if (popup != null)
            {
                popup.roomColors.Clear();
                for (int i = 1; i <= 5; i++) popup.roomColors.Add(CcfUiStyle.Room(i));
            }
            var top = Find(root.transform, "TopBar");
            if (top != null) Paint(top.GetComponent<Image>(), CcfUiStyle.Raised);
            if (popup != null) StyleReservationForm(popup, area);
        }
        if (file == "ReservationBar")
            Paint(root.GetComponent<Image>(), CcfUiStyle.Accent);
        if (file == "CalendarBar")
        {
            var bar = root.GetComponent<BarManager>();
            if (bar != null) Paint(root.GetComponent<Image>(), CcfUiStyle.MonthRoomSurface(bar.roomID));
        }
        if (file == "NavBar")
        {
            Paint(root.GetComponent<Image>(), CcfUiStyle.Surface, false);
            var nav = root.GetComponent<NavBar>();
            var calendar = Find(root.transform, "Calendar")?.GetComponent<Image>();
            var bookings = Find(root.transform, "CurrentReservations")?.GetComponent<Image>();
            if (nav != null) { nav.calendarTab = calendar; nav.reservationsTab = bookings; }
            if (calendar != null) Paint(calendar, CcfUiStyle.Primary);
            if (bookings != null) Paint(bookings, CcfUiStyle.Raised);
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            { label.fontSize = 36; label.color = CcfUiStyle.Text; label.fontStyle = FontStyles.Bold; }
        }
        if (file == "ErrorPanel" || file == "DeleteResPopup")
        {
            var panel = Find(root.transform, "Image");
            if (panel != null) Paint(panel.GetComponent<Image>(), CcfUiStyle.Surface);
            if (file == "DeleteResPopup" && panel != null)
            {
                var outline = panel.GetComponent<Outline>();
                if (outline == null) outline = panel.gameObject.AddComponent<Outline>();
                outline.effectColor = CcfUiStyle.DialogOutline;
                outline.effectDistance = new Vector2(6, -6);
                var blocker = Find(root.transform, "Blocker")?.GetComponent<Image>();
                if (blocker != null) blocker.color = CcfUiStyle.DialogScrim;
            }
        }
        if (file == "Login") StyleLogin(root);
        if (file == "LoadingScreen")
            Label(root.transform, "LoadingCaption", "Loading studio schedule…", 36, CcfUiStyle.Muted, 60, 60, 1500, 80);
    }

    private static void StyleMonth(Transform page)
    {
        Paint(page.GetComponent<Image>(), CcfUiStyle.Background, false);
        Transform header = Find(page, "Header");
        Transform days = Find(page, "Days");
        Transform grid = Find(page, "Grid");
        if (header == null || days == null || grid == null) return;
        Paint(header.GetComponent<Image>(), CcfUiStyle.Surface, false);
        Top((RectTransform)header, 0, 0, 0, 278);
        Label(header, "ScheduleEyebrow", "STUDIO SCHEDULE", 30, CcfUiStyle.Accent, 36, 36, 22, 48);
        var legend = Label(header, "RoomLegend", CcfUiStyle.RoomLegendMarkup(true),
            24, Color.white, 36, 24, 195, 60);
        legend.richText = true;
        var month = Find(header, "Month")?.GetComponent<TMP_Text>();
        if (month != null)
        {
            Top(month.rectTransform, 36, 36, 68, 118);
            month.fontSize = 80; month.fontStyle = FontStyles.Bold;
            month.alignment = TextAlignmentOptions.MidlineLeft;
            var year = Find(month.transform, "Year")?.GetComponent<TMP_Text>();
            if (year != null)
            {
                year.rectTransform.anchorMin = year.rectTransform.anchorMax = new Vector2(1, .5f);
                year.rectTransform.pivot = new Vector2(1, .5f);
                year.rectTransform.sizeDelta = new Vector2(160, 60);
                year.rectTransform.anchoredPosition = Vector2.zero;
                year.fontSize = 38; year.color = CcfUiStyle.Muted;
                year.alignment = TextAlignmentOptions.MidlineRight;
            }
        }
        Top((RectTransform)days, 24, 24, 286, 62);
        foreach (var text in days.GetComponentsInChildren<TMP_Text>(true))
        { text.fontSize = 30; text.color = CcfUiStyle.Muted; text.fontStyle = FontStyles.Bold; }
        var gridRect = (RectTransform)grid;
        gridRect.anchorMin = Vector2.zero; gridRect.anchorMax = Vector2.one;
        gridRect.offsetMin = new Vector2(24, 24); gridRect.offsetMax = new Vector2(-24, -358);
        var layout = grid.GetComponent<GridLayoutGroup>();
        if (layout != null)
        {
            layout.spacing = new Vector2(8, 8);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 7;
        }
    }

    private static void StyleCard(GameObject root)
    {
        ManualLayout(root.transform);
        Paint(root.GetComponent<Image>(), CcfUiStyle.Surface);
        var rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, 350);
        var card = root.GetComponent<SingleReservation>();
        if (card == null) return;
        Transform titleGroup = Find(root.transform, "TitlenDate");
        if (titleGroup != null) Top((RectTransform)titleGroup, 28, 215, 22, 142);
        if (card.titleText != null)
        {
            Top(card.titleText.rectTransform, 0, 0, 0, 72);
            card.titleText.fontSize = 50; card.titleText.fontStyle = FontStyles.Bold;
            card.titleText.alignment = TextAlignmentOptions.MidlineLeft;
        }
        if (card.dateText != null)
        {
            Top(card.dateText.rectTransform, 0, 0, 75, 58);
            card.dateText.fontSize = 32; card.dateText.color = CcfUiStyle.Muted;
            card.dateText.alignment = TextAlignmentOptions.MidlineLeft;
        }
        card.statusText = Label(root.transform, "StatusLabel", "Requested", 32, CcfUiStyle.Requested, 0, 0, 0, 0);
        var badge = card.statusText.rectTransform;
        badge.anchorMin = badge.anchorMax = new Vector2(1, 1);
        badge.pivot = new Vector2(1, 1); badge.sizeDelta = new Vector2(190, 58);
        badge.anchoredPosition = new Vector2(-24, -24);
        card.statusText.alignment = TextAlignmentOptions.MidlineRight;
        Transform panel = Find(root.transform, "RoomsReservedPanel");
        if (panel == null) return;
        ManualLayout(panel);
        Paint(panel.GetComponent<Image>(), CcfUiStyle.Raised);
        Top((RectTransform)panel, 24, 24, 178, 148);
        for (int i = 0; i < card.roomIcons.Length; i++)
        {
            Transform icon = card.roomIcons[i];
            Paint(icon.GetComponent<Image>(), CcfUiStyle.Room(i + 1));
            var r = (RectTransform)icon;
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 1);
            r.sizeDelta = new Vector2(290, 60);
            r.anchoredPosition = new Vector2(12 + (i % 3) * 300, -10 - (i / 3) * 68);
            var label = icon.GetComponentInChildren<TMP_Text>(true);
            if (label != null) { label.fontSize = 28; label.color = CcfUiStyle.Background; }
        }
    }

    private static void StyleUpcoming(GameObject root)
    {
        var page = root.GetComponent<UpcomingReservationsPage>();
        if (page == null) return;
        var title = Find(root.transform, "Title")?.GetComponent<TMP_Text>();
        if (title != null)
        {
            Top(title.rectTransform, 36, 36, 76, 100);
            title.fontSize = 64; title.fontStyle = FontStyles.Bold;
            title.alignment = TextAlignmentOptions.MidlineLeft;
        }
        Label(root.transform, "BookingsEyebrow", "YOUR WORKSPACE", 30, CcfUiStyle.Accent, 36, 36, 24, 48);
        Transform panel = root.transform.Find("BookingState");
        if (panel == null)
        {
            var go = new GameObject("BookingState", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(root.transform, false); panel = go.transform;
        }
        Top((RectTransform)panel, 32, 32, 250, 340);
        Paint(panel.GetComponent<Image>(), CcfUiStyle.Surface);
        page.statePanel = panel.gameObject;
        page.stateTitle = Label(panel, "StateTitle", "No upcoming reservations", 48, CcfUiStyle.Text, 28, 28, 28, 70);
        page.stateDescription = Label(panel, "StateDescription", "Choose a date in the calendar to request a room.", 32,
            CcfUiStyle.Muted, 28, 28, 108, 90);
        Transform retry = panel.Find("Retry");
        if (retry == null)
        {
            var go = new GameObject("Retry", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(panel, false); retry = go.transform;
            UnityEventTools.AddPersistentListener(go.GetComponent<Button>().onClick, page.RetryLoad);
        }
        Top((RectTransform)retry, 28, 28, 225, 80);
        Paint(retry.GetComponent<Image>(), CcfUiStyle.Primary);
        var retryLabel = Label(retry, "Label", "Try again", 36, CcfUiStyle.Text, 20, 20, 0, 80);
        retryLabel.alignment = TextAlignmentOptions.Center;
        page.retryButton = retry.gameObject;
        retry.gameObject.SetActive(false);
        panel.gameObject.SetActive(false);
    }

    private static void StyleReservationForm(ReservationPopup popup, Transform area)
    {
        if (area == null) return;
        ManualLayout(area);
        var areaRect = (RectTransform)area;
        areaRect.anchorMin = Vector2.zero; areaRect.anchorMax = Vector2.one;
        areaRect.offsetMin = new Vector2(24, 60); areaRect.offsetMax = new Vector2(-24, -60);
        Transform top = Find(area, "TopBar"), fields = Find(area, "InputFields");
        Transform calendar = Find(area, "CalendarArea"), selectors = Find(area, "Selectors");
        if (top == null || fields == null || calendar == null || selectors == null) return;
        Band((RectTransform)top, 0, .21f);
        Band((RectTransform)fields, .22f, .36f);
        Band((RectTransform)calendar, .37f, .78f);
        Band((RectTransform)selectors, .79f, .99f);
        var scroll = calendar.GetComponentInChildren<ScrollRect>(true);
        if (scroll != null)
        {
            var r = (RectTransform)scroll.transform;
            r.localScale = Vector3.one; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        }
        ManualLayout(fields);
        Paint(fields.GetComponent<Image>(), CcfUiStyle.Surface);
        foreach (var field in fields.GetComponentsInChildren<TMP_InputField>(true))
        {
            bool notes = field == popup.notesBox;
            Top(field.GetComponent<RectTransform>(), 12, 12, notes ? 100 : 8, notes ? 125 : 80);
            Paint(field.targetGraphic as Image, CcfUiStyle.Raised);
            foreach (var text in field.GetComponentsInChildren<TMP_Text>(true)) text.fontSize = 36;
            if (field.placeholder is TMP_Text placeholder) placeholder.text = notes ? "Notes (optional)" : "Reservation title";
        }
        var date = popup.dateText;
        if (date != null)
        {
            date.text = "Reservation details";
            Top(date.rectTransform, 155, 215, 6, 88);
            date.fontSize = 38; date.fontStyle = FontStyles.Bold;
            date.alignment = TextAlignmentOptions.MidlineLeft;
        }
        if (popup.selector != null)
        {
            var picker = popup.selector.GetComponent<RectTransform>();
            Top(picker, 12, 12, 110, 80);
            Paint(popup.selector.GetComponent<Image>(), CcfUiStyle.Raised);
            var title = Find(picker, "Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                Top(title.rectTransform, 24, 100, 0, 80);
                title.text = "Select rooms"; title.fontSize = 36; title.alignment = TextAlignmentOptions.MidlineLeft;
            }
            if (popup.selector.roomCountText != null)
            {
                var count = popup.selector.roomCountText;
                count.rectTransform.anchorMin = count.rectTransform.anchorMax = new Vector2(1, .5f);
                count.rectTransform.sizeDelta = new Vector2(80, 70);
                count.rectTransform.anchoredPosition = new Vector2(-48, 0);
                count.fontSize = 34; count.color = CcfUiStyle.Accent;
            }
            var bucket = popup.selector.roomButtonBucket;
            if (bucket != null)
            {
                ManualLayout(bucket.transform);
                var r = bucket.GetComponent<RectTransform>();
                r.anchorMin = r.anchorMax = new Vector2(.5f, 0);
                r.pivot = new Vector2(.5f, 1); r.sizeDelta = new Vector2(760, 180);
                r.anchoredPosition = Vector2.zero;
                var oldLayout = bucket.GetComponent<HorizontalLayoutGroup>();
                if (oldLayout != null) UnityEngine.Object.DestroyImmediate(oldLayout, true);
                var grid = bucket.GetComponent<GridLayoutGroup>();
                if (grid == null) grid = bucket.gameObject.AddComponent<GridLayoutGroup>();
                grid.enabled = true;
                grid.cellSize = new Vector2(244, 78); grid.spacing = new Vector2(10, 10);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 3;
                Paint(bucket.GetComponent<Image>(), CcfUiStyle.Surface);
                bucket.alpha = 0;
                bucket.gameObject.SetActive(false);
                foreach (var toggle in popup.selector.roomButtons)
                {
                    int id = toggle.GetComponent<RoomID>()?.roomID ?? 0;
                    Paint(toggle.targetGraphic as Image, CcfUiStyle.RoomSurface(id));
                    if (toggle.graphic is Image check) Paint(check, CcfUiStyle.Room(id));
                    var label = toggle.GetComponentInChildren<TMP_Text>(true);
                    if (label != null) { label.fontSize = 29; label.color = toggle.isOn ? CcfUiStyle.Background : CcfUiStyle.Room(id); }
                }
            }
        }
        ManualLayout(selectors);
        foreach (Transform child in selectors)
            if (child.name.StartsWith("Divider", StringComparison.Ordinal)) child.gameObject.SetActive(false);
        Transform start = Find(selectors, "Start"), end = Find(selectors, "End");
        if (start != null) Top((RectTransform)start, 12, 12, 38, 100);
        if (end != null) Top((RectTransform)end, 12, 12, 170, 100);
        foreach (var row in new[] { start, end })
        {
            if (row == null) continue;
            ManualLayout(row);
            bool isStart = row == start;
            var dateField = Find(row, isStart ? "StartDate" : "EndDate");
            var timeField = Find(row, isStart ? "StartTime" : "EndTime");
            foreach (var field in new[] { dateField, timeField })
            {
                if (field == null) continue;
                var r = (RectTransform)field;
                r.localScale = Vector3.one; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
                r.anchoredPosition = new Vector2(field == dateField ? 0 : 440, 0);
                r.sizeDelta = new Vector2(field == dateField ? 420 : 300, 80);
                foreach (var label in field.GetComponentsInChildren<TMP_Text>(true))
                    if (label.transform.parent == field) label.gameObject.SetActive(false);
                var menu = field.GetComponentInChildren<DropdownMenu>(true);
                if (menu != null)
                {
                    var m = (RectTransform)menu.transform;
                    m.anchorMin = m.anchorMax = m.pivot = new Vector2(0, 1);
                    m.anchoredPosition = Vector2.zero;
                }
            }
        }
        var startLabel = Find(selectors, "StartText")?.GetComponent<TMP_Text>();
        var endLabel = Find(selectors, "EndText")?.GetComponent<TMP_Text>();
        if (startLabel != null) { Top(startLabel.rectTransform, 12, 12, 0, 38); startLabel.text = "START"; startLabel.fontSize = 28; startLabel.color = CcfUiStyle.Muted; startLabel.alignment = TextAlignmentOptions.MidlineLeft; }
        if (endLabel != null) { Top(endLabel.rectTransform, 12, 12, 132, 38); endLabel.text = "END"; endLabel.fontSize = 28; endLabel.color = CcfUiStyle.Muted; endLabel.alignment = TextAlignmentOptions.MidlineLeft; }
        StyleDateTimeMenu(popup.startDate, 420);
        StyleDateTimeMenu(popup.endDate, 420);
        StyleDateTimeMenu(popup.startTime, 300);
        StyleDateTimeMenu(popup.endTime, 300);
        StyleDateTimeMenu(popup.repetition, 420);
        if (popup.repetition != null)
        {
            var r = (RectTransform)popup.repetition.transform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(12, -300);
            r.sizeDelta = new Vector2(420, 80);
        }
    }

    private static void StyleDateTimeMenu(DropdownMenu menu, float width)
    {
        if (menu == null) return;
        menu.transform.localScale = Vector3.one;
        menu.dropdownDimensions = new Vector2(width, 80);
        ((RectTransform)menu.transform).sizeDelta = menu.dropdownDimensions;
        var element = menu.GetComponent<LayoutElement>();
        if (element == null) element = menu.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = width; element.preferredHeight = 80;
        foreach (var text in menu.GetComponentsInChildren<TMP_Text>(true))
        { text.fontSize = 32; text.color = CcfUiStyle.Text; }
        var button = Find(menu.transform, "Display/Button")?.GetComponent<Button>();
        if (button != null)
        {
            var rect = (RectTransform)button.transform;
            rect.localScale = Vector3.one;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            Paint(button.targetGraphic as Image, CcfUiStyle.Raised);
            foreach (var label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                label.rectTransform.localScale = Vector3.one;
                label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(16, 0); label.rectTransform.offsetMax = new Vector2(-16, 0);
            }
        }
    }

    private static void StyleLogin(GameObject root)
    {
        var handler = root.GetComponentInChildren<LoginHandler>(true);
        if (handler == null) return;
        Transform bucket = handler.loginBucket != null ? handler.loginBucket.transform : root.transform;
        ManualLayout(bucket);
        ManualLayout(Find(bucket, "InputFields"));
        var title = Label(bucket, "WelcomeTitle", "Welcome back", 70, CcfUiStyle.Text, 0, 0, 0, 100);
        Center(title.rectTransform, 315, 840, 100); title.alignment = TextAlignmentOptions.Center;
        title.fontStyle = FontStyles.Bold;
        var subtitle = Label(bucket, "WelcomeSubtitle", "Sign in to reserve a CCF workspace", 36, CcfUiStyle.Muted, 0, 0, 0, 70);
        Center(subtitle.rectTransform, 230, 840, 70); subtitle.alignment = TextAlignmentOptions.Center;
        var fields = Find(bucket, "InputFields") as RectTransform;
        Center(fields, 0, 780, 240);
        if (fields != null)
        {
            Top(handler.usernameField.GetComponent<RectTransform>(), 0, 0, 0, 106);
            Top(handler.passwordField.GetComponent<RectTransform>(), 0, 0, 126, 106);
            foreach (var field in new[] { handler.usernameField, handler.passwordField })
            {
                Paint(field.targetGraphic as Image, CcfUiStyle.Raised);
                foreach (var text in field.GetComponentsInChildren<TMP_Text>(true))
                {
                    text.rectTransform.localScale = Vector3.one;
                    text.fontSize = 38;
                }
                var textArea = field.textViewport;
                if (textArea != null)
                {
                    textArea.localScale = Vector3.one;
                    textArea.anchorMin = Vector2.zero; textArea.anchorMax = Vector2.one;
                    textArea.offsetMin = new Vector2(24, 12); textArea.offsetMax = new Vector2(-24, -12);
                }
            }
        }
        Center(Find(bucket, "LoginButton") as RectTransform, -205, 780, 108);
        Center(handler.debugTextBox?.rectTransform, -300, 800, 70);
        if (handler.logo != null)
        {
            Center(handler.logo, 600, 360, 360);
            var serialized = new SerializedObject(handler);
            serialized.FindProperty("logoStartPos").vector2Value = Vector2.zero;
            serialized.FindProperty("logoEndPos").vector2Value = new Vector2(0, 600);
            serialized.FindProperty("logoStartSize").vector2Value = Vector2.one;
            serialized.FindProperty("logoEndSize").vector2Value = Vector2.one;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        if (handler.loginBucket != null) handler.loginBucket.alpha = 0;
        Transform unusedMenu = root.transform.Find("DropdownMenu");
        if (unusedMenu != null) unusedMenu.gameObject.SetActive(false);
        if (handler.usernameField != null && handler.usernameField.placeholder is TMP_Text user)
            user.text = "Username";
        if (handler.passwordField != null && handler.passwordField.placeholder is TMP_Text pass)
            pass.text = "Password";
    }
}

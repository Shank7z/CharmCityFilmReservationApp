using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Applies the device safe area to the scene's screen-space overlay canvas.
[DefaultExecutionOrder(-1000)]
[RequireComponent(typeof(Canvas))]
public class CcfSafeAreaLayout : MonoBehaviour
{
    private const float NavigationHeight = 160f;
    private const float ScreenGap = 16f;
    private const float PopupMargin = 24f;
    private static readonly Vector2 PopupMaximum = new Vector2(1000, 1800);

    private struct ScreenRect
    {
        public RectTransform Rect;
        public Vector2 AnchorMin, AnchorMax, OffsetMin, OffsetMax;
        public bool ReserveNavigation;
    }

    private readonly List<ScreenRect> screens = new List<ScreenRect>();
    private RectTransform canvasRect, navigation, popupArea;
    private CanvasGroup navigationGroup;
    private ReservationPopup popup;
    private Rect lastSafe;
    private Vector2Int lastResolution;
    private Vector2 lastCanvasSize;
    private bool lastNavigationVisible, initialized;

    private void OnEnable()
    {
        Initialize();
        Refresh();
    }

    private void Initialize()
    {
        if (initialized) return;
        initialized = true;
        canvasRect = (RectTransform)transform;
        Transform loading = null;
        foreach (Transform child in transform)
        {
            if (!(child is RectTransform rect)) continue;
            if (child.GetComponent<NavBar>() != null)
            {
                navigation = rect;
                navigationGroup = child.GetComponent<CanvasGroup>();
                if (navigationGroup == null) navigationGroup = child.gameObject.AddComponent<CanvasGroup>();
                var tabs = child.GetComponent<HorizontalLayoutGroup>();
                if (tabs != null)
                {
                    tabs.padding = new RectOffset(16, 16, 10, 10);
                    tabs.spacing = 12;
                }
                continue;
            }
            popup = child.GetComponent<ReservationPopup>() ?? popup;
            if (child.GetComponent<LoadingAnimation>() != null) loading = child;
            if (child.GetComponent<ReservationPopup>() != null)
            {
                popupArea = child.Find("PopupArea") as RectTransform;
                if (popupArea != null && popupArea.Find("TopBar") is RectTransform topBar)
                    topBar.SetAsLastSibling(); // The room picker must draw above the form fields.
                var repetition = child.GetComponent<ReservationPopup>().repetition;
                if (repetition != null && repetition.transform is RectTransform repeatRect)
                    repeatRect.anchoredPosition = new Vector2(repeatRect.anchoredPosition.x, -270);
                if (child.Find("CloseArea") is RectTransform closeArea)
                {
                    closeArea.offsetMin = Vector2.zero;
                    closeArea.offsetMax = Vector2.zero;
                    var scrim = closeArea.GetComponent<Image>();
                    if (scrim != null)
                    {
                        scrim.sprite = null;
                        scrim.type = Image.Type.Simple;
                        scrim.color = new Color(.04f, .03f, .08f, .65f);
                    }
                }
            }
            screens.Add(new ScreenRect
            {
                Rect = rect, AnchorMin = rect.anchorMin, AnchorMax = rect.anchorMax,
                OffsetMin = rect.offsetMin, OffsetMax = rect.offsetMax,
                ReserveNavigation = child.GetComponent<CalendarManager>() != null ||
                    child.GetComponent<UpcomingReservationsPage>() != null ||
                    child.GetComponent<ReservationPopup>() != null || child.GetComponent<LoginHandler>() != null
            });
        }
        // Keep the persistent tabs above modal content and the loading overlay above both.
        if (navigation != null) navigation.SetAsLastSibling();
        if (loading != null) loading.SetAsLastSibling();
    }

    private void Update()
    {
        bool visible = navigation != null && navigation.gameObject.activeSelf;
        if (Screen.safeArea != lastSafe || new Vector2Int(Screen.width, Screen.height) != lastResolution ||
            canvasRect.rect.size != lastCanvasSize || visible != lastNavigationVisible)
            Refresh();

        if (navigationGroup != null)
            navigationGroup.interactable = popup == null || !popup.gameObject.activeSelf;
    }

    private void Refresh()
    {
        ApplySafeArea(Screen.safeArea, new Vector2Int(Screen.width, Screen.height));
    }

    public static Rect NormalizedSafeArea(Rect safe, Vector2Int resolution)
    {
        if (resolution.x <= 0 || resolution.y <= 0 || safe.width <= 0 || safe.height <= 0)
            return new Rect(0, 0, 1, 1);
        float xMin = Mathf.Clamp01(safe.xMin / resolution.x);
        float yMin = Mathf.Clamp01(safe.yMin / resolution.y);
        float xMax = Mathf.Clamp(safe.xMax / resolution.x, xMin, 1);
        float yMax = Mathf.Clamp(safe.yMax / resolution.y, yMin, 1);
        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    public static Vector2 PopupSize(Vector2 available)
    {
        available -= Vector2.one * (2 * PopupMargin);
        return new Vector2(Mathf.Clamp(available.x, 0, PopupMaximum.x),
            Mathf.Clamp(available.y, 0, PopupMaximum.y));
    }

    // Also used by the editor's simulated-device layout checks.
    public void ApplySafeArea(Rect safePixels, Vector2Int resolution)
    {
        Initialize();
        Rect safe = NormalizedSafeArea(safePixels, resolution);
        bool showNavigation = navigation != null && navigation.gameObject.activeSelf;
        foreach (ScreenRect screen in screens)
        {
            if (screen.Rect == null) continue;
            screen.Rect.anchorMin = safe.min + Vector2.Scale(safe.size, screen.AnchorMin);
            screen.Rect.anchorMax = safe.min + Vector2.Scale(safe.size, screen.AnchorMax);
            screen.Rect.offsetMin = screen.OffsetMin + new Vector2(0, showNavigation && screen.ReserveNavigation ? NavigationHeight + ScreenGap : 0);
            screen.Rect.offsetMax = screen.OffsetMax;
        }
        if (navigation != null)
        {
            navigation.anchorMin = new Vector2(safe.xMin, safe.yMin);
            navigation.anchorMax = new Vector2(safe.xMax, safe.yMin);
            navigation.offsetMin = Vector2.zero;
            navigation.offsetMax = new Vector2(0, NavigationHeight);
        }
        if (popupArea != null && popupArea.parent is RectTransform popupRoot)
        {
            popupArea.anchorMin = popupArea.anchorMax = popupArea.pivot = new Vector2(.5f, .5f);
            popupArea.anchoredPosition = Vector2.zero;
            popupArea.sizeDelta = PopupSize(popupRoot.rect.size);
        }
        lastSafe = safePixels;
        lastResolution = resolution;
        lastCanvasSize = canvasRect.rect.size;
        lastNavigationVisible = showNavigation;
    }
}

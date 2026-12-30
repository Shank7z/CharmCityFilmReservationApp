using UnityEngine;
using UnityEngine.UI;

// Opens the authored Repeat Options prefab below the Repeat button.
public sealed class InlineRepeatDropdown : MonoBehaviour
{
    private DropdownMenu menu;

    public static InlineRepeatDropdown Open(DropdownMenu menu)
    {
        var popup = menu.GetComponentInParent<ReservationPopup>();
        var area = popup != null ? popup.transform.Find("PopupArea") as RectTransform : null;
        if (area == null || popup.repeatOptionsPrefab == null || menu.openDropdownButton == null)
            return null;

        var root = new GameObject("Repeat options", typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)root.transform;
        rect.SetParent(area, false);
        rect.pivot = area.pivot;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.SetAsLastSibling();

        var dropdown = root.AddComponent<InlineRepeatDropdown>();
        dropdown.menu = menu;
        root.GetComponent<Image>().color = Color.clear;
        var dismiss = root.GetComponent<Button>();
        dismiss.transition = Selectable.Transition.None;
        dismiss.onClick.AddListener(dropdown.Close);

        var view = Instantiate(popup.repeatOptionsPrefab, rect, false);
        view.name = "Options";
        var panel = (RectTransform)view.transform;
        panel.anchorMin = panel.anchorMax = area.pivot;
        Canvas.ForceUpdateCanvases();
        PositionBelow(panel, (RectTransform)menu.openDropdownButton.transform, area);
        view.Bind(menu.GetString(), value =>
        {
            menu.SetPickerRepeat(value);
            dropdown.Close();
        });
        return dropdown;
    }

    // The prefab uses a top-center pivot. Keep it inside the popup on smaller screens.
    private static void PositionBelow(RectTransform panel, RectTransform button, RectTransform area)
    {
        var point = area.InverseTransformPoint(button.TransformPoint(
            new Vector3(button.rect.center.x, button.rect.yMin - 6, 0)));
        var size = panel.rect.size;
        float scale = Mathf.Min(1, area.rect.width / Mathf.Max(1, size.x),
            area.rect.height / Mathf.Max(1, size.y));
        scale = Mathf.Max(.01f, scale);
        panel.localScale = new Vector3(scale, scale, 1);
        size *= scale;
        panel.anchoredPosition = new Vector2(
            Mathf.Clamp(point.x, area.rect.xMin + size.x / 2, area.rect.xMax - size.x / 2),
            Mathf.Clamp(point.y, area.rect.yMin + size.y, area.rect.yMax));
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (menu != null) menu.RepeatDropdownClosed(this);
        if (Application.isPlaying) Destroy(gameObject);
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoomID : MonoBehaviour
{
    public int roomID;

    public Color defaultColor;
    public Color selectedColor;

    private void Awake() => ApplyRoomStyle();

    public void ApplyRoomStyle()
    {
        var toggle = GetComponent<Toggle>();
        if (toggle == null) return;
        defaultColor = CcfUiStyle.Room(roomID);
        selectedColor = CcfUiStyle.Background;
        if (toggle.targetGraphic != null) toggle.targetGraphic.color = CcfUiStyle.RoomSurface(roomID);
        if (toggle.graphic != null) toggle.graphic.color = CcfUiStyle.Room(roomID);
        var colors = toggle.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(.8f, .8f, .8f, 1);
        toggle.colors = colors;
        ChangeTextColor(toggle.isOn);
    }

    public void ChangeTextColor(bool b)
    {
        var label = GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.color = b ? CcfUiStyle.Background : CcfUiStyle.Room(roomID);
    }
}

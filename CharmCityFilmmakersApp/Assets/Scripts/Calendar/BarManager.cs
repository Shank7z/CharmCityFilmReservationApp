using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BarManager : MonoBehaviour
{
    public int roomID;

    private void Awake() => ApplyRoomStyle();

    public void ApplyRoomStyle()
    {
        var background = GetComponent<Image>();
        if (background != null) background.color = CcfUiStyle.MonthRoomSurface(roomID);
        var label = GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.color = CcfUiStyle.MonthRoom(roomID);
    }
}

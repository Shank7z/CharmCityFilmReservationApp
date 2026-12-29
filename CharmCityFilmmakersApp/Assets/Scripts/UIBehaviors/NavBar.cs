using UnityEngine;
using UnityEngine.UI;

public class NavBar : MonoBehaviour
{
    public Transform myReservationsScreen;
    public Image calendarTab;
    public Image reservationsTab;

    private void Start()
    {
        UpdateTabs(myReservationsScreen != null && myReservationsScreen.gameObject.activeSelf);
    }

    private void UpdateTabs(bool reservations)
    {
        if (calendarTab != null) calendarTab.color = reservations ? CcfUiStyle.Raised : CcfUiStyle.Primary;
        if (reservationsTab != null) reservationsTab.color = reservations ? CcfUiStyle.Primary : CcfUiStyle.Raised;
    }

    public void ToggleMyReservationsScreen(bool b)
    {
        if (myReservationsScreen.gameObject.activeSelf != b)
            myReservationsScreen.gameObject.SetActive(b);
        UpdateTabs(b);
    }
}

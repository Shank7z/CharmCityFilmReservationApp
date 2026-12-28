using UnityEngine;

public class NavBar : MonoBehaviour
{
    public Transform myReservationsScreen;

    public void ToggleMyReservationsScreen(bool b)
    {
        if (myReservationsScreen.gameObject.activeSelf != b)
            myReservationsScreen.gameObject.SetActive(b);
    }
}

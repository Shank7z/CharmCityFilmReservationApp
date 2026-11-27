using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class SingleReservation : MonoBehaviour
{
    private int groupID;
    [SerializeField] private Transform popup;

    public Transform[] roomIcons;

    public TextMeshProUGUI dateText;
    public TextMeshProUGUI titleText;

    private DateTime end;
    private DateTime start;
    public void Setup(List<Reservations> reservations)
    {
        groupID = (int)reservations[0].groupID;
        start = reservations[0].startTime;
        end = reservations[0].endTime;
        titleText.text = reservations[0].title;
        dateText.text = "Start: " + start.ToString("d") +" " + start.ToString("t") + 
            "\n" +
            "End:  " + end.ToString("d") + " " + end.ToString("t");

        foreach (Reservations r in reservations)
        {
            roomIcons[(int)r.roomID-1].gameObject.SetActive(true);
        }
    }

    private async void DeleteReservation()
    {
        bool success = await SupabaseFunctionality.Instance.DeleteReservationGroup(groupID);

        if (success)
        {
            Destroy(gameObject);
        }
        await CalendarManager.Instance.RefreshCalendar();
    }

    public void ShowPopup()
    {
        string newPopupText = "Delete Reservation?" + "\n\n" + 
            titleText.text + "\n" + 
            "Start: " + start.ToString("d") + " " + start.ToString("t") +
            "\n" +
            "End:  " + end.ToString("d") + " " + end.ToString("t"); ;
        ErrorPopup p = ErrorPopupManager.Instance.DisplayPremadePopup(popup);
        p.Setup(p.GetComponent<RectTransform>().anchoredPosition, newPopupText, p.button1Text.text);
        if (p.button2!= null)
        {
            p.button2.GetComponent<Button>().onClick.AddListener(DeleteReservation);
        }
    }
}

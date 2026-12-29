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
    public TextMeshProUGUI statusText;

    private DateTime end;
    private DateTime start;
    public void Setup(List<Reservations> reservations)
    {
        groupID = (int)reservations[0].groupID;
        start = reservations[0].startTime;
        end = reservations[0].endTime;
        titleText.text = reservations[0].title;
        if (statusText != null)
        {
            string status = reservations[0].status;
            foreach (Reservations reservation in reservations)
                if (!string.Equals(status, reservation.status, StringComparison.OrdinalIgnoreCase))
                    status = "Mixed";
            statusText.text = string.IsNullOrWhiteSpace(status) ? "Unknown" : status.Trim();
            statusText.color = CcfUiStyle.Status(status);
        }
        dateText.text = start.ToString("MMM d, yyyy · h:mm tt") + " – " + end.ToString("MMM d · h:mm tt");
        foreach (Reservations r in reservations)
        {
            if (r.roomID.HasValue && r.roomID.Value >= 1 && r.roomID.Value <= roomIcons.Length)
            {
                var icon = roomIcons[r.roomID.Value - 1];
                var image = icon.GetComponent<Image>();
                if (image != null) image.color = CcfUiStyle.Room(r.roomID.Value);
                icon.gameObject.SetActive(true);
            }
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
        string newPopupText = titleText.text + "\n" + 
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

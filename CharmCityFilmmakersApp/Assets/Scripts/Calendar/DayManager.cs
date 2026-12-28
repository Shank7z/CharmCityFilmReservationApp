using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DayManager : MonoBehaviour
{
    public TextMeshProUGUI dateText;
    public Transform barHolder;
    public BarManager[] bars;

    public bool hideSurroundingDays;

    public DayArgs info;

    private Image background;
    private CanvasGroup[] barGroups;
    private void Awake()
    {
        if (dateText == null) dateText = transform.GetChild(0).GetComponent<TextMeshProUGUI>();
        background = GetComponentInParent<Image>();
        barGroups = new CanvasGroup[bars.Length];
        for (int i = 0; i < bars.Length; i++)
            barGroups[i] = bars[i].GetComponent<CanvasGroup>();
    }

    public void Setup(DayArgs info)
    {
        ToggleDay(true);
        this.info = info;
        dateText.text = info.date.Day.ToString();
        if(info.reservationList?.Count > 0) barHolder.gameObject.SetActive(true);
        else barHolder.gameObject.SetActive(false);
        SetBars(); 
    }

    public void Clear()
    {
        dateText.text = null;
        barHolder.gameObject.SetActive(false);
        if (hideSurroundingDays)ToggleDay(false);
    }

    public void ToggleDay(bool on)
    {
        background.enabled = on;
    }

    public void SetBars()
    {
        for (int i = 0; i < bars.Length; i++)
        {
            bool reserved = false;
            foreach (Reservations reservation in info.reservationList)
            {
                if (reservation.roomID != bars[i].roomID) continue;
                reserved = true;
                break;
            }
            barGroups[i].alpha = reserved ? 1f : 0f;
        }
    }

    public void OpenReservationPopup()
    {
        Debug.Log($"Clicked {info.date}");
        CalendarManager.Instance.ShowReservationPopup(info);
    }
}

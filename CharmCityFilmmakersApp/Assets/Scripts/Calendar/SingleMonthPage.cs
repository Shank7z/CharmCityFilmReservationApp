using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using System.Threading.Tasks;

[Serializable]
public class SingleMonthPage : MonoBehaviour
{
    private int gridRequestVersion;
    public Transform header;
    public Transform grid;
    public TextMeshProUGUI monthText;
    public TextMeshProUGUI yearText;

    public DateTime monthStart;
    public DateTime monthEnd;

    public int daysInMonth;
    public int dayOfWeek;

    public float offDayOpacity;

    public List<DayManager> days;

    private void Awake()
    {
        var legend = transform.Find("Header/RoomLegend")?.GetComponent<TextMeshProUGUI>();
        if (legend == null) return;
        legend.richText = true;
        legend.color = Color.white;
        legend.text = CcfUiStyle.RoomLegendMarkup(true);
    }

    public void SetDateTime(DateTime dt)
    {
        monthStart = dt;
        daysInMonth = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);
        monthEnd = monthStart.AddDays(daysInMonth - 1);
    }

    public void SetHeaderText()
    {
        monthText.text = monthStart.ToString("MMMM");
        yearText.text = monthStart.ToString("yyyy");
    }

    public async Task SetGrid(int dayCount)
    {
        int requestVersion = ++gridRequestVersion;
        DateTime requestedMonth = monthStart;
        DateTime firstOfMonth = new DateTime(requestedMonth.Year, requestedMonth.Month, 1);
        dayOfWeek = (int)firstOfMonth.DayOfWeek;
        CalendarGridRange range = CalendarGridRange.FromMonth(requestedMonth, dayCount);
        List<Reservations> monthReservations;
        try
        {
            monthReservations = await SupabaseFunctionality.Instance.RetrieveReservations(
                range.Start, range.End);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            return;
        }

        // A recycled page may have moved again while the request was in flight.
        if (this == null || requestVersion != gridRequestVersion || requestedMonth != monthStart)
            return;

        DayArgs[] gridData = CalendarGridData.Build(range, monthReservations);
        for (int x = 0; x < gridData.Length; x++)
        {
            DayArgs args = gridData[x];
            days[x].Setup(args);
            days[x].GetComponent<CanvasGroup>().alpha =
                args.date.Month == requestedMonth.Month && args.date.Year == requestedMonth.Year
                    ? 1 : offDayOpacity;
        }
    }
}

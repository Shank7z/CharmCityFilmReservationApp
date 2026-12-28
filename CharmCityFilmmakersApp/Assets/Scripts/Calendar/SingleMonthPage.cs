using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using System.Linq;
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
        dayOfWeek = (int)requestedMonth.DayOfWeek;
        DateTime workingDay = requestedMonth.AddDays(-dayOfWeek);
        List<Reservations> monthReservations;
        try
        {
            // The query uses an exclusive end, including the entire final visible day.
            monthReservations = await SupabaseFunctionality.Instance.RetrieveReservations(
                workingDay, workingDay.AddDays(dayCount));
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            return;
        }

        // A recycled page may have moved again while the request was in flight.
        if (this == null || requestVersion != gridRequestVersion || requestedMonth != monthStart)
            return;

        for (int x = 0; x < dayCount; x++)
        {
            DayArgs args = new DayArgs();
            DateTime nextDay = workingDay.AddDays(1);
            List<Reservations> dayReservations = monthReservations
                .Where(reservation => reservation.startTime < nextDay && reservation.endTime > workingDay)
                .ToList();
            args.reservationList = dayReservations;
            args.date = workingDay;
            days[x].Setup(args);
            if (args.date.Month != requestedMonth.Month) days[x].GetComponent<CanvasGroup>().alpha = offDayOpacity;
            else days[x].GetComponent<CanvasGroup>().alpha = 1;
            workingDay = workingDay.AddDays(1);
        }
    }
}

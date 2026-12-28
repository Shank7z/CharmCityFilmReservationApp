using System;
using System.Collections.Generic;

// Calendar cells and backend queries use half-open intervals [start, end).
public readonly struct CalendarGridRange
{
    public DateTime Start { get; }
    public DateTime End { get; }
    public int DayCount { get; }

    private CalendarGridRange(DateTime start, int dayCount)
    {
        Start = start;
        DayCount = dayCount;
        End = start.AddDays(dayCount);
    }

    public static CalendarGridRange FromMonth(DateTime month, int dayCount)
    {
        if (dayCount <= 0) throw new ArgumentOutOfRangeException(nameof(dayCount));
        DateTime firstOfMonth = new DateTime(month.Year, month.Month, 1, 0, 0, 0, month.Kind);
        return new CalendarGridRange(firstOfMonth.AddDays(-(int)firstOfMonth.DayOfWeek), dayCount);
    }
}

public static class CalendarGridData
{
    public static DayArgs[] Build(CalendarGridRange range, IEnumerable<Reservations> reservations)
    {
        if (reservations == null) throw new ArgumentNullException(nameof(reservations));
        DayArgs[] days = new DayArgs[range.DayCount];
        for (int index = 0; index < days.Length; index++)
        {
            days[index] = new DayArgs
            {
                date = range.Start.AddDays(index),
                reservationList = new List<Reservations>()
            };
        }

        foreach (Reservations reservation in reservations)
        {
            if (reservation.endTime <= reservation.startTime ||
                reservation.endTime <= range.Start || reservation.startTime >= range.End)
                continue;

            DateTime firstDay = reservation.startTime.Date > range.Start
                ? reservation.startTime.Date : range.Start;
            for (DateTime day = firstDay; day < range.End && day < reservation.endTime; day = day.AddDays(1))
            {
                int index = (int)(day - range.Start).TotalDays;
                days[index].reservationList.Add(reservation);
            }
        }
        return days;
    }
}

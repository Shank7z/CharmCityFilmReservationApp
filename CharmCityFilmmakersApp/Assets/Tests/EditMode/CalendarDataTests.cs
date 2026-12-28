using System;
using System.Reflection;
using NUnit.Framework;

public class CalendarDataTests
{
    private static Type RuntimeType(string name)
    {
        return Type.GetType(name + ", Assembly-CSharp", true);
    }

    [Test]
    public void FebruaryLeapYearUsesSundayStartAndExclusiveEnd()
    {
        Type rangeType = RuntimeType("CalendarGridRange");
        object range = rangeType.GetMethod("FromMonth").Invoke(null, new object[] { new DateTime(2024, 2, 19), 42 });
        Assert.That(rangeType.GetProperty("Start").GetValue(range), Is.EqualTo(new DateTime(2024, 1, 28)));
        Assert.That(rangeType.GetProperty("End").GetValue(range), Is.EqualTo(new DateTime(2024, 3, 10)));
    }

    [Test]
    public void GroupingClipsReservationsAndExcludesMidnightEnd()
    {
        Type rangeType = RuntimeType("CalendarGridRange");
        DateTime start = new DateTime(2024, 1, 28);
        object range = rangeType.GetMethod("FromMonth").Invoke(null, new object[] { new DateTime(2024, 2, 1), 42 });
        Type reservationType = RuntimeType("Reservations");
        Array rows = Array.CreateInstance(reservationType, 3);
        DateTime[] starts = { start.AddHours(-1), start.AddDays(1), start.AddDays(42) };
        DateTime[] ends = { start.AddDays(1), start.AddDays(3), start.AddDays(43) };
        for (int i = 0; i < rows.Length; i++)
        {
            object row = Activator.CreateInstance(reservationType);
            reservationType.GetProperty("startTime").SetValue(row, starts[i]);
            reservationType.GetProperty("endTime").SetValue(row, ends[i]);
            rows.SetValue(row, i);
        }
        Array days = (Array)RuntimeType("CalendarGridData").GetMethod("Build").Invoke(null, new object[] { range, rows });
        FieldInfo list = RuntimeType("DayArgs").GetField("reservationList");
        int Count(int day)
        {
            object reservations = list.GetValue(days.GetValue(day));
            return (int)reservations.GetType().GetProperty("Count").GetValue(reservations);
        }
        Assert.That(days.Length, Is.EqualTo(42));
        Assert.That(Count(0), Is.EqualTo(1));
        Assert.That(Count(1), Is.EqualTo(1));
        Assert.That(Count(2), Is.EqualTo(1));
        Assert.That(Count(3), Is.Zero);
        Assert.That(Count(41), Is.Zero);
    }
}

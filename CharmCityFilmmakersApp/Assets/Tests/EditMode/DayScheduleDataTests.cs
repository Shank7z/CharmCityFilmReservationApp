using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

public class DayScheduleDataTests
{
    private static readonly Type Row = Type.GetType("Reservations, Assembly-CSharp", true);
    private static readonly Type Data = Type.GetType("DayScheduleData, Assembly-CSharp", true);

    private static object Rows(params (int room, DateTime start, DateTime end, string status)[] entries)
    {
        var rows = (IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(Row));
        foreach (var entry in entries)
        {
            var row = Activator.CreateInstance(Row);
            Row.GetProperty("roomID").SetValue(row, entry.room);
            Row.GetProperty("startTime").SetValue(row, entry.start);
            Row.GetProperty("endTime").SetValue(row, entry.end);
            Row.GetProperty("status").SetValue(row, entry.status);
            rows.Add(row);
        }
        return rows;
    }

    [Test]
    public void ClipsOverlapsAndIgnoresDeniedBookings()
    {
        var day = new DateTime(2026, 6, 10);
        var rows = Rows((1, day.AddHours(-1), day.AddHours(10), "approved"),
            (1, day.AddHours(9), day.AddHours(12), "requested"),
            (1, day.AddHours(13), day.AddHours(14), "denied"),
            (2, day.AddHours(15), day.AddHours(16), "approved"));
        var room = Data.GetMethod("Build").Invoke(null, new[] { (object)day, 1, rows });
        var bookings = (IList)room.GetType().GetField("Bookings").GetValue(room);
        var gaps = (IList)room.GetType().GetField("Available").GetValue(room);
        Assert.That(bookings.Count, Is.EqualTo(2));
        Assert.That(bookings[0].GetType().GetField("Start").GetValue(bookings[0]), Is.EqualTo(day));
        Assert.That(bookings[0].GetType().GetField("LaneCount").GetValue(bookings[0]), Is.EqualTo(2));
        Assert.That(gaps.Count, Is.EqualTo(1));
        Assert.That(gaps[0].GetType().GetField("Start").GetValue(gaps[0]), Is.EqualTo(day.AddHours(12)));
    }

    [Test]
    public void StudioSlotWaitsUntilEveryRoomIsFree()
    {
        var day = new DateTime(2026, 6, 10);
        var rows = Rows((1, day.AddHours(9), day.AddHours(10), "approved"),
            (2, day.AddHours(9.5), day.AddHours(11), "requested"));
        object[] args = { day, rows, day.AddHours(9), null };
        Assert.That(Data.GetMethod("TryStudioSlot").Invoke(null, args), Is.True);
        Assert.That(args[3].GetType().GetField("Start").GetValue(args[3]), Is.EqualTo(day.AddHours(11)));
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

public static class DayScheduleData
{
    public sealed class Booking
    {
        public Reservations Reservation;
        public DateTime Start, End;
        public int Lane, LaneCount;
    }

    public readonly struct Gap
    {
        public readonly DateTime Start, End;
        public Gap(DateTime start, DateTime end) { Start = start; End = end; }
    }

    public sealed class Room
    {
        public readonly List<Booking> Bookings = new List<Booking>();
        public readonly List<Gap> Available = new List<Gap>();
    }

    // The calendar and reservation form use local wall-clock DateTimes.
    public static Room Build(DateTime date, int roomId, IEnumerable<Reservations> reservations)
    {
        DateTime start = date.Date, end = start.AddDays(1);
        var room = new Room();
        if (reservations != null)
        {
            foreach (var r in reservations)
            {
                if (r.roomID != roomId || r.endTime <= r.startTime ||
                    r.endTime <= start || r.startTime >= end ||
                    string.Equals(r.status?.Trim(), "denied", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r.status?.Trim(), "cancelled", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(r.status?.Trim(), "canceled", StringComparison.OrdinalIgnoreCase))
                    continue;
                room.Bookings.Add(new Booking
                {
                    Reservation = r,
                    Start = r.startTime < start ? start : r.startTime,
                    End = r.endTime > end ? end : r.endTime
                });
            }
        }
        room.Bookings.Sort((a, b) => a.Start != b.Start ? a.Start.CompareTo(b.Start) : a.End.CompareTo(b.End));

        DateTime cursor = start;
        foreach (var booking in room.Bookings)
        {
            if (booking.Start > cursor) room.Available.Add(new Gap(cursor, booking.Start));
            if (booking.End > cursor) cursor = booking.End;
        }
        if (cursor < end) room.Available.Add(new Gap(cursor, end));

        var laneEnds = new List<DateTime>();
        int clusterStart = 0;
        DateTime clusterEnd = start;
        for (int i = 0; i < room.Bookings.Count; i++)
        {
            var booking = room.Bookings[i];
            if (i > clusterStart && booking.Start >= clusterEnd)
            {
                for (int j = clusterStart; j < i; j++) room.Bookings[j].LaneCount = laneEnds.Count;
                laneEnds.Clear();
                clusterStart = i;
            }
            int lane = laneEnds.FindIndex(t => t <= booking.Start);
            if (lane < 0) { lane = laneEnds.Count; laneEnds.Add(booking.End); }
            else laneEnds[lane] = booking.End;
            booking.Lane = lane;
            if (booking.End > clusterEnd) clusterEnd = booking.End;
        }
        for (int i = clusterStart; i < room.Bookings.Count; i++) room.Bookings[i].LaneCount = laneEnds.Count;
        return room;
    }

    public static Gap SuggestedSlot(Gap gap, DateTime tapped)
    {
        var rounded = tapped.Date.AddMinutes(Math.Floor((tapped - tapped.Date).TotalMinutes / 30) * 30);
        DateTime start = rounded < gap.Start ? gap.Start : rounded >= gap.End ? gap.Start : rounded;
        if (start < DateTime.Now && gap.End > DateTime.Now && gap.Start.Date == DateTime.Today)
        {
            var now = DateTime.Now;
            var next = now.Date.AddMinutes(Math.Ceiling(now.TimeOfDay.TotalMinutes / 30) * 30);
            if (next < gap.End) start = next > gap.Start ? next : gap.Start;
        }
        DateTime end = start.AddHours(1);
        if (end > gap.End) end = gap.End;
        return new Gap(start, end);
    }

    public static bool TryStudioSlot(DateTime date, IEnumerable<Reservations> reservations,
        DateTime earliest, out Gap slot)
    {
        DateTime end = date.Date.AddDays(1);
        DateTime cursor = earliest > date.Date ? earliest : date.Date;
        var bookings = new List<Booking>();
        for (int room = 1; room <= CcfUiStyle.RoomCount; room++)
            bookings.AddRange(Build(date, room, reservations).Bookings);
        bookings.Sort((a, b) => a.Start.CompareTo(b.Start));
        foreach (var booking in bookings)
        {
            if (booking.End <= cursor) continue;
            if (booking.Start - cursor >= TimeSpan.FromMinutes(30)) break;
            if (booking.End > cursor) cursor = booking.End;
        }
        if (end - cursor < TimeSpan.FromMinutes(30))
        {
            slot = default;
            return false;
        }
        DateTime limit = end;
        foreach (var booking in bookings)
            if (booking.Start > cursor && booking.Start < limit) limit = booking.Start;
        DateTime proposedEnd = cursor.AddHours(1);
        slot = new Gap(cursor, proposedEnd < limit ? proposedEnd : limit);
        return true;
    }
}

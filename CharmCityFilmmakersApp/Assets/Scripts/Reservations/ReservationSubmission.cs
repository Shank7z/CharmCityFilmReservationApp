using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public enum ReservationRepeat
{
    None,
    Weekly,
    Monthly
}

public sealed class ReservationSubmissionResult
{
    public bool Succeeded { get; }
    public int CompletedOccurrences { get; }
    public Exception Error { get; }

    public ReservationSubmissionResult(bool succeeded, int completedOccurrences, Exception error = null)
    {
        Succeeded = succeeded;
        CompletedOccurrences = completedOccurrences;
        Error = error;
    }
}

// Coordinates existing RPC calls. Each occurrence is saved separately.
public static class ReservationSubmission
{
    public static async Task<ReservationSubmissionResult> Submit(
        SupabaseFunctionality backend, List<int> roomIds, DateTime start, DateTime end,
        int groupId, string title, string notes, ReservationRepeat repeat, bool editing)
    {
        int completed = 0;
        try
        {
            if (editing)
            {
                bool edited = await backend.EditReservationGroup(groupId, roomIds, start, end);
                return new ReservationSubmissionResult(edited, 0);
            }

            int count = repeat == ReservationRepeat.Weekly ? 104
                : repeat == ReservationRepeat.Monthly ? 24 : 1;
            DateTime occurrenceStart = start;
            DateTime occurrenceEnd = end;
            for (int index = 0; index < count; index++)
            {
                bool saved = await backend.CreateReservations(
                    roomIds, occurrenceStart, occurrenceEnd, groupId, title, notes);
                if (!saved) return new ReservationSubmissionResult(false, completed);
                completed++;
                if (index + 1 == count) break;

                if (repeat == ReservationRepeat.Weekly)
                {
                    occurrenceStart = occurrenceStart.AddDays(7);
                    occurrenceEnd = occurrenceEnd.AddDays(7);
                }
                else if (repeat == ReservationRepeat.Monthly)
                {
                    occurrenceStart = occurrenceStart.AddMonths(1);
                    occurrenceEnd = occurrenceEnd.AddMonths(1);
                }
            }
            return new ReservationSubmissionResult(true, completed);
        }
        catch (Exception exception)
        {
            return new ReservationSubmissionResult(false, completed, exception);
        }
    }
}

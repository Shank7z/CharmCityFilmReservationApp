using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Supabase;

public sealed class ReservationDataException : Exception
{
    public ReservationDataException(string operation, Exception inner)
        : base($"Reservation data operation failed: {operation}.", inner) { }
}

// Keeps reservation queries and RPC parameters together.
public sealed class SupabaseReservationRepository
{
    private readonly Client client;

    public SupabaseReservationRepository(Client client)
    {
        this.client = client ?? throw new InvalidOperationException("Supabase is not initialized.");
    }

    internal static async Task<T> Run<T>(string operation, Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new ReservationDataException(operation, exception);
        }
    }

    public Task<List<Reservations>> Retrieve(DateTime start, DateTime end)
    {
        return Run("load calendar", async () =>
        {
            var result = await client.From<Reservations>()
                .Where(r => r.endTime > start && r.startTime < end).Get();
            return result.Models;
        });
    }

    public Task<List<Reservations>> ForUser(int userId, DateTime today)
    {
        return Run("load upcoming reservations", async () =>
        {
            var result = await client.From<Reservations>()
                .Where(r => r.userId == userId)
                .Where(r => r.endTime >= today)
                .Order(r => r.startTime, Supabase.Postgrest.Constants.Ordering.Ascending)
                .Get();
            return result.Models;
        });
    }

    public Task<bool> Create(List<int> roomIds, int userId, DateTime start, DateTime end,
        int groupId, string title, string notes)
    {
        var parameters = new Dictionary<string, object>
        {
            { "p_room_ids", roomIds.ToArray() },
            { "p_user_id", userId },
            { "p_group_id", groupId },
            { "p_start_time", start },
            { "p_end_time", end },
            { "p_notes", notes },
            { "p_title", title }
        };
        return Run("create reservations", () => client.Rpc<bool>("create_reservations", parameters));
    }

    public Task<bool> Edit(int groupId, int userId, List<int> roomIds, DateTime start, DateTime end)
    {
        var parameters = new Dictionary<string, object>
        {
            { "p_group_id", groupId },
            { "p_user_id", userId },
            { "p_room_ids", roomIds.ToArray() },
            { "p_start_time", start },
            { "p_end_time", end }
        };
        return Run("edit reservation group", () => client.Rpc<bool>("edit_reservation_group", parameters));
    }

    public Task<bool> Delete(int groupId, int userId)
    {
        var parameters = new Dictionary<string, object>
        {
            { "p_group_id", groupId },
            { "p_user_id", userId }
        };
        return Run("delete reservation group", () => client.Rpc<bool>("delete_reservation_group", parameters));
    }
}

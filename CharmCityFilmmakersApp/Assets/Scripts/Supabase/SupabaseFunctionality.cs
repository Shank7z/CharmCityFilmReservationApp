using UnityEngine;
using Supabase;
using System.Threading.Tasks;
using TMPro;
using Supabase.Postgrest.Models;
using System;
using System.Collections.Generic;

public class SupabaseFunctionality : MonoBehaviour
{
    public static SupabaseFunctionality Instance { get; private set; }

    public static event Action OnSupabaseConnected;

    public enum TableType
    {
        Profile,
        Room,
        Reservation
    }
    public TextMeshProUGUI testTextBox;

    public const string SUPABASE_URL = "https://xozwpzdevpxfduhyyjpt.supabase.co";

    public const string SUPABASE_KEY = "sb_publishable_0k-mq65TqOs-drrYps0zUg_QAtfZ4wW";

    public static Client _supabase { get; private set; }

    public static Client supabase => _supabase;

    public int currentUserID;

    public bool isAdmin;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private async void Start()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        try
        {
            await Initialize();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    private static async Task Initialize()
    {
        Debug.Log("Initializing");
        if (_supabase != null) return;
        Client client = new Client(SUPABASE_URL, SUPABASE_KEY);
        await client.InitializeAsync();
        _supabase = client;
        OnSupabaseConnected?.Invoke();
    }

    public async Task<T> RetrieveByID<T>(int id) where T : BaseModel, IHasID, new()
    {
        var result = await _supabase
            .From<T>()
            .Where(x => x.id == id)
            .Single();

        return result;
    }

    public async Task<Profiles> RetrieveProfileByUsername(string username)
    {
        var result = await _supabase.From<Profiles>().Where(x => x.username == username).Single();
        return result;
    }

    private SupabaseReservationRepository ReservationRepository =>
        new SupabaseReservationRepository(_supabase);

    public Task<List<Reservations>> RetrieveReservations(DateTime start, DateTime end)
        => ReservationRepository.Retrieve(start, end);

    public Task<bool> CreateReservations(List<int> roomIDs, DateTime start, DateTime end,
        int groupID, string title, string notes)
        => ReservationRepository.Create(roomIDs, currentUserID, start, end, groupID, title, notes);

    public Task<bool> EditReservationGroup(int groupID, List<int> roomIDs, DateTime start, DateTime end)
        => ReservationRepository.Edit(groupID, currentUserID, roomIDs, start, end);

    public Task<bool> DeleteReservationGroup(int groupID)
        => ReservationRepository.Delete(groupID, currentUserID);

    public Task<List<Reservations>> GetReservationsForUser(int userID)
        => ReservationRepository.ForUser(userID, DateTime.Today);
}

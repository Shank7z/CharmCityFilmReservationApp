using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

public class UpcomingReservationsPage : MonoBehaviour
{
    public ReservationPopup reservationPopup;
    private int loadVersion;
    public Transform singleReservationPrefab;
    public Transform contentTransform;
    private async void OnEnable()
    {
        try
        {
            await Setup();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }
    private void OnDisable()
    {
        loadVersion++;
        ClearItems();
    }

    private void ClearItems()
    {
        foreach (Transform child in contentTransform)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    public async Task GetReservations()
    {
        int version = ++loadVersion;
        List<Reservations> reservations;
        try
        {
            reservations = await SupabaseFunctionality.Instance.GetReservationsForUser(
                SupabaseFunctionality.Instance.currentUserID);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            if (this != null && isActiveAndEnabled && version == loadVersion && ErrorPopupManager.Instance != null)
                ErrorPopupManager.Instance.CreatePopup("Could not load your reservations. Please try again.", "OK");
            return;
        }
        if (this == null || !isActiveAndEnabled || version != loadVersion) return;
        ClearItems();

        var reservationGroups = reservations.GroupBy(r => r.groupID);

        foreach (var group in reservationGroups)
        {
            Transform prefab = Instantiate(singleReservationPrefab,contentTransform);

            prefab.GetComponent<SingleReservation>().Setup(group.ToList());
        }
        RectTransform scrollBox = transform.GetChild(2).GetChild(0).GetComponent<RectTransform>();
        scrollBox.sizeDelta = new Vector2(scrollBox.sizeDelta.x, reservationGroups.Count() * singleReservationPrefab.GetComponent<RectTransform>().rect.height);
        Debug.LogWarning("New height is " + reservationGroups.Count() * singleReservationPrefab.GetComponent<RectTransform>().rect.height);
    }


    public async Task Setup()
    {
        await GetReservations();
    }


}

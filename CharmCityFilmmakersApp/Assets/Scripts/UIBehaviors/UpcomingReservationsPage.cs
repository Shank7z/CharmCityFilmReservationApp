using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UpcomingReservationsPage : MonoBehaviour
{
    public ReservationPopup reservationPopup;
    private int loadVersion;
    public Transform singleReservationPrefab;
    public Transform contentTransform;
    public GameObject statePanel;
    public TextMeshProUGUI stateTitle;
    public TextMeshProUGUI stateDescription;
    public GameObject retryButton;
    private void OnEnable()
    {
        _ = LoadSafely();
    }

    private async Task LoadSafely()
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

    private void ShowState(string title, string description, bool retry)
    {
        if (statePanel == null) return;
        statePanel.SetActive(true);
        stateTitle.text = title;
        stateDescription.text = description;
        retryButton.SetActive(retry);
    }

    public void RetryLoad()
    {
        _ = LoadSafely();
    }

    public async Task GetReservations()
    {
        int version = ++loadVersion;
        ShowState("Loading reservations", "Getting your upcoming bookings.", false);
        List<Reservations> reservations;
        try
        {
            reservations = await SupabaseFunctionality.Instance.GetReservationsForUser(
                SupabaseFunctionality.Instance.currentUserID);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            if (this != null && isActiveAndEnabled && version == loadVersion)
                ShowState("Couldn’t load reservations", "Check your connection and try again.", true);
            return;
        }
        if (this == null || !isActiveAndEnabled || version != loadVersion) return;
        ClearItems();
        if (statePanel != null) statePanel.SetActive(false);
        if (reservations.Count == 0)
            ShowState("No upcoming reservations", "Choose a date in the calendar to request a room.", false);

        var reservationGroups = reservations.GroupBy(r => r.groupID).ToList();

        foreach (var group in reservationGroups)
        {
            Transform prefab = Instantiate(singleReservationPrefab,contentTransform);

            prefab.GetComponent<SingleReservation>().Setup(group.ToList());
        }
        var scrollBox = (RectTransform)contentTransform;
        var layout = contentTransform.GetComponent<VerticalLayoutGroup>();
        float spacing = 0;
        float padding = 0;
        if (layout != null)
        {
            layout.spacing = CcfUiStyle.CardSpacing;
            spacing = layout.spacing;
            padding = layout.padding.top + layout.padding.bottom;
        }
        float cardHeight = ((RectTransform)singleReservationPrefab).rect.height;
        float height = padding + reservationGroups.Count * cardHeight + Mathf.Max(0, reservationGroups.Count - 1) * spacing;
        scrollBox.sizeDelta = new Vector2(scrollBox.sizeDelta.x, height);
    }


    public async Task Setup()
    {
        await GetReservations();
    }


}

using System;
using UnityEngine;
using System.Collections;
using TMPro;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine.UI;
// need title and notes
public class ReservationPopup : MonoBehaviour
{
    public bool editing = false;
    public int editingGroupID;
    public static ReservationPopup Instance;
    [SerializeField] private DayArgs info;
    [SerializeField] private Transform reservationBarHolder;
    [SerializeField] private Transform reservationBarPrefab;
    [SerializeField] private Transform ErrorPopup;
    public TextMeshProUGUI dateText;
    public RoomSelector selector;
    public DropdownMenu startDate;
    public DropdownMenu endDate;
    public DropdownMenu startTime;
    public DropdownMenu endTime;
    public DropdownMenu repetition;

    public TMP_InputField titleBox;
    public TMP_InputField notesBox;

    public List<Color> roomColors;

    private CcfPopupTransition transition;
    private CcfPopupTransition conflictTransition;
    private bool submissionInProgress;
    public float fadeSpeed;

    public DateTime start;
    public DateTime end;

    private void Awake()
    {
        if (roomColors == null) roomColors = new List<Color>();
        roomColors.Clear();
        for (int id = 1; id <= CcfUiStyle.RoomCount; id++) roomColors.Add(CcfUiStyle.Room(id));
        startDate.ConfigureMobilePicker(ReservationPickerKind.Date);
        endDate.ConfigureMobilePicker(ReservationPickerKind.Date);
        startTime.ConfigureMobilePicker(ReservationPickerKind.Time);
        endTime.ConfigureMobilePicker(ReservationPickerKind.Time);
        repetition.ConfigureMobilePicker(ReservationPickerKind.Repeat);
        CcfDialogStyle.PrepareConflict(ErrorPopup, transform);
        conflictTransition = CcfPopupTransition.For(ErrorPopup.gameObject, ErrorPopup.GetComponent<Image>());
        conflictTransition.ResetHidden();
        ErrorPopup.gameObject.SetActive(false);
        transition = CcfPopupTransition.For(gameObject, transform.Find("Blocker")?.GetComponent<Image>());
    }

    public void Setup(DayArgs da)
    {
        this.info = da;
        dateText.text = info.date.ToString("D");
        StartCoroutine(SetDropdownValuesDelay());
        SetupDisplay();
        StartFade(true);
    }

    public void ToggleErrorPopup(bool b)
    {
        if (b)
        {
            CcfDialogStyle.PrepareConflict(ErrorPopup, transform);
            ErrorPopup.gameObject.SetActive(true);
            conflictTransition.Show();
        }
        else if (ErrorPopup.gameObject.activeSelf)
            conflictTransition.Hide(() => ErrorPopup.gameObject.SetActive(false));
    }
    private void SetupDisplay()
    {

        DateTime dayStart = info.date;
        DateTime dayEnd = dayStart.AddDays(1);
        if (info.reservationList.Count == 0) return;

        Canvas.ForceUpdateCanvases();
        RectTransform holderRect = reservationBarHolder.GetComponent<RectTransform>();
        LayoutRebuilder.ForceRebuildLayoutImmediate(holderRect);
        int totalWidth = (int)holderRect.rect.width;

        foreach (Reservations r in info.reservationList)
        {
            if (r.endTime <= dayStart || r.startTime >= dayEnd ||
                !r.roomID.HasValue || r.roomID.Value < 1 || r.roomID.Value > roomColors.Count)
                continue;

            int anchoredX = (totalWidth / 5) * ((int)r.roomID - 1);

            DateTime displayStart = r.startTime > dayStart
                ? r.startTime
                : dayStart;

            DateTime displayEnd = r.endTime < dayEnd
                ? r.endTime
                : dayEnd;

            float startHour = (float)(displayStart - dayStart).TotalHours;
            float duration = (float)(displayEnd - displayStart).TotalHours;

            Transform temp = Instantiate(
                reservationBarPrefab,
                reservationBarHolder
            );

            temp.GetComponent<Image>().color =
                roomColors[(int)r.roomID - 1];

            RectTransform tempRect =
                temp.GetComponent<RectTransform>();

            tempRect.anchoredPosition = new Vector2(
                anchoredX,
                (-startHour * 100) - 1
            );

            tempRect.sizeDelta = new Vector2(
                tempRect.rect.width,
                (duration * 100) - 2
            );
        }
    }
    private static void SetDateValues(DropdownMenu dropdown, DateTime value)
    {
        dropdown.dropdowns[0].SetDropDownValue(value.Month.ToString());
        dropdown.dropdowns[1].SetDropDownValue(value.Day.ToString());
        dropdown.dropdowns[2].SetDropDownValue(value.Year.ToString());
    }

    private static void SetTimeValues(DropdownMenu dropdown, DateTime value)
    {
        int hour = value.Hour % 12;
        dropdown.dropdowns[0].SetDropDownValue((hour == 0 ? 12 : hour).ToString());
        dropdown.dropdowns[1].SetDropDownValue(value.Minute.ToString("00"));
        dropdown.dropdowns[2].SetDropDownValue(value.Hour < 12 ? "am" : "pm");
    }
    private void Start()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void UpdateTimes()
    {
        DateTime defaultStart = info.date.Date.AddHours(DateTime.Now.Hour + 1);
        DateTime defaultEnd = defaultStart.AddHours(1);
        SetDateValues(startDate, defaultStart);
        SetTimeValues(startTime, defaultStart);
        SetDateValues(endDate, defaultEnd);
        SetTimeValues(endTime, defaultEnd);
        repetition.dropdowns[0].SetDropDownValue("Does not repeat");
    }

    public void Close()
    {
        editing = false;
        Refresh();
        Debug.Log("Attempting to close");
        StartFade(false);
    }

    private async Task Refresh()
    {
        Debug.Log("Refreshing");
        await CalendarManager.Instance.RefreshCalendar();
    }

    public void StartFade(bool alphaIncrease)
    {
        if (alphaIncrease) transition.Show();
        else transition.Hide(FinishClosing);
    }

    private void FinishClosing()
    {
        if (ErrorPopup.gameObject.activeSelf)
        {
            conflictTransition.ResetHidden();
            ErrorPopup.gameObject.SetActive(false);
        }
        titleBox.text = string.Empty;
        notesBox.text = string.Empty;
        foreach (Transform t in reservationBarHolder)
            Destroy(t.gameObject);
        gameObject.SetActive(false);
    }
    public void SubmitReservations()
    {
        Debug.Log("Button clicked");
        _ = AttemptCreateReservations();

    }
    public async Task AttemptCreateReservations()
    {
        if (submissionInProgress) return;
        List<int> selectedRoomIDs = new();
        for (int x = 0; x < selector.roomButtons.Length; x++)
        {
            if (selector.roomButtons[x].isOn)
            {
                selectedRoomIDs.Add(selector.roomButtons[x].GetComponent<RoomID>().roomID);
            }
        }

        Debug.Log("Acquired room ids");

        if (selectedRoomIDs.Count == 0)
        {
            Debug.Log("Select at least one room.");
            ErrorPopupManager.Instance.CreatePopup("Select at least 1 room to reserve", "OK");
            return;
        }

        if (string.IsNullOrWhiteSpace(titleBox.text))
        {
            ErrorPopupManager.Instance.CreatePopup("Title required", "OK");
            return;
        }

        ReservationRepeat repeat = GetRepeat(repetition.GetString());

        Debug.Log("Acquiring dateTimes");
        try
        {
            start = CombineDateAndTime(startDate, startTime);
            end = CombineDateAndTime(endDate, endTime);
        }
        catch (ArgumentException)
        {
            ErrorPopupManager.Instance.CreatePopup("Choose a valid date and time.", "OK");
            return;
        }
        catch (FormatException)
        {
            ErrorPopupManager.Instance.CreatePopup("Choose a valid date and time.", "OK");
            return;
        }

        if (end <= start)
        {
            ErrorPopupManager.Instance.CreatePopup("End date/time must be after start.", "OK");
            Debug.Log("Invalid end date/time");
            return;
        }

        if (end < DateTime.Now || start < DateTime.Now)
        {
            ErrorPopupManager.Instance.CreatePopup("Cannot create reservation in the past.", "OK");
            return;
        }
        Debug.Log("Start: " + start.ToString("yyyy-MM-dd HH:mm:ss"));
        Debug.Log("End:   " + end.ToString("yyyy-MM-dd HH:mm:ss"));
        Debug.Log("Duration: " + (end - start).TotalHours + " hours");
        Debug.Log("Start: " + start.ToString("f") + " - " + end.ToString("f"));
        int groupID = editing
            ? editingGroupID
            : SupabaseFunctionality.Instance.currentUserID * 10000000 + UnityEngine.Random.Range(0, 9999999);
        submissionInProgress = true;
        ReservationSubmissionResult result;
        try
        {
            result = await ReservationSubmission.Submit(
                SupabaseFunctionality.Instance, selectedRoomIDs, start, end, groupID,
                titleBox.text ?? string.Empty, notesBox.text ?? string.Empty, repeat, editing);
        }
        finally
        {
            submissionInProgress = false;
        }

        if (this == null) return;
        if (result.Error != null) Debug.LogException(result.Error);
        if (result.Succeeded)
        {
            Close();
        }
        else if (result.CompletedOccurrences > 0 || result.Error != null)
        {
            Close();
            string message = result.CompletedOccurrences > 0
                ? $"Saved {result.CompletedOccurrences} occurrence(s). Check your reservations before trying again."
                : "Could not confirm the reservation. Check your reservations before trying again.";
            ErrorPopupManager.Instance.CreatePopup(message, "OK");
        }
        else
        {
            ToggleErrorPopup(true);
        }
    }

    private static ReservationRepeat GetRepeat(string value)
    {
        switch (value)
        {
            case "Repeats weekly": return ReservationRepeat.Weekly;
            case "Repeats monthly": return ReservationRepeat.Monthly;
            default: return ReservationRepeat.None;
        }
    }
    private static DateTime CombineDateAndTime(DropdownMenu date, DropdownMenu time)
    {
        DateTime selectedDate = date.GetDate();
        DateTime selectedTime = time.GetTime();
        return selectedDate.Date.AddHours(selectedTime.Hour).AddMinutes(selectedTime.Minute);
    }
    private IEnumerator SetDropdownValuesDelay()
    {
        yield return new WaitForSeconds(.1f);
        UpdateTimes();
        if (!SupabaseFunctionality.Instance.isAdmin)
        {
            repetition.gameObject.SetActive(false);
        }
    }
}


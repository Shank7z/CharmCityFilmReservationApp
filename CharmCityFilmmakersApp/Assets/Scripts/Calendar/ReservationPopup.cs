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

    private Coroutine fadeCoroutine;
    private bool submissionInProgress;
    public float fadeSpeed;

    public DateTime start;
    public DateTime end;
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
        ErrorPopup.gameObject.SetActive(b);
    }

    private void SetupDisplay()
    {

        DateTime dayStart = info.date;
        DateTime dayEnd = dayStart.AddDays(1);

        foreach (Reservations r in info.reservationList)
        {
            if (r.endTime <= dayStart || r.startTime >= dayEnd)
                continue;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                reservationBarHolder.GetComponent<RectTransform>()
            );
            int totalWidth = (int)reservationBarHolder
                .GetComponent<RectTransform>().rect.width;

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
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
        fadeCoroutine = StartCoroutine(Fade(alphaIncrease));
    }



    public IEnumerator Fade(bool alphaIncrease)
    {
        float change = alphaIncrease ? 1f : -1f;
        float target = alphaIncrease ? 1f : 0f;

        CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
        while (canvasGroup.alpha != target)
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, target, fadeSpeed * Time.deltaTime);
            yield return null;
        }
        if (!alphaIncrease)
        {
            titleBox.text = string.Empty;
            notesBox.text = string.Empty;
            Debug.Log("VALUE: " + titleBox.text);
            Debug.Log("VALUE: " + notesBox.text);
            gameObject.SetActive(false);
            foreach (Transform t in reservationBarHolder)
            {
                Destroy(t.gameObject);
            }
            ToggleErrorPopup(false);
        }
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

        int recurrenceAmount = 1;
        int interval = 0;
        if (repetition.GetString() == "Repeats weekly")
        {
            recurrenceAmount = 104;
            interval = 1;
        }
        else if (repetition.GetString() == "Repeats monthly")
        {
            recurrenceAmount = 24;
            interval = 2;
        }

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
        int completed = 0;
        bool success = false;
        bool requestFailed = false;
        submissionInProgress = true;
        try
        {
            if (!editing)
            {
                DateTime occurrenceStart = start;
                DateTime occurrenceEnd = end;
                string title = titleBox.text ?? string.Empty;
                string notes = notesBox.text ?? string.Empty;
                for (int x = 0; x < recurrenceAmount; x++)
                {
                    success = await SupabaseFunctionality.Instance.CreateReservations(
                        selectedRoomIDs, occurrenceStart, occurrenceEnd, groupID, title, notes);
                    if (!success) break;
                    completed++;
                    if (x + 1 == recurrenceAmount) break;
                    if (interval == 1)
                    {
                        occurrenceStart = occurrenceStart.AddDays(7);
                        occurrenceEnd = occurrenceEnd.AddDays(7);
                    }
                    else if (interval == 2)
                    {
                        occurrenceStart = occurrenceStart.AddMonths(1);
                        occurrenceEnd = occurrenceEnd.AddMonths(1);
                    }
                }
            }
            else
            {
                success = await SupabaseFunctionality.Instance.EditReservationGroup(
                    groupID, selectedRoomIDs, start, end);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            requestFailed = true;
            success = false;
        }
        finally
        {
            submissionInProgress = false;
        }

        if (success)
        {
            Close();
        }
        else if (completed > 0 || requestFailed)
        {
            Close();
            string message = completed > 0
                ? $"Saved {completed} occurrence(s). Check your reservations before trying again."
                : "Could not confirm the reservation. Check your reservations before trying again.";
            ErrorPopupManager.Instance.CreatePopup(message, "OK");
        }
        else
        {
            ToggleErrorPopup(true);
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

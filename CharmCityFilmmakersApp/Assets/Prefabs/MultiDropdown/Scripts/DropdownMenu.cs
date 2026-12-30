using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum DropdownType
{
    String,
    Float,
    Vector3,
    Date,
    Time,
}

public enum ReservationPickerKind { Date, Time, Repeat }

public class DropdownMenu : MonoBehaviour
{
    [Header("References")]
    public List<Dropdown> dropdowns;
    public Transform dropdownFolder;
    public Button openDropdownButton;
    public TextMeshProUGUI displayText;
    public Transform dropdownPrefab;
    public Transform closeArea;

    [Header("Dropdown Options")]
    public DropdownType preset;
    public List<DropdownBuilder> dropdownBuilders;
    public Vector2 dropdownDimensions;
    public bool dropdownGoesDown;
    public string displayFormat;
    public float dropdownFadeSpeed;


    private bool isOpen;
    private bool mobilePicker;
    private ReservationPickerKind pickerKind;
    private MobileReservationPicker activePicker;
    private InlineRepeatDropdown repeatDropdown;
    [SerializeField] private string finalDisplayText;

    public int TotalDropdowns => dropdowns.Count;

    private void Start()
    {
        if (mobilePicker)
        {
            InitializeMobileValues();
            return;
        }
        isOpen = dropdownFolder.gameObject.activeSelf;
        SetText(displayFormat);
        CreateDropdowns();
        dropdownFolder.GetComponent<RectTransform>().sizeDelta = new Vector2(0, dropdownDimensions.y);
        GetComponent<RectTransform>().sizeDelta = dropdownDimensions;
        UpdateText();
    }

    public void ConfigureMobilePicker(ReservationPickerKind kind)
    {
        mobilePicker = true;
        pickerKind = kind;
    }

    private void InitializeMobileValues()
    {
        dropdownFolder.gameObject.SetActive(false);
        closeArea.gameObject.SetActive(false);
        dropdowns.Clear();
        DateTime now = DateTime.Now;
        string[] values = pickerKind == ReservationPickerKind.Date
            ? new[] { now.Month.ToString(), now.Day.ToString(), now.Year.ToString() }
            : pickerKind == ReservationPickerKind.Time
                ? new[] { (now.Hour % 12 == 0 ? 12 : now.Hour % 12).ToString(), now.Minute.ToString("00"), now.Hour < 12 ? "am" : "pm" }
                : new[] { "Does not repeat" };
        foreach (string value in values)
        {
            var holder = new GameObject("Picker value");
            holder.transform.SetParent(transform, false);
            holder.SetActive(false);
            var dropdown = holder.AddComponent<Dropdown>();
            dropdown.Create(this);
            dropdowns.Add(dropdown);
            dropdown.SetDropDownValue(value);
        }
        displayText.alignment = TextAlignmentOptions.MidlineLeft;
        MobileReservationPicker.AddChevron((RectTransform)openDropdownButton.transform);
        UpdateText();
    }

    public string GetString()
    {
        string finalValue = string.Empty;
        for(int x=0; x<dropdowns.Count; x++)
        {
            finalValue = finalValue + dropdowns[x].Value;
        }
        return finalValue;
    }

    public float GetFloat(bool combined)
    {
        float finalValue = 0;

        for(int x=0;x<dropdowns.Count; x++)
        {
            if (combined) finalValue += int.Parse(dropdowns[x].Value);
            else
            {
                int multiplier = (int)Mathf.Pow(10, dropdowns.Count-x);
                finalValue += int.Parse(dropdowns[x].Value) * multiplier;
            }
        }
        return finalValue;
    }

    public Vector3 GetVector3()
    {
        if (dropdowns.Count > 2) return new Vector3(float.Parse(dropdowns[0].Value), float.Parse(dropdowns[1].Value), float.Parse(dropdowns[2].Value));
        else if (dropdowns.Count > 1) return new Vector2(float.Parse(dropdowns[0].Value), float.Parse(dropdowns[1].Value));
        else return Vector3.zero;
    }

    public DateTime GetDate()
    {
        return new DateTime(int.Parse(dropdowns[2].Value), int.Parse(dropdowns[0].Value), int.Parse(dropdowns[1].Value));
    }

    public DateTime GetTime()
    {
        int hour = int.Parse(dropdowns[0].Value);
        int minute = int.Parse(dropdowns[1].Value);
        if (hour < 1 || hour > 12)
            throw new ArgumentOutOfRangeException(nameof(hour));
        hour %= 12;
        if (dropdowns[2].Value == "pm") hour += 12;
        return new DateTime(1, 1, 1, hour, minute, 0);
    }



    public void UpdateText()
    {
        if (mobilePicker)
        {
            if (displayText == null || dropdowns.Count == 0) return;
            try
            {
                if (pickerKind == ReservationPickerKind.Date && dropdowns.Count == 3)
                    displayText.text = GetDate().ToString("MMM d, yyyy");
                else if (pickerKind == ReservationPickerKind.Time && dropdowns.Count == 3)
                    displayText.text = GetTime().ToString("h:mm tt");
                else if (pickerKind == ReservationPickerKind.Repeat) displayText.text = GetString();
            }
            catch (ArgumentException) { } // A multi-part value may be temporarily incomplete.
            catch (FormatException) { }
            return;
        }
        finalDisplayText = displayFormat;
        for (int x = 0; x < dropdowns.Count; x++)
        {
            if (x > dropdowns.Count) continue;
            int index = finalDisplayText.IndexOf($"{x}*");
            if (index < 0) continue;
            finalDisplayText = finalDisplayText.Remove(index, 2).Insert(index, dropdowns[x].Value);
            Debug.Log("Updated button text with value: " + dropdowns[x].Value + " in position: " + x
                + "\n" + "String index was " + index);
        }
        displayText.text = finalDisplayText;
    }   

    public void SetText(string s)
    {
        displayText.text = s;
    }

    public void ToggleDropdown()
    {
        if (mobilePicker)
        {
            if (pickerKind == ReservationPickerKind.Repeat)
            {
                if (repeatDropdown == null) repeatDropdown = InlineRepeatDropdown.Open(this);
                else repeatDropdown.Close();
                return;
            }
            if (activePicker == null) activePicker = MobileReservationPicker.Open(this, pickerKind);
            else activePicker.Close();
            return;
        }
        StartFade(!isOpen);
        closeArea.gameObject.SetActive(isOpen);
    }

    private void OnDisable()
    {
        if (activePicker != null) activePicker.Close();
        if (repeatDropdown != null) repeatDropdown.Close();
    }

    public void RepeatDropdownClosed(InlineRepeatDropdown dropdown)
    {
        if (repeatDropdown == dropdown) repeatDropdown = null;
    }

    public void PickerClosed(MobileReservationPicker picker)
    {
        if (activePicker == picker) activePicker = null;
    }

    public void SetPickerDate(DateTime date)
    {
        dropdowns[0].SetDropDownValue(date.Month.ToString());
        dropdowns[1].SetDropDownValue(date.Day.ToString());
        dropdowns[2].SetDropDownValue(date.Year.ToString());
    }

    public void SetPickerTime(int hour24, int minute)
    {
        dropdowns[0].SetDropDownValue((hour24 % 12 == 0 ? 12 : hour24 % 12).ToString());
        dropdowns[1].SetDropDownValue(minute.ToString("00"));
        dropdowns[2].SetDropDownValue(hour24 < 12 ? "am" : "pm");
    }

    public void SetPickerRepeat(string value) => dropdowns[0].SetDropDownValue(value);

    private void CreateDropdowns()
    {
        for (int x = 0; x< dropdownBuilders.Count; x++)
        {
            dropdowns.Add(Instantiate(dropdownPrefab, dropdownFolder).GetComponent<Dropdown>());
            dropdowns[x].Setup(this, dropdownBuilders[x]);
        }
    }

    public void StartFade(bool alphaIncrease)
    {
        isOpen = alphaIncrease;
        var group = dropdownFolder.GetComponent<CanvasGroup>();
        group.alpha = 1;
        group.interactable = isOpen;
        group.blocksRaycasts = isOpen;
        dropdownFolder.gameObject.SetActive(isOpen);
    }
}

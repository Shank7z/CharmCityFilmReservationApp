using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;

using UnityEngine;
using UnityEngine.TestTools;

public class CalendarMonthPickerTests
{
    [UnityTest]
    public IEnumerator YearSelectionChangesDisplayedMonths()
    {
        var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
        var pageObject = new GameObject("Month page", typeof(RectTransform));
        pageObject.transform.SetParent(canvas.transform, false);
        var pageType = Type.GetType("SingleMonthPage, Assembly-CSharp", true);
        var page = pageObject.AddComponent(pageType);
        var labelObject = new GameObject("Month label", typeof(RectTransform));
        labelObject.transform.SetParent(pageObject.transform, false);
        var label = labelObject.AddComponent(Type.GetType("TMPro.TextMeshProUGUI, Unity.TextMeshPro", true));
        pageType.GetField("monthText").SetValue(page, label);
        pageType.GetMethod("SetDateTime").Invoke(page, new object[] { new DateTime(2026, 12, 1) });

        var pickerType = Type.GetType("CalendarMonthPicker, Assembly-CSharp", true);
        pickerType.GetMethod("Open").Invoke(null, new[] { page });
        var picker = canvas.GetComponentInChildren(pickerType);
        Assert.That(picker, Is.Not.Null);
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        pickerType.GetMethod("ToggleYearSelection", flags).Invoke(picker, null);
        pickerType.GetMethod("ChangeYear", flags).Invoke(picker, new object[] { 1 });
        int first = (int)pickerType.GetField("firstYear", flags).GetValue(picker);
        pickerType.GetMethod("ChooseCell", flags).Invoke(picker, new object[] { 3 });
        Assert.That(pickerType.GetField("year", flags).GetValue(picker), Is.EqualTo(first + 2));
        Assert.That(pickerType.GetField("selectingYear", flags).GetValue(picker), Is.False);
        UnityEngine.Object.Destroy(canvas);
        yield return null;
    }
}


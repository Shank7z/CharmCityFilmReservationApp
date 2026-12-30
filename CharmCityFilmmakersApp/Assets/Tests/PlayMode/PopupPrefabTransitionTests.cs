#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class PopupPrefabTransitionTests
{
    [UnityTest]
    public IEnumerator RepeatDropdownStaysInsideReservationPopup()
    {
        var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ReservationPopup.prefab");
        var form = UnityEngine.Object.Instantiate(prefab, canvas.transform);
        yield return null;
        var formType = Type.GetType("ReservationPopup, Assembly-CSharp", true);
        var repeat = (Component)formType.GetField("repetition").GetValue(form.GetComponent(formType));
        var area = (RectTransform)form.transform.Find("PopupArea");
        // Batch mode can report a tiny screen without the scene's canvas scaler.
        area.anchorMin = area.anchorMax = new Vector2(.5f, .5f);
        area.sizeDelta = new Vector2(1000, 1370);
        area.anchoredPosition = Vector2.zero;
        repeat.GetType().GetMethod("ToggleDropdown").Invoke(repeat, null);
        var options = (RectTransform)area.Find("Repeat options/Options");
        Assert.That(options, Is.Not.Null);
        var corners = new Vector3[4];
        options.GetWorldCorners(corners);
        foreach (var corner in corners)
            Assert.That(area.rect.Contains((Vector2)area.InverseTransformPoint(corner)), Is.True,
                $"Option corner {area.InverseTransformPoint(corner)} outside {area.rect}");
        var weekly = options.Find("Repeats weekly").GetComponent<Button>();
        weekly.onClick.Invoke();
        Assert.That(repeat.GetType().GetMethod("GetString").Invoke(repeat, null), Is.EqualTo("Repeats weekly"));
        Assert.That(area.Find("Repeat options").gameObject.activeSelf, Is.False);
        UnityEngine.Object.Destroy(canvas);
    }

    [UnityTest]
    public IEnumerator ReservationControlsKeepTheirPrefabOffsets()
    {
        var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ReservationPopup.prefab");
        var form = UnityEngine.Object.Instantiate(prefab, canvas.transform);
        yield return null;

        var formType = Type.GetType("ReservationPopup, Assembly-CSharp", true);
        var repeatField = formType.GetField("repetition");
        var originalRepeat = (Component)repeatField.GetValue(prefab.GetComponent(formType));
        var runtimeRepeat = (Component)repeatField.GetValue(form.GetComponent(formType));
        var buttonField = originalRepeat.GetType().GetField("openDropdownButton");
        var originalButton = (Component)buttonField.GetValue(originalRepeat);
        var runtimeButton = (Component)buttonField.GetValue(runtimeRepeat);
        void Check(RectTransform original, RectTransform runtime)
        {
            Assert.That(Vector2.Distance(original.offsetMin, runtime.offsetMin), Is.LessThan(.01f));
            Assert.That(Vector2.Distance(original.offsetMax, runtime.offsetMax), Is.LessThan(.01f));
        }
        Check((RectTransform)prefab.transform.Find("PopupArea/TopBar/RoomPicker"),
            (RectTransform)form.transform.Find("PopupArea/TopBar/RoomPicker"));
        Check((RectTransform)originalRepeat.transform, (RectTransform)runtimeRepeat.transform);
        Check((RectTransform)originalButton.transform, (RectTransform)runtimeButton.transform);
        UnityEngine.Object.Destroy(canvas);
    }

    [UnityTest]
    public IEnumerator ValidationAndConflictDialogsAnimate()
    {
        var canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
        var validationPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ErrorPopups/ErrorPanel.prefab");
        var reservationPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ReservationPopup.prefab");
        var error = UnityEngine.Object.Instantiate(validationPrefab, canvas.transform);
        var errorType = Type.GetType("ErrorPopup, Assembly-CSharp", true);
        var component = error.GetComponent(errorType);
        errorType.GetMethod("Setup").Invoke(component, new object[] { Vector2.zero, "Title required", "OK" });
        yield return new WaitForSecondsRealtime(.4f);
        errorType.GetMethod("ClosePopup").Invoke(component, null);
        yield return new WaitForSecondsRealtime(.4f);
        Assert.That(error == null, Is.True);
        var form = UnityEngine.Object.Instantiate(reservationPrefab, canvas.transform);
        var formType = Type.GetType("ReservationPopup, Assembly-CSharp", true);
        var reservation = form.GetComponent(formType);
        formType.GetMethod("StartFade").Invoke(reservation, new object[] { true });
        yield return new WaitForSecondsRealtime(.4f);
        formType.GetMethod("ToggleErrorPopup").Invoke(reservation, new object[] { true });
        var overlay = form.transform.Find("FullErrorPanel").gameObject;
        Assert.That(overlay.activeSelf, Is.True);
        yield return new WaitForSecondsRealtime(.4f);
        formType.GetMethod("ToggleErrorPopup").Invoke(reservation, new object[] { false });
        Assert.That(overlay.activeSelf, Is.False);
        yield return new WaitForSecondsRealtime(.4f);
        Assert.That(overlay.activeSelf, Is.False);
        UnityEngine.Object.Destroy(canvas);
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public class PopupPrefabTransitionTests
{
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

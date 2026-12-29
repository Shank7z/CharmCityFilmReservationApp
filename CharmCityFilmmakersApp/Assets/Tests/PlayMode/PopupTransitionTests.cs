using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UI;
using UnityEngine.TestTools;

public class PopupTransitionTests
{
    [UnityTest]
    public IEnumerator PopupShowsAndHidesImmediately()
    {
        var root = new GameObject("Dialog", typeof(RectTransform));
        var shade = new GameObject("Scrim", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        shade.transform.SetParent(root.transform, false);
        shade.color = new Color(0, 0, 0, .7f);
        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root.transform, false);
        Type type = Type.GetType("CcfPopupTransition, Assembly-CSharp", true);
        object fade = type.GetMethod("For").Invoke(null, new object[] { root, shade });
        var input = root.GetComponent<CanvasGroup>();
        var content = panel.GetComponent<Image>().canvasRenderer;
        type.GetMethod("Show").Invoke(fade, null);
        Assert.That(content.GetAlpha(), Is.EqualTo(1).Within(.01));
        Assert.That(shade.color.a, Is.EqualTo(.7f).Within(.01));
        Assert.That(input.interactable, Is.True);
        bool closed = false;
        type.GetMethod("Hide").Invoke(fade, new object[] { new Action(() => closed = true) });
        Assert.That(input.interactable, Is.False);
        Assert.That(closed, Is.True);
        UnityEngine.Object.Destroy(root);
        yield return null;
    }
}


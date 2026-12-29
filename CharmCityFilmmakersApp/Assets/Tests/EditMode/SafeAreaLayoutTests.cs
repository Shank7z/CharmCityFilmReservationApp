using NUnit.Framework;
using UnityEngine;
using System;

public class SafeAreaLayoutTests
{
    private static T Invoke<T>(string method, params object[] args)
    {
        var type = Type.GetType("CcfSafeAreaLayout, Assembly-CSharp", true);
        return (T)type.GetMethod(method).Invoke(null, args);
    }

    [Test]
    public void IphoneInsetsAreNormalized()
    {
        Rect safe = Invoke<Rect>("NormalizedSafeArea", new Rect(0, 102, 1170, 2304), new Vector2Int(1170, 2532));
        Assert.That(safe.yMin, Is.EqualTo(102f / 2532).Within(.0001f));
        Assert.That(safe.yMax, Is.EqualTo(2406f / 2532).Within(.0001f));
        Assert.That(safe.width, Is.EqualTo(1).Within(.0001f));
    }

    [Test]
    public void InvalidResolutionFallsBackToFullScreen()
    {
        Assert.That(Invoke<Rect>("NormalizedSafeArea", Rect.zero, Vector2Int.zero), Is.EqualTo(new Rect(0, 0, 1, 1)));
    }

    [Test]
    public void PopupFitsAvailableSpaceAndIsCappedOnTablets()
    {
        Assert.That(Invoke<Vector2>("PopupSize", new Vector2(800, 1400)), Is.EqualTo(new Vector2(752, 1352)));
        Assert.That(Invoke<Vector2>("PopupSize", new Vector2(1800, 2300)), Is.EqualTo(new Vector2(1000, 1800)));
        Assert.That(Invoke<Vector2>("PopupSize", new Vector2(20, 20)), Is.EqualTo(Vector2.zero));
    }
}

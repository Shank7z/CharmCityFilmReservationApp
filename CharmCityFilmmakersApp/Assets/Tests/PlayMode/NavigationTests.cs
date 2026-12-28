using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class NavigationTests
{
    private GameObject root;

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (root != null) UnityEngine.Object.Destroy(root);
        yield return null;
    }

    [UnityTest]
    public IEnumerator LatestRequestWinsAndScreensRemainExclusive()
    {
        Type controllerType = Type.GetType("AppController, Assembly-CSharp", true);
        Type screenType = Type.GetType("Screens, Assembly-CSharp", true);
        root = new GameObject("Navigation test");
        root.SetActive(false);
        Component controller = root.AddComponent(controllerType);
        Transform MakeScreen(string name, bool active)
        {
            GameObject screen = new GameObject(name);
            screen.transform.SetParent(root.transform);
            screen.SetActive(active);
            return screen.transform;
        }
        Transform login = MakeScreen("Login", true);
        Transform calendar = MakeScreen("Calendar", false);
        Transform loading = MakeScreen("Loading", false);
        loading.gameObject.AddComponent<CanvasGroup>().alpha = 0;
        controllerType.GetField("loginScreen").SetValue(controller, login);
        controllerType.GetField("calendarScreen").SetValue(controller, calendar);
        controllerType.GetField("loadingScreen").SetValue(controller, loading);
        root.SetActive(true);
        yield return null;

        MethodInfo change = controllerType.GetMethod("ChangeScreen");
        object loginValue = Enum.Parse(screenType, "Login");
        object calendarValue = Enum.Parse(screenType, "Calendar");
        change.Invoke(controller, new[] { calendarValue });
        change.Invoke(controller, new[] { loginValue });
        float deadline = Time.realtimeSinceStartup + 10;
        while (!loading.gameObject.activeSelf && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(loading.gameObject.activeSelf, Is.True);
        while (loading.gameObject.activeSelf && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(loading.gameObject.activeSelf, Is.False);
        Assert.That(login.gameObject.activeSelf, Is.True);
        Assert.That(calendar.gameObject.activeSelf, Is.False);

        change.Invoke(controller, new[] { calendarValue });
        deadline = Time.realtimeSinceStartup + 10;
        while ((loading.gameObject.activeSelf || !calendar.gameObject.activeSelf) && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(calendar.gameObject.activeSelf, Is.True);
        Assert.That(login.gameObject.activeSelf, Is.False);
        Assert.That(loading.gameObject.activeSelf, Is.False);
    }
}

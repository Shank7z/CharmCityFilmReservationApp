using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class CalendarLayoutTests
{
    private GameObject gridObject;

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (gridObject != null) UnityEngine.Object.Destroy(gridObject);
        yield return null;
    }

    [UnityTest]
    public IEnumerator GridReflowsWhenWidthChanges()
    {
        gridObject = new GameObject("Grid resize test", typeof(RectTransform), typeof(GridLayoutGroup));
        var rect = gridObject.GetComponent<RectTransform>();
        var grid = gridObject.GetComponent<GridLayoutGroup>();
        grid.padding = new RectOffset(0, 0, 0, 0);
        grid.spacing = Vector2.zero;
        rect.sizeDelta = new Vector2(700, 400);
        gridObject.AddComponent(Type.GetType("AdaptiveCalendarGrid, Assembly-CSharp", true));
        yield return null;
        yield return null;
        Assert.That(grid.cellSize.x, Is.EqualTo(100).Within(0.1f));
        Assert.That(grid.cellSize.y, Is.EqualTo(400f / 6).Within(0.1f));

        rect.sizeDelta = new Vector2(350, 600);
        yield return null;
        yield return null;
        Assert.That(grid.cellSize.x, Is.EqualTo(50).Within(0.1f));
        Assert.That(grid.cellSize.y, Is.EqualTo(100).Within(0.1f));
    }
}

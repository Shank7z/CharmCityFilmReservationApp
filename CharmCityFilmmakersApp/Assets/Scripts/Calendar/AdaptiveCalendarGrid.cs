using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(GridLayoutGroup))]
public class AdaptiveCalendarGrid : MonoBehaviour
{
    private GridLayoutGroup grid;
    private RectTransform rect;
    private Coroutine pendingResize;
    private float lastWidth = -1f;
    private float lastHeight = -1f;

    private void Awake()
    {
        grid = GetComponent<GridLayoutGroup>();
        rect = GetComponent<RectTransform>();
    }

    private void OnEnable()
    {
        QueueResize();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (isActiveAndEnabled && rect != null &&
            (!Mathf.Approximately(rect.rect.width, lastWidth) || !Mathf.Approximately(rect.rect.height, lastHeight)))
            QueueResize();
    }

    private void OnDisable()
    {
        if (pendingResize != null) StopCoroutine(pendingResize);
        pendingResize = null;
    }

    private void QueueResize()
    {
        if (pendingResize == null) pendingResize = StartCoroutine(ResizeNextFrame());
    }

    private IEnumerator ResizeNextFrame()
    {
        yield return null;
        pendingResize = null;
        if (grid == null || rect == null) yield break;
        float width = rect.rect.width;
        float height = rect.rect.height;
        if (width <= 0 || height <= 0 ||
            (Mathf.Approximately(width, lastWidth) && Mathf.Approximately(height, lastHeight))) yield break;
        lastWidth = width;
        lastHeight = height;
        float availableWidth = width - grid.padding.left - grid.padding.right - grid.spacing.x * 6;
        float availableHeight = height - grid.padding.top - grid.padding.bottom - grid.spacing.y * 5;
        grid.cellSize = new Vector2(Mathf.Max(0, availableWidth / 7f), Mathf.Max(0, availableHeight / 6f));
    }
}

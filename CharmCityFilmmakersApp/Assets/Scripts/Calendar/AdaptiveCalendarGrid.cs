using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;

public class AdaptiveCalendarGrid : MonoBehaviour
{
    private GridLayoutGroup grid;

    private void Awake()
    {
        grid = GetComponent<GridLayoutGroup>();
    }

    private void Start()
    {
        StartCoroutine(Begin());
    }

    private IEnumerator Begin()
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        UpdateCellSize();
    }

    private void UpdateCellSize()
    {
        float width = GetComponent<RectTransform>().rect.width;

        Debug.Log($"{gameObject.name} width: {width}");

        float availableWidth =
            width
            - grid.padding.left
            - grid.padding.right
            - grid.spacing.x * 6;

        float cellWidth = availableWidth / 7f;

        Debug.Log($"{gameObject.name} cell width: {cellWidth}");

        grid.cellSize = new Vector2(cellWidth, grid.cellSize.y);
    }
}
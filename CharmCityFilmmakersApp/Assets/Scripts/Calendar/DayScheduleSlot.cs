using System;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class DayScheduleSlot : MonoBehaviour, IPointerClickHandler
{
    private DayScheduleData.Gap gap;
    private Action<DateTime, DateTime> book;

    public void Configure(DayScheduleData.Gap available, Action<DateTime, DateTime> onBook)
    {
        gap = available;
        book = onBook;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (book == null || eventData.dragging) return;
        var rect = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position,
            eventData.pressEventCamera, out var point)) return;
        float fraction = Mathf.Clamp01((rect.rect.yMax - point.y) / rect.rect.height);
        var tapped = gap.Start.AddTicks((long)((gap.End - gap.Start).Ticks * (double)fraction));
        var slot = DayScheduleData.SuggestedSlot(gap, tapped);
        if (slot.End > slot.Start && slot.Start >= DateTime.Now)
            book(slot.Start, slot.End);
    }
}

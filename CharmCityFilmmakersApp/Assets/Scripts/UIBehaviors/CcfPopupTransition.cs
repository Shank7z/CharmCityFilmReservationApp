using System;
using UnityEngine;
using UnityEngine.UI;

// Immediate popup visibility. Keep the shared entry points for callers.
[DisallowMultipleComponent]
public sealed class CcfPopupTransition : MonoBehaviour
{
    private CanvasGroup input;

    public static CcfPopupTransition For(GameObject target, Image backdrop = null)
    {
        var transition = target.GetComponent<CcfPopupTransition>();
        if (transition == null) transition = target.AddComponent<CcfPopupTransition>();
        if (transition.input == null)
        {
            transition.input = target.GetComponent<CanvasGroup>();
            if (transition.input == null) transition.input = target.AddComponent<CanvasGroup>();
            transition.input.alpha = 1;
        }
        return transition;
    }

    public void Show()
    {
        input.alpha = 1;
        input.interactable = true;
        input.blocksRaycasts = true;
    }

    public void Hide(Action complete)
    {
        input.interactable = false;
        input.blocksRaycasts = false;
        complete?.Invoke();
    }

    public void ResetHidden()
    {
        input.interactable = false;
        input.blocksRaycasts = false;
    }
}

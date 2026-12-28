using TMPro;
using UnityEngine;
using System.Collections;

public class ErrorPopup : MonoBehaviour
{
    public RectTransform rTransform;

    public CanvasGroup cg;
    public TextMeshProUGUI messageText;
    public TextMeshProUGUI button1Text;

    public RectTransform button1;
    public RectTransform button2;

    public float fadeSpeed = 3;

    public void Setup(Vector2 location, string message, string b1text)
    {
        cg.alpha = 0;
        rTransform.anchoredPosition = location;
        button1Text.text = b1text;
        messageText.text = message;
            StartCoroutine(Fade(true));
    }
    public void ClosePopup()
    {
        StartCoroutine(Fade(false));
    }

    public IEnumerator Fade(bool alphaIncrease)
    {
        float target = alphaIncrease ? 1f : 0f;

        cg.interactable = false;
        cg.blocksRaycasts = true;
        while (cg.alpha != target)
        {
            cg.alpha = Mathf.MoveTowards(cg.alpha, target, fadeSpeed * Time.deltaTime);
            yield return null;
        }
        cg.interactable = alphaIncrease;
        cg.blocksRaycasts = alphaIncrease;
        if (!alphaIncrease)
        {
            Destroy(gameObject);
        }
    }
}

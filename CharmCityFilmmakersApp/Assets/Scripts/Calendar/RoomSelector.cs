using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class RoomSelector : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public CanvasGroup roomButtonBucket;
    public Toggle[] roomButtons;
    public TextMeshProUGUI roomCountText;

    public Color baseColor;
    public Color selectedColor;

    public float fadeSpeed;
    private Coroutine fadeCoroutine;
    private bool showingButtons;
    [SerializeField] private int roomCount;

    private void Start()
    {
        showingButtons = roomButtonBucket.gameObject.activeSelf;
        roomCount = 0;
        foreach(Toggle t in roomButtons)
        {
            roomCount++;
            t.isOn = false;
        }
        roomCountText.text = roomCount.ToString();
    }

    public void ToggleShowButtons()
    {

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            fadeCoroutine = null;
        }
        showingButtons = !showingButtons;
        fadeCoroutine = StartCoroutine(Fade(showingButtons));
    }



    public IEnumerator Fade(bool alphaIncrease)
    {
        if(alphaIncrease) roomButtonBucket.gameObject.SetActive(true);
        float target = alphaIncrease ? 1f : 0f;
        roomButtonBucket.interactable = false;
        roomButtonBucket.blocksRaycasts = true;

        while (roomButtonBucket.alpha != target)
        {
            roomButtonBucket.alpha = Mathf.MoveTowards(roomButtonBucket.alpha, target, fadeSpeed * Time.deltaTime);
            yield return null;
        }
        roomButtonBucket.interactable = alphaIncrease;
        roomButtonBucket.blocksRaycasts = alphaIncrease;
        if (!alphaIncrease) roomButtonBucket.gameObject.SetActive(false);
    }

    public void ToggleChange(bool b)
    {
        roomCount += b ? 1 : -1;
        roomCountText.text = roomCount.ToString();
    }
}

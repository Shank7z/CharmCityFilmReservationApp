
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
        SetExpanded(!showingButtons);
    }

    public void SetExpanded(bool expanded)
    {
        showingButtons = expanded;
        roomButtonBucket.alpha = 1;
        roomButtonBucket.interactable = showingButtons;
        roomButtonBucket.blocksRaycasts = showingButtons;
        roomButtonBucket.gameObject.SetActive(showingButtons);
    }
    public void ToggleChange(bool b)
    {
        roomCount += b ? 1 : -1;
        roomCountText.text = roomCount.ToString();
    }
}


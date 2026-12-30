using System;
using UnityEngine;
using UnityEngine.UI;

// Layout, graphics and labels are authored in the Repeat Options prefab.
public sealed class RepeatOptionsView : MonoBehaviour
{
    [Serializable]
    private sealed class Option
    {
        public string value;
        public Button button;
        public Image background;
    }

    [SerializeField] private Option[] options;
    [SerializeField] private Color selectedColor = new Color32(104, 65, 190, 255);

    public void Bind(string selected, Action<string> choose)
    {
        foreach (var option in options)
        {
            if (option == null || option.button == null) continue;
            if (option.background != null && option.value == selected)
                option.background.color = selectedColor;
            string value = option.value;
            option.button.onClick.AddListener(() => choose(value));
        }
    }
}

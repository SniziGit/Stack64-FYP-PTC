using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class TextSizeScaler : MonoBehaviour
{
    [SerializeField] private Slider sizeSlider;
    [SerializeField] private float minScale = 0.5f;
    [SerializeField] private float maxScale = 2f;

    // Captured once so we never compound the multiplier
    private readonly Dictionary<TMP_Text, float> baseSizes = new();

    private void Start()
    {
        sizeSlider.onValueChanged.AddListener(OnSliderChanged);
        OnSliderChanged(sizeSlider.value);
    }

    private void OnSliderChanged(float value)
    {
        float scale = Mathf.Lerp(minScale, maxScale, value);

        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            if (!baseSizes.ContainsKey(text))
                baseSizes[text] = text.fontSize;

            text.fontSize = baseSizes[text] * scale;
        }
    }
}
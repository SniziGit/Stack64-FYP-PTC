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
        // 3 snap positions: 0 = min, 1 = middle, 2 = max
        sizeSlider.minValue = 0f;
        sizeSlider.maxValue = 2f;
        sizeSlider.wholeNumbers = true;
        sizeSlider.value = sizeSlider.maxValue;

        sizeSlider.onValueChanged.AddListener(OnSliderChanged);
        OnSliderChanged(sizeSlider.value);
    }

    private void OnSliderChanged(float value)
    {
        float scale = Mathf.Lerp(minScale, maxScale, value * 0.5f);

        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            if (!baseSizes.ContainsKey(text))
                baseSizes[text] = text.fontSize;

            text.fontSize = baseSizes[text] * scale;
        }
    }
}
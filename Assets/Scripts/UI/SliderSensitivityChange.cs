using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Globalization;

public class SliderSensitivityChange : MonoBehaviour
{
    [SerializeField] public TMP_InputField sensitivityValueText;
    [SerializeField] public Slider sensitivitySlider;

    public void UpdateTextF1(float value)
    {
        sensitivityValueText.text = value.ToString("F1", CultureInfo.InvariantCulture); 
    }

    public void UpdateSlider(string value)
    {
        value = value.Replace(',', '.'); // Nahrazení čárky tečkou pro správné parsování
        if (float.TryParse(value,NumberStyles.Any, CultureInfo.InvariantCulture, out float result))
        {
            sensitivitySlider.value = result;
        }
    }

    public void UpdateTextF3(float value)
    {
        sensitivityValueText.text = value.ToString("F3", CultureInfo.InvariantCulture);
    }

    public void UpdateTextF2(float value)
    {
        sensitivityValueText.text = value.ToString("F2", CultureInfo.InvariantCulture);
    }

    public void UpdateIntText(float value)
    {
        sensitivityValueText.text = value.ToString();
    }

}

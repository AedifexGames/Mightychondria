using UnityEngine;
using DynamicColors;
using System.Collections.Generic;
public class UpdateColors : MonoBehaviour
{
    public List<ColorGetter> colorGetters;

    public void UpdateColorGetters()
    {
        foreach (var colorGetter in colorGetters)
        {
            colorGetter.UpdateColor();
        }
    }
}

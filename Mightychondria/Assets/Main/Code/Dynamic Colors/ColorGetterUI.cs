using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace DynamicColors
{
    [RequireComponent(typeof(Image))]
    public class ColorGetterUI : ColorGetter
    {
        public override void UpdateColor()
        {
            Color c = color.GetColor();
            c.a = alphaOverride;
            GetComponent<Image>().color = c;
        }
    }
}
using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DynamicColors
{
    [RequireComponent(typeof(Tilemap))]
    public class ColorGetterTilemap : ColorGetter
    {
        public override void UpdateColor()
        {
            Color c = color.GetColor();
            c.a = alphaOverride;
            GetComponent<Tilemap>().color = c;
        }
    }
}
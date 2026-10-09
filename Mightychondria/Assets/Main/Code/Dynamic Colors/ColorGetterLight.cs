using System;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering.Universal;
using UnityEngine.U2D;
using UnityEngine.Experimental.Rendering;



namespace DynamicColors
{
    [RequireComponent(typeof(Light2DBase))]
    public class ColorGetterLight : ColorGetter
    {
        public override void UpdateColor()
        {
            Color c = color.GetColor();
            c.a = alphaOverride;
            //GetComponent<Light2DBase>().
            //GetComponent<Light2D>().color = c;
        }
    }
}
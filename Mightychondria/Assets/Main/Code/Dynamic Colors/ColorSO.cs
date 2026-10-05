using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DynamicColors
{
    public abstract class ColorSO : ScriptableObject
    {
        public abstract Color GetColor();
    }
}
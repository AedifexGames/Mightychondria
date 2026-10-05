using System;
using UnityEngine;

namespace DynamicColors
{
    [Serializable]
    [CreateAssetMenu(fileName = "Color", menuName = "Candelum/Dynamic Colors/Customizable Color")]

    public class CustomizableColorSO : ColorSO
    {
        //public int playerNumber = 0;
        //public Color[] colorOptions;
        //public SettingsSO settings;
        public override Color GetColor()
        {
            //int index = playerNumber == 0 ? settings.playerColor1 : settings.playerColor2;
            return Color.white; // colorOptions[index];
        }
    }
}
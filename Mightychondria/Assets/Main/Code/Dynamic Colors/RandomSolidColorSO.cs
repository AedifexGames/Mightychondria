using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DynamicColors
{
    [Serializable]
    [CreateAssetMenu(fileName = "Color", menuName = "Candelum/Dynamic Colors/Random Color")]
    public class RandomSolidColorSO : ColorSO
    {
        [SerializeField]
        private ColorSO[] _colors;
        public override Color GetColor()
        {
            return _colors[Random.Range(0, _colors.Length)].GetColor();
        }
    }
}
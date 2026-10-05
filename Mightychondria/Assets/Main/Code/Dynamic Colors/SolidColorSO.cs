using System;
using UnityEngine;

namespace DynamicColors
{
    [Serializable]
    [CreateAssetMenu(fileName = "Color", menuName = "Candelum/Dynamic Colors/Color")]
    public class SolidColorSO : ColorSO
    {
        [SerializeField]
        private Color _color = Color.white;
        public override Color GetColor() => _color;
    }
}
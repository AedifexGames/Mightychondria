using System;
using UnityEngine;

namespace DynamicColors
{
    //[RequireComponent(typeof(SpriteRenderer))]
    public class ColorGetter : MonoBehaviour
    {
        [SerializeField]
        protected ColorSO color;
        [SerializeField]
        protected float alphaOverride = 1f;

        private void OnValidate()
        {
            UpdateColor();
        }

        private void Start()
        {
            UpdateColor();
        }

        public virtual void UpdateColor()
        {
            Color c = color.GetColor();
            c.a = alphaOverride;
            GetComponent<SpriteRenderer>().color = c;
        }
    }
}
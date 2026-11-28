using DynamicColors;
using UnityEngine;
[CreateAssetMenu(fileName = "Player Color Config", menuName = "Scriptable Objects/Player Color Config")]
public class ColorByNumberSO : ColorSO
{
    public Color[] colors;
    public override Color GetColor()
    {
        return GetColor(0);
    }

    public Color GetColor(int i)
    {
        if (i >= colors.Length) return colors[0];
        return colors[i];
    }
}

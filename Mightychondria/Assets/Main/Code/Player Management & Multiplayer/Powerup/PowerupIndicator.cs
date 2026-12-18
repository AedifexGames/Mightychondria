using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PowerupIndicator : MonoBehaviour
{
    public Image[] indicators;

    public void Initialize(int cell)
    {
        foreach (var i in indicators) 
        { 
            i.gameObject.SetActive(false);
        }
        List<PowerupSO> powerups = GameManager.instance.CellStates[cell].GetPowerups();
        for (int i = 0; i < powerups.Count; i++) 
        {
            if (i > indicators.Length - 1) break;
            indicators[i].gameObject.SetActive(true);
            indicators[i].color = powerups[i].color;
        }
    }
}

using Agents;
using Agents.Input;
using UnityEngine;

public class PlayerManager : MonoBehaviour
{
    bool isControlledByUser;
    int teamNumber;
    int cellNumber;
    int playerNumber;

    InputProvider ip;

    Core core;

    public void CreatePlayer(int cellNumber)
    {
        this.cellNumber = cellNumber;
        ip = GetComponent<InputProvider>();
        ip.SetCellNumber(cellNumber);
        core = ip.GetLastRecipient().GetComponent<Core>();
        core.SetCellNumber(cellNumber);
        playerNumber = GameManager.instance.GetNumberOfPlayersByCell(cellNumber);
        var cpbn = GetComponent<ColorPlayerByNumber>();
        cpbn.SetSource(this);
        cpbn.UpdateColor();
    }

    public GameObject GetPlayerGameObject()
    {
        if (core == null) return null;
        return core.gameObject;
    }

    public int GetCellNumber() { return cellNumber; }
}

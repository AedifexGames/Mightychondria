using UnityEngine;
using UnityEngine.InputSystem;

public class AddPlayerButton : MonoBehaviour
{
    public void AddPlayer()
    {
        PlayerInputManager.instance.JoinPlayer(playerIndex: MultiplayerManager.instance.GetCellCount());
    }
}

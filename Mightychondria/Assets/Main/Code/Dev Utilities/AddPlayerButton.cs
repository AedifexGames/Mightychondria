using UnityEngine;
using UnityEngine.InputSystem;

public class AddPlayerButton : MonoBehaviour
{
    public void AddPlayer()
    {
        PlayerInputManager.instance.JoinPlayer(playerIndex: MultiplayerManager.instance.GetCellCount());
    }

    public void AddAgent()
    {
        GameManager.instance.SpawnAIAgent();
    }
}

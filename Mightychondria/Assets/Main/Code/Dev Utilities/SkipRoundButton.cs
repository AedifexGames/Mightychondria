using UnityEngine;

public class SkipRoundButton : MonoBehaviour
{
    public void SkipRound()
    {
        GameManager.instance.ChangeGameState(GameState.Round);
    }
}

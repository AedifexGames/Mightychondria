using UnityEngine;

public class SkipRoundButton : MonoBehaviour
{
    public void SkipRound()
    {
        GameManager.instance.BeginNewRound();
    }
}

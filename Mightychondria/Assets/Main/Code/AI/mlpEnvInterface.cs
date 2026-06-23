using UnityEngine;

public class mlpEnvInterface : MonoBehaviour
{
    public Transform player;
    public Transform coin;
    public Vector3 DistanceToCoin { get; private set; }

    // Update is called once per frame
    void Update()
    {
        // Check
        if (player == null || coin == null)
        {
            Debug.LogWarning("[WARNING] Player and/or coin reference has not been set. Distance to coin will be set to zero.");
            return;
        }
        else
        {
            // Calculate distance
            DistanceToCoin = player.position - coin.position;
        }
    }
}

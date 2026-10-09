using UnityEngine;

public class VolumeUpdater : MonoBehaviour
{
    public void UpdateVolume()
    {
        VolumeGetter.instance.UpdateVolume();
    }
}

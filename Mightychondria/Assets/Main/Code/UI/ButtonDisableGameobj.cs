using UnityEngine;

public class ButtonDisableGameobj : MonoBehaviour
{
    public GameObject target;
    public void DisableGameObj()
    {
        target.SetActive(false);
    }
}

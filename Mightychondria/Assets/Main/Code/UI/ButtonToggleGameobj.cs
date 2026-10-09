using UnityEngine;

public class ButtonToggleGameobj : MonoBehaviour
{
    public GameObject target;
    public void ToggleGameObj()
    {
        target.SetActive(!target.activeSelf);
    }
}

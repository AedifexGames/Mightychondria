using UnityEngine;

public class PowerupRotate : MonoBehaviour
{
    public float speed = 10f;
    // Update is called once per frame
    void Update()
    {
        transform.Rotate(new Vector3(Time.deltaTime * speed, 0, Time.deltaTime * speed));
    }
}

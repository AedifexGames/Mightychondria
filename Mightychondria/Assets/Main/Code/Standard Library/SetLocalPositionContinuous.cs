using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SetLocalPositionContinuous : MonoBehaviour
{
    public Vector3 pos;
    // Start is called before the first frame update
    private void Start()
    {
        
    }

    // Update is called once per frame
    private void FixedUpdate()
    {
        transform.localPosition = pos;
    }
}

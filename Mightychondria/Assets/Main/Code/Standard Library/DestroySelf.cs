using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DestroySelf : MonoBehaviour
{
    public float destroyTime;
    public GameObject deathEffect;
    // Start is called before the first frame update
    private void Start()
    {
        Destroy(gameObject, destroyTime);
    }

    private void OnDestroy()
    {
        if(deathEffect != null)
        {
            Instantiate(deathEffect,transform.position,Quaternion.identity);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DeleteGameObjectOnPlay : MonoBehaviour
{
    private void Awake()
    {
        Destroy(gameObject);
    }
}

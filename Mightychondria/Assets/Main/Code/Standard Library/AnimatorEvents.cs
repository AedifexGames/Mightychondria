using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AnimatorEvents : MonoBehaviour
{
    public string target;
    public void SetTarget(string T)
    {
        target = T;
    }
    public void SetBool(bool value)
    {
        GetComponent<Animator>().SetBool(target, value);
    }
    
}

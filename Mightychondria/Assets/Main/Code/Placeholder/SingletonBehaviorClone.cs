using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SingletonBehaviourClone<T> : MonoBehaviour where T : SingletonBehaviourClone<T>
{
    public static T instance { get; protected set; }

    protected virtual void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(this);
            throw new System.Exception("An instance of this singleton already exists.");
        }
        else
        {
            instance = (T)this;
        }
    }
}
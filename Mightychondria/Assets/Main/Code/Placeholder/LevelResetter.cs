using System.Collections.Generic;
using UnityEngine;

public class LevelResetter : SingletonBehaviourClone<LevelResetter>
{
    private List<Transform> children = new List<Transform>();
    private List<Vector3> initialPositions = new List<Vector3>();

    private void Start()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            children.Add(transform.GetChild(i));
            initialPositions.Add(transform.GetChild(i).position);
        }
    }

    public void ResetLevel()
    {
        for (int i = 0; i < children.Count; i++)
        {
            children[i].gameObject.SetActive(true);
            children[i].position = initialPositions[i];
        }
    }
}

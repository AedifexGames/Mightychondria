using UnityEngine;
using System.Collections.Generic;
public class PathGroup : MonoBehaviour
{
    private List<Transform> _waypoints = new List<Transform>();
    [SerializeField] private Transform _waypointParent;
    public Transform GetWaypoint(int index) { return _waypoints[index % _waypoints.Count]; }

    private void Awake()
    {
        for (int i = 0; i < _waypointParent.childCount; i++)
        {
            _waypoints.Add(_waypointParent.GetChild(i));
        }
    }
}

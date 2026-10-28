using UnityEngine;

public class PathFollower : MonoBehaviour
{
    [SerializeField] private PathGroup _myPath;
    private Transform _currentWaypoint;
    [SerializeField] private float _speed = 5f;
    private int _curWayIndex = 0;
    private float _tolerance = 1f;

    private void Start()
    {
        _currentWaypoint = _myPath.GetWaypoint(_curWayIndex);
    }
    private void Update()
    {
        if (_currentWaypoint == null) return;
        if (Vector3.Distance(transform.position, _currentWaypoint.position) <= _tolerance) { _curWayIndex++; _currentWaypoint = _myPath.GetWaypoint(_curWayIndex); }
        transform.position = Vector3.MoveTowards(transform.position, _currentWaypoint.position, Time.deltaTime * _speed);
    }
}

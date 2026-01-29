using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using static UnityEngine.UI.Image;

public static class RaycastFunctions
{
    public static RaycastHit GetObjectsInLine(Vector3 origin, Vector3 direction, float length, LayerMask mask)
    {
        RaycastHit hit;
        Physics.Raycast(origin, direction, out hit, maxDistance: length, layerMask: mask);
        return hit;
    }
    public static RaycastHit GetObjectsAtPoint(Vector3 point)
    {
        RaycastHit hit;
        Physics.Raycast(point, Vector3.zero, out hit, maxDistance: 0.1f);
        return hit;
    }
    public static Collider[] GetObjectsAtPoint(Vector3 point, LayerMask mask)
    {
        Collider[] results = Physics.OverlapSphere(point, 0.1f, mask);
        return results;
    }
    public static Collider[] GetObjectsInCircle(Vector3 center, float radius)
    {
        Collider[] results = Physics.OverlapSphere(center, radius);
        return results;
    }
    public static Collider[] GetObjectsInCircle(Vector3 center, float radius, LayerMask mask)
    {
        Collider[] results = Physics.OverlapSphere(center, radius, mask);
        return results;
    }
}

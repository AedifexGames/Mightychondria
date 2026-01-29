using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ScaleWithPerspectiveCamera : MonoBehaviour
{
	public Camera cam;
	public float defFOV;
	public float defZ;
	private float ratio;
	public float farMultiplier = 1;
	public float nearMultiplier = 1;
	// scale object relative to distance from camera plane
	private void Update()
	{
		UpdateSizeManual();     //Vector3 v = transform.localPosition;
								//float t = ratio * cam.fieldOfView;
								//float change = defZ - t;
								//print(change);
								//v.z = defZ + change;
								//transform.localPosition = v;
	}
	public void UpdateSizeManual()
    {
		cam = Camera.main;
		//var defFrustumHeight = defZ * Mathf.Tan(defFOV * Mathf.Deg2Rad);
		//var frustumHeight = transform.localPosition.z * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad);
		//var defDist = defFrustumHeight / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad);
		//var distance = frustumHeight / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad);
		//print("Dist: " + distance);
		//print("DefDist: " + defDist);
		ratio = defZ / defFOV;
		float t = ratio * cam.fieldOfView;
		float change = defZ - t;
        if(change > 0)
        {
			change *= farMultiplier;
        }
        else
        {
			change *= nearMultiplier;
		}
		Vector3 v = transform.localPosition;
		v.z = defZ + change;
		transform.localPosition = v;
		cam = Camera.main;

	}
}

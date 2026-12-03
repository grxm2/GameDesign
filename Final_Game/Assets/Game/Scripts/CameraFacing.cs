//	CameraFacing.cs
//	original by Neil Carter (NCarter)
//	modified by Hayden Scott-Baron (Dock) - http://starfruitgames.com
//  allows specified orientation axis
//  Waygate Isles: also faces every camera of the split-screen view right before it renders.


using System.Collections.Generic;
using UnityEngine;

public class CameraFacing : MonoBehaviour
{
	public Camera cameraToLookAt;

	static readonly List<CameraFacing> active = new List<CameraFacing>();
	static bool hooked;

	void Awake() {
		cameraToLookAt = Camera.main; }

	void OnEnable()
	{
		active.Add(this);
		if (!hooked)
		{
			Camera.onPreCull += FaceRenderingCamera;
			hooked = true;
		}
	}

	void OnDisable() { active.Remove(this); }

	void Update()
	{
		if (!cameraToLookAt) cameraToLookAt = Camera.main;
		if (cameraToLookAt) Face(cameraToLookAt.transform.position);
	}

	void Face(Vector3 eye)
	{
		Vector3 v = eye - transform.position;
		v.x = v.z = 0.0f;
		transform.LookAt(eye - v);
	}

	// With two game cameras (split screen, menu previews) each one sees the labels turned towards it.
	static void FaceRenderingCamera(Camera cam)
	{
		if (cam.cameraType != CameraType.Game || Camera.allCamerasCount < 2) return;
		Vector3 eye = cam.transform.position;
		for (int i = active.Count - 1; i >= 0; i--)
		{
			var f = active[i];
			if (f) f.Face(eye); else active.RemoveAt(i);
		}
	}
}

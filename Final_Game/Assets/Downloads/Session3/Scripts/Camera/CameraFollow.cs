using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
public class CameraFollow : MonoBehaviour
{
	public Transform target;
	public Vector3 offset;
	public bool useSmoothFollow;
	public float smoothFollow;
	Transform self;
	SkyIsle.TrailKeeper traveler;
    [Range(0.01f, 0.3f)] public float followSmoothTime = 0.08f;
    [Range(0.01f, 0.3f)] public float stepSmoothTime = 0.10f;
    Vector3 anchor, anchorVelocity, lastTargetPosition;
    Vector2 stepOffset, stepVelocity;

	void Start()
	{
		self = this.transform;
		if (target)
        {
            traveler = target.GetComponentInChildren<SkyIsle.TrailKeeper>();
            anchor = lastTargetPosition = target.position;
        }
	}

	void FixedUpdate ()
	{
		if (traveler && !useSmoothFollow) return;
		if(target == null)
		{
			Debug.LogWarning("target is missing from "+this.name);
			return;
		}
		if(useSmoothFollow)
		{
			Vector3 desirePosition = target.position + offset;
			Vector3 smoothedPosition = Vector3.Slerp(self.position,desirePosition,smoothFollow*Time.deltaTime);
			self.position = smoothedPosition;

			var lookRot = Quaternion.LookRotation(target.position - self.position,Vector3.up);
			self.rotation = Quaternion.Lerp(self.rotation,lookRot,5*Time.deltaTime);
		}
		else
		{
			self.position = target.position + offset;
			self.LookAt(target);
		}
	}

    void LateUpdate()
    {
        if (!traveler || !target || useSmoothFollow || Time.timeScale == 0f) return;
        Quaternion view = Quaternion.LookRotation(-offset, Vector3.up);
        if ((target.position - lastTargetPosition).sqrMagnitude > 9f)
        {
            anchor = target.position;
            anchorVelocity = Vector3.zero;
            stepOffset = stepVelocity = Vector2.zero;
        }
        lastTargetPosition = target.position;
        anchor = Vector3.SmoothDamp(anchor, target.position, ref anchorVelocity, followSmoothTime);
        stepOffset = Vector2.SmoothDamp(stepOffset, traveler.StepCameraOffset, ref stepVelocity, stepSmoothTime);
        Vector3 position = anchor + offset + view * new Vector3(stepOffset.x, stepOffset.y, 0f);
        transform.SetPositionAndRotation(position, view);
    }
}

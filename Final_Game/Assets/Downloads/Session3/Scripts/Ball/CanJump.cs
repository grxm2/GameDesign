using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(10)]
[RequireComponent(typeof(Rigidbody))]
public class CanJump : MonoBehaviour
{
    public float jumpPower = 400f;
    const float MinimumGroundDot = 0.65f;
    readonly Dictionary<Collider, Vector3> supports = new Dictionary<Collider, Vector3>();
    Rigidbody body;
    bool jumpRequested;
    public bool ReadDefaultInput { get; set; } = true;

    void Awake() { body = GetComponent<Rigidbody>(); }

    void Update()
    {
        if (Time.timeScale == 0f) jumpRequested = false;
        else if (ReadDefaultInput && Input.GetButtonDown("Jump")) RequestJump();
    }

    public void ClearGround() { supports.Clear(); jumpRequested = false; }

    public void RequestJump() { jumpRequested = true; }

    public bool IsSupportedBy(Collider surface) => surface && surface.enabled
        && supports.TryGetValue(surface, out Vector3 normal) && normal.y >= MinimumGroundDot;

    public bool TryGetGroundNormal(out Vector3 normal)
    {
        normal = Vector3.zero;
        foreach (var pair in supports)
            if (pair.Key && pair.Key.enabled && pair.Value.y > normal.y) normal = pair.Value;
        return normal.y >= MinimumGroundDot;
    }

    void FixedUpdate()
    {
        if (!jumpRequested) return;
        jumpRequested = false;
        if (!TryGetGroundNormal(out _)) return;
        // Preserve the original jump height (course force at 60 Hz), independent of fixed timestep.
        body.AddForce(Vector3.up * (jumpPower / 60f), ForceMode.Impulse);
        supports.Clear();
    }

    void OnCollisionEnter(Collision collision) { UpdateSupport(collision); }
    void OnCollisionStay(Collision collision) { UpdateSupport(collision); }
    void OnCollisionExit(Collision collision) { supports.Remove(collision.collider); }
    void OnDisable() { supports.Clear(); jumpRequested = false; }

    void UpdateSupport(Collision collision)
    {
        Vector3 best = Vector3.zero;
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector3 normal = collision.GetContact(i).normal;
            if (normal.y > best.y) best = normal;
        }
        if (best.y >= MinimumGroundDot && Vector3.Dot(body.linearVelocity, best) < 0.5f)
            supports[collision.collider] = best;
        else
            supports.Remove(collision.collider);
    }
}

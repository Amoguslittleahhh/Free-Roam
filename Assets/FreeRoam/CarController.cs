using UnityEngine;
using UnityEngine.InputSystem;

// A simple arcade car. The engine pushes toward a target speed, tyre grip stops sideways sliding,
// and steering only turns the car while it is moving. W/S to drive, A/D to steer.
public class CarController : MonoBehaviour
{
    public Rigidbody rb;
    public bool occupied;
    public static float DebugThrottle = float.NaN, DebugSteer;
    const float MAX_FWD = 28f;   // about 100 km/h
    const float MAX_REV = 8f;

    public static CarController Create(Transform parent, Vector3 pos)
    {
        var go = new GameObject("Car");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var body = go.AddComponent<Rigidbody>();
        body.mass = 1200f;
        body.linearDamping = 0.05f;
        body.angularDamping = 4f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        body.centerOfMass = new Vector3(0, 0.3f, 0);
        var col = go.AddComponent<BoxCollider>();
        col.center = new Vector3(0, 0.675f, 0);   // bottom on the pivot, top at the roof (1.35 m), so the wheels sit on the road
        col.size = new Vector3(1.9f, 1.35f, 4.3f);
        // a box dragging along the road at the default friction (0.6) cancels the engine's whole push, so the body slides freely
        // and the drive code supplies the tyre grip itself
        col.sharedMaterial = new PhysicsMaterial("CarBody") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum, bounciness = 0f };
        Visual(go.transform, new Vector3(0, 0.6f, 0), new Vector3(1.9f, 0.6f, 4.3f), new Color(0.85f, 0.12f, 0.12f));
        Visual(go.transform, new Vector3(0, 1.1f, -0.3f), new Vector3(1.6f, 0.5f, 2.2f), new Color(0.1f, 0.12f, 0.15f));
        Visual(go.transform, new Vector3(-0.65f, 0.65f, 2.16f), new Vector3(0.4f, 0.15f, 0.06f), new Color(1f, 0.95f, 0.7f));
        Visual(go.transform, new Vector3(0.65f, 0.65f, 2.16f), new Vector3(0.4f, 0.15f, 0.06f), new Color(1f, 0.95f, 0.7f));
        Visual(go.transform, new Vector3(-0.65f, 0.65f, -2.16f), new Vector3(0.4f, 0.15f, 0.06f), new Color(0.6f, 0.02f, 0.02f));
        Visual(go.transform, new Vector3(0.65f, 0.65f, -2.16f), new Vector3(0.4f, 0.15f, 0.06f), new Color(0.6f, 0.02f, 0.02f));
        foreach (float wx in new[] { -0.98f, 0.98f })
        foreach (float wz in new[] { -1.4f, 1.4f })
        {
            var w = Visual(go.transform, new Vector3(wx, 0.34f, wz), new Vector3(0.68f, 0.14f, 0.68f), new Color(0.05f, 0.05f, 0.05f));
            w.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            w.GetComponent<MeshFilter>().sharedMesh = Cylinder();
        }
        var c = go.AddComponent<CarController>();
        c.rb = body;
        return c;
    }

    static Mesh cylinder;
    static Mesh Cylinder()
    {
        if (cylinder != null) return cylinder;
        var probe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder = probe.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(probe);
        return cylinder;
    }

    // body parts are looks only; the one box collider on the root is the car's shape
    static GameObject Visual(Transform parent, Vector3 pos, Vector3 size, Color color)
    {
        var g = CityBuilder.Box(parent, pos, size, color);
        Object.Destroy(g.GetComponent<Collider>());
        return g;
    }

    void FixedUpdate()
    {
        var kb = Keyboard.current;
        float throttle = 0f, steer = 0f;
        if (occupied && kb != null)
        {
            if (kb.wKey.isPressed) throttle = 1f;
            if (kb.sKey.isPressed) throttle = -1f;
            if (kb.aKey.isPressed) steer -= 1f;
            if (kb.dKey.isPressed) steer += 1f;
        }
        if (occupied && !float.IsNaN(DebugThrottle)) { throttle = DebugThrottle; steer = DebugSteer; }   // test switch for scripted runs
        Vector3 fwd = transform.forward;
        float fwdSpeed = Vector3.Dot(rb.linearVelocity, fwd);
        float latSpeed = Vector3.Dot(rb.linearVelocity, transform.right);

        // engine and brakes push toward the target speed
        float target = throttle > 0 ? MAX_FWD : throttle < 0 ? (fwdSpeed > 0.5f ? 0f : -MAX_REV) : 0f;
        float gain = throttle == 0 ? 0.4f : 2f;   // coasting slows gently
        float accel = Mathf.Clamp((target - fwdSpeed) * gain, -10f, 6f);
        rb.AddForce(fwd * accel * rb.mass);

        // tyre grip: no sliding sideways
        rb.AddForce(-transform.right * latSpeed * rb.mass * 8f);

        // steering only works while moving, and reverses when going backwards; a parked car stays put when nobody drives
        float turn = steer * 1.9f * Mathf.Clamp01(Mathf.Abs(fwdSpeed) / 6f) * (fwdSpeed >= 0f ? 1f : -1f);
        rb.angularVelocity = Vector3.up * turn;
        if (!occupied && rb.linearVelocity.sqrMagnitude < 0.04f) rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
    }
}

using System.Collections.Generic;
using UnityEngine;

// What the shooting match needs from a body: going down on the knees, sliding, standing up again at another place after a hit that would have been the last, and the colours of a side.
public partial class Human
{
    [System.NonSerialized] public float Crouch, Lean;   // Crouch: 0 upright .. 1 low on bent knees; Lean: 1 while he slides, leaning back
    public float Sink => LandDip * 0.25f + Crouch * 0.40f;   // how far the hips come down, in metres for a person of 1.75 m

    // whole again and on his feet, wherever the owner puts him next
    public void Revive()
    {
        Dead = false; Health = 100f; Armor = 0f; Crouch = Lean = 0f; Panic = 0f; HandsUp = false; Aiming = false; ReloadT = -1f; Velocity = Vector3.zero; LastAttacker = null; if (!Ragdolled) { enabled = true; return; }
        foreach (var rb in bodies) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; } if (!IsPlayer) Unlimp();
        foreach (var kv in restLocal) { kv.Key.localPosition = kv.Value; if (!mocap) kv.Key.localRotation = Quaternion.identity; } SetLayer(LAYER); Ragdolled = false; enabled = true; rising = false; busyUntil = 0f;
        if (anim) { anim.enabled = true; anim.Rebind(); anim.speed = 1f; if (anim.HasState(0, aStand[0])) anim.Play(aStand[0], 0, Random.value); anim.Update(0f); }
    }

    // the tactical body in the colour of its side
    public void Side(Color c)
    {
        foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>()) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) if (ms[i]) ms[i] = Redo(ms[i], null, c); r.sharedMaterials = ms; }
        var m = GameKit.Mat(new Color(c.r * 0.22f, c.g * 0.22f, c.b * 0.22f), 0.25f, key: "side" + c); foreach (var (b, y) in new[] { (uaL, 0f), (uaR, 0f) }) { var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(g.GetComponent<Collider>()); g.layer = LAYER; g.name = "armband"; var to = b == uaL ? faL : faR; g.transform.SetParent(b, true); g.transform.position = Vector3.Lerp(b.position, to.position, 0.42f); g.transform.rotation = Quaternion.FromToRotation(Vector3.up, to.position - b.position); Vector3 s = b.lossyScale; float k = 1f / Mathf.Max(1e-4f, s.x); g.transform.localScale = new Vector3(0.135f, 0.045f, 0.135f) * k; g.GetComponent<MeshRenderer>().sharedMaterial = m; }
    }
}

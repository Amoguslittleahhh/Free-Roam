using System.Collections.Generic;
using UnityEngine;

// Loose metal: spent cases that fly out of the action, bounce and lie on the ground for a while, and magazines let fall in a reload. A fixed number of each, the oldest is used again.
public class Casings : MonoBehaviour
{
    class Bit { public Transform t; public Vector3 v, spin; public float born, floor, r; public bool still; public string kind; public Vector3 mid; }
    static Casings inst; static Mesh brass, hull; static Material brassM, hullM; readonly List<Bit> bits = new List<Bit>(); readonly List<Bit> mags = new List<Bit>(); int next, nextMag; const int MAX = 70, MAGS = 8;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { inst = null; brass = hull = null; brassM = hullM = null; }
    static Casings I { get { if (!inst) { inst = new GameObject("Casings").AddComponent<Casings>(); if (Game.Root) inst.transform.SetParent(Game.Root, false); } return inst; } }

    static (float r, float l) Size(string cal) => cal switch { "9mm" => (0.0050f, 0.019f), "556" => (0.0048f, 0.045f), "762" => (0.0057f, 0.039f), "338" => (0.0074f, 0.069f), "57" => (0.0040f, 0.029f), "12ga" => (0.0102f, 0.065f), _ => (0.005f, 0.03f) };
    static Mesh Tube() { var m = new GameKit.MB(); m.Cylinder(Vector3.back * 0.5f, Vector3.forward * 0.5f, 1f, 1f, 8); return m.ToMesh(); }
    static void Kit() { if (brass) return; brass = Tube(); hull = brass; brassM = GameKit.Mat(new Color(0.78f, 0.58f, 0.24f), 0.7f, 0.9f, key: "brass"); hullM = GameKit.Mat(new Color(0.55f, 0.05f, 0.04f), 0.4f, key: "shotshell"); }

    // a case or a live shell as an object of its own (z = along it)
    public static Transform Loose(string cal)
    {
        Kit(); var (r, l) = Size(cal); var g = new GameObject("case"); var b = new GameObject("body"); b.transform.SetParent(g.transform, false); b.transform.localScale = new Vector3(r, r, l); b.AddComponent<MeshFilter>().sharedMesh = brass; b.AddComponent<MeshRenderer>().sharedMaterial = cal == "12ga" ? hullM : brassM;
        if (cal == "12ga") { var h = new GameObject("head"); h.transform.SetParent(g.transform, false); h.transform.localPosition = Vector3.back * l * 0.42f; h.transform.localScale = new Vector3(r * 1.04f, r * 1.04f, l * 0.18f); h.AddComponent<MeshFilter>().sharedMesh = brass; h.AddComponent<MeshRenderer>().sharedMaterial = brassM; }
        return g.transform;
    }

    static float Floor(Vector3 p) => Physics.Raycast(p + Vector3.up * 0.1f, Vector3.down, out var h, 4f, ~((1 << Human.LAYER) | (1 << Human.RAGDOLL)), QueryTriggerInteraction.Ignore) ? h.point.y : p.y - 1.4f;

    public static void Throw(Vector3 p, Vector3 v, Quaternion q, string cal)
    {
        var c = I; Bit b = null; if (c.bits.Count < MAX) { b = new Bit(); c.bits.Add(b); } else { b = c.bits[c.next]; c.next = (c.next + 1) % MAX; }
        if (!b.t || b.kind != cal) { if (b.t) Destroy(b.t.gameObject); b.t = Loose(cal); b.t.SetParent(c.transform, true); b.kind = cal; }
        b.t.gameObject.SetActive(true); b.t.SetPositionAndRotation(p, q); b.v = v; b.spin = Random.insideUnitSphere * 1400f; b.born = Time.time; b.still = false; b.floor = Floor(p); b.r = Size(cal).r;
    }

    // a magazine let go: a copy falls, the hand comes back with another
    public static void Drop(Transform mag, Vector3 v)
    {
        var c = I; var g = Instantiate(mag.gameObject, c.transform, true); g.SetActive(true); g.transform.SetPositionAndRotation(mag.position, mag.rotation); var b = new Bit { t = g.transform, v = v, spin = new Vector3(Random.Range(-160f, 160f), Random.Range(-60f, 60f), Random.Range(-200f, 200f)), born = Time.time, floor = Floor(mag.position), r = 0.013f, kind = "mag" };
        var mf = g.GetComponentInChildren<MeshFilter>(); b.mid = mf ? mf.sharedMesh.bounds.center : Vector3.zero;
        if (c.mags.Count < MAGS) c.mags.Add(b); else { if (c.mags[c.nextMag].t) Destroy(c.mags[c.nextMag].t.gameObject); c.mags[c.nextMag] = b; c.nextMag = (c.nextMag + 1) % MAGS; }
    }

    void Update() { float dt = Time.deltaTime; if (dt <= 0f) return; foreach (var b in bits) Step(b, dt, 12f); foreach (var b in mags) Step(b, dt, 25f); }
    static void Step(Bit b, float dt, float life)
    {
        if (!b.t || !b.t.gameObject.activeSelf) return; if (Time.time - b.born > life) { b.t.gameObject.SetActive(false); return; } if (b.still) return;
        b.v += Physics.gravity * dt; Vector3 c = b.t.TransformPoint(b.mid) + b.v * dt; b.t.rotation = Quaternion.Euler(b.spin * dt) * b.t.rotation;
        if (c.y < b.floor + b.r)
        {   // a bounce loses most of the speed; the second or third one ends it lying flat
            c.y = b.floor + b.r; if (Mathf.Abs(b.v.y) > 0.6f) Synth.At(b.kind == "mag" ? Synth.Thud() : Synth.Tinkle(), c, b.kind == "mag" ? 0.10f : 0.10f, b.kind == "mag" ? 2.2f : b.kind == "12ga" ? 0.6f : Random.Range(0.9f, 1.15f), 1f, 25f);
            b.v = new Vector3(b.v.x * 0.45f, -b.v.y * 0.32f, b.v.z * 0.45f); b.spin *= 0.45f;
            if (b.v.y < 0.35f) { b.still = true; Vector3 f = b.t.forward; f.y = 0f; if (f.sqrMagnitude < 0.01f) f = Vector3.forward; b.t.rotation = b.kind == "mag" ? Quaternion.LookRotation(f, Vector3.right) * Quaternion.Euler(0f, 0f, 90f) : Quaternion.LookRotation(f); }
        }
        b.t.position += c - b.t.TransformPoint(b.mid);
    }
}

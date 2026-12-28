using System;
using System.Collections.Generic;
using UnityEngine;

// Hand holds fitted offline on the real meshes (Tools/grip_fit): where the hand bone sits relative to the gun / wheel rim / magazine, and the turn of
// every finger joint, so that the palm and finger pads lie on the surface without cutting into it, the strong index lies straight along the receiver
// and the thumb wraps the grip. Stored in Resources/GripHolds.json per body model, because each model's hand is a different shape.
public class HandHold
{
    public Vector3 p; public Quaternion q; public float s;             // hand bone in the held object's space; s = model scale the hand was fitted at
    public readonly Quaternion[] f = new Quaternion[15];               // local rotations: thumb, index, middle, ring, little (3 joints each)
}

public static class GripHolds
{
    [Serializable] class Entry { public string k; public float s; public float[] p, q, f; }
    [Serializable] class Table { public Entry[] e; }
    static Dictionary<string, HandHold> map;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { map = null; }

    // what: a gun id ("m16a4"), a gun's magazine ("m16a4.mag") or "wheel"; null when there is no fitted hold
    public static HandHold Get(string body, string what, bool left) => Find(map ??= Read("GripHolds"), body, what, left);
    internal static HandHold Find(Dictionary<string, HandHold> from, string body, string what, bool left) => body != null && from.TryGetValue(body + "/" + what + (left ? "/L" : "/R"), out var r) ? r : null;
    internal static Dictionary<string, HandHold> Read(string file)
    {
        var o = new Dictionary<string, HandHold>(); var ta = Resources.Load<TextAsset>(file); var t = ta ? JsonUtility.FromJson<Table>(ta.text) : null;
        if (t != null && t.e != null) foreach (var e in t.e)
        {
            var h = new HandHold { p = new Vector3(e.p[0], e.p[1], e.p[2]), q = new Quaternion(e.q[0], e.q[1], e.q[2], e.q[3]), s = e.s };
            for (int i = 0; i < 15; i++) h.f[i] = new Quaternion(e.f[4 * i], e.f[4 * i + 1], e.f[4 * i + 2], e.f[4 * i + 3]);
            o[e.k] = h;
        }
        return o;
    }
}

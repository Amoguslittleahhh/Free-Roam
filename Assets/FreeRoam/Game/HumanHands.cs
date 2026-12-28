using UnityEngine;

// Small jobs of the hands that are neither holding nor reloading: the ice pack goes round the barrel, the swinging arms stay clear of the guns on the body, the hands find the ledge when he climbs.
public partial class Human
{
    // ---------- ice pack ----------
    [System.NonSerialized] public float IceT = -1f, IceLen = 1.9f; Transform icePalm;   // 0..1 through putting it on or taking it off; below zero: not at it
    void IceHand(HandHold hl, Vector3 tp, Quaternion tq)
    {
        var a = Player.I ? Player.I.arms : null; if (a == null || a.Info == null || a.Cur == null) { Arm(true, tp, tq); return; }
        float t = IceT; bool off = a.Cur.Barrel.PackOn && t < 0.36f || IceLen < 1.5f; Vector3 rt = transform.right, fw = transform.forward; float s = H / 1.75f;
        Vector3 barrel = Gun.TransformPoint(IcePack.Place(a.Info, a.Cur.d)) + (tp - Gun.TransformPoint(new Vector3(0f, a.Info.muzzle.y, Gun.InverseTransformPoint(tp).z))), pouch = hips.position + (-rt * 0.20f + fw * 0.13f + Vector3.up * 0.02f) * s;   // the hand lies round the barrel as it lay round the fore-end
        Vector3 at; Quaternion q = tq, low = Quaternion.AngleAxis(-50f, rt) * tq; float carry;   // carry: is the pack in the hand
        if (!off) { at = t < 0.24f ? Vector3.Lerp(tp, pouch, S(0f, 0.22f, t)) : t < 0.60f ? Vector3.Lerp(pouch, barrel, S(0.32f, 0.58f, t)) - Vector3.up * 0.05f * Mathf.Sin(Mathf.Clamp01((t - 0.32f) / 0.26f) * Mathf.PI) : Vector3.Lerp(barrel, tp, S(0.80f, 1f, t)); q = Quaternion.Slerp(tq, low, S(0f, 0.2f, t) * (1f - S(0.34f, 0.56f, t))); carry = t > 0.28f && t < 0.62f ? 1f : 0f; }
        else { at = t < 0.36f ? Vector3.Lerp(tp, barrel, S(0f, 0.24f, t)) : t < 0.72f ? Vector3.Lerp(barrel, pouch, S(0.40f, 0.70f, t)) : Vector3.Lerp(pouch, tp, S(0.76f, 1f, t)); q = Quaternion.Slerp(tq, low, S(0.42f, 0.66f, t) * (1f - S(0.78f, 0.96f, t))); carry = t >= 0.36f && t < 0.70f ? 1f : 0f; }
        if (!off && t > 0.62f && t < 0.80f) at += Gun.up * 0.012f * Mathf.Sin((t - 0.62f) / 0.18f * Mathf.PI * 2f);   // wrapped round and patted down
        Arm(true, at, q); Fingers(true, hl, null, 0f, 1f);
        if (carry > 0f && !icePalm) { var g = new GameKit.MB(); g.Box(new Vector3(-0.030f, -0.007f, -0.045f), new Vector3(0.030f, 0.007f, 0.045f)); icePalm = GameKit.Render(hdL, "pack in hand", g.ToMesh("pack"), GameKit.Mat(new Color(0.62f, 0.80f, 0.88f), 0.62f, key: "icegel")).transform; icePalm.gameObject.layer = LAYER; icePalm.localScale = Vector3.one / Mathf.Max(1e-4f, hdL.lossyScale.x); }
        if (icePalm) { if (carry <= 0f || t >= 1f) { Destroy(icePalm.gameObject); icePalm = null; } else icePalm.SetPositionAndRotation(hdL.position + (hdL.position - faL.position).normalized * 0.09f * s, Quaternion.LookRotation(fw, (hdL.position - faL.position).normalized)); }
    }

    // ---------- arms that swing past a holstered pistol or a slung rifle ----------
    float awayL, awayR; [System.NonSerialized] public Vector3? Ledge; [System.NonSerialized] public Vector3 LedgeDir;
    void KeepClear()
    {
        float dt = Time.deltaTime, wantL = 0f, wantR = 0f; bool free = !Seated && !HandsUp && !Ledge.HasValue; bool hands = Gun && (TwoHanded || aimW > 0f || drawT < 1f || reloadW > 0f || IceT >= 0f) || oldGun;
        if (free && !hands) { wantR = Room(false); wantL = Room(true); }
        float k = 1f - Mathf.Exp(-14f * dt); awayR = Mathf.Lerp(awayR, wantR, wantR > awayR ? 1f : k); awayL = Mathf.Lerp(awayL, wantL, wantL > awayL ? 1f : k);
        if (awayR > 0.2f && !hands) uaR.rotation = Quaternion.AngleAxis(awayR, transform.forward) * uaR.rotation; if (awayL > 0.2f && !hands) uaL.rotation = Quaternion.AngleAxis(-awayL, transform.forward) * uaL.rotation;
        if (Ledge.HasValue && !Dead)
        {   // both hands on the edge he pulls himself over; one stays on the gun
            Vector3 rt = Vector3.Cross(Vector3.up, LedgeDir); float s = H / 1.75f; Vector3 to = Ledge.Value + Vector3.up * 0.03f; Ik(uaL, faL, hdL, to - rt * 0.24f * s, uaL.position - rt * 0.3f - Vector3.up * 0.3f - LedgeDir * 0.2f); if (!(Gun && TwoHanded)) Ik(uaR, faR, hdR, to + rt * 0.24f * s, uaR.position + rt * 0.3f - Vector3.up * 0.3f - LedgeDir * 0.2f);
        }
    }
    // the outline of a gun seen from its side, in ten slices: how far along, lowest and highest point (measured once for each gun)
    static readonly System.Collections.Generic.Dictionary<string, Vector3[]> outlines = new System.Collections.Generic.Dictionary<string, Vector3[]>();
    static Vector3[] Outline(Transform gun, string id)
    {
        if (outlines.TryGetValue(id, out var o)) return o; const int N = 10; float lo = 9f, hi = -9f; var pts = new System.Collections.Generic.List<Vector3>(); foreach (var f in gun.GetComponentsInChildren<MeshFilter>()) { var m = gun.worldToLocalMatrix * f.transform.localToWorldMatrix; foreach (var v in f.sharedMesh.vertices) { var p = m.MultiplyPoint3x4(v); pts.Add(p); lo = Mathf.Min(lo, p.z); hi = Mathf.Max(hi, p.z); } }
        o = new Vector3[N]; for (int i = 0; i < N; i++) o[i] = new Vector3(9f, -9f, Mathf.Lerp(lo, hi, (i + 0.5f) / N)); foreach (var p in pts) { int i = Mathf.Clamp((int)((p.z - lo) / Mathf.Max(hi - lo, 1e-3f) * N), 0, N - 1); o[i].x = Mathf.Min(o[i].x, p.y); o[i].y = Mathf.Max(o[i].y, p.y); }
        return outlines[id] = o;
    }
    static readonly Vector3[] bar = new Vector3[20];
    // how many degrees this arm has to be held away from the body so that forearm and hand pass the guns that hang there
    float Room(bool left)
    {
        Transform u = left ? uaL : uaR, f = left ? faL : faR, h = left ? hdL : hdR; float need = 0f, s = H / 1.75f; Vector3 fw = transform.forward, o = u.position, e = f.position - o, w = h.position - o, tip = w + (h.position - f.position).normalized * 0.17f * s;
        for (int g = 0; g < 2; g++)
        {
            var gun = g == 0 ? onHip : onBack; if (!gun || !gun.gameObject.activeSelf) continue; var line = Outline(gun, g == 0 ? onHipId : onBackId); float r = 0.020f + 0.046f * s; bool near = false;
            for (int i = 0; i < line.Length; i++) { bar[2 * i] = gun.TransformPoint(new Vector3(0f, line[i].x, line[i].z)) - o; bar[2 * i + 1] = gun.TransformPoint(new Vector3(0f, line[i].y, line[i].z)) - o; }
            for (float deg = need; deg <= 40f; deg += 2.5f)
            {
                var turn = Quaternion.AngleAxis(left ? -deg : deg, fw); Vector3 e2 = turn * e, w2 = turn * w, t2 = turn * tip; near = false;
                for (int i = 0; i < line.Length && !near; i++) near = line[i].x < 8f && (Apart(e2, w2, bar[2 * i], bar[2 * i + 1]) < r || Apart(w2, t2, bar[2 * i], bar[2 * i + 1]) < r || Apart(Vector3.Lerp(Vector3.zero, e2, 0.55f), e2, bar[2 * i], bar[2 * i + 1]) < r);
                need = deg; if (!near) break;
            }
        }
        return need;
    }
    // the smallest distance between two pieces of line
    static float Apart(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Vector3 u = b - a, v = d - c, w = a - c; float uu = Vector3.Dot(u, u), vv = Vector3.Dot(v, v), uv = Vector3.Dot(u, v), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w), den = uu * vv - uv * uv, s, t;
        if (uu < 1e-8f && vv < 1e-8f) return w.magnitude; if (vv < 1e-8f) { s = Mathf.Clamp01(-uw / uu); return (w + u * s).magnitude; } s = den < 1e-8f ? 0f : Mathf.Clamp01((uv * vw - vv * uw) / den); t = (uv * s + vw) / vv;
        if (t < 0f) { t = 0f; s = uu < 1e-8f ? 0f : Mathf.Clamp01(-uw / uu); } else if (t > 1f) { t = 1f; s = uu < 1e-8f ? 0f : Mathf.Clamp01((uv - uw) / uu); } return (w + u * s - v * t).magnitude;
    }
}

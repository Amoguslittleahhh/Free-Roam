using System.Collections.Generic;
using UnityEngine;

// What an explosion does to everything near it: people (less behind a wall), vehicles (through their armour, see Vehicle.Hurt), loose things, and what the police hear of it.
public static class Blast
{
    static readonly Collider[] near = new Collider[96];
    // power: the harm in its middle (a person has 100, a car 1000); direct: the vehicle that was struck; from: the one that fired (its own armour keeps the blast out)
    public static void At(Vector3 p, float power, float radius, Human by, Vehicle direct = null, Vehicle from = null, float toPlayer = 1f)
    {
        bool mine = by && by.IsPlayer; for (int i = Human.All.Count - 1; i >= 0; i--)
        {
            if (i >= Human.All.Count) continue; var h = Human.All[i]; if (!h || h.Dead) continue; Vector3 c = h.Ragdolled && h.hips ? h.hips.position : h.Center, d = c - p; float m = d.magnitude; if (m > radius) continue; if (h.Seated && h.GetComponentInParent<Vehicle>() is Vehicle inside && (inside.tank && !inside.Wrecked || inside == from)) continue;
            float k = 1f - m / radius, dmg = power * 0.45f * k * k; if (m > 1f && Physics.Linecast(p + Vector3.up * 0.3f, c, 1 << 0, QueryTriggerInteraction.Ignore)) dmg *= 0.2f; if (h.IsPlayer) dmg *= toPlayer; if (dmg < 1f) continue; h.LastAttacker = by; if (!h.Seated && !h.Ragdolled && dmg > 35f) h.Velocity = d.normalized * Mathf.Min(9f, dmg * 0.05f) + Vector3.up * 2f;
            h.Damage(dmg, by); if (h.Seated) continue; if (h.Dead) h.Ragdoll(d.normalized * Mathf.Min(260f, dmg * 1.4f) + Vector3.up * 60f, c); else if (dmg > 35f && !h.Ragdolled) h.Fall(2.4f, d.normalized * Mathf.Min(140f, dmg * 1.2f));
        }
        for (int i = Vehicle.All.Count - 1; i >= 0; i--)
        {
            if (i >= Vehicle.All.Count) continue; var v = Vehicle.All[i]; if (!v || v == from) continue; Vector3 l = v.transform.InverseTransformPoint(p); float x = Mathf.Max(0f, Mathf.Abs(l.x) - v.S.W * 0.5f), z = Mathf.Max(0f, Mathf.Abs(l.z) - v.S.L * 0.5f), y = Mathf.Max(0f, Mathf.Abs(l.y - v.S.H * 0.5f) - v.S.H * 0.5f), m = v == direct ? 0f : Mathf.Sqrt(x * x + y * y + z * z); if (m > radius) continue;
            float k = 1f - m / radius; bool his = v.PlayerDriving; v.Hurt(power * (v == direct ? 1f : 0.55f * k * k) * (his ? toPlayer : 1f), by);
        }
        int n = Physics.OverlapSphereNonAlloc(p, radius, near, ~0, QueryTriggerInteraction.Ignore); for (int i = 0; i < n; i++) { var rb = near[i].attachedRigidbody; if (rb && !rb.isKinematic && (!from || rb != from.rb)) rb.AddExplosionForce(Mathf.Min(rb.mass * 5f, power * 9f), p, radius, 0.4f, ForceMode.Impulse); near[i] = null; }
        Peds.Panic(p, 60f + power * 0.08f, 18f); if (mine) Crime.Report(Crime.Kind.Explosion, p, by);
    }
}

// Shells and smoke grenades in the air. A shell is a point that falls and is slowed as a real one is; along each piece of its way a ray looks for what it hits. 120 mm: high explosive, 30 mm: a small charge. They glow, so that one sees where they go.
public static class ShellFire
{
    class Shell { public Vector3 p, v; public bool big, soft; public Human by; public Vehicle from; public float age; public Transform t; }
    class Pot { public Vector3 p, v; public float fuse; } struct Cloud { public Vector3 p; public float until, next; }
    static readonly List<Shell> live = new List<Shell>(); static readonly Stack<Shell> idle = new Stack<Shell>(); static readonly List<Pot> pots = new List<Pot>(); static readonly List<Cloud> clouds = new List<Cloud>(); static Mesh glowMesh; static Material glow; static readonly RaycastHit[] hits = new RaycastHit[24];
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { live.Clear(); idle.Clear(); pots.Clear(); clouds.Clear(); glowMesh = null; glow = null; }

    public static void Fire(Vector3 at, Vector3 vel, bool big, Human by, Vehicle from, bool soft)
    {
        var s = idle.Count > 0 ? idle.Pop() : new Shell(); s.p = at; s.v = vel; s.big = big; s.by = by; s.from = from; s.soft = soft; s.age = 0f;
        if (!s.t) { if (!glowMesh) { var m = new GameKit.MB(); m.Box(new Vector3(-0.5f, -0.5f, -1f), new Vector3(0.5f, 0.5f, 0f), 1f, 1f, true, true); glowMesh = m.ToMesh("shell"); glow = GameKit.Glow(new Color(1f, 0.6f, 0.2f), new Color(1f, 0.45f, 0.10f) * 6f); glow.name = "shell"; } s.t = GameKit.Render(Traffic.Root, "shell", glowMesh, glow, false).transform; }
        s.t.localScale = big ? new Vector3(0.13f, 0.13f, 5f) : new Vector3(0.05f, 0.05f, 3.5f); s.t.gameObject.SetActive(true); s.t.SetPositionAndRotation(at, Quaternion.LookRotation(vel)); live.Add(s);
    }
    public static void Grenade(Vector3 at, Vector3 vel) => pots.Add(new Pot { p = at, v = vel, fuse = 1.7f });
    // is there a wall of smoke between these two points?
    public static bool Smoked(Vector3 a, Vector3 b) { foreach (var c in clouds) { Vector3 d = b - a, q = c.p + Vector3.up * 1.5f - a; float t = Mathf.Clamp01(Vector3.Dot(q, d) / Mathf.Max(d.sqrMagnitude, 0.01f)); if ((q - d * t).sqrMagnitude < 4.2f * 4.2f) return true; } return false; }

    public static void Tick(float dt)
    {
        if (dt <= 0f) return; for (int i = live.Count - 1; i >= 0; i--)
        {
            var s = live[i]; float left = Mathf.Min(dt, 0.05f); bool dead = false; while (left > 0f && !dead)
            {
                float h = Mathf.Min(left, 0.01f); left -= h; Vector3 nv = s.v + (Vector3.down * 9.81f - s.v * (s.v.magnitude * (s.big ? 0.00012f : 0.0004f))) * h, step = (s.v + nv) * (0.5f * h); float len = step.magnitude; int n = Physics.RaycastNonAlloc(s.p, step / Mathf.Max(len, 1e-4f), hits, len, ~(1 << 2), QueryTriggerInteraction.Ignore), best = -1;
                for (int k = 0; k < n; k++) { if (s.from && hits[k].rigidbody == s.from.rb || s.age < 0.05f && Human.Of(hits[k].collider) == s.by && s.by) continue; if (best < 0 || hits[k].distance < hits[best].distance) best = k; }
                if (best >= 0) { Hit(s, hits[best]); dead = true; break; } s.p += step; s.v = nv; s.age += h; if (s.age > 6f || s.p.y < -4f) dead = true;
            }
            if (dead) { live.RemoveAt(i); s.t.gameObject.SetActive(false); s.by = null; s.from = null; idle.Push(s); } else s.t.SetPositionAndRotation(s.p, Quaternion.LookRotation(s.v));
        }
        for (int i = pots.Count - 1; i >= 0; i--)
        {
            var g = pots[i]; g.fuse -= dt; g.v += Vector3.down * 9.81f * dt; Vector3 step = g.v * dt; if (Physics.Raycast(g.p, step.normalized, out var h, step.magnitude + 0.05f, 1 << 0, QueryTriggerInteraction.Ignore)) { g.p = h.point + h.normal * 0.1f; g.fuse = 0f; } else g.p += step;
            if (g.fuse > 0f) { Effects.Smoke(g.p, Vector3.zero, 0.5f, new Color(0.8f, 0.8f, 0.8f, 0.3f)); continue; } pots.RemoveAt(i); Vector3 at = g.p; at.y = Mathf.Max(0f, at.y - 1.5f); clouds.Add(new Cloud { p = at, until = Time.time + 17f }); Synth.At(Synth.Thud(), g.p, 0.8f, 1.5f, 4f, 120f); for (int k = 0; k < 10; k++) Effects.Smoke(at + Random.insideUnitSphere * 1.6f + Vector3.up, Random.insideUnitSphere * 2.2f, 4.2f, new Color(0.80f, 0.81f, 0.80f, 0.55f));
        }
        float now = Time.time; for (int i = clouds.Count - 1; i >= 0; i--) { var c = clouds[i]; if (now > c.until) { clouds.RemoveAt(i); continue; } if (now < c.next) continue; c.next = now + 0.16f; clouds[i] = c; Effects.Smoke(c.p + new Vector3(Random.Range(-2.2f, 2.2f), Random.Range(0.2f, 1.6f), Random.Range(-2.2f, 2.2f)), Atmosphere.WindVec * 0.15f - Vector3.up * 0.7f, 4.6f, new Color(0.80f, 0.81f, 0.80f, 0.5f)); }
    }
    static void Hit(Shell s, RaycastHit h)
    {
        var man = Human.Of(h.collider); var veh = man ? null : Vehicle.Owner(h.collider); if (h.rigidbody && h.rigidbody.TryGetComponent<Heli>(out var heli)) heli.Damage(s.big ? 60000f : 5000f, s.by); Vector3 p = h.point + h.normal * 0.15f; bool his = s.by && s.by.IsPlayer; if (his && (man || veh)) Hud.HitMarker(false);
        if (s.big)
        {
            Effects.Explosion(p); Effects.Dust(p, h.normal, 6f); for (int i = 0; i < 10; i++) Effects.Smoke(p + Random.insideUnitSphere, h.normal * 3f + Random.insideUnitSphere * 2.5f, 2.6f, new Color(0.34f, 0.32f, 0.29f, 0.55f)); Synth.At(Synth.Explosion(), p, 1f, Random.Range(0.85f, 0.95f), 14f, 2500f); Blast.At(p, 950f, 8.5f, s.by, veh, s.from, s.soft ? 0.35f : 1f);
        }
        else
        {
            Effects.Sparks(p, h.normal); Effects.Dust(p, h.normal, 2.5f); for (int i = 0; i < 3; i++) Effects.Fire(p + Random.insideUnitSphere * 0.2f, 0.9f); Effects.Smoke(p, h.normal * 1.5f, 1.2f, new Color(0.4f, 0.38f, 0.35f, 0.5f)); Synth.At(Synth.Explosion(), p, 0.45f, Random.Range(2.0f, 2.4f), 7f, 900f); Blast.At(p, veh && veh.tank ? 150f : 210f, 2.6f, s.by, veh, s.from, s.soft ? 0.22f : 1f);
        }
    }
}

// What the gunner sees: a mark in the middle of the picture, a ring where the gun really points (it follows more slowly), round it how far the next shell is loaded, and in the sight its black frame with the scale.
public static class TankSight
{
    static PaintEl el; static Tank of; static bool zoomed; static Vector2 gunAt; static bool gunSeen; static float load; static UnityEngine.UIElements.Label text; static int said = -1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { el = null; of = null; zoomed = false; text = null; said = -1; }
    public static void Hide(Tank t) { if (of != t || el == null) return; of = null; Ui.Show(el, false); }
    public static void Show(Tank t, Camera cam, bool sight)
    {
        if (Ui.Root == null) return; if (el == null) { el = new PaintEl("fill", Paint); Ui.Root.Insert(0, el); text = Ui.Label(el, "", "shadow"); text.style.position = UnityEngine.UIElements.Position.Absolute; text.style.left = UnityEngine.UIElements.Length.Percent(50f); text.style.top = UnityEngine.UIElements.Length.Percent(61f); text.style.translate = new UnityEngine.UIElements.Translate(UnityEngine.UIElements.Length.Percent(-50f), 0f); text.style.fontSize = 20f; text.style.color = Ui.Text; }
        bool on = !Hud.MenuOpen && !Game.Over, fresh = of != t || el.visible != on; if (fresh) { of = t; el.visible = on; Ui.Show(el, true); } if (!on) return; fresh |= zoomed != sight; zoomed = sight; float full = t.Reload01; fresh |= load != full; load = full;
        Vector3 at = t.gun.position + t.gun.forward * Mathf.Max(20f, Vector3.Distance(t.gun.position, t.AimAt)); float fall = Vector3.Distance(at, t.gun.position) / t.MuzzleSpeed; at += Vector3.down * (4.905f * fall * fall); Vector3 vp = cam.WorldToViewportPoint(at); bool seen = vp.z > 0f; var mark = new Vector2(vp.x, 1f - vp.y); fresh |= gunSeen != seen || (mark - gunAt).sqrMagnitude > 1e-8f; if (fresh) { gunSeen = seen; gunAt = mark; el.MarkDirtyRepaint(); }
        int now = t.Shells * 4 + (t.Heavy ? 2 : 0) + (load < 1f ? 1 : 0); if (now != said) { said = now; text.text = t.Shells <= 0 ? "No shells left" : t.Heavy ? (load < 1f ? "Loading   " : "Ready   ") + t.Shells : t.Shells + " rounds"; }
    }
    static void Paint(UnityEngine.UIElements.Painter2D p, Rect r)
    {
        Vector2 c = new Vector2(r.width * 0.5f, r.height * 0.5f); if (zoomed)
        {   // the round window of the sight
            float R = r.height * 0.46f; p.fillColor = new Color(0f, 0f, 0f, 0.97f); p.BeginPath(); p.MoveTo(Vector2.zero); p.LineTo(new Vector2(r.width, 0f)); p.LineTo(new Vector2(r.width, r.height)); p.LineTo(new Vector2(0f, r.height)); p.ClosePath(); p.MoveTo(c + new Vector2(R, 0f)); p.Arc(c, R, UnityEngine.UIElements.Angle.Degrees(0f), UnityEngine.UIElements.Angle.Degrees(360f)); p.ClosePath(); p.Fill(UnityEngine.UIElements.FillRule.OddEven);
            p.strokeColor = Ui.A(Ui.Text, 0.75f); p.lineWidth = 2f; void Line(float x0, float y0, float x1, float y1) { p.BeginPath(); p.MoveTo(c + new Vector2(x0, y0)); p.LineTo(c + new Vector2(x1, y1)); p.Stroke(); } Line(-R * 0.7f, 0f, -26f, 0f); Line(26f, 0f, R * 0.7f, 0f); Line(0f, 26f, 0f, R * 0.55f); for (int i = 1; i <= 5; i++) { float x = R * 0.12f * i; Line(-26f - x, -6f, -26f - x, 6f); Line(26f + x, -6f, 26f + x, 6f); Line(-8f, 26f + x * 0.8f, 8f, 26f + x * 0.8f); }
        }
        p.fillColor = Ui.A(Ui.Text, 0.9f); Draw.Dot(p, c, 2.5f); p.Fill(); if (!gunSeen) return; var g = new Vector2(gunAt.x * r.width, gunAt.y * r.height); p.lineWidth = 3f; p.strokeColor = Ui.A(Ui.Text, 0.30f); Draw.ArcLine(p, g, 17f, 0f, 360f); p.strokeColor = load >= 1f ? Ui.A(Ui.Green, 0.95f) : Ui.A(Ui.Amber, 0.95f); Draw.ArcLine(p, g, 17f, -90f, -90f + 360f * load);
    }
}

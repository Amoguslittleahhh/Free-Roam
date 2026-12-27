using System.Collections.Generic;
using UnityEngine;

// The real reasons for a jam: a car that has broken down (hazard lights, bonnet smoking, cones behind it) and a lane closed for road works. One of each at most, somewhere in the streets around the player, never set up before his eyes,
// and after some minutes somewhere else. The drivers see them from afar and merge.
public static class Roadworks
{
    class Spot { public GameObject go; public Vehicle car; public Traffic.Body body; public float until; public Vector3 at; }
    static readonly Spot[] spots = new Spot[2]; static readonly float[] next = new float[2]; static GameObject cone; static bool looked; static Mesh barrier;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { spots[0] = spots[1] = null; next[0] = 25f; next[1] = 70f; cone = null; looked = false; barrier = null; timer = 0f; }
    static float timer;
    // where one is now, for the radio, the map or a job (null: none)
    public static Vector3? Breakdown => spots[0] != null ? spots[0].at : null; public static Vector3? Works => spots[1] != null ? spots[1].at : null;

    public static void Tick(Vector3 player)
    {
        timer -= Time.deltaTime; if (timer > 0f || Traffic.Rush) return; timer = 0.5f; float now = Time.timeSinceLevelLoad;
        for (int i = 0; i < 2; i++)
        {
            var s = spots[i];
            if (s != null)
            {
                float d = (s.at - player).magnitude; bool gone = i == 0 && (!s.car || s.car.driver || s.car.PlayerDriving || (s.car.transform.position - s.at).sqrMagnitude > 9f);   // somebody has driven or pushed it away
                if (gone && s.body != null) { Traffic.Fixed.Remove(s.body); s.body = null; } if (gone && s.car) { s.car.Stalled = false; s.car.Keep = false; s.car = null; }
                if (d > 330f || (now > s.until || gone) && d > 60f && !Traffic.InView(s.at, d, 300f)) { Clear(s); spots[i] = null; next[i] = now + Random.Range(60f, 160f); }
            }
            else if (now > next[i] && Budget.Free) { if (!Setup(i, player, now)) next[i] = now + 1.5f; return; }
        }
    }
    static void Clear(Spot s) { if (s.body != null) Traffic.Fixed.Remove(s.body); if (s.car) { s.car.Stalled = false; Object.Destroy(s.car.gameObject); } if (s.go) Object.Destroy(s.go); }

    static bool Setup(int kind, Vector3 player, float now)
    {
        // a stretch between two junctions, 90 to 230 m away and out of sight; not where a bus stops
        bool alongZ = Random.value < 0.5f; int span = 4, road = City.NearestRoad(alongZ ? player.x : player.z) + Random.Range(-span, span + 1), k = City.NearestRoad(alongZ ? player.z : player.x) + Random.Range(-span, span + 1); if (road < 1 || road > City.N - 1 || k < 1 || k > City.N - 2) return false;
        float mid = City.Road(k) + City.P * 0.5f + (kind == 0 ? 3f : 1f); Vector3 dir = alongZ ? (Random.value < 0.5f ? Vector3.forward : Vector3.back) : (Random.value < 0.5f ? Vector3.right : Vector3.left), S = City.KeepSide(dir); int lane = Random.value < 0.6f ? 1 : 0; float off = City.LANE * (lane == 1 ? 1.5f : 0.5f);
        Vector3 c = alongZ ? new Vector3(City.Road(road), 0f, mid) : new Vector3(mid, 0f, City.Road(road)), at = c + S * off; float d = (at - player).magnitude; if (d < 90f || d > 230f || Traffic.InView(at, d, 260f)) return false;
        foreach (var b in City.BusStops) if ((b.at - at).sqrMagnitude < 26f * 26f) return false; foreach (var v in Vehicle.All) if (v && (v.transform.position - at).sqrMagnitude < 17f * 17f) return false; if (spots[1 - kind] != null && (spots[1 - kind].at - at).sqrMagnitude < 150f * 150f) return false;
        var s = new Spot { at = at, until = now + Random.Range(300f, 540f), go = new GameObject(kind == 0 ? "Breakdown" : "Road works") }; s.go.transform.SetParent(Traffic.Root, false); float yaw = Quaternion.LookRotation(dir).eulerAngles.y;
        if (kind == 0)
        {
            var type = Random.value < 0.4f ? Vehicle.Type.Sedan : Random.value < 0.5f ? Vehicle.Type.Hatch : Vehicle.Type.Van; s.car = Vehicle.Create(Traffic.Root, type, at + Vector3.up * 0.05f, yaw + Random.Range(-3f, 3f)); s.car.Stalled = s.car.Keep = true; s.car.handbrake = true; s.car.brake = 1f;
            float back = s.car.S.L * 0.5f; Cone(s.go.transform, at - dir * (back + 5.5f) + S * 0.9f); Cone(s.go.transform, at - dir * (back + 7.5f)); Cone(s.go.transform, at - dir * (back + 9.5f) - S * 0.9f);
        }
        else
        {
            const float L = 8f; s.body = new Traffic.Body { p = at, f = dir, hl = L + 0.3f, hw = 1.25f, dead = true, stand = 99f }; Traffic.Fixed.Add(s.body); float inner = lane == 1 ? -1f : 1f;   // the side towards the lane that stays open
            for (int i = 0; i < 4; i++) Cone(s.go.transform, at - dir * (L - 0.3f + i * 1.6f) + S * inner * (1.35f - (3 - i) * 0f - i * 0.75f)); for (int i = 0; i < 6; i++) Cone(s.go.transform, at + dir * (-L + 1.5f + i * 2.9f) + S * inner * 1.45f);
            Barrier(s.go.transform, at - dir * (L - 1.2f), yaw); Barrier(s.go.transform, at + dir * L, yaw);
            // the hole they are digging: broken asphalt, a heap of earth, a roll of pipe
            var kt = new Kit { at = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one) }; kt.Of(new Color(0.10f, 0.085f, 0.07f), 0.1f).Box(-0.9f, 0f, -3.5f, 0.9f, 0.018f, 3.2f, false); kt.Of(new Color(0.30f, 0.22f, 0.15f), 0.05f); kt.mb.Sphere(kt.at.MultiplyPoint3x4(new Vector3(0f, 0f, 4.8f)), new Vector3(1.0f, 0.62f, 1.3f), 10); kt.Of(new Color(0.16f, 0.17f, 0.19f), 0.5f); for (int i = 0; i < 3; i++) kt.Rod(new Vector3(-0.35f + i * 0.35f, 0.13f, -6.0f), new Vector3(-0.35f + i * 0.35f, 0.13f, -3.9f), 0.12f, 10);
            var r = kt.Emit(s.go.transform, "works", null); var col = s.go.AddComponent<BoxCollider>(); col.center = at + dir * 4.8f + Vector3.up * 0.25f; col.size = alongZ ? new Vector3(1.6f, 0.5f, 2.2f) : new Vector3(2.2f, 0.5f, 1.6f);
        }
        spots[kind] = s; return true;
    }
    // light enough to be knocked over
    static void Cone(Transform parent, Vector3 p)
    {
        if (!looked) { looked = true; cone = Resources.Load<GameObject>("Props/Cone/Cone"); } var g = new GameObject("cone"); g.transform.SetParent(parent, false); g.transform.SetPositionAndRotation(p + Vector3.up * 0.02f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f)); g.layer = Human.RAGDOLL;
        if (cone) { var m = Object.Instantiate(cone, g.transform, false); m.name = "model"; foreach (var t in m.GetComponentsInChildren<Transform>()) t.gameObject.layer = Human.RAGDOLL; foreach (var c in m.GetComponentsInChildren<Collider>()) Object.Destroy(c); }
        else { var k = new Kit(); k.Of(Kit.Dark).Box(-0.18f, 0f, -0.18f, 0.18f, 0.04f, 0.18f); k.Of(new Color(0.95f, 0.30f, 0.05f)); k.mb.Cylinder(new Vector3(0f, 0.04f, 0f), new Vector3(0f, 0.70f, 0f), 0.135f, 0.03f, 12); k.Of(Kit.White); k.mb.Cylinder(new Vector3(0f, 0.34f, 0f), new Vector3(0f, 0.48f, 0f), 0.094f, 0.072f, 12); k.Emit(g.transform, "cone", null).gameObject.layer = Human.RAGDOLL; }
        var rb = g.AddComponent<Rigidbody>(); rb.mass = 3.2f; rb.centerOfMass = Vector3.up * 0.12f; var b = g.AddComponent<BoxCollider>(); b.center = Vector3.up * 0.34f; b.size = new Vector3(0.26f, 0.68f, 0.26f); rb.Sleep();
    }
    static void Barrier(Transform parent, Vector3 p, float yaw)
    {
        if (!barrier)
        {
            var k = new Kit(); k.Of(Kit.Dark); for (int s = -1; s <= 1; s += 2) { k.Box(s * 0.72f - 0.03f, 0f, -0.28f, s * 0.72f + 0.03f, 0.05f, 0.28f); k.Box(s * 0.72f - 0.025f, 0f, -0.025f, s * 0.72f + 0.025f, 1.05f, 0.025f); }
            for (int row = 0; row < 2; row++) for (int i = 0; i < 6; i++) k.Of((i + row) % 2 == 0 ? new Color(0.95f, 0.36f, 0.05f) : Kit.White).Box(-0.84f + i * 0.28f, 0.55f + row * 0.27f, -0.035f, -0.56f + i * 0.28f, 0.75f + row * 0.27f, 0.035f); barrier = k.ToMesh("barrier");
        }
        var g = GameKit.Render(parent, "barrier", barrier, CityArt.Paint()); g.layer = Human.RAGDOLL; g.transform.SetPositionAndRotation(p + Vector3.up * 0.02f, Quaternion.Euler(0f, yaw, 0f)); var rb = g.AddComponent<Rigidbody>(); rb.mass = 14f; var b = g.AddComponent<BoxCollider>(); b.center = new Vector3(0f, 0.53f, 0f); b.size = new Vector3(1.7f, 1.05f, 0.5f); rb.Sleep();
    }
}

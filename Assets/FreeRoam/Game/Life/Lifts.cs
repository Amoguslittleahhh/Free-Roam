using UnityEngine;

// The lift of the building the player is in: one cabin with doors at both ends (those of the housing blocks open to the street side at the bottom and to the corridor further up). It is called with the button, the storey is chosen inside,
// the doors close, and while it travels the old storey is taken down and the new one put up behind the closed doors. 1.6 m/s, but never longer than about seven seconds.
public static class Lifts
{
    enum State { Gone, Shut, Called, Opening, Open, Closing, Riding }
    static State state; static Transform cabin; static readonly Transform[] leaf = new Transform[4]; static Transform display; static Mesh digits; static readonly System.Collections.Generic.List<Mesh> meshes = new System.Collections.Generic.List<Mesh>(); static Material[] skin; static Interact.Spot call, inside; static float t, gap, idle, rideT, rideLen; static int to, from, shown = -999; static bool back, wasThird, voided; static Light lamp; static AudioSource hum;
    const float W = 0.75f, D = 0.6f, H = 2.25f, DOOR = 0.45f; static readonly GameKit.MB mb = new GameKit.MB();   // half width, half depth, height, half the width of the door
    public static bool Riding => state == State.Riding; public static bool Moving => state == State.Riding || state == State.Closing && voided;
    public static void Reset() { state = State.Gone; cabin = display = null; digits = null; meshes.Clear(); skin = null; call = inside = null; lamp = null; hum = null; shown = -999; voided = false; for (int i = 0; i < 4; i++) leaf[i] = null; }
    public static void Gone() { if (state == State.Gone && !cabin) return; if (state == State.Riding || state == State.Closing) View(false); state = State.Gone; voided = false; Interact.Remove(call); Interact.Remove(inside); call = inside = null; if (cabin) Object.Destroy(cabin.gameObject); if (digits) Object.Destroy(digits); foreach (var m in meshes) if (m) Object.Destroy(m); meshes.Clear(); cabin = display = null; digits = null; lamp = null; hum = null; shown = -999; }

    // a storey with a lift has been put up: the cabin stands behind its doors, shut (or, at the end of a ride, is carried there with whoever is in it)
    internal static void Stand(Shell s)
    {
        Make(); var (at, rot, rear) = s.lift.Value; back = rear; Interact.Remove(call); call = Interact.Add(s.landing.Value, 1.5f, () => state == State.Called ? "The lift is coming" : "Call the lift", _ => Call(), () => (state == State.Shut || state == State.Called) && !In(Player.I)); if (state == State.Riding) return; cabin.SetPositionAndRotation(at, Quaternion.Euler(0f, rot * 90f, 0f)); state = State.Shut; gap = 0f; Doors(); Show(s.floor);
    }
    static void Call() { if (state != State.Shut) return; state = State.Called; t = Random.Range(1.2f, 3.6f); Synth.At(Synth.Click(), call.at + Vector3.up, 0.5f); }
    static bool In(Player p) { if (!p || !cabin) return false; Vector3 l = cabin.InverseTransformPoint(p.transform.position); return Mathf.Abs(l.x) < W + 0.05f && Mathf.Abs(l.z) < D + 0.02f && l.y > -0.5f && l.y < 1f; }
    static bool InDoor(Player p) { if (!p || !cabin) return false; Vector3 l = cabin.InverseTransformPoint(p.transform.position); return Mathf.Abs(l.x) < W + 0.2f && Mathf.Abs(l.z) < D + 0.75f && l.y > -0.5f && l.y < 1f; }
    static void Choose() { var p = Interiors.Inside; if (p == null || state != State.Open) return; int at = Interiors.Floor; Interiors.ChooseFloor(p, at, fl => { if (fl != at && state == State.Open && In(Player.I)) Close(fl); }); }
    static void Close(int floor) { to = floor; from = Interiors.Floor; state = State.Closing; voided = true; Slide(); }
    static void Slide() { if (cabin) Synth.At(Synth.Noise("lift door", 0.7f, 0.6f, 900f), cabin.position + Vector3.up, 0.35f, 1f, 1.5f, 25f); }
    static void Ding() { if (cabin) Synth.Play(Sounds.liftBell, cabin.position + Vector3.up * 2f, 0.5f, 1f, 1.5f, 30f); }

    // from the void deck of a housing block: through a short fade he stands in the closed cabin, which is on its way
    public static void From(Place p, int floor)
    {
        if (Interiors.Busy || floor <= 0) return; Synth.Play2D(Synth.Click(), 0.5f); Hud.Fade(() =>
        {
            var me = Player.I; if (!me || me.car || me.body.Dead || me.body.Ragdolled || Game.Over || Interiors.Inside != null) return; var s = new Shell(p, 0, -1); var plan = s.Plan(); while (plan.MoveNext()) { } if (!s.lift.HasValue) { return; }
            var (at, rot, rear) = s.lift.Value; back = rear; Make(); cabin.SetPositionAndRotation(at, Quaternion.Euler(0f, rot * 90f, 0f)); gap = 0f; Doors(); to = floor; from = 0; me.MoveTo(at + Vector3.up * 0.03f, rot * 90f + 180f); Set(p); Interiors.Hold(p.solid);
        }, 0.35f);
    }
    // off it goes: the old storey away, the new one begun
    static void Set(Place p)
    {
        state = State.Riding; voided = true; float up = Mathf.Abs(p.LevelOf(to + 1) - p.LevelOf(from + 1)); rideLen = Mathf.Clamp(up / 1.6f, 2.2f, 7f); rideT = 0f; Interiors.Dismiss(); Interiors.Ride(p, to); var me = Player.I; wasThird = !me.FirstPerson; if (wasThird) me.SetFirstPerson(true); View(true); if (!hum) { hum = Synth.Loop(cabin.gameObject, Synth.Motor(), 0f, 1.5f, 12f); hum.pitch = 0.22f; } lamp.enabled = true;
    }
    static void View(bool riding) { if (riding || !wasThird) return; wasThird = false; var p = Player.I; if (p && p.FirstPerson && !p.car && !p.body.Dead) p.SetFirstPerson(false); }

    public static void Tick(Player p)
    {
        if (state == State.Gone || !cabin) return; float dt = Time.deltaTime; if (dt <= 0f) return; if (lamp) lamp.intensity = Mathf.Lerp(0.5f, 0.9f, 1f - DayNight.Night01) * 0.9f;
        switch (state)
        {
            case State.Shut: lamp.enabled = false; break;
            case State.Called: t -= dt; if (t <= 0f) { Ding(); Slide(); state = State.Opening; idle = 0f; } break;
            case State.Opening: lamp.enabled = true; gap = Mathf.MoveTowards(gap, 1f, dt / 0.9f); Doors(); if (gap >= 1f) state = State.Open; break;
            case State.Open: idle = InDoor(p) ? 0f : idle + dt; if (wasThird && !In(p)) View(false); if (idle > 5f) { View(false); state = State.Closing; voided = false; Slide(); } break;
            case State.Closing:
                gap = Mathf.MoveTowards(gap, 0f, dt / 0.9f); Doors(); bool here = In(p); if (voided ? !here || p.body.Dead : InDoor(p)) { state = State.Opening; voided = false; Slide(); break; }   // somebody is in the door, or he has stepped out again
                if (gap > 0f) break; if (voided && Interiors.Inside != null) Set(Interiors.Inside); else { state = State.Shut; voided = false; } break;
            case State.Riding:
                rideT += dt; float u = Mathf.Clamp01(rideT / rideLen); if (hum) hum.volume = 0.10f * Mathf.Clamp01(Mathf.Min(rideT, rideLen - rideT) * 2f); Show(Mathf.RoundToInt(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, u)))); if (u < 1f || Game.Over || p.body.Dead) break; var s = Interiors.Ready(); if (s == null || !s.lift.HasValue) { if (s != null || !Interiors.Coming && rideT > rideLen + 6f) { p.MoveTo(Interiors.DoorOf(Interiors.Inside) + Vector3.up * 0.05f, Shell.Yaw(Interiors.Inside.outward)); Interiors.Leave(); } break; }
                Arrive(p, s); break;
        }
    }
    // the cabin and whoever stands in it come to rest at the new storey; behind closed doors nobody can tell that it was all at once
    static void Arrive(Player p, Shell s)
    {
        var (at, rot, rear) = s.lift.Value; Vector3 l = cabin.InverseTransformPoint(p.transform.position); l.x = Mathf.Clamp(l.x, -W + 0.3f, W - 0.3f); l.z = Mathf.Clamp(l.z, -D + 0.3f, D - 0.3f); l.y = 0.03f; float turn = Mathf.DeltaAngle(cabin.eulerAngles.y, rot * 90f); cabin.SetPositionAndRotation(at, Quaternion.Euler(0f, rot * 90f, 0f)); bool was = p.cc.enabled; p.cc.enabled = false; p.transform.position = cabin.TransformPoint(l); p.cc.enabled = was; if (Mathf.Abs(turn) > 1f) p.MoveTo(p.transform.position, p.Yaw + turn); Physics.SyncTransforms(); FrameGen.Cut();
        back = rear; voided = false; Show(s.floor); Ding(); Slide(); state = State.Opening; idle = 0f; if (hum) hum.volume = 0f;
    }

    // ---------- the cabin ----------
    static void Doors()
    {
        for (int i = 0; i < 4; i++) { bool rear = i >= 2; float open = rear == back ? gap : 0f, side = i % 2 == 0 ? -1f : 1f; if (leaf[i]) leaf[i].localPosition = new Vector3(side * (DOOR * 0.5f + open * (DOOR - 0.03f)), 0f, (rear ? 1f : -1f) * (D + 0.055f)); }
    }
    static void Show(int floor)
    {
        if (floor == shown || !display) return; shown = floor; mb.v.Clear(); mb.n.Clear(); mb.uv.Clear(); mb.t.Clear(); string s = floor == 0 ? "G" : (floor + 1).ToString(); CityArt.Write(mb, s, CityArt.YELLOW, new Vector3(-0.58f, 1.62f, -D + 0.012f), Vector3.left, Vector3.forward, 0.09f, 0.3f, 0.2f); CityArt.Write(mb, s, CityArt.YELLOW, new Vector3(0.58f, 1.62f, D - 0.012f), Vector3.right, Vector3.back, 0.09f, 0.3f, 0.2f);
        digits.Clear(); digits.SetVertices(mb.v); digits.SetNormals(mb.Normals); digits.SetUVs(0, mb.uv); digits.SetTriangles(mb.t, 0); digits.RecalculateBounds();
    }
    static void Make()
    {
        if (cabin) return; var go = new GameObject("lift"); cabin = go.transform; cabin.SetParent(Game.Root, false); var body = Shell.Cabin(W, D, H, DOOR); var panel = Shell.LiftLeaf(DOOR, 2.1f); skin = Interiors.Skins(); foreach (var (layer, q) in body) { var m = City.ToMesh(q, "lift", false); meshes.Add(m); GameKit.Render(cabin, "lift", m, skin[layer], false); }
        void Solid(Vector3 lo, Vector3 hi) { var c = go.AddComponent<BoxCollider>(); c.center = (lo + hi) * 0.5f; c.size = hi - lo; } Solid(new Vector3(-W - 0.1f, -0.3f, -D - 0.1f), new Vector3(W + 0.1f, 0f, D + 0.1f)); Solid(new Vector3(-W - 0.1f, H, -D - 0.1f), new Vector3(W + 0.1f, H + 0.1f, D + 0.1f)); foreach (float e in new[] { -1f, 1f }) { Solid(new Vector3(e < 0f ? -W - 0.1f : W, 0f, -D - 0.03f), new Vector3(e < 0f ? -W : W + 0.1f, H, D + 0.03f)); foreach (float z in new[] { -1f, 1f }) Solid(new Vector3(e < 0f ? -W : DOOR, 0f, z < 0f ? -D - 0.03f : D), new Vector3(e < 0f ? -DOOR : W, H, z < 0f ? -D : D + 0.03f)); }
        var door = City.ToMesh(panel, "lift door", false); meshes.Add(door); for (int i = 0; i < 4; i++) { leaf[i] = GameKit.Render(cabin, "lift door", door, skin[1], false).transform; var c = leaf[i].gameObject.AddComponent<BoxCollider>(); c.center = new Vector3(0f, 1.05f, 0f); c.size = new Vector3(DOOR, 2.1f, 0.04f); if (i % 2 == 0) { var seal = new Kit(); seal.Of(Kit.Rubber, 0.1f).Box(DOOR * 0.5f - 0.02f, 0f, i >= 2 ? 0.02f : -0.032f, DOOR * 0.5f + 0.02f, 2.1f, i >= 2 ? 0.032f : -0.02f); seal.Emit(leaf[i], "seal", null, false); } }   // (rubber where the leaves meet: no light comes through)
        digits = new Mesh { name = "lift number" }; digits.MarkDynamic(); display = GameKit.Render(cabin, "number", digits, skin[3], false).transform; lamp = new GameObject("lift light").AddComponent<Light>(); lamp.transform.SetParent(cabin, false); lamp.transform.localPosition = new Vector3(0f, H - 0.35f, 0f); lamp.type = LightType.Point; lamp.range = 3.2f; lamp.shadows = LightShadows.None; lamp.color = new Color(1f, 0.97f, 0.92f); lamp.enabled = false;
        inside = Interact.Add(new Vector3(0f, 0.1f, 0f), 1.1f, "Choose a storey", _ => Choose(), () => state == State.Open && In(Player.I), cabin); Interiors.LightNow(); gap = 0f; Doors();
    }
}

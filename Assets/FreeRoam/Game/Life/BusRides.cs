using UnityEngine;

// Standing in something that moves: a bus, a train. The player is carried along with the cabin, stays inside it whatever happens, and sees it with his own eyes (from behind the shoulder the view would be all wall).
public static class Rides
{
    public static Transform In { get; private set; } static Bounds room; static bool wasThird, wasOver; static Light lamp; static float yawWas; static Vector3 posWas;
    public static float Turned { get; private set; }     // degrees the cabin has turned in this frame, for the view (Player: yaw += Rides.TakeTurn())
    public static Vector3 Carried { get; private set; }  // metres it has moved in this frame
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { In = null; lamp = null; Turned = 0f; wasOver = false; Carried = Vector3.zero; wasThird = false; }
    public static float TakeTurn() { float t = Turned; Turned = 0f; return t; }

    // put the player inside: at = where his feet stand, in the cabin's own space
    public static void Board(Player p, Transform cabin, Vector3 at, float yaw, Bounds inside) { if (In && In != cabin) Leave(); p.MoveTo(cabin.TransformPoint(at), yaw); Adopt(p, cabin, inside); }
    // he has walked in himself
    public static void Adopt(Player p, Transform cabin, Bounds inside)
    {
        room = inside; if (In == cabin) return; bool third = In ? wasThird : !p.FirstPerson; In = cabin; wasThird = third; p.transform.SetParent(cabin, true); yawWas = cabin.eulerAngles.y; posWas = cabin.position; Turned = 0f; if (!p.FirstPerson) p.SetFirstPerson(true); Physics.SyncTransforms();
    }
    // out again: he stays where he stands
    public static void Leave()
    {
        var was = In; In = null; Turned = 0f; Carried = Vector3.zero; if (lamp) lamp.enabled = false; var p = Player.I; if (!p || !was) return; if (p.transform.parent == was) p.transform.SetParent(Game.Root, true); if (wasThird && p.FirstPerson && !p.car && !p.body.Dead) p.SetFirstPerson(false); Physics.SyncTransforms();
    }
    public static bool Room(Bounds inside) { room = inside; return In; }
    // the cabin has moved (called by whoever moves it, every frame). shut: its doors are closed, so nobody can be anywhere but inside
    public static void Moved(Transform cabin, bool shut = true)
    {
        if (In != cabin || !cabin) return; var p = Player.I; if (!p || p.transform.parent != cabin || wasOver && !Game.Over) { wasOver = false; Leave(); return; } wasOver = Game.Over;   // put down elsewhere, in a car, or awake again in hospital or at the station
        float yaw = cabin.eulerAngles.y; Turned += Mathf.DeltaAngle(yawWas, yaw); yawWas = yaw; Carried = cabin.position - posWas; posWas = cabin.position;
        if (!p.body.Dead && !p.body.Ragdolled)
        {
            Vector3 l = p.transform.localPosition, c = room.ClosestPoint(l); if (shut && (l - c).sqrMagnitude > 1e-6f) p.transform.localPosition = c;
        }
        Physics.SyncTransforms();   // walls, floor and player move together: the next step is taken inside the cabin as if it stood still
        float night = Mathf.Max(DayNight.Night01, 0.25f);   // it is never dark inside
        if (!lamp) { lamp = new GameObject("cabin light").AddComponent<Light>(); lamp.transform.SetParent(Game.Root, false); lamp.type = LightType.Point; lamp.range = 9f; lamp.color = new Color(1f, 0.96f, 0.88f); lamp.shadows = LightShadows.None; } lamp.enabled = true; lamp.intensity = 1.6f * night; lamp.transform.position = p.transform.position + Vector3.up * 1.95f;
    }
}

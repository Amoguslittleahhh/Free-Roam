using System;
using UnityEngine;
using UnityEngine.InputSystem;

// A meal at a hawker centre: pay at the stall, wait for the number, carry the tray to a free stool, eat bite by bite (the plate empties), and take the tray back, as the law now has it. Those who sit there eating have something in front of them, too.
public static class Meals
{
    enum State { None, Cooking, Ready, Carrying, Sitting, Done } static State state; static Dish dish; static float at, bite, turn; static int number, bites, left, warnings; static Vector3 stall; static Peds.Seat seat; static Transform tray, food; static Interact.Spot spot; static bool third;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { state = State.None; dish = null; seat = null; tray = food = null; spot = null; warnings = 0; }
    public static bool Sitting => state == State.Sitting; const int BITES = 9;

    // paid for: false when there is no table anywhere near (then he eats standing, as before)
    public static bool Order(Dish d)
    {
        var p = Player.I; if (!p || p.car || state == State.Cooking || state == State.Ready || state == State.Sitting || Peds.FreeTable(p.Where, 45f) == null) return false; Clear();
        if (spot == null) { spot = new Interact.Spot { radius = 2.2f, text = Text, use = Use }; Interact.Finder(Offer); } dish = d; stall = p.Where; number = UnityEngine.Random.Range(11, 88); at = Time.time + (d.sort == Dish.Sort.Drink ? 3.5f : UnityEngine.Random.Range(6f, 10f)); state = State.Cooking; Hud.Toast(d.name + ": number " + number + ", ready in a moment"); return true;
    }
    static void Clear() { if (tray) UnityEngine.Object.Destroy(tray.gameObject); tray = food = null; state = State.None; if (seat != null) { seat.taken = false; seat = null; } var p = Player.I; if (p && p.body) { p.body.EatFrom = null; p.body.Tray = null; } }

    static string Text() => state == State.Ready ? "Take your tray: " + dish.name : state == State.Carrying ? "Sit down and eat" : state == State.Done ? "Return your tray" : "";
    static Interact.Spot Offer(Player p)
    {
        if (state == State.None || state == State.Cooking || p.car) return null; Vector3 me = p.Where;
        if (state == State.Ready || state == State.Done) { spot.at = me; return (stall - me).sqrMagnitude < 2.2f * 2.2f ? spot : null; }
        if (state == State.Carrying) { var q = Peds.FreeTable(me, 1.5f); if (q == null) return null; spot.at = me; return spot; } return null;
    }
    static void Use(Player p)
    {
        if (state == State.Ready) { if (p.arms.Cur != null && !p.arms.Cur.d.melee) p.Equip(0); tray = DishLook.Make(dish.id, p.transform, true, out food); p.body.Tray = tray; state = State.Carrying; Synth.Play2D(Synth.Tinkle(), 0.25f); Hud.Toast("Find a free stool"); }
        else if (state == State.Carrying) Sit(p, Peds.FreeTable(p.Where, 1.5f));
        else if (state == State.Done) { Clear(); Synth.Play2D(Synth.Tinkle(), 0.3f); Hud.Toast("Tray returned. The birds and the cleaners thank you", Hud.Note.Good); }
    }
    static void Sit(Player p, Peds.Seat q)
    {
        if (q == null || !tray) return; seat = q; q.taken = true; state = State.Sitting; bites = 0; left = BITES; bite = 1.0f; turn = 0f; third = !p.FirstPerson; if (p.FirstPerson) p.SetFirstPerson(false); p.cc.enabled = false; var rot = Quaternion.Euler(0f, q.yaw, 0f); Vector3 ground = Peds.Flat(q.at); p.transform.SetPositionAndRotation(ground, rot); var b = p.body; b.Tray = null; b.Velocity = Vector3.zero; b.SeatDrop = q.at.y - ground.y; b.Seated = true; b.transform.SetPositionAndRotation(q.at, rot);
        tray.SetParent(Game.Root, true); tray.SetPositionAndRotation(ground + rot * new Vector3(0f, 0.765f, 0.60f), rot); Physics.SyncTransforms(); b.EatFrom = tray.position + Vector3.up * 0.06f; b.EatT = 0f; p.LookFrom(q.yaw + 148f, 16f); Hud.Hint("meal", "W", "Get up");
    }
    // in place of walking, while he sits (Player.Update)
    public static void Drive(Player p, Keyboard kb)
    {
        float dt = Time.deltaTime; var b = p.body; bool up = kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame && bites > 0; if (b.Dead || b.Ragdolled || seat == null) { b.Seated = false; b.EatFrom = null; Clear(); return; }
        if (left > 0 && !up)
        {   // down to the plate, up to the mouth
            bite += dt / 1.55f; float t = Mathf.Repeat(bite, 1f); b.EatT = t < 0.42f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.42f, t)) : t < 0.58f ? 1f : Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.58f, 0.88f, t));
            if (t >= 0.44f && turn < 0.44f) { bites++; left--; p.gear.Nibble(dish, 1f / BITES); DishLook.Eaten(food, bites / (float)BITES); Days.Skip(dish.minutes / 60f / BITES); } turn = t; if (left == 0) { b.EatFrom = null; Hud.Toast(dish.name + ": " + dish.Effect, Hud.Note.Good); } return;
        }
        b.EatFrom = null; if (!up && left == 0) { turn += dt; if (turn < 2.2f) return; }
        // up again: beside the stool, the tray in his hands
        b.Seated = false; var rot = Quaternion.Euler(0f, seat.yaw, 0f); Vector3 to = Peds.Flat(seat.at - rot * Vector3.forward * 0.55f); seat.taken = false; seat = null; p.MoveTo(to + Vector3.up * 0.05f, rot.eulerAngles.y); if (!third) p.SetFirstPerson(true); state = State.Done; if (tray) { tray.SetParent(p.transform, false); tray.localPosition = Vector3.zero; tray.localRotation = Quaternion.identity; b.Tray = tray; }
    }
    public static void Tick(Player p)
    {
        if (state == State.None) return; if (state == State.Cooking && Time.time > at) { state = State.Ready; at = Time.time + 90f; Synth.Play2D(Synth.Tinkle(), 0.5f); Hud.Toast("Number " + number + "! Your " + dish.name + " is ready", Hud.Note.Good); }
        float far = (p.Where - stall).magnitude; if (state == State.Ready && (Time.time > at || far > 90f)) { Hud.Toast("Nobody came for number " + number + ". The stall gave it away", Hud.Note.Bad); Clear(); return; }
        if (state == State.Carrying || state == State.Done)
        {
            if (p.body.Dead || p.body.Ragdolled || p.car || p.arms.Cur != null && !p.arms.Cur.d.melee) { bool dropped = state == State.Carrying; Clear(); if (dropped) Hud.Toast("There goes your lunch", Hud.Note.Bad); return; }
            if (far > 55f) { bool full = state == State.Carrying; Clear(); warnings++; if (full) Hud.Toast("The stall wants its tray back: your food stays here", Hud.Note.Bad); else if (warnings < 2) Hud.Toast("You left your tray. A written warning: next time it is a fine", Hud.Note.Bad); else { Purse.Pay((int)Math.Min(30000, Purse.Have)); Hud.Toast("Tray not returned, second offence: fined $300", Hud.Note.Bad); } }
        }
    }
    // somebody else's meal, on the table before his seat
    public static Transform Serve(Human h, Peds.Seat q)
    {
        if (!h || q == null || !q.table) return null; var rot = Quaternion.Euler(0f, q.yaw, 0f); var t = DishLook.Make(Food.Hawker[UnityEngine.Random.Range(0, Food.Hawker.Length)], Peds.Root, UnityEngine.Random.value < 0.6f, out _); t.SetPositionAndRotation(Peds.Flat(q.at) + rot * new Vector3(0f, 0.765f, 0.60f), rot); t.SetParent(h.transform, true); h.EatFrom = t.position + Vector3.up * 0.06f; return t;
    }
}

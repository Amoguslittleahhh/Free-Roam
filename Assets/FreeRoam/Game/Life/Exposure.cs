using System.Collections.Generic;
using UnityEngine;

// Private guns are illegal here, so it matters who can see one. In the hand everybody sees it; a pistol at the hip disappears under the shirt and a long gun in a bag it fits into (key J, Player.HideGuns).
// Whoever sees a gun reacts as they are: stares, steps back, films, runs, phones the police. Officers act at once. Shopkeepers serve nobody who carries one openly.
public static class Exposure
{
    public enum State { None, Suspicious, Handgun, LongGun }
    public static State Now { get; private set; }
    public static bool InHand { get; private set; }     // the gun they see is in his hand, not on his body
    public static bool Hidden { get; private set; }     // he is armed, and nobody sees it
    public static string Text { get; private set; } = "";   // for the display: what others can see
    static float lookT, warnT = -99f, alarmT = -99f, sayT, gap;   // gap: seconds since the same person looked last
    static int at;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Now = State.None; InHand = Hidden = false; Text = ""; lookT = sayT = 0f; warnT = alarmT = -99f; at = 0; }

    public static void Tick(Player p)
    {
        if (!p) return; if (Time.time >= lookT || Time.time < lookT - 1f) { lookT = Time.time + 0.1f; Look(p); }
        if (Game.Over || p.body.Dead) return; int looks = Mathf.Min(3, Peds.People.Count); gap = looks > 0 ? Mathf.Min(1f, Time.deltaTime * Peds.People.Count / looks) : 0f; for (int n = looks; n > 0; n--) { at = (at + 1) % Peds.People.Count; Eyes(p, Peds.People[at]); }
    }

    static void Look(Player p)
    {
        var g = p.gear; var cur = p.arms.Cur; State s = State.None; InHand = Hidden = false; string t = "";
        if (!p.car)
        {
            if (cur != null && !cur.d.melee && !p.body.HandsUp) { s = cur.d.handgun ? State.Handgun : State.LongGun; InHand = true; t = cur.d.handgun ? "Gun in your hand: everybody sees it" : "Long gun in your hands: everybody sees it"; }
            bool hip = false, back = false, any = false; foreach (var x in p.arms.slots) { if (x.d.melee || x == cur && InHand) continue; any = true; if (g.gunsHidden && g.CanHide(x.d)) continue; if (x.d.handgun) hip = true; else back = true; }
            if (!InHand)
            {
                if (back) { s = State.LongGun; t = "Long gun on your back: everybody sees it"; } else if (hip) { s = State.Handgun; t = "Pistol at your hip, in plain sight"; }
                else { foreach (var a in g.worn.Values) if (!a.legal) { s = State.Suspicious; t = "Body armour draws looks"; break; } if (any) { Hidden = true; if (s == State.None) t = "Armed, out of sight"; } }
            }
        }
        Now = s; Text = t;
    }
    // may he be served? False when there is a gun in sight: the first time a warning, then the alarm. (Shops ask this before they open the counter.)
    public static bool Served(Vector3 counter)
    {
        if (Now < State.Handgun || Creative.On) return true; float now = Time.time; if (now - warnT > 40f && !InHand) { warnT = now; Hud.Toast("\"We don't serve anybody with a gun. Put it away or go.\"", Hud.Note.Bad); return false; }
        if (now - alarmT > 60f) { alarmT = now; Crime.Alarm(counter, InHand ? 2 : 1, 5f); Hud.Toast("The shopkeeper has pressed the alarm", Hud.Note.Police); } else Hud.Toast("Nobody serves you here", Hud.Note.Bad); return false;
    }

    static readonly string[] stare = { "Is that... a real gun?", "Eh, that one is real or not?", "Don't look, just walk.", "Wah. In this country?", "Is there a film shoot today?" }, back = { "I don't want any trouble, okay?", "Okay okay, I'm going.", "Please, I've got children.", "Relax ah, boss. Relax." };
    // one pair of eyes: does this person see it, and what then?
    static void Eyes(Player p, Human h)
    {
        if (!h || h.Dead || h.Ragdolled || h.IsPlayer || Now == State.None && !Hidden) return; Vector3 d = p.transform.position - h.transform.position; float m = d.magnitude, now = Time.time, range = Mathf.Lerp(25f, 13f, DayNight.Night01);
        if (m > range || p.car || m > 2f && Vector3.Dot(h.transform.forward, d) < 0.25f * m) return; bool cop = h.IsCop;
        if (cop)
        {
            if (Crime.Stars > 0 || Time.time < sayT) return; bool sees = Now >= State.Handgun ? Random.value < gap * 2.5f : Hidden && m < 3f && Random.value < gap * 0.06f;   // (by the second, not by the frame: at 120 frames he was found out twice as often)
            if (!sees || !Crime.CanSee(h, p.transform.position)) return;   // a bulge under the shirt, now and then
            sayT = now + 3f; Crime.Report(Crime.Kind.GunSeen, p.transform.position, p.body); if (Now < State.Handgun) Peds.Say(h, "Excuse me. What's that under your shirt?"); return;
        }
        if (Now < State.Suspicious) return; var w = h.Walker; if (!w || !w.Calm || w.Following || Talk.With == h) return; var who = w.who; if (now - who.gunAt < 24f) return; if (!Crime.CanSee(h, p.transform.position)) return;
        bool again = who.gunAt > 0f; who.gunAt = now; if (Now == State.Suspicious) { if (Random.value < 0.4f) w.React(Ped.Reaction.Stare, p.transform.position, 1.6f); return; } if (who.lead) return;
        float severe = (Now == State.LongGun ? 1f : 0.8f) * (InHand ? 1f : Now == State.LongGun ? 0.6f : 0.35f), fear = severe * (1.25f - who.nerve) * Mathf.Lerp(1.1f, 0.6f, m / range); bool aims = p.Raised && Vector3.Angle(p.body.AimPoint - p.body.Center, h.Center - p.body.Center) < 25f;
        if (aims || fear > 0.72f) w.React(Ped.Reaction.Run, p.transform.position, aims ? 10f : 6f);
        else if (fear > 0.42f) { w.React(Ped.Reaction.BackAway, p.transform.position, Random.Range(2f, 3.5f)); if (m < 7f && Random.value < 0.6f) Peds.Say(h, back[Random.Range(0, back.Length)]); }
        else if (who.nerve > 0.45f && Random.value < 0.25f) w.React(Ped.Reaction.Film, p.transform.position, Random.Range(5f, 9f));
        else { w.React(Ped.Reaction.Stare, p.transform.position, Random.Range(1.5f, 3f)); if (m < 6f && Random.value < 0.45f) Peds.Say(h, stare[Random.Range(0, stare.Length)]); }
        if (!again && Crime.Calls.Count < 2 && Random.value < who.civic * severe * 0.55f) Crime.Begin(h, 1, p.transform.position, "there is a person with a gun", fear > 0.72f ? Random.Range(6f, 10f) : Random.Range(3f, 6f));
    }
}

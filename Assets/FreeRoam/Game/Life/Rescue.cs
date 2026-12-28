using System.Collections.Generic;
using UnityEngine;

// Ambulance and fire engine. Somebody lying in the street near the player, or a burning wreck, is reported; half a minute later help comes along the roads with lights and siren, stops at the kerb beside the place, and its crew does what it came for:
// the two of the ambulance kneel down by the wounded (who then stand up again) or take the dead away; the firefighters put the fire out and have the wreck removed. While shots are fired they keep away. One of each at a time.
public static class Rescue
{
    enum Step { None, Drive, Walk, Work, Back } class Team { public bool fire; public Step step; public Vehicle v; public Driver d; public Vector3 at; public Human man; public Vehicle wreck; public readonly List<Human> crew = new List<Human>(); public float t, next, puff; public int there; }
    static readonly Team ambulance = new Team(), engine = new Team { fire = true }; static float look; static readonly Dictionary<Object, float> since = new Dictionary<Object, float>(); static readonly HashSet<Object> done = new HashSet<Object>(); static readonly List<Object> gone = new List<Object>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { foreach (var t in new[] { ambulance, engine }) { t.step = Step.None; t.v = null; t.d = null; t.man = null; t.wreck = null; t.crew.Clear(); t.t = t.next = t.puff = 0f; t.there = 0; } look = 0f; since.Clear(); done.Clear(); gone.Clear(); }

    public static void Tick(Player p)
    {
        if (Traffic.Rush || City.Blocks == null) return; Vector3 me = p.car ? p.car.transform.position : p.transform.position; Run(ambulance, me); Run(engine, me); look -= Time.deltaTime; if (look > 0f) return; look = 1f;
        gone.Clear(); foreach (var k in since.Keys) if (!k) gone.Add(k); foreach (var k in gone) since.Remove(k); done.RemoveWhere(o => !o); if (Crime.Stars > 0) return;
        if (ambulance.step == Step.None && Time.time > ambulance.next) foreach (var h in Human.All) { if (!h || h.IsPlayer || h.Seated || !h.Dead && !h.Ragdolled || done.Contains(h)) continue; Vector3 at = Lies(h); if (at.y > 2f || (at - me).sqrMagnitude > 90f * 90f || !Old(h, h.Dead ? 14f : 6f)) continue; if (Send(ambulance, at, me)) { ambulance.man = h; done.Add(h); } break; }
        if (engine.step == Step.None && Time.time > engine.next) foreach (var v in Vehicle.All) { if (!v || !v.Burning && !v.Wrecked || v.Keep || v.PlayerDriving || done.Contains(v) || v.LastHit < 0f && !v.Burning && !v.Crushed) continue; Vector3 at = v.transform.position; if ((at - me).sqrMagnitude > 100f * 100f || !Old(v, 5f)) continue; if (Send(engine, at, me)) { engine.wreck = v; done.Add(v); } break; }
    }
    static Vector3 Lies(Human h) => h.Ragdolled && h.hips ? h.hips.position : h.transform.position;
    static bool Old(Object o, float secs) { if (!since.TryGetValue(o, out float t)) { since[o] = Time.time; return false; } return Time.time - t > secs; }

    // on its way: from a road out of sight to the kerb nearest to the place
    static bool Send(Team t, Vector3 at, Vector3 me)
    {
        if (!Budget.Free) return false; var v = Traffic.SpawnOnRoad(me, 110f, 250f, t.fire ? Vehicle.Type.FireEngine : Vehicle.Type.Ambulance, false, out var d); if (!v) return false; v.Keep = true; t.v = v; t.d = d; t.at = at; t.step = Step.Drive; t.t = 0f; t.there = 0; t.crew.Clear(); var way = new WayTo(at); d.Route = way; d.Urgent = true; d.Cruise = 16.5f; d.StopAt(way.at); d.Replan(); return true;
    }
    static void Leave(Team t)
    {
        foreach (var h in t.crew) if (h) { if (h.Dead || h.Ragdolled) continue; Peds.Forget(h); Object.Destroy(h.gameObject); } t.crew.Clear(); if (t.d) { t.d.Urgent = false; t.d.Route = null; t.d.GoOn(); t.d.Replan(); t.d.Cruise = 13f; } if (t.v) { t.v.Keep = false; t.v.Hazard = false; if (!t.v.PlayerDriving) t.v.SirenOn = t.v.Siren = false; } t.v = null; t.d = null; t.man = null; t.wreck = null; t.step = Step.None; t.next = Time.time + Random.Range(20f, 40f);   // (from here on it is ordinary traffic)
    }

    static void Run(Team t, Vector3 me)
    {
        if (t.step == Step.None) return; float dt = Time.deltaTime; t.t += dt; if (!t.v || t.v.Wrecked || t.v.PlayerDriving || !t.d || !t.d.enabled || (t.v.transform.position - me).sqrMagnitude > 330f * 330f) { Leave(t); return; } if (t.step > Step.Drive) { t.v.SirenOn = !t.v.Wrecked; t.v.Siren = false; }
        switch (t.step)
        {
            case Step.Drive:
                if (Crime.Stars >= 3 || t.t > 150f || t.d.Stuck > 40f) { Leave(t); return; } if (!t.d.Halted) return;
                if (t.crew.Count < 2) { if (!Budget.Free) return; float s = t.crew.Count == 0 ? 1f : -1f; Vector3 o = t.v.transform.TransformPoint(new Vector3(s * (t.v.S.W * 0.5f + 0.5f), 0f, t.v.S.seatZ - 0.2f)); var l = Human.RandomLook(); l.folk = Human.Folk.Builder; l.female = false; var h = Human.Create(Peds.Root, Peds.Flat(o), l, t.fire ? "Firefighter" : "Paramedic"); Peds.Watch(h); t.crew.Add(h); return; }
                Synth.At(Synth.Thud(), t.v.transform.position, 0.7f, 1.2f); if (t.man) t.at = Lies(t.man); t.step = Step.Walk; t.t = 0f; t.there = 0; for (int i = 0; i < 2; i++) { var h = t.crew[i]; if (!h) { t.there++; continue; } Vector3 from = h.transform.position - t.at; from.y = 0f; float keep = t.fire ? 5.5f : 0.75f; Vector3 side = Vector3.Cross(Vector3.up, from.normalized) * (i == 0 ? 0.7f : -0.7f) * (t.fire ? 1.8f : 1f), to = t.at + from.normalized * Mathf.Min(keep, from.magnitude) + side; Errand.Go(h, to, () => { t.there++; if (h) { Vector3 f = t.at - h.transform.position; f.y = 0f; if (f.sqrMagnitude > 0.01f) h.transform.rotation = Quaternion.LookRotation(f); } }, 2.6f); }
                break;
            case Step.Walk: if (t.there >= 2 || t.t > 26f) { t.step = Step.Work; t.t = 0f; } break;
            case Step.Work:
                if (t.fire) { t.puff -= dt; if (t.puff <= 0f && t.t < 8f) { t.puff = 0.05f; foreach (var h in t.crew) if (h && !h.Dead && !h.Ragdolled) { Vector3 o = h.Center + h.transform.forward * 0.5f, a = t.at + Vector3.up * 0.7f - o; Effects.Smoke(o + a * Random.value, a.normalized * 5f - Vector3.up * 1.2f, 0.9f, new Color(0.85f, 0.90f, 0.95f, 0.22f)); } } if (t.wreck && t.t > 4f && t.wreck.Burning) t.wreck.Burning = false; }
                else foreach (var h in t.crew) if (h && !h.Dead) h.Stoop = Mathf.MoveTowards(h.Stoop, 38f, dt * 40f);
                if (t.t < (t.fire ? 9f : 7f)) return; foreach (var h in t.crew) if (h) h.Stoop = 0f;
                if (t.man) { var m = t.man; if (!m.Dead) { m.Health = Mathf.Max(m.Health, 70f); if (m.Ragdolled) m.Recover(); } else { Peds.Forget(m); Object.Destroy(m.gameObject); Synth.At(Synth.Thud(), t.at, 0.4f, 1.1f); } }
                t.step = Step.Back; t.t = 0f; t.there = 0; foreach (var h in t.crew) { if (!h || h.Dead) { t.there++; continue; } Errand.Go(h, t.v.DoorPoint, () => { t.there++; if (h) { Peds.Forget(h); Object.Destroy(h.gameObject); } }, 1.7f); }
                break;
            case Step.Back: if (t.there >= 2 || t.t > 25f) { Clear(t.wreck, me); Leave(t); } break;
        }
    }
    static void Clear(Vehicle w, Vector3 me) { if (w && w.Wrecked && !w.PlayerDriving && !Traffic.InView(w.transform.position, (w.transform.position - me).magnitude, 200f)) Traffic.Remove(w); }
}

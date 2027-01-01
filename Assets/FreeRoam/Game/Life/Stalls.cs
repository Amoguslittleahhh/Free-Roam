using System.Collections.Generic;
using UnityEngine;

// Who stands in the stalls of a hawker centre, and the sample plate on each counter: both are there while the player is near, and nowhere else.
public static class Stalls
{
    class One { public Vector3 at, plate, look; public int dish; public Human h; public Transform show; public float wave; } static readonly List<One> all = new List<One>(); static int next; static float t;
    static readonly string[] sells = { "chickenrice", "laksa", "satay", "prata", "fishsoup", "kopi", "carrotcake", "nasilemak", "wantonmee", "rojak", "briyani", "sugarcane", "ckt", "icekacang", "popiah", "caifan" };
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { all.Clear(); diners.Clear(); next = 0; t = dinerT = 0f; }
    public static void Add(Vector3 at, Vector3 plate, Vector3 look, int dish) => all.Add(new One { at = at, plate = plate, look = look, dish = dish });
    // people at the tables with their food: many at meal times, a few in between
    class Diner { public Human h; public Peds.Seat q; } static readonly List<Diner> diners = new List<Diner>(); static float dinerT;
    static void Tables(Player p, Vector3 me)
    {
        dinerT -= 0.05f; if (dinerT > 0f) return; dinerT = 0.3f; for (int i = diners.Count - 1; i >= 0; i--) { var d = diners[i]; if (!d.h || d.h.Dead) { d.q.taken = false; diners.RemoveAt(i); continue; } if ((d.q.at - me).sqrMagnitude > 62f * 62f || d.h.Panic > 0.3f && !d.h.Seated) { d.q.taken = false; Peds.Drop(d.h); diners.RemoveAt(i); return; } }
        float hr = DayNight.Hours; int want = hr > 11.3f && hr < 14f || hr > 17.8f && hr < 20.8f ? 9 : hr > 7f && hr < 22.3f ? 5 : 0; if (diners.Count >= want || !Budget.Free || Interiors.Inside != null || p.car && Mathf.Abs(p.car.Kmh) > 45f) return; var place = Places.Nearest(PlaceKind.Hawker, me, true); if (place == null || (place.counter - me).sqrMagnitude > 46f * 46f) return;
        Vector2 o = Random.insideUnitCircle * 15f; var s = Peds.FreeTable(place.counter + place.outward * 4.5f + new Vector3(o.x, 0f, o.y), 5f); if (s == null || (s.at - place.counter).sqrMagnitude > 20f * 20f) return; float far = (s.at - me).magnitude; if (far < 2.5f || far < 26f && Time.timeSinceLevelLoad > 20f && Traffic.InView(s.at, far, 90f) && Random.value < 0.9f) return; Budget.Use();
        var h = Human.Create(Peds.Root, s.at, Human.RandomLook(), "Diner"); Peds.Watch(h); s.taken = true; h.transform.SetPositionAndRotation(s.at, Quaternion.Euler(0f, s.yaw, 0f)); h.Velocity = Vector3.zero; h.SeatDrop = s.at.y - Peds.Flat(s.at).y; h.Seated = true; if (Random.value < 0.85f) Meals.Serve(h, s); diners.Add(new Diner { h = h, q = s });
    }
    public static void Tick(Player p)
    {
        if (all.Count == 0 || Traffic.Rush) return; t -= Time.deltaTime; if (t > 0f) return; t = 0.05f; Vector3 me = p.Where; Tables(p, me); next = (next + 1) % all.Count; var s = all[next]; float d = (s.at - me).sqrMagnitude; bool open = DayNight.Hours > 6.5f && DayNight.Hours < 23f;
        if (s.show) { if (d > 40f * 40f) { Object.Destroy(s.show.gameObject); s.show = null; } } else if (d < 32f * 32f) { s.show = DishLook.Make(sells[s.dish % sells.Length], Game.Root, true, out _); s.show.SetPositionAndRotation(s.plate, Quaternion.LookRotation(s.look)); }
        if (s.h) { if (s.h.Dead || d > 46f * 46f || !open) { if (!s.h.Dead) Peds.Drop(s.h); s.h = null; if (!open) return; s.wave = Time.time + 60f; } else if (d < 9f && Time.time > s.wave) { s.h.LookAt = p.body.HeadPos; } else s.h.LookAt = null; return; }
        if (!open || d > 36f * 36f || Time.time < s.wave || !Budget.Free || Interiors.Inside != null) return; Budget.Use(); var l = Human.RandomLook(); l.folk = s.dish % 3 == 0 ? Human.Folk.Elderly : Human.Folk.Casual; s.h = Human.Create(Peds.Root, s.at, l, "Stallholder"); Peds.Watch(s.h); s.h.transform.SetPositionAndRotation(s.at, Quaternion.LookRotation(s.look)); s.h.Velocity = Vector3.zero;
    }
}

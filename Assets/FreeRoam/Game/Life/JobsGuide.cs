using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Four guests who have never been here, three things to show them. They walk behind the guide, stop for pictures, get tired, wet and hungry, and ask questions. What they think of the walk is what they tip.
public class GuideJob : Job
{
    class Guest { public Human h; public string name; public float mood = 1f, stopT; public bool lost, told; } readonly List<Guest> guests = new List<Guest>(); readonly List<Place> stops = new List<Place>(); int at, right, wrong; float clock, par, mood = 1f, wait, sayT, lookT, moreT; bool met, asking; Vector3 meet; Interact.Spot use, call; Guest away; Place lastStop;
    static readonly PlaceKind[] sights = { PlaceKind.Temple, PlaceKind.Temple, PlaceKind.Hawker, PlaceKind.Library, PlaceKind.Hotel, PlaceKind.Mall, PlaceKind.FireStation, PlaceKind.Bank };
    static readonly Dictionary<PlaceKind, (string q, string a, string b, string c)[]> asks = new Dictionary<PlaceKind, (string, string, string, string)[]>
    {
        [PlaceKind.Temple] = new[] { ("Do we have to take our shoes off?", "Yes, wherever the others stand at the door", "Only on Sundays", "No, that is an old story"), ("Why do so many faiths live side by side here?", "The port brought people from everywhere", "It is a rule from 1990", "They were all built by one family"), ("May I take pictures inside?", "Ask first, and never of people praying", "With flash only", "Nobody minds anything") },
        [PlaceKind.Hawker] = new[] { ("What is that packet of tissues on the table?", "Somebody keeps the seat: that is 'chope'", "A gift from the stall", "Rubbish somebody forgot"), ("Why is it called a hawker centre?", "Street sellers were moved under one roof", "Hawks used to nest here", "After a Mr Hawker"), ("What should I order first?", "Chicken rice, and a kopi", "Only what has no queue", "The menu of the day") },
        [PlaceKind.Library] = new[] { ("How many people read in four languages here?", "Books come in English, Chinese, Malay and Tamil", "None, it is all English", "Everybody speaks nine"), ("Is it expensive?", "Residents borrow for nothing", "Ten dollars a book", "By the page") },
        [PlaceKind.Hotel] = new[] { ("Was this always land?", "Much of the shore here was sea a lifetime ago", "Yes, for a million years", "It floats"), ("When is it cool here?", "Never, but it rains in December", "In July it snows", "Every second week") },
        [PlaceKind.Mall] = new[] { ("Why is everybody inside?", "Thirty-two degrees outside, twenty-three in here", "The shops lock the doors", "It is a holiday"), ("Can I walk from mall to mall?", "Often through covered ways and tunnels", "Only by boat", "That is forbidden") },
        [PlaceKind.FireStation] = new[] { ("Can one visit?", "Many stations open their doors on Saturday mornings", "Only when it burns", "With a ticket for fifty dollars") }, [PlaceKind.Bank] = new[] { ("What is on the coins?", "Buildings and sights of the city", "Fish and stars", "Nothing at all"), ("What was here before the towers?", "Warehouses and boats along the river", "A desert", "An airport") },
    };
    public override bool Begin(Player p)
    {
        if (Weather.Rain > 0.45f) { Hud.Toast("Your guests sit in the hotel and look at the rain. Try again when it lets up", Hud.Note.Info); return false; } Vector3 me = Jobs.Me(p); Place last = null; Vector3 from = me; for (int i = 0; i < 20 && stops.Count < 3; i++) { var q = Jobs.Pick(from, 60f, 330f, last, sights); if (q == null || stops.Contains(q) || stops.Exists(s => s.kind == q.kind)) { last = q; continue; } stops.Add(q); from = q.door; last = q; } if (stops.Count < 2) { Hud.Toast("Not enough to see near you. Try closer to the middle of town", Hud.Note.Bad); return false; }
        meet = City.SidewalkPoint(me, 18f, 70f, out var b, out _); if (b == null) { stops.Clear(); return false; } meet.y = City.KERB; float g = Jobs.Grid(me, meet); from = meet; foreach (var s in stops) { g += Jobs.Grid(from, s.door); from = s.door; } par = 70f + g / 1.55f; Jobs.Guide(meet); return true;
    }
    void Meet(Player p)
    {
        string[] n = { "Ingrid", "Tomas", "Yuki", "Marco", "Chloe", "Sven", "Amara", "Luis", "Hana", "Pieter" }; for (int i = 0; i < 4; i++)
        {
            float a = i * 1.57f + 0.6f; Vector3 v = meet + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 1.1f; var l = Human.RandomLook(); l.folk = Human.Folk.Tourist; l.cop = false; l.hat = i % 2 == 0 ? Human.Hat.Sun : Human.Hat.Cap; var h = Human.Create(Peds.Root, Peds.Flat(v), l, "Guest"); h.transform.rotation = Quaternion.LookRotation(meet - v); Peds.Watch(h); guests.Add(new Guest { h = h, name = n[(Random.Range(0, 3) + i * 3) % n.Length], stopT = Random.Range(25f, 60f) });
        }
        made = true;
    }
    bool made;
    void Start(Player p) { met = true; Drop(use); use = null; Hud.Talk(guests[0].h ? guests[0].h.transform : null, guests[0].name, "Hello! We are the four for the walk. We have good shoes and no idea. Lead the way!"); foreach (var g in guests) Lead(g); Jobs.Guide(stops[0].door + stops[0].outward * 2f); Hud.Hint("guide", "Ctrl", "Walk: they keep up with that", "", "Whoever stays behind: go back and call them with E"); }
    void Lead(Guest g) { if (!g.h || g.h.Dead) return; var w = g.h.GetComponent<Ped>(); if (!w) { w = g.h.gameObject.AddComponent<Ped>(); w.Init(City.BlockNear(g.h.transform.position), 0f, City.FOOTLO); } g.lost = false; var k = g; w.Follow(9999f, _ => { if (Jobs.Now == this && !k.lost && wait <= 0f) { k.lost = true; } }); }
    public override void Tick(Player p, float dt)
    {
        if (wait > 0f) { wait -= dt; return; } if (!made) { if ((meet - Jobs.Me(p)).sqrMagnitude < 60f * 60f && Budget.Free) { Budget.Use(); Meet(p); use = Use(meet, 3.2f, "Greet your guests", Start); } else if ((clock += dt) > 240f) Jobs.Stop("Your guests have taken the bus"); if (made) clock = 0f; return; } if (!met) return;
        clock += dt; Vector3 me = p.transform.position; int near = 0; bool wet = Weather.Rain > 0.15f; foreach (var g in guests)
        {
            if (!g.h || g.h.Dead) { Jobs.Blame(kind, 3); Jobs.Stop("Something terrible has happened to one of your guests. The walk is over"); return; } float d = (g.h.transform.position - me).magnitude; if (d < 14f) near++; float drop = (g.lost ? 0.012f : d > 14f ? 0.006f : 0f) + (wet && !Weather.Under(g.h.HeadPos) ? 0.010f * Weather.Rain : 0f) + Weather.Heat * 0.0022f + (clock > par ? 0.004f : 0f) + (p.car ? 0.02f : 0f) + (g.h.Panic > 0.3f ? 0.03f : 0f); g.mood = Mathf.Clamp01(g.mood - drop * dt);
            if (g.lost || wait > 0f || asking) { g.h.Velocity = g.lost ? Vector3.zero : g.h.Velocity; continue; } var w = g.h.GetComponent<Ped>(); if (w && !w.Following && d < 22f && g.h.Panic < 0.2f) Lead(g); else if (d > 24f) { g.lost = true; }
            // one of them has seen something and stays behind
            g.stopT -= dt; if (g.stopT < 0f && away == null && d < 12f && me != meet && !Near()) { g.stopT = Random.Range(60f, 120f); g.lost = true; if (w) w.Stand(9999f, null); g.h.Hold(Human.Thing.Film); g.h.LookAt = g.h.transform.position + g.h.transform.right * 6f + Vector3.up * 4f; away = g; g.told = false; }
        }
        Guest lone = null; foreach (var g in guests) if (g.lost) lone = g; if (lone != null) { away = lone; if (!lone.told && (lone.h.transform.position - me).magnitude > 9f) { lone.told = true; Hud.Toast(lone.name + " has stayed behind" + (lone.h.Holding == Human.Thing.Film ? " to take a picture" : ""), Hud.Note.Info); } if (call == null) { var k = lone; call = Use(Vector3.up * 0.2f, 3.2f, () => "Call " + k.name, _ => { k.h.Hold(Human.Thing.None); k.h.LookAt = null; Hud.Talk(k.h.transform, k.name, Random.value < 0.5f ? "Sorry! Look at this light, though." : "Oh, are we going? Coming!"); Lead(k); k.lost = false; away = null; Drop(call); call = null; }, () => k.lost, k.h.transform); } } else { away = null; if (call != null) { Drop(call); call = null; } }
        mood = 0f; foreach (var g in guests) mood += g.mood * 0.25f; if (wet && Time.time > sayT) { sayT = Time.time + 40f; Hud.Talk(guests[1].h.transform, guests[1].name, "It is pouring! Is there no roof somewhere? A hawker centre, perhaps?"); }
        if (mood < 0.22f) { Jobs.Slip(kind, 0.05f, "\"We take a taxi back to the hotel.\"", ("Half a tour", 6f)); Jobs.Stop(); return; } if (asking && !Hud.Asking) { asking = false; wrong++; Arrived(p); return; } if (!asking && at < stops.Count && Near() && near >= 3) Ask(p); else if (!asking && at < stops.Count && Near() && near < 3 && Time.time > moreT) { moreT = Time.time + 9f; Hud.Toast("Wait until the others are here", Hud.Note.Info); }
    }
    bool Near() { if (at >= stops.Count) return false; Vector3 d = stops[at].door + stops[at].outward * 2f - Player.I.transform.position; d.y = 0f; return d.sqrMagnitude < 81f; }
    void Ask(Player p)
    {
        var s = stops[at]; asking = true; var set = asks[s.kind]; var q = set[Random.Range(0, set.Length)]; var g = guests[Random.Range(0, 4)]; foreach (var o in guests) { o.stopT = Mathf.Max(o.stopT, 25f); if (o != g && Random.value < 0.6f) o.h.Hold(Human.Thing.Film); } int ok = Random.Range(0, 3); var a = new (string, Action)[3]; for (int i = 0, k = 0; i < 3; i++) { bool good = i == ok; string t = good ? q.a : k++ == 0 ? q.b : q.c; a[i] = (t, () => { asking = false; if (good) { right++; foreach (var o in guests) o.mood = Mathf.Min(1f, o.mood + 0.14f); Hud.Talk(g.h ? g.h.transform : null, g.name, "Really! That goes into my diary."); } else { wrong++; foreach (var o in guests) o.mood = Mathf.Max(0f, o.mood - 0.08f); Hud.Talk(g.h ? g.h.transform : null, g.name, "Hm. My guidebook says something else."); } Arrived(p); }); } Hud.Talk(g.h.transform, g.name + ", at " + s.name, q.q, a);
    }
    void Arrived(Player p)
    {
        if (Jobs.Now != this) return; foreach (var o in guests) if (o.h && o.h.Holding == Human.Thing.Film) o.h.Hold(Human.Thing.None); at++; if (at < stops.Count) { Jobs.Guide(stops[at].door + stops[at].outward * 2f); return; }
        float t = Mathf.Clamp01(1f - clock / par); string note = mood > 0.85f ? "\"The best day of our trip!\"" : mood > 0.55f ? "\"Thank you, that was lovely.\"" : "\"We shall find the hotel by ourselves.\""; Jobs.Slip(kind, Mathf.Clamp01(mood), note, ("Walk with " + stops.Count + " stops", 12f + stops.Count * 6f), ("Good answers", right * 4f), ("Tips from four guests", 30f * Mathf.Pow(mood, 1.6f)), ("In time", 5f * t)); foreach (var g in guests) Go(g); guests.Clear(); Jobs.Stop();
    }
    static void Go(Guest g) { if (!g.h || g.h.Dead) return; g.h.LookAt = null; g.h.Hold(Human.Thing.None); var w = g.h.GetComponent<Ped>(); if (w) UnityEngine.Object.Destroy(w); g.h.Walker = null; Errand.Stroll(g.h); }
    public override string Goal(Player p) => !met ? made ? "Greet the guests, " + Nav.Street(meet) : "Meet your guests, " + Nav.Street(meet) : asking ? null : away != null && away.lost && away.told ? "Fetch " + away.name + ", who stayed behind" : at < stops.Count ? "Lead them to " + stops[at].name + ", " + Nav.Street(stops[at].door) + ". " + (Weather.Rain > 0.15f ? "They are getting wet" : mood > 0.8f ? "They enjoy it" : mood > 0.5f ? "They are getting tired" : "They are grumbling") : null;
    public override float Progress => met ? mood : -1f; public override void End(bool well) { foreach (var g in guests) Go(g); guests.Clear(); if (asking) Hud.EndTalk(); }
}

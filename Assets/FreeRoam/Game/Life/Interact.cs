using System;
using System.Collections.Generic;
using UnityEngine;

// Things in the world that can be used with E: doors, counters, lifts, beds, people to talk to. One list; the nearest usable one is offered on screen.
public static class Interact
{
    public class Spot
    {
        public Vector3 at; public Transform on;          // where (on: moves with this; at is then relative to it)
        public float radius = 1.8f; public Func<string> text; public Action<Player> use; public Func<bool> when;   // when == null: always
        public bool inCar;                               // offered to a player in a car, too
        public Vector3 Pos => on ? on.TransformPoint(at) : at; public bool gone => dead || hadOn && !on; internal bool dead, hadOn;
    }
    static readonly List<Spot> spots = new List<Spot>(); static readonly List<Func<Player, Spot>> finders = new List<Func<Player, Spot>>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { spots.Clear(); finders.Clear(); Current = null; at = -1; }
    public static Spot Add(Vector3 at, float radius, string text, Action<Player> use, Func<bool> when = null, Transform on = null) => Add(at, radius, () => text, use, when, on);
    public static Spot Add(Vector3 at, float radius, Func<string> text, Action<Player> use, Func<bool> when = null, Transform on = null) { var s = new Spot { at = at, radius = radius, text = text, use = use, when = when, on = on, hadOn = on }; spots.Add(s); return s; }
    public static void Remove(Spot s) { if (s == null) return; s.dead = true; spots.Remove(s); }
    // for things there are many of (people, bus stops, doors of flats): asked once per look, returns the best spot near the player or null
    public static void Finder(Func<Player, Spot> f) => finders.Add(f);

    public static Spot Current { get; private set; } static int at = -1;
    // the spot on offer this frame (null: none)
    public static Spot Look(Player p)
    {
        if (at == Time.frameCount) return Current; at = Time.frameCount; if (RushGame.On) return Current = null;   /* his hands are full */ Spot best = null; float bd = float.MaxValue; Vector3 me = p.car ? p.car.transform.position : p.transform.position;
        void Try(Spot s) { if (s == null || (p.car && !s.inCar) || s.when != null && !s.when()) return; Vector3 d = s.Pos - me; if (Mathf.Abs(d.y) > 2.2f) return; d.y = 0f; float m = d.magnitude; if (m > s.radius) return; m /= s.radius; if (m < bd) { bd = m; best = s; } }
        for (int i = spots.Count - 1; i >= 0; i--) { if (spots[i].gone) { spots.RemoveAt(i); continue; } Try(spots[i]); }
        foreach (var f in finders) Try(f(p)); return Current = best;
    }
}

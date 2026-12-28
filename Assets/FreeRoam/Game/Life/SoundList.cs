using System;
using System.Collections.Generic;

// Every sound of the game, with how many takes there are of it. Made on worker threads while the game loads (Synth); the first of the list are needed first.
public class Sound
{
    public readonly string name; public readonly int takes, sr, channels, id, first; public readonly bool loop, gun; public readonly Func<int, float[]> make; [ThreadStatic] static uint dice;
    public int last = -1;   // the take played last: the next one is another
    public Sound(string name, int takes, int sr, Func<int, float[]> make, bool loop = false, int channels = 1) { this.name = name; this.takes = takes; this.sr = sr; this.make = make; this.loop = loop; gun = name.StartsWith("shot "); this.channels = channels; id = Sounds.All.Count; first = Sounds.Takes; Sounds.All.Add(this); Sounds.Takes += takes; }
    public int Pick() { if (takes < 2) return 0; dice = dice * 1664525u + 1013904223u; int k = last < 0 ? (int)((dice >> 16) % (uint)takes) : (last + 1 + (int)((dice >> 16) % (uint)(takes - 1))) % takes; last = k; return k; }
}
public static class Sounds
{
    public static readonly List<Sound> All = new List<Sound>(); public static int Takes;   // Takes: of all sounds together
    const int SR = Recipe.SR, MID = Recipe.MID, LOW = Recipe.LOW, DEEP = Recipe.DEEP;
    static Sound One(string n, int takes, int sr, Func<int, float[]> f) => new Sound(n, takes, sr, f); static Sound Round(string n, int sr, Func<int, float[]> f, int takes = 1) => new Sound(n, takes, sr, f, true); static Sound Wide(string n, int sr, Func<int, float[]> f) => new Sound(n, 1, sr, f, true, 2);

    public static readonly Sound
        rain = Wide("rain", SR, _ => Recipe.Rain(false)), roofRain = Wide("rain on a roof", LOW, _ => Recipe.Rain(true)), city = Wide("city", DEEP, _ => Recipe.City()),   // (the weather asks for its rain at once)
        // guns
        shot9 = One("shot 9mm", 4, SR, k => Recipe.Shot("9mm", k)), shot556 = One("shot 5.56", 4, SR, k => Recipe.Shot("556", k)), shot762 = One("shot 7.62", 4, SR, k => Recipe.Shot("762", k)), shot12 = One("shot 12 gauge", 3, SR, k => Recipe.Shot("12ga", k)), shot338 = One("shot .338", 2, SR, k => Recipe.Shot("338", k)), shot30 = One("shot 30 mm", 2, SR, k => Recipe.Shot("30", k)), shot120 = One("shot 120 mm", 2, SR, k => Recipe.Shot("120", k)), shot57 = One("shot 5.7", 4, SR, k => Recipe.Shot("57", k)),
        farSmall = One("far pistol", 2, LOW, k => Recipe.Far(0, k)), farRifle = One("far rifle", 3, LOW, k => Recipe.Far(1, k)), farBig = One("far heavy gun", 2, LOW, k => Recipe.Far(2, k)),
        street = new Sound("echo in a street", 2, LOW, k => Recipe.Tail(0, k), false, 2), open = new Sound("echo in the open", 2, LOW, k => Recipe.Tail(1, k), false, 2), room = new Sound("echo in a room", 2, LOW, k => Recipe.Tail(2, k), false, 2),
        whip = One("round passing, fast", 3, SR, Recipe.Whip), whizz = One("round passing, slow", 3, SR, Recipe.Whizz),
        stone = One("hit stone", 4, SR, Recipe.HitStone), metal = One("hit metal", 4, SR, Recipe.HitMetal), glass = One("hit glass", 2, SR, Recipe.HitGlass), flesh = One("hit body", 3, SR, Recipe.HitBody), earth = One("hit earth", 3, SR, Recipe.HitEarth), ricochet = One("ricochet", 3, SR, Recipe.Ricochet),
        click = One("click", 2, SR, Recipe.Click), reload = One("reload", 1, SR, Recipe.Reload), magOut = One("magazine out", 2, SR, Recipe.MagOut), magIn = One("magazine in", 2, SR, Recipe.MagIn), rack = One("rack", 2, SR, Recipe.Rack), tinkle = One("tinkle", 3, SR, Recipe.Tinkle),
        // blows
        explosion = One("explosion", 2, MID, Recipe.Explosion), thunderNear = One("thunder, near", 2, LOW, Recipe.Thunder), thunderFar = One("thunder, far", 2, LOW, k => Recipe.Thunder(k + 2)), crash = One("knock of cars", 2, SR, Recipe.Crash), bigCrash = One("crash", 2, SR, k => Recipe.Crash(k + 2)), thud = One("thud", 3, SR, Recipe.Thud), taser = One("stun gun", 1, SR, _ => Recipe.Taser()),
        // on foot
        stepStone = One("step, paving", 5, MID, k => Recipe.Step(0, k)), stepRoad = One("step, road", 4, MID, k => Recipe.Step(1, k)), stepGrass = One("step, grass", 4, MID, k => Recipe.Step(2, k)), stepTile = One("step, tiles", 4, MID, k => Recipe.Step(3, k)), stepMetal = One("step, metal", 4, MID, k => Recipe.Step(4, k)), splash = One("splash", 4, MID, k => Recipe.Step(5, k)), land = One("landing", 2, MID, Recipe.Land), cloth = One("cloth", 3, MID, Recipe.Cloth), gulp = One("gulp", 1, MID, _ => Recipe.Gulp()), bite = One("bite", 1, MID, _ => Recipe.Bite()),
        // cars
        engineLow = Round("engine, low", MID, k => Car(k, 0)), engineMid = Round("engine, middle", MID, k => Car(k, 1)), engineHigh = Round("engine, high", MID, k => Car(k, 2)), coastLow = Round("engine coasting, low", MID, k => Car(k, 3)), coastHigh = Round("engine coasting, high", MID, k => Car(k, 4)),
        sixLow = Round("six, low", MID, k => Car(1, 0)), sixMid = Round("six, middle", MID, k => Car(1, 1)), sixHigh = Round("six, high", MID, k => Car(1, 2)), sixCoastLow = Round("six coasting, low", MID, k => Car(1, 3)), sixCoastHigh = Round("six coasting, high", MID, k => Car(1, 4)),
        dieselLow = Round("diesel, low", MID, k => Car(2, 0)), dieselMid = Round("diesel, middle", MID, k => Car(2, 1)), dieselHigh = Round("diesel, high", MID, k => Car(2, 2)), dieselCoastLow = Round("diesel coasting, low", MID, k => Car(2, 3)), dieselCoastHigh = Round("diesel coasting, high", MID, k => Car(2, 4)),
        busLow = Round("bus, low", MID, k => Car(3, 0)), busMid = Round("bus, middle", MID, k => Car(3, 1)), busHigh = Round("bus, high", MID, k => Car(3, 2)), busCoastLow = Round("bus coasting, low", MID, k => Car(3, 3)), busCoastHigh = Round("bus coasting, high", MID, k => Car(3, 4)),
        tankLow = Round("tank, low", MID, k => Car(4, 0)), tankMid = Round("tank, middle", MID, k => Car(4, 1)), tankHigh = Round("tank, high", MID, k => Car(4, 2)), tankCoastLow = Round("tank coasting, low", MID, k => Car(4, 3)), tankCoastHigh = Round("tank coasting, high", MID, k => Car(4, 4)),
        motorLow = Round("electric, low", MID, _ => Recipe.Motor(0)), motorHigh = Round("electric, high", MID, _ => Recipe.Motor(1)), tyres = Round("tyres", MID, _ => Recipe.Tyres(false)), wetTyres = Round("tyres in the wet", MID, _ => Recipe.Tyres(true)), tracks = Round("tracks", MID, _ => Recipe.Tracks()), skid = Round("skid", MID, Recipe.Skid, 2), rotor = Round("rotor", MID, Recipe.Rotor), wind = Wide("wind", DEEP, _ => Recipe.Wind()),
        hornTap = One("horn, short", 6, MID, k => Recipe.Horn(k, true)), hornLong = One("horn, long", 6, MID, k => Recipe.Horn(k, false)), hiLo = Round("siren, two notes", LOW, _ => Recipe.Siren(0)), yelp = Round("siren, yelp", LOW, _ => Recipe.Siren(1)), wail = Round("siren, wail", LOW, _ => Recipe.Siren(2)), fireSiren = Round("siren, fire engine", LOW, _ => Recipe.Siren(3)),
        doorOpen = One("car door opens", 2, SR, k => Recipe.CarDoor(false, k)), doorShut = One("car door shuts", 2, SR, k => Recipe.CarDoor(true, k)), roomDoor = One("door of a room", 2, SR, Recipe.RoomDoor), liftBell = One("lift", 1, LOW, _ => Recipe.LiftBell()), phone = One("telephone", 1, LOW, _ => Recipe.Phone()), busDoor = One("bus door", 2, MID, Recipe.BusDoor), hiss = One("air brake", 2, MID, Recipe.Hiss), tick = One("indicator, tick", 1, SR, _ => Recipe.Tick(false)), tock = One("indicator, tock", 1, SR, _ => Recipe.Tick(true)), starter = One("starter", 1, MID, _ => Recipe.Starter()), awake = One("electric car wakes", 1, LOW, _ => Recipe.Awake()), beep = Round("reversing beep", LOW, _ => Recipe.Beep()),
        // round about
        cicadas = Wide("cicadas", MID, _ => Recipe.Cicadas()), crickets = Wide("crickets", MID, _ => Recipe.Crickets()), myna = One("myna", 3, MID, Recipe.Bird), oriole = One("oriole", 2, MID, k => Recipe.Bird(3 + k)), sunbird = One("sunbird", 2, MID, k => Recipe.Bird(5 + k)), crow = One("crow", 2, MID, k => Recipe.Bird(7 + k)), koel = One("koel", 1, LOW, _ => Recipe.Koel()), frog = One("frog", 2, LOW, Recipe.Frog),
        sea = Wide("sea", LOW, _ => Recipe.Sea()), aircon = Round("cooling machines", DEEP, _ => Recipe.AirCon()), murmur = Wide("murmur", LOW, _ => Throat.Murmur(false)), hawker = Round("hawker centre", LOW, _ => Throat.Murmur(true)), clink = One("clink", 4, SR, Recipe.Clink), wok = One("wok", 2, MID, Recipe.Wok), pad = Wide("mall music", LOW, _ => Recipe.Pad()), chime = One("station chime", 1, LOW, _ => Recipe.Chime()), doorBeeps = One("train doors", 1, LOW, _ => Recipe.DoorBeeps()), shipHorn = One("ship", 1, DEEP, _ => Recipe.ShipHorn()),
        breathOut = One("breath out", 1, Throat.SR, _ => Throat.Breath(true)), breathIn = One("breath in", 1, Throat.SR, _ => Throat.Breath(false));

    // voices: [0] men, [1] women
    static Sound[] Both(string n, int takes, Func<int, bool, float[]> f) => new[] { One(n + ", he", takes, Throat.SR, k => f(k, false)), One(n + ", she", takes, Throat.SR, k => f(k, true)) };
    public static readonly Sound[] talk = Both("talk", 6, Throat.Talk), hm = Both("hm", 3, Throat.Hm), surprise = Both("surprise", 3, Throat.Surprise), gasp = Both("gasp", 1, (k, f) => Throat.Gasp(f)), scream = Both("scream", 3, Throat.Scream), angry = Both("angry", 3, Throat.Angry), pain = Both("pain", 3, Throat.Pain), laugh = Both("laugh", 1, (k, f) => Throat.Laugh(f));

    // the engines: speeds of the three loops under load and the two without; the game mixes the two nearest to the real speed
    public class Set { public Sound[] load, coast; public float[] loadRpm, coastRpm; }
    static readonly (int cyl, float[] load, float[] coast)[] speeds = { (4, new[] { 1150f, 2700f, 5000f }, new[] { 1050f, 3000f }), (6, new[] { 1200f, 2900f, 5400f }, new[] { 1050f, 3200f }), (4, new[] { 950f, 2000f, 3500f }, new[] { 850f, 2200f }), (6, new[] { 700f, 1250f, 2000f }, new[] { 620f, 1300f }), (12, new[] { 750f, 1400f, 2300f }, new[] { 700f, 1500f }) };
    static float[] Car(int kind, int band) { var s = speeds[kind]; bool on = band < 3; var tone = kind == 0 ? Recipe.Tones.Four : kind == 1 ? Recipe.Tones.Six : kind == 2 ? Recipe.Tones.Diesel : kind == 3 ? Recipe.Tones.Bus : Recipe.Tones.Tank; return Recipe.Engine(kind, on ? s.load[band] : s.coast[band - 3], s.cyl, on ? 1f : 0.12f, tone, 1.3f); }
    static Set Of(int kind, Sound a, Sound b, Sound c, Sound d, Sound e) => new Set { load = new[] { a, b, c }, coast = new[] { d, e }, loadRpm = speeds[kind].load, coastRpm = speeds[kind].coast };
    public static readonly Set Four = Of(0, engineLow, engineMid, engineHigh, coastLow, coastHigh), Six = Of(1, sixLow, sixMid, sixHigh, sixCoastLow, sixCoastHigh), Diesel = Of(2, dieselLow, dieselMid, dieselHigh, dieselCoastLow, dieselCoastHigh), Bus = Of(3, busLow, busMid, busHigh, busCoastLow, busCoastHigh), Tank = Of(4, tankLow, tankMid, tankHigh, tankCoastLow, tankCoastHigh);
    public static Sound Named(string n) { foreach (var s in All) if (s.name == n) return s; return null; }
}

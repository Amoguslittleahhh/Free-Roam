using System;
using UnityEngine;
using UnityEngine.InputSystem;

// The first day in the city, told as it happens: the keys to the flat, something to eat, the first job, a ride, a car, somebody who has heard something, and a bed. One step at a time; every step looks whether the thing was really done,
// offers help when it takes long, and can be passed over with N (held for a second: the whole tutorial). The same things can be read again on the phone (Help).
public static class Tutorial
{
    public class Page { public string title; public string[] lines; }
    public static readonly Page[] Help =
    {
        new Page { title = "Getting about", lines = new[] { "On foot: W A S D, Shift to sprint, Space to jump or climb. The bar at the bottom is your breath.", "Bus: wait at a stop, get on at the front door, $2. MRT: up the stairs, through the gate.", "Taxi: wave at one with a lit sign (E at the kerb) or call one with the phone.", "Traffic keeps left. A car you buy stays where you leave it." } },
        new Page { title = "Money and work", lines = new[] { "The jobs app has work near you. The more you do of one kind, the better it pays.", "Money in the bank is safe. What is in your pockets can go missing when you end up in hospital.", "Rent is due every seven days. It comes off your account by itself.", "People you talk to sometimes need something done." } },
        new Page { title = "Food, health, sleep", lines = new[] { "Hungry people lose their breath and heal slowly. Hawker centres and convenience stores sell food; B eats what you carry.", "Scratches heal by themselves. For the rest: first-aid kit, doctor, or your bed.", "Sleeping saves the game. So do jobs and purchases, a little later." } },
        new Page { title = "Guns and the law", lines = new[] { "Private guns are forbidden here. Whoever sees one may call the police. J hides what your shirt or bag can hide.", "Dealers have no sign. Ask people what they talk about, best late in the evening.", "An arrest costs you the guns on you, not those in your safe at home." } },
        new Page { title = "Losing the police", lines = new[] { "Stars show how much they want you. Blinking stars mean they have lost sight of you.", "Get out of the blue circle, stay out of sight, change clothes or car.", "H raises your hands: giving up costs less. Up to two stars a lawyer can settle (phone, Contacts)." } },
    };

    enum Step { Look, Sprint, Phone, Home, Inside, Eat, Work, Ride, Car, Map, Talk, Guns, Police, Sleep, Done }
    static Step step = Step.Done; static float t, holdN, metres, ran, turned, yawWas; static Vector3 last, from; static bool entered, hinted, resting; static int mark; static Vehicle first;
    public static bool On => step != Step.Done && !resting; public static bool Skipped => step != Step.Done && resting;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { step = Step.Done; t = holdN = metres = ran = turned = yawWas = 0f; last = from = Vector3.zero; entered = hinted = resting = false; mark = Talks = 0; first = null; starHint = hawkerT = 0f; hawker = null; mapped = talked = false; }

    public static void Init()
    {
        float bd = 60f * 60f; foreach (var v in Vehicle.All) if (v && !v.driver) { float d = (v.transform.position - City.PlayerStart).sqrMagnitude; if (d < bd) { bd = d; first = v; } }   // the car that waits at the kerb
        SaveGame.Add("tutorial", () => SaveGame.Row((int)step, resting ? 1 : 0), s => { var f = SaveGame.Cells(s); int n = SaveGame.I(f, 0, (int)Step.Done); step = n >= 0 && n <= (int)Step.Done ? (Step)n : Step.Done; resting = SaveGame.I(f, 1) == 1; entered = false; Lend(); });
    }
    public static void Begin() { if (SaveGame.Quiet) return; step = Step.Look; resting = false; entered = false; Player.I.gear.hunger = 0.5f; Lend(); }
    static void Lend() { if (first) first.Keep = On && step <= Step.Car; }   // it waits for him until he has driven it; afterwards it is a car like any other
    public static void Resume() { if (step == Step.Done) return; resting = false; entered = false; Lend(); }

    // ---------- the line on the screen ----------
    public static string Goal(Player p, out float progress)
    {
        progress = -1f; if (!On || SaveGame.Quiet || Crime.Stars > 0) return null; string s; var hw = Hawker(p); switch (step)
        {
            case Step.Look: s = "Look round with the mouse and walk a few steps"; progress = Mathf.Min(metres / 8f, turned / 60f); break;
            case Step.Sprint: s = "Hold Shift and run. Watch the bar: that is your breath"; progress = ran / 3f; break;
            case Step.Phone: s = "A message has come. Take out your phone with Tab and read it"; break;
            case Step.Home: s = "Go home: " + Homes.Mine + ", " + Nav.Street(HomeDoor) + ". The way is on the map"; break;
            case Step.Inside: s = Homes.Mine.Real && Interiors.CanEnter(Homes.Mine.place) ? "Take the lift up to your flat, " + Homes.Mine.Unit : "At the lift lobby press E and look at your flat"; break;
            case Step.Eat: s = "You are hungry. Eat something at " + (hw != null ? hw.name + ", " + Nav.Street(hw.door) : "a hawker centre"); progress = p.gear.hunger; break;
            case Step.Work: s = "Earn your first money: phone, Jobs, Food delivery"; break;
            case Step.Ride: s = Taxis.Busy ? Taxis.Status : "You need not walk everywhere. Take a bus at a stop, or call a taxi with the phone"; break;
            case Step.Car: s = p.car ? "Drive a little: W and S, A and D, Space for the handbrake" : first && !first.Wrecked ? "The car at the plaza is lent to you for today. Get in with F" : "Get into a car with F. A parked one makes less noise"; progress = p.car && !p.car.Rider ? metres / 250f : -1f; break;
            case Step.Map: s = "Open the map with M and click where you want to go"; break;
            case Step.Talk: s = "Talk to somebody in the street with E. Ask what people talk about"; break;
            case Step.Guns: s = "What everybody knows: guns are forbidden here. Whoever has one hides it (J), whoever sells one has no sign. Bus drivers and bartenders hear things"; progress = t / 16f; break;
            case Step.Police: s = "Stars mean that the police want you. Break their line of sight, leave the blue circle, change your clothes, or raise your hands with H"; progress = t / 16f; break;
            default: s = Days.Tired ? "That was a long day. Go home and sleep: the game is saved when you wake up" : "Live a little. When you are tired, sleep at home: that saves the game"; break;
        }
        return s;
    }
    static Vector3 HomeDoor => Homes.Mine.Real ? Homes.Mine.place.door : City.PlayerStart; static Place hawker; static float hawkerT;
    static Place Hawker(Player p) { if (Time.time > hawkerT || hawkerT > Time.time + 5f) { hawkerT = Time.time + 3f; hawker = Places.Nearest(PlaceKind.Hawker, Jobs.Me(p)); } return hawker; }

    static void Enter(Player p)
    {
        entered = true; hinted = false; t = metres = ran = turned = 0f; from = last = Jobs.Me(p); yawWas = p.Yaw; Mark(null); switch (step)
        {
            case Step.Look: Hud.Hint("walk", "Mouse", "Look round", "W+A+S+D", "Walk", "N", "Next step; hold it to end the tutorial"); break; case Step.Sprint: Hud.Hint("sprint", "Shift", "Sprint", "Space", "Jump, climb", "V", "First person"); break;
            case Step.Phone: mark = Phone.Opened; Phone.Mail("Landlord", "Welcome! Your flat is " + Homes.Mine + ", on " + Nav.Street(HomeDoor) + ". The keys are in the letterbox. The first week is paid, then it is $" + Household.Weekly + " every seven days.", null); break;
            case Step.Home: Mark(HomeDoor); break; case Step.Inside: mark = Household.Visits; Mark(HomeDoor); break; case Step.Eat: mark = p.gear.Meals; { var q = Hawker(p); if (q != null) Mark(Jobs.Counter(q)); } break;
            case Step.Work: mark = Jobs.Done; Phone.Mail("MakanDash", "You wanted to earn something? We always need people who can walk. Open the jobs app, take an order, bring it to the door while it is hot.", () => { Jobs.Start("food"); Phone.Close(); }); break;
            case Step.Ride: Hud.Hint("ride", "E", "Get on, get in, wave at a taxi with a lit sign", "Tab", "Call a taxi"); break; case Step.Car: if (first && !first.Wrecked) Mark(first.transform.position); break; case Step.Map: Hud.Hint("map", "M", "Map", "Click", "Set a destination"); break;
            case Step.Talk: mark = Talks; Hud.Hint("talk", "E", "Talk", "1+to+5", "Answer"); break; case Step.Guns: Hud.Hint("guns", "J", "Hide or show your guns", "Q", "Next gun; hold it for the wheel"); break; case Step.Police: Hud.Hint("police", "H", "Raise your hands", "I", "Inventory: change your clothes"); break;
            case Step.Sleep: mark = Trade.Slept; Phone.Mail("Jo", "Settled in? The rest you find out by yourself. When you are tired, sleep at home. And bring your money to the bank.", null); break;
        }
    }
    static void Mark(Vector3? at) { if (Jobs.Now == null) Jobs.Guide(at); }   // (a job shows its own way)
    static int Talks; static bool talked;

    static bool Fulfilled(Player p) => step switch
    {
        Step.Look => metres > 8f && turned > 60f || metres > 40f, Step.Sprint => ran > 3f, Step.Phone => Phone.Opened > mark && !Phone.Up && Phone.Unread == 0 || Phone.Opened > mark && t > 40f, Step.Home => (Jobs.Me(p) - HomeDoor).sqrMagnitude < 36f || Interiors.Inside != null && Interiors.Inside == Homes.Mine.place, Step.Inside => Household.Visits > mark && !Hud.MenuOpen || Interiors.Inside != null && Interiors.Inside == Homes.Mine.place && Interiors.Floor + 1 == Homes.Mine.floor,
        Step.Eat => p.gear.Meals > mark && !Hud.MenuOpen, Step.Work => Jobs.Done > mark, Step.Ride => Taxis.Riding || Rides.In != null, Step.Car => metres > 250f, Step.Map => Nav.Target.HasValue && !Hud.MenuOpen && mapped, Step.Talk => Talks > mark, Step.Guns => t > 16f, Step.Police => t > 16f, Step.Sleep => Trade.Slept > mark, _ => true
    };
    static bool mapped;
    static void Next(bool done) { if (done && step != Step.Guns && step != Step.Police) { Hud.Toast(Praise(step), Hud.Note.Good); } step++; entered = false; mapped = false; Lend(); Mark(null); if (step == Step.Done) { Hud.Toast("The city is yours. Help is on your phone", Hud.Note.Good); SaveGame.Soon(); } }
    static string Praise(Step s) => s switch { Step.Look => "Good. That is the way to walk", Step.Sprint => "Breath comes back when you slow down", Step.Phone => "Jobs, taxi, places, contacts: all on the phone", Step.Home => "This is your block", Step.Inside => "Bed, fridge, wardrobe, safe: all yours", Step.Eat => "Much better", Step.Work => "Your first money", Step.Ride => "That is easier on the feet", Step.Car => "You can drive", Step.Map => "The way is drawn on the radar, too", Step.Talk => "People know more than the map", Step.Sleep => "A new day", _ => "" };

    static float starHint;
    public static void Tick(Player p)
    {
        if (SaveGame.Quiet || !SaveGame.Playing) return; bool asks = Talk.With != null; if (asks && !talked) Talks++; talked = asks;
        if (Crime.Stars > 0 && !Hud.MenuOpen && Time.unscaledTime > starHint) { starHint = Time.unscaledTime + 30f; Hud.Hint("star", "", "The police are looking for you", "H", "Raise your hands and give up", "", "Or get out of their sight until the stars go out"); }
        if (!On || Game.Over) return; if (Hud.Open == Hud.Page.Pause) { if (step == Step.Map && entered) mapped = true; return; } if (Hud.MenuOpen || Hud.Fading) return; var kb = Keyboard.current;
        if (kb != null && !Hud.Asking) { if (kb.nKey.isPressed) { holdN += Time.unscaledDeltaTime; if (holdN > 1.1f) { holdN = -99f; resting = true; Lend(); Mark(null); Hud.Toast("Tutorial ended. The phone has the help pages and goes on with it if you like"); return; } } else { if (holdN > 0.01f) { holdN = 0f; if (entered) { Next(false); return; } } holdN = 0f; } }
        if (Crime.Stars > 0) return; bool busy = Jobs.Now != null && step != Step.Work && step != Step.Ride; if (busy) return;   // first things first
        if (!entered) { Enter(p); return; } float dt = Time.deltaTime; t += dt; Vector3 at = Jobs.Me(p); float d = (at - last).magnitude; last = at; if (d < 3f && (step != Step.Car || p.car && !p.car.Rider)) metres += d; turned += Mathf.Abs(Mathf.DeltaAngle(yawWas, p.Yaw)); yawWas = p.Yaw; if (!p.car && p.body.Velocity.sqrMagnitude > 25f) ran += dt;
        if (step == Step.Car && p.car && !hinted) { hinted = true; Mark(null); }
        if (step == Step.Sleep && Days.Tired && !hinted) { hinted = true; Mark(HomeDoor); }
        if (t > 150f && !hinted && step != Step.Sleep) { hinted = true; Hud.Hint("stuck" + step, "N", "Leave this out and go on"); }
        if (Fulfilled(p)) Next(true);
    }
}

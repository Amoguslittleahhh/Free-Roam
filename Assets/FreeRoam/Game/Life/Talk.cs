using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// Talking to people (E): small talk, the way to places, rumours that lead to the hidden gun dealers, small jobs, saying sorry, and talking somebody out of phoning the police. How it goes depends on who they are and on what the player has done.
public static class Talk
{
    // small jobs offered by people in the street: each entry looks at a person and returns an offer, or null (Jobs)
    public class Request { public string line, accept; public Action<Human> yes; }
    public static readonly List<Func<Human, Request>> Requests = new List<Func<Human, Request>>();

    static Human with, near, led, labelOf; static int labelKind; static string label; static Interact.Spot spot; static float lookT, holdT, askT; static Vector3 ledFrom; static Request offer;
    public static Human With => with && (Hud.Talking || Time.time < holdT) ? with : null;   // the person the player is talking with: stands still and looks at him
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Requests.Clear(); with = near = led = labelOf = null; label = null; labelKind = 0; spot = null; lookT = holdT = askT = 0f; offer = null; favourFor = null; favourAt = Vector3.zero; }

    public static void Init()
    {
        spot = new Interact.Spot { radius = 2.5f, text = Label, use = p => { if (near) Open(near, p); } }; Interact.Finder(Find);
    }
    static Interact.Spot Find(Player p)
    {
        if (p.car || p.body.Dead || p.body.HandsUp || Hud.Talking) return null;
        if (Time.time >= lookT)
        {
            lookT = Time.time + 0.12f; near = null; float best = 2f * 2f; Vector3 at = p.transform.position, fw = p.cam ? p.cam.transform.forward : p.transform.forward; fw.y = 0f; fw.Normalize();
            foreach (var h in Peds.People) { if (!h || h.Dead || h.Ragdolled || !h.Walker || !h.Walker.enabled) continue; Vector3 d = h.transform.position - at; if (Mathf.Abs(d.y) > 1.5f) continue; d.y = 0f; float m = d.sqrMagnitude; if (m > best || Vector3.Dot(d, fw) < 0.6f * Mathf.Sqrt(m) || City.BlockAt(h.transform.position.x, h.transform.position.z) == null) continue;   // (not in the middle of the road)
                if (!h.Walker.Calm && Crime.CallOf(h) == null || h.Walker.Leaving) continue; best = m; near = h; }
        }
        if (!near || !near.Walker) return null; spot.at = near.transform.position; return spot;
    }
    static string Label()
    {   // (asked every frame: the words are put together once)
        if (!near || !near.Walker) return "Talk"; int kind = Crime.CallOf(near) != null ? 1 : near.Walker.who.met ? 2 : near.IsCop ? 3 : 4; if (labelOf == near && labelKind == kind) return label; labelOf = near; labelKind = kind; return label = kind == 1 ? "Talk them out of calling the police" : kind == 2 ? "Talk to " + near.Walker.who.name : kind == 3 ? "Talk to the officer" : "Talk";
    }
    // the conversation is over, or somebody else has begun one: nobody is left standing with the phone in the hand
    public static void Leave() { var h = with; with = null; holdT = 0f; Let(h); }
    static void Let(Human h) { if (!h || h == led) return; if (Crime.CallOf(h) != null) Crime.HoldCall(h, false); if (h.Walker && !h.Walker.OnPhone) h.LookAt = null; }

    // called every frame by Peds
    public static void Tick()
    {
        if (with && With == null) Leave();
        if (!led) { led = null; return; }
        if (led.Dead || !led.Walker || Crime.CallOf(led) == null) { led = null; return; }
        if (!led.Walker.Following) { var h = led; led = null; Crime.HoldCall(h, false); if (h.Walker.Calm) h.Walker.PhonePolice(); Peds.Say(h, "No. I'm calling them after all."); return; }
        if ((led.transform.position - ledFrom).sqrMagnitude > 22f * 22f) { var h = led; led = null; Crime.StopCall(h); h.Walker.Follow(0f, null); Peds.Say(h, "All right, all right. Maybe I didn't see it so clearly."); }
    }

    // ---------- the pieces of a conversation ----------
    static string Name(Human h) => h.IsCop ? "Officer" : h.Walker && h.Walker.who.met ? h.Walker.who.name : "Passer-by";
    static void Say(Human h, string line, params (string, Action)[] answers) { if (!h || h.Dead) return; if (with && with != h) Leave(); with = h; holdT = Time.time + 1.2f + line.Length * 0.04f; Voices.Line(h, line); Hud.Talk(h.transform, Name(h), line, answers); }
    static bool Here(Human h) => h && !h.Dead && !h.Ragdolled && h.Walker;
    static Player P => Player.I;

    public static string Greeting(Human h)
    {
        float hr = DayNight.Hours; string t = hr < 5f ? "Still awake?" : hr < 11.5f ? "Morning!" : hr < 14f ? "Lunch already?" : hr < 18f ? "Afternoon." : hr < 22f ? "Evening!" : "So late, still outside?";
        if (DayNight.Rain01 > 0.3f && Random.value < 0.6f) t = "Wah, this rain."; else if (DayNight.SunElevation > 50f && Random.value < 0.3f) t = "So hot today, hor?"; else if (h.Role == Human.Folk.Elderly && Random.value < 0.5f) t = "Hello, hello. Eat already?"; else if (h.Role == Human.Folk.Tourist && Random.value < 0.6f) t = "Oh, hello! Are you from here?";
        else if (h.Role == Human.Folk.Rider) t = "Yes, boss? Quick, ah."; else if (h.Role == Human.Folk.Jogger) t = "Hi! Two minutes, I'm cooling down."; return t;
    }

    static void Open(Human h, Player p)
    {
        if (!Here(h)) return; var w = h.Walker.who; float now = Time.time; if (Crime.CallOf(h) != null) { OnThePhone(h); return; }
        if (h.IsCop) { Officer(h); return; }
        if (!h.Walker.Calm) { Peds.Say(h, TalkLines.Of(TalkLines.busy)); return; }
        if (Exposure.Now >= Exposure.State.Handgun && !w.lead) { Say(h, Exposure.InHand ? "Please don't point that at anybody." : "You know you've got a gun on you, right? I'd rather not talk."); h.Walker.React(Ped.Reaction.BackAway, p.transform.position, 3f); return; }
        if (now < w.angryUntil) { Angry(h); return; }
        string line = now - w.bumpedAt < 60f ? "You're the one who walked into me." : w.lead && DayNight.Hours is > 21f or < 4.5f ? "You lost, or you're looking for something?" : w.met ? "You again! Hello." : Greeting(h); Menu(h, line);
    }
    static void Menu(Human h, string line)
    {
        if (!Here(h)) return; var w = h.Walker.who; var a = new List<(string, Action)>(); if (Time.time - w.bumpedAt < 60f) a.Add(("Sorry about that", () => { w.bumpedAt = -99f; w.angryUntil = 0f; w.temper *= 0.7f; Menu(h, Random.value < 0.5f ? "Never mind, never mind. No blood." : "Okay lah. Just look where you go."); })); else a.Add(("Chat", () => Chat(h)));
        a.Add(("Ask the way", () => Way(h, 0))); a.Add(("What do people talk about here?", () => Rumour(h)));
        if (Time.time > askT) { askT = Time.time + 1f; offer = null; foreach (var f in Requests) { offer = f(h); if (offer != null) break; } } var o = offer; if (o != null) a.Add(("Can I help with something?", () => Offer(h, o))); else a.Add(("What time is it?", () => Menu(h, "It's " + DayNight.Clock + "." + (DayNight.Hours > 22f || DayNight.Hours < 5f ? " Late already." : ""))));
        a.Add(("Goodbye", () => Bye(h))); Say(h, line, a.ToArray());
    }
    static void Bye(Human h) { if (!Here(h)) return; h.Walker.who.met = true; Say(h, TalkLines.Of(TalkLines.bye)); holdT = Time.time + 0.6f; }
    static void Offer(Human h, Request o) { offer = null; Say(h, o.line, (o.accept ?? "I'll do it", () => { if (!Here(h)) return; h.Walker.who.met = true; o.yes?.Invoke(h); }), ("Another time", () => Menu(h, "No problem. It was worth asking."))); }

    static void Chat(Human h)
    {
        if (!Here(h)) return; var w = h.Walker.who; w.said++; if (w.said > 2 + Mathf.RoundToInt(w.chatty * 4f)) { w.met = true; Say(h, w.chatty > 0.5f ? "Aiyo, I talk too much. I really must go now." : "Okay, I have to go."); return; }
        Say(h, TalkLines.Small(h), ("Tell me more", () => Chat(h)), ("What's your name?", () => Who(h)), ("Where do you live?", () => Home(h)), ("Something else", () => Menu(h, "Yes?")), ("Goodbye", () => Bye(h)));
    }
    static void Who(Human h) { if (!Here(h)) return; var w = h.Walker.who; w.met = true; string j = w.job; Menu(h, "I'm " + w.name + ". " + (j == "student" ? "I'm still studying." : j == "on holiday" ? "I'm here on holiday." : j == "between jobs" ? "Between jobs at the moment. Don't ask." : j == "this and that" ? "I do this and that." : j.StartsWith("retired") ? char.ToUpper(j[0]) + j.Substring(1) + "." : j.StartsWith("a ") ? "I'm " + j + "." : "I work as " + ("aeiou".IndexOf(j[0]) >= 0 ? "an " : "a ") + j + ".")); }
    static void Home(Human h)
    {
        if (!Here(h)) return; var w = h.Walker.who; if (h.Role == Human.Folk.Tourist) { Menu(h, w.work != null ? "I'm staying at " + w.work.name + ". The breakfast is dangerous." : "In a small hotel. I keep getting lost on the way back."); return; } if (w.lead && w.nerve > 0.9f || w.chatty < 0.25f || !w.home.Real) { Menu(h, w.home.Real ? "Why do you want to know that?" : "Here and there."); return; }
        bool same = Homes.Mine.Real && Homes.Mine.place == w.home.place; Menu(h, (Random.value < 0.5f ? "I'm at " : "We live at ") + w.home + ", in " + Nav.District(w.home.place.door) + "." + (same ? " Eh, that's your block too, right? I've seen you at the lift." : w.home.floor > 15 ? " Very windy up there." : ""));
    }

    // ---------- the way ----------
    static readonly (string label, PlaceKind kind)[] asked = { ("Something to eat", PlaceKind.Hawker), ("The nearest station", PlaceKind.Station), ("A hospital", PlaceKind.Hospital), ("A shopping mall", PlaceKind.Mall), ("A convenience store", PlaceKind.Convenience), ("Clothes", PlaceKind.Clothes), ("A bank", PlaceKind.Bank), ("A car workshop", PlaceKind.Workshop), ("A police post", PlaceKind.Police), ("A petrol station", PlaceKind.Petrol) };
    static void Way(Human h, int from)
    {
        if (!Here(h)) return; var a = new List<(string, Action)>(); int i = from; for (; i < asked.Length && a.Count < 4; i++) { var q = asked[i]; if (Places.Nearest(q.kind, h.transform.position, true) == null) continue; a.Add((q.label, () => Point(h, q.kind))); }
        if (a.Count == 0) { Menu(h, "I'm not from around here myself, sorry."); return; } int next = i; if (i < asked.Length) a.Add(("Something else", () => Way(h, next))); else a.Add(("Never mind", () => Menu(h, "Anything else?"))); Say(h, from == 0 ? "Where do you want to go?" : "What else is there...", a.ToArray());
    }
    static void Point(Human h, PlaceKind k)
    {
        if (!Here(h)) return; var q = Places.Nearest(k, P.transform.position, true); if (q == null) { Menu(h, "Hm. That I don't know."); return; } if (h.Role == Human.Folk.Tourist && Random.value < 0.5f) { Menu(h, "I've been looking for that myself since this morning."); return; }
        Vector3 d = q.door - h.transform.position; float m = new Vector2(d.x, d.z).magnitude; string far = m < 90f ? "just round the corner" : m < 280f ? "about " + Mathf.Max(2, Mathf.RoundToInt(m / 80f)) + " minutes on foot" : m < 700f ? "a bit of a walk, " + Mathf.RoundToInt(m / 80f) + " minutes" : "far, take a bus or a taxi"; Nav.Set(q.door);
        string dir = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? d.x > 0f ? "east" : "west" : d.z > 0f ? "north" : "south"; h.LookAt = q.door + Vector3.up * 1.5f; Menu(h, TalkLines.Of(TalkLines.directions) + " " + q.name + ", on " + Nav.Street(q.door) + ", " + dir + " of here, " + far + ". I've marked it on your map.");
    }

    // ---------- rumours ----------
    static readonly string[] nothing = { "They say the mall is getting a second food court. That's the news.", "Somebody won the lottery in the next block. Everybody is suddenly very friendly.", "The lift in block D stopped for an hour. Three people inside, now they're best friends.", "They want to cut down two rain trees. There's a petition. I signed twice.", "The satay uncle is retiring. We're all in mourning.", "Nothing happens here. That's why I like it." };
    static readonly string[] hints = { "Things you can't buy in a shop? Bus drivers and bartenders hear everything. Not me.", "At night, after nine, there's sometimes somebody standing about in a dark cap. I walk faster.", "My neighbour says there's a door in one of the back lanes that only opens if you know somebody. I don't know somebody." };
    static Place Dealer(Vector3 at) { Place best = null; float bd = float.MaxValue; foreach (var q in Places.All) if (q.secret && !q.known) { float d = (q.door - at).sqrMagnitude; if (d < bd) { bd = d; best = q; } } return best; }
    static void Rumour(Human h)
    {
        if (!Here(h)) return; var w = h.Walker.who; var q = Dealer(h.transform.position);
        if (!w.lead) { if (q != null && Random.value < 0.45f) Menu(h, TalkLines.Of(hints)); else Menu(h, TalkLines.Of(nothing)); return; }
        if (q == null) { Menu(h, "You know as much as I do by now. Keep your head down."); return; }
        if (Crime.Stars > 0) { Menu(h, "With half the police force behind you? Come back when you're boring."); return; }
        int price = w.nerve > 0.9f ? 120 : 180; bool friendly = w.said >= 2 && w.nerve < 0.9f && w.chatty > 0.5f; if (friendly) price /= 2;
        Say(h, friendly ? "You're all right. I hear things on my shift. $" + price + ", and you never spoke to me." : "Depends who's asking, and for what. $" + price + " and I remember an address.",
            ("Pay $" + price, () => Tip(h, q, price)), ("I'm short. Can I do something for you?", () => Favour(h, q)), ("What kind of address?", () => Say(h, "The kind with no sign on it. Down some steps. They sell what the shops don't.", ("Pay $" + price, () => Tip(h, q, price)), ("Not my thing", () => Bye(h)))), ("Forget it", () => Menu(h, "Forgotten.")));
    }
    static void Tip(Human h, Place q, int price)
    {
        if (!Here(h)) return; if (P.Money < price) { Say(h, "Then come back when you have it."); return; } P.Money -= price; Stats.Spent += price; Reveal(h, q);
    }
    static void Reveal(Human h, Place q)
    {
        q.known = true; Nav.Set(q.door); h.Walker.who.met = true; Hud.Toast("New on your map: " + q.name, Hud.Note.Good); Say(h, "Off " + Nav.Street(q.door) + ", in " + Nav.District(q.door) + ". Go round the back, not the front. And hide whatever you buy: people here phone the police.");
    }
    // no money: he wants a small thing carried away from here first, on foot and unseen
    static Vector3 favourAt; static Place favourFor;
    static void Favour(Human h, Place q)
    {
        if (!Here(h)) return; if (favourFor != null) { Say(h, "You still owe me the last one. Walk past " + Nav.Street(favourAt) + " first."); return; } var stop = Vector3.zero; float best = 0f; foreach (var s in City.BusStops) { float d = (s.at - h.transform.position).magnitude; if (d > 150f && d < 420f && Random.value > best) { best = Random.value; stop = s.at; } } if (stop == Vector3.zero) { Menu(h, "Not today."); return; }
        Say(h, "Somebody is waiting at a bus stop on " + Nav.Street(stop) + ". Walk past, look at nobody, see if the police are about. Then you get your address.", ("I'll do it", () => { favourAt = stop; favourFor = q; Nav.Set(stop); Hud.Toast("Walk past the bus stop on " + Nav.Street(stop)); Say(h, "Slowly. You're waiting for a bus, that's all."); }), ("No", () => Menu(h, "Up to you.")));
    }
    public static void Errands()
    {
        if (favourFor == null || !P || P.car) return; if ((P.transform.position - favourAt).sqrMagnitude > 7f * 7f) return; var q = favourFor; favourFor = null; if (Crime.Stars > 0) { Hud.Toast("You brought the police along. No address for you.", Hud.Note.Bad); return; } q.known = true; Nav.Set(q.door); Hud.Toast("A message: \"Good. " + q.name + ", off " + Nav.Street(q.door) + ".\" It is on your map.", Hud.Note.Good);
    }

    // ---------- bad temper ----------
    static void Angry(Human h)
    {
        var w = h.Walker.who; Say(h, TalkLines.Of(TalkLines.rude), ("Sorry. My mistake", () => { if (!Here(h)) return; if (Random.value < 0.85f - w.temper * 0.5f) { w.angryUntil = 0f; w.bumpedAt = -99f; Menu(h, "Hm. Okay. We all have bad days."); } else { w.angryUntil = Time.time + 20f; Say(h, "Sorry doesn't help. Go away."); } }),
            ("What's your problem?", () =>
            {
                if (!Here(h)) return; w.angryUntil = Time.time + 90f; if (w.nerve > 0.6f && w.temper > 0.55f) { Say(h, "You're my problem. One more word and I call the police."); if (Random.value < 0.5f + w.civic * 0.4f) Crime.Begin(h, 1, P.transform.position, "somebody is threatening people", Random.Range(3f, 6f)); }
                else if (w.nerve < 0.35f) { Say(h, "Nothing, nothing. I'm going."); h.Walker.React(Ped.Reaction.BackAway, P.transform.position, 3f); } else Say(h, "Really? Grow up.");
            }), ("Leave it", () => { }));
    }

    // ---------- an officer on the beat ----------
    static void Officer(Human h)
    {
        float hr = DayNight.Hours; string line = Crime.Calls.Count > 0 ? "One moment, something is coming in on the radio." : hr < 11f ? "Good morning. Can I help you?" : hr < 18f ? "Good afternoon. Everything all right?" : "Good evening. Getting home safely?";
        Say(h, line, ("I'm looking for a place", () => Way(h, 0)), ("Is it safe round here?", () => Say(h, TalkLines.Of(new[] { "Safe enough. Mind the traffic more than the people.", "Quiet lately. If you see somebody with a gun, call us and keep away.", "Low crime doesn't mean no crime. Lock your car.", "It is when people put their phones away and look up." }))), ("What are the rules about guns?", () => Say(h, "Simple: there are none in private hands. If we see one on you, you come with us.")), ("Good day, officer", () => Say(h, "Take care."))); h.Walker.who.met = false;
    }

    // ---------- the call to the police ----------
    static void OnThePhone(Human h)
    {
        var c = Crime.CallOf(h); if (c == null || !Here(h)) return; var w = h.Walker.who; Crime.HoldCall(h, true); int price = Mathf.RoundToInt((40f + c.level * 70f + w.civic * 60f) / 10f) * 10; bool gun = Exposure.Now >= Exposure.State.Handgun; bool grave = c.level >= 3;
        void Won(string line, bool run) { Crime.StopCall(h); Say(h, line); if (run) { holdT = 0f; h.Walker.React(Ped.Reaction.Run, P.transform.position, 6f); } else holdT = Time.time + 1.5f; }
        void Lost(string line, float sooner, bool worse) { Say(h, line); holdT = 0f; Crime.HoldCall(h, false); c.ends = Mathf.Max(Time.time + 2.5f, c.ends - sooner); if (worse) { c.level = Mathf.Min(3, c.level + 1); c.what = "somebody is threatening me"; } }
        Say(h, c.speaking ? "Yes, police? Wait, somebody... What do you want?" : "I saw that. I'm calling the police.",
            ("Put the phone down. Now", () => { if (!Here(h)) return; float k = (gun ? 1.05f : 0.55f) * (1.2f - w.nerve); if (Random.value < k) Won("Okay! Okay. No phone. See? No phone.", true); else Lost("Did you hear that? I am being threatened!", 4f, true); }),
            ("Here's $" + price + ". You saw nothing", () => { if (!Here(h)) return; if (P.Money < price) { Lost("You haven't even got that much.", 0f, false); return; } if (Random.value < (grave ? 0.45f : 1f) - w.civic * 0.45f) { P.Money -= price; Stats.Spent += price; w.paidAt = Time.time; Won("...I was only checking the time.", false); } else Lost("You think you can buy me?", 2f, false); }),
            ("Please. It was a mistake", () => { if (!Here(h)) return; float k = (0.35f + w.chatty * 0.4f - w.civic * 0.25f) * (grave ? 0.2f : 1f) * (gun ? 0.4f : 1f); if (Random.value < k) Won("Haiz. Everybody makes mistakes. Go home.", false); else Lost("Then explain it to them.", 0f, false); }),
            ("Walk with me, I'll explain", () => { if (!Here(h)) return; if (!gun && !grave && w.civic < 0.92f && Random.value < 0.45f + w.nerve * 0.5f) { if (led && led != h) { var old = led; led = null; Crime.HoldCall(old, false); if (old.Walker) old.Walker.Follow(0f, null); } h.Hold(Human.Thing.None); led = h; ledFrom = h.transform.position; h.Walker.Follow(50f, null); Say(h, "Fine. But keep your distance, and talk."); Hud.Toast("Lead them away from here, about 20 metres"); } else Lost("I'm not going anywhere with you.", 0f, false); }));
    }
}

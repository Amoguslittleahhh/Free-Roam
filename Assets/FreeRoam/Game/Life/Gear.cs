using System.Collections.Generic;
using UnityEngine;

// What the player wears and carries besides guns: protection by body part, clothes, a bag that hides a long gun, food, room for ammunition. One of these belongs to the player for good; his body may change (Player.Respawn).
public class Gear
{
    public enum Wear { Head, Body, Legs, Feet }
    // shield: points it adds to the shield bar; bullets: stops handgun rounds; rifle: stops rifle rounds; left: condition 0..1; soft: share of a knock (a fall, a car) it takes; run: running shoes make faster, everything else slows down by its weight
    public class Armour
    {
        public string id, name; public Wear where; public float shield; public bool rifle; public int price; public string note; public float left = 1f; public bool bullets; public float kg, soft, run; public bool legal = true;
        public Armour Copy() => (Armour)MemberwiseClone(); public int RepairPrice => left > 0.985f ? 0 : Mathf.Max(5, Mathf.RoundToInt(price * 0.4f * (1f - left))); public int SellPrice => Mathf.RoundToInt(price * 0.5f * left);
    }
    public static readonly Armour[] All =
    {
        new Armour { id = "bikehelmet",  name = "Cycling helmet",             where = Wear.Head, shield = 5,  soft = 0.10f, kg = 0.3f, price = 45,   note = "Vented foam shell. For falls, not for bullets." },
        new Armour { id = "bumpcap",     name = "Bump cap",                   where = Wear.Head, shield = 4,  soft = 0.07f, kg = 0.4f, price = 38,   note = "A cap with a hard shell inside, as worn in warehouses." },
        new Armour { id = "helmet3a",    name = "Ballistic helmet IIIA",      where = Wear.Head, shield = 15, soft = 0.12f, kg = 1.4f, price = 650,  bullets = true, legal = false, note = "Aramid shell. Stops handgun rounds and splinters." },
        new Armour { id = "helmetvisor", name = "Ballistic helmet with visor", where = Wear.Head, shield = 20, soft = 0.14f, kg = 2.6f, price = 980, bullets = true, legal = false, note = "The same shell with a clear visor in front of the face. Heavy." },
        new Armour { id = "vest2",       name = "Soft vest II",               where = Wear.Body, shield = 25, soft = 0.04f, kg = 2.0f, price = 480,  bullets = true, legal = false, note = "Thin aramid, hardly shows. Stops 9 mm." },
        new Armour { id = "vest3a",      name = "Soft vest IIIA",             where = Wear.Body, shield = 35, soft = 0.05f, kg = 2.9f, price = 720,  bullets = true, legal = false, note = "Stops every common handgun round. Rifle rounds go through." },
        new Armour { id = "carrier",     name = "Plate carrier",              where = Wear.Body, shield = 60, soft = 0.05f, kg = 8.5f, price = 1900, bullets = true, rifle = true, legal = false, note = "Ceramic plates front and back. Stops rifle rounds, a few of them." },
        new Armour { id = "heavy",       name = "Heavy assault vest",         where = Wear.Body, shield = 80, soft = 0.08f, kg = 12.5f, price = 2900, bullets = true, rifle = true, legal = false, note = "Large plates over a full soft vest with shoulder pads. You will feel every kilo." },
        new Armour { id = "padtrousers", name = "Padded trousers",            where = Wear.Legs, shield = 6,  soft = 0.10f, kg = 1.1f, price = 140,  note = "Riding trousers with pads at knee and hip." },
        new Armour { id = "kneeguards",  name = "Knee guards",                where = Wear.Legs, shield = 5,  soft = 0.06f, kg = 0.6f, price = 55,   note = "Hard caps on foam. For tilers, skaters and bad landings." },
        new Armour { id = "legpanels",   name = "Ballistic leg panels",       where = Wear.Legs, shield = 15, soft = 0.07f, kg = 3.2f, price = 620,  bullets = true, legal = false, note = "Aramid over thighs and shins. Stops handgun rounds." },
        new Armour { id = "runners",     name = "Running shoes",              where = Wear.Feet, shield = 1,  soft = 0.02f, kg = 0.5f, run = 0.07f, price = 95, note = "Light and springy: you sprint faster and tire later." },
        new Armour { id = "boots",       name = "Leather boots",              where = Wear.Feet, shield = 4,  soft = 0.07f, kg = 1.3f, price = 120,  note = "Hold the ankle. Good for landing hard." },
        new Armour { id = "steeltoes",   name = "Safety boots",               where = Wear.Feet, shield = 6,  soft = 0.09f, kg = 1.8f, price = 135,  note = "Steel over the toes, thick soles." },
    };
    public static Armour Make(string id) { foreach (var a in All) if (a.id == id) return a.Copy(); return null; }

    public class Bag { public string id, name, note; public int price; public float ammo; public int food; public bool longGun, shortGun; }
    public static readonly Bag[] Bags =
    {
        new Bag { id = "backpack", name = "Backpack",    price = 70,  ammo = 1f,   food = 10, shortGun = true, note = "Room for food and ammunition. A pistol or a submachine gun disappears in it, a rifle does not." },
        new Bag { id = "thermal",  name = "Insulated delivery bag", price = 48, ammo = 0.5f, food = 12, note = "A foil-lined box for the back. Food stays hot, ice stays cold, rain stays out: what delivery riders carry." },   // (WORK)
        new Bag { id = "duffel",   name = "Duffel bag",  price = 60,  ammo = 1.5f, food = 8,  longGun = true, shortGun = true, note = "Takes any gun, unseen, and the most ammunition." },
        new Bag { id = "guitar",   name = "Guitar case", price = 120, ammo = 0.5f, food = 2,  longGun = true, shortGun = true, note = "A long gun fits where the guitar was. Nobody looks twice at a musician." },
    };
    public static Bag BagOf(string id) { foreach (var b in Bags) if (b.id == id) return b; return null; }
    public const int RIG = 85, ROD = 45, KITS_MAX = 3, POCKET_FOOD = 5;

    // a set of clothes: colours of top, bottom and shoes, a cap, a jacket or a high-visibility vest over the top. alpha 0: the cloth as it came.
    public class Outfit { public string name, note; public Color top, bottom, shoes, cap, jacket; public bool hiVis, trousers; public int price; }   // trousers: long ones; otherwise shorts
    static Color C(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
    public static readonly Outfit[] Outfits =
    {
        new Outfit { name = "Your own clothes",   note = "What you came in: grey tee, cargo shorts, trainers.", price = 0 },
        new Outfit { name = "White tee, jeans",   note = "Nobody will remember it.", top = C(0xDEDEDA), bottom = C(0x2C3E5C), shoes = C(0xE8E8E8), trousers = true, price = 45 },
        new Outfit { name = "All black",          note = "Good at night. Warm by day.", top = C(0x17181A), bottom = C(0x1A1B1E), shoes = C(0x202022), cap = C(0x141416), trousers = true, price = 70 },
        new Outfit { name = "Harbour",            note = "Navy top, sand trousers, navy cap.", top = C(0x24385E), bottom = C(0xB09A74), shoes = C(0x8A6A48), cap = C(0x1F2F50), trousers = true, price = 68 },
        new Outfit { name = "Site worker",        note = "Orange safety vest. People look through you.", top = C(0x5B7FA6), bottom = C(0x3A3F47), shoes = C(0x9C7440), cap = C(0xE0B020), hiVis = true, trousers = true, price = 60 },
        new Outfit { name = "Office",             note = "Pale blue shirt, charcoal trousers, polished shoes.", top = C(0xA9C2DC), bottom = C(0x2B2D31), shoes = C(0x2A1D16), trousers = true, price = 95 },
        new Outfit { name = "Bomber jacket",      note = "Olive jacket over a white tee.", top = C(0xDEDEDA), bottom = C(0x23262B), shoes = C(0xE8E8E8), jacket = C(0x4C5538), trousers = true, price = 140 },
        new Outfit { name = "Windbreaker",        note = "Red and light over shorts, for wet afternoons.", top = C(0x2B2E33), bottom = C(0x2B2E33), shoes = C(0xD8D8D8), jacket = C(0xB3322A), price = 95 },
        new Outfit { name = "Batik green",        note = "Leaf green with cream trousers, for a wedding or a festival.", top = C(0x3E7D5A), bottom = C(0xD9CDB4), shoes = C(0x6A4630), trousers = true, price = 85 },
        new Outfit { name = "Runner",             note = "Bright yellow top, dark shorts, a cap against the sun.", top = C(0xD7D934), bottom = C(0x1D2126), shoes = C(0xF07A3A), cap = C(0xECECEC), price = 75 },
        new Outfit { name = "Kopitiam",           note = "Faded pink, grey shorts. Fits in at any hawker centre.", top = C(0xC98F8C), bottom = C(0x7C7F82), shoes = C(0xB8B4AA), price = 38 },
        new Outfit { name = "Denim jacket",       note = "Blue on blue, with a rust cap.", top = C(0xCFCBC0), bottom = C(0x34507A), shoes = C(0x8A5A3A), jacket = C(0x4A6C98), cap = C(0x9A4A2A), trousers = true, price = 150 },
        new Outfit { name = "Courier",            note = "Teal polo and cap. You could be delivering anything.", top = C(0x1E8C8A), bottom = C(0x2F3338), shoes = C(0x26282B), cap = C(0x1A7876), trousers = true, price = 65 },
        new Outfit { name = "Grey suit jacket",   note = "Slate jacket, white shirt. Doors open.", top = C(0xE4E4E2), bottom = C(0x50555C), shoes = C(0x20140E), jacket = C(0x50555C), trousers = true, price = 260 },
        new Outfit { name = "Raincoat",           note = "Yellow, light, with a hood under the cap. Keeps the rain off and leaves both hands free.", top = C(0x2F3338), bottom = C(0x2F3338), shoes = C(0x3A3F47), jacket = C(0xE3B41C), cap = C(0xE3B41C), trousers = true, price = Weather.PONCHO },   // (WORK: Weather looks for this name)
    };

    // ---------- what he has ----------
    public readonly Dictionary<Wear, Armour> worn = new Dictionary<Wear, Armour>(); public readonly List<Armour> spare = new List<Armour>();   // spare: owned, not worn
    public string bag;            // null: none; "backpack", "duffel", "guitar" (see Bags); a long gun fits in, unseen, if BagOf(bag).longGun
    public bool rig;              // a belt with pouches: more ammunition
    public bool rod;              // a fishing rod
    public float Room => 1f - hunger - gut;   // what still fits into his stomach
    public int Meals;             // how often he has eaten (the tutorial looks at it)
    public bool gunsHidden;       // the player has chosen to hide what he carries (key J)
    public int outfit; public readonly HashSet<int> wardrobe = new HashSet<int> { 0 };   // index of the clothes he wears; changing them makes witnesses' descriptions useless. wardrobe: those he owns
    public readonly Dictionary<string, int> food = new Dictionary<string, int>();   // id -> how many (medicine, too)
    public float hunger = 1f;     // 1 = full, 0 = starving
    public int version;           // goes up whenever something he wears changes (the look follows it)
    public float ShieldMax { get { float s = 0f; foreach (var a in worn.Values) s += a.shield; return s; } }
    public float Shield { get { float s = 0f; foreach (var a in worn.Values) s += a.shield * a.left; return s; } }
    public float Weight { get { float s = 0f; foreach (var a in worn.Values) s += a.kg; return s; } }
    // for whoever moves him: how fast he sprints compared with somebody in plain clothes
    public float SprintSpeed { get { float run = 0f; foreach (var a in worn.Values) run += a.run; return Mathf.Clamp(1f - 0.008f * Weight + run, 0.8f, 1.1f); } }
    public float AmmoRoom { get { var b = BagOf(bag); return 1f + (rig ? 1f : 0f) + (b != null ? b.ammo : 0f); } }
    public int FoodRoom { get { var b = BagOf(bag); return POCKET_FOOD + (b != null ? b.food : 0); } }
    public int FoodCount { get { int n = 0; foreach (var kv in food) if (Food.Of(kv.Key)?.sort != Dish.Sort.Medicine) n += kv.Value; return n; } }

    public void PutOn(Armour a) { if (a == null) return; spare.Remove(a); if (worn.TryGetValue(a.where, out var old) && old != a) spare.Add(old); worn[a.where] = a; Changed(); }
    public void TakeOff(Wear w) { if (!worn.TryGetValue(w, out var a)) return; worn.Remove(w); spare.Add(a); Changed(); }
    public void Dress(int i) { if (i < 0 || i >= Outfits.Length || i == outfit) return; outfit = i; wardrobe.Add(i); Changed(); }
    public void Carry(string id) { bag = id; Changed(); }
    public void Changed() { version++; expect = -1f; if (Player.I && Player.I.gear == this && Player.I.body) Match(Player.I.body); }

    // does this gun disappear when he hides what he carries? a pistol under the shirt, a long gun only in a bag it fits in
    public bool CanHide(GunDef d) { if (d == null || d.melee || d.handgun) return true; var b = BagOf(bag); return b != null && (b.longGun || b.shortGun && (d.model == "mp5" || d.model == "p90")); }

    // ---------- being hit ----------
    // What reaches the body of a round that struck 'part' with energyJ joules and would have done dmg points; the piece that covers it wears out. (Human.Hit asks this for the player.)
    public float Stop(Human.Part part, float energyJ, float dmg, bool handgun)
    {
        Wear w; switch (part) { case Human.Part.Head: w = Wear.Head; break; case Human.Part.Chest: case Human.Part.Spine: w = Wear.Body; break; case Human.Part.Hips: case Human.Part.Thigh: case Human.Part.Shin: w = Wear.Legs; break; case Human.Part.Foot: w = Wear.Feet; break; default: return dmg; }
        if (!worn.TryGetValue(w, out var a) || a.left <= 0.02f) return dmg;
        if (!a.bullets) { WearOut(a, 6f); return dmg * 0.95f; }
        if (handgun) { WearOut(a, energyJ / (a.rifle ? 90f : 55f)); return w == Wear.Head ? Mathf.Min(35f, energyJ / 25f) : dmg * 0.12f; }   // the bruise remains
        if (a.rifle) { WearOut(a, energyJ / 75f); return dmg * 0.14f; }
        WearOut(a, 12f); return dmg * 0.85f;   // a rifle round goes through soft armour
    }
    void WearOut(Armour a, float points) { bool was = a.left > 0.02f; a.left = Mathf.Max(0f, a.left - points / Mathf.Max(8f, a.shield)); if (was && a.left <= 0.02f) { a.left = 0f; Hud.Toast(a.name + " is finished. Have it repaired.", Hud.Note.Bad); } if (Player.I) Match(Player.I.body); }
    void Match(Human b) { if (b) b.Armor = expect = Shield; }

    Human body; Player owner; float expect = -1f, hurtAt = -99f, lastStam = -1f, gut, gutHealth; int warned;
    void Hurt(Human who, float dmg, Human by)
    {
        if (Arena.On) return; hurtAt = Time.time; Care.Hurt(dmg, by); if (by != null || who.Dead || dmg < 3f) return;   // padding helps in a fall and against a car
        float k = 0f, most = 0f; Armour hit = null; foreach (var a in worn.Values) if (a.left > 0.02f) { k += a.soft; if (a.soft > most) { most = a.soft; hit = a; } } if (hit == null) return; who.Health = Mathf.Min(100f, who.Health + dmg * Mathf.Min(0.35f, k)); WearOut(hit, dmg * 0.08f);
    }

    // ---------- every frame ----------
    public void Tick(Player p)
    {
        owner = p; if (body != p.body) { if (body) body.OnHurt -= Hurt; body = p.body; body.OnHurt += Hurt; Match(body); lastStam = p.Stamina; }
        if (expect < 0f) Match(body); else if (body.Armor != expect) { if (body.Armor < expect) Took(expect - body.Armor); Match(body); }   // struck without anybody asking Stop: the vest pays
        Ammo.Sync(p.arms); float dt = Time.deltaTime; if (dt <= 0f || body.Dead) return;

        // hunger: from full to empty in 40 minutes, faster on the run
        bool sprint = p.car == null && body.Velocity.sqrMagnitude > 25f; hunger = Mathf.Clamp01(hunger - dt / 2400f * (sprint ? 1.8f : 1f));
        if (gut > 0f) { float g = Mathf.Min(gut, dt * 0.35f); gut -= g; hunger = Mathf.Min(1f, hunger + g); } if (gutHealth > 0f) { float g = Mathf.Min(gutHealth, dt * 12f); gutHealth -= g; body.Health = Mathf.Min(100f, body.Health + g); }
        if (hunger < 0.02f) { if (body.Health > 20f) body.Health = Mathf.Max(20f, body.Health - dt * 0.12f); }   // weaker and weaker, but nobody drops dead of it here
        else if (hunger >= 0.3f && body.Health < 70f && Time.time - hurtAt > 12f) body.Health = Mathf.Min(70f, body.Health + dt * 0.45f);   // scratches heal by themselves; the last third needs a doctor or a kit
        int level = hunger > 0.32f ? 0 : hunger > 0.28f ? warned : hunger > 0.03f ? 1 : 2; if (level > warned) Hud.Toast(level == 1 ? "You are hungry. Stamina comes back slowly now." : "You are starving. Eat something soon.", Hud.Note.Bad); if (level == 1 && level > warned && FoodCount > 0) Hud.Hint("eat", "B", "Eat what you carry", "I", "Everything you carry"); warned = level;

        // stamina: weight costs more of it, an empty stomach gives it back slowly (the player's own code fills and empties the bar; this only bends it)
        float d = p.Stamina - lastStam; if (lastStam >= 0f && d != 0f) { float k = d < 0f ? Weight * 0.015f - (HasRun ? 0.12f : 0f) : hunger < 0.3f ? -0.65f : Boost.Slumping ? -0.5f : 0f; if (Mathf.Abs(d) < 0.2f) p.Stamina = Mathf.Clamp01(p.Stamina + d * k); } Boost.Tick(p, dt); lastStam = p.Stamina;
    }
    static readonly Wear[] took = { Wear.Body, Wear.Legs, Wear.Head, Wear.Feet };
    bool HasRun => worn.TryGetValue(Wear.Feet, out var f) && f.run > 0f;
    void Took(float points)
    {
        foreach (var w in took) { if (points <= 0f) return; if (!worn.TryGetValue(w, out var a) || a.left <= 0f) continue; float t = Mathf.Min(points, a.shield * a.left); points -= t; a.left = Mathf.Max(0f, a.left - t / a.shield); if (a.left < 0.02f) { a.left = 0f; Hud.Toast(a.name + " is finished. Have it repaired.", Hud.Note.Bad); } }
    }

    // ---------- eating ----------
    public int Count(string id) => food.TryGetValue(id, out int n) ? n : 0;
    public bool CanPack(Dish d) => d.sort == Dish.Sort.Medicine ? Count(d.id) < KITS_MAX : FoodCount < FoodRoom;
    public void Pack(string id, int n = 1) { food[id] = Count(id) + n; if (food[id] <= 0) food.Remove(id); }
    public void Consume(Dish d)
    {
        if (d == null) return; if (d.fill > 0f) { gut = Mathf.Min(gut + d.fill, 1.1f); if (d.fill > 0.09f) Meals++; } gutHealth += d.health; var p = Player.I; if (d.stamina > 0f && p) { p.Stamina = Mathf.Clamp01(p.Stamina + d.stamina); lastStam = p.Stamina; } if (d.boost > 0f && p) { Boost.Drink(p, d.boost); lastStam = p.Stamina; } Food.Sound(d);
    }
    // one of several bites
    public void Nibble(Dish d, float part) { gut = Mathf.Min(gut + d.fill * part, 1.1f); gutHealth += d.health * part; var p = Player.I; if (p && d.stamina > 0f) { p.Stamina = Mathf.Clamp01(p.Stamina + d.stamina * part); lastStam = p.Stamina; } Synth.Play2D(d.sort == Dish.Sort.Drink ? Synth.Noise("gulp", 0.13f, 1f, 420f) : Synth.Noise("bite", 0.09f, 1f, 2600f), 0.3f); if (part < 1f && d.fill > 0.09f && Random.value < part) Meals++; }
    public bool Use(string id) { if (Count(id) <= 0) return false; Pack(id, -1); Consume(Food.Of(id)); return true; }
    // key B: the thing that suits his hunger best, without waste
    public void EatBest()
    {
        if (body && body.Dead || eatAt > Time.time) return; Dish best = null; float bs = float.MaxValue, want = Mathf.Clamp01(1f - hunger - gut);
        foreach (var kv in food) { var d = Food.Of(kv.Key); if (d == null || kv.Value <= 0 || d.sort == Dish.Sort.Medicine) continue; float s = d.fill > want + 0.1f ? 1f + d.fill - want : want - d.fill; if (d.sort == Dish.Sort.Drink) s = Player.I && Player.I.Stamina < 0.5f && want < 0.3f ? 0f : 3f; if (s < bs) { bs = s; best = d; } }
        if (best == null) { Hud.Toast(FoodCount == 0 ? "You carry nothing to eat. Hawker centres and convenience stores sell food." : "Nothing here to eat now", Hud.Note.Info); return; }
        if (want < 0.06f && best.sort != Dish.Sort.Drink) { Hud.Toast("You are full", Hud.Note.Info); return; }
        eatAt = Time.time + 1.2f; Use(best.id); Hud.Toast(best.name + ": " + best.Effect, Hud.Note.Good);
    }
    float eatAt;
    public void Feed(float to) { hunger = Mathf.Max(hunger, to); gut = 0f; warned = 0; }   // fed by somebody else (a ward, a cell)
}

using System.Collections.Generic;
using UnityEngine;

// Everything one can eat, drink or take: what it costs, how much it fills, what else it does. Hawker dishes, things from the shelf, and what the pharmacy sells.
public class Dish
{
    public enum Sort { Meal, Snack, Drink, Medicine }
    public string id, name, story; public Sort sort; public int cents; public float fill, health, stamina, boost; public int minutes;   // fill: share of a full stomach; health: points; stamina: share of the bar; boost: seconds of unlimited stamina; minutes: how long it takes at the table
    public string Effect
    {
        get
        {
            string s = ""; void Add(string t) => s += (s == "" ? "" : ", ") + t; if (boost > 0f) Add("unlimited stamina for " + Food.Time(boost)); if (fill > 0f) Add("fills " + Mathf.RoundToInt(fill * 100f) + "%"); if (stamina > 0f && boost <= 0f) Add("stamina +" + Mathf.RoundToInt(stamina * 100f) + "%"); if (health > 0f) Add("health +" + Mathf.RoundToInt(health)); return s;
        }
    }
}

public static class Food
{
    static Dish M(string id, string name, float price, float fill, int min, string story, float stamina = 0f, float health = 0f) => new Dish { id = id, name = name, sort = Dish.Sort.Meal, cents = Mathf.RoundToInt(price * 100f), fill = fill, minutes = min, story = story, stamina = stamina, health = health };
    static Dish D(string id, string name, float price, float fill, float stamina, string story, float health = 0f) => new Dish { id = id, name = name, sort = Dish.Sort.Drink, cents = Mathf.RoundToInt(price * 100f), fill = fill, minutes = 5, stamina = stamina, story = story, health = health };
    static Dish S(string id, string name, float price, float fill, string story, float stamina = 0f) => new Dish { id = id, name = name, sort = Dish.Sort.Snack, cents = Mathf.RoundToInt(price * 100f), fill = fill, minutes = 5, stamina = stamina, story = story };
    static Dish E(string id, string name, float price, float secs, string story) => new Dish { id = id, name = name, sort = Dish.Sort.Drink, cents = Mathf.RoundToInt(price * 100f), fill = 0.03f, minutes = 3, stamina = 1f, boost = secs, story = story };
    public static string Time(float s) => s < 90f && s % 60f != 0f || s < 60f ? Mathf.CeilToInt(s) + " s" : s % 60f < 1f ? Mathf.RoundToInt(s / 60f) + " min" : Mathf.FloorToInt(s / 60f) + " min " + Mathf.RoundToInt(s % 60f) + " s";
    static Dish P(string id, string name, float price, float health, float stamina, string story) => new Dish { id = id, name = name, sort = Dish.Sort.Medicine, cents = Mathf.RoundToInt(price * 100f), health = health, stamina = stamina, story = story };

    public static readonly Dish[] All =
    {
        // from the stalls
        M("chickenrice", "Chicken rice", 4.50f, 0.55f, 15, "Poached chicken, rice cooked in the broth, chilli and ginger on the side.", 0.2f),
        M("laksa", "Laksa", 5.50f, 0.60f, 15, "Thick noodles in coconut curry with prawns and cockles. Mind your shirt."),
        M("prata", "Roti prata, two pieces", 2.80f, 0.32f, 10, "Flipped, folded and crisp, with fish curry to dip it in."),
        M("nasilemak", "Nasi lemak", 4.80f, 0.55f, 15, "Coconut rice, fried chicken wing, egg, anchovies and sambal."),
        M("ckt", "Char kway teow", 5.00f, 0.58f, 15, "Flat noodles fried hot and dark, with plenty of wok breath."),
        M("hokkien", "Hokkien mee", 6.00f, 0.60f, 15, "Two kinds of noodles in prawn stock. Squeeze the lime over it."),
        M("bakchormee", "Bak chor mee", 5.00f, 0.52f, 15, "Minced meat noodles with vinegar. The queue is part of it."),
        M("satay", "Satay, ten sticks", 8.00f, 0.50f, 20, "Straight off the charcoal, with peanut sauce and cucumber."),
        M("fishsoup", "Sliced fish soup", 6.50f, 0.45f, 15, "Clear and light. What one orders when one has to run later.", 0.4f, 4f),
        M("meegoreng", "Mee goreng", 5.00f, 0.55f, 15, "Red, sweet and fierce, with an egg fried through it."),
        M("wantonmee", "Wanton mee", 4.80f, 0.50f, 15, "Springy noodles, roast pork and dumplings in a small bowl of soup."),
        M("caifan", "Mixed rice, two dishes", 4.20f, 0.52f, 12, "Point at what you want. The auntie knows the price before you do."),
        M("briyani", "Chicken briyani", 7.00f, 0.70f, 20, "A mountain of spiced rice with a whole leg hidden in it."),
        M("rojak", "Rojak", 4.00f, 0.28f, 10, "Fruit, fritters and prawn paste. It should not work, and it does."),
        M("popiah", "Popiah, two rolls", 3.60f, 0.26f, 8, "Fresh rolls with stewed turnip. Eat before they fall apart."),
        M("carrotcake", "Fried carrot cake", 4.00f, 0.42f, 12, "No carrot and no cake: radish and egg, black or white."),
        M("icekacang", "Ice kacang", 3.00f, 0.18f, 8, "A hill of shaved ice, syrup and beans. Cools down anybody.", 0.35f),
        M("chendol", "Chendol", 3.00f, 0.20f, 8, "Green jelly, coconut milk and palm sugar.", 0.25f),
        D("kopi", "Kopi", 1.40f, 0.04f, 0.45f, "Strong, sweet, out of a sock. Wakes the dead."),
        D("kopipeng", "Kopi peng", 1.90f, 0.06f, 0.50f, "The same with ice, for the afternoon."),
        D("tehtarik", "Teh tarik", 1.70f, 0.06f, 0.35f, "Milk tea, poured from arm's length until it foams."),
        D("sugarcane", "Sugar cane juice", 2.20f, 0.08f, 0.50f, "Pressed while you wait, with a slice of lemon."),
        D("limejuice", "Lime juice", 2.00f, 0.04f, 0.35f, "Sour enough to make you stand up straight."),
        // from the shelf (shops, kiosks, vending machines)
        S("kayatoast", "Kaya toast", 2.40f, 0.22f, "Coconut jam and cold butter between two thin slices."),
        S("onigiri", "Rice triangle, tuna", 2.20f, 0.20f, "Pull at one, two, three. In that order."),
        S("currypuff", "Curry puff", 1.80f, 0.18f, "Potato and egg in a crisp shell."),
        S("sandwich", "Egg sandwich", 3.20f, 0.26f, "Yesterday's, probably. Still good."),
        S("cupnoodles", "Cup noodles", 2.50f, 0.30f, "Hot water is by the door."),
        S("crisps", "Prawn crackers", 1.60f, 0.12f, "Mostly air, and gone at once."),
        S("banana", "Banana", 0.60f, 0.10f, "Comes in its own packaging.", 0.1f),
        S("chocolate", "Chocolate bar", 1.90f, 0.14f, "Keep it out of the sun.", 0.2f),
        S("bento", "Chilled bento", 5.90f, 0.48f, "Teriyaki chicken, a minute in the microwave."),
        D("water", "Water, half a litre", 1.00f, 0.02f, 0.30f, "What the body really wants in this heat."),
        D("isotonic", "Isotonic drink", 1.80f, 0.04f, 0.60f, "Salt and sugar for people who run."),
        E("energy", "Kilat energy drink", 3.30f, 60f, "250 ml, tastes of melted sweets. You do not get tired for a minute, and then you do."),
        E("energymax", "Harimau Max", 4.90f, 120f, "Half a litre with a tiger on it. Two minutes without getting tired. One a day, says the label."),
        E("energylite", "Kilat Zero, no sugar", 2.60f, 45f, "The slim silver can. Shorter, cheaper, and it tastes of nothing in particular."),
        D("soya", "Soya milk", 1.50f, 0.08f, 0.20f, "Cold from the fridge, less sweet if you ask."),
        // from the pharmacy
        P("painkillers", "Painkillers", 8.50f, 15f, 0.25f, "Takes the edge off. Two tablets, then wait."),
        P("plasters", "Bandages and plasters", 12.00f, 22f, 0f, "For cuts and scrapes. Clean the wound first."),
        P("firstaid", "First-aid kit", 28.00f, 45f, 0f, "Dressings, tourniquet, antiseptic. Buys time until a doctor sees it."),
    };
    static readonly Dictionary<string, Dish> byId = new Dictionary<string, Dish>();
    public static Dish Of(string id) { if (byId.Count == 0) foreach (var d in All) byId[d.id] = d; return id != null && byId.TryGetValue(id, out var x) ? x : null; }
    public static readonly string[] Hawker = { "chickenrice", "laksa", "nasilemak", "prata", "ckt", "hokkien", "bakchormee", "wantonmee", "caifan", "briyani", "fishsoup", "meegoreng", "satay", "carrotcake", "rojak", "popiah", "icekacang", "chendol", "kopi", "kopipeng", "tehtarik", "sugarcane", "limejuice", "water" };
    public static readonly string[] Shelf = { "onigiri", "sandwich", "bento", "cupnoodles", "kayatoast", "currypuff", "banana", "chocolate", "crisps", "water", "isotonic", "energylite", "energy", "energymax", "soya" };
    public static readonly string[] Vending = { "water", "isotonic", "energylite", "energy", "energymax", "soya", "chocolate", "crisps" };
    public static readonly string[] Pharmacy = { "painkillers", "plasters", "firstaid" };

    // the sound of it: three bites, or two swallows
    public static void Sound(Dish d)
    {
        if (d.sort == Dish.Sort.Medicine) { Trade.Cloth(0.35f); return; }
        if (d.sort == Dish.Sort.Drink) { var gulp = Synth.Noise("gulp", 0.13f, 1f, 420f); Synth.Play2D(gulp, 0.6f); Synth.Play2D(gulp, 0.55f, 0.42f); return; }
        var bite = Synth.Noise("bite", 0.09f, 1f, 2600f); for (int i = 0; i < 3; i++) Synth.Play2D(bite, 0.32f - i * 0.05f, i * 0.34f);
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Everything he has on him, on one page (key I): how he looks, what he wears, his guns and ammunition, what there is to eat, and his papers.
public partial class Hud
{
    void BuildInventory()
    {
        var p = Player.I; var g = p.gear; var cols = Ui.Box(body, "cols"); void Again() => SetTab(tab);
        // the look: himself, and the clothes he owns
        var look = Ui.Box(cols, "inv-look"); if (stage == null) stage = GunStage.Create(transform); stage.gameObject.SetActive(true); stage.Dress(GearLook.Set.Of(g)); var pic = Ui.Box(look, "stage inv-pic"); pic.pickingMode = PickingMode.Position; pic.style.backgroundImage = Background.FromRenderTexture(stage.Picture); pic.AddManipulator(new Turner(stage));
        var own = new List<int>(g.wardrobe); own.Sort(); int at = Mathf.Max(0, own.IndexOf(g.outfit)); look.Add(new OptionRow("Clothes", own.Count, () => Mathf.Max(0, own.IndexOf(g.outfit)), i => { g.Dress(own[i]); stage.Dress(GearLook.Set.Of(g)); }, i => Gear.Outfits[own[i]].name));
        VisualElement Card(string h, string right = null) { var c = Ui.Box(cols, "col card inv-card"); var r = Ui.Box(c, "row between mb8"); Ui.Label(r, h, "h2"); if (right != null) Ui.Label(r, right, "dim"); var s = new ScrollView(ScrollViewMode.Vertical); s.AddToClassList("inv-scroll"); s.horizontalScrollerVisibility = ScrollerVisibility.Hidden; c.Add(s); return s; }
        VisualElement Row(VisualElement to, Ico icon, Color c, string name, string note, Texture2D gun = null) { var r = Ui.Box(to, "inv-row"); if (gun) { var q = Ui.Box(r, "inv-gun"); q.style.backgroundImage = new StyleBackground(gun); } else r.Add(new IconEl(icon, c, "s26 mr10")); var t = Ui.Box(r, "grow"); Ui.Label(t, name, "inv-name wrap"); if (!string.IsNullOrEmpty(note)) Ui.Label(t, note, "dim small wrap"); return r; }
        void Do(VisualElement r, string label, System.Action a, bool on = true) { var b = Ui.Button(r, label, "mini", () => { a(); Again(); }); b.SetEnabled(on); }

        // protection
        var w = Card("Protection", "Shield " + Mathf.RoundToInt(g.Shield) + " of " + Mathf.RoundToInt(g.ShieldMax));
        foreach (Gear.Wear part in System.Enum.GetValues(typeof(Gear.Wear)))
        {
            var k = part; if (g.worn.TryGetValue(part, out var a)) { var r = Row(w, Trade.Icon(part), a.left > 0.3f ? Ui.Blue : Ui.Red, a.name, Trade.Part(part) + ", +" + Mathf.RoundToInt(a.shield * a.left) + ", condition " + Mathf.RoundToInt(a.left * 100f) + "%"); Do(r, "Take off", () => g.TakeOff(k)); }
            else Row(w, Trade.Icon(part), Ui.A(Ui.Text, 0.3f), Trade.Part(part), "Nothing worn").AddToClassList("inv-none");
        }
        if (g.spare.Count > 0) { Ui.Label(w, "In your bag", "h3 mt16"); foreach (var a in g.spare.ToArray()) { var k = a; Do(Row(w, Trade.Icon(a.where), Ui.Text, a.name, "Condition " + Mathf.RoundToInt(a.left * 100f) + "%"), "Put on", () => g.PutOn(k)); } }
        Ui.Label(w, "Weight " + g.Weight.ToString("0.0") + " kg, sprint speed " + (g.SprintSpeed >= 1f ? "+" : "-") + Mathf.Abs((g.SprintSpeed - 1f) * 100f).ToString("0") + "%. Dealers and outfitters repair what is worn out.", "dim small wrap mt16");
        Ui.Label(w, "Bag", "h3 mt24"); var bag = Gear.BagOf(g.bag); var br = Row(w, Ico.Bag, bag != null ? Ui.Amber : Ui.A(Ui.Text, 0.3f), bag != null ? bag.name : "No bag", bag != null ? bag.longGun ? "Hides any gun" : "Hides a pistol or a submachine gun" : "A long gun can only be hidden in a bag"); if (bag != null) Do(br, "Leave it", () => g.Carry(null)); if (g.rig) Row(w, Ico.Ammo, Ui.Amber, "Belt rig", "Twice the ammunition");

        // guns and ammunition
        int armed = 0; foreach (var s in p.arms.slots) if (!s.d.melee) armed++; var c2 = Card("Guns", armed == 0 ? null : g.gunsHidden ? "Hidden, J shows them" : "In sight, J hides them");
        for (int i = 0; i < p.arms.slots.Count; i++) { var s = p.arms.slots[i]; if (s.d.melee) continue; int k = i; bool held = p.arms.cur == i; var r = Row(c2, Ico.Gun, Ui.Amber, s.d.name, s.inMag + " loaded" + (g.CanHide(s.d) ? "" : ", too long to hide"), Resources.Load<Texture2D>("UI/Guns/" + s.d.model)); r.Insert(0, Ui.Label(null, (i + 1).ToString(), "keycap")); Do(r, held ? "In hand" : "Take", () => p.Equip(k), !held && p.car == null); }
        if (armed == 0) Row(c2, Ico.Gun, Ui.A(Ui.Text, 0.3f), "No guns", "Private firearms are against the law here. Those who sell them do not put up a sign: ask around.");
        Ui.Label(c2, "Ammunition", "h3 mt24"); bool any = false; for (int i = 0; i < Ammo.KINDS; i++) { int n = Ammo.Carried(i); if (n == 0) continue; any = true; Fact(c2, Ammo.All[i].name, n + " of " + Ammo.Limit(i), n / (float)Mathf.Max(1, Ammo.Limit(i))); } if (!any) Ui.Label(c2, "None", "dim");
        if (!Store.Safe.Empty) { string safe = ""; for (int i = 0; i < Ammo.KINDS; i++) if (Store.Safe.ammo[i] > 0) safe += (safe == "" ? "" : ", ") + Store.Safe.ammo[i] + " " + Ammo.All[i].name; foreach (var s in Store.Safe.guns) safe += (safe == "" ? "" : ", ") + s.d.name; if (Store.Safe.cash > 0) safe += (safe == "" ? "$" : ", $") + Store.Safe.cash.ToString("N0"); Ui.Label(c2, "In your safe at home", "h3 mt16"); Ui.Label(c2, safe, "dim small wrap"); }

        // food and papers
        var f = Card("Food", g.FoodCount + " of " + g.FoodRoom); Fact(f, "Stomach", Mathf.RoundToInt(g.hunger * 100f) + "%", g.hunger); Fact(f, "Health", Mathf.RoundToInt(p.body.Health) + "%", p.body.Health / 100f); bool none = true;
        foreach (var kv in new List<KeyValuePair<string, int>>(g.food)) { var d = Food.Of(kv.Key); if (d == null || kv.Value <= 0) continue; none = false; bool drug = d.sort == Dish.Sort.Medicine; string id = kv.Key; Do(Row(f, drug ? Ico.Pill : d.sort == Dish.Sort.Drink ? Ico.Cup : Ico.Food, drug ? Ui.Green : Ui.Amber, d.name + (kv.Value > 1 ? " x " + kv.Value : ""), d.Effect), drug ? "Use" : d.sort == Dish.Sort.Drink ? "Drink" : "Eat", () => g.Use(id), !drug || p.body.Health < 99.5f); }
        if (none) Ui.Label(f, "Nothing to eat with you. Key B eats what suits your hunger best.", "dim small wrap");
        Ui.Label(f, "Papers", "h3 mt24"); void Paper(string k, string v, bool bad = false) { var r = Ui.Box(f, "stat paper"); Ui.Label(r, k, "stat-k"); Ui.Label(r, v, bad ? "stat-v bad" : "stat-v"); }
        Ui.Label(f, Homes.Mine.Real ? Homes.Mine.ToString() : "No fixed address", "wrap mb8"); Paper("Day", Days.Day + ", " + Days.Name(Days.Day)); Paper("In your pocket", Purse.S((int)System.Math.Min(int.MaxValue, Purse.Have))); Paper(Bank.NAME, "$" + Bank.Balance.ToString("N0")); if (Bank.Loan > 0) Paper("Loan", "$" + Bank.Loan.ToString("N0"), true); if (Bills.Hospital > 0) Paper(Bills.Refused ? "Hospital, unpaid" : "Hospital, instalments", "$" + Bills.Hospital.ToString("N0"), true); if (Bills.Court > 0) Paper("Court fines", "$" + Bills.Court.ToString("N0"), true); Paper("Hospital insurance", Bills.Insured ? (Bills.Plan == 2 ? "Plus" : "Basic") + " to day " + Bills.PlanTill : "None"); foreach (var car in Garage.Mine) Paper("Your " + car.name, car.plate);
    }

    // what stands for a kind of place, on the map and in lists
    public static (Ico icon, Color c, string name) Sign(PlaceKind k) => k switch
    {
        PlaceKind.Hospital => (Ico.Hospital, Ui.Red, "Hospital"), PlaceKind.Police => (Ico.Police, Ui.Blue, "Police station"), PlaceKind.GunDealer => (Ico.Gun, Ui.Amber, "Gun dealer"), PlaceKind.Convenience => (Ico.Cup, Ui.Green, "Convenience store"), PlaceKind.Hawker => (Ico.Food, Ui.Amber, "Hawker centre"), PlaceKind.Mall => (Ico.Bag, Ui.Amber, "Mall"),
        PlaceKind.Clothes => (Ico.Shirt, Ui.Text, "Clothes"), PlaceKind.Outfitter => (Ico.Helmet, Ui.Text, "Outfitter"), PlaceKind.Station => (Ico.Train, Ui.Green, "MRT station"), PlaceKind.School => (Ico.School, Ui.Text, "School"), PlaceKind.FireStation => (Ico.Flame, Ui.Red, "Fire station"), PlaceKind.Hotel => (Ico.Bed, Ui.Blue, "Hotel"), PlaceKind.Petrol => (Ico.Fuel, Ui.Green, "Petrol station"),
        PlaceKind.Workshop => (Ico.Wrench, Ui.Amber, "Workshop"), PlaceKind.Bank => (Ico.Cash, Ui.Green, "Bank"), PlaceKind.Library => (Ico.Book, Ui.Text, "Library"), PlaceKind.Gym => (Ico.Run, Ui.Text, "Gym"), PlaceKind.Camp => (Ico.Shield, Ui.Green, "Army camp"), PlaceKind.Depot => (Ico.Bus, Ui.Text, "Depot"), PlaceKind.Temple => (Ico.Home, Ui.Amber, "Temple"), PlaceKind.Office => (Ico.Work, Ui.Text, "Office"), PlaceKind.Cycles => (Cycles.Icon, Ui.Green, "Bicycle shop"), _ => (Ico.Home, Ui.Text, "Home")
    };
}

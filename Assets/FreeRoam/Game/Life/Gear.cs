using System.Collections.Generic;
using UnityEngine;

// What the player wears and carries besides guns: protection by body part, clothes, a bag that hides a long gun, food, spare ammunition.
public class Gear
{
    public enum Wear { Head, Body, Legs, Feet }
    public class Armour { public string id, name; public Wear where; public float shield; public bool rifle; public int price; public string note; public float left = 1f; public Armour Copy() => (Armour)MemberwiseClone(); }   // shield: points it adds to the shield bar; rifle: stops rifle rounds; left: condition 0..1
    public readonly Dictionary<Wear, Armour> worn = new Dictionary<Wear, Armour>();
    public string bag;            // null: none; "duffel", "guitar"...: a long gun fits in, unseen
    public bool gunsHidden;       // the player has chosen to hide what he carries (key J)
    public int outfit;            // index of the clothes he wears; changing them makes witnesses' descriptions useless
    public readonly Dictionary<string, int> food = new Dictionary<string, int>();   // id -> how many
    public float hunger = 1f;     // 1 = full, 0 = starving
    public float ShieldMax { get { float s = 0f; foreach (var a in worn.Values) s += a.shield; return s; } }
}

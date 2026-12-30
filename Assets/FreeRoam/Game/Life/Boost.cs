using UnityEngine;

// What an energy drink does: for as long as it lasts the stamina does not fall (sprinting, jumping, climbing cost nothing) and comes back a little faster; afterwards comes a short slump in which the breath returns slowly.
// Several cans one after the other add up to four minutes at most, and the slump gets longer with every can.
public static class Boost
{
    public const float MOST = 240f, SLUMP = 30f;
    static float left, full = 1f, slump, last = -1f; static int cans;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { left = slump = 0f; full = 1f; last = -1f; cans = 0; }
    public static bool On => left > 0f;
    public static float Left => Mathf.Max(0f, left);                       // seconds
    public static float Share => On ? Mathf.Clamp01(left / full) : 0f;     // 1 just drunk .. 0 used up
    public static bool Slumping => !On && slump > 0f; public static float SlumpLeft => On ? 0f : Mathf.Max(0f, slump);
    // drunk: seconds without getting tired
    public static void Drink(Player p, float seconds)
    {
        if (!p || seconds <= 0f) return; cans = On || slump > 0f ? cans + 1 : 1; left = Mathf.Min(MOST, Mathf.Max(0f, left) + seconds); full = left; slump = SLUMP + (cans - 1) * 10f; p.Stamina = 1f; last = 1f;
        Hud.Toast("Unlimited stamina for " + Food.Time(left) + (cans > 2 ? ". Your heart is racing: that was the last one for now" : ""), Hud.Note.Good); if (cans > 3) p.body.Damage(Mathf.Min(8f, p.body.Health - 12f), null);
    }
    public static void Clear() { left = slump = 0f; cans = 0; last = -1f; }
    // called every frame by Gear.Tick, after everything that costs breath
    public static void Tick(Player p, float dt)
    {
        if (!On && slump <= 0f) return; if (p.body.Dead) { Clear(); return; }
        if (On)
        {
            left -= dt; if (last >= 0f && p.Stamina < last) p.Stamina = last; p.Stamina = last = Mathf.Min(1f, p.Stamina + dt * 0.06f);
            if (!On) { left = 0f; last = -1f; Hud.Toast("The energy drink wears off", Hud.Note.Bad); }
        }
        else { slump -= dt; if (slump <= 0f) cans = 0; }
    }
}

using UnityEngine;

// What the player has done this session: shown on the pause menu's Record page. Only counts, never decides anything.
public static class Stats
{
    public static int Shots, HitShots, Headshots, Kills, CopKills, CarsStolen, Evasions, MostStars, Earned, Spent, TimesWasted, TimesBusted;
    public static float OnFootM, DrivenM, TopKmh, PlaySeconds;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics()
    {
        Shots = HitShots = Headshots = Kills = CopKills = CarsStolen = Evasions = MostStars = Earned = Spent = TimesWasted = TimesBusted = 0;
        OnFootM = DrivenM = TopKmh = PlaySeconds = 0f; hasLast = false;
    }

    public static void Shot() => Shots++;
    public static void HitPerson(bool head) { HitShots++; if (head) Headshots++; }
    public static void Kill(bool cop) { Kills++; if (cop) CopKills++; }
    public static void Stars(int n) => MostStars = Mathf.Max(MostStars, n);
    public static float Accuracy => Shots > 0 ? Mathf.Clamp01(HitShots / (float)Shots) : 0f;

    static Vector3 last; static bool hasLast;
    public static void Tick(Player p, float dt)
    {
        PlaySeconds += dt;
        Vector3 at = p.car ? p.car.transform.position : p.transform.position; at.y = 0f;
        float d = hasLast ? Vector3.Distance(at, last) : 0f; last = at; hasLast = true;
        if (d > 5f) return;   // a respawn, not a journey
        if (p.car) { DrivenM += d; TopKmh = Mathf.Max(TopKmh, Mathf.Abs(p.car.Kmh)); } else OnFootM += d;
    }
}

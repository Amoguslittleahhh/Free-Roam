using UnityEngine;

// The SAR-21 (base model) hand holds as data, in gun space: metres, x right, y up, z forward (muzzle). Checked against Reference/SAR21 (photos, manual, video frames).
// Per-variant holds (P-rail, MMS, GL, LMG ...) get their own method here later; OwnHands only asks for the four poses below.
public static class SarHold
{
    // Firing (right) hand: the palm sits on the slanted pistol grip inside the trigger-guard loop, back of the hand to the right (manual, drill text), middle, ring and little fingers
    // wrapped round the grip, the index straight along the outside of the guard until it goes to the trigger (cue heard in the SAF video: "your finger is always on the trigger guard"),
    // the thumb round the rear of the grip. Wrist, direction and back of hand come from the solved hold in GripData (checked on the CAD).
    public static GripPose Firing()
    {
        // From the CAD (gun space): the grip is a thin slanted member whose centre is at z = -0.104 (right face at x = +0.016) and the guard's front bar is about 2.2 cm ahead of it (z = -0.077).
        // The palm lies on the right/back of the grip, 2.6 cm behind the member, so the knuckle line (5 cm ahead of the palm centre) is just in front of the member and the fingers go round it
        // through that gap.
        // CAD check (gun space, mm): the grip band is 38 mm front to back and leans back going down (about 27 degrees from vertical), 32 mm wide, right face at x = +16. The hand's knuckle line runs along that slant,
        // so the fingers point forward and DOWN (perpendicular to the slant), the back of the hand faces right, and the knuckles sit just ahead of the band's front face so the fingers go round it.
        // HAND-POSED against the reference photos (army firing close-ups, fw_pistol_grip_closeup, commons_grip_hand_SAR21LW), then checked with HoldScan: index straight along the guard side,
        // middle / ring / little wrapped through the guard window round the grip post with their tips on its far side, thumb round the rear. Both hard rules pass (fingertip sensors <= 1.5 mm).
        // FINAL (2026-11-05): the right grip as measured from the scan that passed every rule for this hand (index straight and parallel, thumb on the handle, no gaps, no penetration)
        Vector3 fwd = new Vector3(-0.1094f, 0.075f, 0.9912f).normalized, dorsal = new Vector3(0.9815f, -0.1494f, 0.1196f).normalized;   // GripFit 2026-11-10 (was -0.097,-0.007,0.995 / 0.991,-0.089,0.096)
        Vector3 wr = new Vector3(0.0482f, -0.0444f, -0.1371f); float[] thF = { 20.9f, 22f, -65.1f, -5.8f }, mcpF = { -7f, 87f, 90f, 86f }, pipF = { 0f, 52f, 59f, 49f }, dipF = { 0f, 50f, 22f, 39f };   // 2026-11-10 late: hand 14 mm lower so the middle finger passes under the trigger housing;   // GripFit 2026-11-10: fingers round the grip post, tips on its left face
#if UNITY_EDITOR
        try   // tuning only: GripShots/fix/firing_override.txt = wrist xyz, thumb x4
        {
            var ff = "GripShots/fix/firing_override.txt";
            if (System.IO.File.Exists(ff)) { var v = System.IO.File.ReadAllText(ff).Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries); if (v.Length >= 7) { var f = new float[v.Length]; for (int i = 0; i < v.Length; i++) f[i] = float.Parse(v[i], System.Globalization.CultureInfo.InvariantCulture); wr = new Vector3(f[0], f[1], f[2]); for (int i = 0; i < 4; i++) thF[i] = f[3 + i]; if (f.Length >= 19) for (int i = 0; i < 4; i++) { mcpF[i] = f[7 + i]; pipF[i] = f[11 + i]; dipF[i] = f[15 + i]; } } }
        }
        catch { }
#endif
        return new GripPose
        {
            wrist = wr, fwd = fwd, dorsal = dorsal,
            mcp = mcpF, pip = pipF, dip = dipF, fy = new[] { 4f, -19f, -7f, -5f },
            th = thF
        };
    }

    // Support (left) hand at rest: palm under the handguard, about 8 cm behind the front of it, forearm coming in from the left so the fingers point across to the right (+x) and
    // curl up the right-hand side of the handguard, the thumb forward along the left of it near the laser switch (C-clamp from below; photos, army clip t=74-122 s).
    public static GripPose Support()
    {
        Vector3 palm = new Vector3(0.000f, -0.040f, 0.130f), fwd = new Vector3(0.85f, 0.25f, 0.46f).normalized, dorsal = new Vector3(0f, -0.95f, -0.30f).normalized;
        return new GripPose { wrist = palm - fwd * 0.05f, fwd = fwd, dorsal = dorsal, mcp = new[] { 70f, 75f, 80f, 80f }, pip = new[] { 80f, 85f, 85f, 80f }, dip = new[] { 35f, 40f, 40f, 35f }, fy = new float[4], th = new[] { 8f, -2f, 26f } };
    }

    // Support hand on the magazine: the palm on the left face of the magazine, fingers pointing forward and down and hooking round its front edge, thumb along the left side.
    // Position is an OFFSET of the wrist from the magazine's pivot (top of the magazine), because the magazine moves (out, to the pouch, back in). Full-auto clip t=0-12 s, 48-63 s.
    public static GripPose Mag()
    {
        // Authored against the magazine (mag-local: x +-12 mm, y -154..+20 mm, z +-47 mm; pivot at the top): the hand cups the lower end, palm flat on the LEFT face, fingers pointing down and
        // wrapping under the floor plate and up the right face, thumb along the left face (the front edge is taken by the firing hand's thumb and heel).
        Vector3 fwd = new Vector3(0f, -0.954f, 0.30f).normalized, palm = new Vector3(-0.034f, -0.093f, 0f);
        float[] mcpA = { 90f, 90f, 90f, 90f }, pipA = { 85f, 85f, 85f, 85f }, dipA = { 30f, 30f, 30f, 30f }, thA = { -37f, -11f, 25f, -15f };
#if UNITY_EDITOR
        try   // tuning only: GripShots/fix/mag_override.txt = palm xyz, fwd xyz, mcp x4, pip x4, dip x4, thumb x4 (whitespace separated)
        {
            var mf = "GripShots/fix/mag_override.txt";
            if (System.IO.File.Exists(mf)) { var v = System.IO.File.ReadAllText(mf).Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries); var f = new float[v.Length]; for (int i = 0; i < v.Length; i++) f[i] = float.Parse(v[i], System.Globalization.CultureInfo.InvariantCulture);
                if (f.Length >= 22) { palm = new Vector3(f[0], f[1], f[2]); fwd = new Vector3(f[3], f[4], f[5]).normalized; for (int i = 0; i < 4; i++) { mcpA[i] = f[6 + i]; pipA[i] = f[10 + i]; dipA[i] = f[14 + i]; thA[i] = f[18 + i]; } } }
        }
        catch { }
#endif
        return new GripPose { wrist = palm - fwd * 0.05f, fwd = fwd, dorsal = new Vector3(-1f, 0f, 0f), mcp = mcpA, pip = pipA, dip = dipA, fy = new float[4], th = thA };
    }

    // Support hand on the charging handle (top, inside the optic housing): reached from the left over the top, index hooked on the handle and the thumb behind it. Offset from the handle pivot.
    // Tell Me More clip t=266-278 s ("slap, pull, observe, release"), full-auto clip t=0-12 s.
    public static GripPose Charge()
    {
        Vector3 fwd = new Vector3(0.95f, -0.05f, 0.30f).normalized, palm = new Vector3(-0.045f, 0.012f, -0.010f);
        return new GripPose { wrist = palm - fwd * 0.05f, fwd = fwd, dorsal = new Vector3(-0.10f, 0.95f, 0.20f).normalized, mcp = new[] { 35f, 75f, 78f, 80f }, pip = new[] { 55f, 90f, 92f, 90f }, dip = new[] { 30f, 40f, 42f, 40f }, fy = new float[4], th = new[] { 10f, -25f, 15f } };
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Somebody who plays in the shooting match. It sees only what lies in its field of view with nothing in between, hears shots and running feet, and needs time to notice and to bring the sights on: a real aim that swings, overshoots and settles, not a dice roll.
// One number, the skill from 0 to 1, sets all of it (reaction 0.60 to 0.17 s, first error 7 to 1.3 degrees, turning speed, how the recoil is held, strafing, cover, listening). Professionals also have a role: they hold an angle, push first, go round the side or keep the long line.
public class ArenaBot : MonoBehaviour
{
    public BotLevel level; public float Skill => level switch { BotLevel.Easy => 0.08f, BotLevel.Medium => 0.38f, BotLevel.Hard => 0.70f, BotLevel.Pro => 1f, BotLevel.Rush => 0.55f, BotLevel.Adaptive => Arena.Adapt, _ => Arena.Rating };
    enum Role { Entry, Rifler, Lurker, Anchor, Marksman } Role role; Arena.Fighter f; Human h; Arsenal arms; int wish, no;
    float s;   // the skill of this moment
    NavMeshPath way; readonly Vector3[] corners = new Vector3[32]; int cornerN, cornerI; Vector3 goal, pathTo; float pathAt, stuckT, goalT; Vector3 vel, lastAt; bool hasGoal;
    Arena.Fighter foe; float seeT, seenAt = -99f, spotAt, lookT, engagedAt; Vector3 lastSeen, foeVel, foeWas; bool sees; bool headShot;
    float yaw, pitch, errT, seed, kick, nextFire, strafeT, side = 1f, coverT = -99f, nadeT, slideT = -1f, slideNext, holdT, crouchT, earT; int burst; Vector3 cover, slideDir; bool inCover, held;

    public void Init(Arena.Fighter me, BotLevel l, int gun, int n) { f = me; h = me.h; arms = me.arms; level = l; wish = gun; no = n; way = new NavMeshPath(); seed = Random.value * 100f; role = (Role)(n % 5); }
    public int PickGun()
    {   // what suits the way it plays: indexes into Arena.Rack (pistol, MP5, SAR-21, M16, AK, shotgun, AWM, P90)
        if (wish >= 0) return wish; bool far = Arena.Map.open; int Of(params int[] a) => a[Random.Range(0, a.Length)]; if (level == BotLevel.Rush) return Of(5, 7, 1, 5); if (level == BotLevel.Pro) return role == Role.Marksman || far && role == Role.Anchor ? 6 : role == Role.Entry ? Of(7, 4, 1) : role == Role.Lurker ? Of(1, 7, 2) : Of(2, 3, 4); return far ? Of(2, 3, 4, 6, 2) : Of(1, 2, 3, 4, 5, 7, 2, 4, 6, 3);
    }
    public void Reborn() { foe = null; sees = false; hasGoal = false; cornerN = 0; vel = Vector3.zero; yaw = transform.eulerAngles.y; pitch = 0f; seenAt = coverT = -99f; inCover = false; burst = 0; kick = 0f; slideT = -1f; h.Crouch = h.Lean = 0f; nadeT = Time.time + Random.Range(4f, 14f); lastAt = transform.position; stuckT = 0f; s = Skill; lane = Random.Range(-1, 2); }
    int lane; float trod;
    // struck: he turns to where it came from
    public void Hit(Arena.Fighter by) { if (!by.Up || !Arena.Foe(f, by)) return; if (foe == null || !sees) { lastSeen = by.At + Random.insideUnitSphere * Mathf.Lerp(4f, 0.6f, s); seenAt = Time.time; if (foe == null) { foe = by; spotAt = Time.time; } } if (h.Health < 45f && s > 0.3f && level != BotLevel.Rush && Random.value < s) coverT = Time.time; }

    void Update()
    {
        using var span = Hitch.Span("bots"); float dt = Time.deltaTime, now = Time.time; if (dt <= 0f || !Arena.On || !f.Up || h.Ragdolled) { return; } s = Skill; arms.Tick(); if (!Arena.Live) { h.Aiming = false; h.LookAt = null; if (ArenaFilm.March && !Arena.Solo) { Go(transform.forward, 1.35f, dt); yaw = transform.eulerAngles.y; } else h.Velocity = vel = Vector3.zero; return; } if (h.Busy) return;
        if (now > lookT) { lookT = now + Random.Range(0.07f, 0.12f); Look(now); Listen(now); } if (foe != null && !foe.Up) { foe = null; sees = false; holdT = now + Random.Range(0.2f, 0.9f); }
        var d = arms.Cur.d; if (d.melee) { arms.Select(1); return; } if (arms.Cur.inMag == 0 && !arms.Reloading) arms.Reload(); else if (!sees && now - seenAt > 1.8f && arms.Cur.inMag < d.mag * (s > 0.3f ? 0.6f : 0.25f) && !arms.Reloading) arms.Reload();

        Vector3 move = Vector3.zero; float speed = 0f; bool fight = foe != null && (sees || now - seenAt < Mathf.Lerp(1.2f, 3f, s)); Vector3 eye = h.HeadPos;
        if (Arena.NadeNear(transform.position, out var nade) && s > 0.2f) { Vector3 away = transform.position - nade; away.y = 0f; move = away.normalized; speed = 5.6f; }
        else if (level == BotLevel.Rush) Rush(ref move, ref speed, now);
        else if (fight) Fight(ref move, ref speed, now, d); else Roam(ref move, ref speed, now);
        // the slide of those who know how: into a fight, round a corner
        if (slideT < 0f && s > 0.6f && speed > 5f && fight && foe != null && now > slideNext && vel.magnitude > 4.6f && (foe.At - transform.position).sqrMagnitude < 16f * 16f && Random.value < dt * 2.5f) { slideT = 0f; slideDir = vel.normalized; slideNext = now + Random.Range(3f, 8f); }
        if (slideT >= 0f) { slideT += dt; float k = slideT / 0.8f; move = slideDir; speed = Mathf.Lerp(7.8f, 3f, k); if (k >= 1f) slideT = -1f; }
        bool low = slideT >= 0f || crouchT > now; h.Crouch = Mathf.MoveTowards(h.Crouch, low ? 1f : 0f, dt / 0.18f); h.Lean = Mathf.MoveTowards(h.Lean, slideT >= 0f ? 1f : 0f, dt / 0.15f); if (low && slideT < 0f) speed = Mathf.Min(speed, 1.6f);
        Go(move, speed, dt); Aim(eye, dt, now, fight); Shoot(eye, dt, now, d, fight);
    }

    // ---------- eyes and ears ----------
    void Look(float now)
    {
        Vector3 eye = h.HeadPos, fw = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward; float half = Mathf.Lerp(52f, 82f, s), best = float.MaxValue; Arena.Fighter pick = null; bool was = sees; sees = false;
        foreach (var o in Arena.All)
        {
            if (!o.Up || o.Safe || !Arena.Foe(f, o)) continue; Vector3 to = o.h.Center - eye; float m = to.magnitude; if (m > 190f) continue; bool known = o == foe && now - seenAt < 1.2f; Vector3 flat = to; flat.y = 0f; float a = Vector3.Angle(fw, flat); if (!known && m > 2.2f && a > half) continue;
            if (!Arena.Sees(eye, o.h.HeadPos) && !Arena.Sees(eye, o.h.Center)) continue; float cost = m * (1f + a / 90f) * (o == foe ? 0.6f : 1f) * (Arena.Mode == ArenaMode.Flag && Carrying(o) ? 0.4f : 1f); if (cost < best) { best = cost; pick = o; }
        }
        if (pick == null) return; if (pick != foe || !was && now - seenAt > 1.2f) { bool fresh = pick != foe || now - seenAt > 2f; if (fresh) { float a = Vector3.Angle(fw, pick.At - transform.position); spotAt = now + Mathf.Lerp(0.60f, 0.17f, s) * Random.Range(0.8f, 1.25f) * (1f + a / 160f); errT = 0f; headShot = Random.value < Mathf.Lerp(0.03f, 0.62f, s * s); engagedAt = now; if (s > 0.5f && !Arena.Solo) foreach (var o in Arena.All) if (o.bot && o != f && o.team == f.team && o.Up && !o.bot.sees && now - o.bot.seenAt > 3f && (o.At - transform.position).sqrMagnitude < 45f * 45f) o.bot.Told(pick.At); } foeWas = pick.At; foeVel = Vector3.zero; }
        else { float t = Mathf.Max(0.05f, now - seeT); foeVel = Vector3.Lerp(foeVel, (pick.At - foeWas) / t, 0.6f); foeWas = pick.At; }
        seeT = now; foe = pick; sees = true; seenAt = now; lastSeen = pick.At;
    }
    public void Told(Vector3 at) { lastSeen = at + Random.insideUnitSphere * 2f; earT = Time.time; if (level != BotLevel.Easy) { goal = ArenaMap.Ground(lastSeen); hasGoal = true; goalT = Time.time + 9f; } }
    void Listen(float now)
    {
        if (sees) return; float k = Mathf.Lerp(0.35f, 1.15f, s); foreach (var n in Arena.noises) { if (n.t < now - 0.3f || n.who == null || !n.who.Up || !Arena.Foe(f, n.who)) continue; float m = (n.at - transform.position).magnitude; if (m > n.r * k) continue; if (now - earT < 1.2f) return; earT = now; lastSeen = n.at + Random.insideUnitSphere * m * Mathf.Lerp(0.3f, 0.06f, s); if (foe == null) { if (m < 18f) seenAt = Mathf.Max(seenAt, now - 1.4f); if (Random.value < 0.35f + 0.4f * s) { goal = ArenaMap.Ground(lastSeen); hasGoal = true; goalT = now + 10f; } } return; }
    }

    // ---------- where to ----------
    static bool Carrying(Arena.Fighter o) { foreach (var b in Arena.Flags) if (b != null && b.with == o) return true; return false; }
    void Roam(ref Vector3 move, ref float speed, float now)
    {
        speed = Mathf.Lerp(3.2f, 4.6f, s); inCover = false; if (arms.Reloading && s > 0.5f) speed = 3.2f;
        if (Arena.Mode == ArenaMode.Flag && Errand(now)) { bool there = (goal - transform.position).sqrMagnitude < 0.8f; speed = there ? 0f : 5.8f; if (!there) move = Along(goal); return; }   // (home with their flag while his own is away: he waits)
        if (now < holdT) { speed = 0f; return; }
        if (!hasGoal || now > goalT || (transform.position - goal).sqrMagnitude < 2.2f) { if (hasGoal && (role == Role.Anchor || role == Role.Marksman) && s > 0.55f && Random.value < 0.6f) holdT = now + Random.Range(1.5f, 5f); else if (hasGoal && Random.value < 0.3f) holdT = now + Random.Range(0.3f, 1.6f); Choose(now); }
        move = Along(goal); if (Arena.Map.Vast && now - seenAt > 5f && now - earT > 3f && !arms.Reloading && (goal - transform.position).sqrMagnitude > 15f * 15f) speed = 5.6f;   // nobody about and a long way to go: he runs
    }
    // somewhere worth going: where the others may be, the middle, a side way; those who lurk go round, those who anchor stay back
    void Choose(float now)
    {
        var P = Arena.Map.points; if (P.Count == 0) return; Vector3 best = P[Random.Range(0, P.Count)]; float bs = float.MinValue, own = f.team == 0 ? -1f : 1f; for (int i = 0; i < 7; i++)
        {
            var q = P[Random.Range(0, P.Count)]; float d = (q - transform.position).magnitude; if (d < 5f) continue; Vector3 l = q - ArenaMap.O; float along = -l.z * own / Arena.Map.hz, wide = Mathf.Abs(l.x) / Arena.Map.hx, w = Random.Range(0f, 1.2f) - d * (Arena.Map.Vast ? 0.004f : 0.012f); if (!Arena.Solo) w += level == BotLevel.Pro && role == Role.Anchor ? -Mathf.Abs(along + 0.15f) * 1.6f : role == Role.Entry ? along * 1.1f : along * 0.6f; if (role == Role.Lurker) w += wide * 0.9f; if (role == Role.Marksman || arms.Cur.d.bolt) { w -= Mathf.Abs(along) * 0.4f; if (q.y > ArenaMap.O.y + 2f) w += 1.1f; } if (now - earT < 8f) w -= (q - lastSeen).magnitude * 0.03f; if (w > bs) { bs = w; best = q; }
        }
        goal = best; hasGoal = true; goalT = now + (Arena.Map.Vast ? 30f : 14f);
    }
    // capture the flag: fetch theirs, carry it home, get ours back, or stay with ours
    bool Errand(float now)
    {
        var mine = Arena.Flags[f.team]; var theirs = Arena.Flags[1 - f.team]; if (mine == null || theirs == null) return false; if (theirs.with == f) { goal = mine.home; hasGoal = true; return true; }
        if (mine.away) { float a = (mine.At - transform.position).magnitude; int nearer = 0; foreach (var o in Arena.All) if (o != f && o.Up && o.team == f.team && (o.At - mine.At).magnitude < a) nearer++; if (nearer < 2) { goal = ArenaMap.Ground(mine.At); hasGoal = true; return true; } }
        if (theirs.with != null) { if (no % 2 == 0) { goal = ArenaMap.Ground(theirs.At + (mine.home - theirs.At).normalized * 4f); hasGoal = true; return true; } return false; }
        bool guard = no % 3 == 2; if (guard) { if (!hasGoal || now > goalT || (transform.position - goal).sqrMagnitude < 2f) { if (hasGoal && now < goalT) { holdT = now + Random.Range(2f, 6f); } goal = ArenaMap.Ground(mine.home + new Vector3(Random.Range(-9f, 9f), 0f, Random.Range(2f, 13f) * (f.team == 0 ? 1f : -1f))); hasGoal = true; goalT = now + 12f; } return now >= holdT; }
        // there by the left, the right or straight through the middle, different in every life
        Vector3 l = transform.position - ArenaMap.O; bool own = l.z * (f.team == 0 ? -1f : 1f) > 1f; if (own && lane != 0) { goal = Arena.Map.Near(ArenaMap.O + new Vector3(lane * Arena.Map.hx * 0.82f, 0f, 0f)); if ((goal - transform.position).sqrMagnitude < 2.5f * 2.5f) lane = 0; /* been there: on to the flag (where the nearest place to go round by lay on his own side he stopped at it for good) */ } if (!own || lane == 0) goal = ArenaMap.Ground(theirs.At); hasGoal = true; return true;
    }
    void Rush(ref Vector3 move, ref float speed, float now)
    {   // straight at the nearest one, always running
        if (foe == null || !sees && now - seenAt > 2f) { Arena.Fighter b = null; float bd = 1e9f; foreach (var o in Arena.All) if (o.Up && Arena.Foe(f, o)) { float q = (o.At - transform.position).sqrMagnitude; if (q < bd) { bd = q; b = o; } } if (b != null && now > goalT) { goal = ArenaMap.Ground(b.At); hasGoal = true; goalT = now + 1.2f; } } else if (foe != null) { goal = ArenaMap.Ground(lastSeen); hasGoal = true; }
        if (!hasGoal) return; float d = (goal - transform.position).magnitude; speed = 6.2f; if (sees && d < 2.2f) { speed = 2.5f; Strafe(now, ref move); return; } move = Along(goal); if (sees && d < 9f) { Strafe(now, ref move, 0.45f); }
    }
    void Strafe(float now, ref Vector3 move, float share = 1f)
    {
        if (now > strafeT) { strafeT = now + Mathf.Lerp(1.4f, 0.42f, s) * Random.Range(0.6f, 1.5f); side = Random.value < 0.75f ? -side : side; } Vector3 to = (foe != null ? foe.At : lastSeen) - transform.position; to.y = 0f; Vector3 r = Vector3.Cross(Vector3.up, to.normalized) * side; if (NavMesh.Raycast(transform.position, transform.position + r * 0.9f, out _, NavMesh.AllAreas)) { side = -side; r = -r; } move = (move * (1f - share) + r * share).normalized;
    }
    void Fight(ref Vector3 move, ref float speed, float now, GunDef d)
    {
        Vector3 at = sees ? foe.At : lastSeen; float m = (at - transform.position).magnitude, like = d.pellets > 1 ? 7f : d.handgun ? 13f : d.cal == "9mm" || d.cal == "57" ? 14f : d.bolt ? 45f : 26f; bool carry = Carrying(f); hasGoal = hasGoal && carry;
        if (carry) { goal = Arena.Flags[f.team].home; bool there = (goal - transform.position).sqrMagnitude < 0.8f; if (there) Strafe(now, ref move); else move = Along(goal); speed = there ? 2f : 5.6f; return; }
        // hurt, or with an empty gun: out of the line of fire
        bool shy = s > 0.3f && (arms.Reloading || h.Health < 38f && now - coverT < 6f); if (shy) { if (!inCover) { inCover = true; cover = Hide(at); } Vector3 c = cover - transform.position; c.y = 0f; if (c.magnitude > 0.5f) { move = Along(cover); speed = 5.2f; } else if (s > 0.6f) crouchT = now + 0.1f; return; } inCover = false;
        // whoever goes for the flag keeps going for it: past a fight when he can, through it when he must
        if (Arena.Mode == ArenaMode.Flag && no % 3 != 2 && Errand(now)) { move = Along(goal); speed = sees ? Mathf.Lerp(3.6f, 5.2f, s) : 5.8f; if (sees) Strafe(now, ref move, m < 12f ? 0.4f : 0.2f); return; }
        if (!sees)
        {   // gone from sight: wait with the sights on the corner, or go after it
            float gone = now - seenAt; bool wait = role == Role.Anchor || role == Role.Marksman || d.bolt ? gone < 2.4f : gone < Mathf.Lerp(0.9f, 0.45f, s); if (wait) { speed = 0f; if (s > 0.5f && gone > 0.3f) { Strafe(now, ref move); speed = 1.2f; } return; } goal = ArenaMap.Ground(lastSeen); hasGoal = true; goalT = now + 6f; move = Along(goal); speed = Mathf.Lerp(3f, 4.4f, s);
            if (Arena.Set.nades && f.nades > 0 && now > nadeT && s > 0.25f && m > 7f && m < 24f && gone < 3f && Random.value < Time.deltaTime * Mathf.Lerp(0.2f, 1.4f, s)) { f.nades--; nadeT = now + 12f; Vector3 from = h.HeadPos + transform.forward * 0.35f, to = lastSeen - from; float hd = new Vector2(to.x, to.z).magnitude, v = Mathf.Sqrt(Mathf.Max(20f, hd * 9.81f * Mathf.Max(0.05f, Arena.Gravity) * 0.95f)); Vector3 dir = new Vector3(to.x, 0f, to.z).normalized; Arena.Throw(f, from, dir * v * 0.74f + Vector3.up * (v * 0.62f + to.y * 0.25f)); }
            return;
        }
        if (m > like * 1.7f && !d.bolt) { goal = ArenaMap.Ground(at); move = Along(goal); speed = 3.6f; if (s > 0.45f) Strafe(now, ref move, 0.5f); return; }
        if (m < like * 0.35f && !(d.pellets > 1) && s > 0.4f) { Vector3 b = transform.position - at; b.y = 0f; move = b.normalized; Strafe(now, ref move, 0.6f); speed = 3f; return; }
        // toe to toe: the beginner stands, the good one never does, but stops for the shot with a rifle at a distance
        if (s < 0.2f) { if (Random.value < 0.004f) strafeT = 0f; if (now < strafeT - 0.8f) { Strafe(now, ref move); speed = 1.4f; } else if (now > strafeT) Strafe(now, ref move); return; } Strafe(now, ref move); speed = Mathf.Lerp(1.8f, 3.7f, s); if (d.bolt || m > 24f) { bool stop = now > nextFire - 0.25f; speed = stop ? 0f : speed; if (m > 24f && s > 0.55f && Random.value < Time.deltaTime * 0.6f) crouchT = now + Random.Range(0.6f, 1.6f); }
    }
    // the nearest spot he cannot be seen from
    Vector3 Hide(Vector3 from)
    {
        Vector3 me = transform.position, best = me, eye = from + Vector3.up * 1.6f; float bd = 1e9f; for (int i = 0; i < 14; i++) { float a = (i + Random.value) / 14f * Mathf.PI * 2f, r = Random.Range(2f, 9f); if (!NavMesh.SamplePosition(me + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), out var q, 1f, NavMesh.AllAreas) || Arena.Sees(eye, q.position + Vector3.up * 1.1f)) continue; float d = (q.position - me).magnitude + Mathf.Max(0f, 6f - (q.position - from).magnitude) * 2f; if (NavMesh.Raycast(me, q.position, out _, NavMesh.AllAreas)) d += 6f; if (d < bd) { bd = d; best = q.position; } } return best;
    }

    // ---------- walking ----------
    // the direction towards 'to' along the net of walkable ground
    Vector3 Along(Vector3 to)
    {
        float now = Time.time; if (cornerN == 0 || (to - pathTo).sqrMagnitude > 1.5f || now > pathAt)
        {
            if (cornerN == 0 || now > pathAt - 1.6f) { pathTo = to; pathAt = now + 2f + Random.value; cornerI = 1; cornerN = NavMesh.CalculatePath(transform.position, to, NavMesh.AllAreas, way) ? way.GetCornersNonAlloc(corners) : 0; }
        }
        while (cornerI < cornerN) { Vector3 d = corners[cornerI] - transform.position; d.y = 0f; if (d.sqrMagnitude > 0.12f) return d.normalized; cornerI++; } return Vector3.zero;
    }
    void Go(Vector3 dir, float speed, float dt)
    {
        dir.y = 0f; foreach (var o in Arena.All) if (o != f && o.h && !o.down) { Vector3 a = transform.position - o.At; a.y = 0f; float m = a.magnitude; if (m < 0.95f && m > 0.01f) dir += a / m * (0.95f - m) * 2f; } if (dir.sqrMagnitude > 1f) dir.Normalize();
        vel = Vector3.MoveTowards(vel, dir * speed, (slideT >= 0f ? 60f : 13f) * dt); Vector3 was = transform.position, np = was + vel * dt; if (NavMesh.SamplePosition(np, out var q, 0.9f, NavMesh.AllAreas)) { np.x = q.position.x; np.z = q.position.z; float y = Physics.Raycast(np + Vector3.up * (q.position.y - np.y + 0.6f), Vector3.down, out var g, 1.2f, 1 << 0, QueryTriggerInteraction.Ignore) ? g.point.y : q.position.y; np.y = Mathf.MoveTowards(was.y, y, 5f * dt); } else np = was; Vector3 real = (np - was) / dt; real.y = 0f; h.Velocity = Vector3.ClampMagnitude(real, 8f); h.Grounded = true; h.Intent = speed; transform.position = np; float pace = real.magnitude;
        // running feet are heard, creeping ones are not; the other side's a little louder than one's own
        if (pace > 2.7f && slideT < 0f) { trod += pace * dt; if (trod > 1.3f) { trod = 0f; Synth.Play(Sounds.stepRoad, np, (Arena.Foe(f, Arena.Me) ? 0.75f : 0.28f) * Mathf.InverseLerp(1.5f, 5.5f, pace), Random.Range(0.88f, 1.1f), 3f, 45f); } }
        // does he get anywhere?
        stuckT += dt; if (stuckT > 1.1f) { if (speed > 1.5f && (np - lastAt).sqrMagnitude < 0.25f && slideT < 0f) { cornerN = 0; hasGoal = false; goalT = 0f; side = -side; pathAt = 0f; if (NavMesh.SamplePosition(np, out var r, 2f, NavMesh.AllAreas)) transform.position = r.position; } lastAt = np; stuckT = 0f; }
    }

    // ---------- the sights ----------
    void Aim(Vector3 eye, float dt, float now, bool fight)
    {
        float wantYaw, wantPitch = 0f; bool on = fight && now > spotAt - 0.05f; if (on && foe != null)
        {
            Vector3 p = sees ? (headShot ? foe.h.HeadPos - Vector3.up * 0.04f : foe.h.Center) : lastSeen + Vector3.up * 1.35f; if (sees) { p += foeVel * Mathf.Lerp(-0.16f, 0.02f, s); float fly = (p - eye).magnitude / Mathf.Max(5f, arms.Cur.d.v0 * Arena.BulletSpeed * 0.92f) * Mathf.Lerp(0.3f, 1f, s); p += foeVel * fly + Vector3.up * (4.9f * Arena.Gravity * fly * fly); } Vector3 to = p - eye; wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; wantPitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            // the error: large at first, smaller while he stays on it, never gone; it wanders, it does not jump
            errT += dt; float e = Mathf.Lerp(Mathf.Lerp(7f, 1.3f, s), Mathf.Lerp(2.3f, 0.26f, s), 1f - Mathf.Exp(-errT / Mathf.Lerp(1.1f, 0.24f, s))) * (1f + vel.magnitude * Mathf.Lerp(0.16f, 0.04f, s) + foeVel.magnitude * Mathf.Lerp(0.14f, 0.05f, s)) * Mathf.Clamp(14f / Mathf.Max(4f, to.magnitude), 0.55f, 1.6f), t = now * Mathf.Lerp(1.1f, 2.3f, s) + seed;
            wantYaw += (Mathf.PerlinNoise(t, 3.1f) - 0.5f) * 2.6f * e; wantPitch += (Mathf.PerlinNoise(7.7f, t) - 0.5f) * 1.9f * e;
        }
        else if (now - earT < 1.6f && !sees && vel.magnitude < 1f) { Vector3 to = lastSeen - eye; wantYaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg; }
        else if (vel.sqrMagnitude > 0.3f) wantYaw = Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg; else wantYaw = yaw + Mathf.Sin(now * 0.7f + seed) * 30f * dt;
        float turn = on ? Mathf.Lerp(190f, 850f, s) : 320f, k = 1f - Mathf.Exp(-Mathf.Lerp(5.5f, 17f, s) * dt), dy = Mathf.DeltaAngle(yaw, wantYaw); yaw += Mathf.Clamp(dy * k, -turn * dt, turn * dt); pitch += Mathf.Clamp((wantPitch - pitch) * k, -turn * dt, turn * dt); kick = Mathf.MoveTowards(kick, 0f, dt * Mathf.Lerp(5f, 16f, s));
        bool raised = (fight || now - seenAt < 4f || now < holdT) && !arms.Reloading && slideT < 0f || slideT >= 0f && fight; h.Aiming = raised; h.AimPoint = eye + Quaternion.Euler(pitch - kick, yaw, 0f) * Vector3.forward * 30f; h.LookAt = h.AimPoint; transform.rotation = Quaternion.Euler(0f, raised || vel.sqrMagnitude < 0.3f ? yaw : Mathf.MoveTowardsAngle(transform.eulerAngles.y, Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg, 600f * dt), 0f);
    }
    void Shoot(Vector3 eye, float dt, float now, GunDef d, bool fight)
    {
        if (!sees || foe == null || now < spotAt || now < nextFire || arms.Reloading || !h.Gun || h.AimWeight < 0.8f || !Arena.Live) { if (!sees) burst = 0; return; }
        Vector3 to = foe.h.Center - eye; float m = to.magnitude; if (level == BotLevel.Rush && m > 14f) return; Vector3 look = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward; float off = Mathf.Min(Vector3.Angle(look, to), Vector3.Angle(look, foe.h.HeadPos - eye)), ok = Mathf.Atan(Mathf.Lerp(0.85f, 0.26f, s) / m) * Mathf.Rad2Deg + Mathf.Lerp(1.2f, 0.12f, s); if (d.pellets > 1) { if (m > 22f) return; ok += 1.2f; } if (d.bolt && (errT < Mathf.Lerp(1.3f, 0.32f, s) || vel.magnitude > 1.2f)) return; if (off > ok) return;
        Vector3 muzzle = arms.MuzzlePoint; if (Physics.Linecast(eye, muzzle, 1 << 0, QueryTriggerInteraction.Ignore)) muzzle = eye + look * 0.3f; Vector3 aim = eye + Quaternion.Euler(pitch - kick, yaw + Random.Range(-0.25f, 0.25f) * kick, 0f) * Vector3.forward * m; if (Mate(muzzle, aim, m)) { nextFire = now + 0.1f; return; }
        if (!arms.Fire(muzzle, (aim - muzzle).normalized, held, vel.magnitude * Mathf.Lerp(0.004f, 0.0012f, s) + Mathf.Lerp(0.004f, 0.0004f, s))) { held = false; return; }
        kick += d.kickDeg * Mathf.Lerp(0.62f, 0.10f, s); held = d.burst && !arms.Cur.semi; burst++; int most = d.auto ? m > 28f ? 3 : m > 14f ? 6 : 14 : d.burst ? 3 : 1; if (s < 0.25f && d.auto) most = Random.Range(3, 20);
        if (burst >= most) { burst = 0; held = false; nextFire = now + (d.auto || d.burst ? m > 14f ? Mathf.Lerp(0.6f, 0.17f, s) : 0.05f : d.bolt ? Mathf.Lerp(1.1f, 0.15f, s) : d.pellets > 1 ? Mathf.Lerp(0.4f, 0.02f, s) : Mathf.Lerp(0.42f, 0.14f, s)) * Random.Range(0.8f, 1.3f); if (Random.value < 0.3f) headShot = Random.value < Mathf.Lerp(0.03f, 0.62f, s * s); }
    }
    bool Mate(Vector3 a, Vector3 b, float m) { if (Arena.Solo) return false; Vector3 d = (b - a).normalized; foreach (var o in Arena.All) { if (o == f || !o.Up || o.team != f.team) continue; Vector3 c = o.h.Center - a; float t = Vector3.Dot(c, d); if (t > 0.3f && t < m && (c - d * t).sqrMagnitude < 0.35f * 0.35f) return true; } return false; }
}

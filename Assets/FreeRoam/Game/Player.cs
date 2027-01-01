using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// The player: third-person over-the-shoulder camera (V switches to first person with the SAR-21 viewmodel), human running speeds with stamina,
// real jump height and fall injuries, guns from an inventory, and getting into any car (taking it from its driver if needed).
public class Player : MonoBehaviour
{
    public static Player I;
    public Human body;
    [System.NonSerialized] public Arsenal arms;
    public Vehicle car;
    public CharacterController cc;
    public Camera cam;
    public WeaponAim fp;
    public bool FirstPerson;
    public Vector3 Where => car ? car.transform.position : transform.position;   // his car's place while he sits in it
    public int Money = 2500; public readonly Gear gear = new Gear();
    public float Stamina = 1f;
    public static float DbgThrottle = -1f, DbgSteer, DbgBrake; public static bool DbgFire, DbgMouse; public static bool MouseHeld => Cursor.lockState == CursorLockMode.Locked || DbgMouse;   // DbgMouse: a hidden Editor cannot hold the mouse
    public static Vector3? DbgAim;
    // test hook: x = right, y = forward input; z: 0 jog, 1 walk, 2 sprint, 3 aim (walk facing the camera)
    public static Vector3? DbgMove; bool onStep;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; DbgThrottle = -1f; DbgSteer = DbgBrake = 0f; DbgFire = DbgMouse = false; DbgAim = null; DbgMove = null; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play
    float yaw, pitch = 10f, vy, camDist = 3.2f, lastMouse, airPeak, enterT, climb, aimCam, dipCam; Vector2 view, viewV; Vector3 follow, followAt; bool followed; float runCam, clearCam = 9f;
    Vector3 moveVel;
    float raisedAt; bool wasUp, triggerHeld;
    bool aiming; public bool Aiming => ArtistOn ? fp && fp.AimAmount > 0.5f : aiming;   // the right mouse button: over the sights. (body.Aiming only says that the gun is up)
    // first person: the SAR-21 has its own hand-made view, everything else is seen with the body's own eyes (BodyView)
    public bool ArtistOn => FirstPerson && arms != null && arms.Cur != null && arms.Cur.d.model == "sar21" && GunAdds.Plain(arms.Cur);
    public bool Raised => ArtistOn || BodyView.On ? Aiming : body.Aiming;   // does it look like a threat? (seen with his own eyes a gun in the hand is always held ready; that alone threatens nobody)
    public float Yaw => yaw; public float Pitch => pitch; public bool Steady { get; private set; }
    Vehicle entering; public bool Entering => entering != null;
    float qDown = -1f;   // when Q went down: a tap takes the next gun, holding opens the wheel
    KeyControl[] digits; Keyboard digitsOf;
    static readonly RaycastHit[] hits = new RaycastHit[32];
    public bool Paused;

    public static Player Create(Transform parent, Vector3 pos)
    {
        var go = new GameObject("Player"); go.transform.SetParent(parent, false); go.transform.position = pos;
        var p = go.AddComponent<Player>(); I = p;
        p.cc = go.AddComponent<CharacterController>();
        p.body = Human.Create(go.transform, pos, Self, "PlayerBody");
        p.body.transform.localPosition = Vector3.zero;
        p.body.Health = 100f; p.body.Armor = 0f;
        p.cc.height = p.body.H; p.cc.radius = 0.28f; p.cc.center = new Vector3(0, p.body.H / 2f, 0); p.cc.stepOffset = 0.35f; p.cc.slopeLimit = 50f; p.cc.skinWidth = 0.03f;
        p.arms = new Arsenal(p.body);
        p.arms.Give(Guns.Fists, 0); if (PerfBench.Running || Application.isBatchMode) { p.arms.Give(Guns.Glock, 17 * 4); p.arms.Give(Guns.SAR21, 30 * 4); }   // a newcomer owns no gun: they are found, or bought where nobody looks (tests start armed)
        p.arms.Select(p.arms.slots.Count > 2 ? 2 : 0);
        p.cam = Camera.main;
        if (p.cam == null) { p.cam = new GameObject("Main Camera").AddComponent<Camera>(); p.cam.tag = "MainCamera"; p.cam.gameObject.AddComponent<AudioListener>(); }
        p.cam.transform.SetParent(null, true);
        p.cam.nearClipPlane = 0.05f; p.cam.farClipPlane = 1800f; p.cam.fieldOfView = GameSettings.Fov;
        // the first-person SAR-21 view (the hand-fitted viewmodel) is built once and switched on with V
        p.fp = p.cam.gameObject.AddComponent<WeaponAim>(); p.fp.Init(p.cam);
        p.SetFirstPerson(false); EyeSpace.Create(p);
        p.yaw = go.transform.eulerAngles.y;
        return p;
    }

    void OnApplicationFocus(bool f) { if (!f && Cursor.lockState == CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } }

    public float Zoom => ArtistOn && fp ? fp.Zoom : BodyView.Zoom;   // how much the sight enlarges
    public void SetFirstPerson(bool on)
    {
        if (on != FirstPerson) FrameGen.Cut();
        FirstPerson = on && car == null; bool artist = ArtistOn;
        var av = cam.GetComponent<ArtistView>();
        fp.enabled = artist; if (av) av.enabled = artist;
        // everything of the hand-made view hangs on the camera: the gun, our own arms and the chest gear (only the gun was hidden: the gloves stayed on screen)
        foreach (Transform t in cam.transform)
        {
            if (t.name == "Weapon" || t.name == "OwnArms" || t.name == "waist_gear") t.gameObject.SetActive(artist);
            else if (!artist && t.name == "scope_cam" && t.TryGetComponent<Camera>(out var sc)) sc.enabled = false;
        }
        if (artist) fp.Show(System.Array.FindIndex(WeaponData.All, w => w.id == "sar21"));
        tucked = false; body.SetVisible(!artist); BodyView.Set(this, FirstPerson && !artist);
        if (arms.model) arms.model.gameObject.SetActive(!artist);
        if (!FirstPerson) cam.fieldOfView = GameSettings.Fov;
    }

    void Update()
    {
        var kb = Keyboard.current; var mouse = Mouse.current;
        if (kb == null || mouse == null) return;
        Effects.Tick();
        if (FirstPerson && (body.Dead || body.Ragdolled)) SetFirstPerson(false);   // the fall is seen from outside
        if (Paused || Game.Over || Hud.MenuOpen || Hud.Fading) { qDown = -1f; return; }
        Stats.Tick(this, Time.deltaTime);
        if (mouse.leftButton.wasPressedThisFrame && !MouseHeld && Application.isFocused) { letGo = true; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        if (!mouse.leftButton.isPressed) letGo = false; bool locked = MouseHeld;
        Vector2 md = locked ? mouse.delta.ReadValue() * 0.08f * GameSettings.Sens * (Aiming ? GameSettings.AimSens : 1f) : Vector2.zero;
        if (Hud.WheelOpen) { Hud.WheelMove(md * (6f / (GameSettings.Sens * (Aiming ? GameSettings.AimSens : 1f)))); md = Vector2.zero; }   /* the mouse points into the weapon wheel */
        if (FirstPerson) md *= ArtistOn && fp ? fp.SensScale : BodyView.SensScale;
        if (car && car.tank) md /= Mathf.Max(1f, car.tank.Zoom);
        if (md.sqrMagnitude > 0.0001f) lastMouse = Time.time;
        if (!GameSettings.InvertY) md.y = -md.y; Hold(ref md); yaw += md.x + Rides.TakeTurn(); pitch = Mathf.Clamp(pitch + md.y, Arena.On ? -85f : -70f, Arena.On ? 85f : 80f);

        if (body.Dead) { climbT = -1f; body.Ledge = null; aimKey = false; return; }
        if (body.Center.y > -7.5f) { if (cc.enabled && cc.isGrounded && Rides.In == null && Time.time > firmT) { firmT = Time.time + 1f; firm = transform.position; } }
        else { MoveTo(firm + Vector3.up * 0.3f, yaw); return; }   // through a gap in the ground: back to where he last stood firmly
        if (body.Ragdolled) { entering = null; climbT = -1f; body.Ledge = null; cc.enabled = false; return; }
        if (Cycle.Mine) { if (kb.vKey.wasPressedThisFrame) SetFirstPerson(!FirstPerson); Cycle.Mine.Drive(this, kb); body.Gear(Time.deltaTime); return; }   // (CYCLES)
        if (Meals.Sitting) { Meals.Drive(this, kb); body.Gear(Time.deltaTime); return; }
        if (!cc.enabled && car == null && climbT < 0f)
        {   // just got up from a knock-down: the controller follows the body
            Vector3 bp = body.transform.position; transform.position = bp; body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; cc.enabled = true;
        }
        if (car == null && Jobs.Now != null && Jobs.Now.Holds) { moveVel = Vector3.zero; vy = -1f; body.Velocity = Vector3.zero; body.Grounded = true; body.Aiming = aiming = false; arms.Tick(); body.Gear(Time.deltaTime); return; }   // (WORK: hands and feet belong to the job, it reads the keys itself)
        if (kb.vKey.wasPressedThisFrame && car == null && !Arena.On) SetFirstPerson(!FirstPerson);
        if (!Arena.On && kb.eKey.wasPressedThisFrame && !Entering && Interact.Look(this) is Interact.Spot use) { use.use(this); return; }   // a door, a counter, a person; otherwise E is for cars like F
        if (!Arena.On && (kb.fKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) { if (car != null) { ExitCar(); return; } else TryEnter(); }   // after leaving a car (perhaps tumbling out at speed) nothing else moves the body this frame
        if (!entering) entering = null; else if (entering.Wrecked || (entering.DoorPoint - transform.position).sqrMagnitude > 9f) entering = null;   // gone, burnt out, or no longer at this door
        if (entering != null) { if (Time.time >= enterT) EnterCar(entering); return; }
        if (car != null) { Drive(kb); return; }
        OnFoot(kb, mouse);
    }

    void OnFoot(Keyboard kb, Mouse mouse)
    {
        float dt = Time.deltaTime; bool locked = MouseHeld && !letGo;   /* the click that takes the mouse back is no shot */
        if (climbT >= 0f) { Climbing(dt); return; }
        if (Creative.Air(this, kb, dt)) { moveVel = Vector3.zero; vy = 0f; PickGun(kb, mouse); arms.Tick(); body.Gear(dt); return; }   // (WORK: flying in creative mode)
        if (body.Busy) { moveVel = Vector3.zero; body.Velocity = Vector3.zero; body.Intent = 0f; return; }   // getting up off the ground
        Vector2 inp = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
        int dm = DbgMove.HasValue ? Mathf.RoundToInt(DbgMove.Value.z) : -1;
        if (dm >= 0) inp = new Vector2(DbgMove.Value.x, DbgMove.Value.y);
        if (inp.sqrMagnitude > 1f) inp.Normalize();
        // the right button: held, or pressed once for up and once more for down if the settings say so
        if (!GameSettings.AimToggle) aimKey = mouse.rightButton.isPressed; else if (mouse.rightButton.wasPressedThisFrame) aimKey = !aimKey; if (GameSettings.AimToggle && (kb.leftShiftKey.wasPressedThisFrame || arms.Reloading)) aimKey = false;
        bool sights = Sights = (aimKey && !Hud.WheelOpen || dm == 3 || DbgSights) && !arms.Cur.d.melee; aiming = sights && !ArtistOn;
        if (mouse.leftButton.wasPressedThisFrame && !Hud.WheelOpen && locked) pullAt = Time.time; bool pull = mouse.leftButton.isPressed && locked && !Hud.WheelOpen && !arms.Cur.d.melee;
        // sprinting: hold Shift, or tap it once if the settings say so (it then lasts until he stops); in any direction when the body turns the way it goes. Out of breath he has to get a quarter of it back first
        if (GameSettings.SprintToggle) { if (kb.leftShiftKey.wasPressedThisFrame) sprintOn = !sprintOn; if (inp.sqrMagnitude < 0.1f || sights) sprintOn = false; } else sprintOn = kb.leftShiftKey.isPressed;
        if (Stamina <= 0.01f) winded = true; else if (Stamina > 0.25f) winded = false;
        bool sprint = (sprintOn || dm == 2) && (FirstPerson ? inp.y > 0.3f : inp.sqrMagnitude > 0.1f) && !sights && !winded && body.IceT < 0f && !(Arena.On && (pull || Time.time - pullAt < 0.25f || Arena.Sliding || body.Crouch > 0.5f));   // (in a match a shot ends the sprint: nobody has to let go of Shift first)
        Steady = BodyView.Ads > 0.8f && kb.leftShiftKey.isPressed && !winded;   // holding the breath
        bool walk = kb.leftCtrlKey.isPressed && !Arena.On || dm == 1 || sights;
        // speeds: walk 1.6 m/s, jog 3.8 m/s, sprint 6.5 m/s (a fit adult). A sprint lasts about 18 s; the breath comes back within 7 s standing, 10 s walking and 20 s jogging, starting a moment after he slows down
        float target = walk ? 1.6f : sprint ? 6.5f * gear.SprintSpeed : 3.8f; if (inp.y < -0.3f && !walk && (aiming || FirstPerson)) target = 2.8f;   // nobody runs backwards at full speed
        if (Arena.On) target = Arena.Pace(arms.Cur.d, sights, sprint, inp);
        target *= Mathf.Lerp(1f, body.Climb > 0f || walk ? 0.64f : 0.78f, Mathf.InverseLerp(0.15f, 0.55f, Mathf.Abs(body.Climb)));   // stairs and steep slopes cost speed
        if (sprint || Steady) spentAt = Time.time; float pace = body.Velocity.magnitude; Stamina = Mathf.Clamp01(Stamina + dt * (Arena.On ? 1f : sprint ? -1f / 18f : Steady ? -1f / 14f : Time.time - spentAt < 0.6f ? 0f : pace > 2.2f ? 1f / 20f : pace > 0.4f ? 1f / 10f : 1f / 7f));
        Quaternion camYaw = Quaternion.Euler(0, yaw, 0);
        Vector3 want = camYaw * new Vector3(inp.x, 0, inp.y) * target;
        Vector3 wasVel = moveVel; if (!Arena.On || !Arena.Legs(this, kb, sprint, ref want, ref moveVel, dt)) moveVel = Steer(moveVel, want, dt);   // (crouching and sliding in a shooting match)
        body.Intent = want.magnitude;
        if (cc.isGrounded)
        {
            if (vy < -Arena.Hard) { float dmg = (-vy - Arena.Hard) * (-vy - Arena.Hard) * 3.5f; body.Damage(dmg, null); if (body.Dead) { body.Ragdoll(Vector3.down * 50f, body.Center); return; } }   // a 2.5 m drop starts to hurt, ~10 m is usually fatal
            vy = -1f;
            // jump: a fit adult lifts the body's centre 0.5 to 0.6 m from standing: v = sqrt(2 g h) = 3.3 m/s; a run-up adds to it. Pressed just before landing it still counts. In front of a wall, a fence or a car he pulls himself up instead.
            if (kb.spaceKey.wasPressedThisFrame) jumpAsked = Time.time;
            if (Time.time - jumpAsked < 0.12f && Time.time - jumpedAt > 0.35f) { jumpAsked = -9f; jumpedAt = Time.time; if (Climb(want)) return; vy = Arena.Leap(3.3f + Mathf.Min(moveVel.magnitude, 6.5f) * 0.08f); Stamina = Mathf.Max(0f, Stamina - 0.04f); body.Jump(); }
        }
        else if (kb.spaceKey.wasPressedThisFrame) { jumpAsked = Time.time; if (Climb(want)) return; }
        float wasVy = vy; vy -= 9.81f * Arena.Gravity * dt;
        float step = Interiors.Inside != null ? 0.22f : 0.35f; if (cc.stepOffset != step) cc.stepOffset = step;   // indoors he walks up stairs, not onto chairs and tables
        if (!cc.enabled) return; bool stood = cc.isGrounded || onStep; RaycastHit below = default;
        cc.Move(((wasVel + moveVel) * 0.5f + Vector3.up * ((wasVy + vy) * 0.5f)) * dt);   // the mean of the old and new speed: the same path at 20 and at 120 frames a second
        Vector3 went = cc.velocity; onStep = stood && vy <= 0f && !cc.isGrounded && Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, out below, 0.5f, ~((1 << Human.LAYER) | (1 << Human.RAGDOLL) | (1 << 2)), QueryTriggerInteraction.Ignore);
        if (onStep) { cc.Move(Vector3.down * Mathf.Min(below.distance - 0.1f + cc.skinWidth, 3f * dt)); vy = -1f; }   // down a stair or a kerb one walks: only a real drop is a fall
        Turn(camYaw, sprint, dt);
        body.Velocity = went; body.Grounded = cc.isGrounded || Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 0.32f, ~((1 << Human.LAYER) | (1 << Human.RAGDOLL) | (1 << 2)), QueryTriggerInteraction.Ignore) && vy < 0.5f;   // walking off a kerb is not a fall
        if (moveVel.sqrMagnitude > 0.5f && body.Velocity.sqrMagnitude < 0.04f) moveVel = Vector3.MoveTowards(moveVel, Vector3.zero, 20f * dt);   // against a wall: nothing is saved up to shoot off with
        body.LookAt = body.Aiming ? null : cam.transform.position + cam.transform.forward * 30f;

        // weapons
        PickGun(kb, mouse);
        if (kb.jKey.wasPressedThisFrame && !Arena.On) HideGuns(); if (kb.lKey.wasPressedThisFrame) GunLaser.Press(this); if (arms.Cur.under == GunAdds.LAUNCHER && kb.bKey.wasPressedThisFrame) arms.Tube(); if (arms.Cur.under == GunAdds.BAYONET && kb.tKey.wasPressedThisFrame && body.Stab()) Synth.At(Synth.Noise("thrust", 0.22f, 0.5f, 1400f), body.Center, 0.5f);
        if (!ArtistOn && kb.xKey.wasPressedThisFrame) arms.NextMode(); if (!ArtistOn && !Arena.On && kb.cKey.wasPressedThisFrame) arms.Ice();
        if (ArtistOn) { arms.Tick(); body.Aiming = Aiming; if (body.Aiming) body.AimPoint = AimPoint(); }   // the first-person view fires and reloads by itself; the world still sees a raised gun
        else
        {
            if (kb.rKey.wasPressedThisFrame) arms.Reload();
            arms.Tick();
            body.Aiming = aiming;
            Vector3 aimPt = AimPoint();
            body.AimPoint = aimPt;
            if (!mouse.leftButton.isPressed) triggerHeld = false;
            if (DbgAim.HasValue) { aimPt = DbgAim.Value; body.AimPoint = aimPt; aiming = true; body.Aiming = true; Vector3 fl = aimPt - transform.position; fl.y = 0; if (fl.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(fl); }
            // bringing the gun up from the carry takes ~0.2 s (handgun) to ~0.3 s (rifle); it can't fire before it's on target
            bool wantUp = aiming || (mouse.leftButton.isPressed && !arms.Cur.d.melee && !sprint) || DbgFire;
            if (wantUp && !wasUp) raisedAt = Time.time + (arms.Cur.d.handgun ? 0.17f : 0.23f);
            if (wantUp && mouse.leftButton.isPressed) holdUp = Time.time + 0.7f; if (Time.time < holdUp && !sprint && !arms.Cur.d.melee) wantUp = true;   /* after a shot from the hip the gun stays up a moment */
            if (BodyView.On && !sprint && !arms.Cur.d.melee) wantUp = true;   // seen with his own eyes the gun is carried ready in front of him; it goes down for a sprint
            body.EyesRun = sprint && !Arena.Sliding; wasUp = wantUp; if (wantUp) body.Aiming = true; if (BodyView.On) body.AimPoint = transform.position + Vector3.up * body.H * 0.93f + Quaternion.Euler(pitch - rec.x, yaw + rec.y, 0f) * Vector3.forward * 250f;   // the barrel follows the view of this very frame
            // a click counts for a moment: pressed a little too early, between two shots or while the gun is still coming up, it is not lost; and a burst once begun is finished
            bool burst = Arena.On && arms.Bursting, fresh = Time.time - pullAt < (Arena.On ? 0.16f : 0f), trig = ((mouse.leftButton.isPressed || fresh) && !Hud.WheelOpen && locked && !sprint) || DbgFire || burst;
            if (trig && (arms.Cur.d.melee || Time.time >= raisedAt && (body.AimWeight > 0.85f || DbgFire)) && (aiming || arms.Cur.d.melee || mouse.leftButton.isPressed || fresh || burst || DbgFire))
            {
                if (!aiming && !arms.Cur.d.melee) { body.Aiming = true; }   // hip fire: the gun comes up as it fires
                Vector3 muzzle = Muzzle();
                Vector3 dir = (aimPt - muzzle).normalized;
                // the shooter's own wobble: aimed fire ~4 mrad from over the shoulder, hip fire ~30 mrad, worse on the move. Over the sights the sway is seen and does it all
                float extra = Spread(arms.Cur.d);
                bool held = (triggerHeld && !fresh || burst) && !DbgFire; Vector3? from = null;
                if (BodyView.On && !DbgAim.HasValue && !arms.Cur.d.melee) { Vector3 fw = cam.transform.forward; from = cam.transform.position + fw * ArtistView.StartAhead(cam.transform.position, fw, body); dir = Quaternion.AngleAxis(arms.Cur.tube ? -GunAdds.Elevation(arms.Cur.range) : -BulletSim.ZeroAngle(arms.Cur.d) * Mathf.Rad2Deg, cam.transform.right) * fw; }   // seen with his own eyes a round goes where the crosshair is, past whatever the muzzle happens to touch
                bool tube = arms.Cur.tube; if (arms.Fire(muzzle, dir, held, extra, from)) { if (tube) { recTo += new Vector2(2.4f, 0.1f) * GunAdds.Kick(arms.Cur); shotAt = Time.time; restAt = Time.time + 0.25f; viewV.x += 7f; } else Punched(arms.Cur.d); pullAt = -9f; }
                triggerHeld = true;
                DbgFire = false;
            }
        }
        if (FirstPerson) transform.rotation = Quaternion.Euler(0f, yaw, 0f);   // before the body is posed: turned later, the arms swam behind the view
        body.Gear(dt);   // last: the pose of this very frame already shows the key that was pressed
    }

    // a shot is felt in the view: a jolt that swings back, and a climb that does not
    public void Punched(GunDef d)
    {
        float k = d.kickDeg; if (!Arena.On) { viewV += new Vector2(k * (d.handgun ? 15f : 21f), Random.Range(-1f, 1f) * Mathf.Sqrt(k) * 9f); climb += k * (d.auto || d.burst ? 0.30f : 0.22f); return; }
        // in a match the climb is the same every time, so that it can be learnt: first straight up, then from side to side. Let go of the trigger and the view comes back to where it was
        int n = spray++; var (up, wide) = d.model switch { "glock17" => (0.62f, 0.10f), "mp5" => (0.26f, 0.16f), "sar21" => (0.32f, 0.13f), "m16a4" => (0.34f, 0.12f), "ak47" => (0.44f, 0.24f), "r870" => (2.1f, 0.15f), "awm" => (2.0f, 0.1f), "p90" => (0.21f, 0.17f), _ => (0.4f, 0.15f) };
        float calm = (body.Crouch > 0.5f ? 0.78f : 1f) * GunAdds.Kick(arms.Cur); recTo += new Vector2(up * (n < 7 ? 1f : 0.30f), n < 3 ? 0f : wide * Mathf.Sin((n - 3) * 0.62f) * 1.6f) * calm; shotAt = Time.time; restAt = Time.time + 60f / Mathf.Max(60f, d.rpm) + 0.05f; viewV.x += Mathf.Sqrt(k) * 3.5f;
    }
    // how wide the rounds scatter (radians, without the gun's own): the crosshair shows this very number
    public float Spread(GunDef d)
    {
        if (d == null || d.melee) return 0f; float go = body.Velocity.magnitude, a = ArtistOn && fp ? fp.AimAmount : BodyView.Ads; if (!Arena.On) return (a > 0.85f ? 0f : aiming ? 0.004f : BodyView.On ? 0.016f : 0.03f) + go * (a > 0.85f ? 0.002f : 0.006f);
        bool small = d.handgun || d.cal == "9mm" || d.cal == "57"; float hip = d.pellets > 1 ? 0.004f : d.bolt ? 0.055f : small ? 0.010f : 0.015f, air = body.Grounded ? 0f : 0.035f; if (d.pellets > 1) { go *= 0.3f; air *= 0.3f; }
        return Mathf.Lerp(hip + go * (small ? 0.0025f : 0.004f) + air, Mathf.Max(0f, go - 1f) * (d.bolt ? 0.004f : 0.0012f) + air * 0.6f, a) * (body.Crouch > 0.5f && !Arena.Sliding ? 0.72f : 1f) + (d.auto || d.burst ? Mathf.Min(spray, 10) * 0.0005f : 0f);
    }
    bool letGo; public Vector2 Jolt => view + (recTo - rec) * 0.6f; public bool Sights { get; private set; } bool aimKey; float pullAt = -9f, shotAt = -9f, restAt; int spray; Vector2 rec, recTo; int sprung = -1;
    // whoever pulls the mouse down against the climb takes it away for good: it is not given back a second time when the gun comes to rest
    void Hold(ref Vector2 md) { if (recTo.x > 0f && md.y > 0f) { float t = Mathf.Min(recTo.x, md.y); recTo.x -= t; rec.x -= t; md.y -= t; } if (recTo.y * md.x < 0f) { float t = Mathf.Min(Mathf.Abs(recTo.y), Mathf.Abs(md.x)) * Mathf.Sign(md.x); recTo.y += t; rec.y += t; md.x -= t; } }
    // the view's own recoil springs, once a frame: up fast, back slowly; part of the climb stays and is the shooter's to hold down
    void Springs(float dt)
    {
        if (sprung == Time.frameCount) return; sprung = Time.frameCount; for (int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.008f)), i = 0; i < n; i++) { float h = dt / n; viewV += (-260f * view - 24f * viewV) * h; view += viewV * h; }
        if (climb > 0.001f) { float c = climb * (1f - Mathf.Exp(-22f * dt)); climb -= c; pitch = Mathf.Clamp(pitch - c, -70f, 80f); }
        if (Time.time > restAt) { recTo *= Mathf.Exp(-7f * dt); recTo = Vector2.MoveTowards(recTo, Vector2.zero, dt); } if (Time.time - shotAt > 0.35f) spray = 0; rec = Vector2.Lerp(rec, recTo, 1f - Mathf.Exp(-38f * dt));
    }
    // where his eyes are and where they look: 0.935 of the height above the feet, kerbs and stairs smoothed out, as far forward as the body leans. Worked out once a frame, for the gun (which is posed first) and for the camera alike
    int eyesAt = -1; Vector3 eyesP; Quaternion eyesQ = Quaternion.identity; float lean;
    public void Eyes(out Vector3 at, out Quaternion look)
    {
        float dt = Time.deltaTime; if (eyesAt != Time.frameCount && dt > 0f)
        {
            Springs(dt); Vector3 q = transform.position; Quaternion flat = Quaternion.Euler(0f, yaw, 0f); bool own = BodyView.On; if (eyesAt != Time.frameCount - 1 || Mathf.Abs(q.y - eyeFrom) > 1.2f) { eyeY = eyeFrom = q.y; lean = own ? 0.1f : 0f; } eyesAt = Time.frameCount;
            eyeY = Trail(eyeY, eyeFrom, q.y, cc.isGrounded ? 11f : 60f, dt); eyeFrom = q.y; dipCam = Mathf.Lerp(dipCam, body.LandDip, 1f - Mathf.Exp(-20f * dt)); lean = Mathf.Lerp(lean, own ? Mathf.Clamp((Quaternion.Inverse(flat) * (body.head.position - q)).z, 0f, 0.24f) : 0f, 1f - Mathf.Exp(-3f * dt));
            Vector3 mid = new Vector3(q.x, eyeY + body.H * 0.935f - dipCam * 0.16f - body.Crouch * 0.52f, q.z), fw = flat * Vector3.forward; float ahead = 0.09f + lean; if (Physics.SphereCast(mid, 0.10f, fw, out var wall, ahead, 1 << 0, QueryTriggerInteraction.Ignore)) ahead = Mathf.Max(0f, wall.distance);
            eyesP = mid + fw * ahead; eyesQ = Quaternion.Euler(pitch - view.x - rec.x, yaw + view.y + rec.y, 0f); if (own) eyesQ *= BodyView.Sway(this);
        }
        at = eyesP; look = eyesQ;
    }
    // puts away what is in the hand and hides what the shirt or the bag can hide (J); pressed again everything hangs openly
    void HideGuns()
    {
        bool any = false; foreach (var x in arms.slots) any |= !x.d.melee; if (!any) return; gear.gunsHidden = !gear.gunsHidden; if (!gear.gunsHidden) { Hud.Toast("Your guns are in plain sight"); return; }
        if (!arms.Cur.d.melee) Equip(0); GunDef open = null; foreach (var x in arms.slots) if (!gear.CanHide(x.d)) open = x.d; Hud.Toast(open == null ? "Your guns are hidden" : "The " + open.name + " still shows: it needs a bag it fits in", open == null ? Hud.Note.Good : Hud.Note.Bad);
    }
    bool sprintOn, winded; float spentAt; public static bool DbgSights;
    // ---------- pulling himself up ----------
    // A wall, a fence, a planter, the bonnet of a parked car: whatever has an edge between knee height and a hand's reach (2.2 m) and room to stand on top.
    float climbT = -1f, climbLen; Vector3 climbFrom, climbEdge, climbTo; const int WORLD = ~((1 << Human.LAYER) | (1 << Human.RAGDOLL) | (1 << 2));
    bool Climb(Vector3 want)
    {
        if (climbT >= 0f) return true; if (Arena.On && want.sqrMagnitude < 0.1f) return false;   // (in a match a jump on the spot is a jump)
        Vector3 dir = want; dir.y = 0f; if (dir.sqrMagnitude < 0.1f) dir = FirstPerson ? Quaternion.Euler(0f, yaw, 0f) * Vector3.forward : transform.forward; dir.Normalize(); Vector3 at = transform.position; float reach = 0.55f + cc.radius + moveVel.magnitude * 0.12f; RaycastHit wall = default; bool any = false;
        foreach (float h in new[] { 0.45f, 0.95f, 1.45f }) if (Physics.Raycast(at + Vector3.up * h, dir, out var q, reach, WORLD, QueryTriggerInteraction.Ignore) && q.collider != cc && Mathf.Abs(q.normal.y) < 0.5f && (!any || q.distance < wall.distance)) { wall = q; any = true; }
        if (!any || Vector3.Dot(wall.normal, -dir) < 0.35f || wall.rigidbody && wall.rigidbody.linearVelocity.sqrMagnitude > 1f) return false; Vector3 into = -wall.normal; into.y = 0f; into.Normalize();
        float top = at.y + 2.25f; Vector3 over = new Vector3(wall.point.x, 0f, wall.point.z) + into * 0.12f; over.y = top + 0.3f; if (Physics.CheckSphere(at + Vector3.up * 2.0f, 0.18f, WORLD, QueryTriggerInteraction.Ignore) || !Physics.Raycast(over, Vector3.down, out var edge, 2.55f, WORLD, QueryTriggerInteraction.Ignore)) return false;
        float up = edge.point.y - at.y; if (up < 0.42f || up > 2.25f || edge.normal.y < 0.75f || !cc.isGrounded && up > 1.5f) return false;
        // where he comes to stand: on top, or, over something thin like a fence, on the other side
        Vector3 to = edge.point + into * 0.32f; if (Physics.Raycast(to + Vector3.up * 0.4f, Vector3.down, out var land, 0.8f, WORLD, QueryTriggerInteraction.Ignore)) to = land.point; else { to = edge.point + into * 0.62f; }   // (he drops down behind it)
        if (Physics.CheckCapsule(to + Vector3.up * (cc.radius + 0.08f), to + Vector3.up * (body.H - cc.radius), cc.radius * 0.8f, WORLD, QueryTriggerInteraction.Ignore)) return false;
        climbFrom = at; climbEdge = edge.point; climbTo = to + Vector3.up * 0.03f; climbLen = Mathf.Lerp(0.34f, 0.95f, Mathf.InverseLerp(0.4f, 2.2f, up)) * (moveVel.magnitude > 4f ? 0.8f : 1f); climbT = 0f; cc.enabled = false; vy = 0f; Stamina = Mathf.Max(0f, Stamina - 0.03f - 0.03f * up);
        transform.rotation = Quaternion.LookRotation(into); if (FirstPerson) yaw = transform.eulerAngles.y; body.Jump(); body.Ledge = climbEdge; body.LedgeDir = into; body.Aiming = false; Synth.At(Synth.Step(), at, 0.5f, 0.8f); return true;
    }
    void Climbing(float dt)
    {
        climbT = Mathf.Min(1f, climbT + dt / climbLen); float t = climbT, u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.72f)), f = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, t)); Vector3 was = transform.position, p = Vector3.Lerp(climbFrom, new Vector3(climbTo.x, climbFrom.y, climbTo.z), f); float high = Mathf.Max(climbTo.y, climbEdge.y + 0.02f); p.y = Mathf.Lerp(climbFrom.y, high, u);
        transform.position = p; body.Velocity = (p - was) / Mathf.Max(dt, 1e-4f); body.Grounded = false; body.Intent = 0f; if (t > 0.70f) body.Ledge = null; arms.Tick(); body.Gear(dt); if (t < 1f) return;
        climbT = -1f; body.Ledge = null; cc.enabled = true; moveVel = transform.forward * 1.6f; vy = -0.5f; body.Velocity = moveVel; body.Grounded = true; Synth.At(Synth.Step(), p, 0.5f);
    }
    bool tucked; Vector3 firm = new Vector3(30f, 0.3f, 30f); float firmT;
    float holdUp = -9f, jumpAsked = -9f, jumpedAt = -9f, turnTo; bool turning;
    // Running on two legs: quick off the mark, slower to gather the last metres per second, and the direction swings round (the faster, the wider) instead of the body sliding sideways; a turn on the heel brakes first.
    Vector3 Steer(Vector3 v, Vector3 want, float dt)
    {
        if (!cc.isGrounded) return Vector3.MoveTowards(v, want, 1.2f * dt);
        float a = v.magnitude, b = want.magnitude; if (b < 0.05f) return Vector3.MoveTowards(v, Vector3.zero, (a > 4.5f ? 8.5f : a > 2f ? 11f : 8f) * dt);
        if (a < 0.4f || aiming || FirstPerson) return Vector3.MoveTowards(v, want, (a < 2.5f ? 9f : 8f) * dt);
        float ang = Vector3.Angle(v, want); if (ang > 125f) return Vector3.MoveTowards(v, want, 13f * dt);
        Vector3 dir = Vector3.RotateTowards(v / a, want / b, Mathf.Lerp(8f, 3.8f, Mathf.InverseLerp(1.5f, 6.5f, a)) * dt, 0f); float hold = Mathf.Lerp(1f, 0.72f, Mathf.InverseLerp(20f, 110f, ang));   // a tight turn costs speed
        return dir * Mathf.MoveTowards(a, b * hold, (a > b * hold ? 8f : a < 2.8f ? 10f : 5f) * dt);
    }
    // The body faces where it goes; with the gun up it faces the camera. Standing still it only follows with the shoulders until that gets uncomfortable, then it turns and the feet step round under it (Human.Feet).
    float turnV;
    void Turn(Quaternion camYaw, bool sprint, float dt)
    {
        bool front = aiming || body.Aiming || FirstPerson; body.Square = front; float now = transform.eulerAngles.y; Vector3 flat = moveVel; flat.y = 0f;
        if (front && !FirstPerson && flat.magnitude < 0.3f)
        {
            float off = Mathf.DeltaAngle(now, yaw); if (!turning && Mathf.Abs(off) > 42f) turning = true; if (turning && Mathf.Abs(off) < 3f && Mathf.Abs(turnV) < 40f) turning = false;
            now = Mathf.SmoothDampAngle(now, turning ? yaw : now, ref turnV, 0.16f, 300f, dt); transform.rotation = Quaternion.Euler(0f, now, 0f); return;
        }
        turning = false; if (!front && flat.magnitude < 0.25f) { turnV = 0f; return; }
        float to = front ? yaw : Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg; transform.rotation = Quaternion.Euler(0f, Mathf.SmoothDampAngle(now, to, ref turnV, front ? 0.05f : 0.085f, front ? 900f : 560f, dt), 0f);   // swings into the new direction and out of the turn
    }

    // Q: tap for the next gun, hold for the wheel. The number keys and the scroll wheel choose directly.
    void PickGun(Keyboard kb, Mouse mouse)
    {
        if (Arena.On) { float turn = mouse.scroll.ReadValue().y; if (Mathf.Abs(turn) > 0.1f) { if (arms.Cur != null && arms.Cur.tube) arms.TubeRange(turn > 0f ? 1 : -1); else BodyView.Turn(turn); } return; }   // in a shooting match he stays with the gun he chose (the wheel only works a scope)
        if (digitsOf != kb) { digitsOf = kb; digits = new KeyControl[] { kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key, kb.digit6Key, kb.digit7Key, kb.digit8Key, kb.digit9Key }; }
        if (kb.qKey.wasPressedThisFrame) qDown = Time.unscaledTime;
        if (qDown >= 0f && !Hud.WheelOpen && kb.qKey.isPressed && Time.unscaledTime - qDown > 0.18f) Hud.OpenWheel();
        if (qDown >= 0f && !kb.qKey.isPressed) { qDown = -1f; if (Hud.WheelOpen) Hud.CloseWheel(true); else Equip(arms.cur + 1); }
        if (Hud.WheelOpen) return;
        if (!Hud.Talking) for (int i = 0; i < digits.Length && i < arms.slots.Count; i++) if (digits[i].wasPressedThisFrame) Equip(i);
        float roll = mouse.scroll.ReadValue().y; if (Mathf.Abs(roll) > 0.1f && BodyView.Turn(roll)) roll = 0f; if (roll > 0.1f) Equip(arms.cur + 1); else if (roll < -0.1f) Equip(arms.cur - 1);
    }
    public void Equip(int i)
    {
        int n = arms.slots.Count; if (n == 0 || (i % n + n) % n == arms.cur && arms.model) return;
        arms.Select(i); wasUp = false; if (FirstPerson) SetFirstPerson(true); else if (car != null && arms.model) arms.model.gameObject.SetActive(false);
    }

    public Vector3 Muzzle()
    {
        if (arms.model == null) return body.Center + transform.forward * 0.4f;
        return arms.MuzzlePoint;
    }

    Vector3 AimPoint()
    {
        var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        int n = Physics.RaycastNonAlloc(ray, hits, 1500f, ~0, QueryTriggerInteraction.Ignore);
        float best = 1500f; Vector3 pt = ray.origin + ray.direction * 1500f;
        for (int i = 0; i < n; i++)
        {
            var h = hits[i]; if (h.distance >= best || h.distance < 0.5f) continue;
            var hm = Human.Of(h.collider); if (hm == body) continue;
            if (h.collider.GetComponentInParent<Player>() == this) continue;
            best = h.distance; pt = h.point;
        }
        return pt;
    }

    // ---------- cars ----------
    void TryEnter()
    {
        if (Rides.In) return;   // a passenger does not climb to the wheel, nor through the wall into the next car
        Vehicle best = null; float bd = 3.5f;
        foreach (var v in Vehicle.All)
        {
            if (v == null || v.Wrecked || v.tank && v.driver) continue;   // (nobody drags the crew out of a tank)
            float d = Vector3.Distance(transform.position, v.DoorPoint); if (d < bd) { bd = d; best = v; }
            d = Vector3.Distance(transform.position, v.transform.position); if (d < bd - 0.5f) { bd = d + 0.5f; best = v; }
        }
        if (Cycles.TryRide(this, best ? bd : 9f)) return;   // (CYCLES)
        if (best == null) return;
        if (best.Velocity.magnitude > 4f) return;   // (a bus on its route is moved without its physics body, whose own speed is zero)
        if (best.driver != null)
        {   // pull the driver out; they run, and it is a crime (carjacking)
            var d = best.driver; best.driver = null;
            var drv = d.GetComponent<Driver>(); if (drv) Destroy(drv);
            d.transform.SetParent(Peds.Root, true); d.Seated = false;
            Vector3 outward = best.transform.right * Mathf.Sign(best.transform.InverseTransformPoint(best.DoorPoint).x);   // away from the driver's door
            d.transform.position = best.DoorPoint + outward * 0.8f; d.transform.rotation = Quaternion.LookRotation(outward);
            Peds.Adopt(d, true, transform.position);
            Crime.Report(Crime.Kind.Carjack, transform.position, body); Stats.CarsStolen++;
            best.throttle = 0f; best.brake = 1f;
            var ai = best.GetComponent<Driver>(); if (ai) Destroy(ai);
        }
        entering = best; enterT = Time.time + 0.9f;   // opening the door and getting in takes about a second
        transform.position = best.DoorPoint; transform.rotation = Quaternion.LookRotation(best.transform.position - best.DoorPoint);
        if (FirstPerson) SetFirstPerson(false);
    }

    public void EnterCar(Vehicle v)
    {
        entering = null; car = v; cc.enabled = false;
        var ai = v.GetComponent<Driver>(); if (ai) Destroy(ai);
        v.PlayerDriving = true; v.driver = null; v.Park(false);
        transform.SetParent(v.transform, true);
        transform.position = v.Seat(); transform.rotation = v.transform.rotation;
        body.Seated = true; body.Aiming = false; body.Velocity = Vector3.zero;
        if (arms.model) arms.model.gameObject.SetActive(false);
        if (v.type == Vehicle.Type.Police) Crime.Report(Crime.Kind.Carjack, transform.position, body);
        Hud.Hint("drive", "W+S", "Accelerate, brake", "A+D", "Steer", "Space", "Handbrake", "H", "Horn", "F", "Get out"); if (v.type == Vehicle.Type.Police) Hud.Hint("siren", "G", "Siren");
    }

    public void ExitCar()
    {
        if (car == null) return;
        var v = car; float speed = v.rb.linearVelocity.magnitude;
        v.PlayerDriving = false; v.SirenOn = v.Siren = false; v.throttle = 0f; v.steer = 0f; v.Park(speed < 3f);
        car = null;
        transform.SetParent(Game.Root, true);
        Vector3 door = v.DoorPoint; door.y = v.transform.position.y + 0.2f;
        transform.position = door; transform.rotation = Quaternion.Euler(0, v.transform.eulerAngles.y, 0);
        body.Seated = false; body.Wheel = null;
        if (arms.model) arms.model.gameObject.SetActive(true);
        if (speed > 4f)
        {   // bailing out at speed: you leave the car with its velocity and hit the road
            body.Velocity = v.rb.linearVelocity;
            float kmh = speed * 3.6f;
            body.Damage(Mathf.Max(0f, kmh - 15f) * 1.2f, null);
            body.Ragdoll(Vector3.zero, body.Center);
            if (!body.Dead) StartCoroutine(GetUp(3f));
            cc.enabled = false;
            return;
        }
        cc.enabled = true;
        yaw = v.transform.eulerAngles.y;
    }
    // (CYCLES) stepped off a bicycle; thrown off one; lying in the road after a car
    public void LookFrom(float y, float down) { yaw = y; pitch = down; lastMouse = Time.time; }   // where the camera behind him points
    public void Dismounted(float yawDeg) { cc.enabled = true; vy = 0f; moveVel = Vector3.zero; followed = false; body.Velocity = Vector3.zero; }
    public void Thrown(Vector3 vel, float secs) { if (body.Dead) return; body.Ragdoll(Vector3.zero, body.Center); Down(secs); }
    public void Down(float secs = 3f) { cc.enabled = false; if (arms.model) arms.model.gameObject.SetActive(true); if (!body.Dead && body.Ragdolled) StartCoroutine(GetUp(secs)); }
    System.Collections.IEnumerator GetUp(float t) { yield return new WaitForSeconds(t); while (body.Ragdolled && !body.Dead && body.hips.GetComponent<Rigidbody>().linearVelocity.sqrMagnitude > 0.3f) yield return new WaitForSeconds(0.3f); body.Recover(); }

    void Drive(Keyboard kb)
    {
        if (car.Wrecked && car.Burning) { ExitCar(); return; }
        car.throttle = kb.wKey.isPressed ? 1f : 0f;
        car.brake = kb.sKey.isPressed ? 1f : 0f;
        car.steer = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
        car.handbrake = kb.spaceKey.isPressed;
        if (DbgThrottle >= 0f) { car.throttle = DbgThrottle; car.steer = DbgSteer; car.brake = DbgBrake; }
        if (kb.hKey.wasPressedThisFrame) Synth.At(Synth.Horn(), car.transform.position, 1f, 1f, 8f, 400f);
        if (car.type == Vehicle.Type.Police && kb.gKey.wasPressedThisFrame) { car.SirenOn = !car.SirenOn; car.Siren = car.SirenOn; }
        body.Wheel = car;
        transform.position = car.Seat(); transform.rotation = car.transform.rotation;
        body.Velocity = car.rb.linearVelocity;
    }

    // ---------- camera ----------
    // something carried by a light spring, solved exactly for a body that moved evenly through the frame
    static float Trail(float cam, float from, float to, float k, float dt) { float e = Mathf.Exp(-k * dt), v = (to - from) / dt; return to - ((from - cam) * e + v * (1f - e) / k); }
    float eyeY, eyeFrom;
    void LateUpdate()
    {
        if (cam == null) return;
        if (Hud.TitleCamera(cam)) return; if (Arena.On && ArenaFilm.View(cam)) { followed = false; return; }
        if (Jobs.Now != null && Jobs.Now.View(cam)) { followed = false; return; }   // (WORK: seen from a crane, from a drone)
        float dt = Time.deltaTime; if (dt <= 0f) return;   // paused: nothing has moved
        Springs(dt);
        if (Cycle.Mine) { Cycle.Mine.View(ref yaw, ref pitch, Time.time - lastMouse, dt); if (FirstPerson) return; }   // (CYCLES: BodyView puts the eye into the head once it has been posed)
        if (FirstPerson && car == null && !body.Ragdolled)
        {
            followed = false; Eyes(out Vector3 eye, out Quaternion look); cam.transform.SetPositionAndRotation(eye, look);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            return;
        }
        Vector3 pivot; float dist; Vector3 side = Vector3.zero; aimCam = Mathf.MoveTowards(aimCam, aiming && car == null ? 1f : 0f, dt / 0.22f); if (car != null) followed = false;
        Transform ignoreRoot = null;
        if (car != null)
        {
            // behind the car, swinging back behind it when the mouse is left alone
            if (Time.time - lastMouse > 1.5f && car.rb.linearVelocity.magnitude > 3f)
            {
                float carYaw = Quaternion.LookRotation(Vector3.ProjectOnPlane(car.rb.linearVelocity.sqrMagnitude > 1f && Vector3.Dot(car.rb.linearVelocity, car.transform.forward) > 0f ? car.rb.linearVelocity : car.transform.forward, Vector3.up)).eulerAngles.y;
                yaw = Mathf.LerpAngle(yaw, carYaw, 1f - Mathf.Exp(-2.5f * dt)); pitch = Mathf.Lerp(pitch, 10f, 1f - Mathf.Exp(-2f * dt));
            }
            pivot = car.transform.position + Vector3.up * (car.S.H + 0.4f);
            dist = car.S.L * 0.8f + 3f + car.rb.linearVelocity.magnitude * 0.04f;
            ignoreRoot = car.transform;
        }
        else if (body.Ragdolled || body.Dead)
        {
            pivot = body.hips.position + Vector3.up * 0.6f; dist = 4f;
        }
        else
        {
            // the camera is carried by a light spring: steps, kerbs and sudden starts do not reach the picture; aiming slides it over the shoulder
            // solved exactly for a body that moved evenly through the frame, so that long and short frames give the same picture (a plain lerp shakes when the frame time changes)
            Vector3 at = transform.position; if (!followed || (at - follow).sqrMagnitude > 9f) { follow = followAt = at; } followed = true;
            float kx = Mathf.Lerp(13f, 26f, aimCam); follow = new Vector3(Trail(follow.x, followAt.x, at.x, kx, dt), Trail(follow.y, followAt.y, at.y, 8f, dt), Trail(follow.z, followAt.z, at.z, kx, dt)); followAt = at;
            dipCam = Mathf.Lerp(dipCam, body.LandDip, 1f - Mathf.Exp(-20f * dt)); runCam = Mathf.MoveTowards(runCam, Mathf.InverseLerp(4.5f, 6.5f, body.Velocity.magnitude), dt / 0.6f); float run = Mathf.SmoothStep(0f, 1f, runCam), a = Mathf.SmoothStep(0f, 1f, aimCam);
            pivot = follow + Vector3.up * (body.H * 0.92f - dipCam * 0.16f - body.Crouch * 0.42f);
            side = Quaternion.Euler(0, yaw, 0) * Vector3.right * Mathf.Lerp(0.38f, 0.52f, a);
            dist = Mathf.Lerp(2.9f + 0.35f * run, 1.35f, a); if (Cycle.Mine) { dist = 3.7f + 0.05f * Cycle.Mine.Speed; side *= 0.35f; }   // (CYCLES)
            ignoreRoot = transform; camDist = dist;
        }
        camDist = Mathf.Lerp(camDist, dist, 1f - Mathf.Exp(-8f * dt));
        Quaternion rot = Quaternion.Euler(pitch - view.x, yaw + view.y, view.y * 0.6f);
        Vector3 basePt = pivot + side;
        Vector3 wantPos = basePt - rot * Vector3.forward * camDist;
        // keep the camera out of walls: cast a small sphere from the pivot
        Vector3 d = wantPos - pivot; float len = d.magnitude;
        float best = len;
        int nh = Physics.SphereCastNonAlloc(pivot, 0.2f, d / Mathf.Max(len, 0.001f), hits, len, ~((1 << Human.LAYER) | (1 << Human.RAGDOLL)), QueryTriggerInteraction.Ignore);
        for (int i = 0; i < nh; i++)
        {
            var h = hits[i];
            if (h.collider is CapsuleCollider || ignoreRoot && h.collider.transform.IsChildOf(ignoreRoot)) continue;   /* lamp posts and tree trunks pass by: they are too thin to hide anything */
            if (h.distance < best) best = Mathf.Max(0.2f, h.distance - 0.05f);
        }
        clearCam = best < clearCam || len < clearCam ? best : Mathf.Lerp(clearCam, best, 1f - Mathf.Exp(-6f * dt)); best = Mathf.Min(best, clearCam);   // in at once, out again gently: a post or a corner passing by does not make the picture jump twice
        cam.transform.position = pivot + d.normalized * best;
        bool close = car == null && !body.Dead && !body.Ragdolled && best < (tucked ? 0.62f : 0.52f); if (close != tucked) { tucked = close; body.SetVisible(!close); }   // backed against a wall the picture was all hair
        cam.transform.rotation = rot;
        float fovT = car != null ? GameSettings.Fov + Mathf.Clamp(car.rb.linearVelocity.magnitude - 15f, 0f, 30f) * 0.4f : Mathf.Lerp(GameSettings.Fov + 5f * Mathf.SmoothStep(0f, 1f, runCam), GameSettings.Fov * 0.80f, Mathf.SmoothStep(0f, 1f, aimCam));
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovT, 1f - Mathf.Exp(-(car != null ? 4f : 12f) * dt));
    }

    // put down somewhere else, on his feet (a door, a lift, a train)
    public void MoveTo(Vector3 at, float yawDeg)
    {
        if (car != null) ExitCar(); if (Cycle.Mine) Cycle.Mine.Leave(true); entering = null; climbT = -1f; body.Ledge = null; cc.enabled = false; if (body.Ragdolled) body.Recover(); transform.SetParent(Game.Root, true); body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yawDeg, 0f)); yaw = yawDeg; pitch = 4f; vy = 0f; moveVel = Vector3.zero; rec = recTo = view = viewV = Vector2.zero; spray = 0; climb = 0f; aimKey = false; followed = false; body.Velocity = Vector3.zero; cc.enabled = true; FrameGen.Cut();
    }

    // another body to be in: the kit of his side for a shooting match, his own self for the city. Guns stay with the Arsenal that is made for it
    bool inKit; public void Dress(bool kit)
    {
        if (kit == inKit) return; inKit = kit; SetFirstPerson(false); var old = body; old.transform.SetParent(null, true); old.gameObject.SetActive(false); Destroy(old.gameObject); climbT = -1f;
        var look = kit ? new Human.Look { cop = true, folk = Human.Folk.Tactical, female = false, height = 1.76f, build = 1f, skin = new Color(0.72f, 0.53f, 0.38f), hair = Color.black, top = Color.black, bottom = Color.black, shoes = Color.black, player = true } : Self;
        body = Human.Create(transform, transform.position, look, "PlayerBody"); body.IsCop = false; body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; body.Health = 100f; body.Armor = 0f; if (kit) body.Side(new Color(0.72f, 0.98f, 1.45f));   /* the blue of his side, quieter: he has his own sleeves in view all the time */
        var keep = arms; arms = new Arsenal(body); foreach (var s in keep.slots) { var n = arms.Give(s.d, 0); n.inMag = s.inMag; n.reserve = s.reserve; n.semi = s.semi; } if (arms.slots.Count == 0) arms.Give(Guns.Fists, 0); arms.Select(0); cc.enabled = true;
    }
    static Human.Look Self => new Human.Look { female = false, height = 1.76f, skin = new Color(0.82f, 0.64f, 0.48f), hair = new Color(0.05f, 0.04f, 0.035f), top = new Color(0.16f, 0.2f, 0.18f), bottom = new Color(0.14f, 0.15f, 0.2f), shoes = new Color(0.1f, 0.1f, 0.1f), player = true };

    // after Wasted/Busted
    public void Respawn(Vector3 at)
    {
        entering = null; climbT = -1f; FrameGen.Cut(); if (Cycle.Mine) Cycle.Mine.Leave(true);
        if (car != null) { car.PlayerDriving = false; car.SirenOn = car.Siren = false; car.throttle = 0f; car.steer = 0f; car.Park(); car = null; transform.SetParent(Game.Root, true); }   // nobody is on the pedals any more
        var old = body;
        old.transform.SetParent(null, true); Destroy(old.gameObject, old.Dead ? 20f : 0f);   // a body that died stays a while where it fell; after an arrest there is no one left behind
        cc.enabled = false;   // a live character controller puts the player back where it was: after an arrest you stayed on the spot instead of waking at the station
        var blk = City.BlockAt(at.x, at.z); if (blk != null) { Vector3 street = at - new Vector3((blk.x0 + blk.x1) * 0.5f, at.y, (blk.z0 + blk.z1) * 0.5f); yaw = Mathf.Round(Mathf.Atan2(street.x, street.z) * Mathf.Rad2Deg / 90f) * 90f; pitch = 8f; }   /* out of the door, looking at the street */
        transform.position = at; transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        body = Human.Create(transform, at, Self, "PlayerBody"); inKit = false; body.transform.localPosition = Vector3.zero;
        var keep = arms; arms = new Arsenal(body);
        foreach (var s in keep.slots) { var n = arms.Give(s.d, 0); n.inMag = s.inMag; n.reserve = s.reserve; n.semi = s.semi; }
        arms.Select(0);
        cc.enabled = true; vy = 0; moveVel = Vector3.zero; Stamina = 1f;
        SetFirstPerson(false);
    }
}

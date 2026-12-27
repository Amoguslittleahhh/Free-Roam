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
    public int Money = 2500; public readonly Gear gear = new Gear();
    public float Stamina = 1f;
    public static float DbgThrottle = -1f, DbgSteer, DbgBrake; public static bool DbgFire; public static Vector3? DbgAim;
    // test hook: x = right, y = forward input; z: 0 jog, 1 walk, 2 sprint, 3 aim (walk facing the camera)
    public static Vector3? DbgMove; bool onStep;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; DbgThrottle = -1f; DbgSteer = DbgBrake = 0f; DbgFire = false; DbgAim = null; DbgMove = null; }   // Domain Reload can be off: statics would keep destroyed objects from the last Play
    float yaw, pitch = 10f, vy, camDist = 3.2f, lastMouse, airPeak, enterT, climb, aimCam, dipCam; Vector2 view, viewV; Vector3 follow, followAt; bool followed; float runCam, clearCam = 9f;
    Vector3 moveVel;
    float raisedAt; bool wasUp, triggerHeld;
    bool aiming; public bool Aiming => FirstPerson ? fp && fp.AimAmount > 0.5f : aiming;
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
        var look = new Human.Look { female = false, height = 1.76f, skin = new Color(0.82f, 0.64f, 0.48f), hair = new Color(0.05f, 0.04f, 0.035f), top = new Color(0.16f, 0.2f, 0.18f), bottom = new Color(0.14f, 0.15f, 0.2f), shoes = new Color(0.1f, 0.1f, 0.1f), player = true };
        p.body = Human.Create(go.transform, pos, look, "PlayerBody");
        p.body.transform.localPosition = Vector3.zero;
        p.body.Health = 100f; p.body.Armor = 0f;
        p.cc.height = p.body.H; p.cc.radius = 0.28f; p.cc.center = new Vector3(0, p.body.H / 2f, 0); p.cc.stepOffset = 0.35f; p.cc.slopeLimit = 50f; p.cc.skinWidth = 0.03f;
        p.arms = new Arsenal(p.body);
        p.arms.Give(Guns.Fists, 0); p.arms.Give(Guns.Glock, 17 * 4); p.arms.Give(Guns.SAR21, 30 * 4);
        p.arms.Select(2);
        p.cam = Camera.main;
        if (p.cam == null) { p.cam = new GameObject("Main Camera").AddComponent<Camera>(); p.cam.tag = "MainCamera"; p.cam.gameObject.AddComponent<AudioListener>(); }
        p.cam.transform.SetParent(null, true);
        p.cam.nearClipPlane = 0.05f; p.cam.farClipPlane = 1800f; p.cam.fieldOfView = GameSettings.Fov;
        // the first-person SAR-21 view (the hand-fitted viewmodel) is built once and switched on with V
        p.fp = p.cam.gameObject.AddComponent<WeaponAim>(); p.fp.Init(p.cam);
        p.SetFirstPerson(false);
        p.yaw = go.transform.eulerAngles.y;
        return p;
    }

    void OnApplicationFocus(bool f) { if (!f && Cursor.lockState == CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } }

    static string FpModel(string m) => m == "glock17" ? "pistol" : m == "mp5" || m == "p90" ? "smg" : m == "ak47" ? "ak" : m == "r870" ? "sawn" : string.IsNullOrEmpty(m) ? "knife" : "sar21";
    public float Zoom => FirstPerson && fp ? fp.Zoom : 1f;   // how much the sight enlarges
    public void SetFirstPerson(bool on)
    {
        if (on != FirstPerson) FrameGen.Cut();
        FirstPerson = on && car == null;
        var av = cam.GetComponent<ArtistView>();
        fp.enabled = FirstPerson; if (av) av.enabled = FirstPerson;
        // everything of the first-person view hangs on the camera: the gun, our own arms and the chest gear (only the gun was hidden: the gloves stayed on screen)
        foreach (Transform t in cam.transform)
        {
            if (t.name == "Weapon" || t.name == "OwnArms" || t.name == "waist_gear") t.gameObject.SetActive(FirstPerson);
            else if (!FirstPerson && t.name == "scope_cam" && t.TryGetComponent<Camera>(out var sc)) sc.enabled = false;
        }
        if (FirstPerson) fp.Show(System.Array.FindIndex(WeaponData.All, w => w.id == FpModel(arms.Cur.d.model)));   // the gun in hand, or its nearest first-person model
        body.SetVisible(!FirstPerson);
        if (arms.model) arms.model.gameObject.SetActive(!FirstPerson);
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
        if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked && Application.isFocused) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        bool locked = Cursor.lockState == CursorLockMode.Locked;
        Vector2 md = locked ? mouse.delta.ReadValue() * 0.08f * GameSettings.Sens * (Aiming ? GameSettings.AimSens : 1f) : Vector2.zero;
        if (Hud.WheelOpen) { Hud.WheelMove(md * (6f / (GameSettings.Sens * (Aiming ? GameSettings.AimSens : 1f)))); md = Vector2.zero; }   /* the mouse points into the weapon wheel */
        if (FirstPerson && fp) md *= fp.SensScale;
        if (md.sqrMagnitude > 0.0001f) lastMouse = Time.time;
        yaw += md.x; pitch = Mathf.Clamp(pitch + (GameSettings.InvertY ? md.y : -md.y), -70f, 80f);

        if (body.Dead) return;
        if (body.Ragdolled) { entering = null; cc.enabled = false; return; }
        if (!cc.enabled && car == null)
        {   // just got up from a knock-down: the controller follows the body
            Vector3 bp = body.transform.position; transform.position = bp; body.transform.localPosition = Vector3.zero; body.transform.localRotation = Quaternion.identity; cc.enabled = true;
        }
        if (kb.vKey.wasPressedThisFrame && car == null) SetFirstPerson(!FirstPerson);
        if (kb.eKey.wasPressedThisFrame && !Entering && Interact.Look(this) is Interact.Spot use) { use.use(this); return; }   // a door, a counter, a person; otherwise E is for cars like F
        if (kb.fKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) { if (car != null) { ExitCar(); return; } else TryEnter(); }   // after leaving a car (perhaps tumbling out at speed) nothing else moves the body this frame
        if (!entering) entering = null; else if (entering.Wrecked || (entering.DoorPoint - transform.position).sqrMagnitude > 9f) entering = null;   // gone, burnt out, or no longer at this door
        if (entering != null) { if (Time.time >= enterT) EnterCar(entering); return; }
        if (car != null) { Drive(kb); return; }
        OnFoot(kb, mouse);
    }

    void OnFoot(Keyboard kb, Mouse mouse)
    {
        float dt = Time.deltaTime;
        if (body.Busy) { moveVel = Vector3.zero; body.Velocity = Vector3.zero; body.Intent = 0f; return; }   // getting up off the ground
        Vector2 inp = new Vector2((kb.dKey.isPressed ? 1 : 0) - (kb.aKey.isPressed ? 1 : 0), (kb.wKey.isPressed ? 1 : 0) - (kb.sKey.isPressed ? 1 : 0));
        int dm = DbgMove.HasValue ? Mathf.RoundToInt(DbgMove.Value.z) : -1;
        if (dm >= 0) inp = new Vector2(DbgMove.Value.x, DbgMove.Value.y);
        if (inp.sqrMagnitude > 1f) inp.Normalize();
        aiming = (mouse.rightButton.isPressed && !Hud.WheelOpen || dm == 3) && !FirstPerson && !arms.Cur.d.melee;
        bool sprint = (kb.leftShiftKey.isPressed || dm == 2) && inp.y > 0.3f && !aiming && Stamina > 0.05f;
        bool walk = kb.leftCtrlKey.isPressed || dm == 1 || aiming;
        // speeds: walk 1.6 m/s, jog 3.8 m/s, sprint 6.5 m/s (a fit adult); sprinting draws on stamina (about 12 s), it recovers at rest
        float target = walk ? 1.6f : sprint ? 6.5f : 3.8f; if (inp.y < -0.3f && !walk && (aiming || FirstPerson)) target = 2.8f;   // nobody runs backwards at full speed
        target *= Mathf.Lerp(1f, body.Climb > 0f || walk ? 0.64f : 0.78f, Mathf.InverseLerp(0.15f, 0.55f, Mathf.Abs(body.Climb)));   // stairs and steep slopes cost speed
        Stamina = Mathf.Clamp01(Stamina + dt * (sprint ? -1f / 12f : inp.sqrMagnitude > 0.1f ? 1f / 25f : 1f / 8f));
        Quaternion camYaw = Quaternion.Euler(0, yaw, 0);
        Vector3 want = camYaw * new Vector3(inp.x, 0, inp.y) * target;
        Vector3 wasVel = moveVel; moveVel = Steer(moveVel, want, dt); body.Intent = want.magnitude;
        if (cc.isGrounded)
        {
            if (vy < -7f) { float dmg = (-vy - 7f) * (-vy - 7f) * 3.5f; body.Damage(dmg, null); if (body.Dead) { body.Ragdoll(Vector3.down * 50f, body.Center); return; } }   // a 2.5 m drop starts to hurt, ~10 m is usually fatal
            vy = -1f;
            // jump: a standing jump lifts the body's centre about 0.45 m: v = sqrt(2 g h) = 3.0 m/s; a running one a little more. Pressed just before landing it still counts.
            if (kb.spaceKey.wasPressedThisFrame) jumpAsked = Time.time;
            if (Time.time - jumpAsked < 0.12f && Time.time - jumpedAt > 0.35f) { jumpAsked = -9f; jumpedAt = Time.time; vy = 3.0f + Mathf.Min(moveVel.magnitude, 6.5f) * 0.06f; Stamina = Mathf.Max(0f, Stamina - 0.05f); body.Jump(); }
        }
        else if (kb.spaceKey.wasPressedThisFrame) jumpAsked = Time.time;
        float wasVy = vy; vy -= 9.81f * dt;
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
        if (FirstPerson) { arms.Tick(); body.Aiming = Aiming; if (body.Aiming) body.AimPoint = AimPoint(); }   // the first-person view fires and reloads by itself; the world still sees a raised gun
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
            wasUp = wantUp; if (wantUp) body.Aiming = true;
            bool trig = (mouse.leftButton.isPressed && !Hud.WheelOpen && Cursor.lockState == CursorLockMode.Locked && !sprint) || DbgFire;
            if (trig && (arms.Cur.d.melee || Time.time >= raisedAt && (body.AimWeight > 0.85f || DbgFire)) && (aiming || arms.Cur.d.melee || mouse.leftButton.isPressed || DbgFire))
            {
                if (!aiming && !arms.Cur.d.melee) { body.Aiming = true; }   // hip fire: the gun comes up as it fires
                Vector3 muzzle = Muzzle();
                Vector3 dir = (aimPt - muzzle).normalized;
                // the shooter's own wobble: aimed fire ~4 mrad, hip fire ~30 mrad, worse on the move
                float extra = (aiming ? 0.004f : 0.03f) + moveVel.magnitude * 0.006f;
                bool held = triggerHeld && !DbgFire;
                if (arms.Fire(muzzle, dir, held, extra)) Punched(arms.Cur.d);
                triggerHeld = true;
                DbgFire = false;
            }
        }
        body.Gear(dt);   // last: the pose of this very frame already shows the key that was pressed
    }

    // a shot is felt in the view: a jolt that swings back, and a climb that does not
    public void Punched(GunDef d) { float k = d.kickDeg; viewV += new Vector2(k * (d.handgun ? 15f : 21f), Random.Range(-1f, 1f) * Mathf.Sqrt(k) * 9f); climb += k * (d.auto || d.burst ? 0.30f : 0.22f); }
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
        if (digitsOf != kb) { digitsOf = kb; digits = new KeyControl[] { kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key, kb.digit6Key, kb.digit7Key, kb.digit8Key, kb.digit9Key }; }
        if (kb.qKey.wasPressedThisFrame) qDown = Time.unscaledTime;
        if (qDown >= 0f && !Hud.WheelOpen && kb.qKey.isPressed && Time.unscaledTime - qDown > 0.18f) Hud.OpenWheel();
        if (qDown >= 0f && !kb.qKey.isPressed) { qDown = -1f; if (Hud.WheelOpen) Hud.CloseWheel(true); else Equip(arms.cur + 1); }
        if (Hud.WheelOpen) return;
        if (!Hud.Talking) for (int i = 0; i < digits.Length && i < arms.slots.Count; i++) if (digits[i].wasPressedThisFrame) Equip(i);
        float roll = mouse.scroll.ReadValue().y; if (roll > 0.1f) Equip(arms.cur + 1); else if (roll < -0.1f) Equip(arms.cur - 1);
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
        Vehicle best = null; float bd = 3.5f;
        foreach (var v in Vehicle.All)
        {
            if (v == null || v.Wrecked) continue;
            float d = Vector3.Distance(transform.position, v.DoorPoint); if (d < bd) { bd = d; best = v; }
            d = Vector3.Distance(transform.position, v.transform.position); if (d < bd - 0.5f) { bd = d + 0.5f; best = v; }
        }
        if (best == null) return;
        if (best.rb.linearVelocity.magnitude > 4f) return;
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
        v.PlayerDriving = true; v.driver = null; v.handbrake = false;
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
        v.PlayerDriving = false; v.SirenOn = v.Siren = false; v.throttle = 0f; v.steer = 0f; v.brake = speed < 3f ? 1f : 0f; v.handbrake = speed < 3f;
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
    float eyeY, eyeFrom; Vector3 headMid; int eyeFrame;
    void LateUpdate()
    {
        if (cam == null) return;
        if (Hud.TitleCamera(cam)) return;
        float dt = Time.deltaTime; if (dt <= 0f) return;   // paused: nothing has moved
        // the view's own recoil spring: up fast, back slowly; part of the climb stays and is the shooter's to hold down
        for (int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.008f)), i = 0; i < n; i++) { float h = dt / n; viewV += (-260f * view - 24f * viewV) * h; view += viewV * h; }
        if (climb > 0.001f) { float c = climb * (1f - Mathf.Exp(-22f * dt)); climb -= c; pitch = Mathf.Clamp(pitch - c, -70f, 80f); }
        if (FirstPerson && car == null && !body.Ragdolled)
        {
            // the eyes: 0.935 of the height above the feet, kerbs and stairs smoothed out. Of the head's own swing a third is left: the eye takes the rest out by itself, a camera cannot
            Vector3 at = transform.position, hd = Quaternion.Inverse(transform.rotation) * (body.head.position - at); if (eyeFrame != Time.frameCount - 1 || Mathf.Abs(at.y - eyeFrom) > 1.2f) { eyeY = eyeFrom = at.y; headMid = hd; } eyeFrame = Time.frameCount;
            eyeY = Trail(eyeY, eyeFrom, at.y, cc.isGrounded ? 11f : 60f, dt); eyeFrom = at.y; headMid = Vector3.Lerp(headMid, hd, 1f - Mathf.Exp(-3f * dt)); Vector3 swing = Vector3.ClampMagnitude(hd - headMid, 0.07f) * 0.3f; dipCam = Mathf.Lerp(dipCam, body.LandDip, 1f - Mathf.Exp(-20f * dt)); followed = false;
            cam.transform.position = new Vector3(at.x, eyeY + body.H * 0.935f - dipCam * 0.16f, at.z) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(swing.x, swing.y, 0.09f);
            cam.transform.rotation = Quaternion.Euler(pitch - view.x, yaw + view.y, 0);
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
            pivot = follow + Vector3.up * (body.H * 0.92f - dipCam * 0.16f);
            side = Quaternion.Euler(0, yaw, 0) * Vector3.right * Mathf.Lerp(0.38f, 0.52f, a);
            dist = Mathf.Lerp(2.9f + 0.35f * run, 1.35f, a);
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
        cam.transform.rotation = rot;
        float fovT = car != null ? GameSettings.Fov + Mathf.Clamp(car.rb.linearVelocity.magnitude - 15f, 0f, 30f) * 0.4f : Mathf.Lerp(GameSettings.Fov + 5f * Mathf.SmoothStep(0f, 1f, runCam), GameSettings.Fov * 0.80f, Mathf.SmoothStep(0f, 1f, aimCam));
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovT, 1f - Mathf.Exp(-(car != null ? 4f : 12f) * dt));
    }

    // put down somewhere else, on his feet (a door, a lift, a train)
    public void MoveTo(Vector3 at, float yawDeg)
    {
        if (car != null) ExitCar(); entering = null; cc.enabled = false; transform.SetParent(Game.Root, true); transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yawDeg, 0f)); yaw = yawDeg; pitch = 4f; vy = 0f; moveVel = Vector3.zero; followed = false; body.Velocity = Vector3.zero; cc.enabled = true; FrameGen.Cut();
    }

    // after Wasted/Busted
    public void Respawn(Vector3 at)
    {
        entering = null; FrameGen.Cut();
        if (car != null) { car.PlayerDriving = false; car.SirenOn = car.Siren = false; car.throttle = 0f; car.steer = 0f; car.brake = 1f; car.handbrake = true; car = null; transform.SetParent(Game.Root, true); }   // nobody is on the pedals any more
        var old = body;
        var look = new Human.Look { female = false, height = 1.76f, skin = new Color(0.82f, 0.64f, 0.48f), hair = new Color(0.05f, 0.04f, 0.035f), top = new Color(0.16f, 0.2f, 0.18f), bottom = new Color(0.14f, 0.15f, 0.2f), shoes = new Color(0.1f, 0.1f, 0.1f), player = true };
        old.transform.SetParent(null, true); Destroy(old.gameObject, old.Dead ? 20f : 0f);   // a body that died stays a while where it fell; after an arrest there is no one left behind
        cc.enabled = false;   // a live character controller puts the player back where it was: after an arrest you stayed on the spot instead of waking at the station
        var blk = City.BlockAt(at.x, at.z); if (blk != null) { Vector3 street = at - new Vector3((blk.x0 + blk.x1) * 0.5f, at.y, (blk.z0 + blk.z1) * 0.5f); yaw = Mathf.Round(Mathf.Atan2(street.x, street.z) * Mathf.Rad2Deg / 90f) * 90f; pitch = 8f; }   /* out of the door, looking at the street */
        transform.position = at; transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        body = Human.Create(transform, at, look, "PlayerBody"); body.transform.localPosition = Vector3.zero;
        var keep = arms; arms = new Arsenal(body);
        foreach (var s in keep.slots) { var n = arms.Give(s.d, 0); n.inMag = s.inMag; n.reserve = s.reserve; }
        arms.Select(0);
        cc.enabled = true; vy = 0; moveVel = Vector3.zero; Stamina = 1f;
        SetFirstPerson(false);
    }
}

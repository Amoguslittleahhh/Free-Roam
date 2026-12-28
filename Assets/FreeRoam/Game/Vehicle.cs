using System.Collections.Generic;
using UnityEngine;

// A road vehicle simulated from physics: four ray-cast wheels on spring-damper suspension (natural frequency and damping ratio of real cars),
// anti-roll bars, a Pacejka "magic formula" tyre with a friction circle (combined grip), sliding friction for locked wheels, ABS on the
// service brakes, an engine torque curve with an automatic gearbox and torque converter, aerodynamic drag and rolling resistance.
// Grip falls on wet roads. Crashes do damage from the change of speed (delta-v), people are struck with the car's real momentum.
public class Vehicle : MonoBehaviour
{
    public enum Type { Hatch, Sedan, Taxi, SUV, Sports, Van, Police, Bus, BusTall, Tank, IFV, Ambulance, FireEngine, Lorry, Courier }
    public class Spec
    {
        public string name; public float mass, L, W, H, wheelbase, track, r, cogH, freq, Tpeak, rpmPeak, redline, CdA, maxSteerDeg = 35f;
        public float[] gears; public float final; public bool fwd, rwd; public Color[] paints; public float price;
        public string model; public bool ev, noTCS; public float Pmax;          // ev: an electric motor (constant torque, then constant power), Pmax in W
        public Vector3 wheelC; public float wheelTilt = 25f, wheelR = 0.18f;   // the model's own steering wheel: rim centre (above the road), rake, rim radius
        public float hubShift;                                           // buses: how far the middle of the wheelbase lies before the middle of the body
        public float seatX = 0.38f, seatZ = -0.15f, hipY = 0.5f;         // driver's hip point: +x = right-hand drive; hipY above the road
        public Spec Clone() => (Spec)MemberwiseClone();
    }
    // the real cars behind each traffic class (makers' data); their bodies are 3D models in Resources/Cars, prepared by CarPrep
    public static readonly Dictionary<string, Spec> Models = new Dictionary<string, Spec>
    {
        // Honda e Advance (2020): 113 kW / 315 Nm rear motor, single reduction, 145 km/h limited, 1543 kg, Cd 0.32
        { "HondaE",     new Spec { model = "HondaE", mass = 1543, W = 1.752f, H = 1.512f, cogH = 0.48f, freq = 1.6f, ev = true, Pmax = 113000, Tpeak = 315, rpmPeak = 3500, redline = 11300, gears = new[] { 1f }, final = 9.5f, rwd = true, CdA = 0.70f, seatX = -0.37f, seatZ = -0.05f, hipY = 0.57f, wheelC = new Vector3(-0.338f, 0.996f, 0.331f), wheelTilt = 19f, wheelR = 0.158f } },
        // Toyota Camry 2.5 (XV70): A25A-FKS 152 kW @ 6600, 243 Nm @ 4400-5000, 8-speed auto, 1530 kg, Cd 0.28
        { "Camry",      new Spec { model = "Camry", mass = 1530, W = 1.840f, H = 1.445f, cogH = 0.53f, freq = 1.4f, Tpeak = 243, rpmPeak = 4700, redline = 6600, gears = new[] { 5.519f, 3.184f, 2.050f, 1.492f, 1.235f, 1.000f, 0.801f, 0.673f }, final = 2.796f, fwd = true, CdA = 0.64f, seatX = -0.37f, seatZ = -0.05f, hipY = 0.46f, wheelC = new Vector3(-0.376f, 0.878f, 0.464f), wheelTilt = 19f, wheelR = 0.219f } },
        // Hyundai Accent 1.6 (RB): Gamma 91.9 kW @ 6300, 156 Nm @ 4200, 6-speed auto, 1150 kg
        { "Accent",     new Spec { model = "Accent", mass = 1150, W = 1.700f, H = 1.450f, cogH = 0.52f, freq = 1.5f, Tpeak = 156, rpmPeak = 4200, redline = 6500, gears = new[] { 4.400f, 2.726f, 1.834f, 1.392f, 1.000f, 0.774f }, final = 3.648f, fwd = true, CdA = 0.63f, seatX = -0.36f, seatZ = 0.14f, hipY = 0.45f, wheelC = new Vector3(-0.369f, 0.904f, 0.546f), wheelTilt = 17f, wheelR = 0.158f } },
        // Toyota Prius (XW50) hybrid: 90 kW system power; the e-CVT is modelled as one fixed reduction with the power limit; 1380 kg, Cd 0.24
        { "Prius",      new Spec { model = "Prius", mass = 1380, W = 1.760f, H = 1.470f, cogH = 0.52f, freq = 1.4f, ev = true, Pmax = 90000, Tpeak = 200, rpmPeak = 3000, redline = 11500, gears = new[] { 1f }, final = 8.0f, fwd = true, CdA = 0.53f, seatX = -0.37f, seatZ = -0.08f, hipY = 0.53f, wheelC = new Vector3(-0.358f, 0.877f, 0.373f), wheelTilt = 14f, wheelR = 0.176f } },
        // Toyota Fortuner 2.8 GD-6 (AN160): 150 kW @ 3400, 500 Nm @ 1600-2800, 6-speed auto, 4WD, 2135 kg
        { "Fortuner",   new Spec { model = "Fortuner", mass = 2135, W = 1.855f, H = 1.835f, cogH = 0.74f, freq = 1.3f, Tpeak = 500, rpmPeak = 2200, redline = 4400, gears = new[] { 3.600f, 2.090f, 1.488f, 1.000f, 0.687f, 0.580f }, final = 3.909f, fwd = true, rwd = true, CdA = 1.10f, seatX = 0.40f, seatZ = 0.02f, hipY = 0.79f, wheelC = new Vector3(0.374f, 1.214f, 0.44f), wheelTilt = 22f, wheelR = 0.176f } },
        // Porsche 911 Turbo 3.0 (930, 1975): 191 kW @ 5500, 343 Nm @ 4000, 4-speed, rear-engined, 1140 kg
        { "Porsche930", new Spec { model = "Porsche930", mass = 1140, W = 1.775f, H = 1.310f, cogH = 0.47f, freq = 1.9f, Tpeak = 343, rpmPeak = 4000, redline = 6950, gears = new[] { 2.250f, 1.304f, 0.893f, 0.656f }, final = 4.222f, rwd = true, noTCS = true, CdA = 0.71f, maxSteerDeg = 33f, seatX = -0.36f, seatZ = -0.16f, hipY = 0.32f, wheelC = new Vector3(-0.296f, 0.763f, 0.31f), wheelTilt = 27f, wheelR = 0.175f } },
        // Toyota Vellfire 3.5 (AH30): 2GR-FKS 221 kW @ 6600, 361 Nm @ 4600, 8-speed auto, 2140 kg
        { "Vellfire",   new Spec { model = "Vellfire", mass = 2140, W = 1.850f, H = 1.895f, cogH = 0.78f, freq = 1.4f, Tpeak = 361, rpmPeak = 4600, redline = 6600, gears = new[] { 4.596f, 2.724f, 1.863f, 1.464f, 1.231f, 1.000f, 0.824f, 0.685f }, final = 3.1f, fwd = true, CdA = 0.96f, seatX = 0.42f, seatZ = 0.22f, hipY = 0.81f, wheelC = new Vector3(0.408f, 1.17f, 0.702f), wheelTilt = 30f, wheelR = 0.163f } },
    };
    public static readonly Dictionary<Type, string[]> TypeModels = new Dictionary<Type, string[]>
    {
        { Type.Hatch, new[] { "HondaE" } }, { Type.Sedan, new[] { "Camry", "Accent" } }, { Type.Taxi, new[] { "Prius" } }, { Type.SUV, new[] { "Fortuner" } },
        { Type.Sports, new[] { "Porsche930" } }, { Type.Van, new[] { "Vellfire" } }, { Type.Police, new[] { "Camry" } },
    };
    public static readonly Dictionary<Type, Spec> Specs = new Dictionary<Type, Spec>
    {
        { Type.Hatch,  new Spec { name = "Hatchback", mass = 1120, L = 4.0f, W = 1.73f, H = 1.48f, wheelbase = 2.55f, track = 1.5f, r = 0.30f, cogH = 0.52f, freq = 1.5f, Tpeak = 145, rpmPeak = 4200, redline = 6500, CdA = 0.66f, gears = new[] { 3.5f, 1.95f, 1.3f, 1.0f, 0.8f }, final = 4.1f, fwd = true, paints = new[] { new Color(0.75f, 0.1f, 0.1f), new Color(0.9f, 0.9f, 0.9f), new Color(0.15f, 0.3f, 0.6f), new Color(0.95f, 0.75f, 0.2f) } } },
        { Type.Sedan,  new Spec { name = "Sedan", mass = 1320, L = 4.63f, W = 1.78f, H = 1.45f, wheelbase = 2.70f, track = 1.53f, r = 0.315f, cogH = 0.54f, freq = 1.4f, Tpeak = 175, rpmPeak = 4000, redline = 6500, CdA = 0.64f, gears = new[] { 3.3f, 1.9f, 1.31f, 1.0f, 0.8f, 0.67f }, final = 4.0f, fwd = true, paints = new[] { new Color(0.92f, 0.92f, 0.92f), new Color(0.05f, 0.05f, 0.06f), new Color(0.55f, 0.57f, 0.6f), new Color(0.3f, 0.05f, 0.07f), new Color(0.1f, 0.15f, 0.3f) } } },
        { Type.Taxi,   new Spec { name = "Taxi", mass = 1400, L = 4.6f, W = 1.76f, H = 1.5f, wheelbase = 2.70f, track = 1.52f, r = 0.315f, cogH = 0.55f, freq = 1.35f, Tpeak = 190, rpmPeak = 3600, redline = 6000, CdA = 0.66f, gears = new[] { 3.3f, 1.9f, 1.31f, 1.0f, 0.8f, 0.67f }, final = 3.9f, fwd = true, paints = new[] { new Color(0.1f, 0.35f, 0.75f) } } },
        { Type.SUV,    new Spec { name = "SUV", mass = 1850, L = 4.75f, W = 1.9f, H = 1.75f, wheelbase = 2.82f, track = 1.62f, r = 0.36f, cogH = 0.7f, freq = 1.3f, Tpeak = 260, rpmPeak = 3500, redline = 6000, CdA = 1.0f, gears = new[] { 3.5f, 2.1f, 1.4f, 1.0f, 0.83f, 0.69f }, final = 3.7f, fwd = true, rwd = true, paints = new[] { new Color(0.2f, 0.2f, 0.22f), new Color(0.85f, 0.85f, 0.83f), new Color(0.25f, 0.3f, 0.25f) } } },
        { Type.Sports, new Spec { name = "Coupe", mass = 1480, L = 4.45f, W = 1.88f, H = 1.28f, wheelbase = 2.58f, track = 1.6f, r = 0.335f, cogH = 0.46f, freq = 2.0f, Tpeak = 470, rpmPeak = 4500, redline = 7200, CdA = 0.6f, gears = new[] { 3.6f, 2.2f, 1.6f, 1.25f, 1.0f, 0.82f }, final = 3.5f, rwd = true, maxSteerDeg = 33f, paints = new[] { new Color(0.85f, 0.08f, 0.05f), new Color(0.95f, 0.65f, 0.05f), new Color(0.05f, 0.05f, 0.05f) } } },
        { Type.Van,    new Spec { name = "Van", mass = 2100, L = 5.1f, W = 1.95f, H = 2.0f, wheelbase = 3.1f, track = 1.65f, r = 0.34f, cogH = 0.85f, freq = 1.5f, Tpeak = 320, rpmPeak = 2200, redline = 4500, CdA = 1.35f, gears = new[] { 4.0f, 2.3f, 1.5f, 1.0f, 0.78f }, final = 3.6f, rwd = true, paints = new[] { new Color(0.95f, 0.95f, 0.95f), new Color(0.75f, 0.75f, 0.72f) } } },
        { Type.Police, new Spec { name = "Police car", mass = 1520, L = 4.75f, W = 1.8f, H = 1.47f, wheelbase = 2.78f, track = 1.56f, r = 0.325f, cogH = 0.54f, freq = 1.6f, Tpeak = 245, rpmPeak = 4400, redline = 6800, CdA = 0.68f, gears = new[] { 3.3f, 1.95f, 1.35f, 1.0f, 0.8f, 0.67f }, final = 3.9f, fwd = true, paints = new[] { new Color(0.95f, 0.95f, 0.97f) } } },
        // city buses (12 m, low floor, 8.9 l diesel with 210 kW and 1250 Nm, 6-speed automatic; unladen 11.4 t, the double-decker 15.2 t); their bodies are built by BusModel
        { Type.Bus,     new Spec { name = "City bus", mass = 11400, L = 12f, W = 2.5f, H = 3.0f, wheelbase = 5.9f, hubShift = 0.35f, track = 2.1f, r = 0.478f, cogH = 0.95f, freq = 1.35f, Tpeak = 1250, rpmPeak = 1400, redline = 2300, CdA = 4.6f, maxSteerDeg = 46f, gears = new[] { 3.36f, 1.91f, 1.42f, 1.0f, 0.72f, 0.62f }, final = 5.7f, rwd = true, paints = new[] { new Color(0.10f, 0.42f, 0.24f) }, seatX = 0.72f, seatZ = 4.55f, hipY = 1.10f, wheelC = new Vector3(0.72f, 1.36f, 5.02f), wheelTilt = 52f, wheelR = 0.21f, price = 180000 } },
        { Type.BusTall, new Spec { name = "Double-decker", mass = 15200, L = 12f, W = 2.5f, H = 4.4f, wheelbase = 5.9f, hubShift = 0.35f, track = 2.1f, r = 0.478f, cogH = 1.2f, freq = 1.35f, Tpeak = 1600, rpmPeak = 1300, redline = 2300, CdA = 6.2f, maxSteerDeg = 46f, gears = new[] { 3.36f, 1.91f, 1.42f, 1.0f, 0.72f, 0.62f }, final = 5.7f, rwd = true, paints = new[] { new Color(0.10f, 0.42f, 0.24f) }, seatX = 0.72f, seatZ = 4.55f, hipY = 1.10f, wheelC = new Vector3(0.72f, 1.36f, 5.02f), wheelTilt = 52f, wheelR = 0.21f, price = 260000 } },
        // the army's: Leopard 2SG (about 60 t, 1100 kW, 68 km/h) and Hunter (29.5 t, 530 kW, 70 km/h). How they drive is in Tank.cs: the gears and the torque here are for the display only
        { Type.Tank,    new Spec { name = "Leopard 2SG", mass = 60000, L = 7.72f, W = 3.75f, H = 2.8f, wheelbase = 4.9f, track = 2.92f, r = 0.35f, cogH = 1.0f, freq = 1.5f, Tpeak = 4700, rpmPeak = 1500, redline = 2600, CdA = 7f, maxSteerDeg = 50f, Pmax = 1100000, gears = new[] { 4f, 2.4f, 1.5f, 1f }, final = 4f, paints = new[] { new Color(0.2f, 0.25f, 0.14f) }, seatX = 0.45f, seatZ = 1.45f, hipY = 0.86f, wheelC = new Vector3(0.45f, 1.1f, 1.9f), wheelTilt = 30f, wheelR = 0.18f } },
        { Type.IFV,     new Spec { name = "Hunter", mass = 29500, L = 6.9f, W = 3.4f, H = 3.2f, wheelbase = 4.2f, track = 2.72f, r = 0.33f, cogH = 1.05f, freq = 1.6f, Tpeak = 2600, rpmPeak = 1500, redline = 2500, CdA = 7f, maxSteerDeg = 50f, Pmax = 530000, gears = new[] { 4f, 2.4f, 1.5f, 1f }, final = 4f, paints = new[] { new Color(0.2f, 0.25f, 0.14f) }, seatX = 0.5f, seatZ = 0.95f, hipY = 0.95f, wheelC = new Vector3(0.5f, 1.2f, 1.4f), wheelTilt = 30f, wheelR = 0.18f } },
        // van and lorry bodies built by HeavyModel (sizes and engines of the usual ones of their class, unladen or half laden)
        { Type.Ambulance,  new Spec { name = "Ambulance", mass = 3400, L = 5.95f, W = 2.02f, H = 2.75f, wheelbase = 3.55f, hubShift = 0.12f, track = 1.72f, r = 0.345f, cogH = 0.92f, freq = 1.5f, Tpeak = 440, rpmPeak = 2000, redline = 4200, CdA = 2.1f, maxSteerDeg = 40f, gears = new[] { 5.0f, 3.2f, 2.1f, 1.7f, 1.3f, 1.0f, 0.82f }, final = 3.9f, rwd = true, paints = new[] { new Color(0.93f, 0.93f, 0.92f) }, seatX = 0.46f, seatZ = 1.30f, hipY = 1.02f, wheelC = new Vector3(0.46f, 1.32f, 1.80f), wheelTilt = 38f, wheelR = 0.19f } },
        { Type.FireEngine, new Spec { name = "Fire engine", mass = 13800, L = 8.0f, W = 2.5f, H = 3.25f, wheelbase = 4.5f, hubShift = 0.05f, track = 2.05f, r = 0.50f, cogH = 1.1f, freq = 1.4f, Tpeak = 1450, rpmPeak = 1300, redline = 2300, CdA = 5.2f, maxSteerDeg = 44f, gears = new[] { 4.6f, 3.0f, 2.0f, 1.4f, 1.0f, 0.75f }, final = 4.9f, rwd = true, paints = new[] { new Color(0.72f, 0.05f, 0.04f) }, seatX = 0.70f, seatZ = 3.02f, hipY = 1.38f, wheelC = new Vector3(0.70f, 1.66f, 3.50f), wheelTilt = 52f, wheelR = 0.21f } },
        { Type.Lorry,      new Spec { name = "Lorry", mass = 6200, L = 6.9f, W = 2.2f, H = 3.15f, wheelbase = 3.85f, hubShift = 0.10f, track = 1.80f, r = 0.40f, cogH = 1.0f, freq = 1.45f, Tpeak = 600, rpmPeak = 1500, redline = 2800, CdA = 4.2f, maxSteerDeg = 42f, gears = new[] { 5.6f, 3.4f, 2.1f, 1.4f, 1.0f, 0.78f }, final = 4.1f, rwd = true, paints = new[] { new Color(0.90f, 0.91f, 0.90f), new Color(0.16f, 0.32f, 0.55f), new Color(0.80f, 0.62f, 0.14f), new Color(0.20f, 0.42f, 0.32f) }, seatX = 0.56f, seatZ = 2.42f, hipY = 1.22f, wheelC = new Vector3(0.56f, 1.50f, 2.90f), wheelTilt = 48f, wheelR = 0.20f } },
        { Type.Courier,    new Spec { name = "Delivery van", mass = 2350, L = 5.3f, W = 1.92f, H = 2.28f, wheelbase = 3.2f, hubShift = 0.10f, track = 1.64f, r = 0.33f, cogH = 0.80f, freq = 1.5f, Tpeak = 340, rpmPeak = 1900, redline = 4300, CdA = 1.6f, maxSteerDeg = 38f, gears = new[] { 4.2f, 2.3f, 1.5f, 1.1f, 0.85f, 0.69f }, final = 3.9f, fwd = true, paints = new[] { new Color(0.93f, 0.93f, 0.92f), new Color(0.84f, 0.66f, 0.12f), new Color(0.24f, 0.46f, 0.40f) }, seatX = 0.44f, seatZ = 1.02f, hipY = 0.92f, wheelC = new Vector3(0.44f, 1.20f, 1.52f), wheelTilt = 34f, wheelR = 0.19f } },
    };

    class Wheel
    {
        public Vector3 local; public bool front, drive, left; public float compression, lastCompression, spin, steer, angle, load, slip; public bool grounded, flat;
        public Transform pivot, visual; public RaycastHit hit;
    }

    public Type type; [System.NonSerialized] public Spec S;
    public Rigidbody rb;
    // the pedals and the wheel. While the player is only a passenger (Rider) what he presses does not reach them: the program at the wheel uses Pedals
    float thr, brk, str; bool hand; public bool Rider;
    public float throttle { get => thr; set { if (!Rider) thr = value; } } public float brake { get => brk; set { if (!Rider) brk = value; } } public float steer { get => str; set { if (!Rider) str = value; } } public bool handbrake { get => hand; set { if (!Rider) hand = value; } }
    public void Pedals(float gas, float stop, float wheel, bool park) { thr = gas; brk = stop; str = wheel; hand = park; }
    public Human driver; public bool PlayerDriving;
    [System.NonSerialized] public bool Keep, Stalled, Hazard;     // Keep: traffic neither counts nor removes it; Stalled: broken down, hazard lights on; Hazard: only the lights
    Traffic.Body road; public Traffic.Body Road => road ??= new Traffic.Body { v = this, f = Vector3.forward, hl = S.L * 0.5f, hw = S.W * 0.5f };   // what other drivers know of it
    public float LampY => heavy ? Sag() + heavy.lampY : tank ? 1.45f : (model != null ? Sag() : 0f) + (bus ? 0.75f : S.H * 0.46f);   // height of the indicators
    [System.NonSerialized] public BusModel bus; [System.NonSerialized] public Tank tank; [System.NonSerialized] public HeavyModel heavy; public bool Crushed { get; private set; }   // the bodies built by code: buses; the army's; vans, lorries, ambulances and fire engines
    public bool Emergency => type == Type.Police || type == Type.Ambulance || type == Type.FireEngine; static bool IsBus(Type t) => t == Type.Bus || t == Type.BusTall; Material signMat; bool signOn = true;
    // the taxi's roof sign: lit while it is free
    public void Sign(bool on) { if (!signMat || on == signOn) return; signOn = on; signMat.SetColor(idEmission, on ? new Color(1f, 0.6f, 0.1f) * 0.6f : Color.black); }
    public float Health = 1000f; public bool Wrecked, Burning;
    public int gear = 1; public float rpm = 800f; public float Kmh => rb ? Vector3.Dot(rb.linearVelocity, transform.forward) * 3.6f : 0f;
    public bool Siren, SirenOn, Reverse; public Color paint;
    public float MaxSlip { get; private set; }
    readonly Wheel[] W = new Wheel[4];
    float k, c, arb, shiftUntil, burnT, steerSmooth, tcs = 1f, demand;
    Material headMat, tailMat, barRed, barBlue;
    Light headL, headR, barLight;
    public static readonly List<Vehicle> All = new List<Vehicle>();
    public static bool UseModels = true;
    [System.NonSerialized] public float born; readonly Vector3[] trail = new Vector3[12]; int trailN; float trailT;
    public static string LastCrash; public static readonly List<string> CrashLog = new List<string>();
    static Material carGlass; static PhysicsMaterial bodyMat;
    [System.NonSerialized] public Driver ai;                      // the program driving this car, if any
    public bool Resting { get; private set; }                     // nobody in it and standing still: the physics body sleeps until something touches it
    float still, restLen; bool restDrawn; int lampsWere = -1, barWas = -1;
    // the name on the badge, for display
    static readonly Dictionary<string, string> Badges = new Dictionary<string, string> { { "HondaE", "Honda e" }, { "Camry", "Toyota Camry" }, { "Accent", "Hyundai Accent" }, { "Prius", "Toyota Prius" }, { "Fortuner", "Toyota Fortuner" }, { "Porsche930", "Porsche 930 Turbo" }, { "Vellfire", "Toyota Vellfire" } };
    string title;
    public string Title => title ??= S.model != null && Badges.TryGetValue(S.model, out var b) ? (type == Type.Police ? "Police " + b : b) : S.name;
    // the car a collider belongs to (its body, not the people in it), for whoever shoots at it: armour is not a car but a wall, rounds stop at it or glance off
    public static Vehicle Of(Collider c) => Owner(c) is Vehicle v && !v.tank ? v : null;
    public static Vehicle Owner(Collider c) => c && c.attachedRigidbody is Rigidbody r && r && r.TryGetComponent<Vehicle>(out var v) ? v : null;
    static readonly Dictionary<string, CarModel> bodies = new Dictionary<string, CarModel>();
    static CarModel Body(string n) { if (!bodies.TryGetValue(n, out var m) || !m) { var g = Resources.Load<GameObject>("Cars/" + n + "/" + n); bodies[n] = m = g ? g.GetComponent<CarModel>() : null; } return m; }
    public static void Preload(string n, GameObject g) { if (g) bodies[n] = g.GetComponent<CarModel>(); }   // the warm-up loads the models in the background and hands them over
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { All.Clear(); afootAt = -1f; LastCrash = null; CrashLog.Clear(); carGlass = null; bodyMat = null; bodies.Clear(); lampKinds.Clear(); }   // Domain Reload can be off: statics would keep destroyed objects from the last Play

    public static Vehicle Create(Transform parent, Type t, Vector3 pos, float yawDeg, Color? paintOverride = null)
    {
        Budget.Use(); var s = Specs[t];
        var go = new GameObject(s.name); go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yawDeg, 0));
        var v = go.AddComponent<Vehicle>(); v.type = t; v.S = s;
        v.paint = paintOverride ?? s.paints[Random.Range(0, s.paints.Length)];
        // the real car: its specs, and its measured body (size, hubs, tyre radius) from the prepared model
        if (UseModels && TypeModels.TryGetValue(t, out var names))
        {
            string mn = names[Random.Range(0, names.Length)];
            var cm = Body(mn);
            if (cm != null && Models.TryGetValue(mn, out var ms))
            {
                var x = ms.Clone(); x.name = s.name; x.paints = s.paints; x.price = s.price;
                x.L = cm.size.z; x.r = cm.radius;
                x.wheelbase = (cm.hubs[0].z + cm.hubs[1].z - cm.hubs[2].z - cm.hubs[3].z) * 0.5f;
                x.track = (cm.hubs[1].x - cm.hubs[0].x + cm.hubs[3].x - cm.hubs[2].x) * 0.5f;
                v.S = x; v.model = cm;
            }
        }
        v.Build();
        return v;
    }

    void Build()
    {
        born = Time.time; restLen = Sag() + 0.12f;   // static sag plus droop travel
        rb = gameObject.AddComponent<Rigidbody>();
        rb.mass = S.mass; rb.linearDamping = 0f; rb.angularDamping = 0.05f; rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        float L = S.L, Wd = S.W, Hh = S.H, ground = S.r * 0.95f;   // body floor height above the road
        if (!bodyMat) bodyMat = new PhysicsMaterial("car") { dynamicFriction = 0.35f, staticFriction = 0.4f, bounciness = 0.05f, frictionCombine = PhysicsMaterialCombine.Average };
        var pm = bodyMat;
        if (model != null)
        {
            // body origin sits one static sag below the road at rest (see RestLen): the model's ground is at y = sag
            float sag = Sag(), belt = Hh * 0.55f;
            var b1 = gameObject.AddComponent<BoxCollider>(); b1.center = new Vector3(0, sag + (0.17f + belt) * 0.5f, 0); b1.size = new Vector3(Wd, belt - 0.17f, L * 0.97f); b1.sharedMaterial = pm;
            var b2 = gameObject.AddComponent<BoxCollider>(); float cabLen = type == Type.Van || type == Type.SUV ? L * 0.75f : L * 0.5f;
            b2.center = new Vector3(0, sag + (belt + Hh) * 0.5f, type == Type.Van ? -L * 0.06f : -L * 0.05f); b2.size = new Vector3(Wd - 0.2f, Hh - belt - 0.03f, cabLen); b2.sharedMaterial = pm;
            rb.centerOfMass = new Vector3(0, sag + S.cogH, (model.hubs[0].z + model.hubs[2].z) * 0.5f + (type == Type.Sports ? -0.35f : type == Type.Hatch ? -0.05f : 0.12f));   // 930: engine behind the rear axle; Honda e: rear motor, battery under the floor
        }
        else if (IsBus(type)) { rb.centerOfMass = new Vector3(0f, Sag() + S.cogH, -0.2f); }   // a bus: BusModel gives it a floor, walls and a roof
        else if (type == Type.Tank || type == Type.IFV) { rb.centerOfMass = new Vector3(0f, S.cogH, -0.1f); }   // (Tank.Build)
        else if (type >= Type.Ambulance) { rb.centerOfMass = new Vector3(0f, Sag() + S.cogH, S.hubShift); }   // (HeavyModel)
        else
        {
            var b1 = gameObject.AddComponent<BoxCollider>(); b1.center = new Vector3(0, ground + 0.32f, 0); b1.size = new Vector3(Wd, 0.62f, L); b1.sharedMaterial = pm;
            var b2 = gameObject.AddComponent<BoxCollider>(); float cabLen = type == Type.Van ? L * 0.8f : L * 0.5f;
            b2.center = new Vector3(0, (ground + 0.62f + Hh) * 0.5f, type == Type.Van ? -L * 0.08f : -L * 0.05f); b2.size = new Vector3(Wd - 0.15f, Hh - ground - 0.62f, cabLen); b2.sharedMaterial = pm;
            rb.centerOfMass = new Vector3(0, S.cogH, type == Type.Van ? -0.2f : 0.1f);
        }
        // suspension: corner mass m/4, k = m (2 pi f)^2, damping ratio 0.3 (comfortable road car)
        float mc = S.mass / 4f, w = 2f * Mathf.PI * S.freq;
        k = mc * w * w; c = 2f * 0.32f * Mathf.Sqrt(k * mc); arb = k * 0.6f;
        float fz = S.wheelbase * 0.5f, hx = S.track * 0.5f;
        for (int i = 0; i < 4; i++)
        {
            bool front = i < 2, left = i % 2 == 0;
            W[i] = new Wheel { local = new Vector3(left ? -hx : hx, S.r + RestLen() * 0.5f, front ? fz : -fz), front = front, left = left, drive = front ? S.fwd : S.rwd };
            if (model != null) { W[i].local.x = model.hubs[i].x; W[i].local.z = model.hubs[i].z; } else W[i].local.z += S.hubShift;
        }
        if (model != null) BuildModel(); else if (type == Type.Tank || type == Type.IFV) { tank = Tank.Build(this, pm, out headMat, out tailMat, owned); for (int i = 0; i < 4; i++) { W[i].pivot = tank.idle; W[i].visual = tank.idle; } headL = MakeHeadlight(-1.38f, 1.42f, S.L * 0.5f); headR = MakeHeadlight(1.38f, 1.42f, S.L * 0.5f); }
        else if (type >= Type.Ambulance) BuildHeavy(pm); else if (IsBus(type)) { bus = BusModel.Build(this, Sag(), pm, out headMat, out tailMat, owned); for (int i = 0; i < 4; i++) { W[i].pivot = bus.pivots[i]; W[i].visual = bus.spins[i]; } headL = MakeHeadlight(-0.95f, Sag() + 0.72f, 6f); headR = MakeHeadlight(0.95f, Sag() + 0.72f, 6f); }
        else BuildBody();
        var voice = EngineVoice.Attach(this); if (type == Type.Ambulance) voice.call = EngineVoice.Call.Ambulance; else if (type == Type.FireEngine) voice.call = EngineVoice.Call.Fire;   // engine, tyres, siren (Life/SoundCars): it reads rpm, throttle, speed and slip from here
        All.Add(this);
    }
    float RestLen() => restLen;
    float Sag() => 9.81f / Mathf.Pow(2f * Mathf.PI * S.freq, 2f);

    // ---------- the look from a real car's 3D model ----------
    [System.NonSerialized] public CarModel model;
    readonly List<Material> headMats = new List<Material>(), tailMats = new List<Material>();
    static readonly string[] HEAD = { "head", "front_light", "ledfront", "farol", "foglight", "frontlight" }, TAIL = { "tail", "tailight", "rear_light", "ledrear", "lanterna", "rearlamp", "vidro_vermelho", "revlight" };
    // which of a model's materials are the paint (1), head lamps (2) and tail lamps (4): read from their names once per model
    static readonly Dictionary<CarModel, Dictionary<Material, int>> lampKinds = new Dictionary<CarModel, Dictionary<Material, int>>();
    static int Kind(CarModel cm, Material m)
    {
        if (!lampKinds.TryGetValue(cm, out var d)) lampKinds[cm] = d = new Dictionary<Material, int>();
        if (!d.TryGetValue(m, out int k)) { string n = m.name; d[m] = k = (n == cm.paintMaterial ? 1 : 0) | (Has(n, HEAD) ? 2 : 0) | (Has(n, TAIL) ? 4 : 0); }
        return k;
    }
    public static int LampKind(CarModel cm, Material m) => Kind(cm, m);
    // how a car is drawn: 0 not at all (behind a building), 1 the far version, 2 and up the real one, as fine as its distance deserves (a scanned body has up to 1.9 million triangles)
    Material farMat; MeshRenderer farR; readonly List<(MeshRenderer r, int[] tris)> nearParts = new List<(MeshRenderer, int[])>(); int shown = 5; readonly List<Renderer> crew = new List<Renderer>();
    static readonly Dictionary<Mesh, int[]> levels = new Dictionary<Mesh, int[]>();
    static int[] Levels(Mesh m) { if (levels.TryGetValue(m, out var t)) return t; t = new int[Mathf.Max(1, m.lodCount)]; for (int s = 0; s < m.subMeshCount; s++) for (int l = 0; l < t.Length; l++) t[l] += (int)(m.lodCount > 1 ? m.GetLod(s, l).indexCount : m.GetIndexCount(s)) / 3; return levels[m] = t; }
    static readonly int[] budget = { 0, 0, 40000, 110000, 220000 };
    public void Show(float dist, bool hidden)
    {
        if (bus) { bus.Show(dist, hidden, driver); return; } if (tank) { tank.Show(dist, hidden); return; } if (heavy) { heavy.Show(dist, hidden, driver); return; } if (!farR) return; int want = hidden ? 0 : dist > (shown == 1 ? 26f : 28f) ? 1 : dist > (shown == 2 ? 13f : 15f) ? 2 : dist > (shown == 3 ? 5f : 6f) || PlayerDriving ? 3 : 4;
        if (driver && !driver.IsPlayer) driver.Unseen = want < 2;
        if (want == 1 && crew.Count == 0 && driver) { foreach (var r in driver.GetComponentsInChildren<Renderer>()) { r.forceRenderingOff = true; crew.Add(r); } }   // the far version has dark panes
        if (want == shown && (want > 1 || driver)) return; if ((want > 1 || !driver) && crew.Count > 0) { foreach (var r in crew) if (r) r.forceRenderingOff = false; crew.Clear(); }
        if (want == shown) return; if (want == 0 && driver && crew.Count == 0) foreach (var r in driver.GetComponentsInChildren<Renderer>()) { r.forceRenderingOff = true; crew.Add(r); }
        if (want > 1 && shown < 2) PlaceWheels(); shown = want; farR.enabled = want == 1;
        foreach (var (r, t) in nearParts) { if (!r) continue; r.forceRenderingOff = want < 2; if (want < 2 || t.Length < 2) continue; int max = r.name.StartsWith("wheel") ? budget[want] / 22 : budget[want], l = 0; while (l < t.Length - 1 && t[l] > max) l++; r.forceMeshLod = (short)l; }
    }
    void BuildHeavy(PhysicsMaterial pm)
    {
        heavy = HeavyModel.Build(this, Sag(), pm, out headMat, out tailMat, out barRed, out barBlue, owned); for (int i = 0; i < 4; i++) { W[i].pivot = heavy.pivots[i]; W[i].visual = heavy.spins[i]; }
        headL = MakeHeadlight(-S.W * 0.5f + 0.32f, Sag() + heavy.lampY, S.L * 0.5f); headR = MakeHeadlight(S.W * 0.5f - 0.32f, Sag() + heavy.lampY, S.L * 0.5f); if (!barRed) return;
        barLight = new GameObject("bar").AddComponent<Light>(); barLight.transform.SetParent(transform, false); barLight.transform.localPosition = new Vector3(0f, Sag() + S.H + 0.45f, S.L * 0.3f); barLight.type = LightType.Point; barLight.range = 18f; barLight.intensity = 0f; barLight.shadows = LightShadows.None; barLight.enabled = false;
    }
    static bool Has(string n, string[] keys) { n = n.ToLowerInvariant().Replace("detail", ""); foreach (var k in keys) if (n.Contains(k)) return true; return false; }
    void BuildModel()
    {
        using var span = Hitch.Span("new car");
        float sag = Sag(), Hh = S.H, Wd = S.W, f = S.L / 2f;
        var inst = Instantiate(model.gameObject, transform, false); inst.name = "body";
        Destroy(inst.GetComponent<CarModel>());
        inst.transform.localPosition = new Vector3(0, sag, 0);
        // per-car copies of the paint and lamp materials (paint colour varies; lamps light up)
        var copies = new Dictionary<Material, Material>();
        foreach (var r in inst.GetComponentsInChildren<MeshRenderer>())
        {
            var ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                var m = ms[i]; if (m == null) continue;
                int kind = Kind(model, m); if (kind == 0) continue;
                bool isPaint = (kind & 1) != 0, isHead = (kind & 2) != 0, isTail = (kind & 4) != 0;
                if (!copies.TryGetValue(m, out var c))
                {
                    c = new Material(m); copies[m] = c; owned.Add(c);
                    if (isPaint && c.HasProperty("baseColorFactor")) c.SetColor("baseColorFactor", paint);
                    if (isPaint && c.HasFloat("roughnessFactor")) { c.SetFloat("roughnessFactor", 0.16f); c.SetFloat("metallicFactor", 0.25f); }   // clear-coated paint
                    if (isHead) headMats.Add(c); else if (isTail) tailMats.Add(c);
                }
                ms[i] = c;
            }
            r.sharedMaterials = ms;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        // the shadow: one plain, coarse mesh for body and wheels (the detailed ones drew two million triangles a frame into the shadow maps)
        var low = Resources.Load<Mesh>("Cars/" + model.name + "/shadow");
        if (low)
        {
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var cast = GameKit.Render(inst.transform, "shadow", low, GameKit.Mat(Color.white, key: "carshadow")); cast.GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_Cull", 0f); cast.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        }
        // seen from afar: one piece of some thousand triangles with its colours in the corners
        var afar = Resources.Load<Mesh>("Cars/" + model.name + "/far"); var fs = Shader.Find("FreeRoam/CarFar");
        if (afar && fs) { farMat = new Material(fs); farMat.SetColor("_Paint", paint); owned.Add(farMat); farR = GameKit.Render(inst.transform, "far", afar, farMat, false).GetComponent<MeshRenderer>(); farR.enabled = false; }
        // wheels: each one hangs from a pivot that steers and rises with the suspension; the tyre and rim spin inside it
        for (int i = 0; i < 4; i++)
        {
            var w = W[i];
            w.pivot = new GameObject("wheel").transform; w.pivot.SetParent(transform, false); w.pivot.localPosition = new Vector3(w.local.x, S.r + sag, w.local.z);
            var mesh = inst.transform.Find("wheel" + i);
            w.visual = new GameObject("spin").transform; w.visual.SetParent(w.pivot, false);
            if (mesh) { mesh.SetParent(w.visual, false); mesh.localPosition = Vector3.zero; mesh.localRotation = Quaternion.identity; }
        }
        foreach (var r in inst.GetComponentsInChildren<MeshRenderer>()) if (r != farR && r.name != "shadow") nearParts.Add((r, Levels(r.GetComponent<MeshFilter>().sharedMesh))); for (int i = 0; i < 4; i++) foreach (var r in W[i].visual.GetComponentsInChildren<MeshRenderer>()) nearParts.Add((r, Levels(r.GetComponent<MeshFilter>().sharedMesh)));
        headMat = tailMat = null;   // the model's own lamp materials glow instead
        if (type == Type.Police)
        {
            // a roof light bar, as on Singapore Police Force patrol cars
            barRed = GameKit.Glow(new Color(0.5f, 0.05f, 0.05f), Color.black); barBlue = GameKit.Glow(new Color(0.05f, 0.1f, 0.5f), Color.black);
            var vis = new GameObject("lightbar").transform; vis.SetParent(transform, false);
            float roof = sag + Hh - 0.02f, z = model.hubs[2].z + S.wheelbase * 0.38f;
            var bse = new GameKit.MB(); bse.Box(new Vector3(-0.62f, roof, z - 0.14f), new Vector3(0.62f, roof + 0.05f, z + 0.14f));
            GameKit.Render(vis, "barBase", bse.ToMesh("barBase"), GameKit.Mat(new Color(0.08f, 0.08f, 0.09f), 0.4f, key: "barbase"));
            var r1 = new GameKit.MB(); r1.Box(new Vector3(-0.6f, roof + 0.05f, z - 0.12f), new Vector3(-0.02f, roof + 0.13f, z + 0.12f));
            var r2 = new GameKit.MB(); r2.Box(new Vector3(0.02f, roof + 0.05f, z - 0.12f), new Vector3(0.6f, roof + 0.13f, z + 0.12f));
            GameKit.Render(vis, "barR", r1.ToMesh("barR"), barRed, false); GameKit.Render(vis, "barB", r2.ToMesh("barB"), barBlue, false);
            barLight = new GameObject("bar").AddComponent<Light>(); barLight.transform.SetParent(transform, false); barLight.transform.localPosition = new Vector3(0, roof + 0.4f, z); barLight.type = LightType.Point; barLight.range = 18f; barLight.intensity = 0f;
        }
        if (type == Type.Taxi)
        {
            float roof = sag + Hh - 0.02f, z = model.hubs[2].z + S.wheelbase * 0.35f;
            var vis = new GameObject("taxisign").transform; vis.SetParent(transform, false);
            var sign = new GameKit.MB(); sign.Box(new Vector3(-0.3f, roof, z - 0.12f), new Vector3(0.3f, roof + 0.17f, z + 0.12f));
            GameKit.Render(vis, "taxisign", sign.ToMesh("taxisign"), GameKit.Glow(new Color(0.9f, 0.9f, 0.85f), new Color(1f, 0.6f, 0.1f) * 0.6f), false);
        }
        foreach (var vn in new[] { "lightbar", "taxisign" })
        {
            var vt = transform.Find(vn); if (vt == null) continue;
            foreach (var mf in vt.GetComponentsInChildren<MeshFilter>()) { owned.Add(mf.sharedMesh); var mm = mf.GetComponent<MeshRenderer>().sharedMaterial; if (mf.name != "barBase") owned.Add(mm); if (vn == "taxisign") signMat = mm; }
        }
        headL = MakeHeadlight(-Wd / 2 + 0.3f, sag + 0.68f, f); headR = MakeHeadlight(Wd / 2 - 0.3f, sag + 0.68f, f);
    }
    static readonly int idGlow = Shader.PropertyToID("emissiveFactor"), idEmission = Shader.PropertyToID("_EmissionColor");
    void SetLamps(List<Material> ms, Color c) { foreach (var m in ms) if (m.HasProperty(idGlow)) m.SetColor(idGlow, c); }

    // ---------- the look: side profile of the body extruded across the width, glasshouse, bumpers, lamps, plates, wheels ----------
    void BuildBody()
    {
        float L = S.L, Wd = S.W, Hh = S.H, g = S.r * 0.95f, f = L / 2f, b = -L / 2f;
        var paintM = GameKit.Mat(paint, type == Type.Taxi || type == Type.Van ? 0.6f : 0.82f, 0.45f, key: "paint" + paint);
        if (carGlass == null) carGlass = GameKit.Transparent(new Color(0.08f, 0.1f, 0.12f, 0.42f), 0.97f);   // tinted laminated glass: you see the people inside
        var glass = carGlass;
        var trim = GameKit.Mat(new Color(0.06f, 0.06f, 0.065f), 0.35f, key: "trim");
        var chrome = GameKit.Mat(new Color(0.7f, 0.7f, 0.72f), 0.9f, 1f, key: "chrome");
        headMat = GameKit.Glow(new Color(0.9f, 0.9f, 0.9f), Color.black); tailMat = GameKit.Glow(new Color(0.5f, 0.02f, 0.02f), Color.black);
        var body = new GameKit.MB(); var gl = new GameKit.MB(); var tr = new GameKit.MB();
        float belt = g + 0.62f;
        Vector2[] lower, cabin;
        if (type == Type.Van)
        {
            var lp = new List<Vector2> { new Vector2(b, g) };
            Arch(lp, -S.wheelbase / 2f, g); Arch(lp, S.wheelbase / 2f, g);
            lp.AddRange(new[] { new Vector2(f - 0.1f, g), new Vector2(f, g + 0.2f), new Vector2(f, belt), new Vector2(f - 0.5f, belt + 0.2f), new Vector2(b, belt + 0.2f) });
            lower = lp.ToArray();
            cabin = new[] { new Vector2(f - 0.5f, belt + 0.2f), new Vector2(f - 1.2f, Hh), new Vector2(b, Hh), new Vector2(b, belt + 0.2f) };
            body.Profile(cabin, Wd - 0.04f, 0.04f);   // a van's load box is painted metal, glass only at the front
            gl.Profile(new[] { new Vector2(f - 0.52f, belt + 0.22f), new Vector2(f - 1.18f, Hh - 0.05f), new Vector2(f - 1.6f, Hh - 0.05f), new Vector2(f - 1.6f, belt + 0.22f) }, Wd - 0.02f, 0.04f);
        }
        else
        {
            float hood = type == Type.Sports ? 1.3f : type == Type.SUV ? 1.1f : 1.0f, trunk = type == Type.Hatch ? 0.15f : type == Type.SUV ? 0.15f : 0.8f;
            float noseY = type == Type.SUV ? belt - 0.05f : belt - 0.12f;
            var lp = new List<Vector2> { new Vector2(b + 0.05f, g) };
            Arch(lp, -S.wheelbase / 2f, g); Arch(lp, S.wheelbase / 2f, g);
            lp.AddRange(new[] { new Vector2(f - 0.1f, g), new Vector2(f, g + 0.18f), new Vector2(f, noseY), new Vector2(f - hood * 0.3f, belt), new Vector2(f - hood, belt + 0.06f), new Vector2(b + trunk, belt + 0.08f), new Vector2(b, belt) });
            lower = lp.ToArray();
            float roofF = f - hood - (type == Type.Sports ? 0.95f : 0.75f), roofB = b + trunk + (type == Type.Hatch || type == Type.SUV ? 0.08f : 0.55f);
            cabin = new[] { new Vector2(f - hood, belt + 0.06f), new Vector2(roofF, Hh), new Vector2(roofB, Hh), new Vector2(b + trunk, belt + 0.08f) };
            gl.Profile(cabin, Wd - 0.12f, 0.16f);
            // roof skin and pillars in body colour
            body.Box(new Vector3(-(Wd - 0.12f) / 2f + 0.15f, Hh - 0.06f, roofB + 0.08f), new Vector3((Wd - 0.12f) / 2f - 0.15f, Hh + 0.025f, roofF - 0.08f));
            float bz = (roofF + roofB) * 0.5f;
            foreach (float sx in new[] { -1f, 1f }) body.Box(new Vector3(sx * ((Wd - 0.12f) / 2f - 0.1f) - 0.04f, belt, bz - 0.06f), new Vector3(sx * ((Wd - 0.12f) / 2f - 0.1f) + 0.04f, Hh, bz + 0.06f));
        }
        body.Profile(lower, Wd, 0.06f);
        // bumpers, grille, sills, mirrors
        tr.Box(new Vector3(-Wd / 2 + 0.02f, g + 0.02f, f - 0.06f), new Vector3(Wd / 2 - 0.02f, g + 0.24f, f + 0.04f));
        tr.Box(new Vector3(-Wd / 2 + 0.02f, g + 0.02f, b - 0.04f), new Vector3(Wd / 2 - 0.02f, g + 0.24f, b + 0.06f));
        tr.Box(new Vector3(-0.35f, g + 0.3f, f - 0.02f), new Vector3(0.35f, g + 0.45f, f + 0.01f));
        foreach (float sx in new[] { -1f, 1f })
        {
            // door mirrors at the foot of the windscreen pillars, standing out from the body
            float mz = type == Type.Van ? f - 0.6f : f - (type == Type.Sports ? 1.3f : type == Type.SUV ? 1.1f : 1.0f) - 0.12f;
            tr.Box(new Vector3(sx > 0 ? Wd / 2 - 0.02f : -Wd / 2 - 0.18f, belt + 0.08f, mz), new Vector3(sx > 0 ? Wd / 2 + 0.18f : -Wd / 2 + 0.02f, belt + 0.22f, mz + 0.1f));
        }
        var lamps = new GameKit.MB(); var tails = new GameKit.MB(); var plates = new GameKit.MB(); var platesY = new GameKit.MB();
        foreach (float sx in new[] { -1f, 1f })
        {
            lamps.Box(new Vector3(sx * Wd / 2 - (sx > 0 ? 0.42f : -0.08f), g + 0.42f, f - 0.05f), new Vector3(sx * Wd / 2 - (sx > 0 ? 0.08f : -0.42f), g + 0.55f, f + 0.005f));
            tails.Box(new Vector3(sx * Wd / 2 - (sx > 0 ? 0.36f : -0.06f), g + 0.45f, b - 0.005f), new Vector3(sx * Wd / 2 - (sx > 0 ? 0.06f : -0.36f), g + 0.6f, b + 0.05f));
        }
        // number plates: white at the front, yellow at the back (Singapore)
        plates.Box(new Vector3(-0.26f, g + 0.12f, f + 0.04f), new Vector3(0.26f, g + 0.23f, f + 0.06f));
        platesY.Box(new Vector3(-0.26f, g + 0.3f, b - 0.06f), new Vector3(0.26f, g + 0.41f, b - 0.04f));
        var vis = new GameObject("body").transform; vis.SetParent(transform, false);
        GameKit.Render(vis, "paint", body.ToMesh("paint"), paintM);
        GameKit.Render(vis, "glass", gl.ToMesh("glass"), glass);
        GameKit.Render(vis, "trim", tr.ToMesh("trim"), trim);
        GameKit.Render(vis, "head", lamps.ToMesh("head"), headMat, false);
        GameKit.Render(vis, "tail", tails.ToMesh("tail"), tailMat, false);
        GameKit.Render(vis, "plateF", plates.ToMesh("plate"), GameKit.Mat(new Color(0.92f, 0.92f, 0.9f), 0.5f, key: "plateW"), false);
        GameKit.Render(vis, "plateR", platesY.ToMesh("plateY"), GameKit.Mat(new Color(0.95f, 0.8f, 0.1f), 0.5f, key: "plateY"), false);
        if (type == Type.Police)
        {
            var stripe = new GameKit.MB(); foreach (float sx in new[] { -1f, 1f }) stripe.Box(new Vector3(sx * Wd / 2 - 0.01f - (sx > 0 ? 0.0f : 0.0f), g + 0.35f, b + 0.3f), new Vector3(sx * Wd / 2 + 0.01f, g + 0.5f, f - 0.3f));
            GameKit.Render(vis, "stripe", stripe.ToMesh("stripe"), GameKit.Mat(new Color(0.1f, 0.2f, 0.6f), 0.6f, key: "polstripe"));
            barRed = GameKit.Glow(new Color(0.5f, 0.05f, 0.05f), Color.black); barBlue = GameKit.Glow(new Color(0.05f, 0.1f, 0.5f), Color.black);
            var r1 = new GameKit.MB(); r1.Box(new Vector3(-0.6f, Hh, -0.15f), new Vector3(-0.02f, Hh + 0.1f, 0.1f));
            var r2 = new GameKit.MB(); r2.Box(new Vector3(0.02f, Hh, -0.15f), new Vector3(0.6f, Hh + 0.1f, 0.1f));
            GameKit.Render(vis, "barR", r1.ToMesh("barR"), barRed, false); GameKit.Render(vis, "barB", r2.ToMesh("barB"), barBlue, false);
            barLight = new GameObject("bar").AddComponent<Light>(); barLight.transform.SetParent(transform, false); barLight.transform.localPosition = new Vector3(0, Hh + 0.3f, 0); barLight.type = LightType.Point; barLight.range = 18f; barLight.intensity = 0f;
        }
        if (type == Type.Taxi)
        {
            var sign = new GameKit.MB(); sign.Box(new Vector3(-0.25f, Hh, -0.3f), new Vector3(0.25f, Hh + 0.16f, -0.1f));
            GameKit.Render(vis, "taxisign", sign.ToMesh("taxisign"), GameKit.Glow(new Color(0.9f, 0.9f, 0.85f), new Color(1f, 0.6f, 0.1f) * 0.6f), false);
        }
        // wheels: tyre (black rubber) with an alloy rim; the pivot steers, the visual spins
        var tyre = new GameKit.MB(); tyre.Cylinder(new Vector3(-0.1f, 0, 0), new Vector3(0.1f, 0, 0), S.r, S.r, 18);
        var rim = new GameKit.MB(); rim.Cylinder(new Vector3(-0.105f, 0, 0), new Vector3(0.105f, 0, 0), S.r * 0.62f, S.r * 0.62f, 10);
        for (int s2 = 0; s2 < 5; s2++) { float a = s2 * Mathf.PI * 2f / 5f; rim.Box(new Vector3(0.09f, -0.02f, -0.02f), new Vector3(0.11f, 0.02f, S.r * 0.6f), 1, 1, true, true, 0f, Matrix4x4.Rotate(Quaternion.Euler(a * Mathf.Rad2Deg, 0, 0))); }
        var tyreMesh = tyre.ToMesh("tyre"); var rimMesh = rim.ToMesh("rim");
        var tyreM = GameKit.Mat(new Color(0.04f, 0.04f, 0.045f), 0.2f, key: "tyre");
        foreach (var w in W)
        {
            w.pivot = new GameObject("wheel").transform; w.pivot.SetParent(transform, false); w.pivot.localPosition = new Vector3(w.local.x, S.r, w.local.z);
            w.visual = new GameObject("spin").transform; w.visual.SetParent(w.pivot, false);
            GameKit.Render(w.visual, "tyre", tyreMesh, tyreM);
            var rr = GameKit.Render(w.visual, "rim", rimMesh, chrome); if (!w.left) { } else rr.transform.localScale = new Vector3(-1, 1, 1);
        }
        headL = MakeHeadlight(-Wd / 2 + 0.3f, g + 0.48f, f); headR = MakeHeadlight(Wd / 2 - 0.3f, g + 0.48f, f);
        foreach (var mf in vis.GetComponentsInChildren<MeshFilter>()) { owned.Add(mf.sharedMesh); if (mf.name == "taxisign") { signMat = mf.GetComponent<MeshRenderer>().sharedMaterial; owned.Add(signMat); } }
        owned.Add(tyreMesh); owned.Add(rimMesh); owned.Add(headMat); owned.Add(tailMat); if (barRed) { owned.Add(barRed); owned.Add(barBlue); }
    }
    // a wheel arch cut into the bottom edge of the body: a half circle 6 cm clear of the tyre, centred on the axle
    void Arch(List<Vector2> pts, float axleZ, float g)
    {
        float R = S.r + 0.06f, cy = S.r * 0.98f + 0.02f;
        float a0 = Mathf.Asin(Mathf.Clamp((g - cy) / R, -1f, 1f));
        for (int i = 0; i <= 10; i++)
        {
            float a = Mathf.Lerp(Mathf.PI - a0, a0, i / 10f);
            pts.Add(new Vector2(axleZ + Mathf.Cos(a) * R, Mathf.Max(g, cy + Mathf.Sin(a) * R)));
        }
    }

    Light MakeHeadlight(float x, float y, float z)
    {
        var l = new GameObject("headlight").AddComponent<Light>(); l.transform.SetParent(transform, false);
        l.transform.localPosition = new Vector3(x, y, z + 0.1f); l.transform.localRotation = Quaternion.Euler(4f, 0, 0);
        l.type = LightType.Spot; l.spotAngle = 60f; l.innerSpotAngle = 25f; l.range = 45f; l.intensity = 0f; l.color = Mathf.CorrelatedColorTemperatureToRGB(5500f).gamma; l.shadows = LightShadows.None;
        l.enabled = false;
        return l;
    }

    // ---------- led along its way ----------
    // A bus on its route is not a matter of tyres and springs: it follows its driver's line exactly (rear axle first, so it cuts corners as a long vehicle does) and nothing pushes it off. The moment somebody else takes the wheel it is an ordinary vehicle again.
    public bool Kinematic { get; private set; } Vector3 atNow, atWas; float yawNow, yawWas, glide, glideSteer, turnRate;
    public Vector3 Velocity => Kinematic ? Quaternion.Euler(0f, yawNow, 0f) * Vector3.forward * glide : rb ? rb.linearVelocity : Vector3.zero;
    public Vector3 Place => Kinematic ? atNow : transform.position; public Vector3 Ahead => Kinematic ? Quaternion.Euler(0f, yawNow, 0f) * Vector3.forward : transform.forward;   // where the physics has it (a led vehicle is drawn between two steps)
    public void Lead(bool on)
    {
        if (on == Kinematic || !rb) return; Vector3 was = Velocity; Kinematic = on;
        if (on) { rb.interpolation = RigidbodyInterpolation.None; rb.collisionDetectionMode = CollisionDetectionMode.Discrete; rb.isKinematic = true; atNow = atWas = new Vector3(transform.position.x, -Sag(), transform.position.z); yawNow = yawWas = transform.eulerAngles.y; glide = was.magnitude; glideSteer = 0f; transform.SetPositionAndRotation(atNow, Quaternion.Euler(0f, yawNow, 0f)); gear = 1; foreach (var w in W) { w.grounded = true; w.compression = Sag() / RestLen(); } }
        else { transform.SetPositionAndRotation(atNow, Quaternion.Euler(0f, yawNow, 0f)); rb.isKinematic = false; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.linearVelocity = Quaternion.Euler(0f, yawNow, 0f) * Vector3.forward * glide; }
    }
    // one physics step along the way: speed in m/s, front wheels in degrees
    public void Glide(float speed, float steerDeg, float dt)
    {
        if (!Kinematic) return; atWas = atNow; yawWas = yawNow; float was = glide; glide = speed; glideSteer = Mathf.MoveTowards(glideSteer, Mathf.Clamp(steerDeg, -S.maxSteerDeg, S.maxSteerDeg), 60f * dt); float half = S.wheelbase * 0.5f;
        Vector3 f = Quaternion.Euler(0f, yawNow, 0f) * Vector3.forward, rear = atNow - f * half + f * speed * dt; yawNow += speed / S.wheelbase * Mathf.Tan(glideSteer * Mathf.Deg2Rad) * Mathf.Rad2Deg * dt; atNow = rear + Quaternion.Euler(0f, yawNow, 0f) * Vector3.forward * half;
        float a = (speed - was) / dt; thr = Mathf.Clamp01(a * 0.4f + (speed > 1f ? 0.15f : 0f)); brk = a < -0.4f ? 0.5f : speed < 0.1f ? 0.4f : 0f; rpm = Mathf.Lerp(rpm, 700f + Mathf.Repeat(Mathf.Abs(speed) * 0.24f, 1f) * 900f * Mathf.Clamp01(Mathf.Abs(speed)), dt * 5f);
        for (int i = 0; i < 4; i++) { W[i].spin = speed / S.r; W[i].steer = i < 2 ? glideSteer : 0f; }
        PedestrianContact(dt);
    }
    // put a led vehicle (or the player's taxi) somewhere else at once
    public void PutAt(Vector3 at, float yaw, float speed = 0f)
    {
        at.y = Kinematic ? -Sag() : at.y; atNow = atWas = at; yawNow = yawWas = yaw; glide = speed; transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f)); if (Kinematic) return;
        rb.position = at; rb.rotation = Quaternion.Euler(0f, yaw, 0f); rb.linearVelocity = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * speed; rb.angularVelocity = Vector3.zero;
    }
    void Update()
    {
        if (!Kinematic) return; float k = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime); transform.SetPositionAndRotation(Vector3.Lerp(atWas, atNow, k), Quaternion.Euler(0f, Mathf.LerpAngle(yawWas, yawNow, k), 0f)); Rides.Moved(transform);
    }

    // ---------- physics ----------
    void FixedUpdate()
    {
        if (rb == null) return; if (Crushed) { Resting = rb.IsSleeping(); return; }
        if (Kinematic) { if (!PlayerDriving && !Wrecked && ai) return; Lead(false); }
        // a car left standing sleeps (parked cars ran the whole tyre model a hundred times a second); a push, a shot, a blast or a driver wakes it
        bool nobody = !PlayerDriving && (driver == null || driver.Dead) && (ai == null || !ai.enabled);
        Resting = nobody && rb.IsSleeping(); if (Resting) return;
        using var span = Hitch.Span("cars");
        float dt = Time.fixedDeltaTime; if (tank) { tank.Step(dt); PedestrianContact(dt); Settle(nobody, dt); return; }
        float mu = Mathf.Lerp(1.0f, 0.7f, DayNight.Wetness), mu0 = mu;   // tyre-road friction: ~1.0 dry asphalt, ~0.7 wet
        if (Wrecked) { throttle = 0f; }
        steerSmooth = Mathf.MoveTowards(steerSmooth, steer, dt * (PlayerDriving ? 3.5f : 2.5f));
        float v = rb.linearVelocity.magnitude;
        // a steering wheel limited by speed (drivers turn less at speed; a keyboard needs this to be drivable)
        float maxSteer = S.maxSteerDeg / (1f + v * v / 600f);
        float steerDeg = steerSmooth * maxSteer;
        // Ackermann: the inner front wheel turns more
        if (Mathf.Abs(steerDeg) > 0.01f)
        {
            float R = S.wheelbase / Mathf.Tan(Mathf.Abs(steerDeg) * Mathf.Deg2Rad);
            float inner = Mathf.Atan(S.wheelbase / (R - S.track / 2f)) * Mathf.Rad2Deg, outer = Mathf.Atan(S.wheelbase / (R + S.track / 2f)) * Mathf.Rad2Deg;
            bool right = steerDeg > 0f;
            W[0].steer = (right ? outer : inner) * Mathf.Sign(steerDeg); W[1].steer = (right ? inner : outer) * Mathf.Sign(steerDeg);
        }
        else W[0].steer = W[1].steer = 0f;

        // --- suspension ---
        float rest = RestLen();
        for (int i = 0; i < 4; i++)
        {
            var w = W[i];
            Vector3 top = transform.TransformPoint(new Vector3(w.local.x, S.r + rest, w.local.z));
            float r = w.flat ? S.r * 0.75f : S.r;
            w.lastCompression = w.compression;
            w.grounded = Physics.SphereCast(top + transform.up * 0.05f, 0.08f, -transform.up, out w.hit, rest + r - 0.08f + 0.05f, ~((1 << Human.LAYER) | (1 << Human.RAGDOLL)), QueryTriggerInteraction.Ignore)
                         && w.hit.rigidbody != rb;
            if (w.grounded) { float len = w.hit.distance - 0.05f + 0.08f - r; w.compression = Mathf.Clamp01(1f - len / rest); }
            else w.compression = 0f;
        }
        // anti-roll: the difference of compression across an axle transfers force between the two sides
        for (int ax = 0; ax < 2; ax++)
        {
            var a = W[ax * 2]; var b2 = W[ax * 2 + 1];
            float d = (a.compression - b2.compression) * rest * arb;
            // the bar lifts the body on the more compressed side and pulls it down on the other: it resists roll
            if (a.grounded) rb.AddForceAtPosition(transform.up * d, a.hit.point);
            if (b2.grounded) rb.AddForceAtPosition(transform.up * -d, b2.hit.point);
        }
        // --- engine and gearbox ---
        float driven = 0f; int nd = 0;
        foreach (var w in W) if (w.drive) { driven += Vector3.Dot(rb.GetPointVelocity(transform.TransformPoint(w.local)), transform.forward); nd++; }
        float wheelV = nd > 0 ? driven / nd : 0f;
        float vf = Vector3.Dot(rb.linearVelocity, transform.forward);
        // reverse: hold the brake when (nearly) stopped
        if (PlayerDriving)
        {   // the player reverses by holding the brake once stopped
            if (gear > 0 && vf < 0.5f && brake > 0.1f && throttle < 0.05f && !Wrecked) gear = -1;
            if (gear < 0 && throttle > 0.1f && vf > -0.5f) gear = 1;
        }
        else if (Reverse != (gear < 0) && Mathf.Abs(vf) < 1f) gear = Reverse ? -1 : 1;
        float pedal = gear < 0 && PlayerDriving ? brake : throttle, brakePedal = gear < 0 && PlayerDriving ? throttle : brake;
        float ratio = gear < 0 ? (S.ev ? -1f : -3.2f) : S.gears[gear - 1];
        float wheelRpm = Mathf.Abs(wheelV) / S.r * Mathf.Abs(ratio) * S.final * 60f / (2f * Mathf.PI);
        float tcMul, engT;
        if (S.ev)
        {
            // electric motor: full torque from standstill up to the base speed, then constant power; regenerative braking off the pedal
            rpm = Mathf.Min(wheelRpm, S.redline);
            tcMul = 1f;
            float om = Mathf.Max(rpm, 1f) * 2f * Mathf.PI / 60f;
            engT = Wrecked ? 0f : Mathf.Min(S.Tpeak, S.Pmax / om) * pedal;
            if (pedal < 0.05f) engT = -S.Tpeak * 0.15f * Mathf.Clamp01(rpm / 1500f);
            if (rpm >= S.redline - 50f && pedal > 0f) engT = 0f;   // top speed limiter
        }
        else
        {
            // torque converter: the engine can run above the wheels' speed at low speed (stall ~2200 rpm), multiplying torque up to ~1.9x
            float stall = Mathf.Lerp(800f, 2400f, pedal);
            float targetRpm = Mathf.Max(wheelRpm, stall);
            rpm = Mathf.Lerp(rpm, Mathf.Clamp(targetRpm, 750f, S.redline), dt * 8f);
            float sr = Mathf.Clamp01(wheelRpm / Mathf.Max(rpm, 1f));
            tcMul = Mathf.Lerp(1.9f, 1f, Mathf.Clamp01(sr / 0.85f));
            float x = rpm / S.rpmPeak;
            float curve = x < 1f ? Mathf.Lerp(0.55f, 1f, Mathf.Sqrt(Mathf.Clamp01((rpm - 800f) / (S.rpmPeak - 800f)))) : Mathf.Lerp(1f, 0.72f, Mathf.Clamp01((rpm - S.rpmPeak) / (S.redline - S.rpmPeak)));
            engT = Wrecked ? 0f : S.Tpeak * curve * pedal;
            if (pedal < 0.05f) engT = -S.Tpeak * 0.12f * (rpm / S.redline);     // engine braking
            if (rpm >= S.redline - 50f && pedal > 0f) engT = 0f;                  // rev limiter
        }
        bool shifting = Time.time < shiftUntil;
        if (shifting) engT = 0f;
        float wheelTorque = engT * Mathf.Abs(ratio) * S.final * tcMul * 0.88f * Mathf.Sign(ratio) * (engT > 0f ? tcs : 1f);   // 88% driveline efficiency; traction control trims it
        if (!S.noTCS && engT > 0f)
        {
            // traction control (closed-loop on wheel speed in real cars): drive force held near 85% of what the driven tyres can grip,
            // which keeps the slip near the peak of the tyre curve and leaves grip for steering
            float grip = 0f; foreach (var w in W) if (w.drive && w.grounded) grip += mu0 * w.load;
            float cap = grip * 0.85f * S.r;
            if (Mathf.Abs(wheelTorque) > cap) wheelTorque = Mathf.Sign(wheelTorque) * cap;
        }
        // automatic shift points: light throttle upshifts early (economy), full throttle near the redline
        if (gear > 0 && !shifting)
        {
            float up = Mathf.Lerp(2300f, S.redline * 0.93f, pedal), down = up * 0.42f;
            if (wheelRpm > up && gear < S.gears.Length) { gear++; shiftUntil = Time.time + 0.25f; }
            else if (gear > 1 && wheelRpm < down * (S.gears[gear - 1] / S.gears[gear - 2]) * 1.6f && wheelRpm < 1400f) { gear--; shiftUntil = Time.time + 0.2f; }
        }

        // --- tyres ---
        float maxSlip = 0f;
        float brakeT = S.mass * 9.81f * 1.05f * S.r;   // total service-brake torque able to lock all four wheels on dry road
        for (int i = 0; i < 4; i++)
        {
            var w = W[i];
            if (!w.grounded) { w.spin = Mathf.Lerp(w.spin, 0f, dt * 0.5f); continue; }
            Vector3 cp = w.hit.point;
            float comp = w.compression * rest, vel = (w.compression - w.lastCompression) * rest / dt;
            float Fs = Mathf.Max(0f, k * comp + c * vel);
            w.load = Fs;
            rb.AddForceAtPosition(w.hit.normal * Fs, cp);
            Quaternion steerQ = Quaternion.AngleAxis(w.front ? w.steer : 0f, transform.up);
            Vector3 fwd = Vector3.ProjectOnPlane(steerQ * transform.forward, w.hit.normal).normalized, side = Vector3.Cross(w.hit.normal, fwd);
            Vector3 pv = rb.GetPointVelocity(cp);
            if (w.hit.rigidbody) pv -= w.hit.rigidbody.GetPointVelocity(cp);
            float vx = Vector3.Dot(pv, fwd), vy = Vector3.Dot(pv, side);
            float fmax = mu * Fs * (w.flat ? 0.5f : 1f);
            // longitudinal: drive torque, brakes, rolling resistance
            float Fx = w.drive ? wheelTorque / nd / S.r : 0f;
            if (w.drive) demand = Mathf.Max(demand, Mathf.Abs(Fx) / Mathf.Max(fmax, 1f));
            float bt = brakePedal * brakeT * (w.front ? 0.65f : 0.35f) / 2f;     // front-biased brake balance
            bool locked = false;
            if (handbrake && !w.front) { locked = Mathf.Abs(vx) > 0.5f; Fx = 0f; }
            if (bt > 0f)
            {
                float bf = bt / S.r;
                // ABS keeps the wheel at the peak of the slip curve instead of locking it
                Fx -= Mathf.Sign(vx) * Mathf.Min(bf, fmax * 0.95f) * Mathf.Clamp01(Mathf.Abs(vx) * 2f);
            }
            Fx -= Mathf.Sign(vx) * 0.012f * Fs * Mathf.Clamp01(Mathf.Abs(vx));   // rolling resistance
            if (Mathf.Abs(vx) < 0.4f && Mathf.Abs(pedal) < 0.05f && (bt > 0f || handbrake || PlayerDriving == false && throttle == 0f)) Fx = -vx * S.mass / 4f / dt * 0.5f;   // static friction holds a stopped car
            float Fy;
            if (locked)
            {
                // a locked wheel slides: kinetic friction opposite to the contact's sliding velocity, about 0.75 of peak
                Vector3 slide = new Vector3(vx, vy, 0f); float sl = slide.magnitude;
                Fx = -vx / Mathf.Max(sl, 0.01f) * fmax * 0.75f; Fy = -vy / Mathf.Max(sl, 0.01f) * fmax * 0.75f;
                maxSlip = Mathf.Max(maxSlip, sl);
            }
            else
            {
                // lateral: magic formula on the slip angle; at walking speeds a damping term avoids the singularity at zero speed
                float alpha = Mathf.Atan2(vy, Mathf.Max(Mathf.Abs(vx), 0.5f));
                const float B = 9f, C = 1.65f, E = 0.3f;
                float mf = Mathf.Sin(C * Mathf.Atan(B * alpha - E * (B * alpha - Mathf.Atan(B * alpha))));
                Fy = -mf * fmax;
                float low = Mathf.Clamp01(1f - Mathf.Abs(vx) / 2f);
                Fy = Mathf.Lerp(Fy, Mathf.Clamp(-vy * S.mass / 4f / dt * 0.3f, -fmax, fmax), low);
                // friction circle: drive/brake and cornering share the same grip
                float tot = Mathf.Sqrt(Fx * Fx + Fy * Fy);
                if (tot > fmax) { float sc = fmax / tot; float slipLong = Mathf.Abs(Fx) * (1f - sc) / Mathf.Max(fmax, 1f); Fx *= sc; Fy *= sc; maxSlip = Mathf.Max(maxSlip, slipLong * 12f); }
                maxSlip = Mathf.Max(maxSlip, Mathf.Abs(vy) > 1.5f ? Mathf.Abs(alpha) * 15f : 0f);
            }
            w.slip = Mathf.Abs(Fy) / Mathf.Max(fmax, 1f);
            rb.AddForceAtPosition(fwd * Fx + side * Fy, cp);
            // wheel spin for the visual: rolling, or spinning up under too much torque, or stopped when locked
            float target = locked ? 0f : vx / S.r;
            if (w.drive && Mathf.Abs(wheelTorque / nd / S.r) > fmax * 1.05f && pedal > 0.5f) target += Mathf.Sign(wheelTorque) * 12f;
            w.spin = target;
        }
        MaxSlip = maxSlip;
        // traction control (standard on modern cars): cut engine torque while a driven wheel asks for more than the tyre can give
        tcs = demand > 0.95f ? Mathf.Max(0.2f, tcs - dt * 4f) : Mathf.Min(1f, tcs + dt * 1.5f);
        demand = 0f;
        // aerodynamic drag 1/2 rho CdA v^2 (opposite to the motion through the air)
        Vector3 air = rb.linearVelocity - Atmosphere.WindVec;
        rb.AddForce(-air * air.magnitude * 0.5f * Atmosphere.AirDensity * S.CdA);
        PedestrianContact(dt);
        Settle(nobody, dt);
        if (Time.time > trailT) { trailT = Time.time + 0.25f; trail[trailN % 12] = new Vector3(transform.position.x, transform.eulerAngles.y, transform.position.z); trailN++; }
    }

    void Settle(bool nobody, float dt) { still = nobody && rb.linearVelocity.sqrMagnitude < 0.0025f && rb.angularVelocity.sqrMagnitude < 0.0025f ? still + dt : 0f; if (still > 1f) { still = 0f; rb.Sleep(); } }

    // wheels where the suspension has them; not while the car is drawn from afar or not at all (its far version and its shadow have wheels of their own)
    void PlaceWheels()
    {
        float rest = RestLen(); foreach (var w in W)
        {
            float len = w.grounded ? (1f - w.compression) * rest : rest;
            w.pivot.localPosition = new Vector3(w.local.x, S.r + rest - len - (w.flat ? S.r * 0.25f : 0f), w.local.z); w.pivot.localRotation = Quaternion.Euler(0, w.front ? w.steer : 0f, 0); w.visual.localRotation = Quaternion.Euler(w.angle, 0, 0);
        }
    }
    void LateUpdate()
    {
        if (Resting && driver == null && Health >= 400f && !Burning && !SirenOn) { if (restDrawn) return; restDrawn = true; } else restDrawn = false;   // nothing moves or glows on a parked car: drawn once, then left alone
        if (tank) tank.Draw(Time.deltaTime); else if (!Crushed) { foreach (var w in W) w.angle = Mathf.Repeat(w.angle + w.spin * Mathf.Rad2Deg * Time.deltaTime, 360f); if (heavy ? heavy.Near : shown > 1) PlaceWheels(); }
        // lamps: headlights at dusk and night, brake lights brighten under braking
        bool night = DayNight.Night01 > 0.3f || DayNight.Rain01 > 0.6f;
        bool occupied = driver != null || PlayerDriving;
        bool braking = (gear > 0 ? brake : throttle) > 0.1f;
        if (Rider) occupied = true; int lamps = !occupied || Wrecked ? 0 : 1 | (night ? 2 : 0) | (braking ? 4 : 0); bool change = lamps != lampsWere; lampsWere = lamps;   // materials are written only when a lamp switches
        if (change && headMat) headMat.SetColor(idEmission, night && occupied && !Wrecked ? Color.white * 3f : Color.black);
        if (change && tailMat) tailMat.SetColor(idEmission, !occupied || Wrecked ? Color.black : new Color(1f, 0.05f, 0.03f) * (braking ? 5f : night ? 1.2f : 0f));
        if (change && model != null)
        {
            if (farMat) { farMat.SetColor("_Head", night && occupied && !Wrecked ? new Color(1f, 0.97f, 0.9f) * 6f : Color.black); farMat.SetColor("_Tail", !occupied || Wrecked ? Color.black : new Color(1f, 0.04f, 0.02f) * (braking ? 6f : night ? 1.5f : 0f)); }
            SetLamps(headMats, night && occupied && !Wrecked ? new Color(1f, 0.97f, 0.9f) * 6f : Color.black);
            SetLamps(tailMats, !occupied || Wrecked ? Color.black : new Color(1f, 0.04f, 0.02f) * (braking ? 6f : night ? 1.5f : 0f));
        }
        bool beams = night && occupied && !Wrecked && (PlayerDriving || Emergency || (GameKit.Cam && (transform.position - GameKit.Cam.transform.position).sqrMagnitude < 60f * 60f));
        headL.enabled = headR.enabled = beams; headL.intensity = headR.intensity = 18f;
        if (barRed)
        {
            float t = Time.time * 2.5f; bool red = Mathf.Repeat(t, 1f) < 0.5f;
            int bar = !SirenOn ? 0 : red ? 1 : 2;
            if (bar != barWas)
            {
                barWas = bar;
                barRed.SetColor(idEmission, SirenOn && red ? new Color(1f, 0.05f, 0.05f) * 8f : Color.black);
                barBlue.SetColor(idEmission, SirenOn && !red ? new Color(0.1f, 0.2f, 1f) * 8f : Color.black);
                barLight.enabled = SirenOn; barLight.intensity = SirenOn ? 5f : 0f; barLight.color = red ? Color.red : new Color(0.2f, 0.3f, 1f);
            }
        }
        // damage: steam and smoke from the engine bay, then fire
        if (Health < 400f && Random.value < Time.deltaTime * 10f) Effects.Smoke(transform.TransformPoint(0, S.H * 0.6f, S.L * 0.35f), rb.linearVelocity, Health < 150f ? 1.3f : 0.7f, Health < 150f ? new Color(0.12f, 0.12f, 0.12f, 0.7f) : new Color(0.7f, 0.7f, 0.7f, 0.4f));
        if (Burning)
        {
            for (int i = 0; i < 3; i++) Effects.Fire(transform.TransformPoint(Random.Range(-0.6f, 0.6f), S.H * 0.6f, S.L * 0.3f + Random.Range(-0.4f, 0.4f)), 1.2f);
            burnT += Time.deltaTime;
            Health -= Time.deltaTime * 4f;
            if (driver != null && !driver.IsPlayer) driver.Damage(Time.deltaTime * 10f, null);
            if (burnT > 25f && !exploded) Explode();
        }
    }
    bool exploded;

    // a fuel fire reaching the tank vents in a fireball; it injures people close by (blast and burns), it does not throw cars into the air
    public void Explode()
    {
        exploded = true; Wrecked = true;
        Effects.Explosion(transform.position + Vector3.up);
        Synth.At(Synth.Explosion(), transform.position, 1f, 1f, 10f, 2000f);
        bool mine = lastAttacker != null && lastAttacker.IsPlayer;   // the player shot it up: the deaths are the player's
        for (int i = Human.All.Count - 1; i >= 0; i--)
        {
            var h = Human.All[i]; if (!h || h.Dead || h.Seated && h.GetComponentInParent<Vehicle>() is Vehicle o && o != this && o.tank && !o.Wrecked) continue;   // (armour keeps it out)
            float d = Vector3.Distance(h.Center, transform.position);
            if (d < 7f) { h.Damage(220f * (1f - d / 7f), null); if (h.Dead && mine && !h.IsPlayer) Stats.Kill(h.IsCop); if (h.Dead) h.Ragdoll((h.Center - transform.position).normalized * 120f * (1f - d / 7f), h.Center); }
        }
        int nb = Physics.OverlapSphereNonAlloc(transform.position, 8f, blast);
        for (int i = 0; i < nb; i++)
        {
            var c = blast[i]; if (c.attachedRigidbody && c.attachedRigidbody != rb) c.attachedRigidbody.AddExplosionForce(c.attachedRigidbody.mass * 3f, transform.position, 8f, 0.5f, ForceMode.Impulse);
        }
        rb.AddForce(Vector3.up * S.mass * (S.mass > 5000f ? 0.4f : 2.5f), ForceMode.Impulse);
        foreach (var r in GetComponentsInChildren<Renderer>()) if (r.sharedMaterial && r.name == "paint") r.sharedMaterial = GameKit.Mat(new Color(0.08f, 0.07f, 0.06f), 0.1f, key: "burnt");
        Crime.Report(Crime.Kind.Explosion, transform.position, lastAttacker);
    }
    // hurt by an explosion or a shell (Blast). A car with nothing left goes up at once when the blow was a hard one, or burns first; armour lets little through
    public void Hurt(float dmg, Human by)
    {
        if (Crushed || exploded || dmg <= 0f) return; if (by != null) lastAttacker = by; if (rb.IsSleeping()) rb.WakeUp(); if (tank) dmg = tank.Through(dmg); Health -= dmg; if (Health > 0f) { if (Health < 150f && !tank && Random.value < 0.4f) Burning = true; return; }
        Wrecked = true; if (dmg > 320f && !tank) Explode(); else Burning = true;
    }
    // driven over by something of 30 or 60 tonnes: flat as far as its wheels and engine allow. False: too big for that
    public bool Crush(Human by)
    {
        if (Crushed) return true; if (tank || S.mass > 5000f || !rb) return false; Crushed = true; Wrecked = true; Health = 0f; SirenOn = Siren = false; Stalled = Hazard = false; if (Kinematic) Lead(false); var p = Player.I; if (p && p.car == this) { Rider = false; p.ExitCar(); p.body.Damage(70f, null); }
        foreach (var h in GetComponentsInChildren<Human>()) if (!h.IsPlayer) { if (!h.Dead) h.Damage(1000f, by); h.SetVisible(false); } if (ai) { ai.enabled = false; }
        transform.localScale = new Vector3(1.05f, 0.44f / S.H, 1.03f); rb.linearVelocity *= 0.2f; rb.angularVelocity = Vector3.zero; Synth.At(Synth.Crash(), transform.position, 1f, 0.62f, 6f, 350f); for (int i = 0; i < 4; i++) Effects.Sparks(transform.position + Random.insideUnitSphere + Vector3.up * 0.6f, Vector3.up); Effects.Smoke(transform.position + Vector3.up * 0.5f, Vector3.zero, 1.6f, new Color(0.5f, 0.5f, 0.5f, 0.4f));
        if (by != null) lastAttacker = by; if (by != null && by.IsPlayer) Crime.Report(Crime.Kind.Vandalism, transform.position, by); return true;
    }
    public Human LastAttacker => lastAttacker; Human lastAttacker; static readonly Collider[] blast = new Collider[256];

    // ---------- collisions ----------
    void OnCollisionStay(Collision col) { if (tank) tank.Touch(col, false); }
    void OnCollisionEnter(Collision col)
    {
        if (tank) { tank.Touch(col, true); return; } if (Crushed) return;
        // change of speed in the crash (impulse / mass): delta-v above ~25 km/h injures occupants, above ~60 km/h is usually fatal
        float dv = col.impulse.magnitude / S.mass * 3.6f;
        if (dv < 4f) return;
        float dmg = dv * dv * 0.45f;
        Health -= dmg;
        if (dv > 8f) Synth.At(Synth.Crash(), col.GetContact(0).point, Mathf.Clamp01(dv / 40f), Random.Range(0.8f, 1.1f), 4f, 300f);
        if (dv > 12f) Effects.Sparks(col.GetContact(0).point, col.GetContact(0).normal);
        if (driver != null && dv > 25f) driver.Damage((dv - 25f) * 3f, null);
        if (PlayerDriving && dv > 25f) Player.I?.body.Damage((dv - 25f) * 2.5f, null);
        LastHit = Time.time; LastBlow = dv;
        var other = Of(col.collider);
        if (other != null && PlayerDriving) Crime.Report(Crime.Kind.CarCrash, transform.position, Player.I?.body);
        // fire after a crash is uncommon (a few per cent of severe crashes); it starts in the engine bay
        if (Health <= 0f && !Wrecked) { Wrecked = true; if (dv > 45f && Random.value < 0.15f) Burning = true; }
        LastCrash = name + " dv " + dv.ToString("0") + " km/h vs " + col.collider.name + " at " + transform.position.ToString("0");
        CrashLog.Add($"{Time.time:0} {S.model ?? name} dv {dv:0} vs {col.collider.name} ({(other ? other.S.model : "-")}) steer {steer:0.00} thr {throttle:0.00} brk {brake:0.00} rev {Reverse} age {Time.time - born:0.0} at {transform.position.x:0},{transform.position.z:0} yaw {transform.eulerAngles.y:0} v {rb.linearVelocity.magnitude * 3.6f:0} trail {Trail()}"); if (CrashLog.Count > 40) CrashLog.RemoveAt(0);
    }

    [System.NonSerialized] public float LastHit = -99f, LastBlow;   // when it last ran into something, and the change of speed in km/h
    string Trail() { var sb = new System.Text.StringBuilder(); for (int i = Mathf.Max(0, trailN - 12); i < trailN; i++) { var t = trail[i % 12]; sb.Append($"({t.x:0},{t.z:0} y{t.y:0}) "); } return sb.ToString(); }

    public void BulletHit(float energyJ, Vector3 p, Vector3 dir, Human attacker)
    {
        if (tank || Crushed) return; lastAttacker = attacker; if (rb.IsSleeping()) rb.WakeUp();
        Health -= energyJ * 0.02f;
        // tyres: a round through the sidewall deflates it
        foreach (var w in W) if ((transform.TransformPoint(new Vector3(w.local.x, S.r, w.local.z)) - p).sqrMagnitude < S.r * S.r * 1.1f) w.flat = true;
        // the engine bay: repeated hits wreck the engine and can start a fire
        Vector3 lp = transform.InverseTransformPoint(p);
        if (lp.z > S.L * 0.2f) { Health -= energyJ * 0.04f; if (Health < 150f && Random.value < 0.15f) Burning = true; }
        if (Health <= 0f && !Wrecked) Wrecked = true;
        // anyone inside can be hit: let the projectile continue (handled by the caller's penetration)
        if (attacker != null && attacker.IsPlayer) Crime.Report(Crime.Kind.Vandalism, p, attacker);
    }

    // people in front of the car: struck with the car's speed at the contact point (an inelastic impact; the car loses m_person/m_car of its speed)
    // where people stand on their own feet, listed once per physics step: a car asks the physics only when one is within reach
    static readonly List<Vector3> afoot = new List<Vector3>(); static float afootAt = -1f;
    bool SomebodyNear()
    {
        if (afootAt != Time.fixedTime) { afootAt = Time.fixedTime; afoot.Clear(); foreach (var h in Human.All) if (h && !h.Seated && !h.Dead && !h.Ragdolled) afoot.Add(h.transform.position); }
        Vector3 p = transform.position; float r = S.L * 0.5f + 2f; foreach (var q in afoot) if ((q - p).sqrMagnitude < r * r) return true; return false;
    }
    static readonly Collider[] near = new Collider[24];
    void PedestrianContact(float dt)
    {
        Vector3 vel = Velocity; float sp = vel.magnitude;
        if (sp < 1.2f) return;
        Vector3 c = Place + transform.up * (S.H * 0.45f) + vel * dt;
        if (!SomebodyNear()) return;
        int n = Physics.OverlapBoxNonAlloc(c, new Vector3(S.W * 0.5f + 0.05f, S.H * 0.45f, S.L * 0.5f + 0.1f), near, transform.rotation, 1 << Human.LAYER, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var h = Human.Of(near[i]);
            if (h == null || h.Dead || h.Ragdolled || h == driver || h.Seated || Time.time < h.StruckUntil) continue;
            if (h.IsPlayer && Rides.In == transform) continue;   // he is aboard
            Vector3 pv = Kinematic ? vel : rb.GetPointVelocity(h.Center);
            Vector3 rel = pv - h.Velocity;
            if (Vector3.Dot(rel, h.Center - transform.position) <= 0f) continue;   // moving away from them
            h.StruckUntil = Time.time + 0.5f;   // one contact is one blow (a nudge at walking pace hurt again for each limb in every physics step, and killed)
            h.HitByVehicle(pv, h.Center, S.mass);
            if (h.Dead) { if (PlayerDriving && !h.IsPlayer) Stats.Kill(h.IsCop); }
            else if (!h.Ragdolled && h.Walker) h.Walker.SetFree(transform.position, 1.5f);   // only nudged: they hurry out of the way
            if (!Kinematic) rb.linearVelocity -= rel * (h.Mass / (S.mass + h.Mass));
            Synth.At(Synth.Thud(), h.Center, 1f);
            if (PlayerDriving) Crime.Report(Crime.Kind.RunOver, h.transform.position, Player.I?.body);
        }
    }

    bool Fitted => model != null || type >= Type.Bus; float Ground => tank ? 0f : Sag();   // seat, wheel and doors measured from its own body
    // where the player sits in it: at the wheel, or behind it when somebody else drives
    public Vector3 Seat(bool driverSeat = true) => Rider ? RearSeat(false) : driverSeat ? DriverSeat() : Fitted ? transform.TransformPoint(new Vector3(-S.seatX, Ground + S.hipY, S.seatZ)) : transform.TransformPoint(new Vector3(-0.38f, S.r * 0.95f + 0.22f, type == Type.Van ? S.L * 0.3f : -0.15f));
    public Vector3 DriverSeat() => Fitted
        ? transform.TransformPoint(new Vector3(S.seatX, Ground + S.hipY, S.seatZ))   // the model's own driver's seat (some are left-hand drive)
        : transform.TransformPoint(new Vector3(City.LeftHandTraffic ? 0.38f : -0.38f, S.r * 0.95f + 0.22f, type == Type.Van ? S.L * 0.3f : -0.15f));   // right-hand drive in Singapore; the hip point sits ~0.5 m above the road
    // the back seat: the kerb side first
    public Vector3 RearSeat(bool offSide) => transform.TransformPoint(new Vector3((offSide ? 1f : -1f) * Mathf.Abs(S.seatX), (Fitted ? Sag() + S.hipY : S.r * 0.95f + 0.22f) - 0.02f, (Fitted ? S.seatZ : -0.15f) - 0.88f));
    public Vector3 RearDoor(bool offSide) => transform.TransformPoint(new Vector3((offSide ? 1f : -1f) * (S.W * 0.5f + 0.55f), Fitted ? Sag() : 0f, (Fitted ? S.seatZ : -0.15f) - 0.75f));
    public Vector3 DoorPoint => tank ? transform.TransformPoint(new Vector3(S.W * 0.5f + 0.75f, 0f, 0.4f)) : heavy ? transform.TransformPoint(new Vector3(S.W * 0.5f + 0.6f, Sag(), S.seatZ + 0.2f)) : bus ? transform.TransformPoint(new Vector3(-(S.W * 0.5f + 0.6f), Sag(), BusModel.DOOR_Z)) : model != null
        ? transform.TransformPoint(new Vector3(Mathf.Sign(S.seatX) * (S.W * 0.5f + 0.6f), Sag(), S.seatZ + 0.25f))
        : transform.TransformPoint(new Vector3((City.LeftHandTraffic ? 1f : -1f) * (S.W * 0.5f + 0.6f), 0f, type == Type.Van ? S.L * 0.3f : 0f));
    // where a hand holds the steering wheel: a little above 9 and 3 o'clock (10 and 2 on the 930, whose model has only the upper half of the rim).
    // The frame's origin lies on the rim's centre line, x across the wheel, y up in its plane, z away from the driver.
    public void WheelHand(bool left, out Vector3 p, out Quaternion q)
    {
        Vector3 c = Fitted ? S.wheelC + Vector3.up * Ground : new Vector3(City.LeftHandTraffic ? 0.38f : -0.38f, S.r * 0.95f + 0.62f, (type == Type.Van ? S.L * 0.3f : -0.15f) + 0.48f);
        float t = S.wheelTilt * Mathf.Deg2Rad; Quaternion w = Quaternion.LookRotation(new Vector3(0f, -Mathf.Sin(t), Mathf.Cos(t)), new Vector3(0f, Mathf.Cos(t), Mathf.Sin(t)));
        q = w * Quaternion.AngleAxis((S.model == "Porsche930" ? 32f : 14f) * (left ? -1f : 1f), Vector3.forward);
        p = transform.TransformPoint(c + q * new Vector3(left ? -S.wheelR : S.wheelR, 0f, 0f)); q = transform.rotation * q;
    }

    // each car owns its paint, lamp and sign materials and the small meshes made for it: Unity does not free those with the object
    readonly List<Object> owned = new List<Object>();
    void OnDestroy() { if (Rides.In == transform) Rides.Leave(); All.Remove(this); foreach (var o in owned) if (o) Destroy(o); owned.Clear(); }
}

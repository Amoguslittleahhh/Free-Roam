import sys,os
D=sys.argv[1]
A='[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { '
P=[
('City.cs','    static Transform root;\n','Blocks = null; Lamps.Clear(); ParkingSpots.Clear(); ParkingHeadings.Clear(); WindowMats.Clear(); LampMat = SignalRedA = SignalAmberA = SignalGreenA = SignalRedB = SignalAmberB = SignalGreenB = WalkA = WalkB = null; root = null; asphaltM = walkM = kerbM = grassM = roofM = paintW = paintY = poleM = darkM = trunkM = leafM = leafM2 = dirtM = benchM = glassM = signM = redCrossM = policeBlueM = metalM = concreteM = null;'),
('Crime.cs','    public static Transform Root;\n','Stars = 0; Heat = 0f; LastSeen = -999f; Seen = false; calls.Clear(); Cops.Clear(); units.Clear(); heli = null; dispatchT = arrestT = 0f; Root = null;'),
('DayNight.cs','    public static int DayOfYear = 321;\n','I = null; Hours = 9.5f; Rain01 = Wetness = 0f;'),
('Effects.cs','    static Transform root;\n','blood = dust = sparks = smoke = fire = flash = debris = null; particleMat = holeMat = addMat = null; holes.Clear(); flashLight = null; flashUntil = 0f; root = null;'),
('GameKit.cs','    public static System.Random R = new System.Random(1965);','template = null; cache.Clear(); R = new System.Random(1965); asphalt = pavement = grass = roof = curb = dirt = null; facades.Clear(); prims.Clear();'),
('Peds.cs','    public static int Target = 46;\n','Root = null; People.Clear(); timer = 0f;'),
('Peds.cs','    static readonly List<Item> items = new List<Item>();\n','items.Clear();'),
('Synth.cs','    static System.Random rng = new System.Random(5);\n','cache.Clear(); rng = new System.Random(5);'),
('Human.cs','    static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();\n','ctrl = null; triedLoad = false; models.Clear();'),
('Hud.cs','    static string toast; static float toastT, hitT; static bool hitHead;\n','I = null; toast = null; toastT = hitT = 0f; hitHead = false;'),
('Player.cs','    public static float DbgThrottle = -1f, DbgSteer, DbgBrake; public static bool DbgFire; public static Vector3? DbgAim;\n','I = null; DbgThrottle = -1f; DbgSteer = DbgBrake = 0f; DbgFire = false; DbgAim = null;'),
('Game.cs','    static Game inst;\n','Root = null; Over = false; OverAt = 0f; OverText = null; inst = null;'),
('Traffic.cs','    static readonly Dictionary<Vehicle, int> spotOf = new Dictionary<Vehicle, int>();\n','Root = null; timer = 0f; parked.Clear(); parkedSpots.Clear(); spotOf.Clear();'),
('Vehicle.cs','    static Material carGlass;\n','All.Clear(); LastCrash = null; carGlass = null;'),
('Weapons.cs','    static Material tracerMat;\n','inst = null; tracerMat = null;'),
]
for f,anchor,body in P:
    p=os.path.join(D,f); s=open(p,encoding='utf-8').read()
    i=s.find(anchor); assert i>=0,(f,anchor)
    j=s.find('\n',i+len(anchor)-1)+1 if not anchor.endswith('\n') else i+len(anchor)
    s=s[:j]+'    '+A+body+' }   // Domain Reload can be off: statics would keep destroyed objects from the last Play\n'+s[j:]
    open(p,'w',encoding='utf-8',newline='').write(s); print('ok',f)

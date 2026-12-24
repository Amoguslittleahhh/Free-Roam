using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

// Test tool: puts the player through a list of movements at an exact frame rate and writes every frame's pose to _work/move/<run>/<test>.csv (Tools/move_report.py turns it into numbers), with pictures if asked.
// MoveProbe.Run("before", "walk0,jog1,turn180", fps, pictures every n frames, view)
[DefaultExecutionOrder(6000)]
public class MoveProbe : MonoBehaviour
{
    public static bool Busy; public static string Now = "";
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Busy = false; Now = ""; }
    const System.Reflection.BindingFlags BF = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    class Test { public int gun; public float secs; public Action<float> act; public Action begin; }
    static Vector3 Go(float x, float y, int g) => new Vector3(x, y, g);
    static void Yaw(float y) => typeof(Player).GetField("yaw", BF).SetValue(Player.I, y);
    static float YawNow => (float)typeof(Player).GetField("yaw", BF).GetValue(Player.I);
    static Vector3? If(bool c, Vector3 v) => c ? v : (Vector3?)null;
    static void Aim(float deg) { var p = Player.I.transform.position; Player.DbgAim = p + Quaternion.Euler(0f, deg, 0f) * Vector3.forward * 40f + Vector3.up * 1.4f; Yaw(deg); }

    static Test Make(string n)
    {
        int gun = char.IsDigit(n[n.Length - 1]) ? n[n.Length - 1] - '0' : 0; string k = n.TrimEnd('0', '1', '2'); var P = Player.I;
        Test T(float s, Action<float> a, Action b = null) => new Test { gun = gun, secs = s, act = a, begin = b };
        switch (k)
        {
            case "stand": return T(3f, t => Player.DbgMove = Go(0, 0, 0));
            case "walk": return T(6f, t => Player.DbgMove = Go(0, t > 0.8f && t < 4.6f ? 1 : 0, 1));
            case "jog": return T(5.4f, t => Player.DbgMove = Go(0, t > 0.8f && t < 3.9f ? 1 : 0, 0));
            case "sprint": return T(5.4f, t => Player.DbgMove = Go(0, t > 0.8f && t < 3.9f ? 1 : 0, 2));
            case "gears": return T(9f, t => Player.DbgMove = Go(0, 1, t < 2f ? 1 : t < 4f ? 0 : t < 6f ? 2 : t < 7.5f ? 0 : 1));
            case "tap": return T(3f, t => Player.DbgMove = Go(0, t > 0.5f && t < 0.62f || t > 1.6f && t < 1.9f ? 1 : 0, 0));   // quick presses: small adjustments
            case "walkturn": return T(7f, t => Player.DbgMove = t < 2f ? Go(0, 1, 1) : t < 3.6f ? Go(1, 0, 1) : t < 5.4f ? Go(-1, 0, 1) : Go(0, 0, 1));
            case "jogturn": return T(7f, t => Player.DbgMove = t < 2f ? Go(0, 1, 0) : t < 3.4f ? Go(1, 0, 0) : t < 5.2f ? Go(-1, 0, 0) : Go(0, 0, 0));
            case "sprintturn": return T(6.4f, t => { Player.DbgMove = Go(0, t < 5.2f ? 1 : 0, 2); Yaw(t < 2f ? 0f : t < 3.6f ? Mathf.Min((t - 2f) * 500f, 90f) : Mathf.Max(90f - (t - 3.6f) * 700f, -90f)); });
            case "circle": return T(7f, t => { Player.DbgMove = Go(0, 1, 0); Yaw(Mathf.Max(0f, t - 1f) * 60f); });
            case "startturn": return T(4.5f, t => Player.DbgMove = t < 0.8f ? Go(0, 0, 0) : t < 2f ? Go(0, -1, 0) : t < 3f ? Go(0, 0, 0) : Go(1, 0, 1));   // set off to the back, then to the side
            case "aimturn": return T(8f, t => { Player.DbgMove = Go(0, 0, 3); float y = t < 1f ? 0f : t < 2.6f ? Mathf.Min((t - 1f) * 200f, 30f) : t < 4.6f ? Mathf.Min(30f + (t - 2.6f) * 450f, 120f) : t < 6.4f ? Mathf.Max(120f - (t - 4.6f) * 700f, -60f) : -60f + (t - 6.4f) * 90f; Yaw(y); });
            case "aimmove": return T(13f, t => { int i = (int)(t / 1.6f); Vector2 d = i switch { 1 => new Vector2(0, 1), 2 => new Vector2(1, 0), 3 => new Vector2(0, -1), 4 => new Vector2(-1, 0), 5 => new Vector2(1, 1), 6 => new Vector2(-1, -1), _ => Vector2.zero }; Player.DbgMove = Go(d.x, d.y, 3); });
            case "jumpstand": return T(3f, t => { Player.DbgMove = Go(0, 0, 0); Leap(t, 0.8f); });
            case "jumprun": return T(4f, t => { Player.DbgMove = Go(0, t < 3.3f ? 1 : 0, 0); Leap(t, 1.8f); });
            case "kerb": return T(6f, t => Player.DbgMove = Go(t < 2.6f ? 1 : t < 5.2f ? -1 : 0, 0, 1), () => Block(3));
            case "kerbjog": return T(4.4f, t => Player.DbgMove = Go(0, t < 3.6f ? 1 : 0, 0), () => Block(3));
            case "stairs": return T(7f, t => Player.DbgMove = Go(0, t < 6f ? 1 : 0, 1), () => Block(1));
            case "stairsjog": return T(4.5f, t => Player.DbgMove = Go(0, t < 3.8f ? 1 : 0, 0), () => Block(1));
            case "slope": return T(7f, t => Player.DbgMove = Go(0, t < 6f ? 1 : 0, 1), () => Block(2));
            case "drop": return T(3.4f, t => Player.DbgMove = Go(0, t < 2.4f ? 1 : 0, 0), () => Block(4));
            case "camera": return T(5f, t => { Player.DbgMove = Go(0, t > 0.5f && t < 4f ? 1 : 0, 0); Yaw(t < 2f ? 0f : Mathf.Min((t - 2f) * 60f, 60f)); });
        }
        return null;
    }
    static float lept = -9f; static void Leap(float t, float at) { if (t >= at && t < at + 0.05f && Time.time - lept > 0.5f) { lept = Time.time; typeof(Player).GetField("jumpAsked", BF).SetValue(Player.I, Time.time); } }

    // things to walk over, put on the road ahead: 1 stairs up and down (17 x 29 cm), 2 a 14 degree ramp up and down, 3 a pavement (15 cm) on the right and one across the road, 4 a 1.1 m platform to run off
    static readonly List<GameObject> made = new List<GameObject>();
    static void Box(Vector3 c, Vector3 s, Quaternion q) { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "probe block"; g.transform.SetPositionAndRotation(c, q); g.transform.localScale = s; g.GetComponent<Renderer>().sharedMaterial = GameKit.Mat(new Color(0.55f, 0.55f, 0.52f), 0.2f); made.Add(g); }
    static void Block(int kind)
    {
        Vector3 o = Player.I.transform.position; o.y = Under(o); var q = Quaternion.identity;
        if (kind == 1) for (int i = 0; i < 12; i++) { int h = i < 6 ? i + 1 : 12 - i; if (i == 5) h = 6; Box(o + new Vector3(0, h * 0.17f * 0.5f, 2.5f + i * 0.29f + (i > 5 ? 1.2f : 0f)), new Vector3(2.4f, h * 0.17f, i == 5 || i == 6 ? 0.29f : 0.29f), q); if (i == 5) Box(o + new Vector3(0, 0.51f, 2.5f + 5.5f * 0.29f + 0.6f), new Vector3(2.4f, 1.02f, 1.2f), q); }
        if (kind == 2) { float a = 14f, L = 3f, r = Mathf.Sin(a * Mathf.Deg2Rad) * L, c = Mathf.Cos(a * Mathf.Deg2Rad) * L; Box(o + new Vector3(0, r * 0.5f - 0.097f, 2f + c * 0.5f + 0.024f), new Vector3(2.4f, 0.2f, L), Quaternion.Euler(-a, 0, 0)); Box(o + new Vector3(0, r - 0.1f, 2f + c + 0.5f), new Vector3(2.4f, 0.2f, 1.02f), q); Box(o + new Vector3(0, r * 0.5f - 0.097f, 3f + c * 1.5f - 0.024f), new Vector3(2.4f, 0.2f, L), Quaternion.Euler(a, 0, 0)); }
        if (kind == 3) { Box(o + new Vector3(2.2f, 0.075f, 0), new Vector3(2.4f, 0.15f, 6f), q); Box(o + new Vector3(0, 0.075f, 6.5f), new Vector3(2f, 0.15f, 2.4f), q); }
        if (kind == 4) { Box(o + new Vector3(0, 0.55f, 1.5f), new Vector3(2.4f, 1.1f, 6f), q); var p = Player.I; p.cc.enabled = false; p.transform.position = o + Vector3.up * 1.12f; p.cc.enabled = true; }
        Physics.SyncTransforms();
    }
    static float Under(Vector3 p) => Physics.Raycast(new Vector3(p.x, p.y + 0.6f, p.z), Vector3.down, out var h, 4f, ~((1 << Human.LAYER) | (1 << Human.RAGDOLL) | (1 << 2)), QueryTriggerInteraction.Ignore) ? h.point.y : p.y;

    string run; string[] names; int at = -1, every, shot, frame; float t, view, fps; Test cur; StreamWriter log; Camera cam; RenderTexture rt; Texture2D tex; bool camWas; Quaternion[] last; HumanBodyBones[] bones; Transform[] tr;
    Vector3 heelL, ballL, tipL, heelR, ballR, tipR; Transform toeL, toeR; Vector3 camP; readonly StringBuilder sb = new StringBuilder();
    public static string Run(string run, string tests, float fps = 60f, int pictures = 0, float view = 90f)
    {
        if (Busy) return "busy " + Now; Busy = true; var m = new GameObject("MoveProbe").AddComponent<MoveProbe>(); m.run = run; m.names = tests.Split(','); m.every = pictures; m.view = view; m.fps = fps;
        Directory.CreateDirectory("_work/move/" + run); m.camWas = Player.I.cam.enabled; Player.I.cam.enabled = false;
        if (pictures > 0) { m.cam = new GameObject("move cam").AddComponent<Camera>(); m.cam.CopyFrom(Camera.main ? Camera.main : Player.I.cam); m.cam.enabled = false; m.cam.fieldOfView = 34f; m.rt = new RenderTexture(300, 360, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); m.cam.targetTexture = m.rt; m.tex = new Texture2D(300, 360, TextureFormat.RGB24, false); }
        return "running " + m.names.Length;
    }
    // where the shoe touches the ground, in the bones' own space, from the shoe's mesh on a fresh model in its rest pose: heel, ball and tip
    void Soles()
    {
        var go = Instantiate(Resources.Load<GameObject>("People/Remy")); go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); var a = go.GetComponent<Animator>(); Transform[] f = { a.GetBoneTransform(HumanBodyBones.LeftFoot), a.GetBoneTransform(HumanBodyBones.RightFoot), a.GetBoneTransform(HumanBodyBones.LeftToes), a.GetBoneTransform(HumanBodyBones.RightToes) };
        var pts = new[] { new List<Vector3>(), new List<Vector3>() };
        foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var w = r.sharedMesh.boneWeights; if (w.Length == 0) continue; var m = new Mesh(); r.BakeMesh(m, true); var v = m.vertices; var mx = r.transform.localToWorldMatrix;
            for (int i = 0; i < v.Length; i++) for (int s = 0; s < 2; s++) { var b = r.bones[w[i].boneIndex0]; if (b == f[s] || b == f[s + 2]) pts[s].Add(mx.MultiplyPoint3x4(v[i])); }
            Destroy(m);
        }
        for (int s = 0; s < 2; s++)
        {
            float lo = float.MaxValue, back = float.MaxValue, front = float.MinValue; foreach (var p in pts[s]) lo = Mathf.Min(lo, p.y); float ax = f[s].position.x; foreach (var p in pts[s]) if (p.y < lo + 0.03f) { back = Mathf.Min(back, p.z); front = Mathf.Max(front, p.z); }
            Vector3 heel = new Vector3(ax, lo, back + 0.02f), ball = new Vector3(f[s + 2].position.x, lo, f[s + 2].position.z), tip = new Vector3(f[s + 2].position.x, lo, front - 0.015f);
            Now += $" sole{s}: low {lo:F3} ankle {f[s].position} toe {f[s + 2].position} heel z {back:F3} tip z {front:F3} n {pts[s].Count};";
            if (s == 0) { heelL = f[0].InverseTransformPoint(heel); ballL = f[0].InverseTransformPoint(ball); tipL = f[2].InverseTransformPoint(tip); } else { heelR = f[1].InverseTransformPoint(heel); ballR = f[1].InverseTransformPoint(ball); tipR = f[3].InverseTransformPoint(tip); }
        }
        File.WriteAllText("_work/move/" + run + "/soles.txt", Now); Destroy(go);
    }
    void Next()
    {
        log?.Dispose(); log = null; foreach (var g in made) DestroyImmediate(g); made.Clear(); Player.DbgMove = null; Player.DbgAim = null; at++; if (at == 0) Soles();
        if (at >= names.Length) { cur = null; Destroy(gameObject); return; }
        cur = Make(names[at]); if (cur == null) { Next(); return; }
        var p = Player.I; p.cc.enabled = false; p.transform.SetPositionAndRotation(new Vector3(City.Road(8) + 3f, 0.05f, -150f), Quaternion.identity); p.cc.enabled = true; Physics.SyncTransforms(); Yaw(0f); p.Stamina = 1f; p.body.Health = 100f; typeof(Player).GetField("moveVel", BF).SetValue(p, Vector3.zero); lept = -9f;
        if (p.arms.cur != cur.gun) p.Equip(cur.gun); cur.begin?.Invoke(); t = -1.6f; frame = shot = 0; last = null; Now = names[at];
        log = new StreamWriter("_work/move/" + run + "/" + names[at] + ".csv");
        if (every > 0) { var d = "_work/move/" + run + "/" + names[at]; if (Directory.Exists(d)) foreach (var x in Directory.GetFiles(d, "*.jpg")) File.Delete(x); Directory.CreateDirectory(d); }
    }
    // after everything of this frame: note it down, then set what the next one plays
    void LateUpdate()
    {
        Record(); if (!Player.I || !Player.I.body || !Player.I.cc) { Destroy(gameObject); return; }
        if (cur == null || t >= cur.secs) Next(); if (cur == null) return;
        // the frame time: exact, or (fps below zero) uneven like a slow machine: 45, 45, 20, 60 fps ...
        Time.captureDeltaTime = fps > 0f ? 1f / fps : new[] { 1f / 45f, 1f / 40f, 1f / 18f, 1f / 60f, 1f / 30f }[Time.frameCount % 5];
        cur.act(Mathf.Max(t, 0f)); if (t < 0f) { Player.DbgMove = Go(0, 0, Player.DbgMove.HasValue && Player.DbgMove.Value.z == 3f ? 3 : 0); }
    }
    void Record()
    {
        if (cur == null || log == null || !Player.I) return; float dt = Time.deltaTime; t += dt; var h = Player.I.body; var a = h.anim; if (!a || !h.hips) return;
        if (tr == null || !tr[0]) { bones = new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }; tr = Array.ConvertAll(bones, b => a.GetBoneTransform(b)); toeL = a.GetBoneTransform(HumanBodyBones.LeftToes); toeR = a.GetBoneTransform(HumanBodyBones.RightToes); last = null; }
        if (t < 0f) { Keep(); return; }
        sb.Clear(); void N(float f) => sb.Append(f.ToString("0.####", CultureInfo.InvariantCulture)).Append(','); void V(Vector3 v) { N(v.x); N(v.y); N(v.z); }
        if (frame == 0) log.WriteLine("t,dt,inx,iny,inz,rx,ry,rz,ryaw,vx,vy,vz,gr,hx,hy,hz,hyaw,cyaw,croll,cpitch,hdx,hdy,hdz,hlx,hly,hlz,blx,bly,blz,tlx,tly,tlz,hrx,hry,hrz,brx,bry,brz,trx,try,trz,klx,kly,klz,krx,kry,krz,wlx,wly,wlz,wrx,wry,wrz,cx,cy,cz,cyw,cpt,fov,jmax,jbone,state,nt,rate,uhl,ubl,uhr,ubr,facl,facr,pelr,facy");
        N(t); N(dt); V(Player.DbgMove ?? Vector3.zero); V(h.transform.position); N(h.transform.eulerAngles.y); V(h.Velocity); N(h.Grounded ? 1 : 0); V(h.hips.position);
        Vector3 hipR = tr[10].position - tr[9].position, shR = tr[6].position - tr[5].position; float Az(Vector3 r) => Mathf.Atan2(-r.z, r.x) * Mathf.Rad2Deg; N(Az(hipR)); N(Az(shR)); Vector3 trunk = h.transform.InverseTransformDirection(tr[3].position - h.hips.position); N(Mathf.Atan2(trunk.x, trunk.y) * Mathf.Rad2Deg); N(Mathf.Atan2(trunk.z, trunk.y) * Mathf.Rad2Deg); V(h.head.position);
        Vector3 hl = h.ftL.TransformPoint(heelL), bl = h.ftL.TransformPoint(ballL), hr = h.ftR.TransformPoint(heelR), br = h.ftR.TransformPoint(ballR); V(hl); V(bl); V(toeL.TransformPoint(tipL)); V(hr); V(br); V(toeR.TransformPoint(tipR)); V(h.shnL.position); V(h.shnR.position); V(h.hdL.position); V(h.hdR.position);
        var c = Player.I.cam.transform; V(c.position); N(c.eulerAngles.y); N(c.eulerAngles.x); N(Player.I.cam.fieldOfView);
        float jm = 0f; int jb = 0; if (last != null) for (int i = 0; i < tr.Length; i++) { float g = Quaternion.Angle(tr[i].localRotation, last[i]); if (g > jm) { jm = g; jb = i; } } N(jm); N(jb); Keep();
        var st = a.GetCurrentAnimatorStateInfo(0); N(a.IsInTransition(0) ? -1 : st.IsName("Locomotion") ? 0 : st.IsName("LocoRifle") ? 1 : st.IsName("LocoPistol") ? 2 : st.IsName("Stand") || st.IsName("StandRifle") || st.IsName("StandPistol") ? 3 : 9); N(st.normalizedTime); N(a.speed); N(Under(hl)); N(Under(bl)); N(Under(hr)); N(Under(br));
        float Foot(Vector3 b, Vector3 e) { Vector3 d = b - e; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; } N(Foot(bl, hl)); N(Foot(br, hr)); N(Mathf.Asin(Mathf.Clamp(hipR.normalized.y, -1f, 1f)) * Mathf.Rad2Deg); Vector3 fc = h.head.forward; N(Mathf.Atan2(fc.x, fc.z) * Mathf.Rad2Deg);
        sb.Length--; log.WriteLine(sb.ToString());
        if (every > 0 && frame % every == 0)
        {
            foreach (var r in h.GetComponentsInChildren<SkinnedMeshRenderer>()) r.forceMatrixRecalculationPerRender = true; Vector3 o = h.transform.position + Vector3.up * 0.92f; float vy = names[at].Contains("turn") || names[at] == "circle" || names[at].StartsWith("kerb") ? view : view + h.transform.eulerAngles.y;
            cam.transform.position = o + Quaternion.Euler(5f, vy, 0f) * Vector3.back * 3.6f; cam.transform.LookAt(o); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 300, 360), 0, 0); RenderTexture.active = null; File.WriteAllBytes($"_work/move/{run}/{names[at]}/{shot++:000}_{Mathf.RoundToInt(t * 100f)}.jpg", tex.EncodeToJPG(84));
        }
        frame++;
    }
    void Keep() { if (last == null) last = new Quaternion[tr.Length]; for (int i = 0; i < tr.Length; i++) last[i] = tr[i].localRotation; }
    void OnDestroy() { log?.Dispose(); Time.captureDeltaTime = 0f; Player.DbgMove = null; Player.DbgAim = null; foreach (var g in made) if (g) Destroy(g); made.Clear(); if (Player.I && Player.I.cam) Player.I.cam.enabled = camWas; if (cam) Destroy(cam.gameObject); if (rt) rt.Release(); Busy = false; Now = "done"; }
}

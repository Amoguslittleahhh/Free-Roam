using System.Collections.Generic;
using System;
using System.IO;
using UnityEngine;

// Test tool: films a person frame by frame at an exact frame rate, whatever the machine's speed, for judging movement as a strip of pictures.
// FilmProbe.Run("jog", 3f, t => Player.DbgMove = new Vector3(0, 1, 0)) writes _work/film/jog/000.jpg ... ; Tools/film.sh turns them into sheets.
[DefaultExecutionOrder(5000)]
public class FilmProbe : MonoBehaviour
{
    public static bool Busy; public static float Yaw = 90f, Dist = 3.2f, Up = 1.0f, Fov = 40f; public static int Every = 2, Size = 420; public static bool Eyes, Close; public static Human Who;
    string dir; float secs, t; Action<float> act; int n, shot; Camera cam; RenderTexture rt; Texture2D tex; StreamWriter log;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { Busy = false; Yaw = 90f; Dist = 3.2f; Up = 1f; Fov = 40f; Every = 2; Size = 420; Eyes = Close = false; Who = null; }

    public static string Run(string name, float secs, Action<float> act)
    {
        if (Busy) return "busy"; Busy = true;
        var f = new GameObject("FilmProbe").AddComponent<FilmProbe>(); f.dir = "_work/film/" + name; f.secs = secs; f.act = act;
        if (Directory.Exists(f.dir)) foreach (var x in Directory.GetFiles(f.dir, "*.jpg")) File.Delete(x); Directory.CreateDirectory(f.dir); f.log = new StreamWriter(f.dir + "/log.txt");
        int w = Eyes ? Size * 16 / 9 : Size; f.rt = new RenderTexture(w, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); f.tex = new Texture2D(w, Size, TextureFormat.RGB24, false);
        if (!Eyes) { f.cam = new GameObject("film cam").AddComponent<Camera>(); f.cam.CopyFrom(Camera.main); f.cam.enabled = false; f.cam.fieldOfView = Fov; f.cam.targetTexture = f.rt; f.cam.nearClipPlane = 0.05f; if (Close) Fill(f.cam.transform); else Fresh(); }
        Time.captureDeltaTime = 1f / 60f; return "filming " + name;
    }
    // How deep the held gun is inside its owner, in metres: the trunk (from the skinned mesh) and the arms (as round limbs, the hands left out). A check for tests.
    public static Vector4 GunInBody(Human h)
    {
        var tr = h.transform; var front = new Dictionary<int, Vector2>(); int Key(Vector3 p) => Mathf.FloorToInt(p.x / 0.02f) * 1000 + Mathf.FloorToInt(p.y / 0.02f);
        foreach (var r in h.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var bones = r.bones; var trunk = new bool[bones.Length]; for (int i = 0; i < trunk.Length; i++) { string n = bones[i] ? bones[i].name : ""; trunk[i] = n.EndsWith("Hips") || n.EndsWith("Spine") || n.EndsWith("Spine1") || n.EndsWith("Spine2") || n.EndsWith("Shoulder"); }
            var bw = r.sharedMesh.boneWeights; if (bw.Length == 0) continue; var m = new Mesh(); r.BakeMesh(m, true); var v = m.vertices; var w = r.transform.localToWorldMatrix; UnityEngine.Object.Destroy(m);
            for (int i = 0; i < v.Length; i++) { if (!trunk[bw[i].boneIndex0]) continue; var p = tr.InverseTransformPoint(w.MultiplyPoint3x4(v[i])); for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) { int k = Key(p + new Vector3(a, b) * 0.02f); front[k] = front.TryGetValue(k, out var f) ? new Vector2(Mathf.Min(f.x, p.z), Mathf.Max(f.y, p.z)) : new Vector2(p.z, p.z); } }
        }
        float body = 0f, right = 0f, left = 0f, at = 0f;
        float Limb(Vector3 q, Transform a, Transform b, float t1, float r) { Vector3 d = (b.position - a.position) * t1; float t = Mathf.Clamp01(Vector3.Dot(q - a.position, d) / d.sqrMagnitude); return r - Vector3.Distance(q, a.position + d * t); }
        foreach (var f in h.Gun.GetComponentsInChildren<MeshFilter>())
        {
            var v = f.sharedMesh.vertices; var t = f.sharedMesh.triangles;
            for (int i = 0; i + 2 < t.Length; i += 3) for (int k = 0; k < 3; k++)
            {
                var q = f.transform.TransformPoint(Vector3.Lerp(v[t[i + k]], v[t[i + (k + 1) % 3]], 0.5f)); var p = tr.InverseTransformPoint(q);
                if (front.TryGetValue(Key(p), out var z) && p.z > z.x && z.y - p.z > body) { body = z.y - p.z; at = h.Gun.InverseTransformPoint(q).z; }
                right = Mathf.Max(right, Limb(q, h.uaR, h.faR, 1f, 0.045f), Limb(q, h.faR, h.hdR, 0.7f, 0.036f)); left = Mathf.Max(left, Limb(q, h.uaL, h.faL, 1f, 0.045f), Limb(q, h.faL, h.hdL, 0.7f, 0.036f));
            }
        }
        return new Vector4(body, right, left, at);
    }
    static void Fresh() { foreach (var h in Human.All) if (h) foreach (var r in h.GetComponentsInChildren<SkinnedMeshRenderer>()) r.forceMatrixRecalculationPerRender = true; }   // a picture taken inside the frame would show last frame's skin beside this frame's gun
    static void Fill(Transform on) { Fresh(); var l = new GameObject("fill").AddComponent<Light>(); l.type = LightType.Spot; l.transform.SetParent(on, false); l.transform.localPosition = new Vector3(-0.25f, 0.25f, 0f); l.range = 6f; l.spotAngle = 70f; l.intensity = 1.6f; l.color = new Color(1f, 0.97f, 0.92f); l.shadows = LightShadows.None; }   // black guns in the shade show nothing otherwise
    // one close picture of something in the scene as it is now: looks at 'at' from the direction (yaw, pitch) relative to 'frame'
    public static string Still(string file, Vector3 at, Quaternion frame, float yaw, float pitch, float dist, float fov, int w = 640, int h = 640, float near = 0.01f)
    {
        var c = new GameObject("still cam").AddComponent<Camera>(); c.CopyFrom(Camera.main); c.enabled = false; c.fieldOfView = fov; c.nearClipPlane = near; Fill(c.transform); var r = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); c.targetTexture = r;
        c.transform.position = at + frame * Quaternion.Euler(pitch, yaw, 0f) * Vector3.back * dist; c.transform.LookAt(at, frame * Vector3.up); c.Render(); c.Render(); RenderTexture.active = r; var x = new Texture2D(w, h, TextureFormat.RGB24, false); x.ReadPixels(new Rect(0, 0, w, h), 0, 0); RenderTexture.active = null;
        Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllBytes(file, x.EncodeToJPG(90)); c.targetTexture = null; Destroy(c.gameObject); r.Release(); Destroy(r); Destroy(x); return file;
    }
    void Update() { act?.Invoke(t); }
    void LateUpdate()
    {
        if (log == null || !Player.I || !Player.I.body) { Busy = false; Time.captureDeltaTime = 0f; Destroy(gameObject); return; }   // left over from a play that was stopped
        var h = Who ? Who : Player.I.body; Vector3 root = h.transform.position;
        if (h.hips) log.WriteLine($"{t:F3} pos {root.x:F3} {root.y:F3} {root.z:F3} yaw {h.transform.eulerAngles.y:F1} v {h.Velocity.magnitude:F2} hip {h.hips.position.y - root.y:F3} ftL {h.ftL.position.x:F3} {h.ftL.position.y - root.y:F3} {h.ftL.position.z:F3} ftR {h.ftR.position.x:F3} {h.ftR.position.y - root.y:F3} {h.ftR.position.z:F3}");
        if (n++ % Every == 0)
        {
            var c = Eyes ? Camera.main : cam;
            if (!Eyes) { Vector3 at = Close && h.Gun ? Vector3.Lerp(Vector3.Distance(h.Gun.position, h.hdR.position) < 0.5f ? h.Gun.position : h.hdR.position, h.hdL.position, 0.35f) : root + Vector3.up * Up; c.transform.position = at + Quaternion.Euler(6f, h.transform.eulerAngles.y + Yaw, 0f) * Vector3.back * Dist; c.transform.LookAt(at); }
            var old = c.targetTexture; c.targetTexture = rt; c.Render(); c.targetTexture = old; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); RenderTexture.active = null; File.WriteAllBytes($"{dir}/{shot++:000}.jpg", tex.EncodeToJPG(85));
        }
        t += Time.deltaTime; if (t >= secs) Destroy(gameObject);
    }
    void OnDestroy() { Time.captureDeltaTime = 0f; log?.Dispose(); if (cam) Destroy(cam.gameObject); if (rt) rt.Release(); Destroy(rt); Destroy(tex); Busy = false; Player.DbgMove = null; Player.DbgAim = null; }
}

using UnityEngine;

// With a wall right in front of him the gun would go through it. Seen from the eye, a thing half as large at half the distance looks exactly the same: so gun, arms and body are drawn closer and smaller by as much as the wall needs,
// and the picture does not change at all. Only for the drawing: before anything else happens in the next frame (shots, steps, physics) everything has its own size again.
[DefaultExecutionOrder(30000)]   // after the camera, the gun and the hands
public class EyeSpace : MonoBehaviour
{
    public static EyeSpace I; public static float Last { get; private set; } = 1f;   // the share it was last drawn with
    Transform small; Vector3 at, scale; Camera cam;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { I = null; Last = 1f; }
    public static void Create(Player p) { if (I) return; I = p.gameObject.AddComponent<EyeSpace>(); I.cam = p.cam; p.gameObject.AddComponent<EyeSpaceBack>(); }
    public void Back() { if (!small) { small = null; return; } small.localPosition = at; small.localScale = scale; small = null; }
    void OnDisable() => Back();
    void LateUpdate()
    {
        Back(); Last = 1f; var p = Player.I; if (!p || !p.FirstPerson || p.car || !cam || p.body.Dead || p.body.Ragdolled || ArenaFilm.On || Hud.MenuOpen) return; Vector3 eye = cam.transform.position; Quaternion look = cam.transform.rotation; float k = 1f; bool own = p.ArtistOn;
        void See(Vector3 to) { Vector3 d = to - eye; float m = d.magnitude; if (m < 0.1f) return; if (Physics.Raycast(eye, d / m, out var h, m + 0.02f, 1 << 0, QueryTriggerInteraction.Ignore)) k = Mathf.Min(k, (h.distance - 0.02f) / (m + 0.02f)); }
        if (own) { See(eye + look * new Vector3(0.10f, -0.14f, 0.95f)); See(eye + look * new Vector3(0f, -0.06f, 0.95f)); See(eye + look * new Vector3(0.02f, -0.25f, 0.62f)); See(eye + look * new Vector3(-0.25f, -0.10f, 0.75f)); }
        else if (BodyView.On && !BodyView.Scoped) { if (p.arms.model && p.arms.Info != null) { var g = p.arms.model; Vector3 m = p.arms.Info.muzzle; See(g.TransformPoint(m)); See(g.TransformPoint(m + new Vector3(0f, 0.05f, -0.06f))); See(g.TransformPoint(p.arms.Sight + Vector3.forward * 0.08f)); See(g.TransformPoint(new Vector3(-0.05f, 0f, m.z - 0.25f))); } else return; }
        else return; if (k >= 0.999f) return; k = Mathf.Max(0.16f, k); Last = k; small = own ? cam.transform : p.body.transform; at = small.localPosition; scale = small.localScale; small.localScale = scale * k; if (!own) small.position = eye + (small.position - eye) * k;
    }
}
[DefaultExecutionOrder(-31000)] public class EyeSpaceBack : MonoBehaviour { void FixedUpdate() { if (EyeSpace.I) EyeSpace.I.Back(); } void Update() { if (EyeSpace.I) EyeSpace.I.Back(); } }

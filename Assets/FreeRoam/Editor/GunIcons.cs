using System.IO;
using UnityEditor;
using UnityEngine;

// The side-view pictures of the guns for the interface. In Play mode: GunIcons.Shoot() photographs every gun into _work/icons; Tools/make_gun_icons.py turns those into
// pale silhouettes in Resources/UI/Guns; GunIcons.Import() sets how Unity reads them.
public static class GunIcons
{
    public static string Shoot()
    {
        Directory.CreateDirectory("_work/icons"); int n = 0; var at = new Vector3(0f, -400f, 0f); const int W = 2048, H = 768;
        var cam = new GameObject("icon cam").AddComponent<Camera>(); cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.nearClipPlane = 0.01f; cam.farClipPlane = 6f; cam.cullingMask = 1 << Human.LAYER; cam.allowHDR = false; cam.enabled = false;
        var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt; cam.aspect = (float)W / H;
        Light Lamp(Vector3 p, float i) { var l = new GameObject("icon lamp").AddComponent<Light>(); l.type = LightType.Point; l.transform.position = at + p; l.range = 8f; l.intensity = i; return l; }
        var a = Lamp(new Vector3(1.6f, 1.4f, 0.5f), 9f); var b = Lamp(new Vector3(1.8f, -0.6f, -0.8f), 4f);
        foreach (var d in Guns.All)
        {
            if (d.melee) continue;
            var m = Guns.Model(d, null, out _); m.position = at; m.rotation = Quaternion.identity; var bb = new Bounds(); bool any = false;
            foreach (var r in m.GetComponentsInChildren<Renderer>()) { if (any) bb.Encapsulate(r.bounds); else { bb = r.bounds; any = true; } }
            cam.orthographicSize = Mathf.Max(bb.extents.y, bb.extents.z / cam.aspect) * 1.04f; cam.transform.SetPositionAndRotation(bb.center + Vector3.right * 2f, Quaternion.LookRotation(Vector3.left)); cam.Render(); cam.Render();
            RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0); t.Apply(); File.WriteAllBytes("_work/icons/" + d.model + ".png", t.EncodeToPNG()); RenderTexture.active = null; Object.DestroyImmediate(t); Object.DestroyImmediate(m.gameObject); n++;
        }
        cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(a.gameObject); Object.DestroyImmediate(b.gameObject); return n + " guns";
    }

    public static string Import()
    {
        AssetDatabase.Refresh(); int n = 0;
        foreach (var f in Directory.GetFiles("Assets/Resources/UI/Guns", "*.png"))
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/')); ti.npotScale = TextureImporterNPOTScale.None; ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp; ti.filterMode = FilterMode.Trilinear; ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.SaveAndReimport(); n++;
        }
        return n + " icons";
    }
}

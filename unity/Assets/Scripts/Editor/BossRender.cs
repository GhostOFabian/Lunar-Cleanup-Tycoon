// Fabian 03.12.: alle Bosse in Unity rendern (Kontrolle von Form und Farben). Menü „Lunar Cleanup/Bosse rendern“
// legt jeden Boss aus Resources/LC/Monster einzeln vor eine Kamera (vorne schräg und Seite) und speichert Temp/bosse/<name>_<n>.png.
// Läuft im Play-Modus weit weg vom Planeten, legt nur vorübergehende Objekte an (nichts wird in der Szene gespeichert).
using System.IO;
using LunarCleanup.Gameplay;
using UnityEditor;
using UnityEngine;

namespace LunarCleanup.EditorTools
{
    public static class BossRender
    {
        [MenuItem("Lunar Cleanup/Bosse rendern")]
        public static void Run()
        {
            if (!Application.isPlaying) { Debug.LogError("Bosse rendern: erst Play drücken (Materialien brauchen den laufenden Shader)"); return; }
            Directory.CreateDirectory("Temp/bosse");
            var root = new GameObject("BossRender") { hideFlags = HideFlags.DontSave }; root.transform.position = new Vector3(20000, 20000, 0); /* weit weg von Planet und Himmel */
            var camGo = new GameObject("Kamera") { hideFlags = HideFlags.DontSave }; camGo.transform.SetParent(root.transform);
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.06f, .07f, .1f); cam.fieldOfView = 30; cam.nearClipPlane = .1f; cam.farClipPlane = 500;
            var sun = new GameObject("Sonne") { hideFlags = HideFlags.DontSave }; sun.transform.SetParent(root.transform); var l = sun.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.6f; l.color = new Color(1f, .96f, .9f); sun.transform.rotation = Quaternion.Euler(40, -35, 0);
            var fill = new GameObject("Fuelllicht") { hideFlags = HideFlags.DontSave }; fill.transform.SetParent(root.transform); var l2 = fill.AddComponent<Light>(); l2.type = LightType.Directional; l2.intensity = .55f; l2.color = new Color(.6f, .7f, 1f); fill.transform.rotation = Quaternion.Euler(20, 150, 0);
            var oldAmb = RenderSettings.ambientLight; var oldMode = RenderSettings.ambientMode; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(.32f, .34f, .4f);
            var rt = new RenderTexture(900, 900, 24) { antiAliasing = 4 }; cam.targetTexture = rt; var tex = new Texture2D(900, 900, TextureFormat.RGB24, false);
            int n = 0;
            try
            {
                foreach (var f in Directory.GetFiles("Assets/Resources/LC/Monster", "*.obj"))
                {
                    string key = Path.GetFileNameWithoutExtension(f);
                    var holder = new GameObject(key) { hideFlags = HideFlags.DontSave }; holder.transform.SetParent(root.transform, false);
                    var m = LcKit.Spawn("Monster/" + key, holder.transform, Vector3.zero, 0, new Color(1f, .75f, .3f)); if (!m) { Object.DestroyImmediate(holder); continue; }
                    foreach (var t in holder.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.DontSave;
                    var b = new Bounds(holder.transform.position, Vector3.zero); bool first = true; foreach (var r in holder.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                    float rad = b.extents.magnitude; float dist = rad / Mathf.Sin(cam.fieldOfView * .5f * Mathf.Deg2Rad) * 1.05f;
                    var views = new[] { new Vector3(.75f, .35f, 1f), new Vector3(-1f, .2f, -.15f) };
                    for (int k = 0; k < views.Length; k++)
                    {
                        cam.transform.position = b.center + views[k].normalized * dist; cam.transform.LookAt(b.center);
                        cam.Render(); var prev = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 900, 900), 0, 0); tex.Apply(); RenderTexture.active = prev;
                        File.WriteAllBytes("Temp/bosse/" + key + "_" + k + ".png", tex.EncodeToPNG());
                    }
                    Object.DestroyImmediate(holder); n++;
                }
            }
            finally
            {
                cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(root);
                RenderSettings.ambientLight = oldAmb; RenderSettings.ambientMode = oldMode;
            }
            File.WriteAllText("Temp/bosse/fertig.txt", n + " Bosse");
            Debug.Log("Bosse rendern: " + n + " Bosse nach Temp/bosse");
        }
    }
}

// Fabian 03.12.: Unterbodenbeleuchtung für alle Fahrzeuge – nachts ein leuchtender Fleck unter jedem Fahrzeug, der beim Herauszoomen
// die Flotte wie Lichtpunkte über den Planeten ziehen lässt. Farbe: Leuchtfarbe des Skins, sonst die Fahrzeugfarbe aufgehellt.
using System.Collections.Generic;
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        readonly Dictionary<Color, Material> underMats = new Dictionary<Color, Material>(); readonly List<(Material m, Color c)> underList = new List<(Material, Color)>();
        /// <summary>Leuchtfleck unter ein Fahrzeug legen (Größe aus den Umrissen, etwas größer als das Fahrzeug).</summary>
        void AddUnderglow(GameObject root, Color body, bool fly)
        {
            if (!root) return; var sk = Skins.Active; var c = sk != null ? (sk.emit > 0 ? sk.glow : sk.trim) : Color.Lerp(body, Color.white, .35f);
            c = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1); var key = new Color(Mathf.Round(c.r * 20) / 20, Mathf.Round(c.g * 20) / 20, Mathf.Round(c.b * 20) / 20, 1);
            if (!underMats.TryGetValue(key, out var m)) { m = GlowMat(MeshKit.GlowTex(), new Color(key.r, key.g, key.b, 0)); underMats[key] = m; underList.Add((m, key)); }
            var t = root.transform; var b = new Bounds(t.position, Vector3.zero); foreach (var r in root.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            var ls = t.lossyScale.x > 1e-4f ? t.lossyScale.x : 1; float size = Mathf.Clamp(Mathf.Max(b.size.x, b.size.z) / ls * 1.7f, 2.2f, 9f);
            var g = MeshKit.Part(t, MeshKit.Quad, m, new Vector3(0, fly ? .2f : .07f, 0), new Vector3(size, size, 1), new Vector3(90, 0, 0)); g.name = "Unterbodenlicht"; NoShadow(g);
        }
        /// <summary>Jedes Bild: nachts kräftig, tagsüber aus.</summary>
        void UpdateUnderglow()
        {
            float a = Mathf.Clamp01((NightF - .15f) / .55f) * .85f;
            foreach (var (m, c) in underList) if (m) m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, a));
        }
    }
}

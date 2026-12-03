// Fabian 03.12.: Windräder am Basisrand (Upgrade „Windräder“, nur auf Planeten mit Atmosphäre). Rotoren drehen sich, bei Sturm schneller.
using System.Collections.Generic;
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        Transform windRoot; string windKey; readonly List<Transform> windRotors = new List<Transform>();
        void UpdateWind()
        {
            if (ps == null) return; int n = Game.WindOk(ps.pid) ? Game.Lvl("wind", ps) : 0; string key = ps.pid + "|" + n + "|" + ps.baseVersion;
            if (key != windKey)
            {
                windKey = key; if (windRoot) Destroy(windRoot.gameObject); windRoot = null; windRotors.Clear();
                if (n > 0)
                {
                    windRoot = new GameObject("Windräder").transform; windRoot.SetParent(baseRoot ? baseRoot.parent : transform, false);
                    var white = MeshKit.Mat(GameData.Hex("#e6eaf0"), .3f, .6f); var acc = MeshKit.Mat(ps.P.col0, .3f, .55f); var dark = MeshKit.Mat(GameData.Hex("#2b313c"), .3f, .4f);
                    float rb = BaseRadius() + 7f;
                    for (int i = 0; i < n; i++)
                    {
                        float a = 3.6f + i * .42f; var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (rb + (i % 2) * 3f); var d = pd.PlanDir(p);
                        var t = new GameObject("Windrad").transform; t.SetParent(windRoot, false); t.position = pd.Surf(d, 0); t.rotation = Quaternion.LookRotation(Tangent(p, -p.normalized), d);
                        MeshKit.Cyl(t, dark, new Vector3(0, .3f, 0), 1.0f, 1.1f, .6f, 16); MeshKit.Cyl(t, white, new Vector3(0, 5.5f, 0), .22f, .42f, 10.4f, 14);
                        MeshKit.Box(t, white, new Vector3(0, 10.9f, -.3f), new Vector3(.7f, .7f, 1.6f)); MeshKit.Box(t, acc, new Vector3(0, 10.9f, -1.05f), new Vector3(.72f, .72f, .1f));
                        var rot = new GameObject("Rotor").transform; rot.SetParent(t, false); rot.localPosition = new Vector3(0, 10.9f, .6f);
                        MeshKit.Ball(rot, white, Vector3.zero, .5f);
                        for (int k = 0; k < 3; k++) { var b = MeshKit.Box(rot, white, Quaternion.Euler(0, 0, k * 120) * new Vector3(0, 2.6f, 0), new Vector3(.38f, 5f, .08f), new Vector3(0, 0, k * 120)); if (k == 0) MeshKit.Box(rot, acc, new Vector3(0, 4.8f, 0), new Vector3(.4f, .5f, .1f)); }
                        windRotors.Add(rot);
                    }
                }
            }
            float sp = 70 * (Game.StormOn(ps) ? 2.2f : 1f);
            foreach (var r in windRotors) if (r) r.Rotate(Vector3.forward, sp * Time.deltaTime, Space.Self);
        }
    }
}

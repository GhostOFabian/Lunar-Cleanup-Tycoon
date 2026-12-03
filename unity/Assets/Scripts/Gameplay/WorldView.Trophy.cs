// Fabian 03.12.: Boss-Trophäe – nach dem ersten Sieg steht der Boss als kleine Statue auf einem goldenen Sockel am Rand der Basis.
using System.Linq;
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        Transform trophy; string trophyKey;
        void UpdateTrophy()
        {
            if (ps == null) return; var m = ps.sv.mon; var def = Game.MonOf(ps.pid);
            string key = ps.pid + "|" + (m != null && m.wins > 0) + "|" + ps.baseVersion;
            if (key == trophyKey) { if (trophy) trophy.GetChild(0).Rotate(Vector3.up, 8 * Time.deltaTime, Space.Self); return; }
            trophyKey = key; if (trophy) Destroy(trophy.gameObject); trophy = null;
            if (m == null || m.wins <= 0 || def == null) return;
            string path = LcKit.Has("Bosse/" + m.key) ? "Bosse/" + m.key : "Monster/" + m.key; if (!LcKit.Has(path)) return;
            /* freien Platz am Basisrand suchen: größter Abstand zu Gebäuden */
            float rb = BaseRadius() + 2.5f; Vector2 best = Vector2.right * rb; float bs = -1;
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2; var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rb; float md = float.MaxValue;
                foreach (var kv in ps.lay.pos) { float fp = GameData.Bld.ContainsKey(kv.Key) ? GameData.Bld[kv.Key].fp : 2; md = Mathf.Min(md, (kv.Value - p).magnitude - fp); }
                foreach (var o in ps.sv.outposts) { var op = (Vector2)pd.PlanLocal(pd.cells[o.cell].c); if (op.magnitude < 1e3f) { float ang = Vector2.Angle(op, p); md = Mathf.Min(md, ang * .3f); } }
                if (md > bs) { bs = md; best = p; }
            }
            var d = pd.PlanDir(best); trophy = new GameObject("Trophäe " + def.name).transform; trophy.SetParent(baseRoot ? baseRoot.parent : transform, false);
            trophy.position = pd.Surf(d, 0); trophy.rotation = Quaternion.LookRotation(Tangent(best, -best.normalized), d);
            var gold = MeshKit.Mat(GameData.Hex("#e3b341"), .9f, .8f); var dark = MeshKit.Mat(GameData.Hex("#2b313c"), .3f, .5f);
            var spin = new GameObject("Drehteller").transform; spin.SetParent(trophy, false);
            MeshKit.Cyl(trophy, dark, new Vector3(0, .25f, 0), 1.5f, 1.7f, .5f, 24); MeshKit.Cyl(trophy, gold, new Vector3(0, .65f, 0), 1.25f, 1.35f, .3f, 24);
            MeshKit.Box(trophy, gold, new Vector3(0, .4f, -1.55f), new Vector3(1.4f, .35f, .08f));
            var g = LcKit.Spawn(path, spin, new Vector3(0, .8f, 0), 180, def.col, null, .22f);
            if (g) { foreach (var an in g.GetComponentsInChildren<Animation>()) an.enabled = false; }
            var lamp = MeshKit.Glow(GameData.Hex("#ffd27a"), 1.2f); MeshKit.Ball(trophy, lamp, new Vector3(1.2f, .85f, 1.2f), .15f); MeshKit.Ball(trophy, lamp, new Vector3(-1.2f, .85f, 1.2f), .15f);
            trophy.GetChild(0).SetAsFirstSibling();
        }
    }
}

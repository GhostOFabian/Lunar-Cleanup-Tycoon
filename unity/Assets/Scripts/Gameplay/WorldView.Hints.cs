// Fabian 03.12.: schwacher Hinweis auf das nächste Puzzleteil (leichter, pulsierender Lichtschein), sobald das erste Teil gefunden ist.
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        GameObject hintGo; Material hintMat; int hintCell = -2; string hintFor;
        void UpdateHint()
        {
            if (ps == null) return; int c = Game.PieceHint(ps);
            if (hintFor != ps.pid || !hintGo) { if (hintGo) Destroy(hintGo); hintGo = null; hintCell = -2; hintFor = ps.pid; }
            if (c != hintCell)
            {
                hintCell = c; if (hintGo) Destroy(hintGo); hintGo = null;
                if (c >= 0)
                {
                    var d = pd.cells[c].c; hintGo = new GameObject("Puzzle-Hinweis"); hintGo.transform.SetParent(baseRoot, false); hintGo.transform.position = pd.Surf(d, 0); hintGo.transform.rotation = Quaternion.FromToRotation(Vector3.up, d);
                    hintMat = new Material(MeshKit.Unlit(new Color(.43f, .95f, .82f, .12f), true)); /* eigene Kopie – Unlit ist geteilt */
                    var beam = MeshKit.Part(hintGo.transform, MeshKit.CylMesh(.2f, 1.6f, 9f, 16), hintMat, new Vector3(0, 4.5f, 0), Vector3.one); NoShadow(beam);
                    var ring = MeshKit.Part(hintGo.transform, MeshKit.CylMesh(2.2f, 2.2f, .04f, 32), hintMat, new Vector3(0, .05f, 0), Vector3.one); NoShadow(ring);
                    if (PlayerPrefs.GetInt("LunarCleanup.HintTip", 0) == 0) { PlayerPrefs.SetInt("LunarCleanup.HintTip", 1); Game.Toast("Ein schwaches Leuchten zeigt dir, wo das nächste Puzzleteil liegt", "good"); }
                }
            }
            if (hintMat) { var col = hintMat.color; col.a = .05f + .07f * (.5f + .5f * Mathf.Sin(Time.time * 1.6f)); hintMat.color = col; hintMat.SetColor("_BaseColor", col); }
        }
    }
}

// Fabian 02.12.: dein Putzflitzer in der Welt – parkt, wo du ausgestiegen bist; beim Fahren drehen Räder und Bürste,
// nachts leuchten die Scheinwerfer (immer etwas, solange du fährst). Wird bei jedem Planetenwechsel neu gebaut.
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        Models.VehicleParts car; string carFor; Vector3 carLast; float carSpin;
        public Vector3 CarPos => car != null && car.root ? car.root.transform.position : Vector3.zero;
        void UpdateCar()
        {
            if (ps == null) return;
            bool on = Game.DriveOpen;
            if (car != null && (!on || carFor != ps.pid || !car.root)) { if (car.root) Destroy(car.root); car = null; }
            if (!on) return;
            if (car == null)
            {
                car = LcKit.Car(GameData.Hex("#6ff2d2")); if (car == null) return; carFor = ps.pid;
                car.root.transform.SetParent(vehRoot, false); AddHeadlight(car); Game.CarPose(ps, out var d0, out _); car.root.transform.position = pd.Surf(d0, 0); carLast = car.root.transform.position;
            }
            Game.CarPose(ps, out var d, out var h);
            var tr = car.root.transform; var up = Vector3.Slerp(d, pd.SurfNormal(d), .85f); var f = h - up * Vector3.Dot(h, up);
            var target = pd.Surf(d, 0); tr.position = target; if (f.sqrMagnitude > 1e-6f) tr.rotation = Quaternion.Slerp(tr.rotation, Quaternion.LookRotation(f.normalized, up), 1 - Mathf.Exp(-14 * Time.deltaTime));
            float mv = (target - carLast).magnitude * Mathf.Sign(Game.DriveV); carLast = target;
            foreach (var w in car.wheels) w.Rotate(Vector3.up, mv / .36f * Mathf.Rad2Deg, Space.Self);
            /* 02.12. (Fabian): Walze und Seitenbesen drehen sich, solange du drin sitzt – schneller, wenn du fährst */
            carSpin = Mathf.Lerp(carSpin, Game.Driving ? .35f + .65f * Mathf.Clamp01(Game.DriveV / 4f) : 0, 1 - Mathf.Exp(-4 * Time.deltaTime));
            if (car.tool) car.tool.Rotate(Vector3.up, -1100 * carSpin * Time.deltaTime, Space.Self);
            for (int i = 0; i < car.sweep.Length; i++) car.sweep[i].Rotate(Vector3.up, (i == 0 ? 1 : -1) * 720 * carSpin * Time.deltaTime, Space.Self);
            float nf = Mathf.Clamp01((NightF - .2f) / .6f), lit = Game.Driving ? Mathf.Max(.35f, nf) : nf;
            if (car.head) { car.head.intensity = 3f * lit; car.head.enabled = lit > .02f; }
            if (Game.Driving && Mathf.Abs(Game.DriveV) > 1f && Random.value < Time.deltaTime * 14) { var c = pd.CellOf(d); if (c >= 0 && !ps.clean[c]) EmitDust((d + h * 1.6f / pd.R).normalized, GameData.Dirt[pd.cells[c].type].lightC, 3); }
        }
    }
}

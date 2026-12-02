// Fabian 02.12.: dein Putzflitzer in der Welt – parkt, wo du ausgestiegen bist; beim Fahren drehen Räder, Walze und Seitenbesen,
// nachts leuchten die Scheinwerfer (immer etwas, solange du fährst). Mit dem Upgrade „Putzgleiter“ wird daraus ein Fluggerät,
// das in 3 m Höhe schwebt, sich in Kurven neigt und beim Aussteigen landet. Wird bei jedem Planetenwechsel neu gebaut.
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        Models.VehicleParts car; string carFor; Vector3 carLast, carH; float carSpin, carAlt, carBank; bool carFly;
        public Vector3 CarPos => car != null && car.root ? car.root.transform.position : Vector3.zero;
        void UpdateCar()
        {
            if (ps == null) return;
            bool on = Game.DriveOpen, fly = on && Game.Flying;
            if (car != null && (!on || carFor != ps.pid || !car.root || carFly != fly)) { if (car.root) Destroy(car.root); car = null; }
            if (!on) return;
            if (car == null)
            {
                car = fly ? LcKit.Glider(GameData.Hex("#6ff2d2")) : LcKit.Car(GameData.Hex("#6ff2d2")); if (car == null) return; carFor = ps.pid; carFly = fly;
                car.root.transform.SetParent(vehRoot, false); AddHeadlight(car); if (fly) { var beam = car.root.transform.Find("Lichtkegel"); if (beam) { glowRends.Remove(beam.GetComponent<MeshRenderer>()); Destroy(beam.gameObject); } } /* kein Lichtkegel in der Luft */ Game.CarPose(ps, out var d0, out carH); carAlt = fly && Game.Driving ? 3.2f : 0; car.root.transform.position = pd.Surf(d0, carAlt); carLast = car.root.transform.position;
            }
            Game.CarPose(ps, out var d, out var h);
            var tr = car.root.transform;
            carAlt = Mathf.Lerp(carAlt, fly && Game.Driving ? 3.2f + .15f * Mathf.Sin(Time.time * 2.1f) : 0, 1 - Mathf.Exp(-2.5f * Time.deltaTime));
            var up = fly ? d : Vector3.Slerp(d, pd.SurfNormal(d), .85f);
            if (fly) { float turn = Vector3.SignedAngle(carH, h, d) / Mathf.Max(Time.deltaTime, 1e-3f); carBank = Mathf.Lerp(carBank, Mathf.Clamp(-turn * .12f, -28, 28), 1 - Mathf.Exp(-5 * Time.deltaTime)); }
            carH = h;
            var f = h - up * Vector3.Dot(h, up);
            var target = pd.Surf(d, carAlt); tr.position = target;
            if (f.sqrMagnitude > 1e-6f) { var rot = Quaternion.LookRotation(f.normalized, up); if (fly) rot = rot * Quaternion.Euler(-Game.DriveV * 1.2f, 0, carBank); tr.rotation = Quaternion.Slerp(tr.rotation, rot, 1 - Mathf.Exp(-14 * Time.deltaTime)); }
            float mv = (target - carLast).magnitude; carLast = target;
            foreach (var w in car.wheels) w.Rotate(Vector3.up, mv / .36f * Mathf.Rad2Deg, Space.Self);
            /* 02.12. (Fabian): Walze, Seitenbesen und Propeller drehen sich, solange du drin sitzt – schneller, wenn du fährst */
            carSpin = Mathf.Lerp(carSpin, Game.Driving ? .35f + .65f * Mathf.Clamp01(Game.DriveV / 4f) : 0, 1 - Mathf.Exp(-4 * Time.deltaTime));
            if (car.tool) car.tool.Rotate(Vector3.up, (fly ? 600 : -1100) * carSpin * Time.deltaTime, Space.Self);
            for (int i = 0; i < car.sweep.Length; i++) car.sweep[i].Rotate(Vector3.up, (i % 2 == 0 ? 1 : -1) * (fly ? 2400 : 720) * (fly ? Mathf.Max(carSpin, carAlt > .3f ? .6f : 0) : carSpin) * Time.deltaTime, Space.Self);
            float nf = Mathf.Clamp01((NightF - .2f) / .6f), lit = Game.Driving ? Mathf.Max(.35f, nf) : nf;
            if (car.head) { car.head.intensity = 3f * lit; car.head.enabled = lit > .02f; }
            if (Game.Driving && Game.DriveV > 1f && Random.value < Time.deltaTime * 14) { var c = pd.CellOf(d); if (c >= 0 && !ps.clean[c]) EmitDust(fly ? d : (d + h * 1.6f / pd.R).normalized, GameData.Dirt[pd.cells[c].type].lightC, 3); }
        }
    }
}

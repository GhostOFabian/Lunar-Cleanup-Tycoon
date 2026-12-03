// Fabian 03.12.: Wasserwerfer auf dem Putzflitzer – spritzt im Bogen auf den Boss, solange du nah genug dran bist (Game.CarFiring).
using LunarCleanup.Core;
using UnityEngine;

namespace LunarCleanup.Gameplay
{
    public partial class WorldView
    {
        LineRenderer carJet; Transform carCannon; float carJetWob;
        void UpdateCarJet()
        {
            bool on = Game.CarFiring && car != null && car.root && monBody;
            if (on && !carCannon)
            {
                carCannon = new GameObject("Wasserwerfer").transform; carCannon.SetParent(car.root.transform, false); carCannon.localPosition = new Vector3(0, 1.55f, .3f);
                var dark = MeshKit.Mat(new Color(.15f, .17f, .2f), .5f, .5f); var chrome = MeshKit.Mat(new Color(.8f, .82f, .86f), .9f, .85f);
                MeshKit.Cyl(carCannon, dark, Vector3.zero, .28f, .32f, .25f, 14); MeshKit.Cyl(carCannon, chrome, new Vector3(0, .15f, .45f), .09f, .12f, .9f, 12, new Vector3(90, 0, 0));
            }
            if (on && !carJet)
            {
                var g = new GameObject("Flitzer-Strahl"); g.transform.SetParent(transform, false); carJet = g.AddComponent<LineRenderer>(); carJet.positionCount = 14; carJet.useWorldSpace = true; carJet.numCapVertices = 4;
                carJet.widthCurve = new AnimationCurve(new Keyframe(0, .08f), new Keyframe(.6f, .25f), new Keyframe(1, .55f)); carJet.material = MeshKit.Unlit(new Color(.75f, .9f, 1f, 1f), true);
                var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(new Color(.9f, .97f, 1f), 0), new GradientColorKey(new Color(.55f, .8f, 1f), 1) }, new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(.3f, 1) }); carJet.colorGradient = gr;
                carJet.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (carJet) carJet.enabled = on; if (!on) return;
            var up = car.root.transform.up; var to = monBody.position + monBody.up * 3f;
            var aim = to - carCannon.position; aim -= up * Vector3.Dot(aim, up); if (aim.sqrMagnitude > .01f) carCannon.rotation = Quaternion.LookRotation(aim.normalized, up);
            var from = carCannon.position + carCannon.forward * .9f + carCannon.up * .15f; float dist = (to - from).magnitude, h = Mathf.Clamp(dist * .12f, .3f, 2.5f); carJetWob += Time.deltaTime * 9;
            var side = Vector3.Cross(to - from, up).normalized;
            for (int k = 0; k < carJet.positionCount; k++) { float s = k / (carJet.positionCount - 1f); carJet.SetPosition(k, Vector3.Lerp(from, to, s) + up * (4 * h * s * (1 - s)) + side * (Mathf.Sin(carJetWob + s * 7) * .06f * s)); }
            if (Random.value < Time.deltaTime * 6) EmitDust(to.normalized, WaterC, 2);
        }
    }
}

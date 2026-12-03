// Fabian 03.12.: Lebensanzeige für Bosse – Leiste oben mit Name, Lebensbalken (wird bei Wut rot und pulsiert), Prozent und Squad-Lage.
// Bleibt auch beim Fahren sichtbar. Tippen öffnet die Einsatzzentrale.
using LunarCleanup.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LunarCleanup.UI
{
    public partial class Hud
    {
        GameObject bossGo; RectTransform bossFill, bossGhost; TextMeshProUGUI bossName, bossPct, bossSub; Image bossFillImg; float bossShown = 1, bossGhostV = 1;
        void BuildBoss()
        {
            var b = UiKit.Btn(root, "Boss", () => OpenSheet("squad"), new Color(.08f, .04f, .06f, .82f), 14); bossGo = b.gameObject;
            ((RectTransform)b.transform).Anchor(0, 1, 1, 1, 12, -298, 12, 240); /* unter der Zielkarte */
            bossName = UiKit.Text(b.transform, "Name", "", 14, Pal.Ink, true, FontStyles.Bold); bossName.rectTransform.Anchor(0, 1, .7f, 1, 14, -24, 0, 6); bossName.textWrappingMode = TextWrappingModes.NoWrap;
            bossPct = UiKit.Text(b.transform, "Prozent", "", 14, Pal.Credit, true, FontStyles.Bold, TextAlignmentOptions.Right); bossPct.rectTransform.Anchor(.7f, 1, 1, 1, 0, -24, 14, 6);
            var bar = UiKit.Glass(b.transform, "Balken", new Color(1, 1, 1, .08f), 4); bar.raycastTarget = false; bar.rectTransform.Anchor(0, 0, 1, 0, 14, 20, 14, -34);
            var ghost = UiKit.Glass(bar.transform, "Schaden", new Color(1f, .85f, .5f, .55f), 4); ghost.raycastTarget = false; bossGhost = ghost.rectTransform; bossGhost.Anchor(0, 0, 1, 1);
            bossFillImg = UiKit.Glass(bar.transform, "Leben", new Color(.95f, .35f, .25f), 4); bossFillImg.raycastTarget = false; bossFill = bossFillImg.rectTransform; bossFill.Anchor(0, 0, 1, 1);
            for (int i = 1; i < 4; i++) { var tick = UiKit.Glass(bar.transform, "Strich", new Color(0, 0, 0, .35f), 0); tick.raycastTarget = false; tick.rectTransform.Anchor(i / 4f, 0, i / 4f, 1, -1, 0, -1, 0); }
            bossSub = UiKit.Text(b.transform, "Lage", "", 10, Pal.Ink2, false); bossSub.rectTransform.Anchor(0, 0, 1, 0, 14, 3, 14, -18); bossSub.textWrappingMode = TextWrappingModes.NoWrap;
            bossGo.SetActive(false);
        }
        void UpdateBoss()
        {
            if (!bossGo) return; var ps = Game.Cur; bool on = ps != null && Game.MonOpen(ps) && Game.MonActive(ps) && !MenuOpen;
            if (bossGo.activeSelf != on) bossGo.SetActive(on); if (!on) { bossShown = 1; bossGhostV = 1; return; }
            var m = ps.sv.mon; var def = Game.MonOf(ps.pid); float v = Mathf.Clamp01(m.hp / Mathf.Max(1, m.hp0));
            bossShown = Mathf.MoveTowards(bossShown, v, Time.unscaledDeltaTime * 1.5f); bossGhostV = Mathf.MoveTowards(bossGhostV, bossShown, Time.unscaledDeltaTime * .25f);
            UiKit.SetFill(bossFill, bossShown); UiKit.SetFill(bossGhost, Mathf.Max(bossGhostV, bossShown));
            bool rage = m.phase > 0; float pulse = rage ? .75f + .25f * Mathf.Sin(Time.unscaledTime * 8) : 1;
            bossFillImg.color = Color.Lerp(new Color(.95f, .65f, .2f), new Color(.95f, .22f, .2f), 1 - v) * pulse;
            bossName.text = def.name + (rage ? " · wütend" : ""); bossPct.text = Mathf.CeilToInt(v * 100) + " %";
            int fight = 0, go = 0, rep = 0; foreach (var x in ps.sv.squad) { if (x.mode == "fight") fight++; else if (x.mode == "go") go++; else if (x.mode == "back" || x.hp < Game.UnitHp(ps, Game.UnitOf(x.type)) * .99f) rep++; }
            float dist = Game.MonDist(ps);
            bossSub.text = (fight > 0 ? fight + " im Kampf" : go > 0 ? go + " unterwegs" : ps.sv.squad.Count == 0 ? "Noch kein Squad" : "Squad an der Basis") + (rep > 0 ? " · " + rep + " in Reparatur" : "") + " · " + Mathf.RoundToInt(dist) + " m entfernt" + (Game.LootLeft(ps) > 0 ? " · Beute: " + Game.LootLeft(ps) : "");
        }
    }
}

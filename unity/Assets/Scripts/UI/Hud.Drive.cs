// Fabian 02.12.: Knopf „Fahren“ unten rechts und ein Lenkstick links, solange du im Putzflitzer sitzt.
using LunarCleanup.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LunarCleanup.UI
{
    public partial class Hud
    {
        public static Vector2 DriveStick;   /* −1…1, x lenkt, y gibt Gas */
        GameObject driveBtn, stickGo; TextMeshProUGUI driveTxt; Image driveIcon; string driveLbl;
        void BuildDrive()
        {
            var b = UiKit.Btn(root, "Fahren", () => { if (Game.Driving) Game.StopDrive(); else Game.StartDrive(); }, Pal.Glass, 16); driveBtn = b.gameObject; tutTargets["drive"] = (RectTransform)b.transform; /* 04.12.: nicht in bottomBtns – sonst taucht „Fahren“ ohne Flitzer wieder auf */
            ((RectTransform)b.transform).Anchor(1, 0, 1, 0, -64, 206, 12, -258);
            driveIcon = UiKit.Img(b.transform, "Icon", UiKit.Icon("car"), Pal.Clean); driveIcon.rectTransform.Anchor(.5f, .5f, .5f, .5f, -13, -9, -13, -17);
            driveTxt = UiKit.Text(b.transform, "Text", "Fahren", 9, Pal.Ink, false, FontStyles.Bold, TextAlignmentOptions.Center); driveTxt.rectTransform.Anchor(0, 0, 1, 0, 0, 2, 0, -14); driveTxt.textWrappingMode = TextWrappingModes.NoWrap;
            var pad = UiKit.Glass(root, "Lenkstick", new Color(.05f, .09f, .14f, .42f), 88); pad.raycastTarget = true; ((RectTransform)pad.transform).Anchor(.5f, 0, .5f, 0, -88, 34, -88, -210); /* Fabian 03.12.: mittig unten, größer */ stickGo = pad.gameObject;
            var knob = UiKit.Glass(pad.transform, "Knopf", new Color(.43f, .95f, .82f, .85f), 22); knob.raycastTarget = false; knob.rectTransform.Anchor(.5f, .5f, .5f, .5f, -22, -22, -22, -22);
            var st = pad.gameObject.AddComponent<DriveStickUi>(); st.knob = knob.rectTransform;
            var hint = UiKit.Text(pad.transform, "Hinweis", "Lenken", 10, Pal.Ink2, false, FontStyles.Normal, TextAlignmentOptions.Center); hint.rectTransform.Anchor(0, 1, 1, 1, 0, 0, 0, -16);
            /* Fabian 03.12.: Beute-Anzeige beim Fahren mit Pfeil zur nächsten Kiste */
            var lp = UiKit.Glass(pad.transform, "Beute", new Color(.05f, .09f, .14f, .7f), 16); lp.raycastTarget = false; lp.rectTransform.Anchor(.5f, 1, .5f, 1, -125, 26, -125, -60); lootPill = lp.gameObject;
            lootArrow = UiKit.Img(lp.transform, "Pfeil", UiKit.Icon("up"), Pal.Credit).rectTransform; lootArrow.Anchor(0, .5f, 0, .5f, 8, -12, -32, -12); lootArrow.GetComponent<Image>().raycastTarget = false;
            lootTxt = UiKit.Text(lp.transform, "Text", "", 13, Pal.Ink, true, FontStyles.Bold); lootTxt.rectTransform.Anchor(0, 0, 1, 1, 40, 0, 10, 0); lootTxt.alignment = TextAlignmentOptions.MidlineLeft; lootTxt.raycastTarget = false; lootPill.SetActive(false);
            stickGo.SetActive(false);
        }
        GameObject lootPill; RectTransform lootArrow; TextMeshProUGUI lootTxt; int lootShown = -1;
        void UpdateLootPill()
        {
            var ps = Game.Cur; int n = Game.LootLeft(ps); bool on = n > 0 && Game.Driving; if (lootPill.activeSelf != on) lootPill.SetActive(on); if (!on) return;
            if (n != lootShown) { lootShown = n; lootTxt.text = "Beute: noch " + n + (n == 1 ? " Kiste" : " Kisten"); }
            var cam = Camera.main; if (!cam) return; Game.CarPose(ps, out var cd, out _); Vector3 best = Vector3.zero; float bd = float.MaxValue;
            foreach (var l in ps.sv.mon.loot) { float d = ps.pd.Arc(l.d, cd); if (d < bd) { bd = d; best = l.d; } }
            Vector3 bs = cam.WorldToScreenPoint(ps.pd.Surf(best)); Vector2 a = cam.WorldToScreenPoint(ps.pd.Surf(cd)); var v = (Vector2)bs - a; if (bs.z < 0) v = -v; /* hinter der Kamera */
            if (v.sqrMagnitude > 1) lootArrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90);
        }
        void UpdateDrive()
        {
            if (!driveBtn) return; bool open = Game.DriveOpen && !MenuOpen, vis = open && Game.Icp == null && !SheetOpen;
            if (driveBtn.activeSelf != vis) driveBtn.SetActive(vis);
            if (!open && Game.Driving) Game.StopDrive();
            bool d = Game.Driving; string t = d ? (Game.Flying ? "Landen" : "Aussteigen") : Game.Flying ? "Fliegen" : "Fahren"; if (driveLbl != t) { driveLbl = t; driveTxt.text = t; }
            driveIcon.color = d ? Pal.Ink : Pal.Clean; driveBtn.GetComponent<Image>().color = d ? new Color(.2f, .55f, .47f, .95f) : Pal.Glass;
            bool show = d && !SheetOpen; if (stickGo.activeSelf != show) stickGo.SetActive(show); if (!show) DriveStick = Vector2.zero;
            DriveFade(show && !Game.Tut); if (lootPill) UpdateLootPill();
        }
        /* Fabian 03.12.: beim Fahren ist die Oberfläche ausgeblendet – nur Lenkkreuz, Aussteigen, Behälter und Meldungen bleiben */
        readonly System.Collections.Generic.List<CanvasGroup> driveHide = new System.Collections.Generic.List<CanvasGroup>(); float driveA = 1;
        public static bool DriveClean;
        void DriveFade(bool clean)
        {
            DriveClean = clean;
            if (driveHide.Count == 0)
            {   /* aufeinanderfolgende ausblendbare Teile in je eine Hülle mit eigener CanvasGroup (Reihenfolge bleibt, vorhandene CanvasGroups bleiben unberührt) */
                var kids = new System.Collections.Generic.List<Transform>(); foreach (Transform t in root) kids.Add(t);
                RectTransform hull = null;
                foreach (var t in kids)
                {
                    bool keep = t == driveBtn.transform || t == stickGo.transform || t == toastBox || t == floatLayer || t == handImg.transform || (bossGo && t == bossGo.transform);
                    if (keep) { hull = null; continue; }
                    if (hull == null) { hull = UiKit.Rt(root, "Fahrhülle").Anchor(0, 0, 1, 1); hull.SetSiblingIndex(t.GetSiblingIndex()); var cg = hull.gameObject.AddComponent<CanvasGroup>(); driveHide.Add(cg); }
                    t.SetParent(hull, false);
                }
            }
            float goal = clean ? 0 : 1; if (Mathf.Approximately(driveA, goal)) return;
            driveA = Mathf.MoveTowards(driveA, goal, Time.unscaledDeltaTime * 5);
            foreach (var cg in driveHide) if (cg) { cg.alpha = driveA; cg.blocksRaycasts = driveA > .5f; cg.interactable = driveA > .5f; }
        }
    }
    /// <summary>Lenkstick: Finger auf das Feld und ziehen; loslassen = anhalten.</summary>
    public class DriveStickUi : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform knob; RectTransform rt;
        void Awake() { rt = (RectTransform)transform; }
        void Set(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var lp); float r = rt.rect.width * .5f - 10;
            var v = Vector2.ClampMagnitude((lp - rt.rect.center) / r, 1); knob.anchoredPosition = v * r; Hud.DriveStick = v;
        }
        public void OnPointerDown(PointerEventData e) => Set(e);
        public void OnDrag(PointerEventData e) => Set(e);
        public void OnPointerUp(PointerEventData e) { knob.anchoredPosition = Vector2.zero; Hud.DriveStick = Vector2.zero; }
        void OnDisable() { if (knob) knob.anchoredPosition = Vector2.zero; Hud.DriveStick = Vector2.zero; }
    }
}

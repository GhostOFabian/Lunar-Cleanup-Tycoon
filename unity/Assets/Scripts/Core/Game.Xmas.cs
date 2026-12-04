// Fabian 03.12.: Weihnachts-Event (1.–31. Dezember). Schnee, Lichterketten und Weihnachtsbaum in der Basis (Ansicht), und ab und zu
// landet ein Rentierschlitten mit einem Geschenk in der Nähe der Basis. Einsammeln: drüberwischen oder mit dem Flitzer drüberfahren.
// Jedes Geschenk bringt Credits; nach 5 Geschenken gibt es die Weihnachts-Flotte (Skin). Nur live, nicht offline, nicht im Tutorial.
using System;
using System.Linq;
using UnityEngine;

namespace LunarCleanup.Core
{
    public static partial class Game
    {
        public static bool DevXmas, DevNoXmas; /* 04.12.: App-Store-Bilder ohne Schnee */ public const int XMAS_SKIN_AT = 5; public const float XMAS_EVERY = 240f;
        public static bool Xmas => !DevNoXmas && (DevXmas || DateTime.Now.Month == 12);
        public static event Action<Vector3> OnSleigh;
        public static string DevSleigh() { DevXmas = true; S.xmasT = XMAS_EVERY; return "Schlitten kommt"; }
        static void XmasStep(float dt)
        {
            if (!Xmas || Offline || Tut || Hard || S == null) return; var ps = Cur; if (ps.sv.giftOn) return;
            S.xmasT += dt; if (S.xmasT < XMAS_EVERY) return; S.xmasT = 0;
            if (!DropSpot(ps, out var gd)) return; ps.sv.giftOn = true; ps.sv.giftKind = ""; ps.sv.giftD = gd; OnSleigh?.Invoke(ps.sv.giftD);
            Toast("Ho ho ho! Ein Rentierschlitten hat ein Geschenk abgeworfen – sammel es ein", "good");
        }
        static bool DropSpot(PState ps, out Vector3 d)
        {
            var pd = ps.pd; var rnd = new System.Random(Environment.TickCount); d = Vector3.up;
            for (int k = 0; k < 80; k++)
            {
                int id = rnd.Next(pd.N); var cl = pd.cells[id]; if (cl.IsBase || cl.Wet || cl.ring < 2 || cl.ring > 5 || !ps.clean[id] || ps.sv.rigs.Any(r => r.cell == id)) continue;
                float a = (float)rnd.NextDouble() * 6.283f, r0 = (float)rnd.NextDouble() * cl.H * .4f; d = pd.ToDir(cl, Mathf.Cos(a) * r0, Mathf.Sin(a) * r0); return true;
            }
            return false;
        }
        /// <summary>03.12. (Fabian): ein vorbeifliegender Frachter wirft ab und zu eine Versorgungskiste ab (das ganze Jahr).</summary>
        public static void ShipDrop()
        {
            if (Offline || Tut || Hard || S == null) return; var ps = Cur; if (ps.sv.giftOn || !DropSpot(ps, out var d)) return;
            ps.sv.giftOn = true; ps.sv.giftKind = "kiste"; ps.sv.giftD = d; Toast("Ein Frachter hat eine Versorgungskiste abgeworfen – sammel sie ein", "good");
        }
        static void GiftTouch(PState ps, Vector3 d, float radius)
        {
            if (!ps.sv.giftOn || ps.pd.Arc(ps.sv.giftD, d) > radius) return; ps.sv.giftOn = false;
            if (ps.sv.giftKind == "kiste") { double k = Platform.PackCredits(.1, 1500); Earn(k); FloatTxt(ps.sv.giftD, "+" + Fmt(k) + " Cr", "big"); Toast("Versorgungskiste: +" + Fmt(k) + " Cr", "good"); return; }
            S.gifts++;
            double cr = Platform.PackCredits(.25, 3000); Earn(cr); FloatTxt(ps.sv.giftD, "+" + Fmt(cr) + " Cr", "big");
            Toast("Geschenk " + S.gifts + (S.gifts < XMAS_SKIN_AT ? " / " + XMAS_SKIN_AT + " · +" + Fmt(cr) + " Cr" : " · +" + Fmt(cr) + " Cr"), "good");
            if (S.gifts == XMAS_SKIN_AT) Toast("Neuer Skin: Weihnachts-Flotte – leg ihn im Shop unter „Skins & Farben“ an", "good");
        }
    }
}

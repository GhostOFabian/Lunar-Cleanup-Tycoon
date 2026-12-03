// Fabian 08.11.: „Das Spiel ist nicht innovativ, es hält mich nicht.“ – Experiment auf dem Mond (beide Modi):
// 1. Unter dem Dreck liegt ein Geheimnis: eine leuchtende Sternkarte im Boden, die nur sauber zu sehen ist. Beim Freilegen
//    schaltet das Logbuch Stück für Stück eine Geschichte frei.
// 2. Dreck, der sich wehrt: schwarzer Schleim liegt auf der Karte, breitet sich aus und lässt sich nur von Hand wegwischen –
//    Fahrzeuge meiden ihn. Dafür gibt er Kristalle.
// 3. Ein klares Ende: 3 Sterne (sauber · Geheimnis · unter 45 min Spielzeit auf dem Planeten).
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LunarCleanup.Core
{
    public static partial class Game
    {
        public const float GOO_T = 45f, GOO_SEED_T = 150f, STAR_TIME = 3600f; public const int GOO_MAX = 14, GOO_CR = 2;
        public static bool SecretOn(PState ps) => ps != null && Glyphs.ContainsKey(ps.pid) && Logs.ContainsKey(ps.pid); /* 08.11.: alle Planeten */
        /// <summary>08.11.: Das Geheimnis zeigt sich erst, wenn du die ersten Linien selbst freigelegt hast – vorher kein Hinweis.</summary>
        public static bool SecretKnown(PState ps) => SecretOn(ps) && ps.sv.secretBeat > 0;
        public static bool IsGoo(PState ps, int c) => ps.sv.goo != null && ps.sv.goo.Contains(c);
        /// <summary>Anteil der Sternkarte, der sauber und schleimfrei ist (0..1).</summary>
        public static float SecretProgress(PState ps)
        {
            if (!SecretOn(ps)) return 0; var g = ps.pd.GlyphCells; if (g.Count == 0) return 0;
            return PiecesFound(ps) / (float)g.Count;
        }
        public static (string title, string text)[] SecretLog(PState ps) => Logs.TryGetValue(ps.pid, out var l) ? l : new (string, string)[0];
        public static string GlyphName(PState ps) => Glyphs.TryGetValue(ps.pid, out var g) ? g.name : "Zeichen";
        public static int StarCount(PState ps) { int s = ps.sv.stars; return (s & 1) + ((s >> 1) & 1) + ((s >> 2) & 1); }
        public static string StarText(PState ps) { string r = ""; for (int i = 0; i < 3; i++) r += (ps.sv.stars & (1 << i)) != 0 ? "★" : "☆"; return r; }
        public static readonly string[] StarNames = { "Planet komplett sauber", "Alle Puzzleteile gefunden", "Alle Teile schnell gefunden" };
        /// <summary>Fabian 03.12.: Zeitlimit für den 3. Stern wächst mit der Planetengröße (Mars 60 min … Poltergeist ~7 h) – vorher 60 min überall, auf großen Planeten unmöglich.
        /// Die Uhr läuft erst ab dem ersten gefundenen Teil, nur wenn du dort bist und nicht während der Offline-Zeit.</summary>
        public static float StarTime(PState ps) => 60f * Mathf.Max(60f, Mathf.Round(60f * Mathf.Pow(ps.pd.N / 642f, .6f) / 5f) * 5f);
        public static string StarName(PState ps, int i) => i == 2 ? "Schnell: alle Teile in unter " + DurTxt(StarTime(ps)) : StarNames[i];
        public static event Action<PState> OnStory; public static bool StoryNew; static float gooToastT = -999;

        /// <summary>Je Schritt (live und offline gleich): Schleim säen und ausbreiten, Logbuch und Sterne prüfen.</summary>
        static void SecretStep(PState ps, float dt)
        {
            if (!SecretOn(ps)) return; var sv = ps.sv; if (sv.goo == null) sv.goo = new List<int>();
            var glyph = ps.pd.GlyphCells; if (glyph.Count == 0) return;
            sv.goo.RemoveAll(c => c < 0 || c >= ps.pd.N || (ps.clean[c] && !ps.act.ContainsKey(c)));
            if (sv.pieceN != glyph.Count) { sv.pieceN = glyph.Count; sv.pieceMask = 0; } /* Teilezahl geändert (Update) – neu zählen */
            PieceCheck(ps); float prog = SecretProgress(ps);
            if (prog < 1 && ps.pid == S.planet && !Offline && sv.pieceMask != 0) sv.secretT += dt; /* 03.12.: erst ab dem ersten Teil, nicht offline */ /* Uhr für den dritten Stern: läuft, solange du auf dem Mond bist und die Karte noch nicht frei ist */
            // säen: solange die Karte noch nicht frei ist, liegt immer etwas Schleim auf ihr
            if (prog < 1)
            {
                sv.gooSeedT += dt;
                if (sv.goo.Count < 3 && (sv.gooSeedT >= GOO_SEED_T || sv.goo.Count == 0))
                {
                    sv.gooSeedT = 0; var cand = glyph.Where(c => !ps.clean[c] && !IsGoo(ps, c) && !ps.pd.cells[c].IsBase && (ps.sv.pieceMask & (1 << ps.pd.PieceOf(c))) == 0).ToList();
                    if (cand.Count > 0 && !Offline && PlayerPrefs.GetInt("LunarCleanup.GooTip", 0) == 0 && ps.pid == S.planet) { PlayerPrefs.SetInt("LunarCleanup.GooTip", 1); Toast("Schwarzer Schleim! Er breitet sich aus und Fahrzeuge meiden ihn – wisch ihn selbst weg, er gibt Kristalle", "bad"); }
                    if (cand.Count > 0) { int n = sv.goo.Count == 0 ? Mathf.Min(3, cand.Count) : 1; for (int i = 0; i < n; i++) { int c = cand[fr.Next(cand.Count)]; if (!sv.goo.Contains(c)) { sv.goo.Add(c); ps.dirtyCells.Add(c); } } }
                }
            }
            // ausbreiten
            sv.gooT += dt;
            if (sv.gooT >= GOO_T)
            {
                sv.gooT = 0; int grown = 0;
                foreach (int c in sv.goo.ToList())
                {
                    if (sv.goo.Count >= GOO_MAX || fr.NextDouble() > .5) continue;
                    var nb = ps.pd.cells[c].nb.Where(b => !ps.pd.cells[b].IsBase && !ps.pd.cells[b].Wet && !IsGoo(ps, b)).OrderByDescending(b => glyph.Contains(b) ? 1 : 0).ThenBy(_ => fr.Next()).DefaultIfEmpty(-1).First();
                    if (nb < 0) continue;
                    if (ps.clean[nb]) GooCover(ps, nb);
                    sv.goo.Add(nb); ps.dirtyCells.Add(nb); grown++;
                }
                if (grown > 0 && !Offline && ps.pid == S.planet && Time.realtimeSinceStartup - gooToastT > 240) { gooToastT = Time.realtimeSinceStartup; Toast("Der schwarze Schleim breitet sich aus – nur du kannst ihn wegwischen", "bad"); }
            }
            bool allClean = ps.nClean >= NonBase(ps);
            if (prog >= 1 && allClean && !sv.puzzleDone && PuzzleAnimPid != ps.pid) PuzzleDone(ps); /* 10.11.: erst bei 100 % Reinigung */
            if (PlanetData.GlyphGrow < 2f && Time.realtimeSinceStartup - PlanetData.GlyphGrowT > 12f) { PlanetData.GlyphGrow = 2f; foreach (int c in ps.pd.GlyphCells) ps.dirtyCells.Add(c); } /* Linien-Animation abgebrochen */
            if (PuzzleAnimPid == ps.pid && !PuzzleAnim) PuzzleReveal(ps); /* Animation abgebrochen (z. B. Planet gewechselt) */
            // Logbuch
            var log = SecretLog(ps);
            while (sv.secretBeat < log.Length && sv.secretBeat < LogAt.Length && prog >= LogAt[sv.secretBeat] - 1e-4f && (sv.secretBeat < log.Length - 1 || sv.puzzleDone)) /* letztes Kapitel erst nach der Animation */
            {
                sv.secretBeat++; if (ps.pid == S.planet && !PuzzleAnim) StoryNew = true;
                if (!Offline && ps.pid == S.planet) { Toast("Logbuch " + ps.P.name + ": " + log[sv.secretBeat - 1].title, "good"); OnStory?.Invoke(ps); }
                StoryAchCheck();
            }
            // Sterne (erst, wenn das Geheimnis bekannt ist)
            if (sv.secretBeat == 0) return;
            bool done = ps.nClean >= NonBase(ps); /* 10.11.: Meteorstaub zählt nicht gegen „komplett sauber“ */ /* jetzt wirklich sauber – nicht „früher einmal geschafft“ (Neustart) */
            if (done) GiveStar(ps, 0);
            if (prog >= 1) GiveStar(ps, 1); /* Sterne 2 und 3: alle Teile gefunden (das Zeichen erscheint erst bei 100 %) */
            if (prog >= 1 && sv.secretT <= StarTime(ps)) GiveStar(ps, 2);
        }
        /// <summary>Fabian 03.12.: schwacher Hinweis – sobald das erste Teil gefunden ist, leuchtet das nächste noch fehlende Teil (das der Basis am nächsten) leicht. −1 = keiner.</summary>
        public static int PieceHint(PState ps)
        {
            if (!SecretOn(ps) || ps.sv.pieceMask == 0 || ps.sv.puzzleDone) return -1; var g = ps.pd.GlyphCells; var bc = ps.pd.cells[ps.pd.baseCell].c; int best = -1; float bd = 9;
            for (int k = 0; k < g.Count && k < 31; k++) { if ((ps.sv.pieceMask & (1 << k)) != 0) continue; float d = 1 - Vector3.Dot(ps.pd.cells[g[k]].c, bc); if (d < bd) { bd = d; best = g[k]; } }
            return best;
        }
        public static string DevPieceOne() { var ps = Cur; ps.sv.stars = 0; ps.sv.puzzleDone = false; ps.sv.pieceMask = 1; ps.sv.secretT = 0; DevGoo(ps.pd.GlyphCells.Count); return "Karte schmutzig, Teil 1 gefunden · Hinweis auf Zelle " + PieceHint(ps); }
        public static string DevStarInfo() { return string.Join(" | ", P.Values.Select(q => q.pid + " " + StarText(q) + " t=" + Mathf.RoundToInt(q.sv.secretT / 60) + "m best=" + Mathf.RoundToInt((float)MedalBest(q.pid) / 60) + "m tDone=" + Mathf.RoundToInt((float)q.sv.tDone / 60) + "m glyph=" + q.pd.GlyphCells.Count + "/" + q.pd.N)); }
        /// <summary>09.11.: Geschichts-Erfolge für Game Center (nur mit LC_STORE wirksam).</summary>
        public static void StoryAchCheck()
        {
            if (!AppleServices.Enabled || S == null || Hard) return;
            int known = 0, full = 0, stars = 0; foreach (var q in P.Values) { if (SecretKnown(q)) known++; if (q.sv.secretBeat >= LogAt.Length) full++; stars += StarCount(q); }
            if (known >= 1) AppleServices.ReportAchievement(AppleIds.Story("first"));
            if (P.TryGetValue("moon", out var mp) && mp.sv.secretBeat >= LogAt.Length) AppleServices.ReportAchievement(AppleIds.Story("moon"));
            if (full >= 9) AppleServices.ReportAchievement(AppleIds.Story("half"));
            if (full >= Glyphs.Count) AppleServices.ReportAchievement(AppleIds.Story("all"));
            if (stars >= Glyphs.Count * 3) AppleServices.ReportAchievement(AppleIds.Story("stars"));
        }
        static void GiveStar(PState ps, int i)
        {
            if ((ps.sv.stars & (1 << i)) != 0) return; ps.sv.stars |= 1 << i; S.lk += 5;
            if (!Offline) Toast("Stern " + StarCount(ps) + "/3 auf " + ps.P.name + ": " + StarName(ps, i) + " · +5 Kristalle", "good"); StoryAchCheck();
        }
        public static event Action<PState, List<int>> OnPuzzle;
        public static int PiecesFound(PState ps) { int n = 0, m = ps.sv.pieceMask; for (int k = 0; k < ps.pd.GlyphCells.Count; k++) if ((m & (1 << k)) != 0) n++; return n; }
        /// <summary>Teile, die gerade sauber und schleimfrei liegen, gelten ab jetzt als gefunden – Schleim oder Meteore nehmen sie nicht wieder weg.</summary>
        static void PieceCheck(PState ps)
        {
            var g = ps.pd.GlyphCells;
            for (int k = 0; k < g.Count && k < 31; k++)
            {
                if ((ps.sv.pieceMask & (1 << k)) != 0) continue; int c = g[k]; if (!ps.clean[c] || IsGoo(ps, c) || ps.act.ContainsKey(c)) continue;
                ps.sv.pieceMask |= 1 << k; ps.dirtyCells.Add(c);
                if (!Offline && ps.pid == S.planet && PiecesFound(ps) < g.Count) { Toast("Puzzleteil gefunden · " + PiecesFound(ps) + " von " + g.Count, "good"); OnDrop?.Invoke(ps.pd.cells[c].c, 1); }
            }
        }
        /// <summary>Fabian 09.11.: Alle Teile frei – sie fliegen zusammen, das Zeichen erscheint riesig auf der Rückseite, der nächste Planet ist entschlüsselt.</summary>
        static void PuzzleDone(PState ps)
        {
            string next = NextPid(ps.pid);
            if (next != null && !P.ContainsKey(next) && !S.freeUnlock.Contains(next)) S.freeUnlock.Add(next);
            /* Fabian 10.11.: erst die Animation (Teile fliegen nacheinander an ihren Platz), dann wird das Zeichen sichtbar */
            if (!Offline && ps.pid == S.planet && OnPuzzle != null && ps.pd.BigGlyph != null) { PuzzleAnimPid = ps.pid; puzzleAnimT = Time.realtimeSinceStartup; OnPuzzle(ps, new List<int>(ps.pd.GlyphCells)); }
            else PuzzleReveal(ps);
        }
        public static string PuzzleAnimPid; static float puzzleAnimT;
        /// <summary>Läuft gerade die Puzzle-Animation? Dann keine Meldungen und keine Fenster.</summary>
        public static bool PuzzleAnim => PuzzleAnimPid != null && Time.realtimeSinceStartup - puzzleAnimT < 40;
        /// <summary>10.11.: Animation plus 6 s zum Bestaunen – Kamera bleibt stehen, Meldungen warten.</summary>
        public static bool PuzzleQuiet => PuzzleAnim || (PuzzleFxOn && Time.realtimeSinceStartup - PuzzleFxT < 40f) || Time.realtimeSinceStartup < PuzzleHoldUntil;
        public static bool PuzzleFxOn; public static float PuzzleFxT; /* läuft die Aufbau-Animation noch? */
        public static float PuzzleHoldUntil;
        /// <summary>Ende der Animation (oder ohne Animation sofort): Zeichen sichtbar machen, danach kurz das Logbuch zeigen.</summary>
        public static void PuzzleReveal(PState ps, bool paintCap = true)
        {
            bool wasAnim = PuzzleAnimPid == ps.pid; if (wasAnim) PuzzleAnimPid = null; if (ps.sv.puzzleDone) return; ps.sv.puzzleDone = true; var f = ps.pd.BigGlyph;
            if (f != null && paintCap) { float cmin = Mathf.Cos(Mathf.Min(Mathf.PI, f.rad * 1.15f / ps.pd.R + .05f)); foreach (var c in ps.pd.cells) if (Vector3.Dot(c.c.normalized, f.d) >= cmin) ps.dirtyCells.Add(c.id); }
            foreach (int c in ps.pd.GlyphCells) ps.dirtyCells.Add(c);
            if (ps.pid == S.planet && !Offline) { StoryNew = true; StoryAfter = Time.realtimeSinceStartup + 7f; /* erst das Zeichen bestaunen */ if (wasAnim) PuzzleHoldUntil = Time.realtimeSinceStartup + 6f; }
            if (!wasAnim) Save(); /* während der Animation speichert GameRoot danach – kein Ruckler */
        }
        public static float StoryAfter;
        public static string NextPid(string pid) { var o = GameData.POrder; if (o == null) return null; int i = Array.IndexOf(o, pid); return i >= 0 && i + 1 < o.Length ? o[i + 1] : null; }
        /// <summary>Saubere Parzelle wird vom Schleim überzogen (wie Meteorstaub: wieder putzbar, gibt beim Putzen wieder alles).</summary>
        static void GooCover(PState ps, int cid)
        {
            var cl = ps.pd.cells[cid]; var D = GameData.Dirt[cl.type]; int G = GameData.GRID;
            if (!ps.act.TryGetValue(cid, out var a)) { a = new Act { cl = cl, grid = new float[G * G], sum = 0, amt = D.amt * GameData.Kinds[cl.kind].amt, D = D, K = GameData.Kinds[cl.kind] }; ps.act[cid] = a; }
            float s = 0; for (int i = 0; i < G * G; i++) if (cl.inside[i]) { a.grid[i] = 1; s += 1; } a.sum = s;
        }
        /// <summary>Aus FinishCell: Schleim weggewischt.</summary>
        static void GooCleared(PState ps, int id)
        {
            if (ps.sv.goo == null || !ps.sv.goo.Remove(id)) return;
            S.lk += GOO_CR; if (!Offline) FloatTxt(ps.pd.cells[id].c, "+" + GOO_CR + " Kristalle", "good");
        }
        /// <summary>Test: n Parzellen der Sternkarte mit Schleim bedecken (auch saubere).</summary>
        public static int DevGoo(int n)
        {
            var ps = Cur; if (!SecretOn(ps)) return 0; if (ps.sv.goo == null) ps.sv.goo = new List<int>(); int k = 0;
            foreach (int c in ps.pd.GlyphCells.OrderBy(_ => fr.Next())) { if (k >= n) break; if (IsGoo(ps, c)) continue; if (ps.clean[c]) GooCover(ps, c); ps.sv.goo.Add(c); ps.dirtyCells.Add(c); k++; }
            ps.sv.secretBeat = 0; return k;
        }
        public static int GlyphCount() => Cur.pd.GlyphCells.Count;
        /// <summary>Test-Modus (Fabian 10.11.): Planet auf 99 % – Puzzle zurückgesetzt, alles sauber außer den letzten zwei Puzzleteilen.
        /// Die wischst du selbst frei: erst die Fund-Animation, beim letzten die große Zusammensetz-Animation. Gibt die Richtung zum ersten Teil zurück.</summary>
        public static Vector3 DevPuzzle99()
        {
            var ps = Cur; var pd = ps.pd; var sv = ps.sv; if (!SecretOn(ps) || pd.GlyphCells.Count == 0) { Toast("Hier gibt es kein Puzzle", "bad"); return Vector3.zero; }
            var g = pd.GlyphCells; var keep = new HashSet<int>(g.Skip(Math.Max(0, g.Count - 2)));
            PuzzleAnimPid = null; sv.puzzleDone = false; sv.stars = 0; sv.secretT = 0; sv.goo?.Clear(); sv.gooT = -900; sv.gooSeedT = -900; /* 15 min kein Ausbreiten */ sv.pieceN = g.Count; sv.pieceMask = 0;
            for (int k = 0; k < g.Count; k++) if (!keep.Contains(g[k])) sv.pieceMask |= 1 << k; /* die anderen gelten als gefunden – keine Meldungsflut */
            sv.secretBeat = Math.Max(0, SecretLog(ps).Length - 1);
            for (int i = 0; i < pd.N; i++) { if (pd.cells[i].IsBase || keep.Contains(i)) continue; if (!ps.clean[i] || ps.act.ContainsKey(i)) { ps.act.Remove(i); FinishCell(ps, i); } }
            foreach (int id in keep) { if (ps.clean[id]) { ps.clean[id] = false; ps.nClean = Mathf.Max(0, ps.nClean - 1); ps.paid[id] = false; } ps.act.Remove(id); if (sv.goo == null) sv.goo = new List<int>(); sv.goo.Add(id); } /* als Schleim: Fahrzeuge lassen sie liegen, du wischst selbst */
            CalcFront(ps); for (int i = 0; i < pd.N; i++) ps.dirtyCells.Add(i);
            Toast("Test: Planet auf 99 % – wisch die zwei letzten Puzzleteile frei", "good"); Save();
            return pd.cells[keep.First()].c.normalized;
        }
        /// <summary>Test: allen Schleim wegputzen wie von Hand (über FinishCell).</summary>
        public static int DevClearGoo() { var ps = Cur; int n = 0; foreach (int c in ps.sv.goo.ToList()) { ps.act.Remove(c); FinishCell(ps, c); n++; } return n; }
        /// <summary>Test: Anteil der Sternkarte sofort sauber machen.</summary>
        public static int DevRevealGlyph(float frac) { var ps = Cur; int k = 0, n = Mathf.RoundToInt(ps.pd.GlyphCells.Count * frac); foreach (int c in ps.pd.GlyphCells) { if (k >= n) break; if (IsGoo(ps, c)) continue; if (!ps.clean[c] || ps.act.ContainsKey(c)) { ps.act.Remove(c); FinishCell(ps, c); } k++; } return k; }
        public static void DevSecretReset() { var ps = Cur; ps.sv.stars = 0; ps.sv.secretBeat = 0; ps.sv.secretT = 0; ps.sv.puzzleDone = false; ps.sv.pieceMask = 0; foreach (var c in ps.pd.cells) ps.dirtyCells.Add(c.id); ps.sv.goo?.Clear(); }
        static readonly Dictionary<PlanetData, int> nbCount = new Dictionary<PlanetData, int>();
        static int NonBase(PState ps) { if (!nbCount.TryGetValue(ps.pd, out int n)) nbCount[ps.pd] = n = ps.pd.cells.Count(x => !x.IsBase); return n; }
        /// <summary>Mitte der Sternkarte (für „Hinsehen“).</summary>
        public static Vector3 GlyphCenter(PState ps) { var f = ps.pd.feats.FirstOrDefault(x => x.kind == 6); return f != null ? f.d : ps.pd.cells[ps.pd.baseCell].c.normalized; }
    }
}

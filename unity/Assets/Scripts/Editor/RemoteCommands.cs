using System.Linq;
// Fernsteuerung für Claude, wenn der Mac gesperrt ist: Unity prüft jede Sekunde die Datei Temp/claude_cmd.txt
// und führt den Befehl darin aus (eine Zeile, z. B. "refresh", "build-sim", "build-device", "play", "stop", "check").
// Ergebnis steht danach in Temp/claude_out.txt. Reine Editor-Hilfe, kommt nicht ins Spiel.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LunarCleanup.EditorTools
{
    [System.Serializable] public class Wrap { public string o; }
    [InitializeOnLoad]
    public static class RemoteCommands
    {
        const string Cmd = "Temp/claude_cmd.txt", Out = "Temp/claude_out.txt";
        static double next;
        static RemoteCommands()
        {
            EditorApplication.update += Poll;
            /* Fehler/Exceptions aus dem Spiel für Claude in Temp/errlog.txt */
            Application.logMessageReceived += (msg, st, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) try { File.AppendAllText("Temp/errlog.txt", System.DateTime.Now.ToString("HH:mm:ss ") + type + ": " + msg + "\n" + st + "\n"); } catch { } };
            /* Kompilierfehler für Claude in Temp/compile_err.txt (leer = ok) */
            UnityEditor.Compilation.CompilationPipeline.compilationStarted += _ => { try { File.WriteAllText("Temp/compile_err.txt", "compiling\n"); } catch { } };
            UnityEditor.Compilation.CompilationPipeline.assemblyCompilationFinished += (asm, msgs) => { try { foreach (var m in msgs) if (m.type == UnityEditor.Compilation.CompilerMessageType.Error) File.AppendAllText("Temp/compile_err.txt", m.message + "\n"); } catch { } };
            UnityEditor.Compilation.CompilationPipeline.compilationFinished += _ => { try { File.AppendAllText("Temp/compile_err.txt", "done\n"); } catch { } };
        }

        static System.Collections.IEnumerator ImplodeTest(LunarCleanup.Gameplay.WorldView w, Transform pt) { w.StartCoroutine(ImplodeShots()); yield return w.Implode(pt); yield return new WaitForSeconds(1.5f); w.RestoreImploded(); }
        static System.Collections.IEnumerator ImplodeShots() { for (int i = 0; i < 18; i++) { yield return new WaitForSeconds(.45f); ScreenCapture.CaptureScreenshot("Temp/imp_" + i.ToString("00") + ".png", 1); } }
        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < next) return; next = EditorApplication.timeSinceStartup + 1;
            if (!File.Exists(Cmd)) return;
            string c = File.ReadAllText(Cmd).Trim(); File.Delete(Cmd);
            Write("läuft: " + c);
            try
            {
                switch (c)
                {
                    case "refresh": AssetDatabase.Refresh(); Write("ok refresh"); break;
                    case "play": EditorApplication.isPlaying = true; Write("ok play"); break;
                    case "stop": EditorApplication.isPlaying = false; Write("ok stop"); break;
                    case "check": EditorApplication.ExecuteMenuItem("Lunar Cleanup/Eigene Modelle prüfen"); Write("ok check"); break;
                    case "build-sim": EditorApplication.ExecuteMenuItem("Lunar Cleanup/iPhone-Version für den Simulator bauen (Mac)"); Write("ok build-sim"); break;
                    case "build-web": EditorApplication.ExecuteMenuItem("Lunar Cleanup/Browser-Version für GitHub bauen"); Write("ok build-web"); break;
                    case "build-device": EditorApplication.ExecuteMenuItem("Lunar Cleanup/iPhone-Version nur bauen (Xcode-Projekt)"); Write("ok build-device"); break;
                    /* Spielbefehle (nur im Play-Modus) */
                    case "flash": { var ps = LunarCleanup.Core.Game.Cur; var w = Object.FindFirstObjectByType<LunarCleanup.Gameplay.WorldView>(); int best = 0; float bd = -2; for (int i = 0; i < ps.pd.N; i++) { if (ps.pd.cells[i].IsBase) continue; float d = Vector3.Dot(ps.pd.cells[i].c.normalized, LunarCleanup.Core.Game.ViewDir); if (d > bd) { bd = d; best = i; } } w.FlashCell(best); Write("ok flash " + best); break; }
                    case "basecheck": LunarCleanup.Gameplay.GameRoot.CheckNoPhotos = true; LunarCleanup.Gameplay.GameRoot.CheckReq = true; Write("ok basecheck"); break;
                    case "wonder": { var w = Object.FindFirstObjectByType<LunarCleanup.Gameplay.WorldView>(); LunarCleanup.Gameplay.GameRoot.FocusReq = w.WonderDir; Write("ok wonder"); break; }
                    case "cleanall": LunarCleanup.Core.Game.DevCleanTo(1.01f); Write("ok cleanall"); break;
                    case "meteor": LunarCleanup.Core.Game.Meteor(LunarCleanup.Core.Game.Cur); Write("ok meteor"); break;
                    case "maxout": LunarCleanup.Core.Game.DevMaxOut(); Write("ok maxout"); break;
                    case "clean": LunarCleanup.Core.Game.DevCleanTo(.5f); Write("ok clean"); break;
                    case "comet": LunarCleanup.Gameplay.WorldView.CometNow = true; LunarCleanup.Gameplay.WorldView.FreighterNow = false; Write("ok comet"); break;
                    case "freighter": LunarCleanup.Gameplay.WorldView.CometNow = true; LunarCleanup.Gameplay.WorldView.FreighterNow = true; Write("ok freighter"); break;
                    case "night": { var cs = LunarCleanup.Core.Game.Cur.sv; cs.dayT = (cs.dayT < 0 ? 0 : cs.dayT) + LunarCleanup.Core.Game.DayLen(LunarCleanup.Core.Game.Cur.pid) / 4; Write("ok night"); break; }
                    case "flags": { var cs = LunarCleanup.Core.Game.Cur; int k = 0; foreach (var f in cs.sv.flags) { if (k >= 3) break; if (!f.got) { cs.clean[f.cell] = true; LunarCleanup.Core.Game.CollectFlag(cs, f); k++; } } Write("ok " + c); break; }
                    case "doom": { LunarCleanup.Core.Game.StartDoom(LunarCleanup.Core.Game.Cur.pid); LunarCleanup.Core.Game.S.doomT = 20; Write("ok doom"); break; }
                    case "putzi": LunarCleanup.Core.Game.S.putzi = true; Write("ok putzi"); break;
                    case "wreck": case "impact": case "pile": case "trader": case "solar": { var cs = LunarCleanup.Core.Game.Cur; if (cs.sv.ev != null) { cs.sv.ev.key = ""; cs.sv.ev.t = 0; } Write((LunarCleanup.Core.Game.StartEvent(cs, c) ? "ok " : "kein Platz ") + c); break; }
                    default:
                        if (c.StartsWith("gameview ")) { var a2 = c.Substring(9).Split(' '); Write(SetGameView(int.Parse(a2[0]), int.Parse(a2[1]))); break; }
                        if (c.StartsWith("rshot ")) { var cam = Camera.main; var rt = new RenderTexture(720, 1280, 24); var old = cam.targetTexture; float oa = cam.aspect; cam.targetTexture = rt; cam.aspect = 720f / 1280f; cam.Render(); var prev = RenderTexture.active; RenderTexture.active = rt; var tx = new Texture2D(720, 1280, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 720, 1280), 0, 0); tx.Apply(); RenderTexture.active = prev; cam.targetTexture = old; cam.aspect = oa; cam.ResetAspect(); string f = "Temp/r_" + c.Substring(6) + ".jpg"; File.WriteAllBytes(f, tx.EncodeToJPG(88)); Object.DestroyImmediate(tx); rt.Release(); Write("ok " + f); break; }
                        if (c.StartsWith("shot")) { string f = "Temp/shot_" + (c.Length > 5 ? c.Substring(5) : "x") + ".png"; ScreenCapture.CaptureScreenshot(f, 2); Write("ok " + f); break; }
                        if (c.StartsWith("lookdirty")) { var ps = LunarCleanup.Core.Game.Cur; int want = c.Length > 10 ? int.Parse(c.Substring(10)) : 0; int k = 0; for (int i = 0; i < ps.pd.N; i++) { var cl = ps.pd.cells[i]; if (cl.IsBase || cl.Wet || ps.clean[i] || cl.ring < 2) continue; if (k++ < want) continue; LunarCleanup.Gameplay.GameRoot.FocusReq = cl.c; Write("ok " + c + " " + LunarCleanup.Core.GameData.Dirt[cl.type].key); break; } break; }
                        if (c.StartsWith("look ")) { var ps = LunarCleanup.Core.Game.Cur; var id = c.Substring(5); if (id == "hint") { int hc = LunarCleanup.Core.Game.PieceHint(ps); if (hc >= 0) LunarCleanup.Gameplay.GameRoot.FocusReq = ps.pd.cells[hc].c; Write("ok " + c + " " + hc); break; } if (id == "glyph") { LunarCleanup.Gameplay.GameRoot.FocusReq = LunarCleanup.Core.Game.GlyphCenter(ps); Write("ok " + c); break; } if (id.StartsWith("y") && ps.plan != null) { int k = int.Parse(id.Substring(1)); var mg = ps.plan.merge.Values.OrderBy(m => m.m.x * 1000 + m.m.y).ElementAtOrDefault(k); LunarCleanup.Gameplay.GameRoot.FocusReq = ps.pd.PlanDir(new Vector2(mg.m.x, mg.m.y)); Write("ok " + c); break; } if (ps.lay.pos.ContainsKey(id)) { LunarCleanup.Gameplay.GameRoot.FocusReq = ps.pd.PlanDir(ps.lay.pos[id]); Write("ok " + c); } else Write("fehlt " + id); break; }
                        if (c.StartsWith("photo")) { LunarCleanup.Gameplay.GameRoot.PhotoReq = c.EndsWith("off") ? 0 : c.EndsWith("clean") ? 2 : 1; Write("ok " + c); break; }
                        if (c.StartsWith("freeze")) { Time.timeScale = c.EndsWith("off") ? 1 : 0; Write("ok " + c); break; }
                        if (c.StartsWith("day")) { var cs = LunarCleanup.Core.Game.Cur.sv; float L = LunarCleanup.Core.Game.DayLen(LunarCleanup.Core.Game.Cur.pid); float f = c.Length > 4 ? float.Parse(c.Substring(4), System.Globalization.CultureInfo.InvariantCulture) : .18f; cs.dayT = (Mathf.Floor(Mathf.Max(0, cs.dayT) / L) + 1) * L + L * f; Write("ok " + c); break; }
                        if (c.StartsWith("rot ")) { LunarCleanup.Gameplay.GameRoot.RotReq = float.Parse(c.Substring(4), System.Globalization.CultureInfo.InvariantCulture); Write("ok " + c); break; }
                        if (c.StartsWith("lookveh ")) { var ps = LunarCleanup.Core.Game.Cur; int k = int.Parse(c.Substring(8)); if (k < ps.sv.veh.Count) { LunarCleanup.Gameplay.GameRoot.FocusReq = ps.sv.veh[k].d; Write("ok " + c + " " + ps.sv.veh[k].type); } else Write("fehlt " + c); break; }
                        if (c.StartsWith("sheetscroll ")) { float v = float.Parse(c.Substring(12), System.Globalization.CultureInfo.InvariantCulture); foreach (var sr in Object.FindObjectsByType<UnityEngine.UI.ScrollRect>(FindObjectsSortMode.None)) if (sr.gameObject.name == "Inhalt") sr.verticalNormalizedPosition = v; Write("ok " + c); break; }
                        if (c.StartsWith("shipt ")) { var w = Object.FindAnyObjectByType<LunarCleanup.Gameplay.WorldView>(); Write("ok " + w.DevShipT(float.Parse(c.Substring(6), System.Globalization.CultureInfo.InvariantCulture))); break; }
                        if (c == "glyphflash") { LunarCleanup.Gameplay.GameRoot.GlyphReq = true; Write("ok glyphflash"); break; }
                        if (c == "lookpad") { var ps = LunarCleanup.Core.Game.Cur; if (ps.plan != null && ps.plan.hasPad) { LunarCleanup.Gameplay.GameRoot.FocusReq = ps.pd.PlanDir(ps.plan.pad); Write("ok lookpad"); } else Write("fehlt pad"); break; }
                        if (c.StartsWith("lang ")) { LunarCleanup.Core.Loc.Set(c.Substring(5) == "en"); Write("ok " + c); break; }
                        if (c.StartsWith("sheet ")) { var a = c.Substring(6).Split(' '); Object.FindFirstObjectByType<LunarCleanup.UI.Hud>().OpenSheet(a[0], a.Length > 1 ? a[1] : null); Write("ok " + c); break; }
                        if (c == "loctour") { var h = Object.FindFirstObjectByType<LunarCleanup.UI.Hud>(); int n = 0; foreach (var k in new[] { "vehicles", "production", "base", "upgrades", "planets", "goals", "energy", "research", "hazard", "outpost", "rig", "settings" }) for (int t = 0; t < 5; t++) { try { h.OpenSheet(k, t.ToString()); n++; } catch { } } foreach (var id in new System.Collections.Generic.List<string>(LunarCleanup.Core.Game.Cur.lay.pos.Keys)) { try { h.OpenSheet("building", id); n++; } catch { } } h.CloseSheet(); Write("ok loctour " + n); break; }
                        if (c == "locmiss") { var sb = new System.Text.StringBuilder(); foreach (var kv in LunarCleanup.Core.Loc.Seen) sb.Append(kv.Key.Replace("\n", "\\n")).Append("\t").Append(kv.Value.Replace("\n", "\\n")).Append("\n"); File.WriteAllText("Temp/locmiss.txt", sb.ToString()); Write("ok locmiss " + LunarCleanup.Core.Loc.Seen.Count); break; }
                        if (c == "start") { Object.FindFirstObjectByType<LunarCleanup.UI.Hud>().HideMenu(); Write("ok start"); break; }
                        if (c == "closesheet") { Object.FindFirstObjectByType<LunarCleanup.UI.Hud>().CloseSheet(); Write("ok " + c); break; }
                        if (c.StartsWith("zoom ")) { LunarCleanup.Gameplay.GameRoot.ZoomReq = float.Parse(c.Substring(5), System.Globalization.CultureInfo.InvariantCulture); Write("ok " + c); break; }
                        if (c == "resetsave") { string k = "lunar-cleanup-tycoon-unity-v1" + (LunarCleanup.Core.Game.TestMode ? "-test" : ""); LunarCleanup.Core.Game.Save(); if (!PlayerPrefs.HasKey(k + "-claudebak")) PlayerPrefs.SetString(k + "-claudebak", PlayerPrefs.GetString(k, "")); LunarCleanup.Core.Game.ResetAll(); Write("ok resetsave test=" + LunarCleanup.Core.Game.TestMode); break; }
                        if (c == "restoresave") { string k = "lunar-cleanup-tycoon-unity-v1" + (LunarCleanup.Core.Game.TestMode ? "-test" : ""); string b = PlayerPrefs.GetString(k + "-claudebak", ""); if (b != "") { PlayerPrefs.SetString(k, b); PlayerPrefs.DeleteKey(k + "-claudebak"); PlayerPrefs.Save(); LunarCleanup.Core.Game.S = null; EditorApplication.isPlaying = false; } Write("ok restoresave " + (b != "")); break; }
                        if (c == "oldsave") /* Spielstand wie aus Build 19: alle neueren Felder entfernen, dann neu laden */
                        {
                            if (!EditorApplication.isPlaying || LunarCleanup.Core.Game.S == null) { Write("fehler oldsave: nur im Play-Modus"); break; }
                            string k = "lunar-cleanup-tycoon-unity-v1" + (LunarCleanup.Core.Game.TestMode ? "-test" : ""); LunarCleanup.Core.Game.Save(); string j = LunarCleanup.Core.Game.Unpack(PlayerPrefs.GetString(k, ""));
                            if (!PlayerPrefs.HasKey(k + "-claudebak")) PlayerPrefs.SetString(k + "-claudebak", j);
                            int n0 = j.Length; foreach (var key in new[] { "flags", "flagsInit", "tFirst", "tDoneAt", "tPlay", "tDone", "prize", "debt", "lineCol", "comboMax", "meteors", "salvage", "storms", "geysers", "nightMin", "achievements", /* Build 29 */ "putzi", "ruin", "ruinUntil", "doomNext", "doomT", "doomPid", "incH", "incHour", "chal", "cellD", "cellDay", "sellRate", "amt0", /* Build 34 */ "msLv", "flakLv", "msCool", "terra", "terraHp", "gAcc", "upAcc", "hitT", "supOk", "bRoutes", "goods", "doomN", "doomHits", /* Build 38 */ "vorders", "voT", "voLv", "voNext", "offPend", /* 02.11. spät */ "xport", "xEarn", "rest", "restRate", "restEarn", "rateEma" }) j = StripKey(j, key);
                            j = j.Replace("\"cart\":{\"owned\":false", "\"cart\":{\"owned\":true");
                            PlayerPrefs.SetString(k, j); PlayerPrefs.Save(); LunarCleanup.Core.Game.S = null; EditorApplication.isPlaying = false; Write("ok oldsave " + n0 + " -> " + j.Length); break;
                        }
                        if (c == "evinfo") { var q = LunarCleanup.Core.Game.Cur; var ev = q.sv.ev; bool has = ev != null && ev.cell >= 0 && q.act.ContainsKey(ev.cell); Write("ok evinfo key=" + ev?.key + " t=" + ev?.t + " cell=" + ev?.cell + " amt0=" + ev?.amt0 + " act=" + has + (has ? " sum=" + q.act[ev.cell].sum + " nIn=" + q.act[ev.cell].cl.nIn : "") + " clean=" + (ev != null && ev.cell >= 0 ? q.clean[ev.cell].ToString() : "")); break; }
                        if (c == "rig") { var ps = LunarCleanup.Core.Game.Cur; LunarCleanup.Core.Game.BuildRig(-1); LunarCleanup.Core.Game.BuildRig(-1); if (ps.sv.rigs.Count > 0) ps.sv.rigs[ps.sv.rigs.Count - 1].bag = true; ps.baseVersion++; Write("ok rig " + ps.sv.rigs.Count); break; }
                        if (c.StartsWith("goods ")) { float n = float.Parse(c.Substring(6), System.Globalization.CultureInfo.InvariantCulture); foreach (var g in LunarCleanup.Core.Game.Goods) LunarCleanup.Core.Game.AddGood(g.id, n); Write("ok " + c); break; }
                        if (c.StartsWith("shield ")) { var ps = LunarCleanup.Core.Game.Cur; ps.sv.msLv = int.Parse(c.Substring(7)); ps.sv.msCool = 0; ps.sv.energy = LunarCleanup.Core.Game.EnergyCap(ps); Write("ok " + c + " chance=" + LunarCleanup.Core.Game.ShieldChance(ps)); break; }
                        if (c.StartsWith("flak ")) { var ps = LunarCleanup.Core.Game.Cur; ps.sv.flakLv = int.Parse(c.Substring(5)); Write("ok " + c + " rockets=" + LunarCleanup.Core.Game.FlakRockets(ps)); break; }
                        if (c.StartsWith("auto ")) { LunarCleanup.Gameplay.WorldView.AutoPlay = int.Parse(c.Substring(5)); Write("ok " + c); break; }
                        if (c.StartsWith("terra ")) { var a = c.Substring(6).Split(' '); LunarCleanup.Core.Game.DevTerra(int.Parse(a[0]), a.Length > 1 ? float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture) : 1); Write("ok " + c); break; }
                        if (c.StartsWith("savebak ")) { string k = "lunar-cleanup-tycoon-unity-v1" + (LunarCleanup.Core.Game.TestMode ? "-test" : ""); LunarCleanup.Core.Game.Save(); PlayerPrefs.SetString(k + "-cb-" + c.Substring(8), PlayerPrefs.GetString(k, "")); PlayerPrefs.Save(); Write("ok " + c + " " + PlayerPrefs.GetString(k, "").Length); break; }
                        if (c.StartsWith("loadbak ")) { string k = "lunar-cleanup-tycoon-unity-v1" + (LunarCleanup.Core.Game.TestMode ? "-test" : ""); string b = PlayerPrefs.GetString(k + "-cb-" + c.Substring(8), ""); if (b == "") { Write("fehlt " + c); break; } PlayerPrefs.SetString(k, b); PlayerPrefs.Save(); LunarCleanup.Core.Game.S = null; EditorApplication.isPlaying = false; Write("ok " + c + " (gestoppt, neu starten)"); break; }
                        if (c == "savesize") { var sb = new System.Text.StringBuilder("ok savesize total=" + JsonUtility.ToJson(LunarCleanup.Core.Game.S).Length); var tot = new System.Collections.Generic.Dictionary<string, long>(); foreach (var pl in LunarCleanup.Core.Game.S.planets) foreach (var f in typeof(LunarCleanup.Core.PlanetSave).GetFields()) { var v = f.GetValue(pl); if (v == null) continue; long n = v is string sv ? sv.Length : (v.GetType().IsPrimitive ? 4 : JsonUtility.ToJson(new LunarCleanup.EditorTools.Wrap { o = v.ToString() }).Length); if (v is System.Collections.IList li) { n = 0; foreach (var e in li) n += e == null ? 4 : (e.GetType().IsPrimitive ? 6 : JsonUtility.ToJson(e).Length); } else if (v is System.Array ar) n = ar.Length * 8; tot[f.Name] = (tot.TryGetValue(f.Name, out var t0) ? t0 : 0) + n; } foreach (var kv in System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(tot, x => x.Value), 10)) sb.Append(" " + kv.Key + "=" + kv.Value); Write(sb.ToString()); break; }
                        if (c == "actinfo") { var sb = new System.Text.StringBuilder("ok actinfo"); foreach (var q in LunarCleanup.Core.Game.P.Values) { int n = 0, nc = 0, z = 0, sm = 0; int gl = 0; foreach (var kv in q.act) { n++; gl = kv.Value.grid.Length; if (q.clean[kv.Key]) { nc++; if (kv.Value.sum < 1e-3f) z++; else if (kv.Value.sum < gl * .02f) sm++; } } sb.Append(" " + q.pid + ":" + n + "/c" + nc + "/z" + z + "/s" + sm + "/g" + gl); } Write(sb.ToString()); break; }
                        if (c.StartsWith("bpos ")) { var ps = LunarCleanup.Core.Game.Cur; var sb = new System.Text.StringBuilder("ok bpos"); foreach (var id in c.Substring(5).Split(' ')) if (ps.lay.pos.ContainsKey(id)) sb.Append(" " + id + "=" + ps.lay.pos[id].x.ToString("0.0") + "/" + ps.lay.pos[id].y.ToString("0.0")); Write(sb.ToString()); break; }
                        if (c == "implode") { var w = Object.FindFirstObjectByType<LunarCleanup.Gameplay.WorldView>(); var pv = Object.FindFirstObjectByType<LunarCleanup.Gameplay.PlanetView>(); w.StartCoroutine(ImplodeTest(w, pv.transform)); Write("ok implode"); break; }
                        if (c == "delbak") { string k = "lunar-cleanup-tycoon-unity-v1" + (LunarCleanup.Core.Game.TestMode ? "-test" : ""); int n = 0; foreach (var x in new[] { "-claudebak", "-cb-full", "-cb-full2" }) if (PlayerPrefs.HasKey(k + x)) { PlayerPrefs.DeleteKey(k + x); n++; } PlayerPrefs.Save(); Write("ok delbak " + n); break; }
                        if (c == "find") { LunarCleanup.Core.Game.DevFind(); Write("ok find"); break; }
                        if (c == "findinfo") { var f = LunarCleanup.Core.Game.Find; Write("ok findinfo " + (f == null ? "keiner" : f.pid + " cell=" + f.cell + " prog=" + f.prog.ToString("0.00") + " life=" + f.life.ToString("0"))); break; }
                        if (c == "findwipe") { var f = LunarCleanup.Core.Game.Find; if (f != null) for (int i = 0; i < 30; i++) LunarCleanup.Core.Game.FindWipe(f.dir, .1f); Write("ok findwipe"); break; }
                        if (c.StartsWith("lookcrew")) { var w = Object.FindAnyObjectByType<LunarCleanup.Gameplay.WorldView>(); var d = w.CrewDir(c.Length > 9 ? int.Parse(c.Substring(9)) : 0); if (d.HasValue) LunarCleanup.Gameplay.GameRoot.FocusReq = d.Value; Write("ok " + c + " " + d.HasValue); break; }
                        if (c == "crewcarry") { var w = Object.FindAnyObjectByType<LunarCleanup.Gameplay.WorldView>(); w.CrewCarry(); Write("ok crewcarry"); break; }
                        if (c == "crew") { var w = Object.FindAnyObjectByType<LunarCleanup.Gameplay.WorldView>(); Write("ok " + w.CrewInfo() + " · Techniker-Aufträge " + LunarCleanup.Core.Game.TechJobs(LunarCleanup.Core.Game.Cur).Count + " · Kristall " + LunarCleanup.Core.Game.Cur.sv.crewCr); break; }
                        if (c == "tapcheck") { var gr = Object.FindAnyObjectByType<LunarCleanup.Gameplay.GameRoot>(); Write("ok " + gr.DevTapCheck()); break; }
                        if (c == "lookfind") { var f = LunarCleanup.Core.Game.Find; if (f != null) LunarCleanup.Gameplay.GameRoot.FocusReq = f.dir; Write("ok lookfind"); break; }
                        if (c == "xport") { var ps = LunarCleanup.Core.Game.Cur; ps.sv.xport = true; Write("ok xport roh=" + LunarCleanup.Core.Game.RohSum(ps).ToString("0") + "/" + LunarCleanup.Core.Game.RohCap(ps).ToString("0") + " earn=" + ps.sv.xEarn.ToString("0")); break; }
                        if (c.StartsWith("rest ")) { var ps = LunarCleanup.Core.Game.Cur; if (c == "rest info") { Write("ok rest " + ps.pid + " rest=" + ps.sv.rest + " rate=" + ps.sv.rateEma.ToString("0.0") + " restRate=" + ps.sv.restRate.ToString("0.0") + " earn=" + ps.sv.restEarn.ToString("0") + " n=" + LunarCleanup.Core.Game.RestCount); break; } LunarCleanup.Core.Game.SetRest(ps, c == "rest on"); Write("ok " + c + " " + ps.sv.rest); break; }
                        if (c == "pend") { Write("ok pend n=" + LunarCleanup.Core.Game.PendingPlanets + " " + LunarCleanup.Core.Game.DevPend() + " cr=" + LunarCleanup.Core.Game.S.credits.ToString("0")); break; }
                        if (c.StartsWith("orders")) { if (c.Length > 7) LunarCleanup.Core.Game.DevOrders(int.Parse(c.Substring(7))); Write("ok orders max=" + LunarCleanup.Core.Game.OrderMax() + " " + LunarCleanup.Core.Game.DevOrderInfo()); break; }
                        if (c == "doomhere") { var G = LunarCleanup.Core.Game.S; G.doomT = -1; G.doomPid = ""; LunarCleanup.Core.Game.StartDoom(LunarCleanup.Core.Game.Cur.pid); G.doomT = 13; Write("ok doomhere " + G.doomPid); break; }
                        if (c == "doomother") { var G = LunarCleanup.Core.Game.S; G.doomT = -1; G.doomPid = ""; var o = System.Linq.Enumerable.FirstOrDefault(LunarCleanup.Core.Game.P.Keys, k => k != G.planet); if (o != null) { LunarCleanup.Core.Game.StartDoom(o); G.doomT = 25; } Write("ok doomother " + o); break; }
                        if (c == "icpinfo") { var I = LunarCleanup.Core.Game.Icp; var cs = LunarCleanup.Core.Game.Cur; Write("ok icpinfo " + (I == null ? "keins" : "total=" + I.total + " rockets=" + I.rockets + " hits=" + I.hits + " through=" + I.through) + " doomN=" + LunarCleanup.Core.Game.S.doomN + " doomT=" + LunarCleanup.Core.Game.S.doomT.ToString("0.0") + " pid=" + LunarCleanup.Core.Game.S.doomPid + " ruin=" + LunarCleanup.Core.Game.S.ruin + " planet=" + LunarCleanup.Core.Game.S.planet + " hitT=" + cs.sv.hitT.ToString("0") + " broken=" + System.Linq.Enumerable.Count(cs.sv.veh, v => v.wear >= 1 || v.mode == "broken") + " cool=" + cs.sv.msCool.ToString("0") + " sd=" + LunarCleanup.Core.Game.S.stardust.ToString("0.0")); break; }
                        if (c == "b34") { var cs = LunarCleanup.Core.Game.Cur; var sb = new System.Text.StringBuilder("ok b34 planet=" + cs.pid + " done=" + LunarCleanup.Core.Game.IsDone(cs.pid) + " terra=" + cs.sv.terra + " hp=" + cs.sv.terraHp.ToString("0.000") + " supOk=" + cs.sv.supOk + " up=" + LunarCleanup.Core.Game.UpkeepH(cs) + " rate=" + LunarCleanup.Core.Game.GoodRate(cs) + " ms=" + cs.sv.msLv + " flak=" + cs.sv.flakLv + " goods:"); foreach (var g in LunarCleanup.Core.Game.S.goods ?? new System.Collections.Generic.List<LunarCleanup.Core.FKV>()) sb.Append(" " + g.k + "=" + g.v.ToString("0.0")); Write(sb.ToString()); break; }
                        if (c.StartsWith("skin ")) { LunarCleanup.Core.Skins.Preview(c.Substring(5)); Write("ok " + c); break; } /* 03.12.: Skin-Vorschau */
                        if (c == "hudinfo") { var hs = Object.FindObjectsByType<LunarCleanup.UI.Hud>(FindObjectsSortMode.None); string o = "huds=" + hs.Length; foreach (var hh in hs) { var f = typeof(LunarCleanup.UI.Hud).GetField("driveBtn", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); var go = f.GetValue(hh) as GameObject; o += " en=" + hh.isActiveAndEnabled + " btn=" + (go ? go.activeSelf + "/" + go.activeInHierarchy + " " + go.transform.parent.name : "null"); } Write("ok " + o); break; }
                        if (c.StartsWith("gvsize ")) { var a = c.Split(' '); Write("ok " + GvSize(int.Parse(a[1]), int.Parse(a[2]))); break; } /* 04.12.: App-Store-Bilder in fester Auflösung */
                        if (c.StartsWith("setcr ")) { var a = c.Split(); LunarCleanup.Core.Game.S.credits = double.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture); if (a.Length > 2) LunarCleanup.Core.Game.S.lk = float.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture); Write("ok " + c); break; } /* 04.12.: Werte für App-Store-Bilder */
                        if (c == "noxmas") { LunarCleanup.Core.Game.DevNoXmas = true; Write("ok noxmas"); break; }
                        if (c == "nodiag") { /* 04.12.: keine Diagnosedaten an Unity – App-Datenschutz „keine Daten erfasst“ */
                            var cs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/UnityConnectSettings.asset")[0]); var p1 = cs.FindProperty("InsightsSettings.m_EngineDiagnosticsEnabled"); if (p1 != null) p1.boolValue = false; cs.ApplyModifiedPropertiesWithoutUndo();
                            var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var p2 = ps.FindProperty("submitAnalytics"); if (p2 != null) p2.boolValue = false; ps.ApplyModifiedPropertiesWithoutUndo();
                            AssetDatabase.SaveAssets(); Write("ok nodiag diag=" + (p1 != null ? p1.boolValue.ToString() : "?") + " submit=" + (p2 != null ? p2.boolValue.ToString() : "?")); break; }
                        if (c == "hidemenu") { Object.FindFirstObjectByType<LunarCleanup.UI.Hud>().HideMenu(); Write("ok hidemenu"); break; }
                        if (c == "lookboss") { var mm = LunarCleanup.Core.Game.Cur.sv.mon; if (mm != null) LunarCleanup.Gameplay.GameRoot.FocusReq = mm.d; Write("ok lookboss"); break; }
                        if (c == "spawnboss") { Write("ok " + LunarCleanup.Core.Game.DevMonster()); break; }
                        if (c.StartsWith("supok ")) { LunarCleanup.Core.Game.Cur.sv.supOk = c.EndsWith("1"); Write("ok " + c); break; }
                        if (c.StartsWith("lookdef ")) { var w = Object.FindAnyObjectByType<LunarCleanup.Gameplay.WorldView>(); var p = w.DefPos(int.Parse(c.Substring(8))); if (p.HasValue) LunarCleanup.Gameplay.GameRoot.FocusReq = p.Value.normalized; Write("ok " + c + " " + p.HasValue); break; }
                        if (c == "devall") { var sw = System.Diagnostics.Stopwatch.StartNew(); LunarCleanup.Core.Game.DevAll(); Write("ok devall " + sw.ElapsedMilliseconds + " ms planets=" + LunarCleanup.Core.Game.P.Count + " done=" + LunarCleanup.Core.Game.S.done.Count); break; }
                        if (c == "unruin") { LunarCleanup.Core.Game.S.ruinUntil = 0; Write("ok unruin"); break; }
                        if (c == "lookcatch") { LunarCleanup.Gameplay.GameRoot.FocusReq = LunarCleanup.Gameplay.WorldView.DevCatchDir; Write("ok " + LunarCleanup.Gameplay.WorldView.DevCatchInfo); break; }
                        if (c == "lookrig") { var ps = LunarCleanup.Core.Game.Cur; if (ps.sv.rigs.Count > 0) { LunarCleanup.Gameplay.GameRoot.FocusReq = ps.pd.cells[ps.sv.rigs[ps.sv.rigs.Count - 1].cell].c.normalized; Write("ok lookrig"); } else Write("fehlt rig"); break; }
                        if (c.StartsWith("perkslot ")) { var hu = Object.FindFirstObjectByType<LunarCleanup.UI.Hud>(); typeof(LunarCleanup.UI.Hud).GetMethod("PerkTap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(hu, new object[] { int.Parse(c.Substring(9)) }); Write("ok " + c); break; }
                        if (c.StartsWith("perktap ")) { LunarCleanup.UI.Hud.PerkReq = c.Substring(8); Write("ok " + c); break; }
                        if (c == "lookcart") { var cs = LunarCleanup.Core.Game.Cur.sv.cart; LunarCleanup.Gameplay.GameRoot.FocusReq = cs.d.normalized; Write("ok lookcart " + cs.mode + " to=" + cs.to + " owned=" + cs.owned); break; }
                        if (c == "lookev") { var p = LunarCleanup.Core.Game.EventPlace(LunarCleanup.Core.Game.Cur); if (p.HasValue) LunarCleanup.Gameplay.GameRoot.FocusReq = p.Value; Write("ok lookev " + p.HasValue); break; }
                        if (c.StartsWith("quality ")) { QualitySettings.SetQualityLevel(int.Parse(c.Substring(8)), true); var u = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; Write("ok " + c + " " + QualitySettings.names[QualitySettings.GetQualityLevel()] + " " + (u ? u.name : "")); break; }
                        /* 03.11.: call Methode arg… – statische Methode/Eigenschaft von Game aufrufen (nur Editor-Tests) */
                        if (c.StartsWith("call ")) { var a3 = c.Substring(5).Split(' '); var G = typeof(LunarCleanup.Core.Game); object r = null; var pr = G.GetProperty(a3[0], System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                          if (pr != null && a3.Length == 1) r = pr.GetValue(null);
                          else { var fi = G.GetField(a3[0], System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                            if (fi != null && a3.Length == 1) r = fi.GetValue(null);
                            else { var ms = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(G.GetMethods(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic), m => m.Name == a3[0] && m.GetParameters().Length == a3.Length - 1));
                              if (ms.Length == 0) { Write("fehlt " + a3[0]); break; } var m0 = ms[0]; var ps0 = m0.GetParameters(); var args = new object[ps0.Length];
                              for (int k = 0; k < ps0.Length; k++) { var t = ps0[k].ParameterType; string v = a3[k + 1]; args[k] = t == typeof(string) ? v : t == typeof(bool) ? (object)(v == "1" || v == "true") : t == typeof(Vector3) ? (object)LunarCleanup.Core.Game.Cur.pd.cells[v == "front" ? System.Linq.Enumerable.First(LunarCleanup.Core.Game.Cur.front) : int.Parse(v)].c.normalized : t == typeof(LunarCleanup.Core.PState) ? (object)LunarCleanup.Core.Game.Cur : t == typeof(Vector2) ? (object)new Vector2(float.Parse(v.Split(',')[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(v.Split(',')[1], System.Globalization.CultureInfo.InvariantCulture)) : System.Convert.ChangeType(v, t, System.Globalization.CultureInfo.InvariantCulture); }
                              r = m0.Invoke(null, args); } }
                          Write("ok " + c + " = " + (r == null ? "null" : r.ToString())); break; }
                        if (c == "state") { var G = typeof(LunarCleanup.Core.Game); var sb = new System.Text.StringBuilder("ok state cr=" + LunarCleanup.Core.Game.S.credits.ToString("0") + " last=" + LunarCleanup.Core.Game.S.lastActive + " now=" + LunarCleanup.Core.Game.Now());
                            foreach (var q in LunarCleanup.Core.Game.P.Values) { var modes = new System.Collections.Generic.Dictionary<string,int>(); foreach (var v in q.sv.veh) modes[v.mode] = (modes.TryGetValue(v.mode, out var n) ? n : 0) + 1; sb.Append("\n" + q.pid + " clean=" + q.nClean + " roh=" + LunarCleanup.Core.Game.RohSum(q).ToString("0") + " prod=" + LunarCleanup.Core.Game.ProdSum(q).ToString("0") + " rockets=" + q.sv.nRockets + " veh=" + string.Join(",", System.Linq.Enumerable.Select(modes, kv => kv.Key + ":" + kv.Value)) + " ef=" + q.ef.ToString("0.00") + " sell=" + LunarCleanup.Core.Game.Sum(q.sv.sellBuf).ToString("0") + "/" + LunarCleanup.Core.Game.SellCap(q).ToString("0") + " sold=" + q.sv.soldP.ToString("0") + " rk=" + q.sv.rk.ToString("0") + " rigs=" + q.sv.rigs.Count + " cr=" + q.sv.crystals.Count); }
                            Write(sb.ToString()); break; }
                        else if (c.StartsWith("zoom ")) { var ps0 = LunarCleanup.Core.Game.Cur; LunarCleanup.Gameplay.GameRoot.ZoomReq = float.Parse(c.Substring(5), System.Globalization.CultureInfo.InvariantCulture); LunarCleanup.Gameplay.GameRoot.FocusReq = ps0.pd.cells[ps0.pd.baseCell].c; Write("ok " + c); }
                        else if (c.StartsWith("offline ")) { var gr = Object.FindAnyObjectByType<LunarCleanup.Gameplay.GameRoot>(); var mi = typeof(LunarCleanup.Gameplay.GameRoot).GetMethod("Offline", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); gr.StartCoroutine((System.Collections.IEnumerator)mi.Invoke(gr, new object[] { float.Parse(c.Substring(8)) })); Write("ok " + c); break; }
                        if (c.StartsWith("travel ")) { var pid = c.Substring(7); if (!LunarCleanup.Core.Game.P.ContainsKey(pid)) { LunarCleanup.Core.Game.S.credits += 1e12; LunarCleanup.Core.Game.Unlock(pid); } else LunarCleanup.Core.Game.Travel(pid); Write("ok " + c); break; }
                        if (c.StartsWith("menu ")) { bool ok = EditorApplication.ExecuteMenuItem(c.Substring(5)); Write((ok ? "ok " : "fehlt ") + c); }
                        else Write("unbekannt: " + c);
                        break;
                }
            }
            catch (System.Exception e) { Write("Fehler: " + e); }
        }
        static string StripKey(string j, string key)
        {
            string pat = "\"" + key + "\":"; int i;
            while ((i = j.IndexOf(pat)) >= 0)
            {
                int e = i + pat.Length, depth = 0; bool str = false;
                for (; e < j.Length; e++) { char ch = j[e]; if (str) { if (ch == '\\') e++; else if (ch == '"') str = false; continue; } if (ch == '"') str = true; else if (ch == '[' || ch == '{') depth++; else if (ch == ']' || ch == '}') { if (depth == 0) break; depth--; } else if (ch == ',' && depth == 0) break; }
                int st = i; if (e < j.Length && j[e] == ',') e++; else if (st > 0 && j[st - 1] == ',') st--;
                j = j.Remove(st, e - st);
            }
            return j;
        }
        /// <summary>Game-Ansicht auf eine feste Auflösung stellen (für Hochformat-Screenshots mit Oberfläche).</summary>
        static string SetGameView(int w, int h)
        {
            var asm = typeof(Editor).Assembly; var gvs = asm.GetType("UnityEditor.GameViewSizes"); var single = typeof(ScriptableSingleton<>).MakeGenericType(gvs);
            var inst = single.GetProperty("instance").GetValue(null); var grpType = (GameViewSizeGroupType)gvs.GetProperty("currentGroupType").GetValue(inst);
            var group = gvs.GetMethod("GetGroup").Invoke(inst, new object[] { (int)grpType }); var gType = group.GetType();
            int total = (int)gType.GetMethod("GetTotalCount").Invoke(group, null); int idx = -1;
            for (int i = 0; i < total; i++) { var sz = gType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i }); var st = sz.GetType(); if ((int)st.GetProperty("width").GetValue(sz) == w && (int)st.GetProperty("height").GetValue(sz) == h) { idx = i; break; } }
            if (idx < 0)
            {
                var szType = asm.GetType("UnityEditor.GameViewSize"); var enumType = asm.GetType("UnityEditor.GameViewSizeType");
                var ctor = szType.GetConstructor(new[] { enumType, typeof(int), typeof(int), typeof(string) }); var sz = ctor.Invoke(new object[] { System.Enum.Parse(enumType, "FixedResolution"), w, h, "LC " + w + "x" + h });
                gType.GetMethod("AddCustomSize").Invoke(group, new[] { sz }); idx = total;
            }
            var gvType = asm.GetType("UnityEditor.GameView"); var gv = EditorWindow.GetWindow(gvType);
            var prop = gvType.GetProperty("selectedSizeIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (prop != null) prop.SetValue(gv, idx); else gvType.GetMethod("SizeSelectionCallback", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Invoke(gv, new object[] { idx, null });
            gv.Repaint(); return "ok gameview " + w + "x" + h + " #" + idx;
        }
        static void Write(string s) { try { File.WriteAllText(Out, System.DateTime.Now.ToString("HH:mm:ss") + " " + s); } catch { } }
            /// <summary>04.12.: Game-Ansicht auf feste Auflösung stellen (für App-Store-Screenshots mit Oberfläche).</summary>
        static string GvSize(int w, int h)
        {
            var asm = typeof(Editor).Assembly; var sizesT = asm.GetType("UnityEditor.GameViewSizes"); var single = typeof(ScriptableSingleton<>).MakeGenericType(sizesT);
            var inst = single.GetProperty("instance").GetValue(null); var gt = sizesT.GetProperty("currentGroupType").GetValue(inst);
            var group = sizesT.GetMethod("GetGroup").Invoke(inst, new[] { gt }); var gT = group.GetType();
            int total = (int)gT.GetMethod("GetTotalCount").Invoke(group, null); int idx = -1;
            for (int i = 0; i < total; i++) { var sz = gT.GetMethod("GetGameViewSize").Invoke(group, new object[] { i }); var szT = sz.GetType(); if ((int)szT.GetProperty("width").GetValue(sz) == w && (int)szT.GetProperty("height").GetValue(sz) == h && szT.GetProperty("sizeType").GetValue(sz).ToString() == "FixedResolution") { idx = i; break; } }
            if (idx < 0)
            {
                var sizeT = asm.GetType("UnityEditor.GameViewSize"); var typeT = asm.GetType("UnityEditor.GameViewSizeType");
                var ctor = sizeT.GetConstructor(new[] { typeT, typeof(int), typeof(int), typeof(string) });
                var nsz = ctor.Invoke(new object[] { System.Enum.Parse(typeT, "FixedResolution"), w, h, "LC " + w + "x" + h });
                gT.GetMethod("AddCustomSize").Invoke(group, new[] { nsz }); idx = (int)gT.GetMethod("GetTotalCount").Invoke(group, null) - 1;
            }
            var gvT = asm.GetType("UnityEditor.GameView"); var gv = EditorWindow.GetWindow(gvT);
            var prop = gvT.GetProperty("selectedSizeIndex", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic); prop.SetValue(gv, idx);
            var sm = gvT.GetMethod("SnapZoom", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); gv.Repaint();
            return "gvsize " + w + "x" + h + " idx " + idx;
        }
    }
}

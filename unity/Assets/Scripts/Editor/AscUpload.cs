// Fabian 03.12.: lädt Dateien zu Apples vorbereiteten Upload-Adressen hoch (Game-Center-Bilder, Prüf-Screenshots).
// Eingabe: Temp/asc_ops.json (aus App Store Connect: Reservierungen), Dateien in Temp/<ordner>/. Ausgabe: Temp/asc_up.txt
using System.Net.Http;
using UnityEditor;
using UnityEngine;

namespace LunarCleanup.EditorTools
{
    public static class AscUpload
    {
        [System.Serializable] class Op { public string m, u; public long o, n; public string[] hk, hv; }
        [System.Serializable] class Item { public string vid, id, file; public Op[] ops; }
        [System.Serializable] class List { public Item[] items; }
        [MenuItem("Lunar Cleanup/App Store: Upload-Liste aus Zwischenablage")]
        public static void FromClipboard() { var t = GUIUtility.systemCopyBuffer ?? ""; if (!t.StartsWith("{\"items\"")) { System.IO.File.WriteAllText("Temp/asc_up.txt", "keine Liste in der Zwischenablage"); return; } System.IO.File.WriteAllText("Temp/asc_ops.json", t); System.IO.File.WriteAllText("Temp/asc_up.txt", "Liste gespeichert " + t.Length); }
        [MenuItem("Lunar Cleanup/App Store: Dateien hochladen (Temp/asc_ops.json)")]
        public static void Run()
        {
            var list = JsonUtility.FromJson<List>(System.IO.File.ReadAllText("Temp/asc_ops.json")); var sb = new System.Text.StringBuilder(); int ok = 0, bad = 0;
            using (var http = new HttpClient())
                foreach (var it in list.items)
                {
                    var bytes = System.IO.File.ReadAllBytes(it.file); bool good = true;
                    foreach (var op in it.ops)
                    {
                        var part = new byte[op.n]; System.Array.Copy(bytes, op.o, part, 0, op.n);
                        var req = new HttpRequestMessage(new HttpMethod(op.m), op.u) { Content = new ByteArrayContent(part) };
                        for (int i = 0; i < (op.hk?.Length ?? 0); i++) if (!req.Content.Headers.TryAddWithoutValidation(op.hk[i], op.hv[i])) req.Headers.TryAddWithoutValidation(op.hk[i], op.hv[i]);
                        var res = http.SendAsync(req).Result; if (!res.IsSuccessStatusCode) { good = false; sb.AppendLine(it.vid + " " + (int)res.StatusCode + " " + res.Content.ReadAsStringAsync().Result); }
                    }
                    if (good) { ok++; sb.AppendLine("OK " + it.vid); } else bad++;
                }
            System.IO.File.WriteAllText("Temp/asc_up.txt", "ok " + ok + " fehler " + bad + "\n" + sb); Debug.Log("Lunar Cleanup: Upload ok " + ok + ", Fehler " + bad);
        }
    }
}

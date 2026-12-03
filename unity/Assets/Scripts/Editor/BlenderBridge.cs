// Fabian 03.12.: Brücke zu Blender. Bosse und Fahrzeuge sollen künftig in Blender entstehen (echte Formen, Skelett, Laufanimationen),
// gebaut von Python-Skripten in Modelle_Quelle/blender/. Unity startet Blender unsichtbar im Hintergrund, Blender exportiert FBX
// (mit Animationen) nach Assets/Resources/LC/… und rendert Vorschaubilder nach Temp/blender/. Fernbefehl: „menu Lunar Cleanup/Blender: …“.
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace LunarCleanup.EditorTools
{
    public static class BlenderBridge
    {
        static readonly string[] Candidates = { "/Applications/Blender.app/Contents/MacOS/Blender", System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile) + "/Applications/Blender.app/Contents/MacOS/Blender" };
        public static string Exe { get { foreach (var c in Candidates) if (File.Exists(c)) return c; return null; } }

        [MenuItem("Lunar Cleanup/Blender: prüfen")]
        public static void Check()
        {
            Directory.CreateDirectory("Temp/blender"); var exe = Exe;
            if (exe == null) { File.WriteAllText("Temp/blender/status.txt", "fehlt: Blender ist nicht installiert (/Applications/Blender.app)"); Debug.LogWarning("Blender fehlt"); return; }
            Run(exe, "-b --factory-startup --python-expr \"import bpy,sys; open('Temp/blender/status.txt','w').write('ok Blender ' + bpy.app.version_string)\"");
        }

        /// <summary>Führt Modelle_Quelle/blender/build.py aus (Argumente aus Temp/blender/args.txt, z. B. „boss moon“ oder „alle“).</summary>
        [MenuItem("Lunar Cleanup/Blender: Modelle bauen")]
        public static void Build()
        {
            Directory.CreateDirectory("Temp/blender"); var exe = Exe; if (exe == null) { File.WriteAllText("Temp/blender/status.txt", "fehlt: Blender ist nicht installiert"); return; }
            string script = Path.GetFullPath("Modelle_Quelle/blender/build.py"); if (!File.Exists(script)) { File.WriteAllText("Temp/blender/status.txt", "fehlt: " + script); return; }
            string args = File.Exists("Temp/blender/args.txt") ? File.ReadAllText("Temp/blender/args.txt").Trim() : "alle";
            File.WriteAllText("Temp/blender/status.txt", "läuft: " + args);
            Run(exe, "-b --factory-startup --python \"" + script + "\" -- --projekt \"" + Path.GetFullPath(".") + "\" " + args, () => { AssetDatabase.Refresh(); });
        }

        static void Run(string exe, string args, System.Action done = null)
        {
            var psi = new ProcessStartInfo(exe, args) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, WorkingDirectory = Path.GetFullPath(".") };
            var p = new Process { StartInfo = psi, EnableRaisingEvents = true }; var log = new System.Text.StringBuilder();
            p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
            p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (log) log.AppendLine(e.Data); };
            p.Exited += (s, e) =>
            {
                lock (log) File.WriteAllText("Temp/blender/log.txt", log.ToString());
                int code = p.ExitCode; EditorApplication.delayCall += () =>
                {
                    var st = File.Exists("Temp/blender/status.txt") ? File.ReadAllText("Temp/blender/status.txt") : "";
                    if (st.StartsWith("läuft")) File.WriteAllText("Temp/blender/status.txt", (code == 0 ? "ok " : "fehler " + code + " ") + st.Substring(6));
                    done?.Invoke();
                };
            };
            p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
        }
    }
}

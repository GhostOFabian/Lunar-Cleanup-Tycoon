// Fabian 02.12.: Xcode-Befehle aus Unity starten (läuft im Hintergrund, Ausgabe in Temp/xcode.log, Ende in Temp/xcode_done.txt).
// „Prüfen“ baut ohne Signieren (Fehler in den nativen .mm-Dateien finden). „Archivieren + hochladen“ braucht das Apple Developer Program
// und den Apple-Account in Xcode → Einstellungen → Accounts; signiert automatisch und lädt zu App Store Connect/TestFlight hoch.
using System.Diagnostics;
using System.IO;
using System.Threading;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace LunarCleanup.EditorTools
{
    public static class XcodeRun
    {
        const string Proj = "Builds/iOS/Unity-iPhone.xcodeproj";
        [MenuItem("Lunar Cleanup/Xcode: ohne Signieren prüfen")]
        public static void Check() => Run("-project \"" + Proj + "\" -scheme Unity-iPhone -configuration Release -sdk iphoneos -destination generic/platform=iOS build CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO -quiet", null);
        [MenuItem("Lunar Cleanup/Xcode: archivieren und zu TestFlight hochladen")]
        public static void ArchiveUpload()
        {
            string arch = Path.GetFullPath("Builds/LunarCleanup.xcarchive"), exp = Path.GetFullPath("Builds/Export"), plist = Path.GetFullPath("Builds/ExportOptions.plist");
            string team = PlayerSettings.iOS.appleDeveloperTeamID;
            DedupePhases(); /* 04.12.: Unitys Anhängen-Modus doppelt Skript-Schritte → „Unexpected duplicate tasks“ */
            File.WriteAllText(plist, "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n<plist version=\"1.0\"><dict>" +
                "<key>method</key><string>app-store-connect</string><key>destination</key><string>upload</string><key>signingStyle</key><string>automatic</string>" +
                "<key>teamID</key><string>" + team + "</string><key>manageAppVersionAndBuildNumber</key><false/><key>uploadSymbols</key><true/></dict></plist>");
            Run("-project \"" + Proj + "\" -scheme Unity-iPhone -configuration Release -destination generic/platform=iOS -archivePath \"" + arch + "\" archive -allowProvisioningUpdates ENABLE_USER_SCRIPT_SANDBOXING=NO ENABLE_MODULE_VERIFIER=NO DEVELOPMENT_TEAM=" + team, /* 04.12.: Sandbox blockierte il2cpp */
                "-exportArchive -archivePath \"" + arch + "\" -exportPath \"" + exp + "\" -exportOptionsPlist \"" + plist + "\" -allowProvisioningUpdates");
        }
        /// <summary>Entfernt doppelte Einträge in den buildPhases-Listen der Xcode-Ziele (gleiche Zeile direkt hintereinander).</summary>
        static void DedupePhases()
        {
            string f = Path.Combine(Proj, "project.pbxproj"); if (!File.Exists(f)) return;
            var lines = File.ReadAllLines(f); var o = new System.Collections.Generic.List<string>(); bool inPh = false; var seen = new System.Collections.Generic.HashSet<string>(); int n = 0;
            foreach (var l in lines)
            {
                string t = l.Trim(); if (t == "buildPhases = (") { inPh = true; seen.Clear(); o.Add(l); continue; }
                if (inPh && t == ");") inPh = false;
                if (inPh && !seen.Add(t)) { n++; continue; }
                o.Add(l);
            }
            if (n > 0) { File.WriteAllLines(f, o); UnityEngine.Debug.Log("Lunar Cleanup: " + n + " doppelte Xcode-Schritte entfernt"); }
        }
        /// <summary>04.12. (Fabian: ohne TestFlight): Release bauen und per devicectl auf das per Kabel/WLAN verbundene iPhone installieren.</summary>
        [MenuItem("Lunar Cleanup/Xcode: privat aufs angeschlossene iPhone")]
        public static void PrivateInstall()
        {
            DedupePhases(); string team = PlayerSettings.iOS.appleDeveloperTeamID; string dd = Path.GetFullPath("Builds/DerivedPrivat");
            string app = Path.Combine(dd, "Build/Products/Release-iphoneos/LunarCleanupTycoon.app"), sh = Path.GetFullPath("Temp/lc_install.sh");
            File.WriteAllText(sh, "#!/bin/sh\n" +
                "xcrun devicectl list devices -j /tmp/lc_dev.json >/dev/null 2>&1\n" +
                "ID=$(/usr/bin/python3 - <<'PY'\nimport json\nd=json.load(open('/tmp/lc_dev.json'))['result']['devices']\nd=[x for x in d if x.get('hardwareProperties',{}).get('platform')=='iOS']\nprint(d[0]['identifier'] if d else '')\nPY\n)\n" +
                "echo \"Geraet: $ID\"\n" +
                "if [ -z \"$ID\" ]; then echo 'Kein iPhone gefunden – per Kabel anschliessen und entsperren'; exit 3; fi\n" +
                "xcrun devicectl device install app --device \"$ID\" \"" + app + "\"\n");
            Run("-project \"" + Proj + "\" -scheme Unity-iPhone -configuration Release -destination generic/platform=iOS -derivedDataPath \"" + dd + "\" build -allowProvisioningUpdates -allowProvisioningDeviceRegistration ENABLE_USER_SCRIPT_SANDBOXING=NO ENABLE_MODULE_VERIFIER=NO" + (team != "" ? " DEVELOPMENT_TEAM=" + team : ""),
                "@sh " + sh);
        }
        [MenuItem("Lunar Cleanup/Xcode: nur hochladen (vorhandenes Archiv)")]
        public static void UploadOnly()
        {
            string arch = Path.GetFullPath("Builds/LunarCleanup.xcarchive"), exp = Path.GetFullPath("Builds/Export"), plist = Path.GetFullPath("Builds/ExportOptions.plist");
            Run("-exportArchive -archivePath \"" + arch + "\" -exportPath \"" + exp + "\" -exportOptionsPlist \"" + plist + "\" -allowProvisioningUpdates", null);
        }
        static void Run(string args, string then)
        {
            string log = Path.GetFullPath("Temp/xcode.log"), done = Path.GetFullPath("Temp/xcode_done.txt"), cwd = Path.GetFullPath(".");
            File.WriteAllText(log, ""); if (File.Exists(done)) File.Delete(done);
            new Thread(() =>
            {
                int code = Exec(args, log, cwd);
                if (code == 0 && then != null) code = Exec(then, log, cwd);
                File.WriteAllText(done, code == 0 ? "OK" : "FEHLER " + code);
            }) { IsBackground = true }.Start();
            Debug.Log("Lunar Cleanup: xcodebuild gestartet – Ausgabe in Temp/xcode.log");
        }
        static int Exec(string args, string log, string cwd)
        {
            var psi = args.StartsWith("@sh ") ? new ProcessStartInfo("/bin/sh", "\"" + args.Substring(4) + "\"") : new ProcessStartInfo("/usr/bin/xcodebuild", args); psi.WorkingDirectory = cwd; psi.UseShellExecute = false; psi.RedirectStandardOutput = true; psi.RedirectStandardError = true; psi.CreateNoWindow = true;
            using (var p = new Process { StartInfo = psi })
            using (var w = new StreamWriter(log, true) { AutoFlush = true })
            {
                p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (w) w.WriteLine(e.Data); };
                p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (w) w.WriteLine(e.Data); };
                w.WriteLine("$ xcodebuild " + args); p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine(); p.WaitForExit(); w.WriteLine("exit " + p.ExitCode); return p.ExitCode;
            }
        }
    }
}

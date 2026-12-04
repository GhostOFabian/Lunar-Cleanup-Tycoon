// Fabian 02.12.: echte In-App-Käufe auf dem iPhone/iPad (StoreKit, siehe Plugins/iOS/LCStore.mm).
// Produkt-IDs in App Store Connect: com.fabian.lunarcleanup.<id>  (z. B. com.fabian.lunarcleanup.supporter).
// Ablauf: beim Start Produkte laden (echte Preise ersetzen die Beispielpreise) → Kauf → Apple bestätigt → Platform.Grant → Transaktion abschließen.
// Im Editor und im Browser gibt es keine Käufe (der Shop zeigt dort eine Vorschau).
using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR && !LC_PRIVAT
using System.Runtime.InteropServices;
#endif

namespace LunarCleanup.Core
{
    public static class Store
    {
#if UNITY_IOS && !UNITY_EDITOR && !LC_PRIVAT
        [DllImport("__Internal")] static extern void LC_StoreInit(string idsCsv);
        [DllImport("__Internal")] static extern bool LC_StoreCanPay();
        [DllImport("__Internal")] static extern bool LC_StoreBuy(string pid);
        [DllImport("__Internal")] static extern void LC_StoreRestore();
        [DllImport("__Internal")] static extern void LC_StoreFinish(string tid);
        public const bool Native = true;
#else
        public const bool Native = false;
#endif
        public const string Prefix = "com.fabian.lunarcleanup.";
        /// <summary>Store erreichbar und Produkte geladen.</summary>
        public static bool Ready { get; private set; }
        public static bool Busy { get; private set; }
        static Action<bool> pendingCb; static string pendingId;
        static readonly HashSet<string> granted = new HashSet<string>(); // doppelte Meldungen derselben Transaktion abfangen

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Ready = Busy = false; pendingCb = null; pendingId = null; granted.Clear(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (!Native) return; AppleBridge.Ensure();
            var ids = new List<string>(); foreach (var o in Platform.Offers) ids.Add(Prefix + o.id);
#if UNITY_IOS && !UNITY_EDITOR && !LC_PRIVAT
            LC_StoreInit(string.Join(",", ids));
#endif
        }
        internal static void ProductsLoaded(string msg)
        {
            if (string.IsNullOrEmpty(msg)) { Ready = false; return; }
            foreach (var line in msg.Split('\n'))
            {
                var p = line.Split('\t'); if (p.Length < 2 || !p[0].StartsWith(Prefix)) continue; string id = p[0].Substring(Prefix.Length);
                foreach (var o in Platform.Offers) if (o.id == id) { o.price = p[1]; o.live = true; }
            }
            Ready = true;
        }
        /// <summary>04.12. (Fabian: App nicht veröffentlichen): Privatversion ohne App Store – alles im Shop ist kostenlos.</summary>
#if LC_PRIVAT
        public const bool Privat = true;
#else
        public const bool Privat = false;
#endif
        public static void Buy(ShopOffer o, Action<bool> done)
        {
            if (Privat) { Platform.Grant(o.id); Game.Toast(o.name + " freigeschaltet (Privatversion)", "good"); Game.Save(); done?.Invoke(true); return; }
            if (!Native || !Ready || !o.live) { done?.Invoke(false); Game.Toast(Native ? "Der App Store ist gerade nicht erreichbar – versuch es gleich noch einmal" : "Käufe gibt es nur in der App", "bad"); return; }
#if UNITY_IOS && !UNITY_EDITOR && !LC_PRIVAT
            if (!LC_StoreCanPay()) { done?.Invoke(false); Game.Toast("Käufe sind auf diesem Gerät gesperrt (Bildschirmzeit)", "bad"); return; }
            if (Busy) return; Busy = true; pendingCb = done; pendingId = o.id;
            if (!LC_StoreBuy(Prefix + o.id)) { Busy = false; pendingCb = null; done?.Invoke(false); }
#endif
        }
        public static void Restore()
        {
            if (!Native) return; Game.Toast("Käufe werden wiederhergestellt …", "");
#if UNITY_IOS && !UNITY_EDITOR && !LC_PRIVAT
            LC_StoreRestore();
#endif
        }
        internal static void Purchased(string msg)
        {
            var p = msg.Split('|'); if (p.Length < 3) return; string pid = p[0], tid = p[1]; bool restored = p[2] == "1";
            if (pid.StartsWith(Prefix)) pid = pid.Substring(Prefix.Length);
            var o = Platform.Offers.Find(x => x.id == pid);
            if (o != null && granted.Add(tid))
            {
                if (restored) { if (!o.consumable) Platform.Grant(pid); } /* Wiederherstellen: nur dauerhafte Käufe */
                else Platform.Grant(pid);
                if (!restored && pid != "coffee" && pid != "supporter") Game.Toast(o.name + " gekauft – danke!", "good");
            }
#if UNITY_IOS && !UNITY_EDITOR && !LC_PRIVAT
            LC_StoreFinish(tid); /* erst nach dem Vergeben abschließen – sonst ginge ein Kauf bei einem Absturz verloren */
#endif
            if (pendingId == pid) { Busy = false; var cb = pendingCb; pendingCb = null; pendingId = null; cb?.Invoke(true); }
            Game.Save();
        }
        internal static void Failed(string msg)
        {
            var p = msg.Split('|'); bool cancel = p.Length > 1 && p[1] == "1";
            if (!cancel) Game.Toast("Kauf hat nicht geklappt" + (p.Length > 2 && p[2] != "" ? ": " + p[2] : ""), "bad");
            Busy = false; var cb = pendingCb; pendingCb = null; pendingId = null; cb?.Invoke(false);
        }
        internal static void RestoreDone(string msg) => Game.Toast(msg.StartsWith("1") ? "Fertig – deine Käufe sind wieder da" : "Wiederherstellen hat nicht geklappt", msg.StartsWith("1") ? "good" : "bad");
    }
}

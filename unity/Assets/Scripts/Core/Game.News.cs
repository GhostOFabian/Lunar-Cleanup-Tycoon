// Fabian 03.12.: Briefumschlag in den Einstellungen – zeigt nur die Änderungen des neusten Updates.
// Bei jedem Update: NewsVersion hochzählen und die Liste ersetzen (nicht anhängen).
using UnityEngine;

namespace LunarCleanup.Core
{
    public static partial class Game
    {
        public const string NewsVersion = "1.0 (0.8)";
        public static readonly (string title, string text)[] News =
        {
            ("Schwebebahn", "Statt Ringbahn: Jeder Bohrturm hat seine eigene Schwebebahn zum Bahnhof außerhalb der Basis, nichts kreuzt sich mehr. Eine Pipeline pumpt alles automatisch ins Rohstofflager, Fahrzeuge fahren unten durch."),
            ("Bohrtürme verteilt", "Freie Bohrtürme brauchen jetzt Abstand zueinander und verteilen sich über den ganzen Planeten."),
            ("Tipp-Knopf", "Rechts unten gibt es jetzt eine Glühbirne: Sie zeigt dir, was du als Nächstes tun könntest – nur wenn du willst."),
            ("Flitzer kämpft mit", "Fahr mit dem Flitzer nah an einen Boss – sein Wasserwerfer spritzt automatisch mit."),
            ("Boss-Belohnungen", "Nach dem ersten Sieg steht der Boss als Trophäe in deiner Basis, und der Planet verkauft dauerhaft 10 % teurer. Nach 3 verschiedenen Bossen gibt es die Trophäenjäger-Flotte."),
            ("Weihnachten", "Im Dezember schneit es, die Basis leuchtet, und ab und zu landet ein Rentierschlitten mit einem Geschenk. 5 Geschenke = Weihnachts-Flotte."),
            ("Frachter", "Frachter fliegen manchmal im Konvoi und werfen ab und zu eine Versorgungskiste ab."),
            ("Basisstufen 6–8", "Drei neue Basisstufen mit mehr Fahrzeugplätzen und höheren Verkaufspreisen."),
            ("Windräder", "Auf Planeten mit Atmosphäre kannst du Windräder für mehr Strom bauen."),
        };
        const string NewsKey = "LunarCleanup.NewsSeen";
        public static bool NewsUnread => PlayerPrefs.GetString(NewsKey, "") != NewsVersion;
        public static void NewsRead() { PlayerPrefs.SetString(NewsKey, NewsVersion); PlayerPrefs.Save(); }
    }
}

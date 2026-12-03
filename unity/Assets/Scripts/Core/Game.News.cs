// Fabian 03.12.: Briefumschlag in den Einstellungen – zeigt nur die Änderungen des neusten Updates.
// Bei jedem Update: NewsVersion hochzählen und die Liste ersetzen (nicht anhängen).
using UnityEngine;

namespace LunarCleanup.Core
{
    public static partial class Game
    {
        public const string NewsVersion = "1.0 (0.7)";
        public static readonly (string title, string text)[] News =
        {
            ("Güterbahn und Endlager", "Im Fenster eines Bohrturms kannst du ein zentrales Endlager bauen. Dann fährt zu jedem Bohrturm ein Güterzug über eine Ringbahn um die Basis und bringt die Rohstoffe ins Endlager – Fahrzeuge und Drohnen werden frei."),
            ("Forschung nach Plan", "Die Forschung steht jetzt in der besten Ausbau-Reihenfolge, die nächste ist markiert, und jede zeigt, welches Gebäude sie freischaltet. Ist ein Gebäude noch gesperrt, bringt dich sein Knopf direkt zur Forschung."),
            ("Seitenbürsten statt Begleiter", "Die Begleitfahrzeuge sind weg. Das Upgrade heißt jetzt Seitenbürsten und macht deinen Flitzer je Stufe 10 % breiter – gekaufte Stufen bleiben erhalten."),
            ("Ruhige Kamera", "Beim Fahren bleibt dein Flitzer immer in der Bildmitte."),
        };
        const string NewsKey = "LunarCleanup.NewsSeen";
        public static bool NewsUnread => PlayerPrefs.GetString(NewsKey, "") != NewsVersion;
        public static void NewsRead() { PlayerPrefs.SetString(NewsKey, NewsVersion); PlayerPrefs.Save(); }
    }
}

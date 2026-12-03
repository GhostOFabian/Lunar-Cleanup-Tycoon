// Fabian 03.12.: Briefumschlag in den Einstellungen – zeigt nur die Änderungen des neusten Updates.
// Bei jedem Update: NewsVersion hochzählen und die Liste ersetzen (nicht anhängen).
using UnityEngine;

namespace LunarCleanup.Core
{
    public static partial class Game
    {
        public const string NewsVersion = "1.0 (0.3)";
        public static readonly (string title, string text)[] News =
        {
            ("Fahren ohne Ablenkung", "Beim Fahren mit dem Putzflitzer verschwindet die Oberfläche. Das Lenkkreuz sitzt jetzt mittig und ist größer."),
            ("Faire Sterne", "Der dritte Stern (alle Puzzleteile schnell finden) hat jetzt ein Zeitlimit passend zur Planetengröße: Mars 1 h, große Planeten mehrere Stunden. Die Uhr läuft erst ab dem ersten Teil und nicht, während du offline bist."),
            ("Bonus-Aufträge", "Neuer Auftrag „Flitzer-Tour“. „Sternenstaub-Jagd“ ist raus – sie hing vom Zufall ab. „Blitzputz“ verlangt nie mehr Parzellen, als noch schmutzig sind."),
            ("Shop", "Neue Angebote in 5 Preisstufen: Startkapital, Credit-Kiste, Credit-Tresor und das Gründer-Paket."),
            ("Neuigkeiten", "Dieser Briefumschlag zeigt dir nach jedem Update, was neu ist."),
        };
        const string NewsKey = "LunarCleanup.NewsSeen";
        public static bool NewsUnread => PlayerPrefs.GetString(NewsKey, "") != NewsVersion;
        public static void NewsRead() { PlayerPrefs.SetString(NewsKey, NewsVersion); PlayerPrefs.Save(); }
    }
}

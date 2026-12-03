// Fabian 03.12.: Briefumschlag in den Einstellungen – zeigt nur die Änderungen des neusten Updates.
// Bei jedem Update: NewsVersion hochzählen und die Liste ersetzen (nicht anhängen).
using UnityEngine;

namespace LunarCleanup.Core
{
    public static partial class Game
    {
        public const string NewsVersion = "1.0 (0.4)";
        public static readonly (string title, string text)[] News =
        {
            ("Puzzle-Hinweis", "Sobald du das erste Puzzleteil gefunden hast, zeigt ein schwaches Leuchten, wo das nächste liegt."),
            ("Beute beim Fahren", "Liegen noch Kisten von einem Boss herum, siehst du beim Fahren, wie viele es sind – ein Pfeil zeigt zur nächsten."),
        };
        const string NewsKey = "LunarCleanup.NewsSeen";
        public static bool NewsUnread => PlayerPrefs.GetString(NewsKey, "") != NewsVersion;
        public static void NewsRead() { PlayerPrefs.SetString(NewsKey, NewsVersion); PlayerPrefs.Save(); }
    }
}

// Fabian 03.12.: Briefumschlag in den Einstellungen – zeigt nur die Änderungen des neusten Updates.
// Bei jedem Update: NewsVersion hochzählen und die Liste ersetzen (nicht anhängen).
using UnityEngine;

namespace LunarCleanup.Core
{
    public static partial class Game
    {
        public const string NewsVersion = "1.0 (0.6)";
        public static readonly (string title, string text)[] News =
        {
            ("Neue Bosse", "Alle 18 Bosse sind neu gebaut – in Blender, mit Skelett und echten Animationen: Sie laufen, atmen und holen zum Angriff aus."),
            ("Fahren", "Der Flitzer putzt jetzt eine schmalere Spur und sammelt beim Vorbeifahren Beute-Kisten, reife Kristalle und Schatztruhen ein."),
            ("Putzmobil XL", "Die letzte Flitzer-Stufe fliegt nicht mehr: Das Putzmobil XL fährt, ist größer, hat eine zweite Walze und putzt mit mehr Druck."),
        };
        const string NewsKey = "LunarCleanup.NewsSeen";
        public static bool NewsUnread => PlayerPrefs.GetString(NewsKey, "") != NewsVersion;
        public static void NewsRead() { PlayerPrefs.SetString(NewsKey, NewsVersion); PlayerPrefs.Save(); }
    }
}

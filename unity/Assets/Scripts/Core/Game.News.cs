// Fabian 03.12.: Briefumschlag in den Einstellungen – zeigt nur die Änderungen des neusten Updates.
// Bei jedem Update: NewsVersion hochzählen und die Liste ersetzen (nicht anhängen).
using UnityEngine;

namespace LunarCleanup.Core
{
    public static partial class Game
    {
        public const string NewsVersion = "1.0 (0.5)";
        public static readonly (string title, string text)[] News =
        {
            ("Bosse wandern", "Bosse ziehen jetzt über den ganzen Planeten und schauen immer wieder an deiner Basis vorbei. Sie bewegen sich lebendiger, wirken detaillierter und sind von nah nicht mehr hohl."),
            ("Squad", "Mit jeder Basisstufe bekommst du eine Einheit geschenkt, und das Squad rückt von selbst aus. Der Wasserstrahl kommt jetzt sichtbar aus der Düse."),
            ("Flitzer überall", "Putzflitzer-Upgrades gelten jetzt auf allen Planeten und bleiben beim Reisen erhalten. Jede einzelne Stufe sieht man am Fahrzeug: Auspuffe, Düsen, Tank, Lichter, Spoiler. Dafür kosten sie deutlich mehr, und das Tempo ist ruhiger, damit der Flitzer im Bild bleibt."),
            ("Skins", "Im Shop gibt es jetzt Skins für alle Fahrzeuge (Chrom, Neon, Lava, Polarlicht, Gold) – jeden kannst du 15 Sekunden lang ansehen, bevor du kaufst. Die Farbe deines Putzflitzers wählst du kostenlos."),
            ("Gründer-Flotte", "Das Gründer-Paket bringt jetzt einen eigenen Skin: Nachtblau mit leuchtenden Goldkanten, Goldglanz, Wimpel und Leuchtleisten an jedem Fahrzeug."),
            ("Räder und Rotoren", "Räder, Bürsten und Rotoren drehen sich bei allen Fahrzeugen sauber um ihre Mitte – auch bei Flotte, Begleitern und Squad."),
            ("Unterbodenlicht", "Nachts leuchten alle Fahrzeuge von unten in ihrer Farbe – zoom heraus und sieh deine Flotte als Lichtpunkte über den Planeten ziehen."),
            ("Lebensanzeige für Bosse", "Über jedem Boss schwebt ein Lebensbalken, und oben zeigt eine Leiste Leben, Wut, Entfernung und was dein Squad gerade macht."),
            ("Fahren", "Der Flitzer fährt nicht mehr durch Gebäude, Bohrtürme oder Außenlager, putzt eine schmalere Spur und sammelt beim Vorbeifahren Beute-Kisten, reife Kristalle und Schatztruhen ein. Im Tutorial reicht eine kurze Runde, um weiterzukommen."),
            ("Putzmobil XL", "Die letzte Flitzer-Stufe fliegt nicht mehr: Das Putzmobil XL fährt, ist größer, hat eine zweite Walze und putzt mit mehr Druck."),
            ("Tutorial", "Hängt ein Schritt länger als 2,5 Minuten, kannst du ihn mit einem Tipp auf den Tutorial-Kasten überspringen. Die Rakete startest du, sobald Fracht drin ist."),
            ("Hinweise", "Ein schwaches Leuchten zeigt dir das nächste Puzzleteil. Beim Fahren siehst du, wie viele Beutekisten noch liegen."),
        };
        const string NewsKey = "LunarCleanup.NewsSeen";
        public static bool NewsUnread => PlayerPrefs.GetString(NewsKey, "") != NewsVersion;
        public static void NewsRead() { PlayerPrefs.SetString(NewsKey, NewsVersion); PlayerPrefs.Save(); }
    }
}

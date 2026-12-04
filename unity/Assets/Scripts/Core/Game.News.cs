// Fabian 03.12.: Briefumschlag in den Einstellungen – zeigt nur die Änderungen des neusten Updates.
// Bei jedem Update: NewsVersion hochzählen und die Liste ersetzen (nicht anhängen).
using UnityEngine;

namespace LunarCleanup.Core
{
    public static partial class Game
    {
        public const string NewsVersion = "1.0 (0.10)";
        public static readonly (string title, string text)[] News =
        {
            ("Putzflitzer kommt später", "Am Anfang putzt du von Hand. Ab Basisstufe 3 schaltest du deinen Putzflitzer unter „Upgrades“ frei. Handgerät und Flitzer rüstest du jetzt getrennt auf."),
            ("Belohnungen", "Medaillen und Erfolge bringen am Anfang weniger Credits und wachsen mit deiner Basisstufe."),
            ("Erzkanonen", "Die Schwebebahn ist weg. Mit dem Fangtrichter bekommt jeder Bohrturm eine Erzkanone und schießt seine Ladung in leuchtenden Kapseln im hohen Bogen zur Basis. Der Trichter öffnet seine Klappen und leitet alles ins Rohstofflager."),
            ("Feste Bohrplätze", "Bohrtürme stehen jetzt auf festen Bohrplätzen, alle im gleichen Abstand zur Basis. 6 Plätze sind offen, mit den Basisstufen 6 bis 8 kommen weitere dazu. Deine alten Bohrtürme sind mit Stufe und Inhalt auf die Bohrplätze umgezogen."),
            ("Außenlager", "Außenlager brauchst du nicht mehr für Bohrtürme. Sie bleiben Abladestelle für deine Fahrzeuge und schießen ihre Ladung ebenfalls per Erzkanone zur Basis – der Zug ist weg."),
        };
        const string NewsKey = "LunarCleanup.NewsSeen";
        public static bool NewsUnread => PlayerPrefs.GetString(NewsKey, "") != NewsVersion;
        public static void NewsRead() { PlayerPrefs.SetString(NewsKey, NewsVersion); PlayerPrefs.Save(); }
    }
}

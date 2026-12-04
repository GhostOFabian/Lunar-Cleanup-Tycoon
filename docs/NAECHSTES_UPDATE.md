# Sammelliste fürs nächste Update

**Stand 03.12., 21:45: Punkte 1–10 sind in 0.8 umgesetzt. Offen bleibt unten „Von früher noch offen“.**

## Umgesetzt in 0.8

Fabian sammelt hier Wünsche. **Erst umsetzen, wenn Fabian sagt: „jetzt das neue Update schreiben“.**

## Wünsche von Fabian

1. **Gleise ohne Überschneidungen** (03.12., 20:55): Die Gleise der Güterbahn dürfen sich nicht kreuzen oder überlappen, weder untereinander noch mit der Bahn der Außenlager.
2. **Züge fahren nicht ineinander** (03.12., 20:55): Auf der Ringbahn darf kein Zug durch einen anderen fahren. Sie müssen sich abwechseln oder getrennte Gleise haben.
3. **Bohrtürme gleichmäßig über den Planeten verteilen** (03.12., 20:55): Die Tiefenbau-Stellen sollen mit gleichem Abstand über den ganzen Planeten verteilt sein.
   - Stand im Code: Bohrtürme gehen auf jede saubere Parzelle außerhalb der Basis (ab Ring 2, nicht auf Seen). „Bester Platz“ bevorzugt reiche Vorkommen nahe der Basis. Einen Mindestabstand oder eine gleichmäßige Verteilung gibt es bisher **nicht**.

4. **Schwebebahn statt Ringbahn** (03.12., 21:00): Bahn auf Stelzen, Fahrzeuge fahren unten durch. Ein Bahnhof (Endlager) steht außerhalb der Basis, von dort bringt eine Pipeline alles automatisch ins Rohstofflager, damit am Ende immer automatisch gefördert wird.
   - Vorschlag Claude: Sternform – jeder Bohrturm hat seine eigene gerade Hochbahn-Linie zum Bahnhof, mit einer eigenen Kabine. So kreuzen sich die Linien nur am Bahnhof (dort fächern sie in getrennte Bahnsteige auf), und keine Kabine kann in eine andere fahren (löst 1 und 2). Höhe so, dass die Bahn über Gebäude und Fahrzeuge passt. Pipeline Bahnhof → Rohstofflager unterirdisch wie bei den Außenlagern, mit sichtbarer Pumpstation.

5. **Tipp-Knopf „Was jetzt?“** (03.12., 21:04): Freiwilliger Hinweis, was man als Nächstes bauen oder tun könnte, wenn man feststeckt. Nichts vorschreiben – nur auf Nachfrage.
   - Vorschlag Claude: kleiner Knopf (Glühbirne) in der Basis bzw. im Menü. Er prüft die Lage der Reihe nach (z. B. Lager voll → Rakete/Export, kein Strom → Energie, Gebäude durch Forschung gesperrt → welche Forschung, Geld fehlt → was am meisten Einnahmen bringt, nächste Basisstufe in Reichweite) und zeigt den einen wichtigsten Tipp mit Knopf „Hinbringen“. Darunter klein „Weiterer Tipp“ für die zweitbeste Idee.

6. **Hinweis: Fahrzeuge verbessern** (03.12., 21:27): Später darauf hinweisen, die Flotte aufzurüsten bzw. auf höhere Fahrzeugstufen umzusteigen, statt mit kleinem Roboter/Buggy herumzufahren.
   - Vorschlag Claude: Teil des Tipp-Knopfs (Punkt 5) plus einmal ein sanfter Hinweis, wenn ein besseres Fahrzeug bezahlbar ist und noch alte Fahrzeuge putzen („Tauschen“ gibt einen Teil des Preises zurück).
7. **Saison-Events** (03.12., 21:27): Weihnachten und weitere Events übers Jahr. Zum Beispiel Schnee, ab und zu landet ein Schlitten mit Rentieren. Das Schiff, das ab und zu vorbeifliegt, wirkt langweilig.
   - Vorschlag Claude: Weihnachten zuerst (1.–31.12.): Schneefall, Lichterketten an Gebäuden, Rentierschlitten landet ab und zu mit Geschenkkiste (einsammeln mit dem Flitzer), Weihnachts-Skin für die Flotte als Event-Belohnung. Danach Silvester (Feuerwerk), Ostern (Eiersuche), Halloween (Kürbisse, Geisterboss). Vorbeifliegendes Schiff: unterschiedliche Schiffe, manche landen und handeln, manche werfen Kisten ab.
8. **Mehr Tiefe je Planet oder Windräder?** (03.12., 21:27)
   - Einschätzung Claude: Mehr Ausbaustufen je Planet (6–8) bringen mehr als Windräder, weil die Ressourcen weiter wachsen und neue Stufen neue Ziele geben. Windräder als planetentypische Energie nur auf Planeten mit Atmosphäre (Mars, Venus, Titan), als kleine Abwechslung.
9. **Gründe zum Weiterspielen: Boss-Belohnungen** (03.12., 21:27): Bosse geben beim Besiegen besondere Belohnungen.
   - Vorschlag Claude: je Boss eine einzigartige Trophäe (steht in der Basis), seltener Boss-Skin für den Flitzer, ein seltener Rohstoff oder ein dauerhafter kleiner Bonus für diesen Planeten.
10. **Flitzer kämpft mit** (03.12., 21:27): Der selbst gesteuerte Flitzer kann helfen, den Boss zu besiegen.
   - Vorschlag Claude: Wasserwerfer auf dem Flitzer. Fährst du nah an den Boss, spritzt er automatisch mit und macht Schaden. Je besser ausgebaut, desto mehr Schaden.

## Umgesetzt in 0.9 (04.12.)

11. **Erzkanone statt Schwebebahn** (04.12., 06:43): Schwebebahn sieht schlecht aus und fliegt raus. Jeder Bohrturm/Erzbagger hat eine Abschussrampe und schießt im Takt (wie bisher `TrainCycle`/`TrainLoad`, auch offline) eine leuchtende Erzkapsel im hohen Bogen zur Basis. Am Basisrand steht ein großer Fangtrichter, eine kurze Leitung führt ins Rohstofflager. Modelle (Rampe, Kapsel, Fangtrichter) **in Blender** bauen, mit Animation (Rampe lädt und kippt, Trichter-Klappen).
12. **Feste Bohrplätze im gleichen Abstand zur Basis** (04.12., 06:43): Bohrtürme und Erzbagger nur noch auf festen Bohrplätzen – alle auf einem Ring im gleichen Abstand zur Basis, gleichmäßig verteilt (z. B. 6, weitere mit höheren Basisstufen). Bestehende Bohrtürme an anderen Stellen ziehen beim Laden auf den nächsten freien Bohrplatz um (Stufe und Inhalt bleiben).
13. **Außenlager** (04.12., 06:43): schalten keine Bohrplätze mehr frei; bleiben als Abladestelle für die Putzfahrzeuge weit draußen; ihr Zug fällt weg, sie schießen ihre Ladung ebenfalls per Erzkanone zur Basis. (Fabian hat „so einbauen“ gesagt – Variante „bleiben mit Erzkanone“.)

## Umgesetzt in 0.10 (04.12.)
14. **Fangtrichter stand auf der Landebahn** (04.12., 08:34, Screenshot Mond): `CatcherPlan` hält jetzt Abstand zur U-Landebahn und zur An-/Abflugschneise (40 m × 2·4 m, `PadClear`). Geprüft im Editor: Mond 57 m, Mars 25 m frei. **Erledigt, im Editor.**
15. **Schnee als weiße Quadrate im Build** (gleicher Screenshot): Schnee nutzt jetzt den Partikel-Shader mit runder Textur (wie Meteore) statt Unlit + Textur. **Erledigt, im Editor rund; im Build noch zu prüfen.**
16. **Falsche Aussage „bleibt für immer sauber“** (04.12., 09:24): Parzellen verdrecken wieder. Texte ändern – Auftrag „Erste Schritte“ (`gamedata.json` quests) und Tutorial-Schritt 3 (`Game.Tutorial.cs`), plus en.json. Neu z. B.: „Reinige die Parzelle vollständig – dann kannst du ihre Nachbarn putzen“ / „Saubere Parzellen verdrecken mit der Zeit wieder – Fahrzeuge halten sie sauber.“
17. **Medaillen geben am Anfang viel zu viel Geld** (04.12., 09:24): Medaillen-Schritte (`MStepReward` = 250 × Schwierigkeit × k → Mond 500–5.000 Cr) und Erfolge (`AchCredits` Bronze 4.000 Cr) passen nicht zu Upgrade-Preisen von 40–60 Cr. Plan: beide an den Fortschritt koppeln (Basisstufe/Einkommen), am Anfang etwa ein Viertel; Gesamtsumme später ungefähr gleich.
18. **Putzflitzer erst später freischalten** (04.12., 09:24): Am Anfang nur von Hand putzen. „Fahren“-Knopf erst nach Freischaltung; Freischaltung als Kauf, sobald eine Bedingung erfüllt ist (Vorschlag: Basisstufe 3), mit Hinweis/Toast + Tipp „Dein Putzflitzer kann jetzt freigeschaltet werden“. Tutorial-Schritt „Steig in deinen Putzflitzer“ fällt raus. Bestehende Spielstände, die schon gefahren sind, behalten den Flitzer (neues Feld mit Default + normalize).
19. **Handgerät und Putzflitzer getrennt aufwerten** (04.12., 09:24): Bisher nutzt die Flitzer-Saugkraft die Handgerät-Saugkraft (`power`), Turbo/Talente/Klasse (`PowerF`) und die Werkstatt-Stufe „hand“ mit (`Game.cs` Stroke). Künftig zählt beim Fahren nur noch „Flitzer-Saugkraft“ (`cpower`) + eigene Grundstärke; Handgerät-Upgrades wirken nur auf die Hand. Werte so wählen, dass der Flitzer beim Freischalten spürbar stärker ist als die Hand.

## Für das nächste Update gesammelt
20. **Menüführung einfacher: weniger Klicks, weniger Scrollen; Shop in Kategorien** (04.12., 10:30).
    - Shop: eigener Knopf statt Einstellungen → Tab „Shop“ (z. B. Tipp auf die Credits oben links öffnet ihn). Tabs statt Liste nach Preisstufe: **Pakete** (Gründerpaket, Startpaket, Credits klein/groß), **Komfort** (Offline 24 h, Zeitsprung, Fracht ×2, XL-Lizenz, Hard Mode), **Skins** (Flitzerfarbe, Flotten-Skins, alle Skins), **Unterstützen** (Kaffee, Unterstützer). „Käufe wiederherstellen“ unten in jedem Tab.
    - Alle großen Fenster durchgehen (Upgrades, Basis, Fahrzeuge, Produktion, Ziele, Einstellungen): Wichtigstes nach oben, kaufbare Zeilen zuerst, Erklärtexte kürzen/zuklappbar, ausgereizte Zeilen zusammenfassen; wo sinnvoll direkt aus der Hinweiszeile springen (ein Tipp statt Menü → Tab → Scrollen). Vorher Klickwege messen (Ziel: alles Wichtige in ≤ 2 Tipps, ohne Scrollen auf dem iPhone-Bildschirm).
21. **Skins: gleicher Preis, professioneller Shop mit Bild-Vorschau und 30-Minuten-Testfahrt** (04.12., 11:15).
    - Geprüft: Gold kostet 0,99 € (Stufe 1), Chrom/Neon/Lava/Polarlicht 1,99 € (Stufe 2), „Alle Skins“ 3,99 €. → Alle normalen Flotten-Skins einheitlich **1,99 €** (Gold von Stufe 1 auf 2, auch in App Store Connect umstellen). „Alle Skins“ bleibt das günstige Paket. Nur **Special-Skins** dürfen mehr kosten (künftige animierte/besondere Skins, z. B. 2,99 €); verdiente Skins (Gründer, Trophäenjäger, Weihnachten) bleiben nicht kaufbar.
    - Skin-Tab als Karten-Raster: je Skin ein gerendertes Bild (Putzflitzer + Buggy im Skin, in Unity vorab gerendert → `Resources/LC/SkinBilder/`), Name, Preis, Knopf „Testfahrt“ bzw. „Kaufen“/„Anlegen“. Gekennzeichnet: „Special“-Plakette für die teureren.
    - **Testfahrt 30 Minuten** statt 15 s Vorschau: Skin wird für 30 min Echtzeit angelegt (einmal je Skin, Zeit im Spielstand: neues Feld mit Default), oben kleiner Zähler „Testfahrt Neon · 24 min · Kaufen“. Danach zurück zum vorherigen Skin + Hinweis „Gefällt er dir? Jetzt kaufen“.
22. **Fahrzeugnamen + Eintauschen in der Flotte** (04.12., 11:22).
    - Jedes Fahrzeug bekommt beim Kauf einen zufälligen Namen (Vorname-/Spitznamen-Liste, z. B. „Kalle“, „Staubi“, „Nova“), **keine doppelten** – über alle Planeten eindeutig; ist die Liste erschöpft, mit Zusatz („Nova II“). Alte Spielstände: fehlende Namen beim Laden vergeben (`VehSave.name`, Default leer → normalize).
    - Im Flotten-Tab: Name antippen → umbenennen (Tastatur, max. ~14 Zeichen, doppelte Namen abgelehnt mit Hinweis). Name erscheint in Flottenliste, Toasts („Kalle fährt zur Werkstatt“) und über dem Fahrzeug, wenn man es antippt.
    - **Eintauschen**: In der Flottenzeile Knopf „Tauschen“ → Auswahl der größeren freigeschalteten Typen; das alte Fahrzeug wird mit Restwert angerechnet (wie `ReplaceVeh`: 15 % + Anteil je nach Verschleiß), das neue übernimmt Name und Platz. Bisher gibt es nur „gleichen Typ neu kaufen“, wenn er verschlissen ist.
23. **Unity-Diagnose aus** (04.12., 15:44, erledigt im Projekt): `InsightsSettings.m_EngineDiagnosticsEnabled` und `submitAnalytics` auf 0 (Befehl `nodiag`), damit „Keine Daten erfasst“ im App-Datenschutz stimmt. Gilt ab dem nächsten Build – **für die App-Store-Prüfung diesen neuen Build an Version 1.0 hängen, nicht 0.10.**
24. **Englische Store-Seite** (04.12., 19:28, Fabian: gut): Beschreibung, Untertitel, Stichwörter, Werbetext auf Englisch in App Store Connect (Lokalisierung en-US), Screenshots dieselben.
25. **App-Vorschauvideo** 15–30 s (iPhone + iPad): Putzen → Erzkanone → Boss → Planet, aus dem Editor (`gvsize`, Aufnahme), hochladen über `AscUpload`.
26. **iPad-Oberfläche**: größere Knöpfe/Schrift auf dem iPad (CanvasScaler/Anker je Seitenverhältnis), Screenshots danach neu.
27. **Neuer Spielbeginn – freiwillig** (Fabian: „mit dem Hinweis, dass man es auch ablehnen kann, sonst geht es mit dem normalen Spielstand weiter“): Bestehende Spieler sehen einmal ein Fenster „Der Spielanfang ist neu (Putzen von Hand, Flitzer ab Stufe 3) – neu starten oder weiterspielen?“. „Weiterspielen“ ist Standard und ändert nichts; „Neu starten“ legt vorher eine Sicherung an. Einmal-Flag im Spielstand (Default false, normalize).
28. **Mitteilungen** (lokal, keine Daten): Lager voll, Boss greift an, Offline-Zeit fast voll, Event. Erst nach Rückfrage im Spiel erlauben lassen; in Einstellungen abschaltbar.
29. **Haptik**: kurzes Vibrieren beim Putzen (gedrosselt), Kisten/Kristalle, Boss-Treffer, Kauf. In Einstellungen abschaltbar.
30. **Game-Center-Bestenlisten**: besiegte Bosse, schnellste Planeten-Reinigung, Credits gesamt.
31. **Weitere Saison-Events** mit dem Weihnachts-Rahmen: Silvester-Feuerwerk (31.12./1.1.), Ostern (versteckte Eier).
32. **Absturzberichte** nach jedem Update in TestFlight/Xcode Organizer prüfen (Unity-Diagnose ist aus).
33. **Auf dem Gerät prüfen**: Trophäen-Statue, Schlittenflug, Flitzer-Kanone, Erzkanonen aus der Nähe.

## Von früher noch offen

- Fahrzeuge (Flotte, Flitzer, Drohnen) in Blender neu bauen: schöneres Aussehen, Federung, echte Ketten.
- Im Spiel prüfen, ob das Endlager das Rohstofflager wirklich füllt (Anzeige im Bohrturm-Fenster).
- Fabian fragen: Soll Hendrik (Gruppe „Freunde“) 0.6 und 0.7 bekommen?

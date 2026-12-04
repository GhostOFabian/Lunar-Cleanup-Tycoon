# Entscheidungen

Je eine Zeile: Entscheidung – Grund. Neue Einträge unten anfügen.

## Plattform
- Erst Browser-Prototyp (eine HTML-Datei, three.js r128), Unity später – der Spieler wollte das Spiel schnell sehen, bevor viel Aufwand reingeht.
- Prototyp ist Referenz für die Unity-Umsetzung – Verhalten und Zahlen sind dort getestet.

## Welt
- Planeten als Goldberg-Polyeder (12 Fünfecke + Sechsecke), ~140 m² pro Parzelle – gleichmäßige Kugelteilung, Zellzahl wächst mit der Frequenz.
- 10 Planeten Mond → Pluto mit steigendem Ertragsfaktor (1 bis 700) statt steigender Materialmengen – sonst wären Lager sofort voll.
- Basis = Ringe 0–2, Gebäude auf einem festen Plan mit ≥ 2 m Abstand – keine Überlappungen.

## Reinigung
- Keine Freischaltung und keine Kosten für Parzellen; reinigbar ist nur, was an Sauberes grenzt – Wunsch des Spielers, ermöglicht volle Automatik.
- Abschluss bei < 3 % Restschmutz – sonst hängen Parzellen bei 97 %.
- Meteoritenstaub selten, aber 8–11 Einschläge mit 50–90 % Bedeckung – „seltener, aber dann richtig“. (ersetzt in v4.7)
- Ein Wisch reinigt nur die Parzelle, auf der er begonnen hat – Wunsch: nie zwei gleichzeitig.
- Handgerät ohne Leistungsdeckel – ausdrücklicher Wunsch; stattdessen Fahrzeuge ×2,6 und weit ausbaubare Fahrzeug-Upgrades.

## Fahrzeuge und Logistik
- Raster-A* nur im Basisbereich (Radius 31 m), draußen gerade Linien – billig genug für Offline-Simulation; draußen gibt es nur Außenlager als Hindernis.
- Alle Förderbänder (auch Hochbänder) sind Hindernisse für Fahrzeuge – Trucks sind höher als die Brücken.
- Bänder nach dem Pull-Prinzip (nehmen nur, was am Ziel Platz hat) – verhindert gegenseitige Blockaden.
- Überlauf ab 90 % Lagerfüllung zur Verkaufsrakete – es fließt immer etwas, kein Totalstau.
- Verkauf per Rakete, die erst bei vollem Frachtraum startet – Wunsch des Spielers; ersetzt den alten „Autoverkauf“ (Cr/s).
- Drohnen nur für Fahrzeuge > 30 m vom Hangar mit ≥ 40 % Tank – nahe Fahrzeuge fahren selbst schneller.

## Progression
- Technik global (`maxStage`), Basisstufe pro Planet – alte Maschinen sofort baubar, Plätze müssen aber pro Planet ausgebaut werden.
- Anlagen-Upgrades (Stationen, Bänder, Maschinen, Lager, Solar, Verkauf) pro Planet, Rest global – jeder Planet hat wieder etwas aufzubauen.
- Leistungsanforderung (Doppelbürsten-Stufe) pro Planet, sonst 30 % – „man muss alte Maschinen upgraden, um auf neuen Planeten zurechtzukommen“.
- Nächster Planet ab 80 % des vorherigen statt Forschung – Wunsch des Spielers.
- Prestige ab Mars, Formel `√(Verdienst/200 k) + 3 × komplette Planeten` – eventuell zu großzügig, beobachten.

## Speichern
- Spielstand speichert nur noch die 32×32-Raster der aktiven Parzellen, Masken werden daraus neu erzeugt – ca. 95 % kleiner, kein Überlaufen des Browser-Speichers.
- Zusätzlich Cloud-Spielstand über die Claude-Artefakt-Datenbank (`data/users/<id>/save`, privat pro Spieler, in Stücken ≤ 180 000 Zeichen, zwei Slots im Wechsel) – getrennte Speicher je Ansicht waren die wahrscheinlichste Ursache der Resets.
- Ein lokaler Stand ohne Spielstand wird nie über einen vorhandenen Cloud-Stand gelegt; ein neuerer Cloud-Stand wird beim Start übernommen.
- Rolling Backup (`…-bak`, alle 5 min), unlesbare Stände werden als `…-broken-<Zeit>` aufgehoben, Export/Import-Code (gzip + Base64, Präfix `LCT1:`).

## Steuerung
- Ein Wisch, der die gesperrte Parzelle (Rand + 0,6 × Saugradius) oder den Planeten verlässt, wird ohne Absetzen zur Kamerabewegung – sonst „klebt“ der Finger. (ersetzt in v4.2)
- Wischen in den äußeren 14 % (max. 70 px) des Bildschirms scrollt den Planeten mit bis 260 px/s.

## v3.7
- Spezialfahrzeuge an Planeten gebunden (kaufbar ab Erreichen des Planeten) und auf Heimatplaneten ×2,2 + sturmfest – macht jeden neuen Planeten zu einem Grund für neue Fahrzeuge.
- Lastdrohnen nur für M/L-Fahrzeuge und Ziele > 45 m – kurze Wege fährt man schneller selbst.
- Batterien als Upgrade (Akkupark) statt Gebäude – auf der Basis ist nur noch Platz für drei große und ein kleines Gebäude.
- Geothermie ist auf dem Mond nicht baubar (keine Erdwärme), auf Io am stärksten.

## v3.8
- Ladestationen = Andockplätze der Entladestationen und Außenlager (Laden 1/16 der Kapazität pro Sekunde × Entladetempo) – auf der Basis ist kein Platz für ein weiteres Gebäude, und so ist jede Rückfahrt auch eine Ladefahrt.
- Akku-Fahrzeuge ziehen unterwegs keinen Netzstrom, beim Laden 2,5× ihren Verbrauch – Vorteil auf sonnenarmen Planeten. Leerer Akku: 30 % Tempo und Leistung, nie festgefahren.
- Teamarbeit: Parzelle wird nach Winkel in Sektoren je Fahrzeug geteilt, +10 % Reinigung je weiterem Fahrzeug (max. 4); bei > 35 % Restschmutz zieht eine belegte Parzelle Helfer an, sonst wird sie gemieden.
- Sammelbehälter 60 E × 1,5^Stufe; ohne Ziel-Auswahl entlädt der Knopf in den Trichter mit dem meisten Platz, sonst ins Rohstofflager. Neues Tutorial-Ziel 2, alte Spielstände werden per `qv` verschoben.

## v3.9
- Frachtauftrag pro Rakete (eine Rohware des Planeten, +60 % auf sie, nie zweimal hintereinander dieselbe) und Mischfracht (+8 % je weitere Sorte, max. +40 %) – so lohnt ein stetiger Rohstoffstrom zur Rakete dauerhaft, nicht nur als Überlauf.
- Das Rohstoffband bedient den Auftrag automatisch, hält aber 8 % der Lagerkapazität für Presse bzw. Raffinerie zurück, damit die Veredelung nicht leerläuft.
- Toast nur beim manuellen Start, sonst nur die schwebende Zahl – automatische Raketen starten zu oft.

## v4.0
- Tag/Nacht als Uhr pro Planet in `simStep` – offline gleich wie live; Solar-Spitze ×2,6, damit das Tagesmittel ungefähr gleich bleibt und Nächte über Speicher und Grundlast (RTG, Geothermie, Kern) gelöst werden.
- Nachts bleibt die Szene mit 34 % Himmelslicht lesbar – ganz dunkel wäre auf dem Handy nicht spielbar.
- Lichtkegel als additive, transparente Kegel und Bodenflecken statt echter Spotlights – viele Fahrzeuge mit echten Lichtern wären auf Handys zu teuer.
- Erfolge von Hand abholen (Belohnung 250 × 5^Stufe) und über den Neustart behalten – sichtbare Belohnung, kein Verlust beim Prestige.

## v4.1
- Sammelwagen als eigenes Objekt (`sp.cart`) statt Fahrzeugtyp – er reinigt nicht, braucht keinen Platz und keinen Strom und darf von Anfang an da sein.
- Der Spieler leert den Behälter selbst per Tipp in den wartenden Wagen (Wunsch: „bei dem ich meinen Behälter leeren kann“); der Wagen fährt nur los, wenn der Behälter fast voll ist oder gerufen wird.
- Neues Hauptziel 7 „Sammelwagen kaufen“; alte Stände werden per `qv` 3 verschoben.

## v4.2
- Wisch außerhalb der Parzelle pausiert statt die Kamera zu bewegen (Spieler fand das Verschieben störend); nur wenn ein Wisch in den ersten 0,3 s ohne Ertrag die Parzelle verlässt, wird er zur Kamerabewegung – so klebt der Finger trotzdem nicht. Ersetzt die Regel aus v3.6.1.
- Randscrollen nur, wenn der Finger 0,45 s am Rand über der eigenen Parzelle bleibt, 200 px/s.
- Arbeitslicht als ein dauerhaftes Punktlicht (Intensität 0 bei Tag) + Lichtfleck-Textur – keine Shader-Neukompilierung beim Ein-/Ausschalten.

## v4.3
- Laternen stehen im Sperr-Ring direkt um jedes Gebäude – dort fährt nie ein Fahrzeug, die Wegfindung bleibt unverändert.
- Nur 6 echte Punktlichter, die den Laternen nahe der Kamera folgen; alle übrigen leuchten nur optisch – konstante Lichterzahl, keine Shader-Neukompilierung, auf Handys bezahlbar.

## v4.4
- Fertige Planeten bekommen Tiefenabbau statt nur Meteoritenstaub – die Bohrtürme erzeugen einen Dauerstrom, der den weiteren Ausbau von Bändern, Lager, Maschinen, Energie und Verkauf auf diesem Planeten sinnvoll macht.
- Bohrturm-Zahl an die Basisstufe gekoppelt (2 + 2 × Stufe), damit sich auch die Stufen auf alten Planeten noch lohnen.
- Feste Vorkommen pro Parzelle (mager/gut/reich) – eine kleine Standortentscheidung, ohne Zufall beim Neuladen.
- Laternen als Paar an der Front jedes Gebäudes – vorher wirkte die Verteilung zufällig.
- Bohrtürme liefern über unterirdische Leitungen (keine Röhren) – zwölf sichtbare Röhren über der Basis waren zu unruhig.

## v4.5
- Bohrtürme mit eigenem Lager, das die vorhandene Flotte abholt (statt unsichtbarer Leitung) – Wunsch des Spielers; man sieht so, dass gebohrt wird, und die Fahrzeuge haben auf fertigen Planeten wieder Arbeit.
- Abholen hat Vorrang, sobald ein Lager 70 % voll ist; sonst nur, wenn es nichts zu reinigen gibt – Meteoritenstaub bleibt so weiter Aufgabe der Flotte.

## v4.6
- Orange Blinkpunkte als ein gemeinsames Sprite-Material (alle blinken gleichzeitig) – billig und auch auf der Planetenkarte sichtbar.

## v4.7
- Meteoritenschauer als Feld aus Nachbarparzellen statt einer Parzelle; auf fertigen Planeten größer, häufiger und ergiebiger – Wunsch des Spielers, gibt der Flotte dort neben den Bohrtürmen dauerhaft Arbeit. Ersetzt „selten, 8–11 Einschläge“.

## v4.8
- Endloser Ausbau pro Planet über Ausbaustufen, die Credits und Tiefenförderung auf genau diesem Planeten verlangen – jeder Planet bleibt so dauerhaft ausbaufähig, auch wenn Reinigung immer schneller wird.
- Ausbaustufen heben die Maximalstufe der lokalen Anlagen-Upgrades an statt neue Gebäude zu bringen – auf der Basis ist kein Platz mehr, und die vorhandenen Systeme skalieren weiter.
- Reisen als Kamerafahrt (Pose-Blend + seitliches Gleiten) statt Schwarzblende; der Welt-Neuaufbau passiert in dem Moment, in dem kein Planet im Bild ist.
- Ruckler beim Reisen: Neuaufbau, Textur-Upload und Shader-Kompilierung passieren gebündelt im Sternen-Moment, die Animationszeit läuft dabei nicht weiter; Speichern und Hintergrund-Simulation werden verschoben.

## v4.9
- Idle-Test-Knöpfe entfernt – sie haben Zeit doppelt simuliert und den Stand verzerrt („macht das Spiel kaputt“).
- Offline-Nachrechnung asynchron in Scheiben statt in einem Block; die Simulation bleibt dieselbe (1-s-Schritte von `simStep`), nur die Verteilung auf Bilder ändert sich.
- Live-Bilder mit mehr als 0,25 s Abstand holen die verlorene Zeit sofort nach (bis 5 s); darüber greift die Offline-Nachrechnung.

## v5.0
- Rohwaren nur dann zur Rakete, wenn keine Maschine sie hier veredelt – Wunsch des Spielers, maximiert den Verkaufswert; ersetzt die 8-%-Reserve und den rohwarenbasierten Frachtauftrag aus v3.9.
- Sicherheitsventil bei 97 % Rohstofflager bleibt, damit Fahrzeuge und Bänder nie ganz stehen; die Ampel zeigt den Engpass dann an.
- Der „Band an/aus“-Schalter für Rohwaren entfällt (er hätte nach der neuen Regel nichts mehr bewirkt); Produkte behalten ihn.

## v5.1
- Planetenziele aus einer gemeinsamen Vorlage, mit Planetenbezug (Spezialfahrzeug, Energiequelle, Planetenfaktor bei Zielen und Belohnungen) – jeder Planet hat so eigene, abschließbare Ziele, ohne 230 Ziele von Hand zu pflegen.
- Die letzten Planetenziele hängen an den endlosen Ausbaustufen (bis 20), damit auch fertige Planeten Ziele behalten.

## v5.2
- Fertige Planeten liefern sonst fast nur Startschmutz (Staub) – darum gemischter Meteoritenstaub, Nebenprodukte der Bohrtürme und Materialausgleich bei der Bohrturm-Platzierung; so laufen Presse, Schmelze und Raffinerie dauerhaft.
- Stationswahl mit Lastausgleich (Pufferfüllung × 40 m + 14 m je überzähligem Fahrzeug) statt reiner Nähe – damit alle Entladestationen und ihre Bänder arbeiten.
- Das Band Rohstofflager → Verkauf bleibt bewusst meist leer, wenn alles veredelt wird (Regel aus v5.0).

## v5.3
- Wege, deren gerade Linie die Basiszone schneidet, laufen auf einem Kreis knapp außerhalb (Radius 33–37 m) um die Basis – vorher fuhren Fahrzeuge zwischen zwei Außenpunkten quer durch die Gebäude.
- Schmutz unter Gebäudeflächen (fp + 0,6 m) zählt als sauber, damit kein Fahrzeug hineinfahren muss, um eine Randparzelle fertig zu machen.
- Drohnen geben an Entladestationen ab (Wunsch des Spielers) – deren Bänder bekommen so auch Arbeit; Flughöhe 12 m über allen Gebäuden.

## v5.4
- Presse bekommt ein eigenes Upgrade, weil sie mit 10 E pro Charge der Engpass der Kette ist.
- Gebäudestufen erst nach ausgereizten Upgrades („vollständig abgegrast“), mit sichtbarer Größe und Ringen; Obergrenze steigt mit der Ausbaustufe, damit es endlos weitergeht.
- Erzbagger als Endstufe der Bohrtürme (Wunsch des Spielers), räumt zusätzlich Meteoritenstaub – passt zu „holt alles raus, was da rumliegt“.
- Farben pro Planet über die Materialbibliothek, nicht pro Modell – ein Ort für alle Gebäude und Fahrzeuge.

## v5.5
- Presse-Volumen als Chargen pro Hub (ganzzahlig, damit Bricks Stückware bleiben) statt kontinuierlicher Menge; Puffer wachsen mit, sonst passt eine große Charge nicht hinein.

## v5.6
- Animation von der Simulation entkoppelt: die Presse hebt sich in festem Takt und zeigt die Menge pro Hub – schnell ist sie trotzdem, sie wirkt nur nicht hektisch.
- Pro Wirkung genau ein Upgrade: Tempo = Hydraulik-Tuning, Menge = Größere Presskammer; die doppelte Hochdruckpresse entfällt mit voller Erstattung.

## v5.7
- Gebäude wachsen seitlich nur, solange nichts berührt wird – sonst würden Bänder und Tore in die Gebäude ragen; die Stufe zeigt ein Dachmast statt Ringe am Boden.
- Pipeline endet im Silo des Rohstofflagers (senkrechter Einlauf) statt daneben; Kugeln im Rohr zeigen das Pumpen. Die Pump-Logik selbst war korrekt, man hat sie nur nicht gesehen.

## v5.8
- Pipeline bekommt ein eigenes Upgrade statt am Bandtempo zu hängen – eine Wirkung, ein Upgrade; alte Stände erhalten Pumpenstufe = ⌈Bandstufe / 2⌉, damit nichts langsamer wird.
- Die Vollausbau-Tests laufen bei Tag, damit Nachtstrom-Engpässe sie nicht zufällig scheitern lassen.

## v5.9
- Fahrzeuge meiden volle Entladeziele zeitweise, statt angedockt zu warten – sie sollen nur dort stehen, wo sie wirklich abladen können (Wunsch des Spielers).

## v6.0
- Langzeitmotivation über drei kleine, verbundene Systeme statt neuer Inhalte (Ausrichtung, Betriebsbonus, Werksaufträge) – Ursache war fehlende Entscheidung, nicht fehlender Inhalt (Analyse in `docs/LANGZEIT.md`).
- Kein Abbau bestehender Vorteile: globale Technik bleibt global, der Betriebsbonus kann nur steigen oder auf den Grundwert fallen, Werksaufträge zählen normale Raketenverkäufe.
- Planetenmärkte und ausbaubarer Sturmschild bewusst zurückgestellt (verschieben das Preisgefüge bzw. entwerten erworbenen Fortschritt).

## v6.1
- Außenlager-Plätze werden aus der Basisgeometrie berechnet, nicht gespeichert – so sind sie auf allen Ständen gleich und alte Außenlager außerhalb bleiben erhalten (keine Zwangsverschiebung).
- 80 %-Mechanik als Bonus (Druckbetrieb, Volllast), nicht als Strafe – ein volles Lager arbeitet schneller ab, statt zu blockieren.
- Totalschaden nur live und nur nach Warnung; offline wird nie ein Fahrzeug zerstört, damit Idle-Fortschritt sicher bleibt. Offline laufen Verschleiß und Reparatur trotzdem in `simStep`.
- Störungen beheben sich automatisch (Techniker), damit Offline-Produktion nicht dauerhaft steht; sofortige Behebung ist ein bezahlter Komfort.
- Wegfindung fällt nie mehr auf eine gerade Linie zurück; ohne Pfad wird um die Basis herum gefahren.

## v6.2
- Technik und Fahrzeug-Upgrades gelten pro Planet (Wunsch des Spielers, per Rückfrage bestätigt). Alte Planeten behalten ihren Stand, nur neue fangen bei 0 an – so geht kein Fortschritt verloren.
- Planetenlinien über Rezepttabellen in den bestehenden drei Maschinen statt neuer Gebäude: kein Layout-Umbau, alle Layout-Tests bleiben gültig, Bänder und Offline-Simulation funktionieren unverändert.
- Unterschiedliche Gebäudeanordnung pro Planet zurückgestellt: Positionen, Bänder, Laternen, Andockpunkte und Wegfindung hängen am gemeinsamen Layout; ein zweites Layout wäre ein eigener großer Schritt.
- Fahrzeuge dürfen auch offline zerstört werden (Wunsch des Spielers); die Rückkehr-Übersicht meldet es.
- Doppelbürsten-Pflicht pro Planet auf Stufe 2 begrenzt, weil die Stufen jetzt lokal gekauft werden.

## v6.3
- Layouts werden erzeugt statt von Hand gebaut: 17 Handlayouts mit Bändern wären fehleranfällig, der Generator nimmt nur Layouts an, die alle Layout-Regeln erfüllen. Der Mond bleibt beim bekannten Original.
- Layout hängt nur am Planetennamen und steht nicht im Spielstand – alte Stände bekommen auf ihren Planeten (außer dem Mond) das neue Layout; Pakete auf Bändern und Fahrzeuge laufen ohne Umbau weiter.

## Unity – erster Schritt
- Auf Wunsch des Spielers zuerst ein einzelnes MonoBehaviour-Skript statt der vollen Ordner-Architektur; Logik steckt trotzdem in einer reinen `Simulation`-Klasse mit `Tick(dt)` (live und offline), damit sie später in die Systeme aus CLAUDE.md zerlegt werden kann.
- Noch keine `.asmdef`: im Standard-Assembly findet Unity Input System, TextMeshPro und uGUI ohne Verweise – weniger Fehlerquellen beim ersten Einrichten.

## Unity 0.1
- Spieldaten werden aus dem Prototyp exportiert (`tools/export_unity_data.py` → `gamedata.json`), statt sie von Hand abzuschreiben – so bleiben Zahlen, Texte, Layouts und Parzellen 1:1 gleich.
- Modelle prozedural im Code (keine gekauften Assets), Oberfläche zur Laufzeit gebaut mit 390×844 als Referenz (CSS-Pixel des Browsers 1:1), damit Abstände und Schriftgrößen wie im Browser sind.
- Erst die Kernschleife bis zur Planetenreise portiert; spätere Systeme folgen, Ziele dahinter bleiben bis dahin ausgeblendet.
- Test-Tasten nur im Editor (`#if UNITY_EDITOR`), keine sichtbaren Test-Knöpfe im Spiel.
- Unity-Spielstand getrennt vom Browser-Spielstand (eigener Schlüssel), damit nichts verloren geht.
- Unity: Punkte auf der Planetenrückseite behalten in der Basis-Ebene ihre Richtung (statt fester Ecke 1e4/1e4) – sonst kreisen Fahrzeuge um die Basis. Im Browser-Prototyp ist das noch die alte Rechnung.
- Test-Tasten im Editor wirken nur im Testmodus mit eigenem Spielstand (`…-v1-test`), damit der echte Spielstand nie verändert wird.
- `rigRich` im Prototyp: Ergebnis jetzt vorzeichenlos (0,6–1,6), vorher konnten durch `^` negative Werte entstehen.
- 30.10.2026: Planetengröße wächst jetzt mit jedem Planeten (freq 5,7,9 … 24, also 252 bis 5.762 Parzellen). Die Reihenfolge bleibt (Entfernung/Schwierigkeit). Bereits begonnene Planeten behalten ihre alte Größe (`sp.freq`, alte Werte in `OLD_FREQ`), damit kein Spielstand kaputtgeht.
- 30.10.2026: Flüssige Flächen (Wasser, Lava, Säure, Methan) auf 11 Planeten, nur ab Ring 5 und nie auf dem Außenlager-Ring; jede Zelle wird nur geflutet, wenn alles Land erreichbar bleibt. Bodenfahrzeuge planen einen Umweg über Nachbarzellen; reinigen können sie nur Schwebefahrzeuge (neu: Schwebereiniger, Basisstufe 3; Magnetgleiter) oder die Hand.
- 30.10.2026: Neue Inhalte, die Fabian ausdrücklich für die Handy-Version wünscht (Leuchtkristalle, Weltraum-Himmel, Shop-Vorschau, Konto-Speicher), entstehen ab jetzt zuerst in Unity; der Browser-Prototyp bleibt Referenz für die bestehenden Regeln.
- 30.10.2026: Bänder, die sich in den erzeugten Layouts auf gleicher Höhe kreuzen, werden in Unity als Brücke (+1 m mit 3-m-Rampen) gezeichnet; laufen zwei Bänder kurz vor demselben Gebäude zusammen, mündet das spätere als Weiche auf das andere. Reine Optik, die Logik bleibt gleich.
- 30.10.2026: Shop und Konto-Speicher sind Platzhalter auf Fabians Wunsch (Ausnahme von „keine Platzhalter-Knöpfe“): sie erklären, dass noch nichts berechnet wird.
- 30.10.2026: Bandwege in Unity werden neu geroutet (rechtwinklig aus Flächenmitten), die Spiellogik behält die Bandlängen aus dem Browser-Layout – Transportzeiten und Spielstände bleiben gleich. Gebäude werden im Bild achsparallel gedreht (Logik-Ausrichtung der Andockplätze bleibt).
- 31.10.2026: Nur noch eine Entladeanlage je Planet (Fabians Wunsch). Intern bleiben u1/u2/u3 als gekaufte Ausbaustufen bestehen, damit alte Spielstände gültig bleiben; im Bild ein Gebäude (Modell der höchsten Stufe) mit allen Andockplätzen in einer Reihe. Der Browser-Prototyp hat noch drei Stationen und muss nachgezogen werden.
- 31.10.2026: Bandbrücken dürfen nicht in den letzten 4,8 m vor einem Gebäude liegen; kreuzen sich zwei Bänder dort, wird das andere angehoben, und der Router meidet Kreuzungen in Port-Nähe.
- 31.10.2026: Die Unity-Fassung liegt als WebGL-Build unter `play-unity/` im Repo (GitHub Pages). Online liegt der Release-Build (gzip, ~17 MB, ohne Testmodus); zum Aktualisieren Menü „Browser-Version für GitHub bauen“ und `Builds/WebGL-GitHub/Build/*` nach `play-unity/Build/` kopieren.
- 31.10.2026 (Fabians Wunsch): Ein Handwisch reinigt bis zu zwei Parzellen gleichzeitig (die erste und eine, auf die der Pinsel hinüberstreicht). Der Browser-Prototyp bleibt vorerst bei einer Parzelle pro Wisch.
- 31.10.2026: Kamera beim Wischen: am Bildschirmrand dreht sich der Planet mit, Pfeiltasten/WASD verschieben, rechte Maustaste dreht ohne den Wisch zu beenden. Scheinwerfer, Lichtkegel und Laternen-Lichtflecken sind tagsüber aus; durchsichtige Teile werfen keine Schatten.
- 31.10.2026 (Fabians Wunsch): Die Webseite bietet nur noch die Unity-Version an; der Browser-Prototyp bleibt als Referenz im Repo (prototype/), ist aber nirgends mehr verlinkt.
- 31.10.2026 (Fabians Wunsch): Planeten viel größer, bis 17.642 Parzellen (freq 5, 8, 10, 12, 14 … 34, 37, 40, 42). Begonnene Planeten behalten ihre Größe (PREV_FREQ im Prototyp, zusätzliche Größen pid@freq im Export). Unity: Texturauflösung je Parzelle sinkt auf großen Planeten (64/48/32/24 px), weniger Bodenteile je Parzelle.
- 31.10.2026: Die Unity-Version wird die neue Hauptversion; der Browser-Prototyp wird nicht mehr weiterentwickelt (bleibt nur als Nachschlagewerk im Repo).
- 31.10.2026: Spielstand-Code (Export/Import) nur als Übergang, bis die Handy-Version mit Cloud-Speicher kommt – niedrige Priorität.
- 31.10.2026: Claude darf die wichtigsten Tests selbst durchführen und abschließen (Testmodus, eigener Spielstand).
- 31.10.: Ampeln sitzen auf der höchsten breiten Dachfläche (≥ 0,8 m), rücken bei Schornstein/Antenne/Rakete in 35-cm-Ringen nach außen – nie freischwebend über dem Gebäude.
- 01.11.2026: Fabians eigene Modelle ersetzen die Kenney-Modelle (Kenney archiviert). Reihenfolge beim Laden: eigenes Modell → Kenney (nur wenn zurückgeholt) → prozedurale Form.
- 01.11.2026: Förderbänder bleiben frei verlegt (Router), übernehmen aber Profil, Farben, Stützen und Anschlüsse aus Fabians Bandteilen; feste Raster-Bandstücke werden nicht verwendet.
- 01.11.2026 (Fabians Wunsch): Pipelines komplett unsichtbar im Boden, keine Trasse und keine Deckel.
- 01.11.2026: Versionsnummer einheitlich – iPhone-App und Browser-Build heißen beide 0.21.
- 01.11.2026 (Fabian): Meteoritenschauer etwa 3× seltener als im Browser-Prototyp (Unity weicht hier bewusst ab).
- 01.11.2026: Runde Gebäude haben keine geraden Wände – Anschlussrahmen stehen dort davor statt hinein; Gebäude drehen sich nur in 90°-Schritten (Unterteile wie Entladeanlage und Raketenplattform nie).
- 01.11.2026 (Fabian): Flotte je Planet max. 15 Fahrzeuge, mit teuren Flottenplätzen (25 Mio × 6^n) bis 20; Fahrzeug-Upgrades bewusst schwächer als im Prototyp.
- 01.11.2026 (Fabian): Bohrtürme/Erzbagger: 5 frei platzierbar + 3 je Außenlager, abreißbar mit 30 % Erstattung; fünfter Außenlagerplatz auf der Gegenseite der Basis.
- 01.11.2026: Bandwege werden je Basis-Zustand zwischengespeichert (Datei im persistentDataPath + Startdatei im Spiel); bei Router-Änderungen Cache-Version (`RouteCache.Ver`) erhöhen.
- 01.11.2026: Upgrades erscheinen nur im Upgrade-Menü und im jeweiligen Gebäudeblatt, nie zusätzlich als Reiter in anderen Menüs.
- 01.11.2026 (Fabian): Englisch als zweite Sprache. Der Code bleibt deutsch; übersetzt wird beim Anzeigen (`Core/Loc.cs`, `UI/LText.cs`) über das Wörterbuch `Resources/Data/en.json` (ganze Texte + Textbausteine, längster Treffer an Wortgrenzen, Zahlen 1.234,5 → 1,234.5). Neue Texte: Baustein ins Wörterbuch eintragen. Standard: Gerätesprache, umschaltbar in den Einstellungen (PlayerPrefs, nicht im Spielstand).
- 01.11.2026 (Fabian): Bandanschlüsse an einer Gebäudewand mindestens 2 m auseinander (vorher 1,45 m, Rahmen standen Kante an Kante).
- 01.11.2026 (Fabian): Planetenmenü mit Reitern „Reisen“, „Neue Planeten“, „Sternenstaub“; Planeten nach Regionen (innere Planeten, Monde der Gasriesen, Zwergplaneten, Exoplaneten), Sternenstaub-Boni nach Gruppen (Schneller Start, Einnahmen, Funde und Optik).
- 01.11.2026 (Fabian): Vor jedem Anschlussrahmen 1,8 m gerades Band (Router-Startpunkt), damit Kurven nicht durch die Rahmen schneiden.
- 01.11.2026 (Fabian): Versionsnummer steigt mit größeren Updates (0.22 ab Build 17); die Build-Nummer wird im Spiel mit angezeigt.
- 01.11.2026 (Fabian): Keine Andockstationen-Modelle an der Entladeanlage; Fahrzeuge halten an denselben Andockplätzen ohne Grube.
- 01.11.2026 (Fabian): Ziele nicht dauerhaft im HUD; Abholbares zeigt ein Punkt am Ziele-Knopf.
- 01.11.2026 (Fabian): Fahrzeugliste zeigt nur Status; alle Aktionen im Fahrzeug-Fenster. „Zurücksetzen“ stellt ein Fahrzeug an die Garage (Ladung/Zustand bleiben).
- 01.11.2026 (Fabian): Rakete als eigener HUD-Knopf; geerntete Kristalle (kristall) standardmäßig verkaufen.
- 01.11.2026: Kenney-Modelle aus dem Projekt entfernt (eigene Modelle + prozedurale Formen reichen).
- 01.11.2026 (Fabian): Festgefahrene Fahrzeuge werden nach 25 s ohne Fortschritt automatisch an die Werkstatt gesetzt; zusätzlich „Alle zurücksetzen“.
- 01.11.2026 (Fabian): Geysire sind Partikel aus Bodenschloten (kein Modell), Inhalt richtet sich nach der Flüssigkeit des Planeten.
- 01.11.2026: Dateien zum Mac immer unter einem neuen Pfad in /mnt/user-data/outputs ablegen – derselbe Pfad wird beim zweiten Übertragen mit altem Inhalt geschrieben.
- 01.11.2026: Klang bleibt prozedural (Projektregel „keine fremden Assets“), dafür Glocken mit unharmonischen Teiltönen, gefiltertes rosa Rauschen und Akkordflächen je Planetengruppe.
- 01.11.2026 (Fabian): Kamera folgt beim Wischen nicht mehr der Putzstelle (ruhiger), nur der Bildrand schwenkt.
- 01.11.2026 (Fabian): Erfolge mit drei Stufen und Belohnungen zum Abholen; Speicherung als „t:id:stufe“/„c:id:stufe“ in S.achievements.
- 01.11.2026 (Fabian): Reiseprämie bei 100 % + doppelter Tiefenabbau auf sauberen Planeten + Reise auf Kredit, damit niemand festsitzt.
- 01.11.2026 (Fabian): Entdeckungen und Geysire sind Geländeformen (Höhe + Bodentextur + Emission), keine hingestellten Modelle.
- 01.11.2026 (Fabian): Sammelwagen gestrichen; Handsammeln geht direkt ins Rohstofflager, bestehende Wagen werden erstattet.
- 01.11.2026: Gekaufte Upgrades bleiben an ihrer Stelle, erst bei Max wandern sie in „Ausgereizt (Max)“; spontane Geysire erscheinen nur im Blickfeld, damit sie gesehen werden und nichts kosten.
- 01.11.2026 (Fabian): Flaggen erzählen Geschichten; Kapitel nach Öffnungsreihenfolge, Finale in der letzten Truhe – so bleibt es spannend, egal welche Flagge man zuerst findet. Geschichtentexte sind zweisprachig im Code, Loc.Tr lässt sie über ein unsichtbares Zeichen (U+2060) unverändert.
- 01.11.2026 (Fabian): Rakete startet auch teilbeladen, wenn nichts mehr nachkommt – sonst bringt Offline-Zeit nichts ein. Gilt live und offline (eine Simulation), offline nur mit kürzeren Wartezeiten.
- 01.11.2026 (Fabian): Felsen sind prozedural (RockKit) statt der Klotz-Modelle; Fabians übrige Bodenteil-Modelle (Schrott, Fässer, Eis …) bleiben.
- 01.11.2026: Raketenschwelle richtet sich nach dem Zufluss (≈ 4 min), nicht nach der Frachtraumgröße; die Teilstart-Regeln aus Build 26 bleiben als Rückfall.
- 01.11.2026: Die ersten 10 Ziele dienen als Einführung und stehen im Bild; danach Ziele nur im Ziele-Fenster.
- 01.11.2026 (Fabian): Höchstens 24 Fahrzeuge je Planet; die Fahrzeughalle ist der Weg dorthin (+1 je Stufe). Erweiterte Upgrade-Stufen zählen nicht als Bedingung für Gebäudestufen (max0).
- 01.11.2026 (Fabian): Riesenmeteor zerstört einen ganzen Planeten (10 min Sperre, Neustart); nur live, nie offline, nie beim einzigen Planeten. Flaggen und Geschichten bleiben erhalten.
- 01.11.2026: Müllberg-Abtrag wird je Fahrzeug gedeckelt statt über Härte – sonst schaffen voll ausgebaute Fahrzeuge ihn allein in Sekunden.
- 01.11.2026 (Fabian): Handy nutzt standardmäßig die PC-Grafikstufe (SSAO, weiche Schatten); „Sparsam“ in den Einstellungen als Rückfall für ältere Geräte und Akku.
- 01.11.2026: Grafikstufe „Hoch“ auf dem iPhone nur auf Probe mit automatischem Zurückschalten (wie beim Ändern der Bildschirmauflösung), weil sie den Bildschirm schwarz lassen kann.
- 01.11.2026: Nötige Shader-Varianten stehen in einer festen Variantenliste (vorgeladene Shader), nicht nur in Platzhalter-Materialien – die prüft Unity beim Neustart nach und streicht Schlüsselwörter.
- 02.11.2026: Eigene Bandwege sind nur Optik – die Simulation rechnet weiter mit der Bandlänge aus dem Layout, damit Umlegen nicht Balance oder Offline-Ertrag verändert.
- 02.11.2026: Planetenbedarf an Spezialgütern = die zwei Nachbarn in der Planetenreihe (Mond: Mars + Europa) – einfach zu merken, immer erreichbar.
- 02.11.2026: Nicht auf dem Planeten = nur der Schild zählt (kein Abfangen aus der Ferne); dafür Warnband mit „hinfliegen“.
- 02.11.2026: Mehr als die Hälfte der Brocken durch = Planet zerstört; weniger = Teilschaden.
- 02.11.2026: Terraforming-Pflanzen werden zu wenigen Meshes zusammengefasst; Bäume sind je eine Mesh mit zwei Teilen (Stamm, Krone), damit sie einzeln im Wind schwingen, ohne neue Shader-Varianten (kein GPU-Instancing).
- 02.11.2026: Neue Modelle kommen als OBJ aus dem Blender-Skript (läuft auch ohne Blender); FBX erst, wenn Fabian das Skript in Blender exportiert. Materialnamen LC_* bleiben gleich.
- 02.11.2026 (Fabian): Beim Abfangen gehen die unteren Knöpfe weg – Brocken hinter Knöpfen ließen sich nicht antippen.
- 02.11.2026 (Fabian): Alles, was verkauft wird, läuft durchs Produktlager; nur ein Band ins Schiff. Bänder zum selben Gebäude werden zusammengeführt (nur Merger am Ende, nie Verteiler).
- 02.11.2026 (Fabian): Bestellungen gelten für alle Waren aller Planeten, 5–10 gleichzeitig, eigenes Menü wie Herausforderungen. Fracht zwischen Planeten wird direkt aus dem Lager des Herkunftsplaneten zurückgelegt (keine eigene Frachtsimulation).
- 02.11. (Build 38): Offline-Zeit wird beim Start nur für den aktuellen Planeten (plus Forschung/Meteor/Challenges/Bestellungen) nachgerechnet; andere Planeten speichern ihre offene Zeit in `offPend` (Default 0, max. Offline-Grenze) und holen mit 4 ms pro Bild im Hintergrund auf – vor einer Reise wird der Zielplanet sofort fertig gerechnet. Gleiche Simulation (`StepPlanet`).
- 02.11. (Build 38): Reist man zu einem Planeten, der noch Offline-Zeit nachholt, geht die Reise sofort; der Planet holt mit Vorrang (25 ms/Bild) auf, ein kleiner Hinweis zeigt die Restzeit (vorher blockierte die Reise bis 14 s).
- 02.11. (Build 38): Y-Zusammenführungen enden auf der Mitte des Hauptbandes, Brücken nie über das Y-Ende; Hauptband wird vor dem einmündenden Band geplant. Basisprüfung: 847 → ~60 Befunde. Ketten-Y (Merger in Merger) ausprobiert und verworfen – machte es schlechter.
- 02.11. (Build 38): Band-Editor hebt den vorgeschlagenen Weg selbst an, wenn er ein Band kreuzt – der Startzustand ist immer gültig.
- 02.11. (Build 38): Saubere, leere Parzellen werden nicht mehr gespeichert. Der große Spielstand (11 MB) ist echter Meteoritenstaub auf sauberen Parzellen – kompakteres Format später.
- 02.11. (Build 39): Band-Editor „Zeichnen“: Weg mit dem Finger nachziehen; der Strich wird geglättet (max. 12 Punkte, ≥ 2,4 m Abstand), Ein- und Ausgang zeigen in Strichrichtung, Kreuzungen werden automatisch angehoben.
- 02.11.: Riesenmeteor-Zerstörung als Implosion statt Explosion: Kamera weit raus (ganzer Planet), alles wird vom Einschlag aus in einen violett glühenden Kern gesogen, der zum Punkt schrumpft und mit Lichtblitz verlischt (4,2 s). Bleibende Objekte werden nach dem Neuaufbau zurückgesetzt.
- 02.11.: Browser-Admin nur für Fabian: Seite einmal mit `?admin=CODE` öffnen (Code nur als SHA-256 im Spiel), danach merkt sich der Browser das; Admin = Test-Knöpfe + eigener Test-Spielstand. `?admin=aus` oder Einstellungen → „Admin-Modus beenden“ schaltet ab. Nur im WebGL-Release.
- 02.11.: Implosion endet in einer Explosion: Lichtball, zwei Druckwellen-Ringe, 70 Trümmer, Funkenregen; Einsaugen als Strudel, Kern pulsiert immer schneller.
- 02.11.: Browser lief beim Riesenmeteor (voll ausgebaute Planeten) in „OOM“: WebGL-Speicher auf max. 4 GB, nach jedem Planetenaufbau und alle 3 min Resources.UnloadUnusedAssets, Implosions-Materialien werden zerstört.
- 02.11.: Aufgeräumt: 10 leere Platzhalter-Skripte (Cleaning/, Planets/, D3, OrbitCamera, PlanetGame, PlanetSceneBuilder), 14 unbenutzte Modelle (11 alte Bandstücke – Bänder baut das Spiel selbst –, erzader, deko_krater, pipeline_trasse) samt Einträgen im Blender-Skript und manifest.json, doppeltes Blender-Skript (tools/blender → nur noch unity/Modelle_Quelle). Bandwege-Cache neue Version (alte Wege ohne Merger verworfen). Behalten: die 26 neuen, noch nicht eingebauten Modelle (Einbau geplant).
- 02.11. (Build 42) – Claudes Verbesserungsliste, umgesetzt:
  - Riesenmeteor ohne Totalverlust: `Devastate(pid, Stärke)` – Krater (12–34 % der Parzellen, nächst der Basis, schwerer Meteoritenstaub), bis 70 % Fahrzeuge kaputt, alle Bohrtürme gestört, Lager −50 %, 10 min halbe Kraft, Terraforming −1/−2. Stärke: keine Abwehr 1, Schild versagt 0,85, nicht vor Ort 0,6, Abfangen verloren 0,55–1. Bild: Implosion → Explosion → Planet setzt sich wieder zusammen (`Reform`). `Ruin` bleibt nur für alte Spielstände.
  - Export-Frachter je Planet (ab Basisstufe 3, 250 k × 6^(Stufe−3)): nimmt Roh- und Produktlager über 90 % ab (bis 3 %/s), zahlt 40 % des Werts. Ampel bietet ihn im Stau an; volle Bohrtürme nur noch Gelb.
  - Gerettete Welt: Terraforming 5 = Moment „Planet gerettet“ (+25 Sternenstaub, Erklärung). Ruhemodus: Planet liefert dauerhaft sein Einkommen (10-min-Mittel), +5 % Preise überall je ruhendem Planet, keine Simulation, kein Verfall, kein Meteor; beim Besuch läuft er normal.
  - Ruhigerer Bildschirm: „+… entladen“ je Ort alle 2 s gebündelt; Meldungen gehen ins Protokoll (Ziele → Statistik); Nebensächliches (Stufen, Reparaturen, Info) nur, wenn weniger als zwei Meldungen sichtbar sind.
  - Seltene Funde (alle 7–15 min auf Planeten ≥ 50 % sauber mit ≥ 3 Fahrzeugen): Truhe unter Staubhügel, nur mit dem Finger freizuwischen (≈ 2,4 s), 2:30 min Zeit, Belohnung Credits (4–8 min Einkommen), Sternenstaub oder Spezialgüter.
  - Nicht umgesetzt: Wirtschaft entschärfen/Prestige – würde alle Spielstände umwerten; eigener Schritt mit Fabian.
- 03.11.: Parzellenrand umgedreht: nur dreckige Parzellen (und Meteoritenstaub) leuchten umrandet, saubere zeigen den Planeten ohne Rand. Nachtseite heller: Umgebungslicht nachts 55 % statt 34 % plus kühles Gegenlicht („Mondlicht“, 32 % der Sonne, ohne Schatten). Gegen Ruckeln auf großen Planeten: höchstens 2 Boden-Texturen pro Bild hochladen (je ≤ 4×/s), Schmutzsteinchen ab 110 m Höhe nicht zeichnen und ab 40 m ohne Schatten, kein Müll pro Bild beim Zeichnen, Parzellenzahl im HUD zwischengespeichert.
- 03.11.: Fahrzeuge weichen sich aus (nur Darstellung): Abstoßung bei Überlappung (Radius je Typ 0,9–1,7 m), seitlicher Versatz bis 3,2 m, stehende Fahrzeuge (Entladen, Bohrturm, Werkstatt …) bewegen sich nicht und schieben stärker.
- 03.11.: Schildkuppel über der ganzen Basis: Mitte = Schwerpunkt aller Basisparzellen, Radius = weiteste Basisparzelle + Rand (≥ 20 m); Generator steht möglichst mittig. Kuppel zart sichtbar (blau bereit, orange beim Nachladen, aus ohne Energie), heller bei anfliegendem Riesenmeteor, blitzt bei Abwehr.
- 03.11.: Shop neu (noch ohne echte Käufe): Langschläfer, Zeitsprung 4 h, Großer Frachtraum, Export-Lizenz (60 %), Meteor-Versicherung (halber Schaden, Lager bleiben), Sternenstaub-Beutel, Goldflotte (Aussehen), Unterstützer-Paket. Entfernt: Zusatz-Fahrzeugplatz, Saisonpass, Neon-Basis, Werbefrei (es gibt keine Werbung).
- 03.11.: Antippen leichter: Ampeln sind antippbar (Lampe, Mast, Fuß, 52 px) und öffnen das Gebäude; Flaggen 70 px statt 44 px und drei Trefferpunkte; Bäume ducken sich weg, wo gewischt wird (8 m) und über Parzellen mit Staub (40 %).
- 03.11.: Band-Editor: Endgriffe frei (Richtung UND Abstand vor der Wand, `d0/d1` im Spielstand, Default −1 = alt), kein fester 3,4-m-Stummel mehr, Rundung 1,5 m statt 2,2 m – der Weg folgt den Punkten genauer.
- 03.11.: Gebäude verschieben (beide Modi): Gebäude antippen → „Verschieben“, ziehen; nur im Basisgelände, nicht auf Wasser/Lava, ≥ 2 m Abstand zu gebauten Gebäuden. Gespeichert als `bMove` je Planet; Layout-Kopie je Planet, Bandwege und Fahrwege werden neu berechnet (Schlüssel enthält die Plätze), eigene Bandwege am Gebäude verfallen.
- 03.11.: Kombo-Melodien: jede Serie erzeugt eine neue kleine Melodie (A A' B A'', Pentatonik/Dorisch/Dur/Lydisch, zufällige Tonart) – selbst erzeugt, frei nutzbar.
- 03.11.: Hard Mode: eigener Spielstand (`…-hard`), freigeschaltet sobald im normalen Spiel alle Planeten frei sind (dauerhaft gemerkt). Keine Putzfahrzeuge, Drohnen, Bohrtürme, Werkstatt/Hangar/Lifter; je Planet ein kostenloser Sammelwagen (Behälter → Wagen → Station); Upgrades ohne Fahrzeuge/Drohnen/Tiefenabbau/Strahlenschutz/Außenlager/Plätze, „Sammelwagen“ sichtbar; alle Verkaufswerte ×3; Erste-Schritte-Ziele mit Fahrzeugen/Drohnen gelten als erfüllt.
- 03.11.: Shop „Hard Mode sofort“ (2,99 €): schaltet den Hard Mode ohne alle Planeten frei (im Gerät gemerkt, gilt für beide Spielstände); Test-Knopf „Hard Mode freischalten“.
- 03.11.: Bedenken eingearbeitet: (1) neues Gebäude, dessen Standardplatz ein verschobenes belegt, sucht automatisch den nächsten freien Platz; (2) Nachtseite nur über helleres, leicht kühles Umgebungslicht (62 % statt 34 %) – kein zweites Licht (Leistung am Handy); (3) gegen zähes Putzen im Hard Mode der Perk-Shop.
- 03.11.: Perk-Shop (Hard Mode, Credits): Putzbombe (bis 5 Parzellen, Preis 400 × Schwierigkeit × 2,6^(Stufe−1)), Putz-Nuke (bis 60 Parzellen, ×10), Buffs 90 s (Turbo-Wischen ×2,5 Kraft, Breiter Pinsel ×1,7, Magnet-Behälter ×3), Putzhelfer (×6, je weiterem ×1,6, max. 8 je Planet; laufen 2,2 m/s zur nächsten reinigbaren Parzelle, fegen 18 s × Größe × Härte, 60 % des Schmutzes ins Lager, auch offline). Perk-Leiste unten zwischen Behälter und Knöpfen; Werkzeug antippen, dann Stelle antippen.
- 03.11.: Sechs weitere Hard-Mode-Perks, witzig aber nachvollziehbar: Hochdruck-Kärcher (Schneise von 8 Parzellen ab der Basis), Schaumkanone (15 m Umkreis zu 70 % gelöst, Wischen bleibt Spielerarbeit), Staubsauger-Tornado (temporärer Helfer, 25 s, schnell), Espresso (Helfer ×3, 2 min), Goldener Mopp (Parzellenbonus ×3, 90 s), Rohrpost (Behälter alle 3 s ins Lager, 2 min). Tornado nutzt die Helfer-Simulation (`life > 0`), damit live und offline gleich laufen. Die Perk-Leiste zeigt nur, was man besitzt oder was gerade läuft (max. 6 + Shop).
- 03.11.: Perk-Preise gegen „100 000 Atombomben“: Grundpreis = 400 × Schwierigkeit × 1,35^Planetrang × 2,6^(Basisstufe−1), aber nie unter 2 min Einkommen × Perk-Faktor (Nuke ×10 = 20 min Einkommen; Einkommen geglättet: steigt in ~1 min, sinkt in ~30 min). Jeder Kauf auf einem Planeten +30 % (Nuke +80 %), Aufschlag sinkt um eine Stufe je 10 min (in der Simulation, also auch offline). Tragegrenze je Perk (Nuke 2, Tornado 3, Kärcher 5, Rest 4–10). Neue Felder `PlanetSave.perkHeat`, `SaveData.perkInc` mit Default.
- 03.11.: Fracht-Hinweis im Anfangsbereich (vor Basisstufe 2) prominent: Raketenknopf pulsiert golden mit „Laden!“ und lädt beim Antippen alle freigegebenen Waren, daneben eine Sprechblase; im Verkaufsfenster oben ein goldener Kasten „So bekommst du Geld“ mit „Alles laden“.
- 03.11.: Hard Mode steht von Anfang an im Startmenü: gesperrt mit Fortschritt (x/18 Planeten komplett sauber) und Info-Fenster mit Shop-Kauf. Freischalt-Bedingung geändert von „alle Planeten frei“ auf „alle Planeten komplett gesäubert“ (`S.done`); wer ihn schon frei hatte, behält ihn.
- 03.11.: Perk-Preis ohne Einkommens-Mindestpreis (Fabian: wurde ständig teurer, am Anfang nichts kaufbar) – nur noch Planet, Basisstufe, Aufschlag je Kauf (aufgerundet, bis er abgeklungen ist), Tragegrenze. Perks einsetzen: Tipp wird auf die nächste reinigbare Parzelle gelegt, Werkzeug bleibt scharf bis es wirkt, Bomben-/Nuke-Reichweite nach Parzellengröße.
- 03.11.: Hard Mode: Sammelshuttle (fliegt geradeaus, 1,4× Tempo) statt Sammelwagen; Zwischenlager (`PlanetSave.depot`, Platz per `DepotPos` nahe Rohstofflager) nimmt Ladung, wenn Stationen und Rohstofflager voll sind, gibt in der Simulation mit 20 E/s ans Rohstofflager ab; Meteoritenschauer im Hard Mode 3× seltener.
- 03.11.: Planetenkasse (Fabian: man trug zu viel Geld zum neuen Planeten): `S.credits` ist immer die Kasse des aktiven Planeten, die anderen liegen in `PlanetSave.cash` und werden beim Reisen getauscht (`SwapWallet`). Einnahmen während `StepPlanet` gehen in die Kasse des simulierten Planeten (`earnPid`). Von außen darf je Planet insgesamt höchstens `ImportCap` = max(25 000, 2× Freischaltpreis) kommen (Startbudget beim Freischalten oder „Zuschuss schicken“, gezählt in `cashIn`). Alte Spielstände (`walletV` 0): jeder andere Planet bekommt sein Startbudget aus der bisherigen Kasse, der Rest bleibt beim aktuellen Planeten.
- 03.11.: Betreuung gegen AFK: `PlanetSave.careT` zählt in der Simulation (live und offline) hoch; nach 30 min sinkt der Leistungsfaktor `CareF` linear bis 35 % nach 4,5 h und wirkt wie Energie auf Fahrzeuge, Bänder, Maschinen, Bohrtürme. Jedes Antippen oder Wischen (`Attend`) setzt den aktiven Planeten zurück. Ruhende, gerettete Planeten sind ausgenommen.
- 03.11.: Perks ohne Aufschlag je Kauf (auch Putzhelfer nicht mehr teurer je Helfer); Grundpreis gesenkt auf 150 × Schwierigkeit × 1,2^Planetrang × 2^(Basisstufe−1) – Mond am Anfang: Bombe 150, Nuke 1 500, Helfer 900. Es bleiben Tragegrenze und Helfer-Höchstzahl.
- 03.11.: Perks mit einem Tipp: Werkzeug wirkt sofort an der nächsten reinigbaren Parzelle beim Kamerablick (`CartGoal`), die Kamera fliegt zum Ziel. Eigene Effekte je Perk (`WorldView.PerkFx`, Ereignis `Game.OnPerk`), Buffs zeigen Banner und Leuchtrand. Kärcher läuft jetzt Nachbar für Nachbar von der Basis weg (trifft immer).
- 03.11.: Nuke als Ultimate: Faktor 60 statt 10 (Mond 9 000 Cr), Tragegrenze 1. Hard Mode: Freischaltpreis neuer Planeten ×0,4 (`UnlockCost`), weil man ohne Ziele zu wenig verdiente, um weiterzureisen.
- 03.11.: Perk-Shop sortiert: „Kleine Helfer“ (bis 1,6× Bombenpreis), „Große Helfer“, „Ultimate“ (Nuke) – je nach Preis aufsteigend.
- 03.11.: Hard Mode überarbeitet (`Game.HardPlus.cs`): Ultimate-Leiste (`S.ult`, +1/30 je selbst gewischter Parzelle, Kombo mehr; voll = Gratis-Nuke aus dem „Ulti“-Slot links in der Perk-Leiste). 20 Hard-Ziele (`S.hGoals`, je 3 offen, Geld × Schwierigkeit + Perk-Ladungen). Putz-Level aus Erfahrung (`S.hXp`, Bedarf 8+4·Level) mit festem Talentpfad (Pinsel, Behälter, Wischkraft, Helfer, Shuttle, Funde, Ultimate). Perk-Funde: 5 % je selbst gewischter Parzelle (Talent ×2), nur bis zur Tragegrenze, nie die Nuke. Schmutzwellen: nur live auf dem aktuellen Planeten, alle ~10–12 min, 30 s Vorwarnung mit markierter Parzelle; sind ihre dreckigen Nachbarn dann geputzt, ist die Welle gestoppt (+5 EP), sonst werden bis zu 3 saubere Grenzparzellen wieder staubig.
- 04.11.: Perk-Shop mit Reitern (Klein / Groß / Ultimate / Talente), Putz-Level als erste Zeile ganz oben mit nächstem Talent.
- 04.11.: Wischen direkter: Textur-Abschnitte mit Parzellen des laufenden Strichs (`Game.InStroke`) werden jedes Bild sofort hochgeladen, nur der Rest bleibt gedrosselt (2 je Bild, je 0,25 s). Kamera weicher: sichtbare Kamera gleitet der Soll-Position nach (kurze Wege schnell, Sprünge wie ein Flug), nach dem Loslassen läuft das Schieben mit Schwung aus. Perk-Leiste: Ulti + bis 4 Perks; bei mehr zeigt ein Knopf „Mehr +n“, der ein Feld mit den restlichen Perks nach oben aufklappt.
- 04.11.: Versionsnummer überall gleich: Version 0.5 (iPhone CFBundleShortVersionString, Browser productVersion, Spiel, Webseite), Buildnummer zählt bei jedem iPhone-Build (CFBundleVersion = Resources/Data/build.txt). Webseite: Änderungsliste nach Build absteigend sortiert, Builds 38–40 nachgetragen.
- 04.11.: Hard Mode Schritt 1+2 (siehe `docs/HARD_MODE_KONZEPT.md`): Verkauf ×1 statt ×3; Ziele, Erfolge, Aufträge, Tagesbonus, Herausforderungen im Hard Mode nur 10 % Geld (`GoalF`); Hard-Ziele geben Erfahrung + Perks statt Geld. Perks nicht mehr kaufbar (nur Putzhelfer im Reiter „Crew“), sondern Funde beim Selbstwischen: 6 % je Parzelle (+1,2 % je Parzelle nach 12 ohne Fund), 70 % häufig / 26 % selten / 4 % sehr selten, über der Tragegrenze +3 Erfahrung; Nuke nur über die Ulti-Leiste. Anzug-Energie 100: Wischen kostet 1,2/s bis 20 m von Hauptgebäude oder Ladesäule, danach +1 je 30 m; ohne Wischen +8/s. Ladesäulen auf sauberen Parzellen (Antippen), Kosten 30 E Rohstoffe (+35 % je weitere), höchstens 2 + 2×Basisstufe.
- 04.11.: Aufgeräumt (Fabian: zu voll): Ziele-Fenster 6 → 4 Reiter (Ziele · Erfolge · Besucher · Kodex mit Abschluss und Statistik), kein doppeltes „Jetzt abholen“, keine lange Hauptziel-Liste mehr; Tagesaufträge und Herausforderungen in einem Abschnitt „Aufträge“ (fertige zuerst), Planetenziele höchstens 4 sichtbar. Einstellungen mit Reitern (Allgemein · Ton · Spielstand · Test · Shop). Lieferketten-Reiter von Planeten nach Produktion. Ausrichtung ausgeblendet (bestehende wirkt weiter). Keine Schwebezahlen mehr bei Fahrzeug-Entladungen und Fahrzeug-Kristallen; Parzellenbonus nur bei selbst geputzten Parzellen; Hand-Entladung ohne zusätzliche Meldung. Meldungen höchstens 2, 2,4 s, gleiche Meldung nicht doppelt. „Erste Schritte“ nicht im Hard Mode. Fracht-Sprechblase nur die ersten 3 Male.
- 04.11.: Kristalle sind eine eigene Währung (`S.lk`, `Game.Crystals.cs`) statt Rohstoff im Behälter: von Hand geerntet volle Menge, von Fahrzeugen nur 1/5 (sonst Überschwemmung). Ausgeben über die Geld-Kachel: Kristall-Schub 5 (Planet 5 min ×1,5), Forschung/Wiederaufbau sofort (nach Restzeit), Hard: Anzug voll 2, Ulti +20 % 5; Hand-Kristall im Hard gibt +25 Anzug und +3 % Ulti.
- 04.11.: Riesen-Müllberg geplant statt nur zufällig: bei 30 % und 70 % Sauberkeit und danach alle 45 min (nur normaler Modus, ab 3 Fahrzeugen). Mitwischen zählt als ein Fahrzeug, jedes weitere über 3 macht +10 % schneller; Belohnung Geld + Sternenstaub + min(30, 10 + 4·Stufe) Kristalle, unter 5 min Geld ×1,5 und Kristalle ×2.
- 05.11.: Besucher-Bestellungen nur noch mit Waren von Planeten, die du wirklich hast (alte Bestellungen werden beim nächsten Schritt bereinigt). Bestellte Waren haben in der Produktion Vorrang: Maschinen nehmen zuerst die passenden Rohstoffe und Rezepte, bestellte Bricks gehen ins Produktlager statt in die Schmelze, Bestelltes wird nicht an die Rakete verkauft.
- 05.11.: Neu verdreckte Parzellen (Meteor, Schmutzwelle) geben beim Reinigen wieder alles wie beim ersten Mal: Parzellen-Bonus, Reich-Bonus, Kombo, Funde, im Hard Mode Erfahrung, Ulti und Perk-Funde (Müllberg ausgenommen, der hat eigene Belohnung).
- 05.11.: Werkzeuge und Ulti treffen auch neu verdreckte Parzellen auf sauberen Planeten. Ist gar nichts dreckig, macht die Ulti „Glanz“: alle Leuchtkristalle ernten, Rohstoffe und Geld wie 30 Parzellen, 5 min Kristall-Schub.
- 05.11.: Klassen im Hard Mode (D): Pflichtwahl beim Betreten, auch in alten Hard-Spielständen (`S.hClass`, leer = Fenster erscheint und lässt sich nicht schließen). Erste Wahl gratis, Wechsel im Inventar (Reiter „Klasse“) für 12 Bomben-Preise und die halbe Ulti-Leiste. Volle Ulti-Leiste = Ulti der Klasse. Putz-Nuke nur noch als Spezial-Perk zum Kaufen (Preisfaktor 100 statt 60, trägt 1).
- 05.11.: Anzug lädt nicht mehr von selbst. Energie gibt es nur im Ladebereich (20 m um Hauptgebäude oder Ladesäule – dort lädt Wischen den Anzug statt ihn zu leeren) und durch Kristalle (+25 je Kristall, 2 Kristalle = voll). So gibt es keine Sackgasse: Kristalle wachsen ständig und lassen sich ohne Energie antippen.
- 05.11.: Leuchtkristalle wachsen überall auf dem Planeten (ab Ring 2, auch auf dreckigen Parzellen), nicht nur auf sauberen. Fahrzeuge ernten nur die auf sauberen Parzellen, die anderen nur von Hand.
- 05.11.: Webseite: keine Liste „Was die Beta schon kann“ und keine Einträge je Build mehr – nur noch „Was gerade neu ist“ mit höchstens drei kurzen Punkten, die bei größeren Neuerungen ersetzt werden.
- 05.11.: Webseite: Screenshots ausgedünnt – Nacht, Eissturm, Entdeckungen (Mars-Rover, Eisbogen, Pluto-Herz), Eris und die Fahrzeugliste raus (zu dunkel, zu wenig zu sehen oder Meldung im Bild). Menü-Bilder zeigen noch alte Fenster und werden neu aufgenommen, sobald der Mac an ist.
- 05.11.: Webseite: eigener Hard-Mode-Abschnitt („Keine Fahrzeuge. Nur du und der Dreck.“), neue Fotos aus dem Browser-Spiel im Foto-Modus (Mond Tag/Nacht, Mars, Venus, Europa, Titan, Io, Hard Mode). Aufgenommen headless mit SwiftShader und Admin-Testspielstand; der Hinweis „Oberfläche einblenden“ wurde aus dem Himmel retuschiert bzw. abgeschnitten.
- 05.11.: Spielstand wird gezippt gespeichert (`LCZ1:` + Base64, ca. 1/10 der Größe), alte ungezippte Stände lassen sich weiter laden. Passt er trotzdem nicht, wird zuerst die Sicherung (`-bak`, `-vorImport`) geopfert, nie der Spielstand. Grund: WebGL-PlayerPrefs sind auf ca. 1 MB begrenzt.
- 05.11.: Bestellmengen für Produkte richten sich nach dem, was die Maschinen des Planeten pro Stunde schaffen (höchstens 30 % der Bestellzeit), Rohstoffe 4–10 % des Lagers statt 8–20 %.
- 08.11.: Fabian findet das Spiel nicht innovativ und langweilig. Experiment auf dem Mond (beide Modi): Sternkarte als Geheimnis unter dem Dreck (Geländeform kind 6, nur sauber sichtbar), Logbuch mit 4 Kapiteln (25/50/75/100 %), schwarzer Schleim auf der Karte (breitet sich alle 45 s aus, max. 14 Felder, Fahrzeuge meiden ihn, 2 Kristalle je Feld), 3 Sterne (sauber · Geheimnis · Geheimnis in unter 45 min, eigene Uhr `secretT`). Ziel: Wischen bleibt wichtig, Entdecken statt nur Zahlen. Wenn es wirkt, folgen weitere Planeten mit eigener Geschichte.
- 08.11.: Wischen: ein Wischzug nahm nur 2 Parzellen an (StrokeMax), danach passierte nichts mehr, bis man den Finger hob. Jetzt 3 Parzellen im wandernden Fenster – kommt eine neue dazu, fällt die am weitesten entfernte heraus.
- 08.11.: Meteoritenschauer halb so oft (unfertig ab 5 min, fertig ab 6 min). Der Meteorschild (Basis → Schutz) wehrt jetzt auch normale Schauer ab: bis 75 %, kostet je Abwehr 5 % der Energie (mind. 8), braucht Energie, halb so stark beim Nachladen nach einem Riesenmeteor.
- 08.11.: Mond-Geheimnis zeigt sich erst, wenn du die ersten 10 % der Sternkarte freigelegt hast – vorher kein Eintrag, keine Sterne, kein Hinweis. Kapitel bei 10/40/70/100 %.
- 08.11.: Geheimnis auf allen 18 Planeten: je Planet eigenes Zeichen (8 Stile: Sternkarte, Dreieck, Wellen, Spirale, Auge, Sechseck, Perlenkreis, Puls; eigene Farben, `Game.Glyphs`) und 4 Logbuch-Kapitel (`Game.Logs`). Durchgehende Geschichte: die „Wanderer“ legten eine Route, die „Verhüller“ deckten sie mit Schleim zu; am Ende: die Wanderer waren selbst ein Putztrupp. Jedes Zeichen zeigt golden zum nächsten Planeten.
- 08.11.: Bestellungen machbar: Rohstoffe werden nach dem gemessenen Zufluss bemessen (`rohRate`, Mittel über ~30 min, höchstens 30 % der Bestellzeit), auf sauberen Planeten nur Rohstoffe, die noch hereinkommen. Offene Bestellungen einmal verkleinert (Rest Rohstoffe ×0,3, Produkte ×0,5, gleiche Belohnung).
- 09.11.: Bestellungen: die am besten bezahlte zuerst – sie „reserviert“ ihren Rest, schlechter bezahlte bekommen nur, was darüber hinaus im Lager liegt. Maschinen stellen bestellte Waren vorrangig her, auch bei ausgeschalteten Rezepten/Schmelze/Raffinerie. Mengen beachten jetzt Maschine UND Nachschub der Zutat. Ist eine Bestellung bei Ablauf zu 60 % fertig, wartet der Besucher einmal 45 min länger.
- 09.11.: App Store vorbereitet, aber aus (Define `LC_STORE`): Game Center (Anmeldung, 95 Erfolge = 1000 Punkte, 4 Bestenlisten), Spielstand im Konto über GKSavedGame, „Mit Apple anmelden“. Native Datei liegt als `.mm.txt` bereit, damit aktuelle Builds unverändert bleiben. Anleitung: docs/APPSTORE.md.
- 09.11.: Zeichen sind jetzt Puzzles: 6–10 Teile (je eine Parzelle, Ausschnitt des Zeichens mit Puzzle-Rand) über den Planeten verteilt, nach Ringen gestaffelt – das letzte Teil liegt bei etwa 80 % Reinigung. Erst wenn alle frei sind, fliegen sie in einer Animation zusammen und das Zeichen erscheint riesig (0,8 × Planetenradius) auf der Rückseite gegenüber der Basis, sichtbar auch durch Restdreck. Belohnung: Koordinaten des nächsten Planeten = Reise kostenlos (`S.freeUnlock`). Sterne: sauber · Puzzle · Puzzle in unter 60 min.
- 09.11.: Proxima bekommt statt Fünfstern eine Doppelsichel (Stil 8) – Fabian mag den Stern als Symbol nicht. Gefundene Puzzleteile bleiben gefunden (`pieceMask`), Schleim und Meteore können sie nicht wieder verstecken; jedes Teil meldet sich beim Fund.
- 10.11.: Puzzle-Abschluss erst bei 100 % Reinigung (alle Teile gefunden UND Planet sauber). Animation: Kamera dreht zur Rückseite, die Teile fliegen nacheinander zu ihrem Platz im großen Zeichen und bleiben dort leuchtend liegen, erst dann Lichtblitz, das Zeichen erscheint, Banner „<Zeichen>! <nächster Planet> ist jetzt freigeschaltet“. Während der Animation keine Meldungen und keine Fenster; das letzte Logbuch-Kapitel und das Geheimnis-Fenster kommen 3,5 s danach. Teile je nach Planetengröße 6–24 (Parzellen/25). Sterne 2/3: alle Teile gefunden (in unter 60 min).
- 10.11.: Test-Modus „Planet auf 99 % (Puzzle-Test)“: setzt das Puzzle des aktuellen Planeten zurück, macht alles sauber außer den letzten zwei Puzzleteilen (als Schleim, damit Fahrzeuge sie liegen lassen), Kamera fährt hin. Während der Puzzle-Animation ist auch die Warnleiste aus; das Logbuch erscheint 7 s nach dem Zeichen.
- 10.11.: Puzzle-Ende – Kamera steht während der Animation und 6 s danach senkrecht mittig über dem Zeichen (Höhe 3 × Radius, kein Wischen/Schwenken); Meldungen und Level-Aufstiege warten in einer Schlange und kommen danach, das Logbuch erst, wenn die Meldungen durch sind.
- 10.11.: Puzzle-Ende in drei Schritten – Teile fliegen ein, dann wachsen die Linien von der Mitte aus (je Richtung verschieden schnell, helle Spitze), dann leuchtet das Zeichen. Das Wachsen läuft als Leuchtschicht (gewölbtes Netz, Textur je Bild), weil Neumalen der Planetentextur zu langsam ist; die Textur wird danach in Portionen neu gemalt. Während der Animation wird nicht gespeichert.
- 10.11.: Spielstand-Größe – Meteoritenstaub auf sauberen Parzellen wird als 4×4-Raster ("~" + 16 Hex-Zeichen) gespeichert und beim Laden geglättet (Test-Spielstand 68 MB → 4 MB, gezippt 1,4 MB). Angewischte, noch schmutzige Parzellen bleiben genau. Ältere Builds können neue Stände mit diesem Format nicht mehr vollständig lesen.
- 10.11.: Fabrik-Planer ersetzt Bandverlegung, Brücken und Band-Editor (docs/FABRIK_PLANER.md). Produktionsgebäude stehen in einem festen Modul nach dem Materialfluss, das in die echte Basis eingepasst wird; Kreuzen ist verboten, alle Bänder auf einer Höhe, Y-Stücke als feste Bauteile auf dem letzten geraden Stück des Hauptbandes.
- 10.11.: Die Simulation rechnet mit der echten Länge der verlegten Bänder (Zweig: eigener Weg + Y + Rest des Hauptbandes). Laufzeit und Kapazität einzelner Bänder ändern sich dadurch etwas.
- 10.11.: Produktionsgebäude lassen sich nicht mehr einzeln verschieben (gehören zum Modul); Nebengebäude schon, aber nicht auf Bänder oder die Zufahrt. Gespeicherte eigene Bandwege (bRoutes) bleiben im Spielstand, werden aber nicht mehr benutzt.
- 10.11.: Grundflächen der Gebäude aus den echten Modellen gemessen statt aus fp geschätzt; Nebengebäude werden mit 1 m Abstand nach größtem Kontakt gepackt (sonst fand das 15 m breite Kraftwerk keinen Platz).
- 10.11.: Y-Stücke nur mit Banden außen: Eine Bande hat überall dort eine Lücke, wo sie auf der Lauffläche eines über ein Y verbundenen Bandes liegt; am Y-Ende keine Endrolle, die Zweig-Lauffläche liegt 6 mm höher (kein Flimmern).
- 10.11.: Bestellungen reservieren nur noch: Bestellte Ware bleibt im Lager (Frachter und Maschinen nehmen nur den Überschuss, KeepProd/KeepRoh); liegt alles bereit, wird abgeholt. Vorher wurde schrittweise umgebucht, und Rundungsreste (194,9998/195) ließen Bestellungen nie fertig werden. Alte Umbuchungen gehen einmalig ins Lager zurück (ordFix 2).
- 10.11.: Bestellmengen richten sich nach dem gemessenen Zufluss ins Produktlager (prodRate, wie rohRate), nicht mehr nur nach der rechnerischen Maschinenleistung; Rohstoffe nur, wenn wirklich welche hereinkommen.
- 10.11. (Fabian): Alles ist freigegeben – keine Sperren/Freigeben-Schalter mehr; Rohstoffe, die Maschinen veredeln, bleiben für die Maschinen. Lieferketten-Reiter entfernt (Spezialgüter laufen automatisch). Ziele/Aufträge/Planetenziele/Erfolge in einem Reiter. Unten kein „Planeten“ mehr (oben über die Planeten-Kachel).
- 10.11.: Antippen: Flaggen, Ampeln, Gebäude, Ereignisse und Sammelwagen zählen nur, wenn sie auf der zugewandten Planetenseite liegen (vorher wurden Objekte der Rückseite mitten ins Bild projiziert und getroffen); Trefferfläche aus der echten Größe im Bild statt fester 70 Punkte.
- 10.11.: Astronauten arbeiten mit (Game.Crew, Simulation live und offline): 1–2 Techniker machen Störungen an Bohrtürmen und Notreparaturen in 55 m Laufweite doppelt so schnell; ab 3 Astronauten sammelt einer reife Kristalle in Laufweite (Fahrzeuganteil 20 %). Beim Abholen einer Bestellung tragen drei 30 s lang Kisten vom Produktlager zur Rakete (nur Optik). Modell um 180° gedreht (lief rückwärts); Astronauten springen nicht mehr zwischen Wegen.
- 11.11. (Fabian): Shop – keine Werbung (steht jetzt auch im Shop). Meteor-Versicherung entfernt (Riesenmeteore wirken wieder voll; alte Käufe bleiben im Spielstand, ohne Wirkung). Goldene Flotte 1,50 € und sofort sichtbar (Fahrzeuge werden nach dem Kauf neu gebaut). Hard Mode sofort 3,99 €. Neu: „Kaffee für den Entwickler“ 1,50 €, ohne Gegenleistung.
- 11.11.: Unterstützer-Paket ohne Spielvorteil: Goldene Flotte, goldene Crew-Anzüge, goldene Fahnenmasten, Unterstützer-Abzeichen im Shop, 4,99 € (vorher Langschläfer + Frachtraum + Versicherung + 100 Sternenstaub für 7,99 €).
- 11.11.: Dauerhafte Käufe gelten gerätweit (PlayerPrefs `LunarCleanup.Owned`), also auch im Hard-Mode-Spielstand (Großer Frachtraum, Langschläfer, Export-Lizenz). Alte Käufe im Spielstand werden beim ersten Prüfen übernommen.
- 11.11.: Zuschuss halbiert: Von außen darf zu einem Planeten insgesamt so viel kommen wie sein Freischaltpreis (mind. 12 500 Cr) statt 2× (mind. 25 000). Gilt fürs Startbudget beim Freischalten und den Zuschuss – beide teilen sich denselben Rahmen.
- 11.11.: Bestellungen werden nicht mehr sofort abgeholt, wenn alles bereitliegt: Knopf „Freigeben“, sonst gehen sie 10 min vor Ablauf von selbst raus (auch offline, gleiche Simulation). Fertige Bestellungen kann man nicht mehr absagen.
- 11.11.: Bestellte Ware liegt im Bestellfach und zählt nicht mehr gegen den Platz im Produktlager (`ProdUsed`); der Export-Frachter nimmt sie nicht mit. Das war ein Grund für „Produktlager voll – die Rakete holt zu wenig ab“.
- 11.11.: Ampel – Maschinen mit vollem Eingang sind nur noch gelb, wenn dadurch das Rohstofflager vollläuft (und kein Export-Frachter da ist); sonst grün „läuft auf voller Leistung“. Produktlager mit Export-Frachter ist grün.
- 11.11.: Kodex – „Alle Geschichten lesen“ zeigt alle gefundenen Truhen-Geschichten und Logbuch-Kapitel aller Planeten auf einer Seite; dazu je Planet eine Zeile für Zeichen/Puzzleteile mit eigenem Logbuch (auch von anderen Planeten aus lesbar).
- 11.11.: Bewuchs über den ganzen Planeten: um die Basis (320 Parzellen) wie bisher, weiter weg dünner, sodass es insgesamt etwa 2,2× so viele Pflanzen sind wie vorher; 240 statt 170 Bäume, bis 14 Teiche. Einstellung „Bewuchs anzeigen“ (Allgemein → Darstellung) blendet alles aus, das Terraforming wirkt weiter.
- 11.11. (Fabian): Apple Developer Program als Einzelperson, erst TestFlight, Bundle-ID com.fabian.lunarcleanup und Name bleiben. Noch kein Gewerbe – vor dem EU-Store-Start mit Käufen nötig (Händlerstatus). Details in docs/APPSTORE.md.
- 11.11. (Fabian): Sternenstaub-Werkstatt mit Stufen statt 12 einmaliger Knoten (vorher 52 Staub insgesamt, danach nutzlos). 9 Werkstatt-Bonusse mit 1–8 Stufen und steigenden Kosten (zusammen ~490 Staub). Alte Käufe werden mit gleicher oder besserer Wirkung übernommen (`sdLv`, `sdV`). „Glanz“ hatte keine Wirkung (goldene Ränder gibt es kostenlos) – entfernt, 2 Staub zurück. Sternenstaub-Beutel aus dem Shop entfernt (Pay-to-Win).
- 11.11. (Fabian): Neustart bleibt und lohnt sich mehr: Werkstatt, Medaillenbuch, Bestzeiten, Funde, Erfolge, Randfarbe bleiben; Startkapital bis 500.000 Cr, Ewige Flotte bis 3 Buggys.
- 11.11. (Fabian): Medaillenbuch (Ziele → Medaillen), je Planet Bronze (sauber) / Silber (+ alle Truhen + Puzzle) / Gold (+ 3 Sterne + Fund-Album + Terraforming Wald). Erstes Erreichen 2/5/10 Sternenstaub, dauerhaft Silber +1 %, Gold +2 % Verkaufspreis überall (höchstens +36 %). Bestzeit = Spielzeit auf dem Planeten bis sauber (`tDone`), Durchläufe werden beim Neustart gezählt. Hard Mode hat (eigener Spielstand) sein eigenes Buch und seine eigene Werkstatt. Geprüft wird in `StepPlanet` alle 5 s – live und offline gleich.
- 11.11. (Fabian): Lieferungen von anderen Planeten (Spezialgüter fürs Terraforming) kommen mit einem Lieferschiff auf einen eigenen Landeplatz statt mit einer Rakete „aus dem Nichts“. Der Fabrik-Planer packt den Landeplatz (9 × 9 m) als letztes, gern nahe der Verkaufsrakete; ist kein Platz, gibt es keinen Fehler und die alte Lieferrakete bleibt. Sichtbar erst, wenn der Planet komplett sauber ist (vorher gibt es keine Lieferungen). Ablauf 30 s: Anflug, Triebwerke schwenken nach unten, Landung, Rampe auf, Kisten raus, Rampe zu, Abheben auf 14 m, Weiterflug. Nur Darstellung.
- 11.11.: Neue Modelle `lieferschiff` und `landeplatz`, Händlerschiff (Besucher) neu gestaltet – alle in `unity/Modelle_Quelle/lunar_models.py`, als OBJ in Resources. OBJ hat keine Drehpunkte, deshalb setzt der Code die Drehpunkte der beweglichen Teile selbst.
- 11.11. (Fabian): Landeplatz von Anfang an sichtbar (nicht erst beim Terraforming). Alle Schiffe landen dort, immer eins nach dem anderen (bis 4 warten): Lieferschiff bringt Spezialgüter (Upgrades, Schild, Abwehr, Terraforming), Lieferschiff holt den Zuschuss ab (Kisten rein), Händlerschiff landet kurz bei einer neuen Bestellung, Händlerschiff holt eine fertige Bestellung ab (Crew trägt die Kisten vom Produktlager zum Landeplatz). Mit Landeplatz schweben keine Besucherschiffe mehr über dem Bestelllager. Nur live, nicht nach Offline-Zeit.
- 11.11. (Fabian): Schiffe schweben nie. Der Landeplatz (9 × 9 m) ist immer im Plan: passt er nicht in die Basis, wird die Basis am Rand um ihn herum größer – nur über normale Parzellen, nichts anderes wird verschoben. Die neuen Basisparzellen sind sauber; Flaggen, Kristalle, Bohrtürme und Außenposten darauf ziehen zur nächsten freien Parzelle. Die Basisprüfung meldet einen Fehler, falls doch kein Platz ist. Was offline passiert ist (Bestellung abgeholt, Lieferung, neue Bestellung), fliegt beim Start sichtbar an – je Art ein Schiff, nacheinander.
- 11.11. (Fabian): Ampel im Endausbau – alle 18 Planeten mit `maxout` + 1 h Simulation geprüft, danach überall grün. Gefundene Ursachen: (1) Produktlager → Rakete fuhr nur Achtel-Pakete (69/s) – jetzt volle Pakete (535/s); (2) Staubpresse staute, weil die Schmelze nur ~5/s verarbeitet – überschüssige Bricks gehen ins Produktlager; (3) Export-Frachter gehört zum kompletten Ausbau. Meldungen, gegen die kein Upgrade mehr hilft (Band auf voller Leistung, Bohrtürme fördern auf Vorrat, Entladeanlage am Bandlimit), sind dann grün statt gelb. Wartung mit Werkstatt und Bohrturm-Störungen mit Technikern sind grün (wird automatisch erledigt).
- 11.11. (Fabian): Bandenden liegen immer mindestens 0,35 m innerhalb des Plattformrands (Prüfung `DevBeltEnds` über alle 49 Layouts: 441 Bänder, 0 Abweichungen). Vorher lag der Anfang des Bandes an der Entladeanlage auf allen Layouts 0,2 m außerhalb.
- 11.11. (Fabian, Screenshots): Die sichtbaren Anschlussrahmen/Übergabesäulen standen bei Tanks und Rakete teils neben der Plattform, weil die Bandwand am Plattformrand liegt. Jetzt rückt jeder Rahmen so weit nach innen, dass er ganz auf der Plattform steht (Rahmen ragt 0,45 m nach außen, Plattform = Grundkreis − 5 cm); die Basisprüfung meldet einen Fehler, falls nicht.
- 11.11. (Fabian): Die grünen Bodenflecken des Terraformings sind unbeleuchtet und ließen den ganzen Planeten grün leuchten – im vollen Terraforming (Wald) entfallen sie, vorher liegen sie nur um die Basis. Moos, Gras, Büsche und Bäume bleiben über den ganzen Planeten.
- 11.11. (Fabian): Rohstoffe auf den Bändern sind echte Gegenstände statt einer grauen Kiste mit Inhalt: Staubhaufen, Schrottbündel, Kristallgruppe, Schlammklumpen, Strahlenerz-Brocken (`item_*.obj`, Vorrang vor `ware_*`).
- 11.11. (Fabian): Vorgeschlagene Fahnentexte werden in der eingestellten Sprache angezeigt (gespeichert bleibt der deutsche Text); eigene Texte bleiben, wie sie getippt wurden.
- 11.11. (Fabian): Feedback im Browser über ein Google-Formular (Daumen, Kommentar, Build/Gerät/Sprache). Knopf „Feedback“ im Kopf der Spielseite, am Handy ein kleiner Knopf am rechten Rand. Ohne eingetragene Formular-Adresse bleibt er unsichtbar.
- Feedback-Formular (Google Form) hat nur zwei Felder (Bewertung, Kommentar); Build, Gerät und Sprache werden deshalb in eckigen Klammern an den Kommentar angehängt.
- 11.11.: Browser-Build mit Code-Optimierung „DiskSize“ statt „BuildTimes“ und Modell-Kompression „Low“ (Mesh-Daten 28 → 15 MB, Download 28,3 → 27,0 MB). Bilder der Webseite ab dem dritten laden erst beim Scrollen. Cache-Parameter der Spieldateien folgt jetzt dem Build (vorher fest ?v=67).
- 11.11.: Unity-Spieldateien kommen zuerst von jsDelivr (Commit-fest über CDN_REV in play-unity/index.html), Ausweichweg GitHub Pages nach Fehler oder 5 s. Grund: GitHub Pages lieferte zeitweise nur ~30 KB/s, jsDelivr 12 MB in 3 s.
- 11.11.: Spieldaten nur noch als WebGL-GitHub.data.part0–2 (je ≤ 8 MB, `split -b 8000000 -d -a 1`), weil jsDelivr große Dateien ablehnt; die Seite setzt sie als Blob zusammen. Bilder der Webseite kommen ebenfalls über jsDelivr (Ausweichweg: GitHub). Neuer Build veröffentlichen = 1) Build-Dateien + Teile committen, 2) CDN_REV in play-unity/index.html (und Bild-Commit in site/page.html bei neuen Bildern) auf diesen Commit setzen, TOTAL anpassen, committen.
- 11.11.: Spielseite (Feedback-Fenster, Knöpfe, Ladetext, Fußzeile) zweisprachig; sie folgt der Spielsprache über window.lcSetLang (LcPage.jslib, aufgerufen aus Loc.Init/Loc.Set), vorher der Browsersprache. Die Formularfragen bleiben deutsch – Spieler sehen nur das eigene Fenster.
- 11.11.: Webseite zweisprachig mit DE/EN-Knopf oben rechts. Quelle bleibt deutsch (site/page.html); englische Texte in site/en.py, eingebaut mit `python tools/site_i18n.py`, danach standalone.py. Start: gespeicherte Wahl, sonst Browsersprache. Die Wahl (localStorage lc-site-lang) gilt auch für die Spielseite, bis das Spiel seine Sprache meldet.
- 11.11.: Fertiges Planetenzeichen bleibt nicht mehr auf dem Boden: nach der Puzzle-Animation 6 s sichtbar, dann 6 s Ausblenden. „Hinsehen“ im Geheimnis zeigt es erneut kurz (GlyphFlash). Alter Zustand über PlanetData.GlyphOnSurface.
- 11.11. (Fabian): weniger Sammel-Systeme. Planetenziele (21 je Planet) → 10 Medaillen-Schritte je Planet (Bronze: 10 Parzellen, 25/50/80/100 %; Silber: Truhen, Puzzle; Gold: Sterne, Funde, Wald), gleiche Gesamtbelohnung (123 × 250 × Schwierigkeit), neues Feld msDone (pgDone bleibt für alte Stände). Erfolge stehen im Medaillenbuch und zählen als Medaillen (Zähler Planeten-Stufen + Erfolgs-Stufen, max. 144). Tagesaufträge, ein Bonus-Auftrag (statt drei Herausforderungen) und der Werksauftrag stehen in einer Liste „Aufträge“.
- 12.11. (Fabian): Tutorial im eigenen Übungsstand (Schlüssel „-tut“, Game.Tutorial.cs). 11 Schritte auf 20 Mond-Parzellen (nur diese sind putzbar), Ereignisse/Meteoriten/Truhen/Geheimnis/Besucher/Funde/Bonus-Aufträge/Erfolge ruhen. Ende: Komet (Riesenmeteor-Animation, 12 s), danach echter Spielstand. Pflicht beim ersten Mal für neue Spieler (kein echter Spielstand vorhanden), danach in den Einstellungen überspringbar oder wiederholbar. Neue Spieler: Hauptziele 1–7 gelten als erledigt, Belohnungen (170 Cr) als Startgeld.
- 12.11.: „Jetzt abholen“ steht ganz oben im Ziele-Fenster (Hauptziel, Tagesaufträge, Hard-Ziele, Medaillen-Schritte, Hinweis auf Erfolge) und im Medaillenbuch (Erfolge); fertige Besucher-Bestellungen stehen zuerst.
- 13.11. (Fabian): Landeplatz ist jetzt eine U-förmige Landebahn im selben 9×9-Feld (kein Umbau des Plans). Landen auf dem Schenkel rechts vom Blick nach außen, Halt am Scheitel (Be-/Entladen), Start mit Boost-Flamme auf dem anderen Schenkel, Steigflug von der Basis weg. Schiffsmodelle um 180° gedreht (zeigten rückwärts); Drehpunkte von Rampe/Ladung/Düsen gespiegelt.
- 13.11. (Fabian): Landebahn-Feld 13 × 13 m (PAD_H 6). Passt fast nie mehr in die Basis, darum wächst die Basis am Rand um die Bahn (neue Basisparzellen, nichts wird verschoben). Offenes Ende zeigt zur neuen Fläche (Mittel der Wachstumszellen), am Raster ausgerichtet. Schiffe 20 % größer als auf der 9-m-Bahn.
- 13.11.: Richtung der U-Landebahn: von 4 Rasterrichtungen die mit freiester Schneise (40 m × 8 m, keine Gebäude/Außenlager-Plätze), bei Gleichstand zur neuen Basisfläche (Game.RunwayDir). Steiler Steigflug (5 m/s ab dem Abheben) und steilerer Anflug. Prüfung Game.DevRunwayCheck: 49/49 frei, engste Schneise 15 m (Mond, Raumhafen – Schiff dort schon ~8 m hoch).
- 13.11.: iPhone-Build hängt an (AcceptExternalModificationsToPlayer), wenn Builds/iOS/Unity-iPhone.xcodeproj schon existiert – Xcode verliert das Projekt sonst aus „Zuletzt geöffnet“.
- 13.11. (Fabian): Landebahn liegt auf dem Boden – jedes Stück folgt Rundung und Gelände (Höhe und Neigung je Stück), kurzer Unterbau 0,6 m; Schiffe rollen auf derselben Fläche (RwWorld über pd.Height).
- 13.11. (Fabian): Tutorial mit 8 statt 20 Übungsparzellen; nur diese leuchten (andere Ränder bleiben dunkel). Der nächste Knopf leuchtet pulsierend (Behälter, Rakete, untere Leiste, Ziele, Karte und im Fenster die passende Zeile/Karte bzw. „Abholen“).
- 02.12. (Fabian): Nur ein eigenes, steuerbares Fahrzeug (Putzflitzer) statt alle Fahrzeuge anklickbar; Stärke kommt aus den Handgerät-Upgrades (×1,6 Radius, ×2,4 Kraft), Position je Planet in `PlanetSave.car` (leer = neben dem Parkplatz), Hinweis einmalig (`drvSeen`).
- 02.12. (Fabian): Putzflitzer-Steuerung bildschirmbezogen (Stick-Richtung = Fahrtrichtung) statt Gas/Lenken; Kamera fährt mit, dreht aber nicht – so bleibt „oben“ immer oben.
- 02.12. (Fabian): Putzflitzer-Upgrades sind lokal (jeder Planet neu), ohne Warenbedarf; der Putzgleiter ist ein Upgrade (Basisstufe 4) und ersetzt auf diesem Planeten den Flitzer – kein zweites Fahrzeug.
- 02.12. (Fabian): Erste TestFlight-Version mit echten Käufen, Game Center und iPad. Käufe direkt über StoreKit statt Unity IAP (keine Unity-Dienste, keine Datensammlung). Öffentliche Kontakt-E-Mail = Fabians normale Adresse. „Mit Apple anmelden“ entfällt.
- 02.12. (Fabian): Ab TestFlight Version 1.0, Build-Nummern neu ab 0.1 (0.1, 0.2, … – IosBuild.NextBuild). TestFlight-Gruppen: „Team“ (intern, automatisch) und „Freunde“ (extern, Hendrik; jeder neue Build muss dort zur Beta-Prüfung).
- 02.12. (Fabian): „Gespann“ = Begleitflotte (bis 4 Fahrzeuge neben dem Flitzer, 2 links/2 rechts versetzt) **und** der Flitzer selbst wächst/wird edler mit der Ausbaustufe – beides kombiniert.
- 02.12.: Bosse für alle 18 Planeten statt nur Mars. Modelle aus den Konzeptbildern (`bosse.py export_obj`, ~20–40 k Dreiecke), Farben im Materialnamen (`B_rrggbb_Leuchten_Glanz`, LcKit.Remap). Nur der Rostgolem hat bewegliche Glieder.
- 02.12. (Fabian): Boss-Belohnung als 6 Kisten am Boden (4 × Credits, 2 × Kristalle), eingesammelt durch Drüberfahren oder Wischen; Kisten bleiben gespeichert (`MonSave.loot`). Boss-Leben 6 000–24 300 (vorher 2 400 – zu schnell besiegt).
- 02.12. (Fabian): Güterbahn statt (unsichtbarer) Pipeline – ein gerades Gleis je Außenlager zu einem Umschlaglager knapp außerhalb der Gebäude. Reine Darstellung, Fördermenge unverändert.
- 02.12.: Beim Anhängen an ein vorhandenes Xcode-Projekt fehlten StoreKit/GameKit in der Linkphase (nur Dateireferenz) – Nachbearbeitung entfernt und trägt sie neu ein; Menü „iPhone: vorhandenes Xcode-Projekt nachbearbeiten“.
- 03.12. (Fabian): Beim Fahren wird die Oberfläche ausgeblendet (Hüllen mit CanvasGroup, Reihenfolge bleibt), Lenkkreuz mittig unten; Behälter, Aussteigen und Meldungen bleiben.
- 03.12. (Fabian): 3. Stern „alle Teile schnell“ – Limit 60 min × (Parzellen/642)^0,6, mind. 60 min, auf 5 min gerundet (Mars 1 h … Poltergeist 7 h 20); Uhr läuft erst ab dem ersten Teil, nur auf dem Planeten, nicht offline.
- 03.12.: Bonus-Auftrag „Sternenstaub-Jagd“ zählte Meteoriteneinschläge (Zufall) – ersetzt durch „Flitzer-Tour“ (neues Feld `stats.driveCells`). „Blitzputz“ höchstens 60 % der noch schmutzigen Parzellen; Aufträge mit `ok`-Bedingung.
- 03.12. (Fabian): Shop mit 5 Preisstufen; Geld-Pakete jetzt erlaubt (frühere Regel „keine Geld-Pakete“ aufgehoben), aber an die eigenen Einnahmen gekoppelt, damit sie fair bleiben. Nicht im Hard Mode.
- 03.12. (Fabian): Neuigkeiten-Briefumschlag in den Einstellungen (`Game.News.cs`, bei jedem Update ersetzen), roter Punkt am Zahnrad bis gelesen.
- 03.12.: Apple-Schnittstellen (`DllImport __Internal`) im Editor abgeschaltet (`!UNITY_EDITOR`) – warfen bei jedem Start eine Exception.
- 03.12. (Fabian): Squad wird geschenkt – Zentrale ab Basisstufe 3 gratis, je Basisstufe eine Einheit (`PlanetSave.sqFree`), Einsatz startet automatisch. Kaufen bleibt möglich (bis 4).
- 03.12.: Bosse ohne Gelenke werden per CPU-Verformung animiert (Sinus nach Höhe, Atmen); Rostgolem behält seine Gelenke.
- 03.12.: Inhaltsrechte, Altersfreigabe und Datenschutz-Fragebogen in App Store Connect sind Erklärungen von Fabian – nicht von Claude ausgefüllt.
- 03.12. (Fabian): Skins für alle Fahrzeuge als Käufe (Chrom, Neon, Lava, Polarlicht; Gold schon da; Paket „Alle Skins“), je 15 s Vorschau; Flitzer-Farbe kostenlos (8 Farben oder automatisch je Stufe). Skin wirkt nur aufs Akzent-Material der Fahrzeuge (`LcKit.skinCtx`), Gebäude bleiben.
- 03.12. (Fabian): Putzflitzer-Upgrades global statt je Planet (Übernahme: höchste Stufe aller Planeten), deutlich teurer, jede Stufe mit eigenem sichtbaren Bauteil.
- 03.12. (Fabian): Gründer-Paket enthält den exklusiven Skin „Gründer-Flotte“ (`skin_founder`, nicht in „Alle Skins“), wird beim Kauf angelegt und ist Standard für Gründer.
- 03.12.: Drehteile (Räder, Rotoren, Werkzeug) werden in die Mitte ihrer Form gesetzt, wenn der Drehpunkt mehr als 12 % daneben liegt.
- 03.12. (Fabian): Gleiter entfernt – letzte Flitzer-Stufe ist das fahrende Putzmobil XL (gleicher Upgrade-Schlüssel cfly, kein Spielstand geht verloren).
- 03.12. (Fabian): Bosse und Fahrzeuge sollen künftig in Blender gebaut werden (Skripte in Modelle_Quelle/blender, Unity startet Blender per Menü, Export FBX mit Animationen).
- 03.12.: Blender-Bosse als FBX mit Skelett, Animation „Legacy“ (einfach, kein Animator-Controller nötig); Export mit bake_space_transform, sonst überschreibt die Animation die Achsen-Umrechnung. Alte OBJ-Bosse bleiben als Rückfall.
- 03.12. (Fabian): Bohrtürme liefern per Güterzug an ein zentrales Endlager (Ringbahn um die Basis); Kauf einmal je Planet, danach holen Fahrzeuge/Drohnen bei Bohrtürmen nichts mehr ab. Außenlager behalten ihre eigene Bahn.
- 03.12. (Fabian): Begleitfahrzeuge entfernt; das Upgrade ctrail bleibt als „Seitenbürsten“ (+10 % Putzbreite je Stufe), damit gekaufte Stufen nicht verfallen.\n
- 04.12. (Fabian): Schwebebahn verworfen → Erzkanonen + Fangtrichter. Bohrtürme nur auf festen Bohrplätzen gleichen Abstands; Außenlager bleiben Abladestelle und schießen ebenfalls per Erzkanone.
- 04.12. (Fabian): Putzflitzer wird ab Basisstufe 3 für 2.500 Cr freigeschaltet (Upgrade `car`); alte Stände mit Fahrstrecke, Flitzer-Upgrades oder fertigem Planeten behalten ihn. Flitzer-Saugkraft hängt nicht mehr an Handgerät/Turbo/Talenten/Werkstatt (DRIVE_PF 3→5). Medaillen-Schritte und Erfolge × EarlyF (Stufe 1: 25 %, ab Stufe 5 bzw. nach dem ersten fertigen Planeten: 100 %).
- 04.12.: Unity Engine Diagnostics/Analytics aus – die App erfasst keine Daten (App-Datenschutz: „Keine Daten erfasst“).
- 04.12. (Fabian): China (Festland) aus der Verfügbarkeit genommen (Sicherheitsbewertung/KI-Erklärung/Spiele-Lizenz nicht machbar). Branch update-0.5 nach main übernommen.
- 04.12. (Fabian): App wird nicht veröffentlicht. App Store Connect aufgeräumt; das Spiel gibt es nur noch als Privatversion (per Xcode aufs iPhone) und als Web-Version auf GitHub Pages – beide ohne Käufe, Shop kostenlos.

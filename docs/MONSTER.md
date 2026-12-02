# Planetenmonster und Einsatz-Squad (Plan, Stand 02.12.2026)

Wunsch von Fabian (02.12.): Planetengefahren als Monster, die ein Squad aus Panzer, Helikopter und Jet besiegt.
Entschieden: **Comic-Stil passend zum Putz-Thema** – Monster aus Schrott und Dreck, das Squad löst sie mit Wasser auf.

## Ablauf
- Ab **Basisstufe 3** taucht auf Planeten mit Monster eines auf (Phase 1: nur Mars, „Rostgolem“).
- Erstes Monster nach 10 min Spielzeit auf dem Planeten, danach alle 3 h. Timer laufen **nur live auf dem aktiven Planeten**
  (offline und auf anderen Planeten ruht alles – bewusste Ausnahme, damit man nicht zu einer verwüsteten Basis zurückkommt).
- Das Monster stapft mit 0,55 m/s zur Basis und bleibt 22 m davor stehen. Es verschmutzt alle 5 s eine Parzelle (wütend: alle 3 s).
- Näher als 40 m: Basis läuft mit 80 % (Faktor `MonF` im Planetenschritt).
- Unter 50 % Leben wird es **wütend**: wirft Schrott (3 Parzellen), schlägt 1,6× so stark.
- Unbesiegt zieht es nach 30 min weiter (nicht, solange das Squad kämpft).
- Besiegt: 6 Beutekisten am Boden (4 × Credits, zusammen 20 000 × Planetenfaktor, +25 % je Sieg, max. +200 %; 2 × Kristalle, zusammen 3 + 1 je Sieg, max. 8). Einsammeln: mit dem Flitzer drüberfahren oder wischen. Dazu ein **Trümmerfeld** (10 Parzellen).
- Der Boss bleibt 9 m vor dem äußersten Gebäude stehen (`MonStop`).

## Einsatzzentrale und Squad
- Einsatzzentrale: 12 000 Cr × Planetenfaktor, steht frei neben der Basis (wie Schild/Raketenbatterie, `FreeSpot`), kein Layout-Gebäude.
- Squad max. 4 Einheiten je Planet, Preis +35 % je weitere Einheit gleichen Typs:

| Einheit | Stufe | Leben | Strahl | Tempo | Reichweite | Besonderes |
|---|---|---|---|---|---|---|
| Wasserwerfer-Panzer | 3 | 160 | 30/s | 5 m/s | 9 m | Boden, Turm dreht sich |
| Sprüh-Helikopter | 4 | 110 | 16/s | 9 m/s | 8 m | fliegt (6 m), repariert Einheiten 6/s |
| Lösch-Jet | 5 | 90 | – | 24 m/s | 14 m | Wasserbombe 260 alle 10 s, fliegt (11 m) |

- Einsatz: „Los!“ schickt alle bereiten Einheiten. Leben 0 → zurück zur Zentrale, Reparatur 30 s. „Rückzug“ ruft alle zurück.
- Upgrades je Planet (Gruppe „Einsatz“): Hochdruckdüsen (Schaden ×1–3), Panzerung (Leben ×1–3), Turbinen (Tempo ×1–1,6).
- Leben: Mond 6 000, Mars 9 000, je Planet +10 % (bis 24 300); früher 2 400, 7 Schaden/s auf die nächste kämpfende Einheit. Zwei Panzer brauchen ohne Upgrades ca. 40 s.

## Phasen
1. **Phase 1 (fertig, Update 0.2):** Bosse auf allen 18 Planeten (Modelle aus `bosse.py`), Zentrale, alle drei Einheiten, Fenster, Warnleiste, Beutekisten.
2. Phase 2: weitere Monster (Europa Eiskrake, Titan Methanschleimer, Io Lavawurm), Medaille je Monster, Trophäe in der Basis.
3. Phase 3: Jet/Helikopter selbst steuern (Steuerung vom Putzflitzer), Spezialknöpfe (Jet-Angriff, Schutzschild).

## Dateien
- `Core/Game.Monster.cs` (Logik, Daten, Dev: `DevMonster`, `DevSquad`, `DevMonInfo`)
- `Gameplay/WorldView.Monster.cs` (Monster-Animation, Squad, Wasserstrahlen, Zentrale)
- `UI/Sheets.Squad.cs` (Fenster „squad“), Basis → Schutz → Planetenmonster, Warnleiste in `Hud.UpdateWarn`
- Modelle: `Modelle_Quelle/lunar_models.py` (`m_rostgolem`, `e_panzer`, `e_heli`, `e_jet`, `b_zentrale`) → `Resources/LC/Monster|Einsatz/*.obj`

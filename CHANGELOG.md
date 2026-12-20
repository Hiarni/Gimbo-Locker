<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="CHANGELOG.en.md">English</a>

<img src="docs/icon.png" width="72" alt="Gimbo Locker">

# Änderungen

**Alle Neuerungen im Gimbo Locker, die neueste Version zuerst.**

[README](README.md)

</div>

## 1.2.2

- Läuft jetzt auf .NET 10: Die eingebaute .NET-Laufzeit bekommt wieder Sicherheitsupdates (.NET 8 wird seit November 2026 nicht mehr gepflegt). Die Programmdatei ist dazu fast 20 MB kleiner

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-de-3.svg" alt="3 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Updates-14B8A6?style=flat-square" alt="Updates"></picture> | Mit „Beim Programmstart automatisch sperren“ und „Nach Abschluss automatisch schließen“ kommt ein Update jetzt an: Die Prüfung läuft schon während der Sperre, und bei einem Update bleibt das Fenster offen |
| <picture><img src="https://img.shields.io/badge/Updates-14B8A6?style=flat-square" alt="Updates"></picture> | „Nach Updates suchen“ meldet sich bei hängender Verbindung nach spätestens 30 Sekunden statt bis zu 15 Minuten nichts zu zeigen |
| <picture><img src="https://img.shields.io/badge/Sicherheit-EF4444?style=flat-square" alt="Sicherheit"></picture> | Jedes Release prüft sich vor der Veröffentlichung selbst (Signaturprüfung, Kennwort-Übergabe, Autostart-Konto), und der Bau nutzt nur fest angeheftete Bausteine |

</details>

## 1.2.1

- Neues App-Icon ohne das kleine G: nur das Schloss auf der Stahl-Kachel, auch im Setup

## 1.2.0

- Updates direkt aus der App: Beim Start prüft Gimbo Locker GitHub auf eine neue Version, oben rechts erscheint dann **Update X.Y.Z**. Installiert wird nur ein Paket mit gültiger Gimbo-Signatur, passender Prüfsumme und Version; danach startet die App neu
- Im Infobereich-Menü neu: **Nach Updates suchen**

## 1.1.6

- Releases sind jetzt signiert: Die Prüfsummen (SHA-256) von Setup und ZIP stehen in den Release-Notizen und sind mit dem Gimbo-Schlüssel unterschrieben. Ein übernommenes GitHub-Konto allein kann so kein falsches Release als echt ausgeben

## 1.1.5

- „Mit Windows starten“ gilt jetzt je Windows-Konto: Zwei Konten auf einem PC überschreiben sich den Autostart nicht mehr. Den bisherigen Autostart übernimmt beim ersten Start das Konto, dem er gehört

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-de-3.svg" alt="3 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Laufwerke-0EA5E9?style=flat-square" alt="Laufwerke"></picture> | Lässt sich die Laufwerksliste nicht speichern (z. B. Datei schreibgeschützt), meldet das Protokoll den Fehler statt eines Absturzfensters |
| <picture><img src="https://img.shields.io/badge/Laufwerke-0EA5E9?style=flat-square" alt="Laufwerke"></picture> | Hinzufügen oder Entfernen während einer laufenden Aktion bittet kurz zu warten, statt eine Karte bei „Prüfe…“ hängen zu lassen |
| <picture><img src="https://img.shields.io/badge/Kleinigkeiten-64748B?style=flat-square" alt="Kleinigkeiten"></picture> | Sperren und Entsperren sind eine Viertelsekunde schneller fertig |

</details>

## 1.1.4

- Die Programmdatei heißt jetzt `GimboLocker.exe` statt `GIMBO-LOCKER.exe` (wie `GimboWall.exe`). Das Setup entfernt die alte Datei, und ein eingerichteter Autostart zeigt beim ersten Start automatisch auf die neue

## 1.1.3

- Sicherer mit Adminrechten: Gimbo Locker startet seine Hilfsprogramme nur noch aus dem Windows-Ordner, und den Autostart mit Adminrechten gibt es nur noch mit der installierten Version
- Entsperren klappt jetzt auch mit Umlauten und Sonderzeichen wie ä, ß oder ’ im Kennwort

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-de-8.svg" alt="8 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Sicherheit-EF4444?style=flat-square" alt="Sicherheit"></picture> | Eine gleichnamige fremde EXE neben Gimbo Locker (z. B. in „Downloads“) wird nicht mehr statt manage-bde, PowerShell oder schtasks mit Adminrechten gestartet |
| <picture><img src="https://img.shields.io/badge/Sicherheit-EF4444?style=flat-square" alt="Sicherheit"></picture> | „Mit Windows starten“ verweigert die portable EXE: aus einem frei beschreibbaren Ordner könnte sie jemand austauschen und bei jeder Anmeldung als Admin starten |
| <picture><img src="https://img.shields.io/badge/Entsperren-F59E0B?style=flat-square" alt="Entsperren"></picture> | Kennwörter mit Umlauten oder ’ kamen verfälscht an und galten immer als falsch |
| <picture><img src="https://img.shields.io/badge/Setup-10B981?style=flat-square" alt="Setup"></picture> | Autostart klappt auch, wenn der Pfad zur EXE Umlaute enthält (z. B. C:\Users\Jürgen) |
| <picture><img src="https://img.shields.io/badge/Status-3B82F6?style=flat-square" alt="Status"></picture> | Gesperrt oder entsperrt wird jetzt auf Windows in jeder Sprache erkannt, nicht nur auf Deutsch und Englisch |
| <picture><img src="https://img.shields.io/badge/Fenster-8B5CF6?style=flat-square" alt="Fenster"></picture> | Nach „Minimiert starten“ hat das Fenster beim Öffnen die richtige Höhe, keine abgeschnittene Laufwerkskarte mehr |
| <picture><img src="https://img.shields.io/badge/Entsperren-F59E0B?style=flat-square" alt="Entsperren"></picture> | Sperren und Entsperren laufen nicht mehr gleichzeitig (z. B. Startsperre und „Alle entsperren“ im Infobereich) |
| <picture><img src="https://img.shields.io/badge/Setup-10B981?style=flat-square" alt="Setup"></picture> | Das Setup installiert immer unter „Programme“ |

</details>

## 1.1.2

- Die portable Version kommt jetzt als ZIP wie bei Gimbo Wall: `Gimbo-Locker-v…-Portable-win-x64.zip` mit `GIMBO-LOCKER.exe` und der Lizenz

## 1.1.1

- Neu als Setup: installiert Gimbo Locker unter „Programme“ mit Startmenü-Eintrag, auf Wunsch Desktop-Verknüpfung, deinstallierbar unter „Apps“ (entfernt dabei auch die Autostart-Aufgabe)
- Die EXE ohne Installation heißt jetzt `Gimbo-Locker-v…-Portable-win-x64.exe`

## 1.1.0

- Laufwerke lassen sich jetzt auch entsperren: einzeln oder alle der Reihe nach, mit Abfrage des BitLocker-Kennworts im Stil der App
- Mit Windows starten: Aufgabe in der Aufgabenplanung startet Gimbo Locker bei der Anmeldung mit Adminrechten, ohne Rückfrage
- Symbol im Infobereich mit Menü (Öffnen, Alle sperren, Alle entsperren, Beenden), Schließen in den Infobereich und minimiert starten
- „Beim Start automatisch sperren“ heißt jetzt „Beim Programmstart automatisch sperren“
- Ein zweiter Start öffnet das schon laufende Fenster, statt Gimbo Locker doppelt zu starten

## 1.0.0

- Gimbo Locker gehört jetzt zur Gimbo-Familie: erste Version mit eigenem Repo, README und Changelog
- Neues App-Icon im Gimbo-Stil (Vorhängeschloss auf Stahlblau, kleines G) für EXE, Fenster, Taskleiste und den Kopf der App; kleine Größen pixelgenau
- BitLocker-Laufwerke eintragen, einzeln oder alle auf einmal sperren und die Sperre danach prüfen
- Auf Wunsch automatisch beim Start sperren und nach Abschluss selbst schließen (3 Sekunden bis 5 Minuten)

<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="CHANGELOG.en.md">English</a>

<img src="docs/icon.png" width="72" alt="Gimbo Locker">

# Änderungen

**Alle Neuerungen im Gimbo Locker, die neueste Version zuerst.**

[README](README.md)

</div>

## 1.4.0

- **Design wählbar:** Hell, Warm, Dunkel oder automatisch hell und dunkel wie Windows; wirkt sofort, auch in Karte, Menü und Meldungen
- **Warm** ist ein neues helles Design in Leinen und Braun, passend zu Gimbo Backup
- Dunkel bleibt die Vorgabe; umstellen lässt es sich unter „Einstellungen“, „Allgemein“

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-de-1.svg" alt="1 Fehlerbehebung – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Updates-3B82F6?style=flat-square" alt="Updates"></picture> | Scheitert ein Update, nennt die Meldung auch ein Laufwerk, das offen geblieben ist |

</details>

## 1.3.0

- Neue Oberfläche im Stil von Gimbo Bench: Übersicht mit Ring, eigene Seiten für **Protokoll** und **Einstellungen**
- Oberfläche auf **Deutsch und Englisch**, umschaltbar ohne Neustart
- Seitenleiste mit Beschriftung oder schmal nur mit Symbolen
- Am Symbol im Infobereich: Karte mit allen Laufwerken und ein neues Menü
- Benachrichtigungen, wenn das Fenster zu ist (abschaltbar)
- Automatisches Schließen, Sperren mehrerer Laufwerke und Updates lassen sich abbrechen
- Updates auf Wunsch nur von Hand; Neuerungen und Changelog stehen im Programm
- Das Fenster lässt sich maximieren und merkt sich Größe und Lage

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-de-12.svg" alt="12 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Laufwerke-0EA5E9?style=flat-square" alt="Laufwerke"></picture> | Die Auswahl unter „Laufwerk hinzufügen“ bleibt nach dem Aktualisieren stehen |
| <picture><img src="https://img.shields.io/badge/Laufwerke-0EA5E9?style=flat-square" alt="Laufwerke"></picture> | Ein Laufwerk ohne Kennwortschutz bekommt beim Entsperren eine eigene Meldung statt nur einer Nummer |
| <picture><img src="https://img.shields.io/badge/Laufwerke-0EA5E9?style=flat-square" alt="Laufwerke"></picture> | Gleich nach dem Start warten „Alle sperren“ und „Alle entsperren“ auf den geprüften Status |
| <picture><img src="https://img.shields.io/badge/Laufwerke-0EA5E9?style=flat-square" alt="Laufwerke"></picture> | „Alle sperren“ prüft vorher den Status und erwischt auch Laufwerke, die außerhalb des Programms entsperrt wurden |
| <picture><img src="https://img.shields.io/badge/Laufwerke-0EA5E9?style=flat-square" alt="Laufwerke"></picture> | Ein abgezogenes Laufwerk gilt beim Sperren nicht mehr als Fehler |
| <picture><img src="https://img.shields.io/badge/Laufwerke-0EA5E9?style=flat-square" alt="Laufwerke"></picture> | Antwortet Windows nicht, endet das Warten nach zwei Minuten mit einer Meldung |
| <picture><img src="https://img.shields.io/badge/Fenster-8B5CF6?style=flat-square" alt="Fenster"></picture> | Automatisches Schließen bricht auch ab, wenn nur eine Rückfrage offen ist |
| <picture><img src="https://img.shields.io/badge/Autostart-F59E0B?style=flat-square" alt="Autostart"></picture> | Scheitert das Einrichten, steht der Grund im Protokoll statt einer Erfolgsmeldung |
| <picture><img src="https://img.shields.io/badge/Einstellungen-10B981?style=flat-square" alt="Einstellungen"></picture> | Eine beschädigte Einstellungs- oder Laufwerksdatei bleibt als Kopie erhalten |
| <picture><img src="https://img.shields.io/badge/Updates-3B82F6?style=flat-square" alt="Updates"></picture> | Startet die neue portable Version nicht, kommt die alte zurück |
| <picture><img src="https://img.shields.io/badge/Sicherheit-EF4444?style=flat-square" alt="Sicherheit"></picture> | Die installierte Version aktualisiert sich über das signierte Setup; ihre Programmdateien liegen alle im geschützten Programmordner |
| <picture><img src="https://img.shields.io/badge/Sicherheit-EF4444?style=flat-square" alt="Sicherheit"></picture> | PowerShell lädt nur noch Module von Windows; ein fremdes Programm kann sich darüber keine Adminrechte mehr verschaffen |

</details>

## 1.2.3

- Gesperrte BitLocker-Laufwerke erscheinen in der Auswahl und lassen sich hinzufügen und gleich entsperren

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-de-2.svg" alt="2 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Fenster-8B5CF6?style=flat-square" alt="Fenster"></picture> | Automatisches Schließen bricht ab, wenn währenddessen eine neue Aktion startet, etwa die Kennworteingabe |
| <picture><img src="https://img.shields.io/badge/Setup-10B981?style=flat-square" alt="Setup"></picture> | Das Setup wird immer mit derselben Inno-Setup-Version gebaut |

</details>

## 1.2.2

- Läuft auf .NET 10 und bekommt damit wieder Sicherheitsupdates; die Programmdatei ist fast 20 MB kleiner

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-de-3.svg" alt="3 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Updates-14B8A6?style=flat-square" alt="Updates"></picture> | Mit Startsperre und automatischem Schließen kommt ein Update jetzt an, das Fenster bleibt dann offen |
| <picture><img src="https://img.shields.io/badge/Updates-14B8A6?style=flat-square" alt="Updates"></picture> | „Nach Updates suchen“ meldet sich nach spätestens 30 Sekunden |
| <picture><img src="https://img.shields.io/badge/Sicherheit-EF4444?style=flat-square" alt="Sicherheit"></picture> | Jedes Release prüft sich vor der Veröffentlichung selbst, der Bau nutzt nur fest angeheftete Bausteine |

</details>

## 1.2.1

- App-Icon ohne das kleine G

## 1.2.0

- Updates direkt aus der App, installiert nur mit gültiger Gimbo-Signatur
- Im Infobereich-Menü: **Nach Updates suchen**

## 1.1.6

- Releases sind signiert: Die Prüfsummen von Setup und ZIP sind mit dem Gimbo-Schlüssel unterschrieben

## 1.1.5

- „Mit Windows starten“ gilt je Windows-Konto, ein vorhandener Autostart wird übernommen

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-de-3.svg" alt="3 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Laufwerke-0EA5E9?style=flat-square" alt="Laufwerke"></picture> | Kann die Laufwerksliste nicht gespeichert werden, meldet das Protokoll den Fehler statt abzustürzen |
| <picture><img src="https://img.shields.io/badge/Laufwerke-0EA5E9?style=flat-square" alt="Laufwerke"></picture> | Hinzufügen oder Entfernen während einer Aktion lässt keine Karte mehr bei „Prüfe…“ hängen |
| <picture><img src="https://img.shields.io/badge/Kleinigkeiten-64748B?style=flat-square" alt="Kleinigkeiten"></picture> | Sperren und Entsperren sind etwas schneller fertig |

</details>

## 1.1.4

- Die Programmdatei heißt jetzt `GimboLocker.exe`, Setup und Autostart stellen selbst um

## 1.1.3

- Hilfsprogramme nur noch aus dem Windows-Ordner, Autostart mit Adminrechten nur mit dem Setup
- Entsperren klappt auch mit Umlauten und ’ im Kennwort

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/Gimbo-Locker@main/docs/badges/fix-de-8.svg" alt="8 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Sicherheit-EF4444?style=flat-square" alt="Sicherheit"></picture> | Eine gleichnamige fremde EXE neben Gimbo Locker wird nicht mehr mit Adminrechten gestartet |
| <picture><img src="https://img.shields.io/badge/Sicherheit-EF4444?style=flat-square" alt="Sicherheit"></picture> | Die portable EXE richtet keinen Autostart mit Adminrechten mehr ein |
| <picture><img src="https://img.shields.io/badge/Entsperren-F59E0B?style=flat-square" alt="Entsperren"></picture> | Kennwörter mit Umlauten oder ’ werden richtig übergeben |
| <picture><img src="https://img.shields.io/badge/Setup-10B981?style=flat-square" alt="Setup"></picture> | Autostart klappt auch mit Umlauten im Pfad |
| <picture><img src="https://img.shields.io/badge/Status-3B82F6?style=flat-square" alt="Status"></picture> | Der Zustand wird in jeder Windows-Sprache erkannt |
| <picture><img src="https://img.shields.io/badge/Fenster-8B5CF6?style=flat-square" alt="Fenster"></picture> | Nach „Minimiert starten“ öffnet das Fenster in der richtigen Höhe |
| <picture><img src="https://img.shields.io/badge/Entsperren-F59E0B?style=flat-square" alt="Entsperren"></picture> | Sperren und Entsperren laufen nie gleichzeitig |
| <picture><img src="https://img.shields.io/badge/Setup-10B981?style=flat-square" alt="Setup"></picture> | Das Setup installiert immer unter „Programme“ |

</details>

## 1.1.2

- Die portable Version kommt als ZIP

## 1.1.1

- Neu: Setup mit Startmenü-Eintrag, deinstallierbar unter „Apps“

## 1.1.0

- Laufwerke entsperren: einzeln oder alle der Reihe nach
- Mit Windows starten, mit Adminrechten und ohne Rückfrage
- Symbol im Infobereich, Schließen in den Infobereich, minimiert starten
- Ein zweiter Start öffnet das laufende Fenster

## 1.0.0

- Erste Version in der Gimbo-Familie, mit eigenem Icon
- BitLocker-Laufwerke eintragen, einzeln oder alle sperren, die Sperre wird geprüft
- Auf Wunsch beim Start sperren und danach selbst schließen

<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="README.en.md">English</a>

<img src="docs/icon.png" width="112" alt="Gimbo Locker">

# Gimbo Locker

**BitLocker-Laufwerke mit einem Klick sperren und entsperren.**

Laufwerke einmal eintragen · einzeln oder alle sperren und entsperren · Autostart mit Adminrechten · Infobereich · signierte Updates

![Version](https://img.shields.io/github/v/release/Hiarni/Gimbo-Locker?label=Version&color=5b6cff)
![Windows](https://img.shields.io/badge/Windows-10%2F11-0078d4?logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHZpZXdCb3g9JzAgMCAyNCAyNCcgZmlsbD0nd2hpdGUnPjxwYXRoIGQ9J00zIDNoMThhMSAxIDAgMCAxIDEgMXYxMmExIDEgMCAwIDEtMSAxaC03djJoM3YySDd2LTJoM3YtMkgzYTEgMSAwIDAgMS0xLTFWNGExIDEgMCAwIDEgMS0xem0xIDJ2MTBoMTZWNXonLz48L3N2Zz4%3D&logoColor=white)
![.NET](https://img.shields.io/badge/.NET_10-WPF-512bd4?logo=dotnet&logoColor=white)
![Lizenz](https://img.shields.io/badge/Lizenz-MIT-f5a623)

[**Herunterladen**](../../releases/latest) · [**Alle Versionen**](../../releases) · [**Änderungen**](CHANGELOG.md)

<sub>Windows 10/11 (64 Bit) · Setup oder portable ZIP · nutzt <code>manage-bde</code> und die BitLocker-Schnittstelle von Windows · braucht Administratorrechte · Deutsch und Englisch · hell, warm und dunkel</sub>

</div>

![Gimbo Locker mit drei verwalteten Laufwerken](docs/screenshots/de/laufwerke.png)

<table>
<tr>
<td><img src="docs/screenshots/de/einstellungen.png" alt="Einstellungen"></td>
<td><img src="docs/screenshots/de/karte.png" alt="Karte im Infobereich"></td>
</tr>
<tr>
<td><img src="docs/screenshots/de/laufwerke-warm.png" alt="Design Warm"></td>
<td><img src="docs/screenshots/de/laufwerke-hell.png" alt="Design Hell"></td>
</tr>
</table>

<details>
<summary><b>Weitere Ansichten</b></summary>

<table>
<tr>
<td><img src="docs/screenshots/de/protokoll.png" alt="Protokoll"></td>
<td><img src="docs/screenshots/de/update.png" alt="Update-Seite mit Neuerungen und Changelog"></td>
<td><img src="docs/screenshots/de/seitenleiste-schmal.png" alt="Seitenleiste nur mit Symbolen"></td>
</tr>
<tr>
<td><img src="docs/screenshots/de/kennwort.png" alt="Kennwort-Abfrage beim Entsperren"></td>
<td><img src="docs/screenshots/de/menue.png" alt="Menü im Infobereich"></td>
<td><img src="docs/screenshots/de/meldung.png" alt="Benachrichtigung nach dem Sperren"></td>
</tr>
</table>

</details>

## Schnellstart

1. **Setup** (empfohlen) aus [Releases](../../releases/latest) ausführen, oder die **portable ZIP** entpacken und `GimboLocker.exe` starten.
   Das Setup legt einen Startmenü-Eintrag an, auf Wunsch auch ein Symbol auf dem Desktop; deinstalliert wird unter „Apps“.
2. Unter **Laufwerk hinzufügen** ein BitLocker-Laufwerk wählen und **Hinzufügen** drücken.
3. **Sperren** oder **Alle sperren**. Zum Öffnen **Entsperren** und das BitLocker-Kennwort eingeben.

> Bei einer SmartScreen-Warnung: *Weitere Informationen* → *Trotzdem ausführen*. Adminrechte sind nötig, weil Windows BitLocker-Laufwerke nur so sperren lässt.

## Funktionen

| Bereich | Was es tut |
|---|---|
| **Übersicht** | Ring und Liste zeigen, was gesperrt und was offen ist; **Aktualisieren** liest den Status neu |
| **Hinzufügen** | Auch schon gesperrte BitLocker-Laufwerke stehen zur Auswahl und lassen sich danach gleich entsperren |
| **Sperren** | Einzeln oder alle, bei mehreren abbrechbar; danach wird geprüft, ob das Laufwerk wirklich gesperrt ist. Nicht angeschlossene werden übersprungen |
| **Entsperren** | Einzeln oder alle, das Kennwort je Laufwerk der Reihe nach; war es falsch, wird noch einmal gefragt |
| **Automatik** | Beim Programmstart sperren, nach dem Sperren selbst schließen (3 Sekunden bis 5 Minuten, abbrechbar). Liegt ein Update bereit, bleibt das Programm offen |
| **Autostart** | Mit Windows starten, mit Adminrechten und ohne UAC-Abfrage, auf Wunsch minimiert |
| **Infobereich** | Klick zeigt eine Karte, in der sich alle Laufwerke sperren und entsperren lassen, Doppelklick das Fenster, Rechtsklick das Menü, auch mit **Nach Updates suchen**. Auf Wunsch legt Schließen das Programm in den Infobereich |
| **Benachrichtigungen** | Melden das Ergebnis, wenn das Fenster zu ist; abschaltbar |
| **Updates** | Prüft beim Start oder nur auf Knopfdruck, zeigt die Neuerungen und installiert erst nach deinem Ja, nur signierte Pakete. Das Changelog steht auch im Programm |
| **Protokoll** | Jede Aktion mit Uhrzeit, Fehler mit Grund, zum Kopieren |
| **Design** | Hell, Warm, Dunkel oder automatisch hell und dunkel wie Windows; wirkt sofort, auch in Karte, Menü und Meldungen. **Warm** ist ein helles Design in Leinen und Braun. Vorgabe ist Dunkel, umstellen lässt es sich unter **Einstellungen**, **Allgemein** |
| **Sprache** | Deutsch, Englisch oder wie Windows, umschaltbar ohne Neustart |
| **Seitenleiste** | Mit Beschriftung oder schmal nur mit Symbolen, umschaltbar mit dem kleinen Knopf unten in der Leiste |
| **Fenster** | Lässt sich maximieren und merkt sich Größe und Lage; ein zweiter Start holt das laufende Fenster nach vorn |

## Was geht und was nicht

- **Geht:** mit BitLocker verschlüsselte Daten- und Wechsellaufwerke, Entsperren mit Kennwort.
- **Geht nicht:** das Windows-Laufwerk (meist C:) im laufenden Betrieb, Entsperren mit Wiederherstellungsschlüssel oder Smartcard.
- **ForceDismount:** Gesperrt wird auch bei offenen Dateien. Vorher speichern, sonst gehen Änderungen verloren.
- **Autostart nur mit dem Setup:** Eine portable EXE in einem frei beschreibbaren Ordner könnte jemand austauschen und so Adminrechte bekommen.
  Der Autostart gilt für das Konto, mit dem die Adminrechte bestätigt werden.
- **Laufwerksliste und Einstellungen** liegen in `%APPDATA%\GimboLocker`. Die Deinstallation lässt sie stehen und entfernt die Autostart-Aufgabe.
  Ist eine der Dateien nicht lesbar, wird sie vor dem nächsten Speichern als `.bad` aufgehoben.

## Darauf ist Verlass

Gimbo Locker läuft mit Adminrechten und geht darum mit Kennwörtern und Updates vorsichtig um.

- **Kennwörter** gehen nicht über eine Befehlszeile und werden weder gespeichert noch protokolliert.
- **Sperren wird geprüft:** Als gesperrt gilt ein Laufwerk erst, wenn Windows es meldet.
- **Nur signierte Updates:** Stimmen Prüfsumme, Gimbo-Signatur oder Version nicht, bleibt alles, wie es war.
- **Hilfsprogramme** (`manage-bde`, PowerShell, Aufgabenplanung) laufen nur aus dem Windows-Ordner, PowerShell nur mit den Modulen von Windows.
- **Server:** Gimbo Locker spricht nur mit GitHub (`api.github.com` für die Update-Prüfung, `github.com` und `*.githubusercontent.com` für den Download). Kein Konto, keine Telemetrie.

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Locker"></p>

## Lizenz und Rechtliches

- **Lizenz:** [MIT](LICENSE), ohne Gewähr.
- **Fremdkomponenten:** Die EXE enthält die .NET-Laufzeit, WPF-UI und Fluent-Symbole (alle MIT, siehe [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)), das Setup ist mit [Inno Setup](https://jrsoftware.org/isinfo.php) gebaut; deren Bedingungen gelten zusätzlich. Nachgeladen wird nichts außer den eigenen Updates.
- **Nur mit Erlaubnis:** Nur Laufwerke sperren und entsperren, die dir gehören oder für die du die Erlaubnis hast.
- **Wiederherstellungsschlüssel:** Sicher aufbewahren. Gimbo Locker ersetzt kein vergessenes Kennwort.
- **Marken:** Microsoft, Windows und BitLocker sind Marken von Microsoft. Gimbo Locker steht in keiner Verbindung zu Microsoft.

## Bauen

```powershell
dotnet publish GimboLocker.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Benötigt das .NET 10 SDK (oder `BUILD-EXE.bat`). Das Setup braucht einen zweiten Publish ohne `IncludeNativeLibrariesForSelfExtract` nach `publish-setup`; dann baut es `ISCC /DAppVersion=<Version> GimboLocker.iss`, Releases baut der Workflow.

---

<div align="center"><sub>Entwickelt von <a href="https://github.com/Hiarni">Hiarni</a> · <a href="LICENSE">MIT-Lizenz</a></sub></div>

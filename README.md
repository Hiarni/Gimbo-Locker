<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="README.en.md">English</a>

<img src="docs/icon.png" width="112" alt="Gimbo Locker">

# Gimbo Locker

**BitLocker-Laufwerke mit einem Klick sperren und entsperren.**

Laufwerke einmal eintragen · einzeln oder alle sperren und entsperren · Autostart mit Adminrechten · Infobereich · signierte Updates

[Download](../../releases/latest) · [Schnellstart](#schnellstart) · [Funktionen](#funktionen) · [Häufige Fragen](#häufige-fragen) · [Änderungen](CHANGELOG.md)

<sub>Windows 10/11 (64 Bit) · Setup oder portable ZIP · nutzt <code>manage-bde</code> und die BitLocker-Schnittstelle von Windows · braucht Administratorrechte · Oberfläche Deutsch</sub>

</div>

![Gimbo Locker mit drei verwalteten Laufwerken](docs/screenshots/main.png)

## Schnellstart

1. **Setup** (empfohlen): `Gimbo-Locker-Setup-v….exe` aus [Releases](../../releases/latest) ausführen (Startmenü, auf Wunsch Desktop,
   deinstallierbar unter „Apps“). **Portabel**: `Gimbo-Locker-v…-Portable-win-x64.zip` entpacken und `GimboLocker.exe` starten.
2. Unter **Laufwerk hinzufügen** ein entsperrtes BitLocker-Laufwerk wählen und **Hinzufügen** drücken.
3. **Sperren** bei einem Laufwerk oder **Alle sperren**. Zum Öffnen **Entsperren** und das BitLocker-Kennwort eingeben.

> Zeigt Windows eine SmartScreen-Warnung: *Weitere Informationen* → *Trotzdem ausführen*. Die Abfrage nach Administratorrechten ist nötig,
> weil Windows BitLocker-Laufwerke nur so sperren lässt.
> Die Prüfsummen (SHA-256) beider Dateien stehen in den Release-Notizen. Seit 1.1.6 sind sie zusätzlich mit dem Gimbo-Schlüssel signiert;
> Gimbo Locker installiert nur Updates mit gültiger Signatur.

## Funktionen

| Bereich | Was es tut |
|---|---|
| **Laufwerke** | BitLocker-Laufwerke einmal eintragen, die Liste bleibt gespeichert. Oben die Zahl der verwalteten und der gesperrten Laufwerke, je Laufwerk der Zustand (Gesperrt, Entsperrt). **Aktualisieren** liest Auswahl und Zustand neu, **Entfernen** nimmt ein Laufwerk nur aus der Liste (es bleibt, wie es ist) |
| **Sperren** | Einzeln oder **Alle sperren**, nach einer Rückfrage. Sperrt mit `manage-bde -lock … -ForceDismount` und prüft danach, ob das Laufwerk wirklich gesperrt ist |
| **Entsperren** | Einzeln oder **Alle entsperren**: fragt der Reihe nach das Kennwort jedes gesperrten Laufwerks ab, bei falschem Kennwort erneut; **Abbrechen** beendet die Runde |
| **Automatik** | **Beim Programmstart automatisch sperren** (alle eingetragenen Laufwerke ohne Nachfrage) und **Nach Abschluss automatisch schließen** (nach 3 Sekunden bis 5 Minuten) |
| **Start mit Windows** | **Mit Windows starten (mit Adminrechten)** legt eine Aufgabe in der Aufgabenplanung an: Gimbo Locker startet bei der Anmeldung ohne Rückfrage der Benutzerkontensteuerung. Je Windows-Konto, nur mit dem Setup. Dazu **Minimiert starten** |
| **Infobereich** | **Beim Schließen in den Infobereich**: × blendet das Fenster nur aus. Ein Klick auf das Symbol öffnet es, sein Menü hat *Alle sperren*, *Alle entsperren*, *Nach Updates suchen* und *Beenden*. Ein zweiter Start holt das laufende Fenster nach vorn |
| **Updates** | Fragt beim Start GitHub nach einer neuen Version; dann steht oben rechts **Update X.Y.Z**. Ein Klick lädt die portable ZIP, prüft SHA-256-Prüfsumme, Gimbo-Signatur und Version, tauscht die EXE und startet neu. Von Hand über den Infobereich |
| **Protokoll** | Jede Aktion mit Uhrzeit im Systemprotokoll unten im Fenster, Fehler mit Grund |

## Darauf ist Verlass

- **Kennwörter bleiben im Programm:** Sie gehen nicht über eine Befehlszeile, werden nicht gespeichert und nicht protokolliert.
- **Sperren wird geprüft:** Erst wenn Windows das Laufwerk als gesperrt meldet, steht es als gesperrt in der Liste.
- **Nur signierte Updates:** Stimmen Prüfsumme, Signatur oder Version nicht, bleibt alles, wie es war.
- **Hilfsprogramme nur aus Windows:** `manage-bde`, PowerShell und die Aufgabenplanung laufen immer aus dem Windows-Ordner.
- **Kein Konto, keine Telemetrie.** Verbindungen gibt es nur zu GitHub (Update-Prüfung).

## Häufige Fragen

**Welche Laufwerke lassen sich sperren?**
Mit BitLocker verschlüsselte Daten- und Wechsellaufwerke. Das Windows-Laufwerk (meist C:) lässt sich im laufenden Betrieb nicht
sperren, die Sperre schlägt dann fehl und das Protokoll zeigt den Grund.

**Was bedeutet „ForceDismount“?**
Das Laufwerk wird auch dann gesperrt, wenn noch Programme darauf zugreifen. Offene Dateien vorher speichern, sonst gehen
ungespeicherte Änderungen verloren.

**Warum geht „Mit Windows starten“ nicht mit der portablen Version?**
Die Aufgabe startet die EXE bei jeder Anmeldung mit Adminrechten. Liegt sie in einem Ordner wie „Downloads“, dürfte jedes
Programm sie dort austauschen und so unbemerkt Adminrechte bekommen. Darum gibt es den Autostart nur mit dem Setup, das
Gimbo Locker fest unter „Programme“ installiert.

**Für welches Konto gilt der Autostart?**
Für das Konto, mit dem die Adminrechte bestätigt werden. An einem Standardkonto ist das das Admin-Konto, dessen Kennwort du in
der Abfrage eingibst.

**Wo liegen die Einstellungen?**
In `%APPDATA%\GimboLocker`: `volumes.json` (eingetragene Laufwerke) und `settings.json` (Schalter). Die Deinstallation lässt sie
stehen, entfernt aber die Autostart-Aufgabe.

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Locker"></p>

## Lizenz und Rechtliches

- **Lizenz:** Gimbo Locker steht unter der [MIT-Lizenz](LICENSE). Nutzen, ändern und weitergeben ist erlaubt, solange der Copyright-Hinweis erhalten bleibt. Die Software wird ohne Gewähr bereitgestellt.
- **Wiederherstellungsschlüssel:** Bewahre den BitLocker-Wiederherstellungsschlüssel jedes Laufwerks sicher auf. Gimbo Locker kann ein vergessenes Kennwort nicht ersetzen.
- **Datenschutz:** Keine Telemetrie, kein Konto. Das Programm verbindet sich nur mit GitHub (Update-Prüfung).
- **Marken:** Microsoft, Windows und BitLocker sind Marken der Microsoft-Unternehmensgruppe. Gimbo Locker steht in keiner Verbindung zu Microsoft.

## Bauen

```powershell
dotnet publish GimboLocker.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

Benötigt das .NET 10 SDK (oder `BUILD-EXE.bat` starten). Ergebnis: `publish\GimboLocker.exe`, eine einzelne EXE mit eingebautem .NET.
Das Setup entsteht mit [Inno Setup 6](https://jrsoftware.org/isinfo.php): `ISCC /DAppVersion=X.Y.Z GimboLocker.iss`. Releases baut der Workflow auf GitHub.

---

<div align="center"><sub>Entwickelt von <a href="https://github.com/Hiarni">Hiarni</a> · <a href="LICENSE">MIT-Lizenz</a></sub></div>

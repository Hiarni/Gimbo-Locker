<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="README.en.md">English</a>

<img src="docs/icon.png" width="112" alt="Gimbo Locker">

# Gimbo Locker

**BitLocker-Laufwerke mit einem Klick sperren und entsperren.**

Laufwerke einmal eintragen · einzeln oder alle sperren und entsperren · Status auf einen Blick · Autostart mit Adminrechten · Infobereich · signierte Updates · Protokoll

[Download](../../releases/latest) · [Bauen](#bauen) · [So gehts](#so-gehts) · [Häufige Fragen](#häufige-fragen) · [Änderungen](CHANGELOG.md)

<sub>Windows 10/11 (64 Bit) · Setup oder portable ZIP · nutzt <code>manage-bde</code> und die BitLocker-Schnittstelle von Windows · braucht Administratorrechte · Oberfläche Deutsch</sub>

</div>

![Gimbo Locker mit drei verwalteten Laufwerken](docs/screenshots/main.png)

## So gehts

1. Aus den [Releases](../../releases/latest) **`Gimbo-Locker-Setup-v….exe`** laden und installieren (Startmenü, auf Wunsch Desktop,
   deinstallierbar unter „Apps“) oder die **portable** `Gimbo-Locker-v…-Portable-win-x64.zip` entpacken und `GimboLocker.exe` ohne Installation starten.
   Gimbo Locker fragt nach Administratorrechten, ohne sie lässt sich kein Laufwerk sperren.
   Warnt Windows (SmartScreen): *Weitere Informationen › Trotzdem ausführen*.
   Die Prüfsummen (SHA-256) beider Dateien stehen in den Release-Notizen, seit 1.1.6 mit dem Gimbo-Schlüssel signiert.
2. Unter **Laufwerk hinzufügen** ein entsperrtes BitLocker-Laufwerk wählen und **Hinzufügen** drücken. Die Liste merkt sich das Programm.
   **Aktualisieren** liest die Laufwerksauswahl und den Status aller eingetragenen Laufwerke neu.
3. **Sperren** bei einem Laufwerk oder **Alle sperren** für alle eingetragenen. Gimbo Locker fragt vorher nach, sperrt mit
   `manage-bde -lock … -ForceDismount` und prüft danach, ob das Laufwerk wirklich gesperrt ist.
4. **Entsperren** bei einem gesperrten Laufwerk fragt nach dessen BitLocker-Kennwort. **Alle entsperren** fragt der Reihe nach
   für jedes gesperrte Laufwerk; **Abbrechen** beendet die Runde. Bei falschem Kennwort fragt es erneut.

Weitere Schalter:

- **Beim Programmstart automatisch sperren**: Jeder Start von Gimbo Locker sperrt alle eingetragenen Laufwerke ohne Nachfrage.
- **Nach Abschluss automatisch schließen**: Ist alles gesperrt, schließt sich das Fenster nach der gewählten Zeit (3 Sekunden bis 5 Minuten).
- **Mit Windows starten (mit Adminrechten)**: legt eine Aufgabe in der Aufgabenplanung an, die Gimbo Locker bei deiner Anmeldung
  mit Adminrechten startet, ohne Rückfrage der Benutzerkontensteuerung. Ausschalten entfernt die Aufgabe wieder. Nur mit der
  installierten Version (Setup). Gilt für das Konto, mit dem die Adminrechte bestätigt werden; an einem Standardkonto also für das
  Admin-Konto, dessen Kennwort du in der Abfrage eingibst.
- **Minimiert starten**: Das Fenster startet minimiert, mit „In den Infobereich“ gleich unsichtbar im Infobereich.
- **Beim Schließen in den Infobereich**: × und das automatische Schließen blenden das Fenster nur aus. Das Symbol im Infobereich
  öffnet es per Klick wieder; sein Menü hat *Alle sperren*, *Alle entsperren*, *Nach Updates suchen* und *Beenden*.

**Updates:** Beim Start fragt Gimbo Locker GitHub nach einer neuen Version. Gibt es eine, steht oben rechts **Update X.Y.Z**
und im Protokoll ein Hinweis. Ein Klick lädt die portable ZIP, prüft Prüfsumme (SHA-256), Gimbo-Signatur und Version, tauscht
die EXE und startet neu; passt etwas nicht, bleibt alles, wie es war. Von Hand: Infobereich → *Nach Updates suchen*.

## Häufige Fragen

**Warum braucht Gimbo Locker Administratorrechte?**
Windows lässt BitLocker-Laufwerke nur mit Adminrechten sperren und ihren Status lesen.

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

**Wo liegen die Einstellungen?**
In `%APPDATA%\GimboLocker`: `volumes.json` (eingetragene Laufwerke) und `settings.json` (Schalter); die Deinstallation lässt sie stehen, entfernt aber die Autostart-Aufgabe. „Entfernen“ nimmt ein Laufwerk
nur aus der Liste, es wird dabei nicht entsperrt.

## Bauen

1. [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) installieren.
2. `BUILD-EXE.bat` starten. Die fertige Datei liegt danach in `publish\GimboLocker.exe` (eine einzelne EXE, .NET ist eingebaut).
3. Das Setup entsteht mit [Inno Setup 6](https://jrsoftware.org/isinfo.php): `ISCC /DAppVersion=X.Y.Z GimboLocker.iss`. Releases baut der Workflow auf GitHub.

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Locker"></p>

## Lizenz und Rechtliches

- [MIT-Lizenz](LICENSE) © 2026 Hiarni.
- Bereitgestellt ohne Gewähr. Bewahre den BitLocker-Wiederherstellungsschlüssel jedes Laufwerks sicher auf.
- Microsoft, Windows und BitLocker sind Marken der Microsoft-Unternehmensgruppe. Gimbo Locker steht in keiner Verbindung zu Microsoft.

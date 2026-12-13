<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="README.en.md">English</a>

<img src="docs/icon.png" width="112" alt="Gimbo Locker">

# Gimbo Locker

**BitLocker-Laufwerke mit einem Klick wieder sperren.**

Laufwerke einmal eintragen · einzeln oder alle auf einmal sperren · Status auf einen Blick · auf Wunsch automatisch beim Start · Protokoll

[Download](../../releases/latest) · [Bauen](#bauen) · [So gehts](#so-gehts) · [Häufige Fragen](#häufige-fragen) · [Änderungen](CHANGELOG.md)

<sub>Windows 10/11 (64 Bit) · nutzt das Windows-Werkzeug <code>manage-bde</code> · braucht Administratorrechte · Oberfläche Deutsch</sub>

</div>

![Gimbo Locker mit drei verwalteten Laufwerken](docs/screenshots/main.png)

## So gehts

1. `Gimbo-Locker-v…-win-x64.exe` aus den [Releases](../../releases/latest) laden und starten (keine Installation nötig). Es fragt nach Administratorrechten, ohne sie lässt sich kein Laufwerk sperren.
2. Unter **Laufwerk hinzufügen** ein entsperrtes BitLocker-Laufwerk wählen und **Hinzufügen** drücken. Die Liste merkt sich das Programm.
3. **Sperren** bei einem Laufwerk oder **Alle sperren** für alle eingetragenen. Gimbo Locker fragt vorher nach, sperrt mit
   `manage-bde -lock … -ForceDismount` und prüft danach, ob das Laufwerk wirklich gesperrt ist.
4. Entsperren geht wie gewohnt über den Explorer (Doppelklick aufs Laufwerk, Kennwort oder Wiederherstellungsschlüssel).

Weitere Schalter:

- **Beim Start automatisch sperren**: Jeder Start sperrt alle eingetragenen Laufwerke ohne Nachfrage. Praktisch als Verknüpfung
  oder geplante Aufgabe, etwa beim Abmelden.
- **Nach Abschluss automatisch schließen**: Ist alles gesperrt, schließt sich das Fenster nach der gewählten Zeit (3 Sekunden bis 5 Minuten).

## Häufige Fragen

**Warum braucht Gimbo Locker Administratorrechte?**
`manage-bde` darf Laufwerke nur mit Adminrechten sperren und ihren Status lesen.

**Welche Laufwerke lassen sich sperren?**
Mit BitLocker verschlüsselte Daten- und Wechsellaufwerke. Das Windows-Laufwerk (meist C:) lässt sich im laufenden Betrieb nicht
sperren, die Sperre schlägt dann fehl und das Protokoll zeigt den Grund.

**Was bedeutet „ForceDismount“?**
Das Laufwerk wird auch dann gesperrt, wenn noch Programme darauf zugreifen. Offene Dateien vorher speichern, sonst gehen
ungespeicherte Änderungen verloren.

**Wo liegen die Einstellungen?**
In `%APPDATA%\GimboLocker`: `volumes.json` (eingetragene Laufwerke) und `settings.json` (Schalter). „Entfernen“ nimmt ein Laufwerk
nur aus der Liste, es wird dabei nicht entsperrt.

## Bauen

1. [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) installieren.
2. `BUILD-EXE.bat` starten. Die fertige Datei liegt danach in `publish\GIMBO-LOCKER.exe` (eine einzelne EXE, .NET ist eingebaut).

<p align="center"><img src="docs/banner.png" width="760" alt="Gimbo Locker"></p>

## Lizenz und Rechtliches

- [MIT-Lizenz](LICENSE) © 2026 Hiarni.
- Bereitgestellt ohne Gewähr. Bewahre den BitLocker-Wiederherstellungsschlüssel jedes Laufwerks sicher auf.
- Microsoft, Windows und BitLocker sind Marken der Microsoft-Unternehmensgruppe. Gimbo Locker steht in keiner Verbindung zu Microsoft.

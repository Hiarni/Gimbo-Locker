GIMBO LOCKER — Design-Update
============================

Enthalten:
- Header mit mehr Höhe und sauber getrennten Titel-/Statusbereichen
- Verschieben per Ziehen im oberen Fensterbereich
- Native Windows-Rundungen (wo vom Betriebssystem unterstützt)
- Antialiasing für abgerundete Panels und Buttons ohne harte Region-Clips
- Aufgeräumte Auto-Close-Auswahl mit festen Zeitoptionen
- Eigenes GIMBO-LOCKER-Icon für EXE und Fenster/Taskleiste
- Bestehende Laufwerksverwaltung, BitLocker-Sperre und Automatik bleiben erhalten

Build:
1. Unter Windows .NET 8 SDK installieren.
2. BUILD-EXE.bat starten.
3. Die EXE befindet sich danach in publish\GIMBO-LOCKER.exe.

Hinweis: Der Build wurde in dieser Umgebung nicht mit Windows/.NET ausgeführt.
Bitte vor dem produktiven Einsatz auf deinem Windows-PC testen.

DESIGN-FIX
- Laufwerks- und Sekunden-Auswahl zeichnen die Auswahlflächen nun vollständig
  im dunklen Farbschema statt mit weißen Windows-Standardflächen.
- Karten füllen ihre gesamte Fläche, damit an abgerundeten Ecken keine
  schwarzen Durchscheiner mehr entstehen.
- Button-Ecken werden mit der tatsächlichen Hintergrundfarbe des Elternbereichs
  hinterlegt, um schwarze Pixel an den Rundungen zu vermeiden.

LAYOUT-FIX V4
- Abgerundete Karten zeigen außerhalb ihrer Form jetzt die echte Elternfläche,
  statt einen gleichfarbigen rechteckigen Hintergrund zu malen.
- Sekunden-Auswahl ohne zusätzliche runde Hintergrundkarte; flach und dunkel.
- Sekunden-Dropdown mit höherer Zeilenhöhe, damit die Einträge nicht abgeschnitten werden.
- Volume-Management wächst mit den verwalteten Laufwerken: bis zu drei Einträge
  wird das Programmfenster automatisch höher. Ab vier Laufwerken bleibt die
  Fensterhöhe begrenzt und die Laufwerksliste erhält eine Scrollbar.
- Laufwerkskarten passen ihre Breite bei Größenänderungen des Fensters an.

LAYOUT-FIX V5
- Volume-Management-Bereich kompakter: reduzierte Grundfensterhöhe,
  geringerer Höhenzuwachs je Laufwerk und kleinere Innenabstände.
- Laufwerkskarten etwas flacher und mit engerem vertikalem Abstand.
- EXE-/Fenstericon entspricht nun dem sechseckigen Programmlogo:
  cyanfarbene, gefüllte Form mit transparentem Außenbereich.

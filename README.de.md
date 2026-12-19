# ONI Console+

[English](README.md) · [简体中文](README.zh-CN.md) · [繁體中文](README.zh-TW.md) · **Deutsch** · [Русский](README.ru.md) · [한국어](README.ko.md)

Eine Koloniekonsole für *Oxygen Not Included*. Drücke in einer Kolonie **O** oder klicke auf das Sauerstoffsymbol am rechten Bildschirmrand.

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3859177580) · [Download](https://github.com/greglee0/oni-console-plus/releases/latest) · [Änderungen (Englisch)](CHANGELOG.md) · [Selbst kompilieren (Englisch)](docs/build.md) · [Herkunft (Englisch)](NOTICE.md)

![Die Konsole: links Kartenwerkzeuge und Kolonieschalter, rechts der Generator (Bilder mit englischer Oberfläche)](docs/screenshots/console-generator.jpg)

## Alles platzieren

Suche Materialien, Gegenstände, Kreaturen, Pflanzen und Gebäude und klicke zum Platzieren auf die Karte. Das Fenster rechts zeigt nur, was beim gewählten Eintrag einstellbar ist: Masse und Temperatur, Wachstum und Mutation einer Pflanze, Alter und Zahmheit einer Kreatur, Brutfortschritt eines Eis, Frische von Nahrung oder das Material jedes Gebäudeteils. Ein Rechtsklick auf einen Eintrag bietet größere Mengen, die Übergabe an Duplikanten und Favoriten.

| Pflanzen nach Wachstum und Mutation | Gebäude aus dem gewählten Material |
| --- | --- |
| ![Pflanzen nach Wachstum und Mutation](docs/screenshots/placing-plants.jpg) | ![Gebäude aus dem gewählten Material](docs/screenshots/building-materials.jpg) |

## Kartenwerkzeuge

Füllen, Proben nehmen, Temperatur ändern, Schutt wegräumen, nach Objekttyp zerstören und die Karte aufdecken. Ein Klick startet ein Werkzeug, im kleinen Fenster wechselst du zwischen ihnen. Betroffene Zellen werden umrandet, du kannst mit gedrückter Maustaste malen und den letzten Strich rückgängig machen.

![Das Zerstören-Werkzeug umrandet die betroffenen Zellen](docs/screenshots/map-tool.jpg)

## Duplikanten bearbeiten

Werte ändern oder sperren, Fähigkeiten freischalten, Eigenschaften hinzufügen oder entfernen, umbenennen und teleportieren.

![Duplikantenliste, Werte und Eigenschaften](docs/screenshots/duplicant-editor.jpg)

## Start-Duplikanten selbst wählen

Standardmäßig aus. Einschalten unter **Optionen → Start & Druckkapsel**. Jede Karte erhält dann den Knopf **Wählen…** für Person, Name, bis zu drei Interessen, Eigenschaften sowie Stress- und Freudenreaktion.

| Ein Knopf auf jeder Karte | Aussehen, Interessen und Eigenschaften |
| --- | --- |
| ![Ein Knopf auf jeder Karte](docs/screenshots/choose-starting-duplicants.jpg) | ![Aussehen, Interessen und Eigenschaften](docs/screenshots/duplicant-designer.jpg) |

## Druckkapsel: neu würfeln und wählen

Standardmäßig aus, auf derselben Seite. **Neu** würfelt eine Karte neu, **Alle neu** die ganze Kapsel, und mit **Wählen…** bestimmst du den Duplikanten oder Inhalt und Menge eines Versorgungspakets.

| Neu würfeln und wählen auf jeder Karte | Alle Versorgungspakete mit Menge |
| --- | --- |
| ![Neu würfeln und wählen auf jeder Karte](docs/screenshots/printing-pod.jpg) | ![Alle Versorgungspakete mit Menge](docs/screenshots/care-packages.jpg) |

## Kolonieschalter

Nur für die aktuelle Kolonie. Nach jedem Laden sind alle wieder aus.

| Schalter | Wirkung |
| --- | --- |
| Kostenlos bauen | Über das Baumenü des Spiels bauen, ohne Forschung und Material |
| Schneller bauen | Bauen dauert eine Spielsekunde; die Dauer ist einstellbar |
| Sofort forschen | Die gewählte Forschung ist sofort fertig |
| Unbegrenzte Gegenstände | Verbrauch verringert den Bestand nicht |
| Unverwundbare Duplikanten | Kein Schaden, Ersticken, Hunger oder Stress |
| Kein Stromverbrauch | Maschinen laufen ohne Strom und Kabel |
| Alle Forschungen abgeschlossen | Solange an, gilt alles als erforscht |

## Einstellungen

Tastenkürzel, Sprache, Stückzahl, Bauzeit, Tempo des Blaupausendrucks, Schwierigkeit und Vorgaben für neue Kolonien, nach Seiten sortiert. **Optionen** im Mod-Menü öffnet dieselben Einstellungen.

Sprachen im Spiel: 简体中文, 繁體中文, English, Deutsch, Русский, 한국어.

![Einstellungen, nach Seiten sortiert](docs/screenshots/settings.jpg)

## Bedienung

| Eingabe | Wirkung |
| --- | --- |
| **O** (änderbar) | Konsole öffnen oder schließen |
| Linksklick oder gedrückt halten und ziehen | Werkzeug benutzen. Temperatur und Zerstören lassen sich malen |
| Rechtsklick | Werkzeug weglegen und zur Karte zurück. Gedrückt halten verschiebt die Ansicht |
| Esc | Zurück zur Konsole, dann schließen |

## Vor der Benutzung

- Sichere deinen Spielstand vor großen Änderungen. Rückgängig stellt Gelände und Temperatur wieder her, aber keine zerstörten Gebäude, Pflanzen, Kreaturen oder Gegenstände.
- Aktiviere BCONI nicht gleichzeitig. Beide Mods ändern dieselben Spielmethoden.
- Der Sandkastenmodus deaktiviert Errungenschaften für den Spielstand dauerhaft. Die Konsole fragt vorher nach.

## Installation

- **Steam Workshop** (empfohlen): [abonnieren](https://steamcommunity.com/sharedfiles/filedetails/?id=3859177580) und **ONI Console+** im Mod-Menü aktivieren. Aktualisierungen kommen automatisch.
- **Von Hand**: den Ordner `ONI-Console-Plus` aus der [neuesten Version](https://github.com/greglee0/oni-console-plus/releases/latest) nach `Documents/Klei/OxygenNotIncluded/mods/Local/` kopieren. Nutze nur einen der beiden Wege.

## Lizenz

[MIT](LICENSE). Die Funktionen sind an BCONI von Menma angelehnt, der Code wurde mit Claude und GPT geschrieben; siehe [Herkunft](NOTICE.md). Keine Verbindung zu Klei Entertainment.

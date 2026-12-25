<!-- English text 6238207ae745. Warning: Warnung -->
*Aus dem Englischen übersetzt. Falls etwas unklar ist, sieh dir die [englische Fassung](https://umanamente.github.io/rfe/releases/1.1.0/) an.*

RimFactory Evolved 1.1.0

## Arme halten Vorräte bereit, Bänder führen durch Wände, Lager warten ab

Arme können an einer Maschine einen Vorrat halten, und Bänder lassen sich quer durch eine fertige Basis verlegen. Wenn du ein Lager abbaust, wird sein Inhalt standardmäßig nicht mehr zerstört.

> [!WARNING]
> Die Regeln der Kolonie für das automatische Schlachten schützen trainierte Tiere nicht. Prüfe die Grenzwerte, bevor du diese Regeln in einem Schlachthaus einschaltest.

### Highlights

**Vorrat an der Maschine**\
![Vorrat an der Maschine](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Ein Transferarm kann seine Ausgabe auffüllen, bis dort von jedem Gegenstand die gewählte Menge liegt. Dann hört er auf. So hält er zum Beispiel 20 Stück einer Zutat an einer Maschine bereit. Wähle dafür „Vorrat halten“ unter „Arm einstellen“. Mit „Portionen“ bewegt er jeweils eine gewählte Menge auf einmal. [Live-Demo](https://umanamente.github.io/rfe/guide/pullers/) · [Hinter den Kulissen](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Bänder überwinden Hindernisse**\
![Bänder überwinden Hindernisse](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Ziehe ein Band durch eine Wand oder unter einer Maschine oder einem anderen Band hindurch bis zu einem freien Feld. Das Spiel plant dann das Wandband oder den Tunnel. Natürlichen Fels musst du vorher abbauen. Schließe die Linie hinter einem Tunnel an den Strom an. [Live-Demo](https://umanamente.github.io/rfe/guide/belts/) · [Hinter den Kulissen](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Lager warten auf deine Entscheidung**\
Ein Lager wird jetzt erst abgebaut, verpackt oder versetzt, wenn es leer ist. Zeige mit der Maus auf das Pausezeichen über dem Lager. Dort wählst du: warten, die Gegenstände rundherum ablegen oder sie zerstören. [Weiterlesen](https://umanamente.github.io/rfe/devices/storage/) · [Hinter den Kulissen](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Außerdem neu

- **Das gekühlte Digitallager** und der gekühlte E/A-Port kühlen ihre Gegenstände jetzt auch ohne Kühlschrank-Mod. [Weiterlesen](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Förderbänder** können mit „Portion“ eine gewählte Menge oder einen vollen Stapel sammeln. Ein unvollständiger Stapel fährt standardmäßig nach 10 Sekunden ohne Nachschub los.

- **Schlachthäuser** zeigen an, wie viele Tiere du hast, und können sich nach den Grenzwerten der Kolonie für das automatische Schlachten richten. Das stellst du unter „Schlachten“ ein. [Live-Demo](https://umanamente.github.io/rfe/guide/slaughter/)

- **Baukuriere und Baukarawanen** können Material aus einem Archivlager holen. Verbinde es unter „Netzwerk“. [Weiterlesen](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Gegenstände auf Bändern und in Archivlagern** zählen jetzt in der Ressourcenliste mit. Aufträge mit „wiederhole, bis du X hast“ zählen auch die Bänder mit. Für Gegenstände im Archivlager brauchen Kolonisten weiterhin einen Port.

- **Bohrer** können neue Brocken zum Wegtragen markieren. Schalte dafür „Brocken wegtragen“ an einem Schneckenbohrer, Impulsbohrer Mk.I oder Plasmabohrer ein.

- **Das Nährpasten-Mahlwerk** aus Vanilla Nutrient Paste Expanded nimmt jetzt Nahrung aus smarten Trichtern und aus E/A-Ports im Ausgabemodus.

### Behoben

- **Gravschiffe** behalten ihre Lager und ihre Fracht, wenn du im Flug speicherst, den Spielstand lädst und landest.

- **Kolonisten** müssen nicht mehr hungern, nur weil ihre Mahlzeit an einem fortgeschrittenen E/A-Port wartet, den sie nicht erreichen können. [Hinter den Kulissen](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Ports** behalten ihre Verbindungen, auch wenn ihr Lager gerade auf einer anderen Karte ist. [Hinter den Kulissen](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Aufträge** können ein eingemauertes Lager über einen fortgeschrittenen E/A-Port nutzen, wenn die Option „Patch für die Erreichbarkeit fortgeschrittener E/A-Ports“ eingeschaltet ist. Standardmäßig ist sie aus.

- **Aufträge mit Zielmenge** zählen Produkte in einem Montageautomaten nicht mehr doppelt.

- **Archivlager** brauchen jetzt Strom für Lieferungen und Handel. Lieferungen nehmen sie außerdem nur an, wenn Platz ist und Kolonisten Zugang haben.

- **Mit Silber** aus Lagern mit Strom lassen sich jetzt Dienstleistungen bezahlen.

- **Ports im Ausgabemodus** geben jetzt auch verpackte Gebäude aus einem Digitallager aus.

- **Drohnen** arbeiten wieder, wenn du eine Mod entfernt hast, die ihnen eine Aufgabe gegeben hatte. Was sie gerade tragen, behalten sie.

- **Große Archivlager** bremsen das Spiel weniger aus. Es prüft nicht mehr ständig jeden Stapel. [Hinter den Kulissen](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Gut zu wissen

- **Arme und Maschinen mit einem Limit** hören eventuell früher auf, wenn keine Zone gewählt ist. Gegenstände auf Bändern und in Archivlagern zählen jetzt nämlich mit. In den Mod-Einstellungen kannst du das ausschalten. [Weiterlesen](https://umanamente.github.io/rfe/help/mod-settings/)

- Wenn du die Auswahl überspringen willst, schalte in den Mod-Einstellungen „Lager vor dem Abbau ausräumen“ ein. Diese Option ersetzt die alte, mit der die Gegenstände erhalten blieben.

- Die Schaltfläche „Entnahme“ an Transferarmen heißt jetzt „Arm einstellen“. Arme in älteren Spielständen behalten ihre Einstellung.

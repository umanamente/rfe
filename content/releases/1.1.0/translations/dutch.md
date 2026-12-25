<!-- English text 6238207ae745. Warning: Waarschuwing -->
*Vertaald uit het Engels. Is iets onduidelijk, bekijk dan de [Engelse versie](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Armen houden voorraad op peil, banden gaan door muren, opslag wacht

Armen kunnen de voorraad bij een machine op peil houden en banden kunnen dwars door een basis die al af is. Breek je een opslageenheid af, dan gaat de inhoud standaard niet meer verloren.

> [!WARNING]
> De slachtregels van de kolonie beschermen getrainde dieren niet. Controleer de limieten voordat je deze regels in een slachthuis aanzet.

### Uitgelicht

**Voorraad bij een machine**\
![Voorraad bij een machine](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Een overslagarm (transfer arm) kan zijn uitvoerplek aanvullen tot het aantal dat je per item kiest en stopt dan. Zo houdt hij bijvoorbeeld 20 stuks van een ingrediënt klaar bij een machine. Kies “Keep stocked” in “Arm settings”, of “Batches” om telkens een gekozen aantal te verplaatsen. [Interactieve demo](https://umanamente.github.io/rfe/guide/pullers/) · [Achter de schermen](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Banden door en onder obstakels**\
![Banden door en onder obstakels](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Sleep een transportband (conveyor belt) door een muur, of onder een machine of andere band door, naar een vrij vakje. Het spel plant de muurband of tunnel dan voor je in. Hak natuurlijke rots eerst weg en sluit de lijn achter een tunnel aan op stroom. [Interactieve demo](https://umanamente.github.io/rfe/guide/belts/) · [Achter de schermen](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Opslag wacht op je keuze**\
Als je een opslageenheid afbreekt, inpakt of verplaatst, gebeurt dat nu pas als die leeg is. Ga met de muis naar het pauzeteken boven de eenheid en kies of je wacht, de items eromheen neerlegt of ze vernietigt. [Lees meer](https://umanamente.github.io/rfe/devices/storage/) · [Achter de schermen](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Ook nieuw

- **De gekoelde digitale opslag** (refrigerated digital storage unit) en de gekoelde I/O-poort (fridge I/O port) koelen hun items nu ook zonder koelkastmod. [Lees meer](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Banden** kunnen met “Batch” een gekozen aantal of een volle stapel verzamelen. Standaard vertrekt een onvolledige stapel als er 10 seconden lang geen nieuwe items bij komen.

- **Slachthuizen** (slaughterhouse) laten zien hoeveel dieren je hebt en kunnen de limieten van de kolonie voor automatisch slachten volgen. Dat kies je bij “Slaughter”. [Interactieve demo](https://umanamente.github.io/rfe/guide/slaughter/)

- **Bouwkoeriers en bouwkaravanen** (construction courier, construction caravan) kunnen materialen uit een archiefopslag (archival storage unit) halen. Koppel de opslag bij “Links”. [Lees meer](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Items op banden en in archiefopslag** tellen nu mee in de grondstoffenlijst. Opdrachten met “doe totdat je er x hebt” tellen ook items op banden mee. Voor items in archiefopslag hebben kolonisten nog steeds een poort nodig.

- **Boren** kunnen nieuwe brokken markeren om te laten wegsjouwen. Zet “Haul chunks” aan op een avegaarboor (auger drill), pulsboor Mk.I (pulse drill Mk.I) of plasmaboor (plasma drill).

- **De pastamaler** (paste grinder) van Vanilla Nutrient Paste Expanded haalt nu voedsel uit slimme trechters (smart hopper) en uit I/O-poorten in de uitvoermodus.

### Opgelost

- **Gravschepen** behouden hun opslageenheden en lading als je tijdens de vlucht opslaat, het spel laadt en daarna landt.

- Het gebeurt niet meer dat **kolonisten** honger lijden omdat hun maaltijd klaarligt bij een geavanceerde I/O-poort (advanced I/O port) die ze niet kunnen bereiken. [Achter de schermen](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Poorten** behouden hun koppelingen als hun opslageenheid op een andere kaart staat. [Achter de schermen](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Opdrachten** kunnen via een geavanceerde I/O-poort een ommuurde opslageenheid gebruiken als “Toggle the Advanced IO CanReach Patch” aanstaat. Die optie staat standaard uit.

- **Opdrachten met een streefaantal** tellen producten in een assemblagemachine niet meer dubbel.

- **Archiefopslag** heeft stroom nodig om leveringen aan te nemen en te handelen. Voor leveringen moet er ook ruimte zijn en moeten kolonisten erbij kunnen.

- **Zilver** in opslageenheden met stroom kun je nu gebruiken om diensten te betalen.

- **Uitvoerpoorten** geven nu ook ingepakte gebouwen uit een digitale opslag (digital storage unit) af.

- **Drones** werken weer nadat je een mod hebt verwijderd waarvan ze een taak hadden gekregen. Ze houden bij zich wat ze dragen.

- **Een grote archiefopslag** vertraagt het spel minder. Het spel controleert niet meer de hele tijd elke stapel. [Achter de schermen](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Goed om te weten

- **Armen en machines met een limiet** maar zonder zone stoppen misschien eerder, omdat items op banden en in archiefopslag nu meetellen. In de modinstellingen kun je dit uitzetten. [Lees meer](https://umanamente.github.io/rfe/help/mod-settings/)

- Wil je de keuze overslaan, zet dan “Unload storage units before deconstruction” aan in de modinstellingen. Dit vervangt de oude optie om items te behouden.

- De knop “Extraction” van overslagarmen heet nu “Arm settings”. Armen in oudere saves behouden hun keuze.

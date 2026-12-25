<!-- English text 6238207ae745. Warning: Upozornění -->
*Přeloženo z angličtiny. Pokud je něco nejasné, podívejte se na [anglickou verzi](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Ramena udržují zásoby, pásy projdou zdí, sklady počkají

Ramena umí udržovat zásobu u stroje a pásy projdou i hotovou základnou. Rozebrání skladu už ve výchozím nastavení nezničí jeho obsah.

> [!WARNING]
> Pravidla kolonie pro porážku nechrání vycvičená zvířata. Než tato pravidla na jatkách zapnete, zkontrolujte limity.

### Hlavní novinky

**Zásoba u stroje**\
![Zásoba u stroje](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Přenosové rameno (transfer arm) umí na svém výstupu doplnit každý předmět do zvoleného počtu a pak se zastaví. U stroje tak třeba udrží 20 kusů některé suroviny. V „Arm settings“ zvolte „Keep stocked“. Pokud má rameno přenášet vždy zvolený počet kusů najednou, zvolte „Batches“. [Interaktivní ukázka](https://umanamente.github.io/rfe/guide/pullers/) · [Ze zákulisí](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Pásy přes překážky**\
![Pásy přes překážky](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Táhněte pás (conveyor belt) skrz zeď nebo pod strojem či jiným pásem až na volné políčko. Hra sama naplánuje pás ve zdi (wall belt) nebo podzemní pás (underground belt). Přírodní skálu nejdřív vytěžte a úsek za podzemním pásem připojte k elektřině. [Interaktivní ukázka](https://umanamente.github.io/rfe/guide/belts/) · [Ze zákulisí](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Sklad čeká na vaši volbu**\
Rozebrání, zabalení i přesun skladu teď počkají, až bude sklad prázdný. Najeďte myší na značku pauzy nad ním a vyberte, jestli chcete počkat, předměty vyložit kolem skladu, nebo je zničit. [Číst dál](https://umanamente.github.io/rfe/devices/storage/) · [Ze zákulisí](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Další novinky

- **Chlazený digitální sklad** (refrigerated digital storage unit) a chlazený vstupně-výstupní port (fridge I/O port) teď chladí uložené předměty i bez módu na ledničky. [Číst dál](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Pásům** můžete tlačítkem „Batch“ nastavit, aby nasbíraly zvolený počet kusů nebo celou hromádku. Neúplná hromádka ve výchozím nastavení odjede, když 10 sekund nepřibude žádný další předmět.

- **Jatka** (slaughterhouse) ukazují, kolik máte zvířat, a mohou se řídit limity automatické porážky, které platí pro kolonii. Nastavíte to na kartě „Slaughter“. [Interaktivní ukázka](https://umanamente.github.io/rfe/guide/slaughter/)

- **Stavební kurýři a stavební karavany** (construction courier, construction caravan) mohou brát materiál z archivního skladu (archival storage unit). Propojíte je s ním na kartě „Links“. [Číst dál](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Předměty na pásech a v archivních skladech** se teď počítají do přehledu surovin. Úkoly „provádět do x kusů“ započítávají i předměty na pásech. K věcem v archivních skladech se kolonisté pořád dostanou jen přes port.

- **Vrty** umí označit nové kusy kamene a šrotu k přenesení. Zapněte „Haul chunks“ u šnekového vrtu (auger drill), pulzního vrtu Mk.I (pulse drill Mk.I) nebo plazmového vrtu (plasma drill).

- **Mlýnek na pastu** z módu Vanilla Nutrient Paste Expanded bere potraviny z chytrých násypek (smart hopper) a ze vstupně-výstupních portů (I/O port) ve výstupním režimu.

### Opravy

- **Gravilodě** nepřijdou o sklady ani o náklad, když hru uložíte za letu, načtete ji a přistanete.

- **Kolonisté** už nehladoví kvůli tomu, že jejich jídlo čeká u pokročilého vstupně-výstupního portu (advanced I/O port), ke kterému se nedostanou. [Ze zákulisí](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Porty** zůstanou propojené, i když je jejich sklad na jiné mapě. [Ze zákulisí](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Úkoly** mohou přes pokročilý vstupně-výstupní port využívat i zazděný sklad, pokud je zapnutá volba „Toggle the Advanced IO CanReach Patch“. Ve výchozím nastavení je vypnutá.

- **Úkoly s cílovým počtem** už výrobky uvnitř montážního automatu nepočítají dvakrát.

- **Archivní sklady** přijímají dodávky a slouží k obchodování jen tehdy, když mají elektřinu. Pro dodávky v nich navíc musí být místo a kolonisté k nim musí mít přístup.

- **Stříbrem** ve skladech, které mají elektřinu, teď zaplatíte za služby.

- **Výstupní porty** teď vydávají i zabalené budovy z digitálního skladu (digital storage unit).

- **Drony** znovu fungují i po odebrání módu, který jim zadal práci. Co nesou, to jim zůstane.

- **Velké archivní sklady** hru zpomalují méně. Hra už nekontroluje každou hromádku pořád dokola. [Ze zákulisí](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Dobré vědět

- **Ramena a stroje s limitem**, ale bez vybrané zóny, se teď mohou zastavit dřív, protože se počítají i předměty na pásech a v archivních skladech. Dá se to vypnout v nastavení módu. [Číst dál](https://umanamente.github.io/rfe/help/mod-settings/)

- Pokud nechcete u skladů pokaždé vybírat, zapněte v nastavení módu „Unload storage units before deconstruction“. Tato volba nahrazuje dřívější možnost předměty zachovat.

- Tlačítko „Extraction“ na přenosových ramenech se teď jmenuje „Arm settings“. Ramena ve starších uložených hrách si svou volbu zachovají.

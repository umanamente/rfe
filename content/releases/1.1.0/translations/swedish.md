<!-- English text 6238207ae745. Warning: Varning -->
*Översatt från engelska. Om något är oklart kan du läsa den [engelska versionen](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Armar fyller på, band går genom väggar, lager väntar

Armar kan hålla ett förråd vid en maskin, och band kan dras tvärs genom en färdig bas. När du demonterar ett lager förstörs inte längre innehållet som standard.

> [!WARNING]
> Kolonins slaktregler skyddar inte tränade djur. Kontrollera gränserna innan du slår på reglerna i ett slakteri.

### Höjdpunkter

**Förråd intill maskinen**\
![Förråd intill maskinen](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
En överföringsarm (transfer arm) kan fylla på målplatsen till ett valt antal av varje föremål och sedan stanna. Den kan till exempel se till att det ligger 20 av en ingrediens vid en maskin. Välj ”Keep stocked” i ”Arm settings”, eller ”Batches” om du vill flytta ett valt antal åt gången. [Interaktiv demo](https://umanamente.github.io/rfe/guide/pullers/) · [Bakom kulisserna](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Band förbi hinder**\
![Band förbi hinder](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Dra ett band genom en vägg, eller under en maskin eller ett annat band, till en ledig ruta. Spelet planerar väggbandet (wall belt) eller tunnelbandet (underground belt) åt dig. Naturligt berg måste du bryta först, och banden efter en tunnel måste anslutas till ström. [Interaktiv demo](https://umanamente.github.io/rfe/guide/belts/) · [Bakom kulisserna](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Lagret väntar på ditt val**\
Om du demonterar, packar ihop eller flyttar ett lager väntar arbetet nu tills lagret är tomt. Peka på pausskylten ovanför lagret och välj om du vill vänta, lägga ut föremålen runt det eller förstöra dem. [Läs mer](https://umanamente.github.io/rfe/devices/storage/) · [Bakom kulisserna](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Fler nyheter

- **Det digitala kyllagret** (refrigerated digital storage unit) och den kylda I/O-porten (fridge I/O port) kyler nu sina föremål även utan kylskåpsmodd. [Läs mer](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Transportband** (conveyor belt) kan samla ihop ett valt antal eller en full stapel med ”Batch”. Som standard åker en ofullständig stapel vidare efter 10 sekunder utan nya föremål.

- **Slakterier** (slaughterhouse) visar hur många djur du har och kan följa kolonins gränser för automatisk slakt. Välj under ”Slaughter”. [Interaktiv demo](https://umanamente.github.io/rfe/guide/slaughter/)

- **Byggkurirer och byggkaravaner** (construction courier, construction caravan) kan hämta material från ett arkivlager (archival storage unit). Anslut det under ”Links”. [Läs mer](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Föremål på band och i arkivlager** räknas nu med i resurslistan. Beställningar med ”tillverka tills det finns X” räknar också föremålen på banden. Kolonisterna behöver fortfarande en port för att komma åt föremål i arkivlager.

- **Borrar** kan markera nya stenstycken och ny stålslagg för transport. Slå på ”Haul chunks” på en skruvborr (auger drill), pulsborr Mk.I (pulse drill Mk.I) eller plasmaborr (plasma drill).

- **Näringspastakvarnen** (paste grinder) från Vanilla Nutrient Paste Expanded tar mat från smarta matare (smart hopper) och från I/O-portar i utmatningsläge.

### Rättat

- **Gravitationsskepp** behåller sina lager och sin last när du sparar under flygning, laddar spelet och landar.

- **Kolonister** går inte längre hungriga för att deras måltid väntar vid en avancerad I/O-port som de inte kan nå. [Bakom kulisserna](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Portar** behåller sina kopplingar medan deras lager är på en annan karta. [Bakom kulisserna](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Beställningar** kan använda ett inmurat lager via en avancerad I/O-port (advanced I/O port) när ”Toggle the Advanced IO CanReach Patch” är på. Inställningen är av som standard.

- **Beställningar med ett målantal** räknar inte längre produkter inuti en monteringsmaskin två gånger.

- **Arkivlager** måste ha ström för att ta emot leveranser och för att användas vid handel. Leveranser kräver också ledig plats och att kolonisterna kommer åt lagret.

- **Silver** i lager med ström används nu när du betalar för tjänster.

- **Utmatningsportar** lämnar nu ut ihoppackade byggnader från ett digitalt lager.

- **Drönare** fungerar nu även efter att du har tagit bort en modd som hade gett dem ett jobb. De behåller det de bär på.

- **Stora arkivlager** gör inte spelet lika långsamt som förut. Spelet kontrollerar inte längre alla staplar hela tiden. [Bakom kulisserna](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Bra att veta

- **Armar och maskiner med en gräns** men utan zon kan stanna tidigare, eftersom föremål på band och i arkivlager nu räknas med. Du kan stänga av det i moddinställningarna. [Läs mer](https://umanamente.github.io/rfe/help/mod-settings/)

- Slå på ”Unload storage units before deconstruction” i moddinställningarna om du vill slippa valet. Inställningen ersätter det gamla alternativet att behålla föremålen.

- Knappen ”Extraction” på överföringsarmar heter nu ”Arm settings”. Armar i äldre sparfiler behåller det du har valt.

<!-- English text 25ed8a29c05f. Warning:  -->
*Översatt från engelska. Om något är oklart kan du läsa den [engelska versionen](https://umanamente.github.io/rfe/releases/1.3.0/).*

RimFactory Evolved 1.3.0

## Vagnar på el och drönare som röjer byggplatser

Byggkurirer och byggkaravaner laddas nu från elledningar, både parkerade och på väg. När en vagn står parkerad fäller dess drönare träden som är i vägen för dina ritningar.

### Höjdpunkter

**Vagnar som går på el**\
![Vagnar som går på el](https://umanamente.github.io/rfe/releases/1.3.0/charging.jpg)\
Byggkurirer (Construction courier) och byggkaravaner (Construction caravan) har nu ett batteri. De laddar från en elledning som ligger högst 6 rutor bort, både när de står parkerade och när de kör. Kemiskt bränsle använder de bara när batteriet är tomt. När laddningen är låg följer vagnen elledningarna eller stannar vid en för att ladda. [Läs mer](https://umanamente.github.io/rfe/devices/logistics/wagons/)

**Drönare röjer byggplatsen**\
![Drönare röjer byggplatsen](https://umanamente.github.io/rfe/releases/1.3.0/trees.jpg)\
Drönarna från en parkerad vagn fäller träden på dina ritningar, flyttar undan trä och andra föremål och levererar sedan materialet. Har vagnen två eller tre drönare hålls en ledig för leveranser. Vagnen behöver uppgraderingen ”Drone bay”.

**Alla vagnar i ett fönster**\
![Alla vagnar i ett fönster](https://umanamente.github.io/rfe/releases/1.3.0/wagons.jpg)\
Välj ”Wagon window” på en vagn för att se dess batteri, uppgraderingar och inställningar, och varför den väntar. ”All wagons” visar en lista och en liten karta över kolonin. Den vyn öppnar du med betongblandarknappen i menyraden längst ner.

### Fler nyheter

- **Byggkurirer och byggkaravaner** har två nya uppgraderingar. ”Battery” lagrar mer energi och kan laddas på upp till 12 rutors avstånd. ”Power link” laddar vagnarna via länkade lager, oavsett avstånd.

- **Påfyllningsautomater** (Fueling dispenser) laddar kanontorn, granatkastare och automatladdarna från Combat Extended med den ammunition du har valt. Väljer du en annan sort tar de ut den gamla ammunitionen. [Läs mer](https://umanamente.github.io/rfe/help/compatibility/)

- **Smarta återvinnare** (Smart recycler) rör inte ammunitionen från Combat Extended, och drönare följer den moddens regler för rustning och närstrid.

- **Vagnar med för lite energi** för turen behåller din order. De ger sig av på egen hand när de har laddat eller tankat.

- **Vagnar som är ute och kör** kan få nya inställningar och fler uppgraderingar i kön. Du kan också ta bort en enskild uppgradering ur kön och behålla de andra.

- **Elledningar** lyser upp när de laddar en vagn. Röda streck visas när den närmaste ledningen ligger lite för långt bort.

- **Varje vagn** har ett namn och ett nummer, till exempel ”Courier 2”. Klicka på pennan i vagnens fönster för att byta namn på den.

### Åtgärdat

- **Granatkastare** får granater från en påfyllningsautomat även när en kolonist bemannar dem. Det fungerar också utan Combat Extended.

- **Drönare** utlöser inte längre fällor. De flyger över dem.

### Bra att veta

- **Byggkurirer och byggkaravaner** nära en elledning drar upp till 10 000 W tills de är fulladdade. De kan tömma dina batterier ner till 20 % och tar därefter bara överskottsström.

- **Trådlösa leveranser och drönare** pausas när byggkurirens eller byggkaravanens batteri och kemiska bränsle börjar ta slut. Det som är kvar sparas till körningen.

- **De gamla vagnsflikarna**, som ”Supplies” och ”Links”, är borta. Deras inställningar finns nu i ”Wagon window”. ”Wireless delivery” hittar du under ”More settings”.

- **Tell the Modder** är en annan modd för felrapporter. Om båda moddarna är aktiva är det bara den som visar en insektsikon. ”Report a problem” i moddinställningarna döljs då.

<!-- English text 6238207ae745. Warning: Atenție -->
*Tradus din engleză. Dacă ceva nu este clar, consultă [versiunea în engleză](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Brațele mențin stocul, benzile trec prin pereți, depozitele așteaptă

Brațele pot ține o mașină aprovizionată, iar benzile pot traversa o bază deja construită. Când deconstruiți un depozit, conținutul lui nu mai este distrus în mod implicit.

> [!WARNING]
> Regulile de sacrificare ale coloniei nu protejează animalele dresate. Verificați limitele înainte să activați aceste reguli într-un abator.

### Principalele noutăți

**Stoc lângă mașină**\
![Stoc lângă mașină](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Un braț de transfer (transfer arm) poate completa stocul din locul unde depune obiectele până la un număr ales din fiecare, apoi se oprește. De exemplu, ține 20 de bucăți dintr-un ingredient lângă o mașină. În „Arm settings”, alegeți „Keep stocked” sau, ca să mute de fiecare dată un număr ales de obiecte, „Batches”. [Demo interactiv](https://umanamente.github.io/rfe/guide/pullers/) · [Din culise](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Benzi care trec de obstacole**\
![Benzi care trec de obstacole](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Trageți o bandă printr-un perete sau pe sub o mașină ori o altă bandă, până la o celulă liberă. Jocul planifică banda în perete sau tunelul. Săpați mai întâi roca naturală și conectați la curent linia de după tunel. [Demo interactiv](https://umanamente.github.io/rfe/guide/belts/) · [Din culise](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Depozitul așteaptă să alegeți**\
Când deconstruiți, împachetați sau mutați un depozit, acțiunea așteaptă acum până când acesta se golește. Țineți cursorul pe semnul de pauză de deasupra lui și alegeți dacă așteptați, descărcați obiectele în jurul lui sau le distrugeți. [Citește mai mult](https://umanamente.github.io/rfe/devices/storage/) · [Din culise](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Alte noutăți

- **Depozitul digital frigorific** (refrigerated digital storage unit) și portul I/O frigorific (fridge I/O port) nu mai au nevoie de un mod pentru frigidere ca să își răcească obiectele. [Citește mai mult](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Benzile** pot strânge, cu „Batch”, o cantitate aleasă sau o stivă plină. Implicit, o stivă incompletă pleacă după 10 secunde fără obiecte noi.

- **Abatoarele** (slaughterhouse) arată câte animale aveți și pot respecta limitele de sacrificare automată ale coloniei. Opțiunea se alege în „Slaughter”. [Demo interactiv](https://umanamente.github.io/rfe/guide/slaughter/)

- **Curierii și caravanele de construcții** (construction courier, construction caravan) pot lua materiale dintr-un depozit de arhivă (archival storage unit). Conectați-l în „Links”. [Citește mai mult](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Obiectele de pe benzi și din depozitele de arhivă** se numără acum în lista de resurse. Sarcinile „fă până aveți X” țin cont și de benzi. Coloniștii au în continuare nevoie de un port ca să ia obiecte din depozitele de arhivă.

- **Forezele** pot marca bolovanii noi ca să fie cărați. Activați „Haul chunks” la o foreză cu melc (auger drill), la o foreză cu impulsuri Mk.I (pulse drill Mk.I) sau la o foreză cu plasmă (plasma drill).

- **Râșnița de pastă** din Vanilla Nutrient Paste Expanded ia mâncare din alimentatoare inteligente (smart hopper) și din porturi I/O aflate în modul de ieșire.

### Probleme rezolvate

- **Navele gravitaționale** își păstrează depozitele și încărcătura când salvați în zbor, încărcați jocul și aterizați.

- **Coloniștii** nu mai rămân flămânzi din cauză că mâncarea lor așteaptă la un port I/O avansat (advanced I/O port) la care nu pot ajunge. [Din culise](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Porturile** își păstrează legăturile cât timp depozitul lor se află pe altă hartă. [Din culise](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Sarcinile** pot folosi un depozit închis între pereți printr-un port I/O avansat când este activată opțiunea „Toggle the Advanced IO CanReach Patch”. Implicit, aceasta este dezactivată.

- **Sarcinile cu țintă** nu mai numără de două ori produsele aflate într-un asamblator.

- **Depozitele de arhivă** primesc livrări și pot fi folosite la comerț doar când au curent. Pentru livrări au nevoie și de loc liber, iar coloniștii trebuie să poată ajunge la ele.

- **Argintul** din depozitele alimentate cu curent se folosește acum la plata serviciilor.

- **Porturile de ieșire** scot acum dintr-un depozit digital și clădirile împachetate.

- **Dronele** lucrează din nou după ce eliminați un mod care le dăduse de lucru. Își păstrează încărcătura.

- **Depozitele de arhivă mari** încetinesc mai puțin jocul. Acesta nu mai verifică tot timpul fiecare stivă. [Din culise](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Bine de știut

- **Brațele și mașinile cu limită**, dar fără zonă, se pot opri mai devreme, fiindcă acum se numără și obiectele de pe benzi și din depozitele de arhivă. Puteți dezactiva asta din setările modului. [Citește mai mult](https://umanamente.github.io/rfe/help/mod-settings/)

- Activați „Unload storage units before deconstruction” în setările modului ca să săriți peste alegere. Această opțiune o înlocuiește pe cea veche, care păstra obiectele.

- Butonul „Extraction” de la brațele de transfer se numește acum „Arm settings”. Brațele din salvările mai vechi își păstrează alegerea.

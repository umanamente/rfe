<!-- English text 6238207ae745. Warning: Advarsel -->
*Oversat fra engelsk. Hvis noget er uklart, så se den [engelske version](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Arme fylder op, bånd går gennem vægge, og lagre venter

Arme kan holde en maskine forsynet, og bånd kan føres gennem en færdig base. Når du nedriver en lagerenhed, bliver indholdet som standard ikke længere ødelagt.

> [!WARNING]
> Koloniens slagteregler beskytter ikke trænede dyr. Tjek grænserne, før du slår reglerne til i et slagteri.

### Det vigtigste

**Fast beholdning ved maskinen**\
![Fast beholdning ved maskinen](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
En overførselsarm (transfer arm) kan fylde op til et valgt antal af hver genstand dér, hvor den lægger tingene, og så stoppe. Den kan for eksempel holde 20 af en ingrediens klar ved en maskine. Vælg ”Keep stocked” i ”Arm settings”, eller ”Batches”, hvis den skal flytte et bestemt antal ad gangen. [Interaktiv demo](https://umanamente.github.io/rfe/guide/pullers/) · [Bag kulisserne](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Bånd forbi forhindringer**\
![Bånd forbi forhindringer](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Træk et transportbånd (conveyor belt) gennem en væg eller ind under en maskine eller et andet bånd og hen til et frit felt. Spillet planlægger selv vægbåndet eller tunnelen. Udgrav naturlig klippe først, og slut strøm til linjen efter en tunnel. [Interaktiv demo](https://umanamente.github.io/rfe/guide/belts/) · [Bag kulisserne](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Lageret venter på dit valg**\
Når du vil nedrive, flytte eller pakke en lagerenhed ned, begynder arbejdet nu først, når den er tom. Peg på pausetegnet over den, og vælg, om du vil vente, lægge genstandene ud omkring den eller ødelægge dem. [Læs mere](https://umanamente.github.io/rfe/devices/storage/) · [Bag kulisserne](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Også nyt

- **Det digitale kølelager** (refrigerated digital storage unit) og I/O-porten med køling (fridge I/O port) holder nu deres genstande kolde uden et køleskabsmod. [Læs mere](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Transportbånd** kan samle et valgt antal eller en fuld stak med ”Batch”. Som standard kører en ufuldstændig stak videre, når der ikke er kommet nye genstande i 10 sekunder.

- **Slagterier** (slaughterhouse) viser, hvor mange dyr du har, og kan følge koloniens grænser for automatisk slagtning. Det vælger du under ”Slaughter”. [Interaktiv demo](https://umanamente.github.io/rfe/guide/slaughter/)

- **Byggekurerer og byggekaravaner** (construction courier, construction caravan) kan hente materialer fra et arkivlager (archival storage unit). Forbind det under ”Links”. [Læs mere](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Genstande på bånd og i arkivlagre** tæller nu med i ressourcelisten. Ordrer med ”gør indtil du har X” tæller også genstande på bånd med. Kolonister skal stadig bruge en port for at få fat i genstande i arkivlagre.

- **Bor** kan markere nye klumper til transport. Slå ”Haul chunks” til på et sneglebor (auger drill), et pulsbor Mk.I (pulse drill Mk.I) eller et plasmabor (plasma drill).

- **Kværnen til næringspasta** fra Vanilla Nutrient Paste Expanded tager nu mad fra smarte fødetragte (smart hopper) og fra I/O-porte i output-tilstand.

### Rettet

- **Gravships** beholder deres lagerenheder og last, når du gemmer under flyvningen, indlæser spillet og lander.

- **Kolonister** kunne før komme til at sulte, fordi deres måltid lå ved en avanceret I/O-port (advanced I/O port), de ikke kunne nå. Det sker ikke længere. [Bag kulisserne](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Porte** beholder deres forbindelser, også når deres lagerenhed er på et andet kort. [Bag kulisserne](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Ordrer** kan bruge en lagerenhed, der er muret inde, gennem en avanceret I/O-port, når ”Toggle the Advanced IO CanReach Patch” er slået til. Indstillingen er som standard slået fra.

- **Ordrer med et målantal** tæller ikke længere produkter inde i en montagemaskine (assembler) to gange.

- **Arkivlagre** skal have strøm for at tage imod leveringer og indgå i handel. Leveringer kræver også, at der er plads, og at kolonister kan komme til.

- **Sølv** i lagerenheder med strøm bliver nu brugt, når du betaler for tjenester.

- **Porte i output-tilstand** udleverer nu nedpakkede bygninger fra et digitalt lager (digital storage unit).

- **Droner** virker igen, når du har fjernet et mod, der havde givet dem en opgave. De beholder det, de bærer på.

- **Store arkivlagre** sløver spillet mindre end før. Spillet tjekker ikke længere hver eneste stak hele tiden. [Bag kulisserne](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Værd at vide

- **Arme og maskiner med en grænse**, men uden en zone, stopper måske tidligere end før, fordi genstande på bånd og i arkivlagre nu tæller med. Det kan du slå fra i modindstillingerne. [Læs mere](https://umanamente.github.io/rfe/help/mod-settings/)

- Slå ”Unload storage units before deconstruction” til i modindstillingerne, hvis du vil springe valget over. Indstillingen erstatter den gamle mulighed for at beholde genstandene.

- Knappen ”Extraction” på overførselsarme hedder nu ”Arm settings”. Arme i ældre gemte spil beholder deres valg.

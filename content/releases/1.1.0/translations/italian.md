<!-- English text 6238207ae745. Warning: Attenzione -->
*Tradotto dall’inglese. Se qualcosa non è chiaro, consulta la [versione inglese](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## I bracci tengono le scorte, i nastri attraversano i muri, i depositi aspettano

I bracci possono tenere rifornita una macchina e i nastri possono attraversare una base già finita. Se smonti un deposito, di norma il contenuto non viene più distrutto.

> [!WARNING]
> Le regole di macellazione della colonia non proteggono gli animali addestrati. Controlla i limiti prima di attivarle in un macello.

### In evidenza

**Scorta accanto a una macchina**\
![Scorta accanto a una macchina](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Un braccio di trasferimento può rifornire l'uscita fino ad avere il numero scelto di ciascun oggetto, poi si ferma. Per esempio, tiene 20 unità di un ingrediente accanto a una macchina. Scegli «Tieni una scorta» in «Regola braccio», oppure «A lotti» per spostare ogni volta un numero di oggetti a tua scelta. [Demo interattiva](https://umanamente.github.io/rfe/guide/pullers/) · [Dietro le quinte](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Nastri oltre gli ostacoli**\
![Nastri oltre gli ostacoli](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Trascina un nastro attraverso un muro, oppure sotto una macchina o un altro nastro, fino a una casella libera. Il gioco prepara il progetto del nastro a parete o del tunnel. Se c'è roccia naturale, scavala prima. Dopo un tunnel, collega alla corrente la linea che prosegue. [Demo interattiva](https://umanamente.github.io/rfe/guide/belts/) · [Dietro le quinte](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**I depositi aspettano la tua scelta**\
Quando smonti, impacchetti o sposti un deposito, ora il lavoro comincia solo quando il deposito è vuoto. Passa il mouse sul segnale di pausa che lo sovrasta per scegliere se aspettare, scaricare lì intorno gli oggetti o distruggerli. [Leggi tutto](https://umanamente.github.io/rfe/devices/storage/) · [Dietro le quinte](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Altre novità

- **Il deposito digitale refrigerato** e la porta I/O refrigerata ora raffreddano gli oggetti senza bisogno di una mod per i frigoriferi. [Leggi tutto](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **I nastri** possono raccogliere un numero a scelta di oggetti o una pila piena con «Lotto». Di norma, una pila incompleta parte dopo 10 secondi senza nuovi oggetti.

- **I macelli** mostrano quanti animali hai e possono seguire i limiti di macellazione automatica della colonia. Puoi scegliere in «Macello». [Demo interattiva](https://umanamente.github.io/rfe/guide/slaughter/)

- **Corrieri e carovane da costruzione** possono prendere materiali da un deposito d'archivio. Collegalo in «Rete». [Leggi tutto](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Gli oggetti sui nastri e nei depositi d'archivio** ora contano nell'elenco delle risorse. Anche gli ordini «ripetere fino ad avere X» tengono conto dei nastri. Per gli oggetti nei depositi d'archivio, ai coloni serve ancora una porta.

- **Le trivelle** possono contrassegnare i nuovi blocchi per il trasporto. Attiva «Trasporta blocchi» su una trivella a coclea, una trivella a impulsi Mk.I o una trivella al plasma.

- **Il macinatore di pasta nutriente** di Vanilla Nutrient Paste Expanded prende il cibo dalle tramogge intelligenti e dalle porte I/O in modalità di uscita.

### Correzioni

- **I vascelli gravitazionali** conservano depositi e carico se salvi in volo, carichi la partita e atterri.

- **I coloni** non soffrono più la fame quando il loro pasto si trova in una porta I/O avanzata che non possono raggiungere. [Dietro le quinte](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Le porte** mantengono i collegamenti quando il loro deposito si trova su un'altra mappa. [Dietro le quinte](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Gli ordini** possono usare un deposito chiuso tra i muri tramite una porta I/O avanzata, se l'opzione «Patch per l'accesso tramite porte I/O avanzate» è attiva. Di norma è disattivata.

- **Gli ordini con un obiettivo** non contano più due volte i prodotti dentro un assemblatore.

- **I depositi d'archivio** ricevono consegne e permettono di commerciare solo se hanno corrente. Per le consegne devono anche avere posto ed essere accessibili ai coloni.

- **L'argento** nei depositi alimentati ora viene usato per pagare i servizi.

- **Le porte in modalità di uscita** ora consegnano gli edifici impacchettati che si trovano in un deposito digitale.

- **I droni** ora funzionano anche dopo la rimozione di una mod che aveva assegnato loro un lavoro. Conservano quello che trasportano.

- **I grandi depositi d'archivio** rallentano meno il gioco, che non controlla più di continuo ogni pila. [Dietro le quinte](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Buono a sapersi

- **I bracci e le macchine con un limite** ma senza una zona possono fermarsi prima, perché ora vengono contati anche gli oggetti sui nastri e nei depositi d'archivio. Puoi disattivare questo conteggio nelle impostazioni della mod. [Leggi tutto](https://umanamente.github.io/rfe/help/mod-settings/)

- Per saltare la scelta, attiva «Svuota i depositi prima dello smontaggio» nelle impostazioni della mod. Sostituisce la vecchia opzione per conservare gli oggetti.

- Il pulsante «Prelievo» dei bracci di trasferimento ora si chiama «Regola braccio». Nei vecchi salvataggi i bracci mantengono la scelta già fatta.

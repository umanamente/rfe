<!-- English text 6238207ae745. Warning: Aviso -->
*Traduzido do inglês. Se algo não estiver claro, consulta a [versão em inglês](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Braços mantêm o stock, tapetes atravessam paredes, armazéns esperam

Os braços podem manter uma máquina abastecida e os tapetes podem atravessar uma base já construída. Por predefinição, desconstruir um armazém já não destrói o que está lá dentro.

> [!WARNING]
> As regras de abate da colónia não protegem os animais treinados. Verifica os limites antes de ativares estas regras num matadouro.

### Destaques

**Stock junto a uma máquina**\
![Stock junto a uma máquina](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Um braço de transferência (transfer arm) pode repor na saída a quantidade que escolheres de cada item e depois parar. Por exemplo, mantém 20 unidades de um ingrediente junto a uma máquina. Escolhe «Keep stocked» em «Arm settings», ou «Batches» para mover a quantidade que quiseres de cada vez. [Demonstração interativa](https://umanamente.github.io/rfe/guide/pullers/) · [Nos bastidores](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Tapetes que passam obstáculos**\
![Tapetes que passam obstáculos](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Arrasta um tapete rolante (conveyor belt) através de uma parede, ou por baixo de uma máquina ou de outro tapete, até uma célula livre. O jogo planeia o tapete de parede ou o túnel. Se houver rocha natural, escava-a primeiro. Depois de um túnel, liga a continuação da linha à energia. [Demonstração interativa](https://umanamente.github.io/rfe/guide/belts/) · [Nos bastidores](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**O armazém espera pela tua escolha**\
Desconstruir, embalar ou mover um armazém agora só avança quando ele estiver vazio. Aponta para o sinal de pausa por cima dele e escolhe entre esperar, descarregar os itens à volta ou destruí-los. [Ler mais](https://umanamente.github.io/rfe/devices/storage/) · [Nos bastidores](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Outras novidades

- **O armazém digital refrigerado** (refrigerated digital storage unit) e a porta E/S refrigerada (fridge I/O port) agora refrigeram os itens sem precisarem de um mod de frigoríficos. [Ler mais](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Os tapetes** podem juntar uma quantidade à tua escolha ou uma pilha completa com «Batch». Por predefinição, uma pilha incompleta segue caminho ao fim de 10 segundos sem itens novos.

- **Os matadouros** (slaughterhouse) mostram quantos animais tens e podem seguir os limites de abate automático da colónia. Faz a tua escolha no separador «Slaughter». [Demonstração interativa](https://umanamente.github.io/rfe/guide/slaughter/)

- **Os estafetas e as caravanas de construção** (construction courier e construction caravan) podem ir buscar materiais a um armazém de arquivo (archival storage unit). Liga-o no separador «Links». [Ler mais](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Os itens nos tapetes e nos armazéns de arquivo** agora contam para a lista de recursos. As tarefas «fazer até teres X» também contam o que está nos tapetes. Os colonos continuam a precisar de uma porta E/S para chegar aos itens dos armazéns de arquivo.

- **As brocas** podem marcar para transporte os novos pedaços que extraem. Ativa «Haul chunks» numa broca helicoidal (auger drill), numa broca de impulsos Mk.I (pulse drill Mk.I) ou numa broca de plasma (plasma drill).

- **O triturador de pasta** do Vanilla Nutrient Paste Expanded vai buscar comida a alimentadores inteligentes (smart hopper) e a portas E/S (I/O port) em modo de saída.

### Correções

- **As gravinaves** mantêm os armazéns e a carga quando gravas em voo, carregas o jogo e aterras.

- **Os colonos** já não passam fome por terem a refeição à espera numa porta E/S avançada (advanced I/O port) a que não conseguem chegar. [Nos bastidores](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **As portas E/S** mantêm as ligações quando o armazém a que pertencem está noutro mapa. [Nos bastidores](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **As tarefas** podem usar um armazém isolado por paredes através de uma porta E/S avançada quando a opção «Toggle the Advanced IO CanReach Patch» está ativada. Por predefinição, está desativada.

- **As tarefas com objetivo** já não contam duas vezes os produtos que estão dentro de um montador.

- **Os armazéns de arquivo** precisam de energia para receber entregas e fazer comércio. Para as entregas, também é preciso que haja espaço e que os colonos consigam lá chegar.

- **A prata** guardada em armazéns com energia já serve para pagar serviços.

- **As portas E/S em modo de saída** já entregam edifícios embalados que estejam num armazém digital.

- **Os drones** voltam a funcionar depois de removeres um mod que lhes tinha atribuído um trabalho. Continuam com o que estavam a transportar.

- **Os armazéns de arquivo grandes** abrandam menos o jogo, que já não está sempre a verificar todas as pilhas. [Nos bastidores](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Convém saber

- **Os braços e as máquinas com limite** e sem zona podem parar mais cedo, porque os itens nos tapetes e nos armazéns de arquivo agora contam. Podes desativar isto nas definições do mod. [Ler mais](https://umanamente.github.io/rfe/help/mod-settings/)

- Ativa «Unload storage units before deconstruction» nas definições do mod para não teres de escolher. Esta opção substitui a antiga, que conservava os itens.

- O botão «Extraction» dos braços de transferência agora chama-se «Arm settings». Nos jogos gravados mais antigos, os braços mantêm a escolha que tinham.

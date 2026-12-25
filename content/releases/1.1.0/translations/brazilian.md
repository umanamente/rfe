<!-- English text 6238207ae745. Warning: Aviso -->
*Traduzido do inglês. Se algo não estiver claro, veja a [versão em inglês](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Braços mantêm reserva, esteiras atravessam paredes, depósitos esperam

Os braços podem manter uma máquina abastecida, e as esteiras podem atravessar uma base já pronta. Por padrão, desmontar um depósito não destrói mais o que está dentro dele.

> [!WARNING]
> As regras de abate da colônia não protegem animais treinados. Confira os limites antes de ativar essas regras em um matadouro.

### Destaques

**Reserva ao lado da máquina**\
![Reserva ao lado da máquina](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Um braço de transferência pode reabastecer a saída até a quantidade escolhida de cada item e parar. Por exemplo, ele mantém 20 unidades de um ingrediente junto a uma máquina. Em “Ajustes do braço”, escolha “Manter reserva”, ou “Em lotes” para mover uma quantidade escolhida por vez. [Demonstração interativa](https://umanamente.github.io/rfe/guide/pullers/) · [Bastidores](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Esteiras que passam por obstáculos**\
![Esteiras que passam por obstáculos](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Arraste uma esteira até uma célula livre, atravessando uma parede ou passando por baixo de uma máquina ou de outra esteira. O jogo planeja a esteira de parede ou o túnel. Rocha natural precisa ser minerada antes, e o trecho depois de um túnel precisa ser ligado à energia. [Demonstração interativa](https://umanamente.github.io/rfe/guide/belts/) · [Bastidores](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**O depósito espera sua escolha**\
Agora, um depósito só é desmontado, desinstalado ou movido quando fica vazio. Aponte para o sinal de pausa acima dele e escolha se quer esperar, descarregar os itens em volta ou destruí-los. [Leia mais](https://umanamente.github.io/rfe/devices/storage/) · [Bastidores](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Outras novidades

- **O armazenamento digital refrigerado** e a porta E/S refrigerada agora resfriam os itens mesmo sem um mod de geladeira. [Leia mais](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **As esteiras** podem juntar uma quantidade escolhida ou uma pilha cheia com o botão “Lote”. Por padrão, uma pilha incompleta sai após 10 segundos sem itens novos.

- **Os matadouros** mostram quantos animais você tem e podem seguir os limites de abate automático da colônia. Escolha em “Abate”. [Demonstração interativa](https://umanamente.github.io/rfe/guide/slaughter/)

- **As carroças mensageiras e as caravanas de construção** podem pegar materiais de um depósito de arquivo. Conecte-o em “Rede”. [Leia mais](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Os itens em esteiras e em depósitos de arquivo** agora contam na lista de recursos. As tarefas “Fazer Até Ter X” também contam o que está nas esteiras. Os colonos ainda precisam de uma porta E/S para pegar os itens dos depósitos de arquivo.

- **As brocas** podem marcar pedaços novos para transporte. Ative “Transportar pedaços” em uma broca helicoidal, broca de pulso Mk.I ou broca de plasma.

- **O moedor de pasta** do Vanilla Nutrient Paste Expanded pega comida de funis inteligentes e de portas E/S em modo de saída.

### Correções

- **As gravinaves** mantêm os depósitos e a carga quando você salva em voo, carrega o jogo e pousa.

- **Os colonos** não ficam mais com fome por causa de uma refeição parada em uma porta E/S avançada que eles não conseguem alcançar. [Bastidores](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **As portas E/S** mantêm suas conexões enquanto o depósito delas está em outro mapa. [Bastidores](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **As tarefas** podem usar um depósito isolado por paredes através de uma porta E/S avançada quando a opção “Patch de acesso pelas portas E/S avançadas” está ativada. Ela vem desativada por padrão.

- **As tarefas com meta** não contam mais em dobro os produtos dentro de um montador.

- **Os depósitos de arquivo** só recebem entregas e participam do comércio quando têm energia. As entregas também exigem espaço livre e acesso para os colonos.

- **A prata** em depósitos com energia agora é usada para pagar serviços.

- **As portas E/S em modo de saída** agora entregam construções desinstaladas de um armazenamento digital.

- **Os drones** voltam a funcionar depois que você remove um mod que tinha dado um trabalho a eles. O que estavam carregando não se perde.

- **Os depósitos de arquivo grandes** agora pesam menos no desempenho. O jogo não verifica mais todas as pilhas o tempo todo. [Bastidores](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Bom saber

- **Braços e máquinas com limite**, mas sem área de estoque definida, podem parar mais cedo, porque os itens em esteiras e em depósitos de arquivo agora contam. Dá para desativar isso nas configurações do mod. [Leia mais](https://umanamente.github.io/rfe/help/mod-settings/)

- Para pular a escolha, ative “Esvaziar os depósitos antes de desmontar” nas configurações do mod. Essa opção substitui a antiga, que mantinha os itens.

- O botão “Retirada” dos braços de transferência agora se chama “Ajustes do braço”. Em jogos salvos antigos, os braços mantêm a escolha que tinham.

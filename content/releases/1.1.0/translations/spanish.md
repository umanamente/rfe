<!-- English text 6238207ae745. Warning: Aviso -->
*Traducido del inglés. Si algo no queda claro, consulta la [versión en inglés](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Brazos con reserva, cintas que cruzan muros y almacenes que esperan

Los brazos pueden mantener abastecida una máquina y las cintas pueden cruzar una base ya terminada. Desmontar un almacén ya no destruye su contenido por defecto.

> [!WARNING]
> Las reglas de sacrificio de la colonia no protegen a los animales adiestrados. Revisa los límites antes de activar estas reglas en un matadero.

### Lo más destacado

**Reserva junto a la máquina**\
![Reserva junto a la máquina](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Un brazo de transferencia puede reponer objetos en su salida hasta la cantidad que elijas de cada uno y luego parar. Por ejemplo, mantiene 20 unidades de un ingrediente junto a una máquina. Elige «Mantener reserva» en «Ajustes del brazo», o «Por lotes» para mover una cantidad concreta cada vez. [Demo interactiva](https://umanamente.github.io/rfe/guide/pullers/) · [Cómo se hizo](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Cintas que salvan obstáculos**\
![Cintas que salvan obstáculos](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Arrastra una cinta a través de un muro, o por debajo de una máquina o de otra cinta, hasta una casilla libre. El juego planifica la cinta transportadora de pared o el túnel. Si hay roca natural, excávala antes. Después de un túnel, conecta el siguiente tramo a la red eléctrica. [Demo interactiva](https://umanamente.github.io/rfe/guide/belts/) · [Cómo se hizo](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**El almacén espera tu decisión**\
Si mandas desmontar, empaquetar o mover un almacén, ahora no se hace hasta que esté vacío. Pasa el ratón por la señal de pausa que tiene encima y elige: esperar, descargar los objetos alrededor o destruirlos. [Leer más](https://umanamente.github.io/rfe/devices/storage/) · [Cómo se hizo](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Más novedades

- **El almacén digital refrigerado** y el puerto E/S refrigerado ahora enfrían sus objetos sin necesidad de un mod de neveras. [Leer más](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Las cintas** pueden reunir una cantidad concreta o una pila completa con «Lote». Por defecto, una pila incompleta sale tras 10 segundos sin objetos nuevos.

- **Los mataderos** muestran cuántos animales tienes y pueden seguir los límites de sacrificio automático de la colonia. Elígelo en «Sacrificio». [Demo interactiva](https://umanamente.github.io/rfe/guide/slaughter/)

- **Los mensajeros y las caravanas de construcción** pueden tomar materiales de un almacén de archivo. Conéctalo en «Red». [Leer más](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Los objetos en cintas y en almacenes de archivo** ahora aparecen en el recuento de la lista de recursos. Los proyectos con «hacer hasta tener X» también cuentan lo que hay en las cintas. Los colonos siguen necesitando un puerto para sacar objetos de un almacén de archivo.

- **Los taladros** pueden marcar los trozos nuevos para transportarlos. Activa «Transportar trozos» en un taladro de barrena, un taladro de pulsos Mk.I o un taladro de plasma.

- **La trituradora de pasta** de Vanilla Nutrient Paste Expanded toma comida de las tolvas inteligentes y de los puertos E/S en modo de salida.

### Corregido

- **Las gravinaves** conservan sus almacenes y su carga si guardas en pleno vuelo, cargas la partida y aterrizas.

- **Los colonos** ya no pasan hambre por tener la comida en un puerto E/S avanzado al que no pueden llegar. [Cómo se hizo](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Los puertos** conservan sus conexiones mientras su almacén está en otro mapa. [Cómo se hizo](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Los proyectos** pueden usar un almacén encerrado entre muros a través de un puerto E/S avanzado si activas «Parche de acceso mediante puertos E/S avanzados». Por defecto está desactivado.

- **Los proyectos con un objetivo de cantidad** ya no cuentan dos veces los productos que están dentro de un ensamblador.

- **Los almacenes de archivo** solo aceptan entregas y permiten comerciar si tienen energía. Para las entregas, además, debe haber sitio y los colonos deben poder llegar.

- **La plata** guardada en almacenes con energía ahora sirve para pagar servicios.

- **Los puertos de salida** ahora entregan los edificios empaquetados de un almacén digital.

- **Los drones** vuelven a funcionar aunque hayas quitado un mod que les había dado un trabajo. Conservan lo que llevan encima.

- **Los almacenes de archivo grandes** ralentizan menos la partida. El juego ya no comprueba todas las pilas a cada momento. [Cómo se hizo](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Conviene saber

- **Los brazos y las máquinas con un límite** pero sin zona pueden parar antes, porque ahora también cuentan los objetos en cintas y en almacenes de archivo. Puedes desactivarlo en los ajustes del mod. [Leer más](https://umanamente.github.io/rfe/help/mod-settings/)

- Activa «Vaciar los almacenes antes de desmontarlos» en los ajustes del mod si no quieres tener que elegir. Sustituye a la antigua opción de conservar los objetos.

- El botón «Extracción» de los brazos de transferencia ahora se llama «Ajustes del brazo». Los brazos de partidas guardadas anteriores conservan lo que tenían elegido.

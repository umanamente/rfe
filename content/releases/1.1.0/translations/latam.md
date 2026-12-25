<!-- English text 6238207ae745. Warning: Advertencia -->
*Traducido del inglés. Si algo no queda claro, consulta la [versión en inglés](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Los brazos mantienen reservas, las cintas cruzan paredes y los almacenes esperan

Los brazos pueden mantener abastecida una máquina y las cintas pueden atravesar una base ya terminada. Por defecto, desmontar un almacén ya no destruye su contenido.

> [!WARNING]
> Las reglas de sacrificio de la colonia no protegen a los animales entrenados. Revisa los límites antes de activarlas en un matadero.

### Lo más destacado

**Reserva junto a una máquina**\
![Reserva junto a una máquina](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Un brazo de transferencia puede llenar su salida hasta la cantidad que elijas de cada objeto y luego detenerse. Por ejemplo, mantiene 20 unidades de un ingrediente junto a una máquina. Elige “Mantener reserva” en “Ajustes del brazo”, o “Por lotes” para mover la cantidad que quieras cada vez. [Demo interactiva](https://umanamente.github.io/rfe/guide/pullers/) · [Cómo se hizo](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Cintas que superan obstáculos**\
![Cintas que superan obstáculos](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Arrastra una cinta a través de una pared, o por debajo de una máquina o de otra cinta, hasta una casilla libre. El juego planifica la cinta de pared o el túnel. Si hay roca natural, mínala primero. Conecta a la red eléctrica las cintas que siguen después de un túnel. [Demo interactiva](https://umanamente.github.io/rfe/guide/belts/) · [Cómo se hizo](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Los almacenes esperan tu decisión**\
Si ordenas desmontar, empacar o mover un almacén, el trabajo ahora espera a que esté vacío. Apunta a la señal de pausa que aparece encima para elegir entre esperar, dejar los objetos alrededor o destruirlos. [Leer más](https://umanamente.github.io/rfe/devices/storage/) · [Cómo se hizo](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Más novedades

- **El almacén digital refrigerado** y el puerto E/S refrigerado ahora enfrían sus objetos sin necesidad de un mod de refrigeradores. [Leer más](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Las cintas** pueden reunir una cantidad elegida o una pila completa con “Lote”. Por defecto, una pila incompleta sale tras 10 segundos sin objetos nuevos.

- **Los mataderos** muestran cuántos animales tienes y pueden seguir los límites de sacrificio automático de la colonia. Elígelo en “Sacrificio”. [Demo interactiva](https://umanamente.github.io/rfe/guide/slaughter/)

- **Los mensajeros y las caravanas de construcción** pueden tomar materiales de un almacén de archivo. Conéctalo en “Red”. [Leer más](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Los objetos en cintas y en almacenes de archivo** ahora cuentan en la lista de recursos. Los proyectos de “hacer hasta tener X” también cuentan lo que hay en las cintas. Los colonos siguen necesitando un puerto para los objetos de un almacén de archivo.

- **Los taladros** pueden marcar los trozos nuevos para transportarlos. Activa “Transportar trozos” en un taladro de barrena, un taladro de pulsos Mk.I o un taladro de plasma.

- **La trituradora de pasta** de Vanilla Nutrient Paste Expanded toma comida de las tolvas inteligentes y de los puertos E/S en modo de salida.

### Correcciones

- **Las gravinaves** conservan sus almacenes y su carga cuando guardas en pleno vuelo, cargas la partida y aterrizas.

- **Los colonos** ya no se quedan con hambre por tener su comida en un puerto E/S avanzado al que no pueden llegar. [Cómo se hizo](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Los puertos** conservan sus enlaces mientras su almacén está en otro mapa. [Cómo se hizo](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Los proyectos** pueden usar un almacén encerrado entre paredes a través de un puerto E/S avanzado si activas “Parche de acceso mediante puertos E/S avanzados”. Esta opción viene desactivada por defecto.

- **Los proyectos con un objetivo** ya no cuentan dos veces los productos que están dentro de un ensamblador.

- **Los almacenes de archivo** solo reciben entregas y sirven para comerciar si tienen energía. Para las entregas también hace falta espacio y que los colonos tengan acceso.

- **La plata** guardada en almacenes con energía ahora sirve para pagar servicios.

- **Los puertos de salida** ahora entregan los edificios empacados que hay en un almacén digital.

- **Los drones** vuelven a funcionar cuando quitas un mod que les había dado un trabajo. Conservan lo que llevan.

- **Los almacenes de archivo grandes** ralentizan menos el juego, que ya no revisa todas las pilas a cada momento. [Cómo se hizo](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Conviene saber

- **Los brazos y las máquinas con límite** pero sin zona pueden detenerse antes, porque ahora también cuentan los objetos en cintas y en almacenes de archivo. Puedes desactivarlo en los ajustes del mod. [Leer más](https://umanamente.github.io/rfe/help/mod-settings/)

- Activa “Vaciar los almacenes antes de desmontarlos” en los ajustes del mod para saltarte la elección. Esta opción reemplaza a la antigua, que conservaba los objetos.

- El botón “Extracción” de los brazos de transferencia ahora se llama “Ajustes del brazo”. En partidas guardadas antiguas, los brazos conservan lo que tenían elegido.

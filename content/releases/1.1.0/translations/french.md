<!-- English text 6238207ae745. Warning: Attention -->
*Traduit de l’anglais. Si un passage n’est pas clair, consultez la [version anglaise](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Les bras gardent une réserve, les convoyeurs traversent les murs, le stockage attend

Les bras peuvent garder une machine approvisionnée, et les convoyeurs peuvent traverser une base déjà construite. Démonter une unité de stockage ne détruit plus son contenu par défaut.

> [!WARNING]
> Les règles d'abattage de la colonie ne protègent pas les animaux dressés. Vérifiez les limites avant d'activer ces règles dans un abattoir.

### Points forts

**Une réserve près de la machine**\
![Une réserve près de la machine](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Un bras de transfert peut réapprovisionner sa sortie jusqu'au nombre choisi de chaque objet, puis s'arrêter. Par exemple, il garde 20 unités d'un ingrédient près d'une machine. Choisissez « Garder en réserve » dans « Réglages du bras », ou « Par lots » pour déplacer un nombre choisi à la fois. [Démo interactive](https://umanamente.github.io/rfe/guide/pullers/) · [Dans les coulisses](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Des convoyeurs qui passent les obstacles**\
![Des convoyeurs qui passent les obstacles](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Tracez un convoyeur à travers un mur, ou sous une machine ou un autre convoyeur, jusqu'à une case libre. Le jeu place les plans du convoyeur mural ou du tunnel. Minez d'abord la roche naturelle, et raccordez au courant la ligne à la sortie d'un tunnel. [Démo interactive](https://umanamente.github.io/rfe/guide/belts/) · [Dans les coulisses](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Le stockage attend votre choix**\
Une unité de stockage n'est plus démontée, désinstallée ou déplacée avant d'être vide. Passez la souris sur le symbole de pause au-dessus d'elle pour choisir : attendre, déposer les objets autour ou les détruire. [Lire la suite](https://umanamente.github.io/rfe/devices/storage/) · [Dans les coulisses](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Autres nouveautés

- **Le stockage numérique réfrigéré** et le port E/S réfrigéré gardent maintenant leurs objets au froid sans mod de frigo. [Lire la suite](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Les convoyeurs** peuvent réunir un nombre choisi d'objets ou une pile pleine avec « Lot ». Par défaut, une pile incomplète part après 10 secondes sans nouvel objet.

- **Les abattoirs** affichent combien d'animaux vous avez et peuvent suivre les limites d'abattage automatique de la colonie. Le choix se fait dans « Abattage ». [Démo interactive](https://umanamente.github.io/rfe/guide/slaughter/)

- **Les courriers et caravanes de construction** peuvent prendre des matériaux dans une unité d'archivage. Reliez-la dans « Réseau ». [Lire la suite](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Les objets sur les convoyeurs et dans les unités d'archivage** comptent maintenant dans la liste des ressources. Les tâches « répéter jusqu'à en avoir X » comptent aussi les objets sur les convoyeurs. Pour les objets archivés, les colons ont toujours besoin d'un port.

- **Les foreuses** peuvent marquer les nouveaux blocs pour le transport. Activez « Transporter les blocs » sur une foreuse à tarière, une foreuse à impulsions Mk.I ou une foreuse à plasma.

- **Le broyeur de pâte** de Vanilla Nutrient Paste Expanded prend la nourriture dans les trémies intelligentes et dans les ports E/S en mode sortie.

### Corrections

- **Les vaisseaux gravitationnels** gardent leurs unités de stockage et leur cargaison quand vous sauvegardez en vol, chargez la partie, puis atterrissez.

- **Les colons** ne se retrouvent plus affamés à cause d'un repas qui les attend à un port E/S avancé hors d'atteinte. [Dans les coulisses](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Les ports** gardent leurs liaisons quand leur unité de stockage se trouve sur une autre carte. [Dans les coulisses](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Les tâches** peuvent utiliser une unité de stockage emmurée via un port E/S avancé quand l'option « Correctif d'accès par les ports E/S avancés » est activée. Elle est désactivée par défaut.

- **Les tâches avec un objectif** ne comptent plus deux fois les produits qui se trouvent dans un assembleur.

- **Les unités d'archivage** ont besoin de courant pour recevoir des livraisons et commercer. Pour les livraisons, il faut aussi de la place et un accès pour les colons.

- **L'argent** rangé dans les unités de stockage alimentées en courant sert maintenant à payer les services.

- **Les ports en mode sortie** fournissent maintenant les bâtiments désinstallés rangés dans un stockage numérique.

- **Les drones** fonctionnent à nouveau après le retrait d'un mod qui leur avait donné une tâche. Ils gardent ce qu'ils transportent.

- **Les grandes unités d'archivage** ralentissent moins le jeu, qui ne vérifie plus toutes les piles en permanence. [Dans les coulisses](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Bon à savoir

- **Les bras et les machines avec une limite** mais sans zone peuvent s'arrêter plus tôt, car les objets sur les convoyeurs et dans les unités d'archivage comptent désormais. Vous pouvez désactiver cela dans les options du mod. [Lire la suite](https://umanamente.github.io/rfe/help/mod-settings/)

- Activez « Vider les stockages avant le démontage » dans les options du mod pour ne plus avoir à choisir. Cette option remplace l'ancienne, qui permettait de garder les objets.

- Le bouton « Extraction » des bras de transfert s'appelle maintenant « Réglages du bras ». Dans les anciennes sauvegardes, les bras gardent leur choix.

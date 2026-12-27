<!-- English text 16c22c1b0ad7. Warning:  -->
*Käännetty englannista. Jos jokin on epäselvää, katso [englanninkielinen versio](https://umanamente.github.io/rfe/releases/1.2.0/).*

RimFactory Evolved 1.2.0

## Ongelmista voi ilmoittaa pelissä, ja sato menee hihnoille

Voit ilmoittaa ongelmasta suoraan pelissä ilman käyttäjätiliä. Sato, kivilohkareet, malmi, villa ja maito menevät nyt ulostulon kohdalla olevalle hihnalle eivätkä sen alle.

### Kohokohdat

**Ilmoita suoraan pelistä**\
![Ilmoita suoraan pelistä](https://umanamente.github.io/rfe/releases/1.2.0/report.jpg)\
Jos kone ei toimi niin kuin pitäisi, napsauta pientä ötökkäkuvaketta sen tietoruudussa tai valitse modin asetuksista ”Ilmoita ongelmasta”. Et tarvitse käyttäjätiliä, ja kehittäjän vastaukset näkyvät pelin päävalikossa. Ilmoitus sisältää pelin lokin, modiluettelon ja siirtokunnassa myös kuvakaappauksen, jonka voit jättää pois. [Lue lisää](https://umanamente.github.io/rfe/help/mod-settings/)

### Muuta uutta

- **Kokoonpanokoneet** näyttävät oppimansa reseptit Nice Bill Tab -modin tilausluettelossa.

### Korjattu

- **Nanoviljelijät, kaira- ja pulssiporat**, keritsimet, lypsykoneet ja eläintuotteiden keräimet laittavat tuotteensa ulostulon kohdalla olevalle hihnalle. Aiemmin tuotteet päätyivät hihnan alle.\
  ![Nanoviljelijät, kaira- ja pulssiporat](https://umanamente.github.io/rfe/releases/1.2.0/harvest.jpg)

- **Lennokkiviljelijät** täyttävät suuret paljaat pellot nopeammin. Nyt lennokit kylvävät jo löydettyjä tyhjiä ruutuja samalla, kun asema tarkistaa, onko pellolla kypsää satoa.

- **Varastot** eivät enää näytä sisältöään pitkänä pinojen rivinä kartan poikki, kun käytössä on 3D-modi IsoRim.

- **Valittujen koneiden ulostuloruudut** pysyvät näkyvissä, vaikka niiden päällä olisi hihna. Aiemmin hihna peitti merkinnän.\
  ![Valittujen koneiden ulostuloruudut](https://umanamente.github.io/rfe/releases/1.2.0/marker.jpg)

- **Insanity-lisäosan atomirekonstruktori** löytää esineet nyt myös silloin, kun kirjoitat hakuun isoja kirjaimia.

### Hyvä tietää

- **Täysi hihna** voi nyt pysäyttää nanoviljelijät, kaira- ja pulssiporat, keritsimet, lypsykoneet ja eläintuotteiden keräimet väliaikaisesti. Eläimet pitävät villansa ja maitonsa, kunnes hihnalla on taas tilaa.

- **GitHubin tai Steamin kautta tehdyt ilmoitukset** ovat julkisia, ja GitHubiin tarvitaan tili. Ilmoitusikkunassa on molemmat vaihtoehdot siltä varalta, ettei suora lähetys toimi.

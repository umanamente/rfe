<!-- English text 6238207ae745. Warning: Varoitus -->
*Käännetty englannista. Jos jokin on epäselvää, katso [englanninkielinen versio](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Varret pitävät varastoa yllä, hihnat kulkevat seinien läpi, varasto odottaa

Varret voivat pitää koneen varaston täynnä, ja hihnat voi vetää valmiin tukikohdan läpi. Varaston purkaminen ei enää oletuksena tuhoa sen sisältöä.

> [!WARNING]
> Siirtokunnan teurastussäännöt eivät suojele koulutettuja eläimiä. Tarkista rajat, ennen kuin otat säännöt käyttöön teurastamossa.

### Tärkeimmät uutuudet

**Varasto koneen vieressä**\
![Varasto koneen vieressä](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Siirtovarsi voi täydentää lähtöä, kunnes siinä on valittu määrä jokaista esinettä, ja pysähtyä sitten. Se pitää esimerkiksi 20 kappaletta raaka-ainetta koneen vieressä. Valitse ikkunassa ”Varren asetukset” tehtäväksi ”Pidä varasto”. Jos haluat siirtää valitun määrän kerralla, valitse ”Erissä”. [Interaktiivinen demo](https://umanamente.github.io/rfe/guide/pullers/) · [Kulissien takana](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Hihnat esteiden ohi**\
![Hihnat esteiden ohi](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Vedä hihna seinän läpi tai koneen tai toisen hihnan ali vapaaseen ruutuun. Peli merkitsee seinäkuljetinhihnan tai tunnelin rakennettavaksi. Louhi luonnonkivi ensin, ja kytke tunnelin jälkeinen linja sähköverkkoon. [Interaktiivinen demo](https://umanamente.github.io/rfe/guide/belts/) · [Kulissien takana](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Varasto odottaa valintaasi**\
Varaston purkaminen, pakkaaminen tai siirtäminen odottaa nyt, kunnes varasto on tyhjä. Vie osoitin varaston yllä olevan taukomerkin päälle ja valitse, haluatko odottaa, siirtää esineet varaston ympärille vai tuhota ne. [Lue lisää](https://umanamente.github.io/rfe/devices/storage/) · [Kulissien takana](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Muuta uutta

- **Jäähdytetty digitaalinen varasto** ja jäähdytetty tulo-/lähtöportti pitävät nyt esineensä kylminä ilman jääkaappimodia. [Lue lisää](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Hihnat** voivat kerätä valitun määrän tai täyden pinon. Tämä valitaan painikkeella ”Erä”. Oletuksena vajaa pino lähtee, kun uusia esineitä ei ole tullut 10 sekuntiin.

- **Teurastamot** näyttävät, montako eläintä sinulla on, ja voivat noudattaa siirtokunnan automaattisen teurastuksen rajoja. Tee valinta välilehdellä ”Teurastus”. [Interaktiivinen demo](https://umanamente.github.io/rfe/guide/slaughter/)

- **Rakennuskuriirit ja rakennuskaravaanit** voivat ottaa materiaaleja arkistovarastosta. Yhdistä varasto välilehdellä ”Verkko”. [Lue lisää](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Hihnoilla ja arkistovarastoissa olevat esineet** lasketaan nyt mukaan resurssiluetteloon. Myös tilaukset, joissa on valittu ”tee, kunnes on X”, ottavat hihnoilla olevat esineet huomioon. Arkistovaraston esineisiin siirtokuntalaiset pääsevät edelleen käsiksi vain portin kautta.

- **Porat** voivat merkitä uudet lohkareet kannettaviksi. Kytke ”Kanna lohkareet” päälle kairaporassa, pulssipora Mk.I:ssä tai plasmaporassa.

- **Vanilla Nutrient Paste Expanded -modin tahnamylly** ottaa ruokaa älykkäistä suppiloista ja lähtötilassa olevista tulo-/lähtöporteista.

### Korjattu

- **Painovoima-alukset** säilyttävät varastonsa ja lastinsa, kun tallennat lennon aikana, lataat pelin ja laskeudut.

- **Siirtokuntalaiset** eivät enää jää nälkäisiksi sen takia, että heidän ateriansa odottaa edistyneessä tulo-/lähtöportissa, johon he eivät pääse. [Kulissien takana](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Portit** säilyttävät yhteytensä, vaikka niiden varasto on toisella kartalla. [Kulissien takana](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Tilaukset** voivat käyttää seinien taakse suljettua varastoa edistyneen tulo-/lähtöportin kautta, kun ”Korjaus: pääsy edistyneiden tulo-/lähtöporttien kautta” on päällä. Oletuksena se on pois päältä.

- **Tilaukset, joissa on tavoitemäärä,** eivät enää laske kokoonpanokoneen sisällä olevia tuotteita kahteen kertaan.

- **Arkistovarastoihin** voi tehdä toimituksia ja niiden kautta voi käydä kauppaa vain, kun niissä on virtaa. Toimituksiin tarvitaan myös tilaa, ja siirtokuntalaisten on päästävä varastolle.

- **Hopea** kelpaa nyt palvelujen maksuun myös varastosta, jossa on virtaa.

- **Lähtöportit** luovuttavat nyt pakattuja rakennuksia digitaalisesta varastosta.

- **Lennokit** eivät enää jää toimimattomiksi, kun poistat modin, joka oli antanut niille työtehtävän. Ne säilyttävät kantamansa esineet.

- **Suuret arkistovarastot** hidastavat peliä vähemmän. Peli ei enää tarkista jokaista pinoa koko ajan. [Kulissien takana](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Hyvä tietää

- **Varret ja koneet, joilla on raja** mutta ei aluetta, voivat pysähtyä aiemmin kuin ennen, koska hihnoilla ja arkistovarastoissa olevat esineet lasketaan nyt mukaan. Tämän voi kytkeä pois päältä modin asetuksissa. [Lue lisää](https://umanamente.github.io/rfe/help/mod-settings/)

- Jos haluat ohittaa valinnan, kytke modin asetuksissa päälle ”Tyhjennä varastot ennen purkamista”. Se korvaa vanhan asetuksen, joka säilytti esineet.

- Siirtovarsien painike ”Otto” on nyt nimeltään ”Varren asetukset”. Vanhempien tallennusten varret säilyttävät valintansa.

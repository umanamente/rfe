<!-- English text 25ed8a29c05f. Warning:  -->
*Käännetty englannista. Jos jokin on epäselvää, katso [englanninkielinen versio](https://umanamente.github.io/rfe/releases/1.3.0/).*

RimFactory Evolved 1.3.0

## Vaunut kulkevat sähköllä, ja lennokit raivaavat rakennuspaikat

Rakennuskuriirit ja rakennuskaravaanit latautuvat nyt virtajohdoista sekä pysäköitynä että ajossa. Pysäköidyn vaunun lennokit kaatavat puut, jotka ovat rakennussuunnitelmiesi tiellä.

### Tärkeimmät uutuudet

**Vaunut kulkevat sähköllä**\
![Vaunut kulkevat sähköllä](https://umanamente.github.io/rfe/releases/1.3.0/charging.jpg)\
Kuriireilla ja karavaaneilla on nyt akku. Vaunu lataa sitä virtajohdosta enintään 6 ruudun päästä, sekä pysäköitynä että ajossa. Biopolttoainetta kuluu vain, kun akku on tyhjä. Kun varaus on vähissä, vaunu ajaa virtajohtoja seuraten tai pysähtyy johdon viereen lataamaan. [Lue lisää](https://umanamente.github.io/rfe/devices/logistics/wagons/)

**Lennokit raivaavat rakennuspaikan**\
![Lennokit raivaavat rakennuspaikan](https://umanamente.github.io/rfe/releases/1.3.0/trees.jpg)\
Pysäköidyn vaunun lennokit kaatavat puut rakennussuunnitelmiesi kohdalta, siirtävät puutavaran ja muut esineet sivuun ja tuovat sitten materiaalit. Jos lennokkeja on kaksi tai kolme, yksi jää vapaaksi toimituksia varten. Vaunussa on oltava modernisointi ”Lennokkitelakka”.

**Kaikki vaunut samassa ikkunassa**\
![Kaikki vaunut samassa ikkunassa](https://umanamente.github.io/rfe/releases/1.3.0/wagons.jpg)\
Valitse vaunu ja sitten ”Vaunun ikkuna”, niin näet vaunun akun, modernisoinnit ja asetukset sekä sen, miksi vaunu odottaa. ”Kaikki vaunut” näyttää luettelon ja pienen kartan siirtokunnasta. Tämä näkymä avautuu alapalkin painikkeesta, jossa on betonimyllyn kuva.

### Muuta uutta

- **Kuriireille ja karavaaneille** on kaksi uutta modernisointia. ”Akku” varastoi enemmän energiaa ja latautuu jopa 12 ruudun päästä. ”Virtayhteys” lataa vaunua yhdistettyjen varastojen kautta miltä etäisyydeltä tahansa.

- **Tankkauskoneet** lataavat Combat Extended -modin asetorneihin, kranaatinheittimiin ja automaattilataajiin valitsemasi ammukset. Jos valitset toisen ammuslajin, ne poistavat vanhat ammukset. [Lue lisää](https://umanamente.github.io/rfe/help/compatibility/)

- **Älykkäät kierrätyskoneet** jättävät Combat Extended -modin ammukset rauhaan, ja lennokit noudattavat sen panssari- ja lähitaistelusääntöjä.

- **Vaunut, joiden energia ei riitä** matkaan, muistavat käskysi. Ne lähtevät itsestään, kun ne on ladattu tai tankattu.

- **Ajossa oleville vaunuille** voi antaa uusia asetuksia ja lisätä modernisointeja jonoon. Voit myös poistaa jonosta yhden modernisoinnin ja säilyttää muut.

- **Virtajohdot** hohtavat, kun ne lataavat vaunua. Punainen katkoviiva ilmestyy, kun lähin johto on hieman liian kaukana.

- **Jokaisella vaunulla** on nimi ja numero, esimerkiksi Kuriiri 2. Voit vaihtaa nimen napsauttamalla kynää vaunun ikkunassa.

### Korjattu

- **Kranaatinheittimet** saavat kranaatteja tankkauskoneesta myös silloin, kun siirtokuntalainen käyttää niitä. Tämä toimii myös ilman Combat Extended -modia.

- **Lennokit** eivät enää laukaise ansoja, vaan lentävät niiden yli.

### Hyvä tietää

- **Kuriirit ja karavaanit** ottavat lähellä olevasta virtajohdosta enintään 10 000 W, kunnes ne ovat täynnä. Ne voivat tyhjentää siirtokuntasi akut 20 prosenttiin asti ja ottavat sen jälkeen vain ylijäämävirtaa.

- **Langattomat toimitukset ja lennokit** odottavat, kun kuriirin tai karavaanin akku ja biopolttoaine ovat vähissä. Loput energiasta säästetään ajamiseen.

- **Vaunujen vanhat välilehdet**, kuten ”Kuorma” ja ”Verkko”, ovat poistuneet. Niiden asetukset ovat nyt kohdassa ”Vaunun ikkuna”. ”Langaton toimitus” löytyy kohdasta ”Lisää asetuksia”.

- **Tell the Modder** on toinen modi, jolla ilmoitetaan ongelmista. Jos molemmat modit ovat käytössä, näkyvissä on vain sen ötökkäkuvake. Painike ”Ilmoita ongelmasta” on silloin piilotettu tämän modin asetuksista.

<!-- English text 6238207ae745. Warning: Uyarı -->
*İngilizceden çevrilmiştir. Anlaşılmayan bir yer varsa [İngilizce sürüme](https://umanamente.github.io/rfe/releases/1.1.0/) bakın.*

RimFactory Evolved 1.1.0

## Kollar stok tutuyor, bantlar duvarları aşıyor, depolar bekliyor

Kollar makinelerin stokunu tamamlayabiliyor, bantlar da bitmiş bir üssün içinden geçebiliyor. Bir depoyu sökmek artık varsayılan olarak içindekileri yok etmiyor.

> [!WARNING]
> Koloninin kesim kuralları eğitilmiş hayvanları korumaz. Bu kuralları bir mezbahada açmadan önce sınırları kontrol edin.

### Öne çıkanlar

**Makinenin yanında stok**\
![Makinenin yanında stok](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Aktarma kolu (transfer arm), çıkışındaki her eşyayı seçtiğiniz sayıya tamamlayıp durabiliyor. Örneğin bir makinenin yanında bir malzemeden hep 20 tane bulunduruyor. Bunun için “Arm settings” penceresinde “Keep stocked” seçeneğini seçin. Her seferinde belirli sayıda eşya taşıtmak isterseniz “Batches” seçeneğini kullanın. [Etkileşimli demo](https://umanamente.github.io/rfe/guide/pullers/) · [Perde arkası](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Engelleri aşan bantlar**\
![Engelleri aşan bantlar](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Bandı bir duvarın içinden, bir makinenin ya da başka bir bandın altından geçirip boş bir hücreye sürükleyin. Duvar bandını veya tüneli oyun planlar. Önce doğal kayayı kazın, tünelden sonraki hattı da elektriğe bağlayın. [Etkileşimli demo](https://umanamente.github.io/rfe/guide/belts/) · [Perde arkası](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Depolar sizin seçiminizi bekliyor**\
Bir depoyu sökme, paketleme veya taşıma işi artık depo boşalana kadar bekliyor. Fareyle deponun üstündeki duraklatma işaretinin üzerine gelin. Beklemeyi, eşyaları deponun çevresine boşaltmayı ya da yok etmeyi seçebilirsiniz. [Devamını oku](https://umanamente.github.io/rfe/devices/storage/) · [Perde arkası](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Diğer yenilikler

- **Soğutmalı dijital depo** (refrigerated digital storage unit) ve soğutmalı G/Ç portu (fridge I/O port) artık buzdolabı moduna gerek kalmadan eşyaları soğutuyor. [Devamını oku](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Bantlar**, “Batch” ile seçtiğiniz miktarı ya da tam bir istifi biriktirebiliyor. Varsayılan ayarda, 10 saniye boyunca yeni eşya gelmezse eksik istif yola çıkıyor.

- **Mezbahalar** (slaughterhouse) kaç hayvanınız olduğunu gösteriyor ve koloninin otomatik kesim sınırlarına uyabiliyor. Seçimi “Slaughter” sekmesinde yapın. [Etkileşimli demo](https://umanamente.github.io/rfe/guide/slaughter/)

- **İnşaat kuryeleri ve inşaat kervanları** (construction courier, construction caravan) arşiv deposundan (archival storage unit) malzeme alabiliyor. Depoyu “Links” sekmesinde bağlayın. [Devamını oku](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Bantlardaki ve arşiv depolarındaki eşyalar** artık kaynak listesinde sayılıyor. “X tane oluncaya kadar yap” siparişleri bantları da sayıyor. Kolonicilerin arşiv deposundaki eşyaları alması için hâlâ bir port gerekiyor.

- **Matkaplar**, çıkardıkları yeni yığınları taşınmak üzere işaretleyebiliyor. Burgulu matkapta (auger drill), darbeli matkap Mk.I’de (pulse drill Mk.I) veya plazma matkabında (plasma drill) “Haul chunks” düğmesini açın.

- **Vanilla Nutrient Paste Expanded modundaki macun öğütücü** artık akıllı besleyicilerden (smart hopper) ve çıkış modundaki G/Ç portlarından yiyecek alıyor.

### Düzeltilenler

- **Gravgemiler**, uçuş sırasında kaydedip oyunu yükledikten sonra iniş yaptığınızda artık depolarını ve kargolarını koruyor.

- **Koloniciler** artık yemekleri ulaşamadıkları bir gelişmiş G/Ç portunda (advanced I/O port) bekliyor diye aç kalmıyor. [Perde arkası](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Portlar**, depoları başka bir haritadayken artık bağlantılarını koruyor. [Perde arkası](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Siparişler**, “Toggle the Advanced IO CanReach Patch” açıkken duvarlarla kapatılmış bir depoyu gelişmiş G/Ç portu üzerinden kullanabiliyor. Bu seçenek varsayılan olarak kapalı.

- **Hedef sayısı olan siparişler**, montaj makinesinin içindeki ürünleri artık iki kez saymıyor.

- **Arşiv depoları** yalnızca elektrik varken teslimat alıyor ve ticarette kullanılabiliyor. Teslimat için depoda yer olması ve kolonicilerin depoya ulaşabilmesi de gerekiyor.

- **Elektriği olan depolardaki gümüş** artık hizmetlerin ödemesinde kullanılıyor.

- **Çıkış portları** artık dijital depodaki (digital storage unit) paketlenmiş binaları da veriyor.

- **Dronlar**, kendilerine iş veren bir modu kaldırdığınızda da artık çalışıyor. Taşıdıkları eşyalar üzerlerinde kalıyor.

- **Büyük arşiv depoları** oyunu daha az yavaşlatıyor. Oyun artık her istifi sürekli kontrol etmiyor. [Perde arkası](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Bilmekte fayda var

- **Sınır koyduğunuz kollar ve makineler**, bölge seçilmemişse daha erken durabilir. Çünkü artık bantlardaki ve arşiv depolarındaki eşyalar da sayılıyor. Bunu mod ayarlarından kapatabilirsiniz. [Devamını oku](https://umanamente.github.io/rfe/help/mod-settings/)

- Depoyu sökerken seçim yapmak istemiyorsanız mod ayarlarında “Unload storage units before deconstruction” seçeneğini açın. Bu ayar, eşyaları korumaya yarayan eski seçeneğin yerini aldı.

- Aktarma kollarındaki “Extraction” düğmesinin adı artık “Arm settings”. Eski kayıtlardaki kollar seçimlerini koruyor.

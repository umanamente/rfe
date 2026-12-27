<!-- English text 25ed8a29c05f. Warning:  -->
*İngilizceden çevrilmiştir. Anlaşılmayan bir yer varsa [İngilizce sürüme](https://umanamente.github.io/rfe/releases/1.3.0/) bakın.*

RimFactory Evolved 1.3.0

## Elektrikli vagonlar ve inşaat alanlarını temizleyen drone'lar

İnşaat kuryeleri (construction courier) ve inşaat kervanları (construction caravan) artık park hâlindeyken de yoldayken de elektrik kablolarından şarj oluyor. Park hâlindeki vagonların drone'ları, taslaklarınıza engel olan ağaçları kesiyor.

### Öne çıkanlar

**Vagonlar elektrikle çalışıyor**\
![Vagonlar elektrikle çalışıyor](https://umanamente.github.io/rfe/releases/1.3.0/charging.jpg)\
Kuryelerin ve kervanların artık bir bataryası var. Park hâlindeyken de yoldayken de en fazla 6 kare uzaktaki bir elektrik kablosundan şarj oluyorlar. Kimyakıtı yalnızca batarya boşalınca kullanıyorlar. Şarjı azalan vagon kabloları takip ediyor ya da şarj olmak için bir kablonun yanında duruyor. [Devamını oku](https://umanamente.github.io/rfe/devices/logistics/wagons/)

**Drone'lar alanı temizliyor**\
![Drone'lar alanı temizliyor](https://umanamente.github.io/rfe/releases/1.3.0/trees.jpg)\
Park hâlindeki vagonun drone'ları taslaklarınızın üzerindeki ağaçları kesiyor, odunları ve diğer eşyaları kenara çekiyor, ardından malzemeleri taşıyor. İki veya üç drone varsa biri teslimat için boşta kalıyor. Bunun için vagonda “Drone bay” geliştirmesi olmalı.

**Tüm vagonlar tek pencerede**\
![Tüm vagonlar tek pencerede](https://umanamente.github.io/rfe/releases/1.3.0/wagons.jpg)\
Bir vagonda “Wagon window” seçeneğine tıklayınca bataryasını, geliştirmelerini, ayarlarını ve neden beklediğini görürsünüz. “All wagons” ise vagonların listesini ve koloninin küçük bir haritasını gösteriyor. Bu görünümü alt çubuktaki beton mikseri simgeli düğmeyle açabilirsiniz.

### Diğer yenilikler

- **Kuryeler ve kervanlar** için iki yeni geliştirme var. “Battery” daha fazla enerji depoluyor ve 12 kareye kadar uzaktaki kablolardan şarj olmayı sağlıyor. “Power link” ise vagonu bağlı depolar üzerinden her mesafeden şarj ediyor.

- **Yakıt ikmal cihazları** (fueling dispenser) taretlere, havanlara ve Combat Extended'ın otomatik yükleyicilerine seçtiğiniz mühimmatı yüklüyor. Başka bir tür seçerseniz eski mühimmatı boşaltıyorlar. [Devamını oku](https://umanamente.github.io/rfe/help/compatibility/)

- **Akıllı geri dönüştürücüler** (smart recycler) Combat Extended mühimmatına dokunmuyor. Drone'lar da o modun zırh ve yakın dövüş kurallarına uyuyor.

- **Yola yetecek enerjisi olmayan vagonlar** verdiğiniz emri unutmuyor. Şarj olunca ya da yakıt alınca kendiliğinden yola çıkıyorlar.

- **Hareket hâlindeki vagonların** da ayarlarını değiştirebilir, geliştirme sırasına yenilerini ekleyebilirsiniz. Ayrıca sıradaki geliştirmelerden birini çıkarıp diğerlerini tutabilirsiniz.

- **Elektrik kabloları** bir vagonu şarj ederken parlıyor. En yakın kablo menzilin biraz dışında kalıyorsa kırmızı kesik çizgiler beliriyor.

- **Her vagonun** bir adı ve numarası var, örneğin Courier 2. Adını değiştirmek için penceresindeki kalem simgesine tıklayın.

### Düzeltilenler

- **Havanlar** artık başlarında bir kolonici varken de yakıt ikmal cihazından mermi alıyor. Bu, Combat Extended olmadan da çalışıyor.

- **Drone'lar** artık tuzakları tetiklemiyor, üzerlerinden uçup geçiyor.

### Bilmekte fayda var

- **Kuryeler ve kervanlar** bir kablonun yakınındayken, dolana kadar 10.000 W'a varan güç çekiyor. Koloninizin bataryalarını %20'ye inene kadar boşaltabilirler. Ondan sonra yalnızca fazla elektriği alırlar.

- **Kablosuz teslimat ve drone'lar**, kuryenin ya da kervanın bataryası ve kimyakıtı azaldığında bekliyor. Kalanı sürüş için ayrılıyor.

- **Eski vagon sekmeleri** kaldırıldı, “Supplies” ve “Links” de bunların arasında. Ayarlarını artık “Wagon window” içinde bulabilirsiniz. “Wireless delivery” ayarı “More settings” altında.

- **Tell the Modder**, sorun bildirmeye yarayan başka bir mod. İki mod da etkinse böcek simgesi yalnızca onda görünüyor. Mod ayarlarındaki “Report a problem” düğmesi de bu durumda gizleniyor.

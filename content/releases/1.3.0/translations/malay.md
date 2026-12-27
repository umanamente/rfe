<!-- English text 25ed8a29c05f. Warning:  -->
*Diterjemahkan daripada bahasa Inggeris. Jika ada yang kurang jelas, lihat [versi bahasa Inggeris](https://umanamente.github.io/rfe/releases/1.3.0/).*

RimFactory Evolved 1.3.0

## Wagon elektrik, dan dron yang membersihkan tapak binaan

Wagon kurier dan wagon pembinaan besar kini mengecas daripada konduit kuasa, sama ada semasa parkir atau dalam perjalanan. Dron dari wagon yang diparkir menebang pokok yang menghalang blueprint anda.

### Sorotan

**Wagon berkuasa elektrik**\
![Wagon berkuasa elektrik](https://umanamente.github.io/rfe/releases/1.3.0/charging.jpg)\
Wagon kurier (Construction courier) dan wagon pembinaan besar (Construction caravan) kini ada bateri. Kedua-duanya mengecas daripada konduit kuasa (Power conduit) dalam jarak 6 petak, sama ada semasa parkir atau bergerak. Chemfuel hanya digunakan apabila bateri habis. Kalau bateri lemah, wagon akan bergerak mengikut laluan konduit atau berhenti di sebelah konduit untuk mengecas. [Baca selanjutnya](https://umanamente.github.io/rfe/devices/logistics/wagons/)

**Dron membersihkan tapak**\
![Dron membersihkan tapak](https://umanamente.github.io/rfe/releases/1.3.0/trees.jpg)\
Dron dari wagon yang diparkir menebang pokok pada blueprint anda, mengalihkan kayu dan barang lain ke tepi, kemudian menghantar bahan binaan. Kalau ada dua atau tiga dron, satu dikhaskan untuk penghantaran. Wagon itu perlu ada naik taraf “Drone bay”.

**Semua wagon dalam satu tetingkap**\
![Semua wagon dalam satu tetingkap](https://umanamente.github.io/rfe/releases/1.3.0/wagons.jpg)\
Pilih “Wagon window” pada wagon untuk melihat bateri, naik taraf, tetapan dan sebab wagon itu menunggu. “All wagons” memaparkan senarai wagon dan peta kecil koloni. Butang bergambar pengadun konkrit di bar bawah membuka paparan ini.

### Lagi yang baharu

- **Wagon kurier dan wagon pembinaan besar** mendapat dua naik taraf baharu. “Battery” menyimpan lebih banyak tenaga dan jarak capaiannya sehingga 12 petak. “Power link” mengecas wagon melalui storan yang dipautkan, tidak kira berapa jauh.

- **Dispenser bahan api** (Fueling dispenser) mengisi turet, mortar dan pengisi automatik Combat Extended dengan peluru yang anda pilih. Kalau anda memilih jenis lain, dispenser akan mengeluarkan peluru lama. [Baca selanjutnya](https://umanamente.github.io/rfe/help/compatibility/)

- **Mesin kitar semula pintar** (Smart recycler) tidak mengusik peluru Combat Extended. Dron pula mengikut peraturan perisai dan serangan jarak dekat mod itu.

- **Wagon yang tidak cukup tenaga** untuk sesuatu perjalanan tetap mengekalkan arahan anda. Wagon akan bertolak sendiri selepas dicas atau diisi bahan api.

- **Wagon yang sedang bergerak** boleh menerima tetapan baharu, dan naik taraf boleh ditambah ke baris gilirnya. Anda juga boleh membuang satu naik taraf daripada baris gilir dan mengekalkan yang lain.

- **Konduit kuasa** menyala semasa mengecas wagon. Garis putus-putus merah muncul apabila konduit terdekat berada sedikit di luar jarak capaian.

- **Setiap wagon** ada nama dan nombor, contohnya Courier 2. Klik ikon pensel dalam tetingkap wagon untuk menukar namanya.

### Dibaiki

- **Mortar** kini menerima peluru daripada dispenser bahan api walaupun sedang dikendalikan oleh kolonis. Ini juga berfungsi tanpa Combat Extended.

- **Dron** tidak lagi mencetuskan perangkap. Dron terbang di atasnya.

### Perlu diketahui

- **Wagon kurier dan wagon pembinaan besar** yang berada dekat konduit menarik kuasa sehingga 10,000 W sampai baterinya penuh. Wagon boleh menyedut bateri koloni anda sehingga tinggal 20%. Selepas itu, wagon hanya mengambil kuasa lebihan.

- **Penghantaran tanpa wayar dan dron** wagon kurier atau wagon pembinaan besar akan menunggu apabila bateri dan chemfuel wagon itu tinggal sedikit. Bakinya disimpan untuk perjalanan.

- **Tab wagon yang lama**, seperti “Supplies” dan “Links”, sudah tiada. Tetapannya kini ada dalam “Wagon window”. Cari “Wireless delivery” di bawah “More settings”.

- **Tell the Modder** ialah mod lain untuk melaporkan masalah. Kalau kedua-dua mod aktif, hanya ikon pepijat daripada Tell the Modder yang dipaparkan. “Report a problem” dalam tetapan mod pula disembunyikan.

<!-- English text 25ed8a29c05f. Warning:  -->
*Diterjemahkan dari bahasa Inggris. Jika ada yang kurang jelas, lihat [versi bahasa Inggris](https://umanamente.github.io/rfe/releases/1.3.0/).*

RimFactory Evolved 1.3.0

## Gerobak bertenaga listrik dan drone yang membersihkan lahan bangunan

Gerobak konstruksi sedang dan besar sekarang mengisi daya dari kabel listrik, baik saat parkir maupun di perjalanan. Drone dari gerobak yang sedang parkir menebang pohon yang menghalangi blueprint kamu.

### Sorotan

**Gerobak bertenaga listrik**\
![Gerobak bertenaga listrik](https://umanamente.github.io/rfe/releases/1.3.0/charging.jpg)\
Gerobak konstruksi sedang (construction courier) dan gerobak konstruksi besar (construction caravan) sekarang punya baterai. Dayanya diisi dari kabel listrik (power conduit) dalam jarak 6 petak, baik saat parkir maupun berjalan. Chemfuel baru dipakai kalau baterainya kosong. Kalau dayanya tinggal sedikit, gerobak berjalan menyusuri kabel listrik atau berhenti di sampingnya untuk mengisi daya. [Selengkapnya](https://umanamente.github.io/rfe/devices/logistics/wagons/)

**Drone membersihkan lahan**\
![Drone membersihkan lahan](https://umanamente.github.io/rfe/releases/1.3.0/trees.jpg)\
Drone dari gerobak yang sedang parkir menebang pohon di area blueprint kamu, menyingkirkan kayu dan barang lain, lalu mengantar material. Kalau ada dua atau tiga drone, satu selalu disisakan untuk pengantaran. Gerobaknya perlu upgrade “Drone bay”.

**Semua gerobak dalam satu jendela**\
![Semua gerobak dalam satu jendela](https://umanamente.github.io/rfe/releases/1.3.0/wagons.jpg)\
Pilih “Wagon window” pada sebuah gerobak untuk melihat baterai, upgrade, pengaturan, dan alasan gerobak itu menunggu. “All wagons” menampilkan daftar gerobak dan peta kecil koloni. Untuk membukanya, klik tombol bergambar molen beton di bilah bawah layar.

### Fitur baru lainnya

- **Gerobak konstruksi sedang dan besar** punya dua upgrade baru. “Battery” menyimpan lebih banyak energi dan menjangkau kabel listrik sampai 12 petak. “Power link” mengisi daya gerobak lewat penyimpanan yang terhubung, dari jarak berapa pun.

- **Mesin pengisi bahan bakar (fueling dispenser)** memasok amunisi pilihan kamu ke turret, mortir, dan pengisi amunisi otomatis dari Combat Extended. Kalau kamu memilih jenis lain, amunisi yang lama dikeluarkan. [Selengkapnya](https://umanamente.github.io/rfe/help/compatibility/)

- **Mesin daur ulang pintar (smart recycler)** tidak menyentuh amunisi Combat Extended. Drone juga mengikuti aturan armor dan pertarungan jarak dekat dari mod itu.

- **Gerobak yang kekurangan energi** untuk perjalanannya tetap mengingat perintah kamu. Begitu daya atau bahan bakarnya terisi, gerobak berangkat sendiri.

- **Gerobak yang sedang berjalan** bisa diberi pengaturan baru, dan upgrade bisa ditambahkan ke antreannya. Kamu juga bisa menghapus satu upgrade dari antrean tanpa menghapus yang lain.

- **Kabel listrik** menyala saat mengisi daya gerobak. Garis putus-putus merah muncul kalau kabel terdekat sedikit terlalu jauh.

- **Setiap gerobak** punya nama dan nomor, misalnya Courier 2. Klik ikon pensil di jendelanya untuk mengganti nama.

### Perbaikan

- **Mortir** sekarang tetap diisi peluru oleh mesin pengisi bahan bakar meski sedang dioperasikan kolonis. Ini juga berfungsi tanpa Combat Extended.

- **Drone** tidak lagi memicu jebakan, tetapi terbang di atasnya.

### Perlu diketahui

- **Gerobak konstruksi sedang dan besar** di dekat kabel listrik menarik daya sampai 10.000 W hingga terisi penuh. Baterai koloni kamu bisa terkuras sampai tersisa 20%. Setelah itu, gerobak hanya mengambil daya yang berlebih.

- **Pengiriman nirkabel dan drone** dari gerobak konstruksi sedang atau besar berhenti sementara kalau baterai dan chemfuel gerobaknya menipis. Sisa energinya disimpan untuk berjalan.

- **Tab gerobak yang lama**, seperti “Supplies” dan “Links”, sudah tidak ada. Pengaturannya sekarang ada di “Wagon window”. Cari “Wireless delivery” di bagian “More settings”.

- **Tell the Modder** adalah mod lain untuk melaporkan masalah. Kalau kedua mod aktif, hanya ikon serangga dari mod itu yang tampil, dan “Report a problem” di pengaturan mod ini disembunyikan.

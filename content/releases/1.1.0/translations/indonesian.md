<!-- English text 6238207ae745. Warning: Peringatan -->
*Diterjemahkan dari bahasa Inggris. Jika ada yang kurang jelas, lihat [versi bahasa Inggris](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Lengan menjaga stok, konveyor menembus dinding, gudang menunggu

Lengan pemindah bisa menjaga stok bahan di mesin, dan konveyor bisa melintasi markas yang sudah jadi. Secara default, membongkar gudang tidak lagi menghancurkan isinya.

> [!WARNING]
> Aturan auto-slaughter koloni tidak melindungi hewan yang sudah dilatih. Periksa dulu batasnya sebelum mengaktifkan aturan ini di rumah jagal.

### Sorotan

**Stok di samping mesin**\
![Stok di samping mesin](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Lengan pemindah (transfer arm) bisa mengisi ulang tempat output-nya sampai jumlah yang kamu tentukan untuk tiap barang, lalu berhenti. Misalnya, lengan menjaga agar selalu ada 20 unit suatu bahan di mesin. Pilih “Keep stocked” di “Arm settings”, atau “Batches” untuk memindahkan barang dalam jumlah tertentu sekali jalan. [Demo interaktif](https://umanamente.github.io/rfe/guide/pullers/) · [Di balik layar](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Konveyor melewati rintangan**\
![Konveyor melewati rintangan](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Tarik jalur konveyor (conveyor belt) menembus dinding atau lewat di bawah mesin maupun konveyor lain, sampai ke petak kosong. Game akan merencanakan konveyor dinding atau terowongannya. Kalau ada batu alam, tambang dulu. Jalur setelah terowongan perlu disambungkan ke listrik. [Demo interaktif](https://umanamente.github.io/rfe/guide/belts/) · [Di balik layar](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Gudang menunggu pilihanmu**\
Kalau kamu membongkar, mengemas, atau memindahkan gudang, prosesnya kini menunggu sampai gudang itu kosong. Arahkan kursor ke tanda jeda di atasnya, lalu pilih: tunggu, keluarkan isinya ke sekitar gudang, atau hancurkan isinya. [Selengkapnya](https://umanamente.github.io/rfe/devices/storage/) · [Di balik layar](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Hal baru lainnya

- **Gudang pendingin digital** (refrigerated digital storage unit) dan port I/O pendingin (fridge I/O port) kini mendinginkan isinya tanpa perlu mod kulkas. [Selengkapnya](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Konveyor** bisa mengumpulkan barang sampai jumlah tertentu atau satu stack penuh lewat “Batch”. Secara default, stack yang belum penuh akan diberangkatkan setelah 10 detik tanpa barang baru.

- **Rumah jagal** (slaughterhouse) menampilkan jumlah hewanmu dan bisa mengikuti batas auto-slaughter koloni. Pilihannya ada di “Slaughter”. [Demo interaktif](https://umanamente.github.io/rfe/guide/slaughter/)

- **Gerobak konstruksi sedang dan besar** (construction courier dan construction caravan) bisa mengambil bahan dari gudang arsip digital (archival storage unit). Sambungkan di “Links”. [Selengkapnya](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Barang di konveyor dan gudang arsip** kini ikut dihitung di daftar sumber daya. Bill “Do until you have X” juga menghitung barang di konveyor. Kolonis tetap butuh port untuk mengambil barang dari gudang arsip.

- **Bor** bisa menandai bongkahan baru untuk diangkut. Aktifkan “Haul chunks” di bor ulir (auger drill), bor pulsa Mk.I (pulse drill Mk.I), atau bor plasma (plasma drill).

- **Penggiling pasta nutrisi** (paste grinder) dari Vanilla Nutrient Paste Expanded bisa mengambil makanan dari corong pintar (smart hopper) dan dari port I/O (I/O port) dalam mode output.

### Perbaikan

- **Gravship** tidak lagi kehilangan gudang dan muatannya kalau kamu menyimpan game saat terbang, memuatnya lagi, lalu mendarat.

- **Kolonis** tidak lagi kelaparan karena makanannya menunggu di port I/O canggih (advanced I/O port) yang tidak bisa mereka jangkau. [Di balik layar](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Port** tetap tersambung ke gudangnya selama gudang itu berada di map lain. [Di balik layar](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Bill** bisa memakai gudang yang terhalang dinding lewat port I/O canggih kalau “Toggle the Advanced IO CanReach Patch” aktif. Secara default, opsi ini nonaktif.

- **Bill dengan target** tidak lagi menghitung dua kali produk di dalam mesin perakit.

- **Gudang arsip digital** hanya bisa menerima kiriman dan dipakai berdagang kalau ada listrik. Untuk kiriman, harus ada juga ruang kosong dan akses bagi kolonis.

- **Perak** di gudang yang dialiri listrik kini terpakai untuk membayar layanan.

- **Port output** kini bisa mengeluarkan bangunan yang sudah dikemas dari gudang digital.

- **Drone** kini bisa bekerja lagi setelah kamu menghapus mod yang tadinya memberinya tugas. Barang bawaannya tidak hilang.

- **Gudang arsip yang besar** tidak lagi memperlambat game separah dulu. Game tidak lagi terus-menerus memeriksa setiap stack. [Di balik layar](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Perlu diketahui

- **Lengan dan mesin yang punya batas** tapi tanpa zona bisa berhenti lebih awal, karena barang di konveyor dan gudang arsip kini ikut dihitung. Ini bisa dimatikan di pengaturan mod. [Selengkapnya](https://umanamente.github.io/rfe/help/mod-settings/)

- Kalau tidak mau memilih setiap kali membongkar gudang, aktifkan “Unload storage units before deconstruction” di pengaturan mod. Opsi ini menggantikan opsi lama untuk mempertahankan isi gudang.

- Tombol “Extraction” di lengan pemindah kini bernama “Arm settings”. Lengan di save lama tetap memakai pilihan sebelumnya.

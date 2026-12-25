<!-- English text 6238207ae745. Warning: Amaran -->
*Diterjemahkan daripada bahasa Inggeris. Jika ada yang kurang jelas, lihat [versi bahasa Inggeris](https://umanamente.github.io/rfe/releases/1.1.0/).*

RimFactory Evolved 1.1.0

## Lengan menjaga stok, tali sawat menembusi dinding, storan menunggu

Lengan boleh memastikan stok di mesin sentiasa cukup, dan tali sawat boleh merentasi pangkalan yang sudah siap. Secara lalai, membongkar unit storan tidak lagi memusnahkan isinya.

> [!WARNING]
> Peraturan sembelihan koloni tidak melindungi haiwan yang sudah dilatih. Semak hadnya sebelum anda menghidupkan peraturan ini di rumah sembelih.

### Sorotan

**Stok di sebelah mesin**\
![Stok di sebelah mesin](https://umanamente.github.io/rfe/live/scenes/pullers.webp)\
Lengan pemindah (transfer arm) boleh mengisi semula tempat outputnya sehingga cukup bilangan yang anda pilih bagi setiap item, kemudian berhenti. Contohnya, lengan boleh memastikan sentiasa ada 20 unit bahan tertentu di mesin. Pilih “Keep stocked” dalam “Arm settings”, atau “Batches” untuk memindahkan bilangan yang anda pilih setiap kali. [Demo interaktif](https://umanamente.github.io/rfe/guide/pullers/) · [Di sebalik tabir](https://umanamente.github.io/rfe/decisions/extraction-and-power/)

**Tali sawat melepasi halangan**\
![Tali sawat melepasi halangan](https://umanamente.github.io/rfe/live/scenes/belts.webp)\
Seret tali sawat (conveyor belt) menembusi dinding, atau di bawah mesin atau tali sawat lain, hingga ke petak kosong. Permainan akan merancang tali sawat dinding (wall belt) atau terowong. Korek batu semula jadi dahulu, dan sambungkan laluan selepas terowong kepada bekalan kuasa. [Demo interaktif](https://umanamente.github.io/rfe/guide/belts/) · [Di sebalik tabir](https://umanamente.github.io/rfe/decisions/drawing-belts/)

**Storan menunggu pilihan anda**\
Apabila anda membongkar, membungkus atau memindahkan unit storan, kerja itu kini menunggu sehingga unit tersebut kosong. Halakan kursor pada tanda jeda di atasnya, kemudian pilih sama ada mahu menunggu, mengeluarkan item ke sekelilingnya atau memusnahkan item itu. [Baca selanjutnya](https://umanamente.github.io/rfe/devices/storage/) · [Di sebalik tabir](https://umanamente.github.io/rfe/decisions/taking-apart-a-full-store/)

### Lain-lain yang baharu

- **Unit storan digital sejuk** (refrigerated digital storage unit) dan port I/O sejuk (fridge I/O port) kini menyejukkan item di dalamnya tanpa mod peti sejuk. [Baca selanjutnya](https://umanamente.github.io/rfe/devices/storage/prfcool-dsu/)

- **Tali sawat** boleh mengumpulkan jumlah yang anda pilih atau satu tindanan penuh dengan “Batch”. Secara lalai, tindanan yang belum penuh akan bergerak selepas 10 saat tanpa item baharu.

- **Rumah sembelih** (slaughterhouse) menunjukkan bilangan haiwan anda dan boleh mengikut had sembelihan automatik koloni. Buat pilihan dalam “Slaughter”. [Demo interaktif](https://umanamente.github.io/rfe/guide/slaughter/)

- **Wagon kurier dan wagon pembinaan besar** (construction courier dan construction caravan) boleh mengambil bahan dari unit storan arkib (archival storage unit). Sambungkan unit itu dalam “Links”. [Baca selanjutnya](https://umanamente.github.io/rfe/devices/logistics/wagons/)

- **Item di atas tali sawat dan dalam storan arkib** kini dikira dalam senarai sumber. Bil “Do until you have X” juga mengira item di atas tali sawat. Kolonis masih memerlukan port untuk mendapatkan item dalam storan arkib.

- **Gerudi** boleh menandakan bongkah baharu untuk diangkut. Hidupkan “Haul chunks” pada gerudi auger (auger drill), gerudi denyut Mk.I (pulse drill Mk.I) atau gerudi plasma (plasma drill).

- **Pengisar pes** daripada Vanilla Nutrient Paste Expanded mengambil makanan daripada corong pintar (smart hopper) dan daripada port I/O (I/O port) yang ditetapkan sebagai output.

### Dibaiki

- **Gravship** mengekalkan unit storan dan kargonya apabila anda menyimpan permainan semasa terbang, memuatkannya semula dan mendarat.

- **Kolonis** tidak lagi berlapar hanya kerana makanan mereka berada di port I/O termaju (advanced I/O port) yang tidak dapat mereka capai. [Di sebalik tabir](https://umanamente.github.io/rfe/decisions/the-meal-behind-the-wall/)

- **Port** mengekalkan sambungannya semasa unit storannya berada di peta lain. [Di sebalik tabir](https://umanamente.github.io/rfe/decisions/when-the-store-flies-away/)

- **Bil** boleh menggunakan unit storan yang dikelilingi dinding melalui port I/O termaju apabila “Toggle the Advanced IO CanReach Patch” dihidupkan. Tetapan ini dimatikan secara lalai.

- **Bil dengan sasaran** tidak lagi mengira produk di dalam mesin pemasang (assembler) sebanyak dua kali.

- **Unit storan arkib** memerlukan kuasa untuk menerima hantaran dan berdagang. Untuk hantaran, unit itu juga mesti ada ruang dan dapat dicapai oleh kolonis.

- **Perak** dalam unit storan yang ada kuasa kini digunakan untuk membayar perkhidmatan.

- **Port output** kini mengeluarkan bangunan yang sudah dibungkus daripada unit storan digital (digital storage unit).

- **Dron** kembali bekerja selepas anda membuang mod yang pernah memberinya tugas. Item yang dibawanya kekal pada dron itu.

- **Storan arkib yang besar** kini kurang memperlahankan permainan. Permainan tidak lagi menyemak setiap tindanan sepanjang masa. [Di sebalik tabir](https://umanamente.github.io/rfe/decisions/ten-thousand-idle-stacks/)

### Elok diketahui

- **Lengan dan mesin yang ada had** tetapi tiada zon mungkin berhenti lebih awal, kerana item di atas tali sawat dan dalam storan arkib kini turut dikira. Anda boleh mematikan kiraan ini dalam tetapan mod. [Baca selanjutnya](https://umanamente.github.io/rfe/help/mod-settings/)

- Hidupkan “Unload storage units before deconstruction” dalam tetapan mod supaya anda tidak perlu memilih setiap kali. Tetapan ini menggantikan tetapan lama untuk mengekalkan item.

- Butang “Extraction” pada lengan pemindah kini bernama “Arm settings”. Lengan dalam fail simpanan lama mengekalkan pilihannya.

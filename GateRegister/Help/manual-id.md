# Eagle's Nest Gate Register – Panduan pengguna

Panduan ini menjelaskan layar dalam bahasa Indonesia (tombol **ID** di bilah atas). Nama tombol ditulis seperti yang tampil di aplikasi.

## 1. Tentang aplikasi

Registrasi Keluar-Masuk mencatat siapa yang masuk dan keluar area kantor: karyawan, kontraktor dan tamu tanpa janji. Aplikasi ini juga mencatat keadaan darurat dan kecelakaan, serta membuat laporan PDF. Petugas jaga memakainya di tablet atau PC di pos jaga; staf pendaftaran memakainya untuk mengelola data karyawan dan kontraktor.

Aplikasi langsung terbuka di layar petugas. Tidak perlu login.

### Bilah atas

Setiap halaman menampilkan logo Eagle's Nest di bagian atas dan bilah biru di bawahnya.

| Bagian | Fungsi |
| --- | --- |
| Registrasi Keluar-Masuk | Nama aplikasi; klik untuk kembali ke layar petugas |
| Nama pos (mis. "Main gate · Post 1") | Pos jaga aplikasi ini; dicatat pada setiap pencatatan masuk, keluar dan insiden |
| **Layar petugas** | Mencatat orang masuk dan keluar (bagian 2) |
| **Insiden** | Keadaan darurat dan kecelakaan (bagian 5) |
| **Laporan** | Laporan PDF per hari, minggu, bulan atau tahun (bagian 6) |
| **Pendaftaran** | Menambah dan mengubah data karyawan dan kontraktor (bagian 7) |
| **Pengaturan** | Batas jam "melebihi waktu", dan impor karyawan dan kontraktor dari file CSV (bagian 8) |
| **Bantuan** | Panduan pengguna ini, dengan unduhan PDF (bagian 10) |
| Jam | Waktu Jakarta saat ini |
| **EN / ID** | Mengganti bahasa antara Inggris dan Indonesia |

Pilihan bahasa diingat di tablet atau PC tersebut selama satu tahun.

### Bilah darurat merah

Selama ada insiden tingkat **Tinggi** atau **Kritis** yang masih terbuka, bilah merah muncul di bawah bilah atas pada setiap halaman. Bilah ini menampilkan jenis, lokasi dan waktu, dengan dua tombol: **Daftar evakuasi** dan **Lihat insiden**. Bilah hilang setelah insiden ditutup.

## 2. Layar petugas

Layar petugas menampilkan siapa yang di luar dan siapa yang di dalam, dan mencatat masuk atau keluar dengan satu ketukan. Layar dimuat ulang sendiri setiap 30 detik agar pencatatan dari pos lain ikut tampil, kecuali saat Anda sedang mengetik.

### Penghitung di bagian atas

| Penghitung | Arti |
| --- | --- |
| Di dalam sekarang | Semua orang yang berada di area kantor saat ini |
| Karyawan di dalam | Karyawan di area kantor |
| Kontraktor & tamu di dalam | Kontraktor dan tamu tanpa janji di area kantor |
| Peringatan (kedaluwarsa / melebihi waktu) | Kontraktor di luar yang pasnya kedaluwarsa, ditambah kontraktor dan tamu yang berada di dalam lebih lama dari batas waktu |

### Mencari orang

- **Kotak pencarian:** ketik sebagian nama, perusahaan atau nomor kartu. Daftar langsung tersaring saat Anda mengetik.
- **Tombol filter:** Semua, Karyawan, Kontraktor atau Tamu.
- **Tab Di luar / Di dalam:** Di luar menampilkan karyawan dan kontraktor terdaftar yang tidak berada di area kantor. Di dalam menampilkan semua orang yang tercatat masuk, termasuk tamu tanpa janji. Angka pada tab adalah jumlahnya.

Setiap baris menampilkan inisial orang dalam kotak berwarna (biru = karyawan, oranye = kontraktor, ungu = tamu), nama dan jenisnya, perusahaan dan bagian atau nomor kartu, serta statusnya. Catatan dari staf pendaftaran, jika ada, tampil miring di bawah nama.

### Mencatat masuk dan keluar

1. Cari orang tersebut di tab **Di luar**.
2. Ketuk tombol hijau **Masuk**. Pesan di bagian atas mengonfirmasi, misalnya "Budi Santoso tercatat masuk."
3. Saat orang tersebut pergi, cari di tab **Di dalam** dan ketuk **Keluar**.

Orang yang tidak boleh masuk memiliki tombol merah yang tidak aktif dengan alasannya, sebagai pengganti tombol Masuk:

| Tombol merah | Arti | Yang harus dilakukan |
| --- | --- | --- |
| Pas kedaluwarsa | Tanggal "berlaku s/d" kontraktor sudah lewat | Jangan izinkan masuk; hubungi supervisor |
| Belum berlaku | Pas baru berlaku pada tanggal yang akan datang | Jangan izinkan masuk; hubungi supervisor |

Orang yang **diblokir** di Pendaftaran sama sekali tidak tampil di daftar Di luar. Jika seseorang tidak ada di daftar, berarti ia belum terdaftar, diblokir, atau sudah berada di dalam (periksa tab Di dalam).

Di tab Di dalam, waktu berwarna merah dengan tulisan "melebihi waktu" berarti kontraktor atau tamu sudah berada di dalam lebih lama dari batas waktu (bagian 8). Periksa apakah orang tersebut masih di area kantor.

### Panel kanan

- **⚠ Laporkan keadaan darurat / kecelakaan** (merah): membuka formulir insiden (bagian 5).
- **+ Daftarkan tamu tanpa janji**: bagian 3.
- **Daftar evakuasi**: bagian 4.
- **Ekspor laporan (PDF)**: bagian 6.
- **Aktivitas terbaru**: 8 pencatatan masuk, keluar dan insiden terakhir dalam 24 jam.

## 3. Tamu tanpa janji

Tamu tanpa janji adalah orang yang tidak terdaftar, misalnya tamu, kurir atau pelamar kerja. Saat didaftarkan, tamu langsung tercatat masuk.

1. Di layar petugas, ketuk **+ Daftarkan tamu tanpa janji**.
2. Isi formulir:

| Kolom | Wajib | Keterangan |
| --- | --- | --- |
| Nama lengkap | Ya | Sesuai kartu identitas |
| Organisasi / instansi | Tidak | Perusahaan atau instansi asal tamu |
| Jenis identitas & 4 digit terakhir | Tidak | Misalnya "KTP ••••1234". **Jangan pernah mencatat nomor identitas lengkap** (UU PDP). |
| Mengunjungi | Ya | Karyawan yang dikunjungi; hanya karyawan aktif yang tampil |
| No. kartu tamu | Tidak | Nomor kartu tamu yang Anda berikan, mis. V-07 |
| Keperluan | Tidak | Misalnya rapat, pengiriman, wawancara |

3. Ketuk **Masuk**. Tamu sekarang tampil di tab **Di dalam**, dengan nama karyawan yang dikunjungi.
4. Saat tamu pergi, catat keluar di tab Di dalam dan ambil kembali kartu tamu.

Tamu tanpa janji tidak ditambahkan ke Pendaftaran. Jika seseorang sering datang, minta staf pendaftaran untuk mendaftarkannya sebagai kontraktor.

## 4. Daftar evakuasi

Daftar evakuasi menampilkan semua orang yang saat ini tercatat masuk: dasar penghitungan orang saat kebakaran, latihan atau evakuasi lainnya. Buka dengan **Daftar evakuasi** di layar petugas, atau dari bilah darurat merah.

Daftar diurutkan menurut jenis (kontraktor, karyawan, tamu) lalu nama, dengan perusahaan atau tuan rumah, nomor kartu dan jam masuk setiap orang.

1. Ketuk **Cetak** untuk mencetak daftar, atau bawa tablet ke titik kumpul.
2. Di titik kumpul, centang setiap orang di kotak kosong pada hasil cetakan.
3. Laporkan segera orang yang tidak ada kepada manajer keamanan atau layanan darurat.

Daftar ini hanya lengkap jika semua orang dicatat masuk dan keluar di pos jaga.

## 5. Keadaan darurat dan kecelakaan

Dalam keadaan darurat, **telepon dulu, catat kemudian**. Nomor-nomor ini juga tampil di bagian atas formulir insiden.

| Nomor | Layanan |
| --- | --- |
| 112 | Darurat umum |
| 118 / 119 | Ambulans |
| 113 | Pemadam kebakaran |
| 110 | Polisi |

### Melaporkan insiden

1. Ketuk tombol merah **⚠ Laporkan keadaan darurat / kecelakaan** di layar petugas atau di halaman Insiden.
2. Isi formulir:
   - **Jenis:** Medis / cedera, Kebakaran / asap, Ancaman keamanan, Masuk tanpa izin, Evakuasi, Latihan evakuasi, Kerusakan / gangguan teknis, Kecelakaan kendaraan atau Lainnya.
   - **Tingkat:** Rendah, Sedang, Tinggi atau Kritis.
   - **Tanggal dan waktu:** terisi dengan waktu saat ini; ubah jika insiden terjadi lebih awal.
   - **Lokasi** (wajib): pilih dari saran atau ketik sendiri.
   - **Orang yang terlibat:** nama dipisahkan dengan koma, juga orang yang tidak terdaftar.
   - **Apa yang terjadi?** (wajib): faktanya, singkat.
   - **Tindakan yang diambil:** misalnya pertolongan pertama, area ditutup, evakuasi dimulai.
   - **Layanan darurat yang dihubungi** dan **Diberitahu:** centang semua pihak yang Anda hubungi atau beri tahu.
3. Ketuk **Simpan**. Insiden mendapat nomor, misalnya INC-2026-0004.

Untuk insiden tingkat **Tinggi** atau **Kritis**, pesan merah mengingatkan Anda untuk segera memberi tahu manajer keamanan, dan bilah darurat merah tampil di setiap halaman sampai insiden ditutup.

Data medis adalah data kesehatan pribadi. Catat seperlunya saja.

### Tindak lanjut dan menutup insiden

1. Buka **Insiden** di bilah atas dan ketuk **Lihat** pada insiden tersebut. Gunakan kotak pencarian atau filter status dan jenis untuk menemukannya.
2. Di **Catatan tindak lanjut**, ketik perkembangan (misalnya "Ambulans tiba 19.58") dan ketuk **Tambah**. Setiap catatan disimpan dengan waktu dan nama pos.
3. Setelah insiden selesai ditangani, ubah **Status** menjadi **Ditutup** dan ketuk **Simpan**. Waktu penutupan dicatat.

**Laporan insiden (PDF)** di halaman insiden mengunduh semua detail dan catatan tindak lanjut, misalnya untuk manajer keamanan atau perusahaan asuransi.

## 6. Laporan

Laporan adalah PDF berisi semua kunjungan dan insiden dalam satu hari, minggu, bulan atau tahun.

1. Ketuk **Laporan** di bilah atas (atau **Ekspor laporan (PDF)** di layar petugas).
2. Pilih **Periode**: Hari, Minggu, Bulan atau Tahun. Minggu dihitung dari Senin sampai Minggu.
3. Pilih **Tanggal dalam periode**. Misalnya, 24 November dengan pilihan Minggu menghasilkan minggu ke-48 (23–29 November).
4. Jika perlu, pilih **Orang**: semua, atau hanya karyawan, kontraktor atau tamu. Filter ini hanya berlaku untuk kunjungan; insiden selalu disertakan.
5. Kotak abu-abu menampilkan periode serta jumlah kunjungan dan insiden. Ketuk **Unduh PDF**.

PDF berisi, berurutan:

| Bagian | Isi |
| --- | --- |
| Ringkasan | Kunjungan, jumlah orang, karyawan, kontraktor, tamu, masih di dalam, insiden |
| Waktu di lokasi per orang | Karyawan dulu, lalu kontraktor, lalu tamu; setiap kelompok dari total waktu terlama ke tersingkat, dengan jumlah kunjungan dan rata-rata per kunjungan |
| Kunjungan | Satu baris per kunjungan: tanggal, masuk, keluar, durasi, nama, jenis, perusahaan atau tuan rumah, cara pencatatan |
| Insiden | Satu baris per insiden: nomor, tanggal dan waktu, jenis, tingkat, lokasi, orang, apa yang terjadi, status |

Waktu ditulis dalam jam:menit. Orang yang masih di dalam dihitung sampai saat laporan dibuat.

## 7. Pendaftaran

Pendaftaran berisi karyawan dan kontraktor yang datang secara rutin. Hanya orang dalam daftar ini yang dapat dicatat masuk dengan satu ketukan di layar petugas.

Daftar dapat dicari berdasarkan nama, perusahaan, bagian atau nomor kartu, dan disaring menurut jenis dan status.

Untuk menambah atau memperbarui banyak orang sekaligus, gunakan impor CSV di Pengaturan (bagian 8).

| Status | Arti di layar petugas |
| --- | --- |
| Berlaku | Dapat dicatat masuk |
| Belum berlaku | Tampil dengan tombol merah "Belum berlaku"; tidak dapat dicatat masuk |
| Kedaluwarsa | Tampil dengan tombol merah "Pas kedaluwarsa"; tidak dapat dicatat masuk |
| Diblokir | Tidak tampil di daftar pencatatan masuk |

### Menambah karyawan

1. Ketuk **+ Karyawan baru**.
2. Isi **Nama lengkap**, **Perusahaan** dan **Bagian** (semua wajib). Saran dari data yang sudah ada muncul saat Anda mengetik.
3. Jika perlu, isi **Telepon**, **Berlaku dari**, **Berlaku s/d** dan **Catatan untuk petugas** (tampil di layar petugas di bawah nama).
4. Biarkan **Status** pada **Aktif** dan ketuk **Simpan**.

Karyawan tidak memiliki nomor kartu.

### Menambah kontraktor

1. Ketuk **+ Kontraktor baru**.
2. Isi **Nama lengkap**, **Perusahaan** dan **Penanggung jawab (internal)**: karyawan yang bertanggung jawab atas kontraktor ini.
3. **No. kartu** terisi otomatis (misalnya C2004). Ubah jika kartu kontraktor memiliki nomor lain; setiap nomor hanya boleh dipakai satu kali.
4. Isi **Berlaku s/d** (wajib): hari terakhir kontraktor boleh datang, biasanya akhir kontrak.
5. Ketuk **Simpan**.

### Mengubah, memblokir dan membuka blokir

Ketuk **Ubah** di samping nama untuk mengubah datanya. Jenis (karyawan atau kontraktor) tidak dapat diubah; daftarkan ulang orang tersebut sebagai jenis lain jika perlu.

Untuk melarang seseorang masuk, ubah **Status** menjadi **Diblokir**. Data orang tidak pernah dihapus, agar riwayat kunjungannya tetap lengkap. Ubah Status kembali ke **Aktif** untuk membuka blokir. Orang yang diblokir tetapi masih di dalam tetap tampil di tab Di dalam sampai dicatat keluar.

## 8. Pengaturan

Pengaturan berisi batas waktu: kontraktor dan tamu yang berada di dalam lebih lama dari jumlah jam ini ditandai "melebihi waktu" di layar petugas dan dihitung dalam Peringatan. Karyawan tidak pernah ditandai.

1. Ketuk **Pengaturan** di bilah atas.
2. Isi jumlah jam dari 1 sampai 72 di **Peringatan melebihi waktu setelah (jam)**. Nilai bawaan adalah **10 jam**.
3. Ketuk **Simpan**. Layar petugas langsung memakai nilai baru.

**Kembalikan bawaan** mengembalikan nilai ke 10 jam.

Pas kedaluwarsa tidak diatur di sini. Pas mengikuti tanggal "berlaku s/d" setiap kontraktor di Pendaftaran.

### Impor karyawan dan kontraktor (CSV)

Impor menambah atau memperbarui banyak karyawan dan kontraktor sekaligus dari file CSV, misalnya daftar dari HR atau daftar pekerja dari perusahaan kontraktor.

1. Di bagian **Impor karyawan dan kontraktor (CSV)**, ketuk **Unduh templat CSV**.
2. Buka templat di Excel dan isi satu baris per orang (lihat kolom di bawah). Biarkan baris judul; dua baris contoh boleh dihapus.
3. Simpan file sebagai **CSV UTF-8** (File > Save As). Pemisah ; atau , keduanya bisa.
4. Ketuk **Pilih file** (Choose file), pilih file CSV dan ketuk **Impor**.

| Kolom | Wajib | Yang diisi |
| --- | --- | --- |
| Type | Ya | Employee atau Contractor (Karyawan atau Kontraktor juga bisa) |
| FullName | Ya | Nama lengkap |
| Company | Ya | Perusahaan |
| Department | Karyawan | Bagian (khusus karyawan) |
| BadgeNo | Tidak | Khusus kontraktor; kosongkan untuk nomor berikutnya yang tersedia |
| ContactPerson | Kontraktor | Nama lengkap karyawan aktif; boleh juga karyawan baru di file yang sama |
| Phone | Tidak | Nomor telepon |
| ValidFrom | Tidak | Tanggal dalam format yyyy-mm-dd, mis. 2026-01-01 |
| ValidUntil | Kontraktor | Tanggal dalam format yyyy-mm-dd, mis. 2027-06-30 |
| Active | Tidak | Yes atau No; kosong = Yes, No = diblokir |
| Note | Tidak | Catatan untuk petugas |

Setiap baris diperiksa sebelum ada yang disimpan. **Jika ada baris yang salah, tidak ada yang diimpor**: halaman menampilkan setiap kesalahan dengan nomor barisnya, misalnya "Baris 7: Kontraktor wajib memiliki tanggal berlaku s/d." Perbaiki file dan unggah lagi.

Orang yang sudah terdaftar diperbarui, tidak ditambahkan dua kali. Kontraktor dicocokkan dengan nomor kartu, karyawan dengan nama lengkap dan perusahaan. Setelah impor berhasil, muncul pesan, misalnya "Impor selesai: 12 ditambahkan, 3 diperbarui." Satu file dapat berisi hingga 5.000 baris.

## 9. Rutinitas harian dan pemecahan masalah

### Awal shift

- [ ] Periksa tab **Di dalam**: apakah sesuai dengan orang yang benar-benar ada di area kantor?
- [ ] Lihat **Peringatan**: melebihi waktu dan pas kedaluwarsa.
- [ ] Periksa bilah darurat merah: apakah insidennya memang masih terbuka?

### Akhir shift

- [ ] Catat keluar semua orang yang sudah pergi tetapi masih ada di tab **Di dalam**.
- [ ] Tindak lanjuti "melebihi waktu": apakah orangnya masih di dalam, atau lupa dicatat keluar?
- [ ] Tambahkan catatan tindak lanjut pada insiden yang terbuka, atau tutup insidennya.

### Masalah umum

| Masalah | Penyebab | Yang harus dilakukan |
| --- | --- | --- |
| Seseorang tidak ada di daftar Di luar | Belum terdaftar, diblokir, atau sudah di dalam | Periksa tab Di dalam; jika tidak ada, daftarkan sebagai tamu tanpa janji, atau hubungi staf pendaftaran |
| Tombol merah "Pas kedaluwarsa" atau "Belum berlaku" | Tanggal pas di Pendaftaran tidak mencakup hari ini | Jangan izinkan masuk; hubungi supervisor. Staf pendaftaran dapat memperpanjang pas |
| Seseorang pergi tanpa dicatat keluar | Lupa mencatat keluar | Catat keluar di tab Di dalam segera setelah Anda menyadarinya |
| Bilah darurat merah tetap tampil | Insiden masih terbuka | Buka insiden dan ubah statusnya menjadi Ditutup |
| Layar dalam bahasa yang salah | Bahasa diatur di tablet atau PC ini | Ketuk **EN** atau **ID** di bilah atas |
| Halaman tidak merespons atau menampilkan kesalahan | Masalah jaringan atau server | Muat ulang halaman; jika masih bermasalah, catat pergerakan di kertas dan beri tahu IT |

## 10. Bantuan

Panduan ini juga tersedia di dalam aplikasi. Ketuk **Bantuan** di bilah atas, di samping Pengaturan.

- Panduan ditampilkan dalam bahasa yang dipilih dengan **EN / ID**.
- Ketuk **Unduh PDF** untuk menyimpan atau mencetak panduan dalam bahasa tersebut.

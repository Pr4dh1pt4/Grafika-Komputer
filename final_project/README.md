# GameBot Lab: Bengkel GameBot Interaktif (Final Project Grafika Komputer)

Scene 3D interaktif berbasis **Unity 6 URP** yang melanjutkan latar *Bengkel GameBot* dari Praktikum 11.
Player (teknisi bengkel, kamera orang ketiga) menjelajahi bengkel robot, mengaktifkan GameBot lewat konsol (hologram, partikel, dan shader energi ikut menyala),
mengganti suasana **Siang ↔ Malam** pada lingkungan yang sama, lalu membandingkan performa **sebelum ↔ sesudah optimasi**
langsung di dalam aplikasi.

> Bagian bertanda **(isi)** diisi setelah build, pengukuran, dan perekaman video selesai.
> Menu `Final Project > Cek Kesiapan Project` di Unity akan menandai README yang masih berisi placeholder.

---

## 1. Identitas kelompok

| | |
|---|---|
| Mata kuliah | EF234504 Grafika Komputer |
| Kelompok | **Murid Bapak** |
| Anggota | Agil Lukman Hakim Muchdi (5025241037) · Pradhipta Raja Mahendra (5025241055) |
| Engine | Unity **6000.6.11f1**, Universal Render Pipeline 17.6, Shader Graph 17.6, Input System 1.20 |
| Platform target | Windows 64-bit, 1920×1080 |
| Build | **(isi: link Google Drive / GitHub Release `GameBotLab_Windows.zip`)** |
| Video demo (3–5 menit) | **(isi: link YouTube unlisted / Google Drive, akses "siapa saja yang memiliki link")** |

### Kontribusi anggota

Pembagian mengikuti peran di Praktikum 11. Sesuaikan bila berbeda.

| Bagian | Agil | Pradhipta |
|---|:-:|:-:|
| Model Blender baru (pylon pengisi daya, konsol aktivasi, LOD0–2) & tekstur PBR | ● | |
| Shader Graph `SG_EmissionPulse` dan `SG_HologramScan` | ● | ○ |
| Lighting Day/Night dalam satu scene (Lighting Scenario, bake) | ● | |
| Interaksi konsol aktivasi, panel Siang/Malam, HUD & petunjuk kontrol | ○ | ● |
| Particle system (debu, berkas cahaya, percikan pylon, burst aktivasi, kilau hologram) | ○ | ● |
| Post-processing, sudut kamera showcase | | ● |
| Optimasi, benchmark, Profiler & Stats | ● | ● |
| Taman & latar luar, pintu taman (aset Poly Haven + pohon, pagar, lampu taman buatan sendiri) | ● | ○ |
| Avatar player & kamera orang ketiga | ○ | ● |
| Video demo, README, screenshot | ○ | ● |

● = penanggung jawab utama, ○ = membantu

---

## 2. Konsep scene

**GameBot Lab** adalah bengkel tempat robot *GameBot Red Edition* (model buatan kelompok sejak Praktikum 9–10) dirawat dan diisi daya.
Fokus visual tetap GameBot di atas pedestal bercincin LED. Final Project menambahkan **alur cerita kecil**:

1. Player masuk di siang hari. Cahaya matahari masuk dari dua jendela timur, berkas cahaya dan debu terlihat melayang.
2. Di samping pedestal berdiri dua **pylon pengisi daya** dan sebuah **konsol aktivasi** (model baru Blender).
3. Player menekan tombol konsol. Pylon berdenyut makin cepat, pita energi mengalir naik, percikan listrik bertambah,
   lalu **burst partikel + gelombang kejut** muncul di pedestal. Mata GameBot menyala dan **hologram GameBot** muncul di atas konsol
   dengan efek *scan-reveal* dari bawah ke atas.
4. Lewat **pintu belakang** di dinding timur, player keluar ke **halaman servis** bertembok bata: lantai paving block, barang bekas di pojok-pojok, dan gerbang geser.
   Di balik tembok terlihat deretan pohon dan kawasan industri sekitar.
5. Player memutar panel **Siang/Malam** di dinding barat (atau tombol N). Ruangan berganti ke suasana malam:
   cahaya bulan biru, lampu bengkel menyala, neon & emission lebih menonjol. Lingkungannya sama, hanya kondisi cahayanya yang berbeda.

Denah (tampak atas, utara = atas):

```
 ┌───────────── Dinding Utara ── [ Papan neon GAMEBOT LAB ] ─────────────┐
 │  Meja kerja A + tool chest                         Meja kerja B + monitor│
 │                                                                         │
 │        [Pylon Kiri]     ( GameBot di pedestal )     [Pylon Kanan]      ▯ jendela
 Gudang ▯ pintu                                                           │  (matahari /
 │  [Panel Siang/Malam]  [Konsol + hologram]                  [sampel]    ▯   bulan)
 │  saklar lampu                                                           │
 │  peti kayu                      ▲ spawn player                  drum    │
 └─────────────────────────────── Dinding Selatan ─────────────────────────┘
```

---

## 3. Kontrol

| Tombol | Fungsi |
|---|---|
| **W A S D** / panah | Bergerak (CharacterController + collider, avatar beranimasi jalan) |
| **Mouse** | Arah pandang |
| **V** | Kamera orang ketiga (default, avatar terlihat) ↔ orang pertama |
| **Shift** / **Space** | Lari / lompat |
| **E** | Interaksi. Saat melihat objek interaktif, reticle berubah cyan dan nama aksi muncul di tengah layar |
| **L** | Senter genggam ON/OFF (setelah diambil dari rak dinding dekat pintu gudang) |
| **G** | Jatuhkan pemindai part (ambil lagi dengan E) |
| **F7** | [Demo/presentasi] semua part GameBot dianggap ditemukan |
| **N** | Ganti suasana Siang ↔ Malam (sama dengan panel di dinding) |
| **C** | Ganti sudut kamera showcase (9 shot, termasuk orbit sinematik dan taman) |
| **P** | Post-processing ON/OFF (perbandingan) |
| **O** | Profil grafis **SEBELUM → SESUDAH optimasi → HIGH** (profil awal dipilih otomatis dari GPU) |
| **B** | Benchmark 10 detik pada kondisi standar, hasil ke CSV + screenshot |
| **F** | Overlay statistik rendering (FPS, ms, CPU/GPU, batches, SetPass, segitiga, shadow caster) |
| **H** | Sembunyikan/tampilkan HUD (untuk screenshot dan video) |
| **Esc** | Lepas kursor (klik kiri untuk mengunci lagi) |

Panel kontrol selalu terlihat di kiri atas. Status suasana, mode optimasi, dan kamera aktif tampil di bawahnya.

---

## 4. Cara menjalankan

### a. Menjalankan build (tanpa Unity)
1. Unduh `GameBotLab_Windows.zip` dari link di tabel identitas, lalu ekstrak.
2. Jalankan `GameBotLab/GameBotLab.exe`. Aplikasi terbuka fullscreen 1920×1080 dengan mode **sesudah optimasi**.

### b. Mode otomatis build (untuk dokumentasi & pengukuran)
- `GameBotLab.exe -fpautobench 3` → benchmark 3× SEBELUM dan 3× SESUDAH optimasi, hasil ke `FP_benchmark.csv` di samping `.exe`, lalu keluar.
- `GameBotLab.exe -fpshots <folder>` → screenshot semua sudut kamera + tampilan player, Siang & Malam, lalu keluar.

### c. Membuka project di Unity
1. Clone repository, lalu buka folder `final_project/FP_UnityProject` lewat Unity Hub dengan **Unity 6000.6.11f1**.
   Pembukaan pertama membuat ulang `Library/` (± beberapa menit).
2. Buka `Assets/FP_Bengkel/Scenes/FP_Bengkel.unity`, lalu tekan **Play**.
3. Bila scene belum ada atau ingin dibangun ulang dari nol, jalankan menu berurutan:
   `Final Project > Build Semua` → `4. Bake Day & Night` → `5. Bake Occlusion Culling`.
   Panduan lengkap ada di [`docs/PANDUAN_SETUP.md`](docs/PANDUAN_SETUP.md).

Folder yang **tidak** di-commit: `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Build/` (lihat `.gitignore`).
`Assets/`, `Packages/`, `ProjectSettings/`, dan semua file `.meta` di-commit.

---

## 5. Aset, model, dan material

### Model buatan kelompok (Blender)

| Model | Isi | Segitiga LOD0 / LOD1 / LOD2 | Catatan |
|---|---|---|---|
| **GameBot Red Edition** | Robot utama (Praktikum 9–10) | – | Emission mata/indikator kini dikendalikan interaksi |
| **ChargingPylon** (baru) | Alas bergaris hazard, batang inti, 6 cincin koil energi + 3 penyangga, kerah atas, orb energi, kabel karet ke lantai | 7.044 / 1.966 / 656 | Dipakai 2× (prefab) |
| **ControlConsole** (baru) | Meja kontrol dengan panel miring, layar, tombol besar `ActivateButton` (objek terpisah, bisa ditekan), 4 tombol kecil, ventilasi, pelat label, pedestal proyektor hologram bercincin energi | 1.028 / 482 / 186 (+144 tombol) | Empty `HoloAnchor` = titik hologram |

Model baru dibuat dengan script `blender/fp_blender_props.py` (Blender 4.x/5.x). Script yang sama mengekspor FBX dengan setelan Praktikum 11
(`FBX_SCALE_ALL`, Apply Unit, −Z forward, Y up), sehingga 1 unit Unity = 1 meter. UV dibuat dalam satuan meter agar tekstur tileable
konsisten di seluruh permukaan. Nama objek `_LOD0/_LOD1/_LOD2` otomatis menjadi **LOD Group** di Unity. Pratinjau: `blender/renders/`.

### Texturing & material PBR buatan sendiri

Tekstur dibuat prosedural dengan `tools/make_textures.py` (1024², tileable), sehingga tidak ada masalah lisensi:

| Set | Base Color | Metallic–Smoothness (R = metallic, A = smoothness) | Normal | Dipakai di |
|---|---|---|---|---|
| `T_FP_PanelMetal_*` | pelat logam 50 cm dengan celah sambungan, paku keling, goresan | metallic tinggi, smoothness turun di goresan & celah | celah sambungan & paku keling | pylon, konsol (`M_FP_PanelMetal`) |
| `T_FP_HazardPaint_*` | garis diagonal kuning–hitam 10 cm, cat terkelupas & goresan | cat non-metal, logam terlihat (metallic 1) di bagian terkelupas | tepi cat terkelupas | alas pylon, alas konsol, cincin proyektor (`M_FP_HazardPaint`) |
| `T_FP_ScreenAtlas` | atlas UI: layar status "GAMEBOT CORE", grafik, label "[E] AKTIFKAN", pelat label | – | – | emission mask layar & label (`M_FP_ConsoleScreen`) |

Material lain: `M_FP_MetalDark`, `M_FP_Rubber` (URP Lit tanpa tekstur), serta material Shader Graph (bagian 7).
Material lama Praktikum 11 (beton, bata, kayu, logam Poly Haven) tetap dipakai.

### Sumber aset eksternal & lisensi

| Aset | Jenis | Sumber / pembuat | Lisensi |
|---|---|---|---|
| Metal Tool Chest | Model | [Poly Haven](https://polyhaven.com/a/metal_tool_chest) – John Hutcheson | CC0 |
| Wooden Crate 01 | Model | [Poly Haven](https://polyhaven.com/a/wooden_crate_01) – James Ray Cock | CC0 |
| Hanging Industrial Lamp | Model | [Poly Haven](https://polyhaven.com/a/hanging_industrial_lamp) – Kuutti Siitonen | CC0 |
| Barrel 03 | Model | [Poly Haven](https://polyhaven.com/a/barrel_03) – Serhii Khromov | CC0 |
| Metal Stool 01 | Model | [Poly Haven](https://polyhaven.com/a/metal_stool_01) – Ulan Cabanilla | CC0 |
| Garage Floor, Factory Brick, Wood Table 001, Metal Plate | Tekstur | [Poly Haven](https://polyhaven.com/textures) | CC0 |
| Grass Ground, Stone Pathway | Tekstur (rumput, jalan batu) | [Poly Haven](https://polyhaven.com/a/grass_ground) | CC0 |
| URP, Shader Graph, Input System | Package Unity | Unity Technologies | Unity Companion License |
| GameBot, ChargingPylon, ControlConsole, semua tekstur `T_FP_*` dan `T_VFX_*`, kedua Shader Graph, efek suara prosedural (`FPAudio`), avatar teknisi, pohon stilasi, tembok halaman, barang bekas & rak suku cadang, lampu halaman, latar kawasan industri | Buatan kelompok | Kelompok Murid Bapak | Milik kelompok |

---

### Halaman belakang bengkel (sisi timur)

Lewat **pintu belakang** di dinding timur, player keluar ke halaman servis berlantai paving block yang dikelilingi tembok bata.
Versi awal berupa taman berumput berpagar kayu; diganti agar lebih berkesan bengkel (`FPGardenBuilder`,
menu `Final Project > Tambahan > Ganti Taman jadi Halaman Belakang`).

| Elemen | Isi | Catatan |
|---|---|---|
| Lantai | Seluruhnya **paving block** 12 × 16 m (`stone_pathway`), marka kuning area servis | Masuk lightmap (skala 0.3) |
| Tembok | Tembok bata (`factory_brick`) setinggi 2.6 m dengan pilar & kepala tembok beton, **gerbang geser** logam di sisi selatan | Collider pada tembok & gerbang, player tidak bisa keluar area |
| Barang bekas | Tumpukan ban (pojok timur laut), rongsokan logam & blok mesin di atas palet (pojok tenggara), palet bertumpuk, peti & drum oli, rak suku cadang GameBot bekas | Primitive buatan kelompok + peti/drum Poly Haven. Tidak masuk lightmap (probe), tetap memberi bayangan |
| Pohon latar | ±24 pohon di luar tembok | **Buatan kelompok** (batang + kanopi low-poly). Pohon Poly Haven ditolak karena 2–4 juta segitiga per pohon |
| Lampu halaman | 4 tiang lampu dekat tembok + lampu dinding di atas pintu | Hanya menyala saat Malam (Realtime, tanpa bayangan) |
| Papan "HALAMAN SERVIS" | Papan di dekat pintu | Interaksi **Info** (E) |

Aset Poly Haven diunduh & dikonversi dengan [`tools/fp_garden_assets.py`](tools/fp_garden_assets.py), yang memakai ulang
`download_polyhaven.py` dan `p11_prepare_assets.py` dari Praktikum 11 (FBX skala meter, pivot di bawah, ARM → Metallic+Smoothness/AO).
Agar tetap ringan, tanah latar, pohon latar, dan barang bekas **tidak masuk lightmap** (diterangi light probe & ambient), pohon latar **tidak memberi bayangan**.
Halaman diberi Light Probe Group sendiri untuk player saat di luar.

> Screenshot di bawah masih versi taman; ambil ulang setelah halaman belakang selesai (**isi**).

| Siang | Malam |
|---|---|
| ![Taman siang](screenshots/taman_siang.png) | ![Taman malam](screenshots/taman_malam.png) |
| ![Player di taman, siang](screenshots/taman_player_siang.png) | ![Player di taman, malam](screenshots/taman_player_malam.png) |

### Latar sekeliling (kawasan industri)

Agar bengkel tidak tampak berdiri di lapangan kosong, sisi utara, selatan, dan barat diisi kawasan industri kecil
(`FPSurroundings`, menu `Final Project > Tambahan > Pasang Latar Sekeliling`):

| Elemen | Isi |
|---|---|
| Halaman & jalan | Halaman beton di sekeliling bengkel, jalan aspal di barat dan selatan dengan marka putus-putus dan trotoar |
| Bangunan tetangga | 7 bangunan (Gudang 02, Bengkel Las, Toko Suku Cadang, Pabrik "Robotika Nusantara", kantor, dua gudang) dengan jendela, rolling door, ventilasi atap, papan nama |
| Properti | 4 kontainer 20 ft (satu ditumpuk) di halaman, tiang listrik dengan kabel melendut, lampu jalan |
| Latar jauh | Deretan pohon di belakang bangunan dan 12 bukit rendah di cakrawala yang memudar oleh fog |
| Malam | Sebagian jendela bangunan dan lampu jalan menyala (emission + halo additive, **tanpa** komponen Light) |

Semua dibuat dari primitive dengan material bersama (tekstur bata, pelat logam, beton P11 + warna polos), **tidak masuk lightmap**
(tidak perlu bake ulang), **tidak memberi bayangan** kecuali badan kontainer, dan ditandai *Batching Static* + *Occludee Static*.
Area ini tidak terjangkau player, sehingga tidak diberi collider.

## 6. Lighting

### Hierarki cahaya

| Peran | Lampu | Mode | Alasan |
|---|---|---|---|
| **Main** | Sun (Directional, hangat 2.2) – siang · Moon (Directional, biru 0.35) – malam | **Mixed** (Baked Indirect) | Bayangan langsung tetap real-time dan tajam, cahaya pantul diambil dari lightmap tiap suasana |
| **Fill** | Skybox / ambient trilight, area light gudang, light probe & reflection probe | **Baked** | Mengisi area gelap dengan biaya runtime hampir nol |
| **Key lokal** | Lampu gantung tengah (spot 70°, intensitas 18), tepat di depan-atas GameBot | **Realtime** | Pusat cahaya malam jatuh di GameBot & pedestal (fokus visual) |
| **Fill lokal** | Lampu gantung kiri & kanan (spot 100°, intensitas 7), simetris terhadap GameBot | **Realtime** | Mengisi area konsol, pylon, meja kerja. Bisa dinyalakan/dimatikan (saklar) tanpa "sisa cahaya" di lightmap |
| **Fill malam** | 4 lampu plafon TL di penjuru aula (spot 130°, intensitas 4, tanpa bayangan) + lampu gantung gudang (spot 115°, intensitas 9, bayangan Soft) | **Realtime** | Sudut aula & gudang tetap terlihat di malam hari. Masing-masing punya saklar, menyala otomatis saat Malam |
| **Accent** | Neon (ganti warna), monitor (Mixed), cincin pedestal & 2 pylon (cyan), emission + Bloom, berkas cahaya jendela | Realtime / Mixed | Mengarahkan perhatian ke GameBot dan area interaksi |

**Lampu terlihat menyala dari sumbernya:** spot light hanya menerangi permukaan di bawahnya, sehingga kap lampu sendiri tampak mati.
Tiap lampu gantung diberi tiga lapis: emission bohlam (HDR ×6), point light kecil di dalam kap (menerangi kap & badan lampu),
dan halo additive di mulut kap yang selalu menghadap kamera aktif (`CameraFacingGlow`). Ketiganya ikut padam lewat saklar.

**Bayangan:** main light 2048 px dengan soft shadow High; atlas bayangan lampu tambahan **4096** agar 6 peta bayangan spot
tidak diturunkan resolusinya (mode SESUDAH optimasi memakai 1024).
Bayangan GameBot di pedestal, pylon di lantai, dan kusen jendela menegaskan posisi objek. SSAO menggelapkan celah dan sudut.

### Dua kondisi pencahayaan dalam satu lingkungan

Ketentuan tugas mengingatkan bahwa **mengubah lampu real-time tidak memperbarui lightmap**. Karena itu suasana tidak sekadar
mematikan matahari, tetapi memakai **Lighting Scenario**:

1. `Final Project > 4. Bake Day & Night` mem-bake scene **dua kali**: Night (bulan, ambient trilight, fog), lalu Day (matahari, skybox).
2. Hasil tiap bake (lightmap, koefisien light probe, ambient probe, cubemap reflection probe, status bake lampu) disalin ke
   `Assets/FP_Bengkel/Lighting/Day` dan `/Night`.
3. Saat runtime, `DayNightController` (tombol **N** / panel dinding) menukar semuanya lewat `LightingScenarioSwitcher`,
   sekaligus mengganti skybox, fog, bobot Global Volume Day/Night, lampu bengkel, dan warna debu. Transisi ditutup fade singkat.

Akibatnya pantulan cahaya hangat siang tidak "tertinggal" di malam hari, dan sebaliknya.
Lampu yang memang dinyalakan/dimatikan player sengaja dibuat **Realtime** agar konsisten dengan catatan tersebut.

| | Siang | Malam |
|---|---|---|
| Main light | Matahari hangat lewat jendela, bayangan tegas | Cahaya bulan biru, lemah |
| Ambient | Skybox (intensitas 1.3) + kabut tipis biru langit (density 0.004) agar latar luar memudar ke horizon | Trilight kebiruan (dinaikkan agar sudut ruang tidak hitam pekat) + fog |
| Isi ruang siang | Skylight di 2 jendela (Area 8) + 2 **atap kaca** di plafon depan (Area 9). Semua **Baked**, hanya di-bake untuk skenario Siang | – |
| Lampu bengkel, lampu plafon, lampu gudang | Mati (bisa dinyalakan) | Menyala (bisa dimatikan, tiap kelompok lewat saklarnya sendiri) |
| Post-processing | `PP_Day`: ACES, sedikit hangat, bloom lembut | `PP_Night`: ACES, kontras lebih tinggi, warna dingin, bloom & vignette lebih kuat |
| Efek | Berkas cahaya + debu emas di jendela | Debu kebiruan, emission & neon menonjol |
| Halaman belakang | Disinari matahari, bayangan tembok & barang bekas jelas | Cahaya bulan + 4 lampu halaman & lampu dinding (hangat) |

| Siang | Malam |
|---|---|
| ![Siang](screenshots/day_overview.png) | ![Malam](screenshots/night_overview.png) |
| ![Gudang siang](screenshots/gudang_siang.png) | ![Gudang malam](screenshots/gudang_malam.png) |
| ![Player siang](screenshots/player_day.png) | ![Player malam](screenshots/player_night.png) |

---

## 7. Shader Graph

Kedua graph ada di `Assets/FP_Bengkel/Shaders/` (kategori shader **Final Project/**). Semua parameter penting di-*expose* ke Inspector.
Penjelasan node demi node: [`docs/PANDUAN_SHADER_GRAPH.md`](docs/PANDUAN_SHADER_GRAPH.md).

### `SG_EmissionPulse` (URP Lit, opaque)
Emission yang berdenyut dan **pita energi yang mengalir** sepanjang sumbu Y objek.

- *Pulse*: `Time × Pulse Speed × 2π + Pulse Phase → Sine → Remap(0..1) → Lerp(Pulse Min, Pulse Max)`
- *Band*: `Position(Object).Y × Band Frequency − Time × Band Speed → Sine → Remap → Power(Band Sharpness) × Band Strength`
- *Emission* = `Emission Color (HDR) × Emission Mask × (Pulse + Band) × Emission Boost`
- Exposed: Base Map/Color, Metallic, Smoothness, Emission Color, Emission Mask, Pulse Speed/Min/Max/Phase, Band Strength/Frequency/Speed/Sharpness, Emission Boost.
- Dipakai oleh: koil & orb pylon (`M_FP_PylonEnergy`), layar konsol (`M_FP_ConsoleScreen`), tombol (`M_FP_Button`), cincin pedestal (`M_FP_PedestalRing`), neon (`M_FP_Neon`).

### `SG_HologramScan` (URP Unlit, transparan additive, dua sisi)
Hologram GameBot di atas konsol.

- *Fresnel rim* + Base Opacity → badan hologram tipis dengan tepi terang.
- *Scanline* dari Position(World).Y yang bergerak, *flicker* dari Simple Noise(Time).
- *Reveal*: tinggi objek (Inverse Lerp Reveal Min..Max Y) + noise dibandingkan dengan `Reveal` (Step). Tepi transisi diberi Edge Color HDR yang terkena Bloom.
- Exposed: Holo Color, Edge Color, Fresnel Power, Base Opacity, Scanline Density/Speed/Strength, Flicker Speed/Strength, Reveal, Reveal Min/Max Y, Edge Width, Noise Scale, Alpha.

### Shader yang terhubung ke interaksi
Part GameBot yang harus dicari memakai material `SG_EmissionPulse` (cyan/oranye) agar berdenyut dan terlihat saat disorot senter;
saat diambil muncul burst partikel. `GameBotActivator` (tombol konsol) menganimasikan parameter shader secara langsung:
`_PulseSpeed` & `_BandStrength` & `_EmissionBoost` pada pylon/konsol/cincin naik saat aktif, `_Reveal` hologram 0 → 1
(efek scan dari bawah ke atas), serta `_EmissionColor` GameBot (mata redup → menyala). Nilai diubah pada salinan material per renderer
sehingga aset material tidak ikut berubah.

Screenshot graph: `screenshots/shadergraph_emission_pulse.png`, `screenshots/shadergraph_hologram.png` **(isi)**.

---

## 8. Particle & VFX

| Efek | Jenis | Detail | Pemicu |
|---|---|---|---|
| `P_VFX_DustMotes` | **Ambient** | Box 13×3.8×9 m, 30/detik, maks 600, prewarm, noise lembut. Warna emas (siang) / biru (malam) | Selalu aktif |
| `P_VFX_DustBeam` + mesh berkas cahaya | Ambient | Debu padat di berkas cahaya jendela, mesh prisma additive yang memudar | Siang saja |
| `P_VFX_PylonArcs` | Ambient → interaksi | Percikan listrik di orb pylon (stretched billboard + noise), 10/detik. Laju ×6 saat GameBot aktif | Konsol |
| `P_VFX_ActivationBurst` | **Burst** | 140 + 60 partikel (dua burst), cone 55°, gravitasi, collision ke lantai, warna putih → oranye → cyan; anak *Shockwave* (ring horizontal membesar) dan *Flash* | Tombol konsol |
| `P_VFX_HoloSparkle` | Interaksi | Kilau naik dari emitor hologram | Hologram aktif |

Semua material partikel memakai `Universal Render Pipeline/Particles/Unlit` additive dengan warna HDR agar terkena Bloom.
Tekstur partikel (`T_VFX_*`) dibuat sendiri.

---

## 9. Interaksi player

| # | Interaksi | Objek | Feedback |
|---|---|---|---|
| 1 | **Aktivasi GameBot** | Tombol konsol | Tombol tertekan, suara power-up, pylon & pedestal berdenyut, burst partikel + gelombang kejut, lampu pedestal berkedip, GameBot menyala, hologram muncul. Tekan lagi = standby |
| 2 | **Ganti suasana Siang/Malam** | Panel dinding barat (atau N) | Fade, lighting scenario ditukar, teks panel SIANG/MALAM, indikator berubah warna |
| 3 | **Saklar lampu** (bengkel, plafon, gudang) | 3 saklar di dinding barat: dua di kiri pintu gudang, satu di kanan pintu (lampu gudang) | Lampu on/off, bohlam/tabung TL padam, tuas berputar, indikator hijau/merah |
| 4 | **Ganti warna neon** | Papan neon | Neon & point light berganti palet warna |
| 5 | **Buka/tutup pintu** (gudang & **halaman belakang**) | Pintu gudang (barat), pintu belakang (timur) | Pintu berputar pada engsel; pintu belakang membuka ke luar menuju halaman |
| 6 | **Info objek** | GameBot, pylon, tool chest, monitor, papan halaman | Panel info (asal aset, material, LOD) |
| 7 | **Ambil & nyalakan senter** | Rak senter di dinding barat (dekat pintu gudang), lalu tombol **L** | Senter di rak hilang dan muncul di tangan avatar, bunyi klik, cahaya berkedip singkat lalu menyala, status "Senter" di HUD. Spot light Realtime selalu mengarah ke titik yang dilihat kamera (orang ketiga maupun pertama), sehingga gudang yang gelap bisa diterangi. Bayangan senter mati di profil SESUDAH optimasi |
| 8 | **Misi: cari 3 part GameBot** | Sel Baterai (pojok gudang yang gelap), Modul Sensor (rongsokan halaman), Servo Aktuator (tumpukan ban halaman) | Part berdenyut (Shader Graph SG_EmissionPulse), E = ambil: burst partikel + bunyi + pesan "(n/4)". Chip AI sudah terpasang sejak awal. Status misi di HUD kanan atas |
| 9 | **Pemindai part** | Meja kerja A (meja perkakas) | Dipegang tangan kiri avatar. Bunyi bip makin cepat & tinggi saat mendekati part, LED hijau → merah, sinyal di HUD. **G** = jatuhkan, E = ambil lagi |
| 10 | **Pasang part & kalibrasi** | Konsol aktivasi | Konsol terkunci sampai 4/4 part. E = part muncul satu per satu di badan GameBot (burst percikan). Lalu mini-game kalibrasi: tekan E saat jarum di zona hijau 3× (zona makin sempit, jarum makin cepat); meleset = percikan listrik & progres turun. Berhasil → GameBot menyala (alur aktivasi lama) dan **melambaikan tangan** |

**Player & kamera.** Player adalah avatar teknisi (baju kerja, rompi reflektif, helm proyek; senter genggam bisa diambil di rak dekat pintu gudang) yang disusun dari
primitive dan dianimasikan secara prosedural (`PlayerAvatar`: kaki & lengan berayun mengikuti kecepatan). Kamera default **orang ketiga**
di belakang bahu dengan *spherecast* agar maju saat terhalang dinding. Tombol **V** beralih ke orang pertama, dan tubuh tetap memberi
bayangan (*Shadows Only*). Player berada di layer *Ignore Raycast* sehingga raycast interaksi dan kamera tidak mengenai tubuh sendiri.
Jarak interaksi = 3 m + jarak kamera ke kepala, sehingga tombol E tetap terjangkau di mode orang ketiga.

**Teks dunia** (GUDANG, layar monitor, papan neon, panel Siang/Malam) memakai shader `P11/Text3D` dengan depth test, sehingga
tidak tembus ke depan objek lain. Komponen `TextMeshFit` menskalakan teks agar pas di panelnya, termasuk saat SIANG ↔ MALAM berganti.

| GameBot aktif | Konsol & hologram | Pylon |
|---|---|---|
| ![GameBot aktif](screenshots/gamebot_aktif.png) | ![Konsol](screenshots/konsol_hologram.png) | ![Pylon](screenshots/pylon.png) |

Petunjuk kontrol selalu tampil, reticle berubah cyan, dan nama aksi (mis. "Aktifkan GameBot") muncul saat objek bisa diinteraksi.

---

## 10. Post-processing & kamera

Dua **Global Volume** (Day & Night) dengan bobot yang diatur script, plus volume DOF khusus Shot 2.

| Efek | Day | Night | Fungsi |
|---|---|---|---|
| Tonemapping | ACES | ACES | Rentang HDR emission/bloom tetap natural |
| Color Adjustments | kontras +10, saturasi +8, filter hangat | exposure +0.4, kontras +15, saturasi −5, filter dingin | Membedakan mood |
| Bloom | threshold 1, intensitas 0.35 | threshold 1, intensitas 0.8 | Pendar neon, layar, energi pylon, hologram |
| Vignette | 0.18 | 0.30 | Fokus ke tengah |
| SSAO (renderer) | ✔ | ✔ | Kontak bayangan di sudut |
| Depth of Field | – | – | Hanya Shot 2 (close-up GameBot) |

| Shot | Posisi → target | FOV | Tujuan |
|---|---|---|---|
| 1 Overview | (6.3, 3.6, −4.5) → aula | 60° | Seluruh bengkel |
| 2 GameBot close-up | (0.9, 1.9, −0.25) → wajah GameBot | 32° | Detail material + DOF |
| 3 Meja kerja | (−1.8, 1.7, 2.3) → tool chest | 50° | Aset eksternal |
| 4 Pintu gudang | (−2.0, 1.7, −2.6) → gudang | 55° | Kedalaman ruang |
| 5 Konsol & hologram | (−0.7, 1.75, −1.9) → konsol | 52° | Interaksi utama + Shader Graph hologram |
| 6 Pylon | (3.5, 0.6, 0.8) → pylon kanan (low angle) | 45° | Model Blender + shader energi |
| 7 Orbit sinematik | mengitari GameBot, r 4.6 m | 50° | Video demo |
| 8 Halaman belakang & fasad | (19.0, 2.3, −7.3) → pintu belakang | 58° | Halaman servis dan bengkel dari luar |
| 9 Benchmark | (6.2, 2.7, −4.3) → aula | 60° | Posisi tetap untuk pengukuran |

---

## 11. Optimasi & performa

### Target
- **Perangkat uji:** laptop, GPU **AMD Radeon RX 6800M** (12 GB, driver 32.0.21045), CPU **AMD Ryzen 9 5900HX**, RAM **32 GB**, Windows 11, Direct3D 12.
- **Target:** **60 FPS** (≤ 16.7 ms/frame) pada 1920×1080, build Windows. Untuk mengukur biaya sebenarnya, VSync dimatikan saat benchmark.

### Metode pengukuran (kondisi sebanding)
Tombol **B** menjalankan benchmark standar: suasana **Malam**, GameBot **aktif** (semua efek berjalan), kamera **Shot 9** (posisi tetap),
HUD disembunyikan, VSync off, pemanasan 2 detik lalu pengukuran 10 detik. Hasil (FPS rata-rata, 1% low, frame time, CPU/GPU ms,
batches, SetPass, draw call, segitiga, shadow caster, memori tekstur) ditulis ke `FP_benchmark.csv` dan disertai screenshot.
Angka di bawah diambil dari **build Release** yang dijalankan otomatis: `GameBotLab.exe -fpautobench 3` (3× SEBELUM lalu 3× SESUDAH,
jendela 1920×1080). Nilai yang ditulis adalah **median** dari 3 pengukuran. Data mentah: [`screenshots/FP_benchmark.csv`](screenshots/FP_benchmark.csv).
Cek silang dengan **Profiler** dan jendela **Stats** dilakukan di build Development / Editor.
Langkah lengkap: [`docs/PANDUAN_OPTIMASI_PROFILING.md`](docs/PANDUAN_OPTIMASI_PROFILING.md).

### Tindakan optimasi (tombol O membandingkan langsung)

| # | Tindakan | Sebelum (setelan P11) | Sesudah | Dampak yang dituju |
|---|---|---|---|---|
| 1 | **Shadow budget** (quality level `FP_Optimized`) | shadow distance 40 m, 4 cascade, atlas lampu tambahan 2048, soft shadow High | 20 m, 2 cascade, atlas 1024, soft shadow Medium | Lebih sedikit shadow caster & pass bayangan, GPU ms turun |
| 2 | **Bayangan objek kecil & lampu monitor** | peti, drum, kursi, sampel, monitor, dll. memberi bayangan; point light monitor ber-shadow (6 sisi cubemap) | bayangan objek kecil dimatikan, monitor tanpa shadow | Shadow caster & draw call turun |
| 3 | **SSAO lebih murah** | resolusi penuh, sumber Depth Normals, sampel Medium, blur High | Downsample, sumber Depth, sampel Low, blur Medium | GPU ms turun, prepass normal hilang |
| 4 | **LOD** | LOD Bias 2 (model detail dipertahankan hingga jauh) | LOD Bias 1, pylon/konsol LOD0→LOD1→LOD2 (7.044 → 1.966 → 656 segitiga) | Segitiga turun di sudut lebar |
| 5 | **Occlusion culling** | tidak dipakai | data di-bake, semua kamera memakai occlusion culling | Isi gudang tidak dirender bila terhalang dinding |
| 6 | **Bloom & partikel** | bloom downscale Half, debu ambient maks 600 | downscale Quarter, debu maks 40 % | Biaya post-process & overdraw turun |

Static batching (objek statis), baked lighting untuk fill, dan material bersama (prefab) sudah dipakai di kedua mode.

### Profil grafis & pemilihan otomatis per perangkat

Selain SEBELUM dan SESUDAH, ada profil **HIGH** untuk GPU yang lebih kuat. Saat aplikasi dibuka, `OptimizationToggle` membaca
`SystemInfo.graphicsDeviceName` dan VRAM: GPU terintegrasi (Intel Iris Xe / UHD, AMD Radeon Graphics APU, VRAM < 2 GB) langsung memakai
**SESUDAH optimasi** (target 60 FPS), sedangkan GPU diskrit memakai **HIGH**. Tombol **O** tetap bisa memilih profil mana pun.

| Profil | Quality level | Isi | Untuk |
|---|---|---|---|
| SEBELUM | `PC` | setelan Praktikum 11 (lihat tabel di atas) | pembanding |
| SESUDAH | `FP_Optimized` | 6 tindakan optimasi di atas | GPU terintegrasi, target 60 FPS |
| HIGH | `FP_High` | setelan P11 + **MSAA 4×**, main light shadow **4096**, shadow distance **50 m**, bloom high quality, occlusion culling tetap aktif | GPU diskrit |

`-fpautobench 3` kini mengukur ketiga profil berurutan (3× SEBELUM, 3× SESUDAH, 3× HIGH).

### Perangkat uji kedua: GPU terintegrasi

- **Perangkat:** Lenovo Yoga 7, GPU **Intel Iris Xe Graphics**, CPU **(isi)**, RAM **(isi)**, Windows 11, 1920×1080.
- **Target:** 60 FPS dengan profil SESUDAH optimasi.

| Metrik | SEBELUM | SESUDAH | HIGH |
|---|---|---|---|
| FPS rata-rata | (isi) | (isi) | (isi) |
| Frame time rata-rata (ms) | (isi) | (isi) | (isi) |
| 1% low FPS | (isi) | (isi) | (isi) |
| GPU (ms) | (isi) | (isi) | (isi) |
| Draw calls | (isi) | (isi) | (isi) |
| Shadow casters | (isi) | (isi) | (isi) |

### Hasil sebelum–sesudah (median 3×, kondisi benchmark sama)

Diukur pada build final (bengkel + gudang + taman & latar luar), 11 Desember 2026.

| Metrik | Sebelum (`PC`) | Sesudah (`FP_Optimized`) | Perubahan |
|---|---|---|---|
| FPS rata-rata | 257.7 | 294.0 | **+14.1 %** |
| Frame time rata-rata (ms) | 3.88 | 3.40 | −12.4 % |
| 1% low FPS | 130.6 | 180.5 | **+38.2 %** |
| CPU main thread (ms) | 1.80 | 1.78 | −1.1 % |
| GPU (ms) | 2.38 | 1.68 | **−29.4 %** |
| SetPass calls | 113 | 81 | −28.3 % |
| Draw calls | 999 | 531 | **−46.8 %** |
| Segitiga | 962.643 | 380.402 | **−60.5 %** |
| Shadow casters | 706 | 271 | **−61.6 %** |
| Memori tekstur (MB) | 92.2 | 92.2 | 0 % |

*Batches* tidak tersedia di build Release (penghitungnya hanya ada di build Development), sehingga dipakai *SetPass* dan *draw calls*.

**Analisis.** Target 60 FPS sudah jauh terlampaui di kedua mode, jadi optimasi ini memberi ruang (*headroom*) untuk perangkat yang lebih lemah.
Beban scene ada di **GPU** (CPU tetap ±1.8 ms), sehingga penghematan terbesar datang dari pass bayangan: shadow caster turun 62 %
(bayangan objek kecil & lampu monitor dimatikan, shadow distance 40 → 20 m, cascade 4 → 2) dan draw call turun 47 %.
Segitiga turun 61 % karena LOD bias 1 dan pass bayangan yang lebih sedikit. 1% low naik 38 %, artinya frame yang terlambat jauh lebih jarang
(satu dari tiga putaran SEBELUM sempat turun ke 216 FPS, sedangkan ketiga putaran SESUDAH stabil di 290–296 FPS).

**Dampak visual** (bandingkan `benchmark_sebelum.png` dan `benchmark_sesudah.png`, posisi kamera sama): hampir tidak terlihat.
Peti, drum, dan kursi tidak lagi memberi bayangan sendiri, tetapi tetap tampak menapak lantai berkat SSAO & lightmap.
Cahaya monitor menyebar sedikit lebih luas ke dinding karena point light-nya tidak lagi ber-shadow. Bayangan di luar 20 m tidak ada,
tetapi aula hanya 14 m. Bloom sedikit lebih lebar. Pusat cahaya, lampu, neon, dan hologram tidak berubah.

| Sebelum | Sesudah |
|---|---|
| ![Sebelum](screenshots/benchmark_sebelum.png) | ![Sesudah](screenshots/benchmark_sesudah.png) |

Screenshot Profiler & Stats (diambil manual di Editor / build Development): `screenshots/profiler_sebelum.png`,
`screenshots/profiler_sesudah.png`, `screenshots/stats_window.png` **(isi)**.

---

## 12. Struktur folder

```
final_project/
├── README.md                     dokumen ini
├── docs/                         panduan setup, Shader Graph, profiling, video, checklist
├── FP_UnityProject/              project Unity (buka folder ini)
│   └── Assets/
│       ├── FP_Bengkel/
│       │   ├── Art/Models        ChargingPylon.fbx, ControlConsole.fbx (Blender)
│       │   ├── Art/Textures      tekstur PBR buatan sendiri
│       │   ├── Art/VFX           tekstur partikel
│       │   ├── Shaders           SG_EmissionPulse, SG_HologramScan
│       │   ├── Materials, Prefabs, Settings, Lighting (Day/Night), Scenes
│       │   └── Scripts/Runtime + Scripts/Editor (menu "Final Project")
│       └── P11_Bengkel/          aset & script Praktikum 11 yang dipakai ulang
├── blender/                      script model, FP_Props.blend, render pratinjau
├── tools/                        generator tekstur & Shader Graph, fp_garden_assets.py (aset taman)
├── source_assets/polyhaven/      aset taman mentah (glTF + tekstur 1K)
├── screenshots/                  screenshot laporan + FP_benchmark.csv (auto/ = hasil -fpshots, tidak di-commit)
└── Build/                        hasil build & log (tidak di-commit)
```

---

## 13. Kendala & solusi singkat

| Kendala | Solusi |
|---|---|
| Lightmap tidak berubah saat lampu diganti | Lighting Scenario: bake Day & Night terpisah, ditukar saat runtime; lampu yang bisa di-toggle dibuat Realtime |
| Hologram transparan menutupi objek di belakang | Blend additive, ZWrite off, tanpa shadow & tanpa light probe |
| Membandingkan sebelum/sesudah secara adil | Mode optimasi dapat ditukar di build yang sama (O), benchmark otomatis dengan kamera & kondisi tetap (B) |
| Varian shader hilang di build saat ganti quality level | URP asset optimasi didaftarkan sebagai quality level sendiri sehingga ikut masuk build |
| Lampu gantung tampak mati walau lantai terang | Spot light di bawah kap tidak menerangi kapnya sendiri → emission bohlam ×6, point light di dalam kap, halo menghadap kamera |
| Pusat cahaya malam meleset ke konsol | Tiga lampu setara diganti hierarki key (tengah, di atas GameBot) + fill simetris yang lebih redup |
| Tulisan tembus ke depan objek & meluber dari panel | Shader `GUI/Text` (ZTest Always) diganti shader `P11/Text3D` (ZTest LEqual) + `TextMeshFit` |
| Langit malam di jendela tampak seperti siang | Skybox procedural menghitung atmosfer dari arah bulan → exposure 0.035 & atmosfer ditipiskan |
| Teks monitor tidak terbaca | Layar putih + Bloom menelan teks → layar gaya terminal (biru gelap) dengan teks cyan |
| Bayangan spot buram ("shadow resolution reduced") | Atlas bayangan lampu tambahan 2048 → 4096 |
| Player tidak terlihat (first-person) | Avatar teknisi + kamera orang ketiga dengan spherecast, tombol V |
| Suasana siang terlalu gelap (cahaya hanya dari 2 petak sinar matahari) | Skylight Baked di jendela + atap kaca, ambient 1.3, post exposure +0.5. Hanya di-bake untuk Siang |
| Di luar jendela kosong | Latar luar + taman kecil, pintu taman, kabut tipis siang agar tepi tanah tidak terlihat |
| Model pohon Poly Haven terlalu berat (2–4 juta segitiga) | Pohon stilasi buatan sendiri; pohon latar tanpa bayangan & tanpa lightmap |
| Pohon taman terlalu dekat kamera Shot 8 (menutup ±1/3 gambar) | Pohon dipindah ke tepi timur dekat pagar (±6 m dari kamera) sehingga menjadi bingkai kanan, bukan penghalang |
| Player bisa keluar taman lewat pojok barat (celah antara sudut bangunan dan pagar) | Dua ruas pagar + collider tak terlihat di pojok barat laut & barat daya |
| Atap kaca siang padam setelah project dibuka di Editor | URP menyalakan keyword `_EMISSION` hanya bila flag GI material berisi *AnyEmissive*; flag `None` diganti `RealtimeEmissive`, material lama diperbaiki otomatis saat build scene |
| Bagian dalam bengkel & gudang terlalu gelap saat malam | Ambient malam dinaikkan + 4 lampu plafon TL dan lampu gantung gudang (Realtime, masing-masing dengan saklar) |

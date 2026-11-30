# Praktikum 11 – Progress Final Project Pekan 13
# Bengkel GameBot: Scene, Material, Lighting, Post-processing & Interaksi (Unity URP)

<!--
CATATAN UNTUK KELOMPOK (tidak tampil di GitHub):
- Tambahkan screenshot ke folder screenshots/ sesuai nama file pada laporan ini.
- Bagian bertanda "(isi)" diisi setelah scene dijalankan / di-bake di laptop masing-masing.
- Sesuaikan pembagian pekerjaan bila berbeda.
-->

## 1. Identitas Kelompok

| Keterangan | Isi |
|---|---|
| Anggota 1 | Agil Lukman Hakim Muchdi - 5025241037 |
| Anggota 2 | Pradhipta Raja Mahendra - 5025241055 |
| Kelompok | Murid Bapak |
| Engine | Unity 6 (6000.6.11f1), Universal Render Pipeline (URP) |
| Video demo | (isi tautan video) |

### 1.1 Pembagian Pekerjaan

| Anggota | Pekerjaan |
|---|---|
| Agil Lukman Hakim Muchdi | Pipeline aset Blender → Unity (export FBX, konversi tekstur PBR), material & texturing, lighting Day/Night, percobaan baked/mixed lighting |
| Pradhipta Raja Mahendra | Player controller & kamera, sistem interaksi (lampu, pintu, info, neon), post-processing & sudut kamera, eksperimen Inspector, video demo |
| Bersama | Konsep scene, komposisi, review, dan laporan |

---

## 2. Konsep Scene

- **Tema:** *Bengkel GameBot*, sebuah bengkel/lab robot kecil tempat GameBot Red Edition (model buatan kelompok) dipajang dan dirawat.
- **Gambaran lingkungan:** aula bengkel berdinding bata dengan lantai beton, dua meja kerja kayu, tool chest logam, kursi logam, drum dan peti kayu. Di dinding utara ada papan neon **"GAMEBOT LAB"**. Di sisi barat ada pintu menuju **gudang**. Cahaya matahari/bulan masuk lewat dua jendela di dinding timur.
- **Fokus visual:** GameBot berdiri di atas pedestal gelap dengan cincin LED cyan, tepat di tengah garis pandang player saat pertama muncul.
- **Dua suasana:** *Day* (siang, hangat, cahaya dari jendela) dan *Night* (malam, gelap kebiruan, diterangi lampu gantung dan neon).

### 2.1 Denah dan Jalur Eksplorasi

```text
                 z=+5 ┌──────────────────── Dinding Utara (bata) ────────────────────┐
                      │ [Meja A + Tool Chest]   [NEON GAMEBOT LAB]   [Meja B + Monitor]│
         ┌────────────┤  (kursi)                                         (kursi)     │
         │  GUDANG    │                                                              ║ jendela
         │ peti x5    │      (lampu 1)      (lampu 2)          (lampu 3)              │
         │ drum x2    ▯ pintu            [ GameBot di pedestal ]          [sampel    │
         │ area light │ saklar                                             material] │
         └────────────┤                                                              ║ jendela
                      │ [peti x3]               ▲ spawn player               [drum x3]│
                 z=-5 └──────────────────── Dinding Selatan ─────────────────────────┘
                   x=-12  x=-7                                                    x=+7
```

Jalur: **spawn → GameBot (info) → papan neon (ganti warna) → meja kerja (tool chest, monitor) → saklar lampu → pintu gudang → gudang**. Jalan tengah dibiarkan kosong. Properti diletakkan di tepi ruangan supaya player bisa bergerak bebas tanpa tersangkut.

---

## 3. Kemajuan Pekan Ini

| Kondisi awal (Praktikum 10) | Perubahan pekan ini (Praktikum 11) |
|---|---|
| GameBot dan tool chest dirender di Blender (Eevee), scene statis berupa pedestal + backdrop | Scene dipindah ke **Unity URP** dan dapat dijelajahi secara real-time |
| 1 model sendiri + 1 model eksternal | 1 model sendiri + **5 model eksternal** + 4 set tekstur permukaan, 7 prefab |
| Material Principled BSDF (Blender) | **23 material URP Lit** (+2 skybox), map ARM dikemas ulang untuk URP |
| Three-point lighting studio | Lighting **Day & Night** (Directional, Spot, Point, Area), shadow, light/reflection probe, **baked/mixed lighting** |
| Color management AgX | **Global Volume**: Tonemapping, Color Adjustments, Bloom, Vignette + **SSAO** + **Depth of Field** |
| Tidak ada interaksi | Player first-person (WASD + mouse), collider, **4 interaksi**, HUD petunjuk kontrol |

Screenshot: `screenshots/01_overview_day.png`, `screenshots/02_overview_night.png`

| Day | Night |
|---|---|
| ![Day](screenshots/01_overview_day.png) | ![Night](screenshots/02_overview_night.png) |

---

## 4. Aset dan Penyusunan Scene

### 4.1 Daftar Aset dan Kontribusi Kelompok

| Aset | Jenis | Asal / Pembuat | Lisensi | Kontribusi kelompok |
|---|---|---|---|---|
| **GameBot Red Edition** | Model utama | **Buatan kelompok** (Blender, Praktikum 9–10) | Milik kelompok | Modeling, UV mapping, 5 texture map, export ke Unity |
| Metal Tool Chest | Model | [Poly Haven](https://polyhaven.com/a/metal_tool_chest) – John Hutcheson | CC0 | Material PBR disusun ulang untuk URP |
| Wooden Crate 01 | Model (prefab, 8×) | [Poly Haven](https://polyhaven.com/a/wooden_crate_01) – James Ray Cock | CC0 | Prefab + collider |
| Hanging Industrial Lamp | Model (prefab, 3×) | [Poly Haven](https://polyhaven.com/a/hanging_industrial_lamp) – Kuutti Siitonen | CC0 | Prefab + Spot Light, emission bohlam, kaca transparan |
| Barrel 03 | Model (prefab, 5×) | [Poly Haven](https://polyhaven.com/a/barrel_03) – Serhii Khromov | CC0 | Prefab + collider |
| Metal Stool 01 | Model (prefab, 2×) | [Poly Haven](https://polyhaven.com/a/metal_stool_01) – Ulan Cabanilla | CC0 | Prefab + collider |
| Garage Floor | Tekstur (lantai) | [Poly Haven](https://polyhaven.com/a/garage_floor) | CC0 | Material batu/beton |
| Factory Brick | Tekstur (dinding) | [Poly Haven](https://polyhaven.com/a/factory_brick) | CC0 | Material bata |
| Wood Table 001 | Tekstur (meja) | [Poly Haven](https://polyhaven.com/a/wood_table_001) | CC0 | Material kayu |
| Metal Plate | Tekstur (pintu, atap) | [Poly Haven](https://polyhaven.com/a/metal_plate) | CC0 | Material logam |
| Ruangan, meja kerja, pedestal, monitor, papan neon, saklar, pintu | Geometri | **Dibuat kelompok** lewat script builder | – | Mesh box dengan UV dalam meter |
| Semua script C# | Kode | **Dibuat kelompok** | – | Player, interaksi, HUD, builder scene |

### 4.2 Pipeline Blender → Unity

Script `tools/p11_prepare_assets.py` dijalankan di Blender tanpa membuka UI (`blender -b --python ...`). Script ini mengekspor semua model ke FBX dan menyiapkan tekstur untuk URP. Hasilnya ditulis ke `P11_Bengkel/P11_AssetManifest.json`, lalu dibaca oleh menu Unity **P11 → Build Semua**.

| Pemeriksaan | Masalah yang dicegah | Penanganan |
|---|---|---|
| **Scale** | Model terlalu besar/kecil (Blender cm vs m) | Export `FBX_SCALE_ALL` + *Apply Unit*. Di Unity `Scale Factor = 1`, *Use File Scale* aktif → 1 unit = 1 meter. GameBot tetap 1.44 × 2.50 × 0.69 m |
| **Orientasi** | Model rebah 90° (Blender Z-up, Unity Y-up) | Forward −Z, Up Y, **Apply Transform**. Rotasi root di Unity (0, 0, 0). Model yang menghadap −Y di Blender menghadap +Z di Unity |
| **Pivot** | Objek melayang/tenggelam saat diletakkan | Pivot setiap model dipindah ke **tengah-bawah** (kaki), sehingga posisi y = 0 berarti tepat di lantai |
| **Normal** | Permukaan gelap/terbalik, normal map salah | Normal diimport dari FBX. **12 n-gon** GameBot ditriangulasi supaya tangent ikut terekspor. Tangent dihitung **MikkTSpace** (sama dengan Blender) |
| **UV** | Tekstur melar / lightmap bocor | UV0 dari Blender dipakai untuk tekstur. **UV2 untuk lightmap** dibuat otomatis (*Generate Lightmap UVs*) |
| **Material** | Material FBX tidak kompatibel URP | Material FBX di-*remap* ke material **URP Lit** buatan builder |

Screenshot: `screenshots/03_import_settings.png` (Inspector FBX: Scale Factor, Generate Lightmap UVs, Materials remap)

![Import Settings](screenshots/03_import_settings.png)

### 4.3 Komposisi

| Elemen | Pengaturan | Alasan |
|---|---|---|
| GameBot | Tengah aula, di atas pedestal ⌀ 2.2 m, diputar 180° menghadap spawn | Fokus utama, langsung terlihat saat mulai |
| Lampu gantung | 3 buah di garis tengah, satu tepat di depan GameBot | Menerangi fokus dan jalur jalan |
| Meja kerja | Menempel dinding utara, kiri-kanan papan neon | Komposisi simetris yang membingkai GameBot |
| Properti kecil | Peti dan drum dikelompokkan di sudut | Mengisi ruang kosong tanpa menghalangi jalur |
| Gudang | Ruang kedua lewat pintu | Memberi tujuan eksplorasi dan tempat percobaan baked lighting |

### 4.4 Hierarchy, Folder, dan Prefab

```text
Hierarchy                              Project (Assets/P11_Bengkel)
├── Environment                        ├── Art/Models        (FBX)
│   ├── Lantai / Atap / Dinding        ├── Art/Textures      (per model + Surfaces)
│   ├── Jendela                        ├── Materials         (M_*)
│   └── Pintu_Gudang (engsel)          ├── Prefabs           (P_*)
├── Props                              ├── Scenes            (Day, Night)
│   ├── Area_GameBot                   ├── Settings          (PP_*, LS_*)
│   ├── Area_MejaKerja                 ├── Generated/Meshes  (mesh box)
│   ├── Papan_Neon                     └── Scripts/Runtime, Scripts/Editor
│   ├── Display_Sampel_Material
│   ├── Prop_Pendukung / Isi_Gudang
│   └── Saklar_Lampu
├── Lighting (Sun/Moon, Lampu_Gantung, Neon, Monitor, Area, Probes)
├── Cameras (Shot 1–4)
├── PostProcessing (Global Volume, Volume_DOF_Shot2)
├── Player (PlayerCamera)
└── Systems (HUD, SceneControls, CameraShotDirector)
```

| Prefab | Dipakai | Isi |
|---|---|---|
| `P_WoodenCrate` | 8× | Model + BoxCollider |
| `P_Barrel` | 5× | Model + BoxCollider |
| `P_HangingLamp` | 3× | Model + **Spot Light** (mengubah prefab = mengubah ketiga lampu) |
| `P_Workbench` | 2× | Mesh kayu + kaki logam + collider |
| `P_MetalStool` | 2× | Model + BoxCollider |
| `P_GameBot`, `P_MetalToolChest` | 1× | Model + collider + **InfoPoint** |

Screenshot: `screenshots/04_hierarchy_project.png`

![Hierarchy](screenshots/04_hierarchy_project.png)

---

## 5. Material dan Texturing

### 5.1 Penyesuaian PBR Map untuk URP

Tekstur Poly Haven memakai map **ARM** (R = Ambient Occlusion, G = Roughness, B = Metallic). Shader **URP Lit** membaca format yang berbeda:

| Input URP Lit | Format yang dibaca URP | Dibuat dari | Color Space |
|---|---|---|---|
| Base Map | RGB warna | Diffuse / Base Color | sRGB |
| Metallic Map | **R = Metallic, A = Smoothness** | B (metal) dan **1 − G (roughness)** dari ARM | Non-Color (sRGB off) |
| Occlusion Map | channel **G** | R dari ARM (disimpan abu-abu) | Non-Color |
| Normal Map | Normal OpenGL (Y+) | `nor_gl` | Texture Type = Normal map |
| Emission Map | RGB warna | Emission / emissive | sRGB |

**Smoothness = 1 − Roughness.** Blender dan glTF memakai *roughness* (makin besar makin kasar), sedangkan Unity memakai *smoothness* (makin besar makin mengkilap). Hasil packing sudah diverifikasi per piksel: Metallic identik dan Smoothness = 1 − Roughness (selisih < 0.000001).

### 5.2 Material Utama (karakter permukaan berbeda)

| Material | Karakter | Base Color | Metallic | Smoothness | Normal | Tiling |
|---|---|---|---|---|---|---|
| `M_Floor_Concrete` | **Batu/beton** lantai | garage_floor | map (≈0.00) | map (rata-rata ≈0.36) | ✔ | 0.53 (tekstur 1.89 m) |
| `M_Wall_Brick` | **Batu bata** dinding | factory_brick | map (≈0.01) | map (≈0.18, sangat kasar) | ✔ | 0.67 (1.5 m) |
| `M_Wood_Workbench` | **Kayu** meja | wood_table_001 | map (≈0.01) | map (≈0.75, kayu dipernis) | ✔ | 0.67 (1.5 m) |
| `M_Metal_Plate` / `M_Door_Metal` | **Logam** pelat | metal_plate (pintu: tint hijau) | map (≈0.39) | map (≈0.41) | ✔ | 2.0 (0.5 m) |
| `M_Exp_Logam` | Logam halus (tanpa tekstur) | (0.78, 0.79, 0.82) | **1.0** | **0.8** | – | – |
| `M_GameBot_PBR` | Cat merah + logam + layar | gamebot_basecolor_red | map (biner) | map (layar ≈0.78, logam ≈0.65, cat ≈0.54) | ✔ | 1 |
| `M_Window_Glass` | Kaca transparan | (0.75, 0.85, 0.92), alpha 0.15 | 0 | 0.95 | – | – |

Saat Metallic Map terpasang, slider **Smoothness** di Inspector menjadi **pengali** nilai alpha map (URP: `smoothness = map.a × _Smoothness`). Karena itu eksperimen Smoothness dilakukan pada `M_Exp_Logam` yang tidak memakai tekstur.

Screenshot: `screenshots/05_material_inspector.png`

![Material](screenshots/05_material_inspector.png)

### 5.3 UV dan Tiling

- Mesh ruangan (lantai, dinding, atap, meja) dibuat script dengan **UV dalam satuan meter**: 1 unit UV = 1 m.
- Tiling material = **1 / ukuran nyata tekstur**. Contoh: tekstur bata mewakili 1.5 m, sehingga tiling = 0.67.
- Dengan cara ini **satu material dipakai di dinding sepanjang apa pun tanpa melar**. Satu bata selalu berukuran sama, baik di dinding aula 14 m maupun di potongan dinding jendela 1 m.
- Model eksternal dan GameBot memakai UV bawaannya (tiling 1).

### 5.4 Material Emission dan Lampu Pendukung

| Objek | Material | Emission (HDR) | Lampu pendukung | Baked Emissive |
|---|---|---|---|---|
| Papan neon | `M_Emission_Neon` | cyan × 4 | Point Light cyan, range 4 m | Ya |
| Layar monitor | `M_Emission_Screen` | biru × 1.6 | Point Light biru, range 2.5 m | Ya |
| Tanda "GUDANG" | `M_Emission_Sign` | hijau × 2.5 | – | Ya |
| Cincin pedestal | `M_Emission_Accent` | cyan × 1.5 | – | Ya |
| Bohlam lampu gantung | `M_hanging_industrial_lamp` | emissive map × 3 | **Spot Light** (prefab) | Tidak (bisa dimatikan) |
| Mata & indikator GameBot | `M_GameBot_PBR` | emission map × 2 | – | Tidak |

Emission hanya membuat **permukaan itu sendiri** tampak bercahaya (dan memicu Bloom). Permukaan itu tidak menerangi objek lain secara real-time. Karena itu neon dan monitor diberi **Point Light** agar dinding dan meja di sekitarnya ikut terang. Emission yang ditandai *Baked Emissive* juga ikut menyumbang cahaya ke lightmap saat di-bake.

Screenshot: `screenshots/06_emission.png`

![Emission](screenshots/06_emission.png)

---

## 6. Lighting dan Suasana Scene

### 6.1 Dua Versi Pencahayaan

Kedua suasana dibuat sebagai **scene terpisah** (`P11_Bengkel_Day.unity`, `P11_Bengkel_Night.unity`) dengan geometri yang sama. Tombol **N** saat Play berpindah antar-scene. Karena scene dimuat ulang, lightmap milik masing-masing scene ikut terpakai.

| Komponen | Day (siang) | Night (malam) |
|---|---|---|
| Main light | **Sun** (Directional), rotasi (32°, −115°), warna (1.00, 0.95, 0.87), intensity **2.2** | **Moon** (Directional), rotasi (28°, −100°), warna (0.55, 0.67, 1.00), intensity **0.35** |
| Environment | Skybox Procedural (exposure 1.25), **Ambient Source = Skybox**, intensity 1.0 | Skybox gelap (exposure 0.12), **Ambient = Gradient/Trilight** biru gelap |
| Reflection | Skybox, intensity 1.0 | Skybox, intensity 0.45 |
| Lampu gantung (3 Spot) | **Mati** (cahaya dari jendela cukup) | **Menyala**, hangat (1.00, 0.82, 0.60) |
| Neon (Point) | intensity 1.2 | intensity 2.5 |
| Fog | Mati | Exponential², density 0.015, biru gelap |
| Post-processing | `PP_Day` | `PP_Night` |

### 6.2 Lampu dan Parameternya

| Lampu | Tipe | Mode | Intensity | Range / Angle | Shadow | Fungsi |
|---|---|---|---|---|---|---|
| Sun / Moon | Directional | **Mixed** | 2.2 / 0.35 | – | Soft | Cahaya utama lewat jendela timur |
| Lampu Gantung ×3 | Spot | **Mixed** | 12 | range 9 m, spot 110° (inner 60°) | Soft | Pencahayaan lokal ke bawah, menyorot GameBot dan jalur |
| Neon | Point | Realtime | 1.2 / 2.5 | 4 m | – | Pendukung emission neon (warnanya bisa diganti) |
| Monitor | Point | Mixed | 1.2 | 2.5 m | Soft | Cahaya biru di meja kerja |
| Gudang | **Area** (persegi 1.4 × 0.6 m) | **Baked** | 4 / 6 | – | (baked) | Penerangan gudang, hanya muncul setelah bake |

**Shadow:** URP asset diatur dengan main light shadow 2048 px, *additional light shadows* aktif (2048 px), **soft shadows**, dan shadow distance 40 m. Bayangan GameBot di pedestal, bayangan peti di lantai, dan bayangan kusen jendela memperjelas posisi serta kontak objek dengan lantai. SSAO menambah kegelapan pada celah dan sudut pertemuan.

| Screenshot | |
|---|---|
| Day | ![Lighting Day](screenshots/07_lighting_day.png) |
| Night | ![Lighting Night](screenshots/08_lighting_night.png) |

### 6.3 Percobaan Baked / Mixed Lighting

**Pengaturan:**
- Semua geometri ruangan, meja, peti, drum, pedestal, dan GameBot ditandai **Static (Contribute GI)**. Pintu tidak static karena bergerak.
- Lighting Settings (`LS_Day`, `LS_Night`): **Baked Global Illumination** aktif, Lighting Mode **Shadowmask**, Progressive GPU, resolusi lightmap 16 texel/m, max 1024, **Ambient Occlusion baked** aktif.
- **Light Probe Group** (aula + gudang) dan **Reflection Probe** (box projection) untuk objek dinamis dan pantulan logam.
- Bake: menu **P11 → 4. Bake Lighting Scene Aktif**, atau Window → Rendering → Lighting → *Generate Lighting*.

**Hasil pengamatan** (bandingkan `09_bake_before.png` dan `10_bake_after.png`; pada kedua gambar kiri = Day, kanan = Night, sudut kamera sama):

| Aspek | Sebelum bake | Sesudah bake |
|---|---|---|
| Scene Day: aula | Dinding bata dan lantai terlihat cukup terang, GameBot merah terbaca jelas | Aula jauh lebih gelap. GameBot hampir hitam, yang tersisa hanya pantulan jendela di lantai, neon, dan layar monitor |
| Scene Night: aula | Lantai di bawah lampu gantung terang hangat, GameBot terbaca | Hampir sama dengan sebelum bake. Dinding sedikit lebih gelap |
| Sumber cahaya tidak langsung | *Ambient* skybox realtime menyinari semua objek, termasuk bagian dalam ruangan | Cahaya tidak langsung objek static dibaca dari lightmap yang memperhitungkan atap dan dinding |
| Waktu bake | – | ± 4 detik per scene (LightBaker 3,6–4,0 detik) dengan Progressive GPU pada AMD Radeon RX 6800M |

**Mengapa scene Day justru lebih gelap setelah bake?** Sebelum bake, Unity memakai *ambient* skybox (Ambient Source = Skybox) untuk semua objek tanpa memperhitungkan apakah langit benar-benar terlihat. Aula yang beratap ikut tersinari seolah-olah terbuka. Setelah bake, objek yang ditandai *Static (Contribute GI)* mengambil cahaya tidak langsung dari lightmap. Lightmap menghitung bahwa langit hanya masuk lewat dua jendela timur, sedangkan lampu gantung dimatikan pada scene Day. Hasilnya lebih realistis untuk ruangan tertutup, tetapi gelap. Scene Night tidak banyak berubah karena penerangan utamanya berasal dari lampu gantung (Mixed) yang cahaya langsungnya tetap realtime.

**Pengamatan penting (Mixed vs Baked):**
1. **Mixed** (Sun, lampu gantung): cahaya langsung tetap real-time, sehingga bayangan **pintu** yang bergerak tetap benar. Cahaya pantulnya diambil dari lightmap.
2. Saat lampu gantung dimatikan lewat saklar (scene Night yang sudah di-bake), cahaya langsungnya hilang, tetapi **pantulan hangat di atap yang sudah tersimpan di lightmap tetap ada**. Lightmap tidak ikut berubah saat lampu diubah real-time.
3. Saat warna neon diganti, Point Light-nya berubah warna, tetapi **pantulan cyan hasil bake di dinding tetap cyan**. Hal yang sama berlaku untuk lampu yang diubah saat runtime.
4. **Baked** (Area Light gudang) paling ringan dijalankan karena tidak dihitung lagi saat runtime. Kekurangannya, Area Light tidak bisa diubah saat Play dan tidak menerangi objek dinamis kecuali lewat light probe.

**Sebelum bake** (kiri Day, kanan Night)

![Before](screenshots/09_bake_before.png)

**Sesudah bake** (kiri Day, kanan Night)

![After](screenshots/10_bake_after.png)

---

## 7. Post-processing dan Kamera

### 7.1 Global Volume

Post-processing aktif pada setiap kamera (*Rendering → Post Processing* ✔) dan diatur lewat **Global Volume**:

| Override | Parameter | Day (`PP_Day`) | Night (`PP_Night`) | Tujuan |
|---|---|---|---|---|
| **Tonemapping** | Mode | ACES | ACES | Memetakan HDR ke layar tanpa *clipping*; detail terang (jendela, neon) tetap terbaca |
| **Color Adjustments** | Post Exposure | 0.0 | 0.4 | Malam sedikit dicerahkan agar area gelap tetap terbaca |
| | Contrast | 10 | 15 | Bentuk objek lebih tegas |
| | Saturation | 8 | −5 | Siang lebih hidup, malam lebih dingin |
| | Color Filter | (1.00, 0.98, 0.95) hangat | (0.92, 0.96, 1.00) dingin | Menguatkan suasana |
| **Bloom** | Threshold / Intensity / Scatter | 1.0 / **0.35** / 0.65 | 1.0 / **0.8** / 0.65 | Hanya piksel HDR > 1 (emission, bohlam) yang berpendar |
| **Vignette** | Intensity | 0.18 | 0.30 | Mengarahkan mata ke tengah |
| **Depth of Field** | Bokeh, fokus 2.06 m, 85 mm, f/2.8 | hanya Shot 2 | hanya Shot 2 | Close-up GameBot, latar blur |
| **SSAO** (Renderer Feature) | default URP | aktif | aktif | Kontak objek–lantai dan celah lebih jelas |

Threshold Bloom = 1 sengaja dipakai agar hanya permukaan emission (nilai HDR > 1) yang berpendar, bukan dinding yang terkena cahaya. Dengan begitu Bloom tidak berlebihan dan scene tetap terbaca.

### 7.2 Sudut Kamera (tombol C)

| Shot | Posisi → Target | FOV | Fungsi |
|---|---|---|---|
| Player | first-person, tinggi mata 1.65 m | 70° | Eksplorasi |
| Shot 1 – Overview | (6.3, 3.6, −4.5) → tengah aula | 60° | Komposisi keseluruhan |
| Shot 2 – GameBot Close-up | (0.9, 1.9, −0.25) → wajah GameBot | 32° | Detail material + **DOF** |
| Shot 3 – Meja Kerja | (−1.8, 1.7, 2.3) → tool chest | 50° | Material logam & kayu |
| Shot 4 – Pintu Gudang | (−2.0, 1.7, −2.6) → pintu | 55° | Interaksi pintu & baked light gudang |

### 7.3 Perbandingan Post-processing ON / OFF (tombol P, sudut kamera sama)

| OFF | ON |
|---|---|
| ![PP OFF](screenshots/11_pp_off.png) | ![PP ON](screenshots/12_pp_on.png) |

Perbandingan diambil di scene Night dari Shot 1 (Overview). Saat **OFF**: seluruh ruangan tampak lebih terang dan datar, dinding bata serta meja kerja terlihat jelas, warna lebih pucat, dan neon serta layar monitor tidak berpendar. Saat **ON**: kontras naik, saturasi turun dan warna menjadi lebih dingin, vignette menggelapkan tepi gambar, dan Bloom memberi pendar pada neon, layar, dan cincin pedestal. Perhatian penonton terkumpul pada GameBot di area lampu, sehingga suasana malam lebih terasa. Kekurangannya, sudut ruangan yang jauh dari lampu menjadi sangat gelap.

![DOF](screenshots/13_dof_shot2.png)

---

## 8. Interaksi Pengguna

### 8.1 Kontrol

| Tombol | Fungsi |
|---|---|
| W A S D | Bergerak |
| Mouse | Arah pandang (first-person) |
| Shift / Space | Lari / lompat |
| **E** | Interaksi dengan objek yang ditunjuk crosshair |
| C | Ganti sudut kamera |
| P | Post-processing ON/OFF |
| N | Ganti suasana Day ↔ Night |
| H | Sembunyikan/tampilkan HUD |
| Esc / klik | Lepas / kunci kursor |

Petunjuk kontrol tampil di kiri atas layar. Saat crosshair mengarah ke objek interaktif dalam jarak 3 m, muncul petunjuk seperti **"[E] Buka pintu gudang"**.

### 8.2 Collider

Player memakai **CharacterController** (tinggi 1.8 m, radius 0.3 m, step offset 0.35 m) sehingga tidak bisa menembus objek. Lantai, dinding, atap, dan kaca jendela memakai **BoxCollider**. Pedestal memakai MeshCollider convex (bisa dinaiki karena tingginya 0.15 m < step offset). Semua prefab properti memakai BoxCollider dari *bounds*. Daun pintu memakai BoxCollider yang ikut berputar.

### 8.3 Interaksi

| # | Interaksi | Objek | Feedback yang terlihat |
|---|---|---|---|
| 1 | **Menyalakan/mematikan lampu** | Saklar di dinding barat | 3 Spot Light ON/OFF, bohlam (emission) padam/menyala, tuas saklar berputar, indikator hijau/merah, pesan di layar |
| 2 | **Membuka/menutup pintu** | Pintu gudang | Pintu berayun 100° pada engselnya (pivot di tepi), jalur ke gudang terbuka/tertutup |
| 3 | **Menampilkan informasi objek** | GameBot, tool chest, monitor, display sampel material | Panel info berisi asal aset dan pengaturan material; tertutup otomatis saat player menjauh |
| 4 | **Mengubah warna material** | Papan neon | Warna emission neon dan Point Light berganti berurutan: cyan → magenta → oranye → hijau → cyan. Bloom ikut berubah warna |
| + | **Mengganti suasana lighting** | Tombol N | Pindah scene Day ↔ Night |

**Logika ganti warna neon** (`NeonColorChanger.NextNeonColor`). Warna disimpan sebagai daftar `palette` (LDR, 0–1). Setiap kali **E** ditekan, posisi warna maju satu dan kembali ke awal setelah warna terakhir:

```csharp
index = (index + 1) % palette.Length;   // 0 → 1 → 2 → 3 → 0 → ...
return palette[index];
```

Warna LDR ini lalu dikalikan `emissionIntensity` (default 4) di `Apply()` sehingga nilai emission menjadi HDR > 1 dan memicu Bloom. Point Light diberi warna LDR yang sama. Warna dipisah dari intensitas agar slider *Emission Intensity* di Inspector (eksperimen #5) tetap bekerja untuk warna mana pun. `index` disimpan di field supaya `OnValidate` memakai warna yang sedang tampil, bukan kembali ke cyan. Bila palette dikosongkan di Inspector, fungsi mengembalikan cyan agar tidak terjadi *IndexOutOfRangeException*.

Warna palette diambil dari warna GameBot sendiri (cyan mata, oranye indikator dada) ditambah magenta dan hijau sebagai kontras, sehingga papan neon tetap serasi dengan model utama.

**Interaksi 1 – saklar lampu** (scene Night, sudut sama; kiri ON, kanan OFF dengan pesan "Lampu bengkel: OFF")

![Lampu](screenshots/14_interaksi_lampu.png)

**Interaksi 2 – pintu gudang** (scene Day; kiri tertutup, kanan terbuka sehingga isi gudang terlihat)

![Pintu](screenshots/15_interaksi_pintu.png)

| Interaksi 3 – info GameBot | Interaksi 4 – warna neon (magenta) |
|---|---|
| ![Info](screenshots/16_interaksi_info.png) | ![Neon](screenshots/16b_interaksi_neon.png) |

---

## 9. Eksperimen Parameter melalui Inspector

Aturan eksperimen: **satu parameter diubah dalam satu waktu**, kamera dan posisi player sama, dan dibandingkan minimal dua nilai.

| # | Kategori | Komponen → Parameter | Nilai A | Nilai B | Efek yang terlihat | Nilai akhir | Alasan |
|---|---|---|---|---|---|---|---|
| 1 | **Script interaksi** | `Player` → FirstPersonController → **Walk Speed** | 3 | 6 | Pada 3, aula 14 m dilalui ± 4.7 detik dan terasa lambat. Pada 6, ± 2.3 detik, terlalu cepat untuk ruangan dalam dan sulit membidik objek interaktif | **4** | Nyaman untuk menjelajah sekaligus membidik saklar/pintu |
| 2 | **Material** | `M_Exp_Logam` → **Smoothness** (Metallic 1), bola logam di display sampel | 0.2 | 0.8 | Pada 0.2, bola tampak abu-abu doff, highlight lebar dan buram, pantulan lingkungan hilang. Pada 0.8, highlight kecil dan tajam, pantulan jendela dan langit terlihat jelas di permukaan bola | **0.8** | Kontras jelas dengan kayu dan beton yang kasar |
| 3 | **Lighting** | `P_HangingLamp` → SpotLight → **Intensity** (scene Night, ketiga lampu dipilih sekaligus) | 6 | 12 | Pada 6, genangan cahaya di lantai lebih sempit dan redup, GameBot masih terbaca tetapi kurang menonjol dari latar. Pada 12, lantai di sekitar pedestal terang hangat dan lebar, GameBot jelas tanpa *overexpose* | **12** | Fokus utama terang. Mengubah nilai di **prefab** membuat ketiga lampu ikut berubah |
| 4 | **Post-processing** | `PP_Night` → Bloom → **Intensity** | 0.3 | 1.5 | Pada 0.3, pendar neon tipis dan hanya terlihat di sekitar tabung. Pada 1.5, halo cyan melebar ke dinding bata, layar monitor ikut berpendar kuat, dan tepi huruf "GAMEBOT LAB" mulai melembut | **0.8** | Pendar terasa tanpa membuat teks dan layar kabur |
| 5 | Material (emission) | Papan_Neon → NeonColorChanger → **Emission Intensity** | 2 | 6 | Pada 2, neon redup dan Bloom lemah. Pada 6, neon sangat menyala dan Bloom kuat | **4** | Seimbang dengan Bloom 0.8 |
| 6 | Lighting | Sun Light → **Intensity** (Day) | 1.0 | 3.0 | Pada 1.0, bagian dalam ruangan suram. Pada 3.0, lantai di dekat jendela *overexposed* | **2.2** | Cahaya jendela jelas, detail lantai tetap terbaca |
| 7 | Post-processing | `PP_Day` → Color Adjustments → **Post Exposure** | −0.5 | 1.0 | Pada −0.5, terlalu gelap dan detail sudut hilang. Pada 1.0, jendela dan dinding terang menjadi pucat | **0.0** | Area gelap dan terang sama-sama terbaca |


**Catatan Play Mode:**
- Perubahan komponen **scene** (Walk Speed, Light Intensity) saat Play **kembali seperti semula setelah Stop**. Nilai akhir dicatat, lalu dimasukkan lagi di Edit Mode.
- Perubahan pada **aset** (material `M_*`, Volume Profile `PP_*`, prefab) **tetap tersimpan** setelah Stop. Setelah eksperimen, nilai aset dicek kembali.
- Menu *P11 → Build Semua* **tidak menimpa** material dan profile yang sudah ada. Untuk kembali ke nilai awal: *P11 → Reset Material & Profile ke Nilai Awal*.

Walk Speed tidak terlihat pada gambar diam, sehingga screenshot #1 menampilkan nilainya di Inspector (Play Mode).

| Eksperimen | A | B |
|---|---|---|
| Walk Speed (Inspector) | ![](screenshots/17a_speed_3.png) | ![](screenshots/17b_speed_6.png) |
| Smoothness | ![](screenshots/18a_smooth_02.png) | ![](screenshots/18b_smooth_08.png) |
| Spot Intensity | ![](screenshots/19a_spot_6.png) | ![](screenshots/19b_spot_12.png) |
| Bloom Intensity | ![](screenshots/20a_bloom_03.png) | ![](screenshots/20b_bloom_15.png) |

---

## 10. Kendala dan Solusi

| Kendala | Penyebab | Solusi |
|---|---|---|
| Material model eksternal salah (terlalu mengkilap/kusam) di Unity | URP tidak membaca map ARM dan memakai *smoothness*, bukan *roughness* | Map dikemas ulang: Metallic (R) + Smoothness = 1 − Roughness (A), AO terpisah |
| Error `InvalidOperationException` saat membaca input | Project URP Unity 6 memakai Input System baru dan input lama dinonaktifkan | Script input mendukung kedua sistem (`P11Input`) |
| Normal map GameBot tidak terekspor tangent-nya | Ada 12 n-gon | Triangulasi khusus n-gon saat export |
| Pola tekstur dinding melar di dinding panjang | UV primitive Unity selalu 0–1 per sisi | Mesh dengan UV dalam meter + tiling = 1/ukuran tekstur |
| Lampu dimatikan tetapi ruangan masih terlihat terang | Cahaya pantul sudah tersimpan di lightmap (Mixed) | Dijelaskan sebagai pengamatan; versi final memakai mode lighting sesuai kebutuhan |
| Gudang gelap saat Play | Area Light hanya bekerja setelah di-bake | Generate Lighting di scene tersebut |
| Interaksi neon sempat tidak mengubah warna saat **E** ditekan | `NextNeonColor` hanya mengembalikan warna saat ini, tanpa menggeser `index` | `index` dimajukan dengan modulo panjang palette, lalu warna baru dikembalikan |
| Scene Day jauh lebih gelap setelah bake, GameBot hampir hitam | Sebelum bake, ambient skybox menyinari semua objek tanpa memperhitungkan atap. Setelah bake, cahaya tidak langsung dihitung dari lightmap yang tertutup atap, dan lampu gantung mati pada scene Day | Dicatat sebagai pengamatan (bagian 6.3). Opsi perbaikan: menaikkan *Indirect Intensity*, memperbesar jendela, atau menyalakan lampu gantung redup pada siang hari, lalu bake ulang |
| (isi kendala lain saat pengerjaan) | | |

---

## 11. Rencana Berikutnya

| Belum selesai / kendala | Target pengembangan |
|---|---|
| Day/Night masih berupa dua scene | Pergantian lighting saat runtime dengan **Lighting Scenarios** / *light probe blending* |
| Interaksi masih 4 jenis | Membuka laci tool chest (animasi), GameBot menoleh ke player, suara (saklar, pintu) |
| HUD memakai IMGUI | UI Canvas + TextMeshPro, menu pause, pengaturan sensitivitas di dalam game |
| GameBot statis | Animasi idle (antena dan mata berkedip memakai emission) |
| Optimasi | Occlusion culling, LOD untuk prop, mengecek FPS build |

---

## 12. Cara Menjalankan (singkat)

1. Buat project **Unity 6 LTS** dengan template **Universal 3D (URP)**.
2. Salin folder `P11_Bengkel/` ke folder `Assets/` project.
3. Menu **P11 → Build Semua** lalu buka `Assets/P11_Bengkel/Scenes/P11_Bengkel_Day` dan tekan **Play**.
4. (Opsional) **P11 → 4. Bake Lighting Scene Aktif** di scene Day dan Night.

Panduan lengkap: [`docs/PANDUAN_SETUP_UNITY.md`](docs/PANDUAN_SETUP_UNITY.md) · Panduan video: [`docs/PANDUAN_VIDEO_DEMO.md`](docs/PANDUAN_VIDEO_DEMO.md)

---

## 13. Struktur Folder

```text
praktikum11/
├── README.md                       # laporan ini
├── docs/
│   ├── PANDUAN_SETUP_UNITY.md      # langkah setup + troubleshooting
│   └── PANDUAN_VIDEO_DEMO.md       # storyboard, naskah, cara rekam & upload
├── tools/
│   ├── download_polyhaven.py       # unduh aset CC0 Poly Haven
│   └── p11_prepare_assets.py       # Blender: FBX + konversi tekstur + manifest
├── source_assets/polyhaven/        # aset mentah (glTF + tekstur 1K)
├── P11_Bengkel/                    # <- disalin ke Assets/ project Unity
│   ├── P11_AssetManifest.json
│   ├── Art/Models/                 # GameBot.fbx + 5 model eksternal
│   ├── Art/Textures/               # Base, MS (Metallic+Smoothness), AO, Normal, Emission
│   └── Scripts/
│       ├── Runtime/                # FirstPersonController, PlayerInteractor, LightSwitch,
│       │                           # DoorInteract, InfoPoint, NeonColorChanger,
│       │                           # CameraShotDirector, SceneControls, P11HUD, P11Input
│       └── Editor/
│           ├── P11SceneBuilder.cs      # menu "P11" penyusun scene
│           └── P11ScreenshotTool.cs    # menu "P11 → Screenshot": simpan Game view / Editor ke screenshots/
└── screenshots/
```

---

## 14. Kredit Aset

Semua aset eksternal berasal dari [Poly Haven](https://polyhaven.com) dengan lisensi **CC0** (domain publik): Metal Tool Chest (John Hutcheson), Wooden Crate 01 (James Ray Cock), Hanging Industrial Lamp (Kuutti Siitonen), Barrel 03 (Serhii Khromov), Metal Stool 01 (Ulan Cabanilla), serta tekstur Garage Floor (Jenelle van Heerden), Factory Brick (Rob Tuytel), Wood Table 001 (Dimitrios Savva, Rico Cilliers), dan Metal Plate (Rob Tuytel). GameBot Red Edition dibuat oleh Kelompok Murid Bapak.

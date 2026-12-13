# Panduan Setup Project Final (Unity 6000.6.11f1)

Project `FP_UnityProject` adalah salinan project Praktikum 11 (aset, material, prefab, setelan URP) yang ditambah folder
`Assets/FP_Bengkel`. Scene final **tidak disusun manual**. Scene dibangun oleh menu editor **Final Project**,
sehingga hasilnya selalu sama di komputer mana pun dan mudah dibangun ulang bila ada yang rusak.

> Jangan memakai menu lama **P11/** di project ini. Menu itu membangun scene Praktikum 11 dan mengubah Build Settings.

---

## 1. Membuka project pertama kali

1. Unity Hub → **Add project from disk** → pilih `final_project/FP_UnityProject`.
2. Buka dengan **Unity 6000.6.11f1**. Pembukaan pertama mengimpor semua aset (beberapa menit).
3. Tunggu sampai bilah progres di kanan bawah selesai, lalu buka **Console** (Ctrl+Shift+C).
   Tidak boleh ada error merah. Peringatan kuning dari package boleh diabaikan.
4. Pastikan dua Shader Graph ter-import: klik `Assets/FP_Bengkel/Shaders/SG_EmissionPulse` dan `SG_HologramScan`.
   Inspector harus menampilkan tombol **Open Shader Editor** tanpa pesan error. Bila error, lihat bagian *Masalah umum*.

## 2. Membangun scene (sekali saja, ± 1–2 menit)

| Urutan | Menu | Yang terjadi |
|---|---|---|
| 1 | `Final Project > Build Semua (Setup + Aset + Scene)` | Menjalankan langkah 1–3 di bawah sekaligus |
| 1a | `Final Project > 1. Setup Project` | URP + SSAO, quality level **FP_Optimized** (URP asset & renderer salinan dengan setelan hemat), nama produk, resolusi 1920×1080, Frame Timing Stats |
| 1b | `Final Project > 2. Import Aset Final Project` | Setelan import tekstur (sRGB/Linear/Normal), material PBR & Shader Graph, import FBX Blender (LOD, UV2 lightmap, remap material), prefab VFX, prefab pylon & konsol |
| 1c | `Final Project > 3. Build Scene FP_Bengkel` | Membuat `Assets/FP_Bengkel/Scenes/FP_Bengkel.unity`: ruangan P11, properti baru, lampu, probe, VFX, player, 8 kamera, sistem Day/Night, optimasi, benchmark. Build Settings diisi scene ini saja |
| 2 | `Final Project > 4. Bake Day & Night (Lighting Scenario)` | Bake Night lalu Day (± 10–30 detik dengan GPU), salin hasil ke `Assets/FP_Bengkel/Lighting/Night` dan `/Day` |
| 3 | `Final Project > 5. Bake Occlusion Culling` | Data occlusion untuk optimasi |
| 4 | `Final Project > Cek Kesiapan Project` | Daftar `[OK]` / `[CEK]` di dialog dan Console |

Setelah itu tekan **Play**. Kontrol tampil di kiri atas layar.

### Penting soal bake
- Setiap kali geometri/lampu statis diubah, ulangi **menu 4**. Jangan memakai tombol *Generate Lighting* di jendela Lighting:
  tombol itu hanya membuat satu bake, sehingga data Day/Night yang disimpan tidak sinkron lagi.
- Bila scene dibangun ulang (menu 3), ulangi menu 4 dan 5.
- Waktu bake dan ukuran lightmap dicatat di Console (`[FP] Bake selesai ...`). Catat untuk laporan.

## 3. Mengubah nilai tanpa merusak builder

- Nilai material bisa diubah langsung di Inspector (mis. `M_FP_PylonEnergy` → Pulse Speed). Menu 2 **tidak menimpa**
  material yang sudah ada. Untuk kembali ke nilai awal: `Final Project > Reset Material Final Project ke Nilai Awal`.
- Posisi objek di scene boleh diubah manual, tetapi akan hilang bila menu 3 dijalankan lagi. Ubah konstanta di
  `FPSceneBuilder.cs` bila perubahan ingin permanen.
- Parameter interaksi (durasi, warna, kecepatan) ada di komponen `GameBotActivator`, `DayNightController`, `OptimizationToggle`, `FPBenchmark`.

## 4. Build Windows

| Menu | Hasil |
|---|---|
| `Final Project > 6. Build Windows (Release)` | `final_project/Build/GameBotLab/GameBotLab.exe` + `final_project/Build/GameBotLab_Windows.zip` (untuk diunggah) |
| `Final Project > 7. Build Windows (Development + Profiler)` | `final_project/Build/GameBotLab_Dev/` untuk pengukuran dengan Profiler |

Folder `Build/` dan file `.zip` diabaikan git. Unggah ZIP ke Google Drive (akses *Siapa saja yang memiliki link*) atau
GitHub Releases, lalu tempel link-nya di README. Uji link di jendela **incognito**.

## 5. Screenshot

Tool screenshot Praktikum 11 masih aktif dan menyimpan langsung ke `final_project/screenshots/`:
- **F9**: Game view (resolusi Game view, atur ke 1920×1080).
- **F10**: seluruh jendela Editor (untuk Shader Graph, Profiler, Stats, Inspector).
- Nama file berikutnya bisa ditulis di `screenshots/_next_name.txt` (tanpa `.png`).

Daftar screenshot yang dibutuhkan ada di [`CHECKLIST_PENGUMPULAN.md`](CHECKLIST_PENGUMPULAN.md).

## 6. Masalah umum

| Gejala | Penyebab | Solusi |
|---|---|---|
| Material pylon/konsol/hologram berwarna **ungu (pink)** | Shader Graph gagal di-import | Buka file `.shadergraph` di Shader Graph lalu **Save Asset**. Bila tetap error, buat ulang mengikuti `PANDUAN_SHADER_GRAPH.md` (nama properti/Reference harus sama), lalu jalankan menu Reset Material |
| Menu 2 berhenti dengan pesan "Shader Graph ... error" | Sama seperti di atas | Sama seperti di atas |
| Console: `LOD Group tidak dibuat otomatis` | Nama objek FBX tidak berakhiran `_LOD0.._LOD2` | Ekspor ulang dari `blender/fp_blender_props.py` tanpa mengganti nama objek |
| Suasana malam tetap terang / pantulan siang masih ada | Belum menjalankan menu 4, atau setelah itu memakai *Generate Lighting* | Jalankan menu 4 lagi |
| Tombol N mengganti suasana tetapi pesan "(lightmap belum di-bake)" | Data scenario kosong | Menu 4 |
| Quality level di Editor berubah setelah Play | `OptimizationToggle` memakai quality level saat Play | Otomatis dikembalikan saat Play berhenti. Bila Editor ditutup paksa, pilih kembali *PC* di Project Settings > Quality |
| Bake sangat lama / GPU tidak terdeteksi | Progressive GPU tidak tersedia, jatuh ke CPU | Biarkan selesai, atau turunkan *Lightmap Resolution* di `Assets/FP_Bengkel/Settings/LS_FP_BakedIndirect` |
| `FP_benchmark.csv` tidak muncul | Folder tidak bisa ditulis | Lokasi alternatif tercetak di panel hasil & Console (`persistentDataPath`) |

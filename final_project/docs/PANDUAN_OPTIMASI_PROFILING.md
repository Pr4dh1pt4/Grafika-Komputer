# Panduan Pengukuran Optimasi (Stats, Profiler, Benchmark)

Tujuan: membuktikan **sebelum vs sesudah** optimasi pada **perangkat, resolusi, posisi kamera, dan kondisi scene yang sama**,
lalu melaporkan FPS, frame time, statistik render, dan dampak visualnya.

Semua sudah disiapkan di aplikasi:
- **O**: berpindah *SEBELUM optimasi* (quality level `PC`, setelan Praktikum 11) ↔ *SESUDAH optimasi* (quality level `FP_Optimized` + tindakan per scene).
- **B**: benchmark standar 10 detik.
- **F**: overlay statistik (FPS, ms, CPU/GPU ms, batches, SetPass, draw call, segitiga, shadow caster, memori tekstur).

---

## 1. Persiapan perangkat

1. Laptop dicolok ke charger, mode daya **Best performance**, aplikasi lain (browser, Discord, OBS) ditutup.
2. Catat spesifikasi untuk README: CPU, GPU (AMD Radeon RX 6800M), RAM, versi driver, Windows.
3. Gunakan resolusi **1920×1080 fullscreen** untuk semua pengukuran.

## 2. Benchmark di build (data utama tabel README)

1. `Final Project > 7. Build Windows (Development + Profiler)` (atau Release bila tidak memakai Profiler).
2. Jalankan `Build/GameBotLab_Dev/GameBotLab.exe`.
3. Tunggu ± 5 detik setelah scene muncul (shader & tekstur selesai dimuat).
4. Lakukan **3 putaran berselang-seling** agar suhu GPU seimbang:
   `O → SEBELUM, tekan B` → tunggu hasil → `O → SESUDAH, tekan B` → ulangi sampai masing-masing 3 kali.
5. Benchmark otomatis menyetel: suasana **Malam**, GameBot **aktif**, kamera **Shot 8**, HUD disembunyikan, VSync off,
   pemanasan 2 detik, pengukuran 10 detik. Setelah selesai, kondisi sebelumnya dikembalikan.
6. Hasil ada di `FP_benchmark.csv` di samping `.exe` (satu baris per putaran) dan screenshot `FP_benchmark_<mode>_<waktu>.png`.
7. Pindahkan CSV & dua screenshot terbaik ke `final_project/screenshots/` (mis. `benchmark_sebelum.png`, `benchmark_sesudah.png`).

Kolom CSV: `timestamp, mode, quality_level, scenario, gamebot_active, resolution, duration_s, frames, avg_fps, avg_ms, low1_fps,
p99_ms, min_ms, max_ms, cpu_main_ms, gpu_ms, batches, setpass, drawcalls, triangles, vertices, shadow_casters, texture_mem_mb,
device_gpu, unity`. Nilai `n/a` pada `gpu_ms` berarti driver tidak melaporkan waktu GPU. Pakai modul GPU Profiler atau `avg_ms` sebagai gantinya.

**Mengisi tabel README:** pakai **median** dari 3 putaran per mode. Perubahan (%) = (sesudah − sebelum) / sebelum × 100.
Untuk FPS, kenaikan berarti lebih baik; untuk ms, batches, dll., penurunan berarti lebih baik.

## 3. Profiler (bukti tambahan)

1. Dengan build Development berjalan, buka Unity Editor → `Window > Analysis > Profiler`.
2. Dropdown target (kiri atas, "Play Mode") → pilih **GameBotLab (Windows Player)**. Build dibuat dengan *Autoconnect Profiler*.
3. Aktifkan modul **CPU Usage**, **Rendering**, dan **GPU Usage** (bila tersedia untuk driver Anda).
4. Tekan **Record**, jalankan benchmark (B) untuk mode SEBELUM, hentikan rekaman setelah selesai. Klik satu frame di tengah grafik.
   - CPU Usage → tampilan **Timeline**: perhatikan `PlayerLoop`, `UniversalRenderPipeline.Render`, `Shadows`, `SSAO`.
   - Rendering: Batches, SetPass Calls, Triangles, Shadow Casters.
5. **F10** untuk screenshot → `screenshots/profiler_sebelum.png`. Ulangi untuk mode SESUDAH → `profiler_sesudah.png`.
6. Bila perlu disimpan, *Save* capture (`.data`). File ini besar dan **tidak** di-commit (.gitignore).

## 4. Jendela Stats (di Editor)

1. Buka scene, tekan Play, tekan **C** sampai *Shot 8 – Benchmark*, tekan **N** sampai Malam, aktifkan GameBot.
2. Game view → tombol **Stats**. Tekan **O** untuk kedua mode, screenshot masing-masing (F10) → `stats_sebelum.png`, `stats_sesudah.png`.
3. Catatan: angka FPS di Editor ikut menghitung beban Editor, jadi **tabel utama tetap dari build**. Stats dipakai untuk
   menunjukkan batches, SetPass, segitiga, dan shadow caster.

## 5. Frame Debugger (opsional, bagus untuk menjelaskan)

`Window > Analysis > Frame Debugger` → Enable. Bandingkan jumlah langkah **MainLightShadow / AdditionalLightsShadow**
dan pass **SSAO** antara kedua mode. Screenshot → `frame_debugger_shadow.png`.

## 6. Dampak visual

Ambil screenshot dari Shot 1 dan Shot 8 untuk kedua mode (HUD disembunyikan dengan **H**), lalu bandingkan:

| Yang diamati | Penjelasan untuk laporan |
|---|---|
| Bayangan objek kecil (peti, drum, kursi) | Hilang pada mode SESUDAH. Kontak dengan lantai masih terbantu SSAO & lightmap |
| Bayangan jauh / cascade | Shadow distance 20 m. Aula hanya 14 × 10 m sehingga hampir tidak terlihat bedanya |
| Ketajaman bayangan | Soft shadow Medium sedikit lebih kasar di tepi |
| SSAO | Setengah resolusi: celah sedikit lebih lembut/blur |
| Bloom | Downscale Quarter: pendar lebih lebar & halus, detail kecil bloom berkurang |
| LOD | Pylon/konsol berpindah LOD lebih cepat, terlihat bila kamera jauh (Shot 1) |

Tulis kesimpulan: tindakan mana yang paling besar pengaruhnya (lihat GPU ms & shadow casters), dan apakah penurunan visual dapat diterima.

## 7. Menguji tiap tindakan secara terpisah (opsional, nilai tambah)

Komponen `OptimizationToggle` (GameObject **Systems**) punya daftar objek & nilai yang bisa dikosongkan sementara di Inspector,
dan quality level `FP_Optimized` dapat diubah di `Project Settings > Quality`. Ukur satu tindakan per kali dengan benchmark yang sama
untuk mengetahui kontribusi masing-masing.

# Checklist Pengumpulan Final Project

Centang satu per satu. Menu `Final Project > Cek Kesiapan Project` membantu memeriksa bagian Unity.

## A. Project Unity
- [ ] `Final Project > Build Semua` berhasil tanpa error di Console
- [ ] `4. Bake Day & Night` dan `5. Bake Occlusion Culling` sudah dijalankan setelah perubahan terakhir
- [ ] Play: N (Siang/Malam), tombol konsol, saklar, neon, pintu, info, V (orang ketiga/pertama), C, P, O, B, F, H semuanya bekerja
- [ ] `Cek Kesiapan Project` → semua `[OK]` (kecuali placeholder README sebelum diisi)

## B. Build
- [ ] `6. Build Windows (Release)` → `GameBotLab_Windows.zip`
- [ ] ZIP diekstrak di folder lain lalu `.exe` dijalankan (uji di luar Unity)
- [ ] ZIP diunggah (Google Drive "siapa saja yang memiliki link" / GitHub Release), link dites di **incognito**
- [ ] Link build ditulis di README

## C. Pengukuran
- [ ] Benchmark 3× SEBELUM dan 3× SESUDAH di build (lihat `PANDUAN_OPTIMASI_PROFILING.md`)
- [ ] Tabel README terisi (median), termasuk CPU/RAM perangkat uji
- [ ] Paragraf dampak visual ditulis

## D. Screenshot (`final_project/screenshots/`)
- [ ] `day_overview.png`, `night_overview.png` (Shot 1, HUD disembunyikan)
- [ ] `gamebot_aktif.png` (burst / hologram), `konsol_hologram.png` (Shot 5), `pylon.png` (Shot 6)
- [ ] `shadergraph_emission_pulse.png`, `shadergraph_hologram.png`
- [ ] `benchmark_sebelum.png`, `benchmark_sesudah.png`
- [ ] `profiler_sebelum.png`, `profiler_sesudah.png`, `stats_sebelum.png`, `stats_sesudah.png`
- [ ] (opsional) `frame_debugger_shadow.png`, `lighting_window_bake.png`

## E. Video
- [ ] Durasi 3–5 menit, mengikuti `PANDUAN_VIDEO_DEMO.md`
- [ ] Diunggah, dapat diputar di **incognito tanpa login**
- [ ] Link di README dan di Classroom

## F. GitHub
- [ ] Yang di-commit: `final_project/FP_UnityProject/Assets`, `Packages`, `ProjectSettings` (+ semua `.meta`), `README.md`, `docs/`, `blender/`, `tools/`, `screenshots/`
- [ ] Yang **tidak** di-commit: `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Build/`, `*.zip`, video, capture Profiler (`.data`)
      → cek dengan `git status` sebelum commit
- [ ] Placeholder **(isi)** di README sudah diganti semua
- [ ] Kontribusi anggota di README sudah disesuaikan

## G. Live demo
- [ ] Bisa menjelaskan: hierarki cahaya & Mixed/Baked/Realtime, mengapa Lighting Scenario diperlukan,
      cara kerja dua Shader Graph (Pulse, Band, Fresnel, Scanline, Reveal), dua jenis partikel (ambient vs burst),
      6 tindakan optimasi & angka hasilnya, alur import Blender → Unity (skala, LOD, UV, material)
- [ ] Siapkan project yang sudah terbuka + build cadangan di laptop demo

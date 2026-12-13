# Panduan Video Demo (3–5 menit)

**Target durasi: ± 4 menit 30 detik.** Rekam dari **build Release** (lebih mulus daripada Editor), 1920×1080, 60 FPS.
Alat: OBS Studio atau Xbox Game Bar (Win + Alt + R). Narasi bisa direkam langsung atau diisi saat editing (CapCut / DaVinci).

Tips sebelum merekam:
- Tekan **H** untuk menyembunyikan HUD saat butuh gambar bersih, tampilkan lagi saat menjelaskan kontrol.
- Gerakkan mouse pelan, berhenti 1–2 detik di setiap objek penting.
- Siapkan rekaman layar Unity Editor terpisah untuk bagian Shader Graph, Profiler, dan Blender.

## Storyboard

| Waktu | Isi | Yang ditampilkan | Poin narasi |
|---|---|---|---|
| 0:00–0:15 | Pembuka | Judul "GameBot Lab", nama & NRP (teks saat editing) di atas **Shot 7 (orbit)** | Nama kelompok, mata kuliah |
| 0:15–0:45 | Konsep & player | Shot 1 overview siang → berjalan dari spawn ke pedestal dengan **avatar orang ketiga**, tekan **V** sebentar (orang pertama) lalu kembali | Bengkel robot, GameBot sebagai fokus, kamera orang ketiga/pertama, collider |
| 0:45–1:15 | Kontrol & interaksi dasar | Panel kontrol kiri atas, reticle berubah cyan, saklar lampu, neon ganti warna, pintu gudang, info pylon | Minimal 3 jenis interaksi, petunjuk & indikator interaksi |
| 1:15–1:55 | **Aktivasi GameBot** | Shot 5 / orang ketiga: tekan tombol konsol → pylon berdenyut, burst partikel + gelombang kejut, mata GameBot menyala, hologram muncul dari bawah ke atas | Efek yang terhubung dengan interaksi (shader + VFX + lampu) |
| 1:55–2:20 | **Taman & pintu keluar** | Buka **pintu taman** (E), berjalan di jalan setapak ke plaza, papan "TAMAN GAMEBOT" (E = info), **Shot 8** taman & fasad | Latar luar, aset Poly Haven + pohon buatan sendiri, pagar sebagai batas |
| 2:20–2:45 | Shader Graph | Rekaman Editor: `SG_EmissionPulse` & `SG_HologramScan`, sticky note per bagian, ubah slider *Reveal* / *Pulse Speed* di material | 2 shader, parameter exposed, hubungan ke script |
| 2:45–3:25 | **Siang ↔ Malam** | Di taman tekan **N** (lampu taman menyala), kembali ke aula: Shot 1 & Shot 6 di kedua suasana, toggle **P** post-processing | Hierarki main/key/fill/accent, skylight & atap kaca (Baked, siang), lampu taman (Realtime, malam), Lighting Scenario, Global Volume |
| 3:25–4:10 | **Optimasi** | Overlay **F**, tekan **O** bolak-balik, jalankan **B** untuk kedua mode, potongan Profiler (sebelum/sesudah), tabel hasil README | Target 60 FPS @1080p, 6 tindakan, angka sebelum–sesudah, dampak visual |
| 4:10–4:30 | Aset & Blender | Render `blender/renders/preview_hero.png` & `preview_lods.png`, tekstur PBR | Model buatan sendiri + LOD, tekstur sendiri, aset CC0 Poly Haven |
| 4:30–4:45 | Penutup | Shot 7 orbit malam, hologram aktif | Link repo & build ada di README |

## Setelah merekam

1. Unggah ke **YouTube (Unlisted)** atau Google Drive dengan akses *Siapa saja yang memiliki link → Viewer*.
2. Buka link di **jendela incognito** (tanpa login). Video harus bisa diputar.
3. Tempel link di README (tabel identitas) dan di pengumpulan Classroom.
4. File video **tidak** di-commit ke GitHub (.gitignore mengabaikan `*.mp4`, `*.mkv`, `*.mov`).

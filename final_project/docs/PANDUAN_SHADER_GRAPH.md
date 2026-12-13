# Panduan Shader Graph Final Project

Dua Shader Graph ada di `FP_UnityProject/Assets/FP_Bengkel/Shaders/`. Keduanya dibuat oleh kelompok dan tersusun rapi
dengan **Sticky Note** per bagian, sehingga mudah dijelaskan saat demo. File dibuat dengan generator
`tools/shadergraph/gen_graphs.py` (struktur node mengikuti format Shader Graph 17.6), tetapi sepenuhnya bisa dibuka,
diubah, dan disimpan di editor Shader Graph seperti graph biasa.

Dokumen ini dipakai untuk:
1. Menjelaskan cara kerja shader (laporan, video, live demo).
2. Menyusun ulang graph secara manual bila file gagal di-import di komputer lain.

> **Aturan penting:** kolom *Reference* harus sama persis. Script (`GameBotActivator`, `NeonColorChanger`, `FPAssets`)
> mengubah parameter lewat nama Reference ini.

---

## 1. `SG_EmissionPulse`

**Graph Settings:** Target *Universal*, Material **Lit**, Workflow Metallic, Surface **Opaque**, Render Face Front, Cast Shadows ✔.
Path shader: `Final Project/SG_EmissionPulse`.

### Properti (Blackboard)

| Nama | Reference | Tipe | Default | Fungsi |
|---|---|---|---|---|
| Base Map | `_BaseMap` | Texture2D | white | Tekstur warna dasar |
| Base Color | `_BaseColor` | Color | (0.12, 0.12, 0.13) | Pengali warna dasar |
| Metallic | `_Metallic` | Float slider 0–1 | 0.6 | |
| Smoothness | `_Smoothness` | Float slider 0–1 | 0.6 | |
| Emission Color | `_EmissionColor` | Color **HDR** | (0.2, 1.7, 2.0) | Warna cahaya energi |
| Emission Mask | `_EmissionMap` | Texture2D | white | Bagian mana yang menyala (atlas layar) |
| Pulse Speed | `_PulseSpeed` | Float | 0.8 | Denyut per detik |
| Pulse Min / Max | `_PulseMin` / `_PulseMax` | Slider 0–2 / 0–4 | 0.35 / 1.0 | Rentang kecerahan denyut |
| Pulse Phase | `_PulsePhase` | Float | 0 | Geser fase (dua pylon tidak serempak) |
| Band Strength | `_BandStrength` | Slider 0–4 | 0 | Kekuatan pita energi |
| Band Frequency | `_BandFrequency` | Float | 3 | Jumlah pita per meter |
| Band Speed | `_BandSpeed` | Float | 1.2 | Kecepatan pita naik |
| Band Sharpness | `_BandSharpness` | Slider 1–16 | 6 | Ketajaman pita |
| Emission Boost | `_EmissionBoost` | Slider 0–8 | 1 | Pengali akhir, dinaikkan script saat aktif |

### Rangkaian node

**A. Permukaan**
`UV` + `Base Map` → **Sample Texture 2D** → **Multiply** (× `Base Color`) → *Base Color* (Fragment).
`Metallic` → *Metallic*, `Smoothness` → *Smoothness*.

**B. Denyut (sticky "1. Denyut")**
**Time** (Time) → **Multiply** (× `Pulse Speed`) → **Multiply** (× 6.2832) → **Add** (+ `Pulse Phase`) → **Sine**
→ **Remap** (In −1..1, Out 0..1) → **Lerp** (A = `Pulse Min`, B = `Pulse Max`, T = hasil Remap).

**C. Pita energi (sticky "2. Pita energi")**
**Position** (Space **Object**) → **Split** → G (sumbu Y) → **Multiply** (× `Band Frequency`)
→ **Subtract** (− [**Time** × `Band Speed`]) → **Multiply** (× 6.2832) → **Sine** → **Remap** (−1..1 → 0..1)
→ **Power** (B = `Band Sharpness`) → **Multiply** (× `Band Strength`).

**D. Emission akhir (sticky "3. Emission akhir")**
**Add** (Lerp dari B + hasil C) → **Multiply** (× `Emission Boost`) = *k*.
`Emission Mask` + `UV` → **Sample Texture 2D** → **Multiply** dengan `Emission Color` → **Multiply** (× *k*) → *Emission* (Fragment).

### Material yang memakai

| Material | Inti pengaturan |
|---|---|
| `M_FP_PylonEnergy` | cyan × 2.2, Pulse Speed 0.8, Min 0.45, Band 0.6 |
| `M_FP_ConsoleScreen` | Emission Mask = `T_FP_ScreenAtlas`, Speed 0.35, Band 0.15 (freq 6) |
| `M_FP_Button`, `M_FP_PedestalRing`, `M_FP_Neon` | denyut halus, warna masing-masing |

---

## 2. `SG_HologramScan`

**Graph Settings:** Target *Universal*, Material **Unlit**, Surface **Transparent**, Blending Mode **Additive**,
Render Face **Both**, Depth Write off, Cast Shadows ✘. Path shader: `Final Project/SG_HologramScan`.

### Properti

| Nama | Reference | Tipe | Default |
|---|---|---|---|
| Holo Color | `_HoloColor` | Color HDR | (0.25, 1.35, 1.8) |
| Edge Color | `_EdgeColor` | Color HDR | (2.4, 4.0, 4.0) |
| Fresnel Power | `_FresnelPower` | Slider 0.1–8 | 2 |
| Base Opacity | `_BaseOpacity` | Slider 0–1 | 0.18 |
| Scanline Density | `_ScanlineDensity` | Float | 28 |
| Scanline Speed | `_ScanlineSpeed` | Float | 0.6 |
| Scanline Strength | `_ScanlineStrength` | Slider 0–1 | 0.55 |
| Flicker Speed | `_FlickerSpeed` | Float | 14 |
| Flicker Strength | `_FlickerStrength` | Slider 0–1 | 0.2 |
| Reveal | `_Reveal` | Slider 0–1 | 1 |
| Reveal Min Y / Max Y | `_RevealMinY` / `_RevealMaxY` | Float | 0 / 2.5 (diisi otomatis dari tinggi mesh GameBot) |
| Edge Width | `_EdgeWidth` | Slider 0–0.3 | 0.06 |
| Noise Scale | `_NoiseScale` | Float | 40 |
| Alpha | `_Alpha` | Slider 0–1 | 1 |

### Rangkaian node

**A. Badan (sticky "1. Fresnel rim")**
**Fresnel Effect** (Power = `Fresnel Power`) → **Add** (+ `Base Opacity`) = *body*.

**B. Scanline & flicker (sticky "2. Scanline + flicker")**
- Scanline: **Position** (World) → **Split** G → **Multiply** (× `Scanline Density`) → **Add** (+ [**Time** × `Scanline Speed`])
  → **Multiply** (× 6.2832) → **Sine** → **Remap** (−1..1 → 0..1) → **Lerp** (A = **One Minus**(`Scanline Strength`), B = 1, T = Remap) = *scan*.
- Flicker: **Time** × `Flicker Speed` → **Combine** (R) → **Simple Noise** (Scale 1) → **Lerp** (A = **One Minus**(`Flicker Strength`), B = 1) = *flick*.

**C. Reveal (sticky "3. Reveal")**
**Position** (Object) → **Split** G → **Inverse Lerp** (A = `Reveal Min Y`, B = `Reveal Max Y`) → **Multiply** (× 0.88)
→ **Add** (+ **Simple Noise**(UV, `Noise Scale`) × 0.12) = *d*.
- *vis* = **Step**(Edge = *d*, In = `Reveal`) → 1 untuk bagian yang sudah muncul.
- *inner* = **Step**(*d*, `Reveal` − `Edge Width`).
- *edge* = (*vis* − *inner*) × **One Minus**(**Step**(0.999, `Reveal`)) → tepi bercahaya hanya saat transisi.

**D. Output**
*Base Color* = `Holo Color` × *body* × *scan* × *flick* × *vis* + `Edge Color` × *edge*.
*Alpha* = *vis* × `Alpha`.

### Hubungan dengan interaksi
Saat tombol konsol ditekan, `GameBotActivator` menaikkan `_Reveal` 0 → 1 (SmoothStep, ± 1.4 detik), sehingga hologram
"dipindai" dari kaki ke kepala dengan tepi menyala. Saat standby, `_Reveal` turun 1 → 0 lalu objek dinonaktifkan.

---

## 3. Screenshot untuk laporan

1. Double-click `SG_EmissionPulse`, maksimalkan jendela Shader Graph (Shift+Space), klik kanan → **Frame All** (A).
2. Pastikan Blackboard dan Graph Inspector terlihat, lalu tekan **F10** (screenshot seluruh Editor) → `screenshots/shadergraph_emission_pulse.png`.
3. Ulangi untuk `SG_HologramScan` → `screenshots/shadergraph_hologram.png`.
4. Tambahan yang bagus: Inspector material `M_FP_PylonEnergy` yang menampilkan parameter exposed.

## 4. Membuat ulang file dengan generator (opsional)

```bash
cd final_project/tools/shadergraph
python gen_graphs.py ../../FP_UnityProject/Assets/FP_Bengkel/Shaders
python validate_sg.py ../../FP_UnityProject/Assets/FP_Bengkel/Shaders/*.shadergraph
```
Generator memakai template node dari Shader Graph 17.6 (`sg_templates.json`). Setelah membuat ulang, buka graph di Unity dan **Save Asset**.

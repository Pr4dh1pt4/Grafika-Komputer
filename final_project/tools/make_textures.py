#!/usr/bin/env python3
"""Tekstur buatan kelompok (prosedural, Python + NumPy + Pillow) untuk Final Project.

Semua tekstur permukaan bersifat *tileable* (bisa diulang tanpa sambungan) dan
dibuat dalam format yang langsung dibaca URP Lit / Shader Graph:
  *_BaseColor.png  : warna (sRGB)
  *_MS.png         : R = Metallic, A = Smoothness  (Non-Color)
  *_Normal.png     : normal map OpenGL (Y+), diimport sebagai Normal Map
Tekstur VFX (partikel) berupa grayscale + alpha.

usage: python make_textures.py <out_dir_textures> <out_dir_vfx>
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

RNG = np.random.default_rng(20261208)
FONT_DIRS = ["/usr/share/fonts/truetype/dejavu", "C:/Windows/Fonts"]


def font(size, bold=True):
    names = ["DejaVuSansMono-Bold.ttf", "DejaVuSans-Bold.ttf"] if bold else ["DejaVuSansMono.ttf", "DejaVuSans.ttf"]
    for d in FONT_DIRS:
        for n in names:
            p = os.path.join(d, n)
            if os.path.exists(p):
                return ImageFont.truetype(p, size)
    return ImageFont.load_default()


# ---------------------------------------------------------------- noise (periodic)
def periodic_noise(n, sigma_px, seed_shift=0):
    """White noise blurred in frequency domain -> tileable, normalised 0..1."""
    white = RNG.standard_normal((n, n))
    fy = np.fft.fftfreq(n)[:, None]
    fx = np.fft.fftfreq(n)[None, :]
    g = np.exp(-2.0 * (math.pi ** 2) * (sigma_px ** 2) * (fx ** 2 + fy ** 2))
    out = np.real(np.fft.ifft2(np.fft.fft2(white) * g))
    out -= out.min()
    out /= max(1e-6, out.max())
    return out


def fbm(n, octaves=((48, 0.5), (16, 0.3), (5, 0.2))):
    acc = np.zeros((n, n))
    for sigma, w in octaves:
        acc += periodic_noise(n, sigma) * w
    acc -= acc.min()
    return acc / max(1e-6, acc.max())


def scratches(n, count, length=(40, 160), width=1):
    """Thin random scratch lines (wrap-around) -> mask 0..1."""
    img = Image.new("L", (n * 3, n * 3), 0)
    d = ImageDraw.Draw(img)
    for _ in range(count):
        x, y = RNG.uniform(n, 2 * n), RNG.uniform(n, 2 * n)
        a = RNG.uniform(0, math.pi)
        L = RNG.uniform(*length)
        d.line([(x, y), (x + math.cos(a) * L, y + math.sin(a) * L)], fill=int(RNG.uniform(120, 255)), width=width)
    big = np.asarray(img, dtype=np.float32) / 255.0
    # fold 3x3 tiles back onto one tile -> seamless
    t = np.zeros((n, n), np.float32)
    for i in range(3):
        for j in range(3):
            t = np.maximum(t, big[i * n:(i + 1) * n, j * n:(j + 1) * n])
    return t


def height_to_normal(h, strength):
    """Tileable Sobel -> OpenGL tangent-space normal (Y+)."""
    dx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * 0.5
    dy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * 0.5
    nx, ny, nz = -dx * strength, dy * strength, np.ones_like(h)   # image rows go down -> flip for GL (Y up)
    l = np.sqrt(nx * nx + ny * ny + nz * nz)
    n = np.stack([nx / l, ny / l, nz / l], axis=-1)
    return ((n * 0.5 + 0.5) * 255).clip(0, 255).astype(np.uint8)


def save_rgb(a, path):
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8), "RGB").save(path)


def save_ms(metal, smooth, path):
    h, w = metal.shape
    rgba = np.zeros((h, w, 4), np.uint8)
    rgba[..., 0] = (np.clip(metal, 0, 1) * 255).astype(np.uint8)
    rgba[..., 3] = (np.clip(smooth, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(rgba, "RGBA").save(path)


def srgb(hexstr):
    hexstr = hexstr.lstrip("#")
    return np.array([int(hexstr[i:i + 2], 16) / 255.0 for i in (0, 2, 4)])


# ---------------------------------------------------------------- 1. cat garis peringatan (hazard)
def hazard_paint(out, n=1024):
    """1 tile = 1 meter. Garis diagonal kuning/hitam lebar 10 cm, cat terkelupas & goresan."""
    yy, xx = np.mgrid[0:n, 0:n] / n                    # meter
    stripe = (np.floor((xx + yy) / 0.1) % 2).astype(np.float32)   # tileable: 1 m / 0.1 m = 10 periode
    # tepi garis sedikit lembut (anti-alias)
    edge = np.abs(((xx + yy) / 0.1) % 1.0 - 0.5)
    yellow, black = srgb("#E3A814"), srgb("#1B1B1C")
    base = yellow[None, None, :] * (1 - stripe[..., None]) + black[None, None, :] * stripe[..., None]
    grime = fbm(n)
    base *= (0.82 + 0.18 * grime)[..., None]
    # cat terkelupas -> logam terlihat
    chip_noise = fbm(n, ((10, 0.6), (3, 0.4)))
    chips = (chip_noise > 0.78).astype(np.float32)
    chips = np.asarray(Image.fromarray((chips * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3)), np.float32) / 255
    metal_col = srgb("#7A7D80")
    base = base * (1 - chips[..., None]) + metal_col[None, None, :] * chips[..., None] * (0.8 + 0.2 * grime[..., None])
    sc = scratches(n, 220)
    base = base * (1 - sc[..., None] * 0.35) + srgb("#B8B8B0")[None, None, :] * sc[..., None] * 0.35
    save_rgb(base, os.path.join(out, "T_FP_HazardPaint_BaseColor.png"))
    metal = np.maximum(chips, sc * 0.6)
    smooth = 0.52 - 0.08 * stripe - 0.15 * grime + 0.1 * chips - 0.2 * sc
    save_ms(metal, smooth, os.path.join(out, "T_FP_HazardPaint_MS.png"))
    height = 0.6 * (1 - chips) - 0.5 * sc + 0.08 * grime
    Image.fromarray(height_to_normal(height, 6.0), "RGB").save(os.path.join(out, "T_FP_HazardPaint_Normal.png"))


# ---------------------------------------------------------------- 2. pelat logam panel
def panel_metal(out, n=1024):
    """1 tile = 1 meter. Pelat 50 x 50 cm dengan celah sambungan, paku keling, dan goresan halus."""
    yy, xx = np.mgrid[0:n, 0:n] / n
    gx = np.minimum((xx % 0.5), 0.5 - (xx % 0.5))       # jarak ke celah (m)
    gy = np.minimum((yy % 0.5), 0.5 - (yy % 0.5))
    seam = np.clip(1 - np.minimum(gx, gy) / 0.004, 0, 1)
    # paku keling 3 cm dari setiap sudut pelat
    rivet = np.zeros((n, n), np.float32)
    for cx in (0.03, 0.47):
        for cy in (0.03, 0.47):
            dxr = (xx % 0.5) - cx
            dyr = (yy % 0.5) - cy
            r = np.sqrt(dxr * dxr + dyr * dyr)
            rivet = np.maximum(rivet, np.clip(1 - r / 0.008, 0, 1))
    grime = fbm(n)
    brushed = periodic_noise(n, 1.5)
    brushed = np.asarray(Image.fromarray((brushed * 255).astype(np.uint8)).filter(ImageFilter.BoxBlur(0)), np.float32) / 255
    base_col = srgb("#3A4047")
    base = base_col[None, None, :] * (0.85 + 0.15 * grime[..., None]) * (0.95 + 0.05 * brushed[..., None])
    base = base * (1 - 0.6 * seam[..., None]) + srgb("#8C9196")[None, None, :] * rivet[..., None] * 0.6
    sc = scratches(n, 160, (20, 90))
    base = base + sc[..., None] * 0.12
    save_rgb(base, os.path.join(out, "T_FP_PanelMetal_BaseColor.png"))
    metal = 0.75 + 0.25 * rivet - 0.2 * seam
    smooth = 0.55 - 0.2 * grime + 0.15 * rivet - 0.3 * seam + 0.1 * sc
    save_ms(metal, smooth, os.path.join(out, "T_FP_PanelMetal_MS.png"))
    height = -1.0 * seam + 0.8 * rivet - 0.15 * sc + 0.03 * grime
    Image.fromarray(height_to_normal(height, 8.0), "RGB").save(os.path.join(out, "T_FP_PanelMetal_Normal.png"))


# ---------------------------------------------------------------- 3. atlas layar konsol (emission mask)
def screen_atlas(out, n=1024):
    """
    Atlas 1024 x 1024 (UV dipetakan di Blender):
      atas  (0..1024 x 0..512)  : UI layar konsol aktivasi
      bawah kiri (0..512 x 512..768)   : pelat label "GAMEBOT CORE"
      bawah kanan (512..1024 x 512..768): pelat label "HOLO PROJECTOR"
      paling bawah (512 px)    : ikon tombol & garis indikator
    Putih = menyala (dikalikan Emission Color pada Shader Graph).
    """
    img = Image.new("RGB", (n, n), (0, 0, 0))
    d = ImageDraw.Draw(img)
    # --- layar
    d.rectangle([8, 8, n - 8, 504], outline=(90, 200, 255), width=6)
    d.text((40, 30), "GAMEBOT CORE v2.6", font=font(52), fill=(200, 245, 255))
    d.text((40, 100), "STATUS  : STANDBY", font=font(36, False), fill=(120, 220, 255))
    d.text((40, 150), "BATTERY : 87 %", font=font(36, False), fill=(120, 220, 255))
    d.text((40, 200), "HOLO    : READY", font=font(36, False), fill=(120, 220, 255))
    # grafik batang
    for i in range(14):
        h = int(40 + 140 * (0.5 + 0.5 * math.sin(i * 0.9)))
        d.rectangle([40 + i * 36, 460 - h, 40 + i * 36 + 24, 460], fill=(70, 190, 255))
    # gelombang
    pts = [(560 + x, 300 + 70 * math.sin(x / 35.0) * math.exp(-x / 500.0)) for x in range(0, 420, 4)]
    d.line(pts, fill=(160, 240, 255), width=5)
    d.rectangle([550, 210, 990, 390], outline=(60, 150, 220), width=3)
    d.text((560, 410), "[E] AKTIFKAN", font=font(44), fill=(255, 255, 255))
    # --- label
    for (x0, label) in ((0, "GAMEBOT CORE"), (512, "HOLO PROJECTOR")):
        d.rectangle([x0 + 10, 522, x0 + 502, 758], outline=(255, 255, 255), width=8)
        tw = d.textlength(label, font=font(50))
        d.text((x0 + 256 - tw / 2, 600), label, font=font(50), fill=(255, 255, 255))
    # --- ikon tombol (lingkaran daya) + garis indikator
    cx, cy, r = 256, 890, 100
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(255, 255, 255), width=18)
    d.rectangle([cx - 12, cy - 130, cx + 12, cy - 10], fill=(0, 0, 0))
    d.rectangle([cx - 8, cy - 120, cx + 8, cy - 20], fill=(255, 255, 255))
    for i in range(6):
        d.rectangle([560 + i * 74, 830, 610 + i * 74, 950], fill=(255, 255, 255) if i % 2 == 0 else (110, 110, 110))
    img = img.filter(ImageFilter.GaussianBlur(0.6))
    img.save(os.path.join(out, "T_FP_ScreenAtlas.png"))


# ---------------------------------------------------------------- 4. tekstur partikel (VFX)
def vfx(out, n=256):
    yy, xx = (np.mgrid[0:n, 0:n] + 0.5) / n * 2 - 1
    r = np.sqrt(xx * xx + yy * yy)

    def save_la(alpha, name, color=1.0):
        a = (np.clip(alpha, 0, 1) * 255).astype(np.uint8)
        rgba = np.zeros((n, n, 4), np.uint8)
        rgba[..., :3] = (np.clip(color, 0, 1) * 255) if np.isscalar(color) else color
        rgba[..., 3] = a
        Image.fromarray(rgba, "RGBA").save(os.path.join(out, name))

    save_la(np.clip(1 - r, 0, 1) ** 2.2, "T_VFX_SoftDot.png")                         # debu / bintik cahaya
    streak = np.clip(1 - np.abs(xx) / 0.18, 0, 1) ** 1.5 * np.clip(1 - np.abs(yy), 0, 1) ** 0.7
    save_la(streak, "T_VFX_Spark.png")                                                 # percikan memanjang (stretched billboard)
    ring = np.exp(-((r - 0.78) / 0.07) ** 2) + 0.25 * np.exp(-((r - 0.62) / 0.12) ** 2)
    save_la(ring * (r < 1), "T_VFX_Ring.png")                                          # gelombang kejut
    puff = np.clip(1 - r, 0, 1) ** 1.6 * (0.55 + 0.45 * periodic_noise(n, 9))
    save_la(puff, "T_VFX_Smoke.png")                                                   # asap tipis
    # berkas cahaya jendela: memudar ke bawah & ke samping, garis debu halus
    v = (np.mgrid[0:n, 0:n][0] + 0.5) / n
    shaft = np.clip(1 - np.abs(xx) ** 2.0, 0, 1) * (1 - v) ** 0.6 * (0.8 + 0.2 * periodic_noise(n, 3))
    save_la(shaft, "T_VFX_LightShaft.png")


if __name__ == "__main__":
    tex_out = sys.argv[1] if len(sys.argv) > 1 else "textures"
    vfx_out = sys.argv[2] if len(sys.argv) > 2 else "vfx"
    os.makedirs(tex_out, exist_ok=True)
    os.makedirs(vfx_out, exist_ok=True)
    hazard_paint(tex_out)
    panel_metal(tex_out)
    screen_atlas(tex_out)
    vfx(vfx_out)
    print("ok")

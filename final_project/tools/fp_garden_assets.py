"""
fp_garden_assets.py - Final Project: aset taman luar (Poly Haven, CC0).

Dua tahap, keduanya memakai ulang pipeline Praktikum 11 (praktikum11/tools):

  1) Unduh (Python biasa):
       python tools/fp_garden_assets.py
  2) Konversi ke Unity (Blender, tanpa membuka UI):
       blender -b --factory-startup --python tools/fp_garden_assets.py -- --prepare

Tahap 2 mengekspor FBX (skala meter, pivot di bawah, -Z forward / Y up), mengemas map ARM ke
format URP (Metallic+Smoothness, AO), lalu MENAMBAHKAN entri model & permukaan ke
FP_UnityProject/Assets/P11_Bengkel/P11_AssetManifest.json. Menu Unity "Final Project > Build Semua"
kemudian membuat material, prefab, dan menempatkannya di taman.
"""

import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
FP = os.path.dirname(HERE)
REPO = os.path.dirname(FP)
P11_TOOLS = os.path.join(REPO, "praktikum11", "tools")
SRC = os.path.join(FP, "source_assets", "polyhaven")
OUT = os.path.join(FP, "FP_UnityProject", "Assets", "P11_Bengkel")    # folder aset P11 di project FP
sys.path.insert(0, P11_TOOLS)

# (nama di Unity, id Poly Haven, pembuat)
MODELS = [
    ("TamanBangku", "painted_wooden_bench", "Poly Haven"),
    ("TamanKotakTanaman1", "planter_box_01", "Poly Haven"),
    ("TamanKotakTanaman2", "planter_box_02", "Poly Haven"),
    ("TamanKotakTanaman3", "planter_box_03", "Poly Haven"),
    ("TamanPotTanaman", "potted_plant_04", "Poly Haven"),
    ("TamanBatu", "boulder_01", "Poly Haven"),
    ("TamanKurcaci", "garden_gnome", "Poly Haven"),
]
# (nama permukaan, id Poly Haven, ukuran tekstur nyata (m), keterangan)
SURFACES = [
    ("grass_ground", "grass_ground", 2.51, "Rumput taman"),
    ("stone_pathway", "stone_pathway", 2.0, "Jalan setapak batu"),
]


def download():
    import download_polyhaven as dl
    dl.OUT = SRC
    dl.ROOT = FP
    dl.TEXTURES = [s[1] for s in SURFACES]
    dl.MODELS = [m[1] for m in MODELS]
    dl.main()


def prepare():
    import p11_prepare_assets as prep
    prep.OUT = OUT
    prep.SRC = SRC
    manifest_path = os.path.join(OUT, "P11_AssetManifest.json")
    with open(manifest_path, "r", encoding="utf-8") as f:
        manifest = json.load(f)

    def upsert(items, entry):
        items[:] = [e for e in items if e["name"] != entry["name"]] + [entry]

    for name, pid, author in MODELS:
        path = os.path.join(SRC, "models", pid, pid + "_1k.gltf")
        entry = prep.prepare_gltf_model(name, path, "https://polyhaven.com/a/" + pid, author)
        upsert(manifest["models"], entry)
    for name, pid, size_m, desc in SURFACES:
        upsert(manifest["surfaces"], prep.prepare_surface(name, pid, size_m, desc))

    with open(manifest_path, "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=2)
    prep.log("Manifest diperbarui: %d model, %d permukaan -> %s" %
             (len(manifest["models"]), len(manifest["surfaces"]), manifest_path))


if __name__ == "__main__":
    if "--prepare" in sys.argv:
        try:
            prepare()
        except Exception:
            import traceback
            traceback.print_exc()
            sys.exit(1)
    else:
        download()

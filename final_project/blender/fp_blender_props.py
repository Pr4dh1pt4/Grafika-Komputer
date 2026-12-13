"""
fp_blender_props.py - Final Project Grafika Komputer (Kelompok Murid Bapak)

Memodelkan 2 properti baru buatan kelompok untuk scene "Bengkel GameBot":
  1. ChargingPylon  : pylon pengisi daya (koil energi) yang mengapit pedestal GameBot
  2. ControlConsole : konsol aktivasi GameBot + proyektor hologram

Setiap model dibuat dalam 3 tingkat detail (LOD0 / LOD1 / LOD2) dengan nama objek
<Nama>_LOD0.._LOD2 sehingga Unity otomatis membuat komponen LOD Group saat import.
UV dibuat manual dalam satuan METER (1 unit UV = 1 m) agar tekstur tileable buatan
kelompok (tools/make_textures.py) berukuran konsisten di semua permukaan. Layar dan
pelat label memakai UV khusus ke area tertentu pada atlas T_FP_ScreenAtlas.png.

Jalankan (Blender 4.x / 5.x, tanpa membuka UI):
    blender -b --python fp_blender_props.py -- <folder_output_fbx> <file_blend> [folder_render]
Hasil:
    ChargingPylon.fbx, ControlConsole.fbx, FP_Props.blend, (opsional) render preview PNG

Material slot (dipetakan ke material URP / Shader Graph oleh builder Unity):
    FP_PanelMetal  - pelat logam (tekstur PanelMetal)
    FP_HazardPaint - cat garis peringatan kuning-hitam (tekstur HazardPaint)
    FP_MetalDark   - logam gelap polos
    FP_Energy      - koil/orb energi (Shader Graph SG_EmissionPulse)
    FP_Screen      - layar & pelat label (SG_EmissionPulse + atlas emission)
    FP_Button      - tombol (SG_EmissionPulse merah)
    FP_Rubber      - kabel karet
"""
import math
import os
import sys


import bpy
from mathutils import Matrix, Vector

MATERIALS = {
    "FP_PanelMetal": (0.23, 0.25, 0.28, 1.0),
    "FP_HazardPaint": (0.89, 0.66, 0.08, 1.0),
    "FP_MetalDark": (0.08, 0.08, 0.09, 1.0),
    "FP_Energy": (0.1, 0.85, 1.0, 1.0),
    "FP_Screen": (0.2, 0.75, 1.0, 1.0),
    "FP_Button": (1.0, 0.15, 0.1, 1.0),
    "FP_Rubber": (0.02, 0.02, 0.02, 1.0),
}
TEX_M = 1.0   # 1 tile tekstur = 1 meter


# =============================================================================
# MeshBuilder: kumpulan vertex/face/UV/material per LOD. Tiap "grup halus"
# memakai vertex sendiri sehingga tepi keras (hard edge) terbentuk otomatis.
# =============================================================================
class MeshBuilder:
    def __init__(self, name):
        self.name = name
        self.verts, self.faces, self.uvs, self.mats = [], [], [], []
        self.mat_names = []

    def mat(self, name):
        if name not in self.mat_names:
            self.mat_names.append(name)
        return self.mat_names.index(name)

    def add_face(self, pts, uvs, mat):
        """pts: list Vector (CCW dilihat dari luar). uvs: list (u, v)."""
        base = len(self.verts)
        self.verts.extend(pts)
        self.faces.append(list(range(base, base + len(pts))))
        self.uvs.append(list(uvs))
        self.mats.append(self.mat(mat))

    def add_grid(self, grid, uv_grid, mat, wrap_u=False):
        """grid[i][j] -> quad strips, vertex digunakan bersama (permukaan halus)."""
        rows, cols = len(grid), len(grid[0])
        base = len(self.verts)
        idx = {}
        for i in range(rows):
            for j in range(cols):
                idx[(i, j)] = base + i * cols + j
                self.verts.append(grid[i][j])
        for i in range(rows - 1):
            for j in range(cols - 1):
                f = [idx[(i, j)], idx[(i, j + 1)], idx[(i + 1, j + 1)], idx[(i + 1, j)]]
                self.faces.append(f)
                self.uvs.append([uv_grid[i][j], uv_grid[i][j + 1], uv_grid[i + 1][j + 1], uv_grid[i + 1][j]])
                self.mats.append(self.mat(mat))

    def build(self):
        me = bpy.data.meshes.new(self.name)
        me.from_pydata([tuple(v) for v in self.verts], [], self.faces)
        me.update()
        uvl = me.uv_layers.new(name="UVMap")
        for poly, fuv in zip(me.polygons, self.uvs):
            for li, uv in zip(poly.loop_indices, fuv):
                uvl.data[li].uv = uv
        for poly, m in zip(me.polygons, self.mats):
            poly.material_index = m
            poly.use_smooth = True     # hard edge dari vertex terpisah
        for n in self.mat_names:
            me.materials.append(get_material(n))
        me.validate()
        obj = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(obj)
        return obj


def get_material(name):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        m.diffuse_color = MATERIALS[name]
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        if bsdf is not None:
            bsdf.inputs["Base Color"].default_value = MATERIALS[name]
            if name in ("FP_Energy", "FP_Screen", "FP_Button"):
                for key in ("Emission Color", "Emission"):
                    if key in bsdf.inputs:
                        bsdf.inputs[key].default_value = MATERIALS[name]
                        break
                if "Emission Strength" in bsdf.inputs:
                    bsdf.inputs["Emission Strength"].default_value = 3.0
            if name in ("FP_PanelMetal", "FP_MetalDark"):
                bsdf.inputs["Metallic"].default_value = 0.85
                bsdf.inputs["Roughness"].default_value = 0.45
    return m


# =============================================================================
# Primitif dengan UV dalam meter
# =============================================================================
def cylinder(mb, center, radius, z0, z1, seg, mat, caps=(True, True), xf=None, cap_mat=None):
    """Silinder tegak. Sisi: u = keliling (m), v = tinggi (m). Tutup: planar (m)."""
    xf = xf or Matrix.Identity(4)
    cx, cy = center
    ring0, ring1, uvg0, uvg1 = [], [], [], []
    for k in range(seg + 1):
        a = 2 * math.pi * k / seg
        x, y = cx + radius * math.cos(a), cy + radius * math.sin(a)
        ring0.append(xf @ Vector((x, y, z0)))
        ring1.append(xf @ Vector((x, y, z1)))
        u = a * radius / TEX_M
        uvg0.append((u, z0 / TEX_M))
        uvg1.append((u, z1 / TEX_M))
    mb.add_grid([ring0, ring1], [uvg0, uvg1], mat)
    for is_top, on in ((False, caps[0]), (True, caps[1])):
        if not on:
            continue
        z = z1 if is_top else z0
        c = xf @ Vector((cx, cy, z))
        for k in range(seg):
            a0, a1 = 2 * math.pi * k / seg, 2 * math.pi * (k + 1) / seg
            p0 = Vector((cx + radius * math.cos(a0), cy + radius * math.sin(a0), z))
            p1 = Vector((cx + radius * math.cos(a1), cy + radius * math.sin(a1), z))
            uv = lambda p: ((p.x - cx) / TEX_M + 0.5, (p.y - cy) / TEX_M + 0.5)
            q0, q1 = xf @ p0, xf @ p1
            if is_top:
                mb.add_face([c, q0, q1], [(0.5, 0.5), uv(p0), uv(p1)], cap_mat or mat)
            else:
                mb.add_face([c, q1, q0], [(0.5, 0.5), uv(p1), uv(p0)], cap_mat or mat)


def torus(mb, center, z, R, r, seg_u, seg_v, mat):
    grid, uvg = [], []
    for i in range(seg_v + 1):
        b = 2 * math.pi * i / seg_v
        row, urow = [], []
        for j in range(seg_u + 1):
            a = 2 * math.pi * j / seg_u
            rr = R + r * math.cos(b)
            row.append(Vector((center[0] + rr * math.cos(a), center[1] + rr * math.sin(a), z + r * math.sin(b))))
            urow.append((a * R / TEX_M, b * r / TEX_M))
        grid.append(row)
        uvg.append(urow)
    mb.add_grid(grid, uvg, mat)


def uv_sphere(mb, center, radius, seg_u, seg_v, mat):
    grid, uvg = [], []
    for i in range(seg_v + 1):
        t = math.pi * i / seg_v - math.pi / 2
        row, urow = [], []
        for j in range(seg_u + 1):
            a = 2 * math.pi * j / seg_u
            row.append(Vector((center[0] + radius * math.cos(t) * math.cos(a),
                               center[1] + radius * math.cos(t) * math.sin(a),
                               center[2] + radius * math.sin(t))))
            urow.append((a * radius / TEX_M, (t + math.pi / 2) * radius / TEX_M))
        grid.append(row)
        uvg.append(urow)
    mb.add_grid(grid, uvg, mat)


def box(mb, mn, mx, mat, xf=None, faces=("px", "nx", "py", "ny", "pz", "nz"), uv_rect=None):
    """Kotak sejajar sumbu (lalu ditransformasi xf). UV planar per sisi dalam meter,
    atau uv_rect=(u0,v0,u1,v1) untuk memetakan sisi -Y (depan) ke area atlas."""
    xf = xf or Matrix.Identity(4)
    x0, y0, z0 = mn
    x1, y1, z1 = mx
    P = lambda x, y, z: xf @ Vector((x, y, z))
    defs = {
        "px": ([(x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)], lambda p: (p[1], p[2])),
        "nx": ([(x0, y1, z0), (x0, y0, z0), (x0, y0, z1), (x0, y1, z1)], lambda p: (-p[1], p[2])),
        "py": ([(x1, y1, z0), (x0, y1, z0), (x0, y1, z1), (x1, y1, z1)], lambda p: (-p[0], p[2])),
        "ny": ([(x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)], lambda p: (p[0], p[2])),
        "pz": ([(x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)], lambda p: (p[0], p[1])),
        "nz": ([(x0, y1, z0), (x1, y1, z0), (x1, y0, z0), (x0, y0, z0)], lambda p: (p[0], -p[1])),
    }
    for f in faces:
        pts, uvf = defs[f]
        if uv_rect is not None and f == "ny":
            u0, v0, u1, v1 = uv_rect
            uvs = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
        else:
            uvs = [tuple(c / TEX_M for c in uvf(p)) for p in pts]
        mb.add_face([P(*p) for p in pts], uvs, mat)


def tube_along(mb, path, radius, seg, mat):
    """Pipa mengikuti polyline (kabel). Frame paralel sederhana."""
    rings, uvg = [], []
    length = 0.0
    prev_n = None
    for i, p in enumerate(path):
        t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        n = prev_n if prev_n is not None else (Vector((0, 0, 1)).cross(t) if abs(t.z) < 0.9 else Vector((1, 0, 0)).cross(t))
        n = (n - t * n.dot(t)).normalized()
        b = t.cross(n)
        prev_n = n
        if i > 0:
            length += (p - path[i - 1]).length
        ring, urow = [], []
        for k in range(seg + 1):
            a = 2 * math.pi * k / seg
            ring.append(p + (n * math.cos(a) + b * math.sin(a)) * radius)
            urow.append((a * radius / TEX_M, length / TEX_M))
        rings.append(ring)
        uvg.append(urow)
    mb.add_grid(rings, uvg, mat)


# =============================================================================
# 1. Charging Pylon
# =============================================================================
def build_pylon(lod):
    seg = (32, 16, 8)[lod]
    mb = MeshBuilder("ChargingPylon_LOD%d" % lod)
    # dasar
    cylinder(mb, (0, 0), 0.34, 0.0, 0.10, seg, "FP_PanelMetal", caps=(False, True))
    if lod < 2:
        cylinder(mb, (0, 0), 0.346, 0.025, 0.075, seg, "FP_HazardPaint", caps=(False, False))
    cylinder(mb, (0, 0), 0.26, 0.10, 0.20, seg, "FP_PanelMetal", caps=(False, True))
    # batang inti
    cylinder(mb, (0, 0), 0.05, 0.20, 1.95, max(8, seg // 2), "FP_MetalDark", caps=(False, False))
    # koil energi (6 cincin)
    ring_u, ring_v = (40, 20, 10)[lod], (12, 6, 4)[lod]
    for i in range(6):
        torus(mb, (0, 0), 0.40 + i * 0.24, 0.20 - i * 0.012, 0.028, ring_u, ring_v, "FP_Energy")
    # penyangga koil (3 batang)
    if lod < 2:
        for k in range(3):
            a = 2 * math.pi * k / 3 + math.pi / 6
            cylinder(mb, (0.205 * math.cos(a), 0.205 * math.sin(a)), 0.012, 0.30, 1.72, (8, 6)[lod],
                     "FP_MetalDark", caps=(False, True))
    # kerah atas + orb
    cylinder(mb, (0, 0), 0.10, 1.95, 2.02, seg, "FP_PanelMetal", caps=(True, True))
    uv_sphere(mb, (0, 0, 2.13), 0.13, (24, 12, 8)[lod], (12, 8, 5)[lod], "FP_Energy")
    # kabel ke lantai (arah +X)
    if lod < 2:
        path = []
        steps = (10, 5)[lod]
        for s in range(steps + 1):
            a = (math.pi / 2) * s / steps
            path.append(Vector((0.26 + 0.12 - 0.12 * math.cos(a), 0.0, 0.15 - 0.12 * math.sin(a))))
        path.append(Vector((0.95, 0.0, 0.03)))
        tube_along(mb, path, 0.022, (10, 6)[lod], "FP_Rubber")
    return mb.build()


# =============================================================================
# 2. Control Console + proyektor hologram (depan menghadap -Y)
# =============================================================================
SLOPE_FRONT_Z, SLOPE_BACK_Z = 0.86, 1.05
DESK_X0, DESK_X1, DEPTH = -0.75, 0.15, 0.30


def slope_frame():
    """Matriks bidang miring panel kontrol: asal di tengah-depan, sumbu Y lokal naik ke belakang."""
    ang = math.atan2(SLOPE_BACK_Z - SLOPE_FRONT_Z, 2 * DEPTH)
    m = Matrix.Translation(Vector((0, -DEPTH, SLOPE_FRONT_Z))) @ Matrix.Rotation(ang, 4, "X")
    return m, ang


def build_console(lod):
    seg = (32, 16, 8)[lod]
    mb = MeshBuilder("ControlConsole_LOD%d" % lod)
    # --- meja kontrol
    box(mb, (DESK_X0, -DEPTH, 0.08), (DESK_X1, DEPTH, 0.80), "FP_PanelMetal", faces=("px", "nx", "py", "ny", "nz"))
    box(mb, (DESK_X0, -DEPTH + 0.01, 0.0), (DESK_X1, DEPTH, 0.08), "FP_HazardPaint", faces=("px", "nx", "py", "ny"))
    # baji miring (atas meja)
    L = math.hypot(2 * DEPTH, SLOPE_BACK_Z - SLOPE_FRONT_Z)
    fl, fr = Vector((DESK_X0, -DEPTH, SLOPE_FRONT_Z)), Vector((DESK_X1, -DEPTH, SLOPE_FRONT_Z))
    bl, br = Vector((DESK_X0, DEPTH, SLOPE_BACK_Z)), Vector((DESK_X1, DEPTH, SLOPE_BACK_Z))
    l0, r0 = Vector((DESK_X0, -DEPTH, 0.80)), Vector((DESK_X1, -DEPTH, 0.80))
    l1, r1 = Vector((DESK_X0, DEPTH, 0.80)), Vector((DESK_X1, DEPTH, 0.80))
    mb.add_face([fl, fr, br, bl], [(DESK_X0, 0), (DESK_X1, 0), (DESK_X1, L), (DESK_X0, L)], "FP_PanelMetal")  # bidang miring
    mb.add_face([l0, r0, fr, fl], [(DESK_X0, 0.80), (DESK_X1, 0.80), (DESK_X1, SLOPE_FRONT_Z), (DESK_X0, SLOPE_FRONT_Z)], "FP_PanelMetal")
    mb.add_face([r1, l1, bl, br], [(-DESK_X1, 0.80), (-DESK_X0, 0.80), (-DESK_X0, SLOPE_BACK_Z), (-DESK_X1, SLOPE_BACK_Z)], "FP_PanelMetal")
    mb.add_face([l1, l0, fl, bl], [(DEPTH, 0.80), (-DEPTH, 0.80), (-DEPTH, SLOPE_FRONT_Z), (DEPTH, SLOPE_BACK_Z)], "FP_PanelMetal")
    mb.add_face([r0, r1, br, fr], [(-DEPTH, 0.80), (DEPTH, 0.80), (DEPTH, SLOPE_BACK_Z), (-DEPTH, SLOPE_FRONT_Z)], "FP_PanelMetal")
    sm, ang = slope_frame()
    # layar (atlas bagian atas: v 0.5..1)
    sx0, sx1, sy0, sy1 = -0.62, -0.08, 0.18, 0.46
    box(mb, (sx0, sy0, 0.0), (sx1, sy1, 0.004), "FP_Screen", xf=sm, faces=("pz",))
    me_last = len(mb.uvs) - 1
    mb.uvs[me_last] = [(0.0, 0.5), (1.0, 0.5), (1.0, 1.0), (0.0, 1.0)]
    if lod < 2:
        bz = 0.012
        for (a0, b0, a1, b1) in ((sx0 - 0.02, sy0 - 0.02, sx1 + 0.02, sy0), (sx0 - 0.02, sy1, sx1 + 0.02, sy1 + 0.02),
                                 (sx0 - 0.02, sy0, sx0, sy1), (sx1, sy0, sx1 + 0.02, sy1)):
            box(mb, (a0, b0, 0.0), (a1, b1, bz), "FP_MetalDark", xf=sm, faces=("px", "nx", "py", "ny", "pz"))
        # tombol kecil (4) di bidang miring
        for i in range(4):
            x = -0.56 + i * 0.09
            box(mb, (x, 0.07, 0.0), (x + 0.05, 0.11, 0.015), "FP_Button", xf=sm, faces=("px", "nx", "py", "ny", "pz"))
    # pelat label depan "GAMEBOT CORE" (atlas kiri bawah)
    box(mb, (-0.58, -DEPTH - 0.006, 0.60), (-0.08, -DEPTH, 0.72), "FP_Screen", faces=("ny",), uv_rect=(0.0, 0.25, 0.5, 0.5))
    # ventilasi depan
    if lod == 0:
        for i in range(5):
            z = 0.20 + i * 0.05
            box(mb, (-0.40, -DEPTH - 0.004, z), (0.0, -DEPTH, z + 0.018), "FP_MetalDark", faces=("ny", "pz", "nz", "px", "nx"))
    # --- pedestal proyektor hologram
    pc = (0.45, 0.0)
    cylinder(mb, pc, 0.27, 0.0, 0.90, seg, "FP_PanelMetal", caps=(False, True))
    if lod < 2:
        cylinder(mb, pc, 0.276, 0.80, 0.86, seg, "FP_HazardPaint", caps=(False, False))
    cylinder(mb, pc, 0.22, 0.90, 0.95, seg, "FP_MetalDark", caps=(False, True))
    torus(mb, pc, 0.955, 0.15, 0.015, (32, 16, 10)[lod], (8, 6, 4)[lod], "FP_Energy")
    cylinder(mb, pc, 0.10, 0.95, 0.97, seg, "FP_Energy", caps=(False, True))
    # label "HOLO PROJECTOR" (atlas kanan bawah), pelat datar di depan pedestal
    box(mb, (0.30, -0.285, 0.60), (0.60, -0.276, 0.70), "FP_Screen", faces=("ny",), uv_rect=(0.5, 0.25, 1.0, 0.5))
    return mb.build()


def build_button():
    """Tombol aktivasi besar: objek terpisah (bisa ditekan di Unity). Pivot di dasar tombol."""
    mb = MeshBuilder("ActivateButton")
    cylinder(mb, (0, 0), 0.07, 0.0, 0.012, 24, "FP_MetalDark", caps=(False, True))
    cylinder(mb, (0, 0), 0.055, 0.012, 0.035, 24, "FP_Button", caps=(False, True))
    obj = mb.build()
    sm, ang = slope_frame()
    obj.matrix_world = sm @ Matrix.Translation(Vector((0.05, 0.32, 0.0)))
    return obj


def add_empty(name, loc):
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = "PLAIN_AXES"
    e.empty_display_size = 0.1
    e.location = loc
    bpy.context.scene.collection.objects.link(e)
    return e


# =============================================================================
def clear_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights):
        for b in list(coll):
            coll.remove(b)


def export_fbx(objs, path):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH", "EMPTY"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        use_mesh_modifiers=True, mesh_smooth_type="FACE", use_tspace=True,
        add_leaf_bones=False, bake_anim=False, path_mode="STRIP", embed_textures=False)


def stats(objs):
    out = []
    for o in objs:
        if o.type == "MESH":
            tris = sum(len(p.vertices) - 2 for p in o.data.polygons)
            out.append("%s: %d vertex, %d segitiga, material %s" % (o.name, len(o.data.vertices), tris,
                                                                    [m.name for m in o.data.materials]))
    return out


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    out_dir = argv[0] if len(argv) > 0 else os.path.join(os.path.dirname(__file__), "export")
    blend_path = argv[1] if len(argv) > 1 else os.path.join(out_dir, "FP_Props.blend")
    os.makedirs(out_dir, exist_ok=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    clear_scene()

    pylons = [build_pylon(l) for l in range(3)]
    consoles = [build_console(l) for l in range(3)]
    button = build_button()
    holo = add_empty("HoloAnchor", (0.45, 0.0, 0.97))
    report = stats(pylons + consoles + [button])

    export_fbx(pylons, os.path.join(out_dir, "ChargingPylon.fbx"))
    export_fbx(consoles + [button, holo], os.path.join(out_dir, "ControlConsole.fbx"))

    # susun rapi untuk file .blend (pylon kiri, konsol kanan, LOD berjajar ke belakang)
    for i, o in enumerate(pylons):
        o.location = (-1.6, i * 1.2, 0)
    for i, o in enumerate(consoles):
        o.location = (0.9, i * 1.2, 0)
    button.parent = consoles[0]
    holo.parent = consoles[0]
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    print("\n".join(["[FP] " + r for r in report]))
    print("[FP] selesai:", out_dir)


if __name__ == "__main__":
    main()

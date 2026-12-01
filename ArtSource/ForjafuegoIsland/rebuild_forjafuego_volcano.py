import os
import math
import bpy
import bmesh

BASE_DIR = "/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends"
OUT_PATH = os.path.join(BASE_DIR, "Assets/_PirateLegends/Art/Environment/ForjafuegoIsland/Models/FF_VolcanoPeak.fbx")


def hash2(x, y):
    v = math.sin(x * 127.1 + y * 311.7) * 43758.5453123
    return v - math.floor(v)


def vnoise(x, y):
    ix, iy = math.floor(x), math.floor(y)
    fx, fy = x - ix, y - iy
    ux, uy = fx * fx * (3.0 - 2.0 * fx), fy * fy * (3.0 - 2.0 * fy)
    a = hash2(ix, iy)
    b = hash2(ix + 1, iy)
    c = hash2(ix, iy + 1)
    d = hash2(ix + 1, iy + 1)
    return a + (b - a) * ux + (c - a) * uy + (a - b - c + d) * ux * uy


def fbm(x, y, octaves=5):
    v = 0.0
    a = 0.5
    for _ in range(octaves):
        v += a * vnoise(x, y)
        x, y = x * 2.04 + 13.7, y * 2.04 + 29.1
        a *= 0.5
    return v


def ridge(x, y, octaves=4):
    v = 0.0
    a = 0.5
    for _ in range(octaves):
        n = 1.0 - abs(vnoise(x, y) * 2.0 - 1.0)
        v += a * (n * n)
        x, y = x * 2.08 + 7.3, y * 2.08 + 19.4
        a *= 0.5
    return v


def build_realistic_volcano():
    bpy.ops.wm.read_factory_settings(use_empty=True)

    volc_mat = bpy.data.materials.new("FF_VolcanoBasalt")
    volc_mat.diffuse_color = (0.08, 0.07, 0.07, 1.0)

    # High-resolution craggy stratovolcano (112x46) with dramatic buttress ridges, deep canyons & jagged caldera rim!
    segs = 112
    rings = 46
    base_r = 98.0
    rim_r = 25.0
    peak_h = 92.0

    bm = bmesh.new()
    ring_verts = []

    for ri in range(rings + 1):
        t = ri / float(rings)  # 0 = outer skirt, 0.80 = jagged caldera rim, 1.0 = deep molten crater floor
        row = []
        for si in range(segs):
            ang = (si / float(segs)) * math.pi * 2.0
            ca, sa = math.cos(ang), math.sin(ang)

            if t <= 0.80:
                u = t / 0.80  # 0 at base -> 1 at rim
                # Natural asymmetrical volcanic cone with dramatic lower shoulders & steep upper cliffs
                asym = 1.0 + 0.14 * math.cos(ang * 2.0 - 0.6) + 0.09 * math.sin(ang * 3.0 + 1.1)
                r = (base_r * asym) * ((1.0 - u) ** 1.28) + rim_r * (1.0 - (1.0 - u) ** 1.28)
                h = peak_h * (u ** 0.82)

                # Sharp volcanic rock ridges, radial lava canyons & layered cliff strata!
                radial_buttress = ridge(ca * 2.8 + 3.1, sa * 2.8 + 1.7, 4) * 16.5 * math.sin(u * math.pi)
                crags = (fbm(ca * 6.5 + u * 4.5, sa * 6.5 - u * 3.8, 4) - 0.5) * 11.5 * (0.25 + 0.75 * u)
                strata = math.sin(u * 26.0 + fbm(ca * 3.0, sa * 3.0, 2) * 3.0) * 1.45 * (1.0 - u * 0.4)

                # Dramatic broken jagged caldera rim peaks (one side blown open like Mount St. Helens!)
                blown_notch = -11.5 * math.exp(-(((ang - 1.55) / 0.42) ** 2)) * (u ** 2.4)
                rim_teeth = (math.sin(ang * 5.0 + 0.4) * 6.8 + math.cos(ang * 11.0 - 0.8) * 3.2) * (u ** 2.2)

                # Carve 5 natural canyon ravines matching the shader's flowing lava rivers!
                warped_ang = ang + math.sin(u * 10.5) * 0.16
                canyon = max(0.0, 1.0 - abs(math.sin(warped_ang * 2.5 + 0.65)) / 0.24)
                r += radial_buttress * 0.82 + crags * 0.65 + strata - canyon * 5.2 * (0.2 + 0.8 * u)
                h += rim_teeth + blown_notch + crags * 0.42 + strata * 0.5 - canyon * 2.8 * u

                if ri == 0:
                    h = -14.0  # deep skirt into terrain
            else:
                # Steep rugged inner caldera walls descending into glowing magma pit
                u_in = (t - 0.80) / 0.20
                r = rim_r * (1.0 - u_in * 0.85)
                blown_notch = -11.5 * math.exp(-(((ang - 1.55) / 0.42) ** 2))
                rim_teeth = math.sin(ang * 5.0 + 0.4) * 6.8 + math.cos(ang * 11.0 - 0.8) * 3.2
                rim_h = peak_h + rim_teeth + blown_notch
                crag_in = (fbm(ca * 5.0 + u_in * 3.0, sa * 5.0, 3) - 0.5) * 4.0
                h = rim_h * (1.0 - u_in) + (peak_h - 18.0) * u_in + crag_in * (1.0 - u_in)

            v = bm.verts.new((ca * r, sa * r, h))
            row.append(v)
        ring_verts.append(row)

    bm.verts.ensure_lookup_table()
    center_v = bm.verts.new((0.0, 0.0, peak_h - 18.5))

    for ri in range(rings):
        for si in range(segs):
            nsi = (si + 1) % segs
            f = bm.faces.new((ring_verts[ri][si], ring_verts[ri][nsi], ring_verts[ri + 1][nsi], ring_verts[ri + 1][si]))
            f.smooth = True
            f.material_index = 0

    for si in range(segs):
        nsi = (si + 1) % segs
        f = bm.faces.new((ring_verts[rings][si], ring_verts[rings][nsi], center_v))
        f.smooth = True
        f.material_index = 0

    uv_layer = bm.loops.layers.uv.verify()
    for f in bm.faces:
        for loop in f.loops:
            co = loop.vert.co
            ang = math.atan2(co.y, co.x)
            u = (ang / (2.0 * math.pi) + 0.5) * 18.0
            v_coord = co.z * 0.11
            loop[uv_layer].uv = (u, v_coord)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    mesh = bpy.data.meshes.new("FF_VolcanoPeak_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new("FF_VolcanoPeak", mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(volc_mat)

    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    bpy.ops.export_scene.fbx(
        filepath=OUT_PATH,
        use_selection=True,
        object_types={'MESH'},
        apply_unit_scale=True,
        apply_scale_options='FBX_SCALE_ALL',
        use_space_transform=True,
        bake_space_transform=True,
        axis_forward='-Z',
        axis_up='Y',
        mesh_smooth_type='FACE',
        add_leaf_bones=False,
    )
    print("Exported high-detail craggy stratovolcano:", OUT_PATH)


if __name__ == "__main__":
    build_realistic_volcano()

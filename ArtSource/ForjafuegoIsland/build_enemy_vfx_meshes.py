"""Build 6 bespoke stylized VFX meshes in headless Blender for the 4 Isla Forjafuego enemies:
- VFX_Aatrox_SlashArc.fbx    (crescent greatsword magma slash wave)
- VFX_Aatrox_GroundCrack.fbx (volcanic darkin shockwave ring)
- VFX_Shen_SpiritBlade.fbx   (floating blazing infernal spirit sword)
- VFX_Shen_FlameShield.fbx   (runic infernal barrier dome)
- VFX_Shaco_DaggerBolt.fbx   (throwing energy dagger projectile)
- VFX_Minion_ChaosOrb.fbx    (spiky chaos magic fireball projectile)
Run: blender -b --python ArtSource/ForjafuegoIsland/build_enemy_vfx_meshes.py
"""
import bpy, math, os
from pathlib import Path

OUT = Path('/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends/Assets/_PirateLegends/Art/Characters/Enemies/ForjafuegoVfx/Models')
OUT.mkdir(parents=True, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def export_mesh(objs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    o = bpy.context.object
    o.name = name
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.export_scene.fbx(
        filepath=str(OUT / f'{name}.fbx'),
        use_selection=True,
        object_types={'MESH'},
        add_leaf_bones=False,
        bake_anim=False,
        axis_forward='-Z',
        axis_up='Y',
        use_space_transform=True,
        bake_space_transform=True,
        apply_scale_options='FBX_SCALE_ALL',
        use_mesh_modifiers=True,
    )
    print(f'VFX_MESH_OK {name}.fbx', flush=True)


# 1. VFX_Aatrox_SlashArc — Wide curved crescent slash wave
clear_scene()
segs = 18
verts, faces = [], []
for i in range(segs + 1):
    t = i / segs
    ang = math.radians(-78 + t * 156)
    taper = math.sin(t * math.pi)
    r_out = 2.45 + 0.15 * taper
    r_in = r_out - (0.95 * taper + 0.08)
    z_thick = 0.12 * taper + 0.02
    verts.append((math.sin(ang) * r_out, math.cos(ang) * r_out, 0.0))
    verts.append((math.sin(ang) * r_in, math.cos(ang) * r_in, z_thick))
    verts.append((math.sin(ang) * r_in, math.cos(ang) * r_in, -z_thick))
for i in range(segs):
    a0, a1, a2 = i * 3, i * 3 + 1, i * 3 + 2
    b0, b1, b2 = (i + 1) * 3, (i + 1) * 3 + 1, (i + 1) * 3 + 2
    faces.append((a0, b0, b1, a1))
    faces.append((a0, a2, b2, b0))
    faces.append((a1, b1, b2, a2))
me = bpy.data.meshes.new('SlashArc')
me.from_pydata(verts, [], faces); me.update()
o = bpy.data.objects.new('SlashArc', me)
bpy.context.scene.collection.objects.link(o)
export_mesh([o], 'VFX_Aatrox_SlashArc')

# 2. VFX_Aatrox_GroundCrack — Jagged volcanic impact shockwave ring + spikes
clear_scene()
objs = []
bpy.ops.mesh.primitive_torus_add(major_radius=1.8, minor_radius=0.18, major_segments=16, minor_segments=6, location=(0, 0, 0.12))
objs.append(bpy.context.object)
for i in range(12):
    a = i * (2 * math.pi / 12)
    bpy.ops.mesh.primitive_cone_add(vertices=5, radius1=0.28, radius2=0.02, depth=1.15 + (i % 3) * 0.35,
                                    location=(math.cos(a) * 1.9, math.sin(a) * 1.9, 0.45))
    c = bpy.context.object
    c.rotation_euler = (math.sin(a) * 0.45, -math.cos(a) * 0.45, 0)
    objs.append(c)
export_mesh(objs, 'VFX_Aatrox_GroundCrack')

# 3. VFX_Shen_SpiritBlade — Floating Infernal Spirit Greatsword
clear_scene()
objs = []
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0.95))
b = bpy.context.object; b.scale = (0.24, 0.06, 1.55)
bpy.ops.object.transform_apply(scale=True); objs.append(b)
bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.17, radius2=0.01, depth=0.45, location=(0, 0, 1.95))
tip = bpy.context.object; tip.rotation_euler = (0, 0, math.pi / 4); tip.scale = (1.0, 0.35, 1.0)
bpy.ops.object.transform_apply(rotation=True, scale=True); objs.append(tip)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0.14))
g = bpy.context.object; g.scale = (0.72, 0.14, 0.14)
bpy.ops.object.transform_apply(scale=True); objs.append(g)
bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=0.05, depth=0.42, location=(0, 0, -0.14))
objs.append(bpy.context.object)
export_mesh(objs, 'VFX_Shen_SpiritBlade')

# 4. VFX_Shen_FlameShield — Faceted Infernal Barrier Dome
clear_scene()
bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=1.25, location=(0, 0, 1.05))
o = bpy.context.object
export_mesh([o], 'VFX_Shen_FlameShield')

# 5. VFX_Shaco_DaggerBolt — Sleek cursed energy throwing dagger
clear_scene()
objs = []
bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.14, radius2=0.01, depth=0.95, location=(0, 0.38, 0))
blade = bpy.context.object; blade.rotation_euler = (-math.pi / 2, 0, 0); blade.scale = (1.0, 1.0, 0.32)
bpy.ops.object.transform_apply(rotation=True, scale=True); objs.append(blade)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0, -0.12, 0))
guard = bpy.context.object; guard.scale = (0.36, 0.08, 0.10)
bpy.ops.object.transform_apply(scale=True); objs.append(guard)
bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=0.04, depth=0.28, location=(0, -0.28, 0))
hilt = bpy.context.object; hilt.rotation_euler = (math.pi / 2, 0, 0)
bpy.ops.object.transform_apply(rotation=True); objs.append(hilt)
export_mesh(objs, 'VFX_Shaco_DaggerBolt')

# 6. VFX_Minion_ChaosOrb — Spiky Chaos Magic Fireball Projectile
clear_scene()
objs = []
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.28, location=(0, 0, 0))
objs.append(bpy.context.object)
for i in range(8):
    a = i * (2 * math.pi / 8)
    bpy.ops.mesh.primitive_cone_add(vertices=5, radius1=0.10, radius2=0.01, depth=0.38,
                                    location=(math.cos(a) * 0.25, math.sin(a) * 0.25, 0))
    sp = bpy.context.object
    sp.rotation_euler = (0, math.pi / 2, a)
    objs.append(sp)
export_mesh(objs, 'VFX_Minion_ChaosOrb')

print('ALL_ENEMY_VFX_MESHES_READY')

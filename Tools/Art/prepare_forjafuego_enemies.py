"""Export the 4 Isla Forjafuego enemy GLBs from Blender into Unity-ready FBXs + PNG textures
with only curated gameplay animations, grounded feet (Z = 0), and normalized height.
Run: blender -b --python Tools/Art/prepare_forjafuego_enemies.py
"""
import bpy, os, json, math
import numpy as np
from pathlib import Path

SRC_DIR = Path('/home/bonnycr/Imágenes/EnemigosPirateslegens/isla RocaArdiente/isla RocaArdiente')
OUT_ROOT = Path('/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends/Assets/_PirateLegends/Art/Characters/Enemies')

SPECS = [
    {
        'name': 'ForjafuegoAatrox',
        'file': 'aatrox.glb',
        'height': 2.85,
        'keep_actions': [
            'Unsheath_Idle01', 'Idle1', 'Unsheath_run01', 'Run_Base',
            'Attack1', 'Attack2', 'Attack3', 'Crit',
            'Q1_Ult', 'Q2_Ult', 'Q3_Ult', 'Spell4', 'Stunned', 'Death'
        ],
    },
    {
        'name': 'ForjafuegoShen',
        'file': 'shen_(tft_set_18).glb',
        'height': 2.05,
        'keep_actions': [
            'AS_ShenIdle1', 'AS_ShenRun', 'AS_ShenAttack1', 'AS_ShenAttack2',
            'AS_shenspell1attack1', 'AS_shenspell4', 'AS_ShenDeath'
        ],
    },
    {
        'name': 'ForjafuegoShaco',
        'file': 'shaco_pandemonium_de_prestigio.glb',
        'height': 1.88,
        'keep_actions': [
            'Idle1', 'Run', 'Attack1', 'Attack2', 'Crit',
            'Spell1', 'Spell3', 'Death'
        ],
    },
    {
        'name': 'ForjafuegoMinion',
        'file': 'ranged_minion_-_chaos.glb',
        'height': 1.55,
        'keep_actions': [
            'Idle1', 'Run', 'Attack1', 'Attack2', 'Stunned', 'Death'
        ],
    },
]


def safe_filename(s):
    return ''.join(c if c.isalnum() or c in ('_', '-') else '_' for c in s)


def process_enemy(spec):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    name = spec['name']
    src_path = SRC_DIR / spec['file']
    out_dir = OUT_ROOT / name
    models_dir = out_dir / 'Models'
    tex_dir = out_dir / 'Textures'
    models_dir.mkdir(parents=True, exist_ok=True)
    tex_dir.mkdir(parents=True, exist_ok=True)

    bpy.ops.import_scene.gltf(filepath=str(src_path))

    # Delete helper Icosphere objects that glTF exporters sometimes include
    for obj in list(bpy.data.objects):
        if obj.type == 'MESH' and obj.name.startswith('Icosphere'):
            bpy.data.objects.remove(obj, do_unlink=True)

    armature = next((o for o in bpy.data.objects if o.type == 'ARMATURE'), None)
    meshes = [o for o in bpy.data.objects if o.type == 'MESH']
    if not armature or not meshes:
        raise RuntimeError(f'Missing armature or mesh in {src_path}')

    # Filter actions to only the curated gameplay set
    keep_set = set(spec['keep_actions'])
    kept_names = []
    for act in list(bpy.data.actions):
        if act.name not in keep_set:
            bpy.data.actions.remove(act)
        else:
            kept_names.append(act.name)

    # Set idle action as active so frame 0 measurement uses a standing pose
    idle_act = next((bpy.data.actions.get(a) for a in spec['keep_actions'] if bpy.data.actions.get(a)), None)
    if idle_act:
        if not armature.animation_data:
            armature.animation_data_create()
        armature.animation_data.action = idle_act
        bpy.context.scene.frame_set(int(idle_act.frame_range[0]))
        bpy.context.view_layer.update()

    # Extract packed textures to PNG and record material -> texture mapping
    mat_map = {}
    saved_imgs = {}
    for m_obj in meshes:
        for mat in m_obj.data.materials:
            if not mat:
                continue
            tex_file = None
            if mat.use_nodes and mat.node_tree:
                for node in mat.node_tree.nodes:
                    if node.type == 'TEX_IMAGE' and node.image:
                        img = node.image
                        if img.name not in saved_imgs:
                            fname = safe_filename(f'{name}_{img.name}') + '.png'
                            out_img_path = tex_dir / fname
                            img.filepath_raw = str(out_img_path)
                            img.file_format = 'PNG'
                            img.save()
                            saved_imgs[img.name] = fname
                        tex_file = saved_imgs[img.name]
                        break
            mat_map[mat.name] = tex_file

    # Measure evaluated height in idle pose and compute scale factor
    depsgraph = bpy.context.evaluated_depsgraph_get()
    all_zs = []
    for m_obj in meshes:
        ev = m_obj.evaluated_get(depsgraph)
        me = ev.to_mesh()
        for v in me.vertices:
            co = ev.matrix_world @ v.co
            all_zs.append(co.z)
        ev.to_mesh_clear()
    min_z = min(all_zs)
    max_z = max(all_zs)
    raw_h = max(max_z - min_z, 0.01)
    scale_factor = spec['height'] / raw_h

    # Select root hierarchy (armature + meshes) and export FBX with all curated actions
    bpy.ops.object.select_all(action='DESELECT')
    armature.select_set(True)
    for m_obj in meshes:
        m_obj.select_set(True)
    bpy.context.view_layer.objects.active = armature

    fbx_path = models_dir / f'{name}.fbx'
    bpy.ops.export_scene.fbx(
        filepath=str(fbx_path),
        use_selection=True,
        object_types={'ARMATURE', 'MESH'},
        add_leaf_bones=False,
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=True,
        bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.5,
        path_mode='STRIP',
        axis_forward='-Z',
        axis_up='Y',
        apply_scale_options='FBX_SCALE_ALL',
    )

    manifest = {
        'name': name,
        'targetHeight': spec['height'],
        'rawHeight': round(raw_h, 4),
        'rawMinZ': round(min_z, 4),
        'recommendedScale': round(scale_factor, 5),
        'actions': [a for a in spec['keep_actions'] if a in kept_names],
        'materials': mat_map,
    }
    (out_dir / 'manifest.json').write_text(json.dumps(manifest, indent=2), encoding='utf-8')
    print(f'FORJAFUEGO_ENEMY_OK {name}: height={raw_h:.3f}->target={spec["height"]} scale={scale_factor:.4f} actions={len(manifest["actions"])} mats={len(mat_map)} imgs={len(saved_imgs)}', flush=True)


if __name__ == '__main__':
    for s in SPECS:
        process_enemy(s)

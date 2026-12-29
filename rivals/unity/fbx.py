# blender -b --python rivals/unity/fbx.py -- mannequin.glb mannequin.fbx
# Unity can drop the bone Transforms only of a character that its own model importer read, so the mannequin
# goes in as FBX with its walk clip.
import sys
import bpy

source, out = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 30
bpy.ops.import_scene.gltf(filepath=source)
armature = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
# The importer adds helper shapes for the bones. Only the skinned mesh goes out.
for item in list(bpy.data.objects):
    if item.type == 'MESH' and item.find_armature() != armature:
        bpy.data.objects.remove(item)
walk = bpy.data.actions['Walk_Loop']
for action in list(bpy.data.actions):
    if action != walk:
        bpy.data.actions.remove(action)
armature.animation_data_clear()
armature.animation_data_create()
armature.animation_data.action = walk
armature.animation_data.action_slot = walk.slots[0]
bpy.context.scene.frame_start, bpy.context.scene.frame_end = (round(f) for f in walk.frame_range)
bpy.ops.export_scene.fbx(filepath=out, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, apply_scale_options='FBX_SCALE_ALL',
                         bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0)

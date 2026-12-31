# blender -b --python test/game/fbx.py -- warden.glb warden.fbx
# Unity has no glTF importer: the rig of the sample game goes in as FBX, with all its clips and its texture.
import sys
import bpy

source, out = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.render.fps = 30
bpy.ops.import_scene.gltf(filepath=source)
# A mesh on a bone, such as the sigils of the warden, is part of the model: only stray meshes go.
for item in list(bpy.data.objects):
    if item.type == 'MESH' and item.find_armature() is None and item.parent_type != 'BONE':
        bpy.data.objects.remove(item)
bpy.ops.export_scene.fbx(filepath=out, object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, apply_scale_options='FBX_SCALE_ALL',
                         bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0,
                         path_mode='COPY', embed_textures=True)

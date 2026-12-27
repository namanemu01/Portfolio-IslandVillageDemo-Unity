"""Run from T7v3 with Blender 4.3.2 in a fresh background process."""
import bpy as b, os
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.fbx(filepath=os.path.abspath('../T7v2/T7.fbx'))
obj=b.context.scene.objects[0]
assert sum(len(p.vertices)-2 for p in obj.data.polygons)==4704
mat=obj.data.materials[0]
tex=next(n for n in mat.node_tree.nodes if n.type=='TEX_IMAGE')
tex.image=b.data.images.load(os.path.abspath('painted.png'))
b.ops.export_scene.fbx(filepath=os.path.abspath('T7.fbx'),path_mode='COPY',embed_textures=True)
# Use original GLB mesh and shader for a direct texture comparison.
b.ops.wm.read_factory_settings(use_empty=True)
b.ops.import_scene.gltf(filepath=os.path.abspath('../T7v2/T7.glb'))
obj=b.context.scene.objects[0]
tex=next(n for n in obj.data.materials[0].node_tree.nodes if n.type=='TEX_IMAGE')
tex.image=b.data.images.load(os.path.abspath('painted.png'))
b.ops.export_scene.gltf(filepath=os.path.abspath('T7.glb'))

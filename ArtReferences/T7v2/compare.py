import bpy as b, os
from mathutils import Vector as V
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
for x,file in [(-2.45,'../T7Study/T7.glb'),(2.45,'T7.glb')]:
    b.ops.import_scene.gltf(filepath=os.path.abspath(file))
    objs=list(b.context.selected_objects)
    scale=4/max((o.matrix_world@v.co).z for o in objs for v in o.data.vertices)
    for o in objs:
        o.scale*=scale
        o.location.x+=x
s.render.engine='CYCLES'
s.cycles.samples=24
s.cycles.use_denoising=False
s.render.resolution_x=1260
s.render.resolution_y=634
s.render.resolution_percentage=100
s.world=b.data.worlds.new('Sky')
s.world.color=(.67,.75,.86)
b.ops.mesh.primitive_plane_add(size=200)
ground=b.data.materials.new('Sand')
ground.diffuse_color=(.77,.66,.44,1)
b.context.object.data.materials.append(ground)
b.ops.object.light_add(type='SUN',location=(-4,-4,9))
sun=b.context.object
sun.data.energy=3
sun.data.angle=.3
sun.rotation_euler=(-sun.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(0,-10,11.88))
cam=s.camera=b.context.object
cam.data.type='ORTHO'
cam.data.ortho_scale=9.7
cam.rotation_euler=V((0,1,-1)).to_track_quat('-Z','Y').to_euler()
s.render.filepath=os.path.abspath('compare.png')
b.ops.render.render(write_still=True)

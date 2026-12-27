from pathlib import Path
import bpy as b
from mathutils import Matrix,Vector as V
base=Path.cwd()
def load_model(path,x,y,scale,angle):
    b.ops.object.select_all(action='DESELECT')
    b.ops.import_scene.gltf(filepath=str(path))
    parts=list(b.context.selected_objects)
    print('MESHES',[(o.name,len(o.data.polygons)) for o in parts])
    for o in parts:
        o.matrix_world=Matrix.Translation((x,y,0))@Matrix.Rotation(angle,4,'Z')@Matrix.Scale(scale,4)@o.matrix_world
def shot(name,width,pos,aim,w,h):
    cam.location=V(pos)
    cam.rotation_euler=(V(aim)-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.ortho_scale=width
    s.render.resolution_x=w
    s.render.resolution_y=h
    s.render.filepath=str(base/(name+'.png'))
    b.ops.render.render(write_still=True)
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.render.engine='CYCLES'
s.cycles.samples=12
s.cycles.use_denoising=False
s.render.resolution_percentage=100
s.world=b.data.worlds.new('Sky')
s.world.color=(.75,.82,.92)
b.ops.mesh.primitive_plane_add(size=200)
mat=b.data.materials.new('Sand')
mat.diffuse_color=(.76,.62,.39,1)
b.context.object.data.materials.append(mat)
b.ops.object.light_add(type='SUN',location=(-4,-5,6))
sun=b.context.object
sun.data.energy=3
sun.data.angle=.38
sun.rotation_euler=(-sun.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add()
cam=s.camera=b.context.object
cam.data.type='ORTHO'
load_model(base/'visitor.glb',0,0,1,.42)
shot('visitor',2.45,(0,-10,3.9),(0,0,1.035),640,800)
exec((base/'../Hut02/hut.py').read_text().split('existing=set')[0])
load_model(base/'../Hut02/hut.glb',-.8,.48,.9,.62)
load_model(base/'visitor.glb',1.43,-2.37,1,-.42)
s.cycles.samples=24
shot('medium',10*16/9,(0,-10,10),(0,0,0),1280,720)
shot('porch',7.6,(.95,-10,10),(.95,0,0),1024,768)

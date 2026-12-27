"""Run with blender -b -t 4 -P build.py in this folder."""
import bpy as b, random, os
from math import sin, cos, pi
from mathutils import Vector as V
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
random.seed(22)
def mat(h):
    m=b.data.materials.new(h)
    m.diffuse_color=tuple((i/255)**2.2 for i in bytes.fromhex(h))+(1,)
    m.roughness=.78
    return m
palette=list(map(mat,'82432a a55c30 c98243 613326 24614a 488137 79a938 bad044 f37446 ffb655 97b231'.split()))
def ray(a): return V((cos(a),sin(a),0))
Z=V((0,0,1))
def tube(name,path,radii,n,colors,twist=0):
    v,f,c=[],[],[]
    u=V((0,1,0))
    for i,(p,r) in enumerate(zip(path,radii)):
        t=(path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized()
        if abs(t.dot(u))>.99: u=V((1,0,0))
        u=(u-t*u.dot(t)).normalized()
        w=t.cross(u)
        for j in range(n):
            a=j*2*pi/n+i*twist
            v.append(p+r*(u*cos(a)+w*sin(a)))
            if i:
                k=(i-1)*n+j
                l=(i-1)*n+(j+1)%n
                f.append((k,l,l+n,k+n))
                c.append(colors[j%len(colors)])
    f.extend([tuple(reversed(range(n))),tuple(range(len(v)-n,len(v)))])
    mesh(name,v,f,c+[colors[0]]*2)
def mesh(name,v,f,c):
    m=b.data.meshes.new(name)
    m.from_pydata(v,[],f)
    for idx in sorted(set(c)):m.materials.append(palette[idx])
    for p,k in zip(m.polygons,c):
        p.material_index=sorted(set(c)).index(k)
        p.use_smooth=True
    o=b.data.objects.new(name,m)
    s.collection.objects.link(o)
wood=[0,1,1,2,1,0,3,0,1,2,1,0]
trunk=[V(p) for p in [(0,0,0),(0,0,.22),(.07,0,.55),(.22,.02,1),(.18,.06,1.42),(-.08,.05,1.9),(-.15,0,2.26),(0,0,2.59),(.24,0,2.88)]]
tube('Heart',trunk,[.53,.405,.32,.29,.26,.21,.18,.14,.11],12,wood,.23)
for j in range(8):
    d=ray(j*pi/4+.1)
    w=Z.cross(d)
    tube('Root',[trunk[2]+d*.11,d*.34+Z*.24,d*.61+w*.07+Z*.1,d*random.uniform(.79,1.1)+Z*.018],[.18,.175,.11,.018],7,wood)
def leaf(p,a,L,h,k):
    d=ray(a)
    w=Z.cross(d)
    v,f,c=[],[],[]
    for i in range(8):
        t=i/7
        mid=p+L*(d*t+Z*(h*t-.85*t*t)+w*.065*sin(pi*t))
        width=L*(.006+.17*sin(pi*t)**.74)
        for j,x in enumerate([-1,-.055,0,.055,1]):
            v.append(mid+width*(w*x-Z*(abs(x)*.36+x*.16)))
            if i and j:
                q=5*(i-1)+j
                f.append((q-1,q,q+5,q+4))
                c.append([k, min(k+2,7),min(k+2,7),k+1][j-1])
    mesh('Blade',v,f,c)
for a,z,r,size,i in [(3.48,1.64,1.22,.87,3),(.12,2.08,1.15,1,4),(1.94,2.35,.93,.94,5),(4.98,2.49,.68,.76,6),(0,2.88,.24,1.35,7)]:
    p=ray(a)*r+Z*z
    start=trunk[i]
    if i!=7:tube('Branch',[start,start.lerp(p,.42)-Z*.12,p-Z*.17,p],[.19,.14,.095,.08],9,wood,.24)
    for j in range(15):
        upper=j>=9
        leaf(p,j*2*pi/(6 if upper else 9)+a+upper*.32,size*random.uniform(.82,1.08)*(.76 if upper else 1),random.uniform(.97,1.2) if upper else random.uniform(.49,.79),random.choice([5,6] if upper else [4,5]))
    for j in range(3):
        d=ray(j*2.1+a)
        b0=p+Z*.19
        tube('Bud',[b0,b0+d*.1+Z*.18,b0+d*.18+Z*random.uniform(.27,.4)],[.022,.066,.004],6,[8,8,9])
for sign,scale in [(1,1),(-1,.73)]:
    p=trunk[-1]
    d=ray(.18)*sign
    center=p+scale*(d*.49+Z*.69)
    path=[p,p+scale*(Z*.39+d*.13)]
    for i in range(25):
        a=pi-i*.32
        path.append(center+scale*(d*cos(a)+Z*sin(a))*(.34-.012*i))
    tube('Fiddlehead',path,[scale*(.086-i*.0026) for i in range(len(path))],8,[5,6,10,7,10,6,5,5])
b.ops.object.select_all(action='SELECT')
print('TRIANGLES',sum(len(p.vertices)-2 for o in s.objects for p in o.data.polygons))
b.ops.wm.save_as_mainfile(filepath=os.path.abspath('T7.blend'))
b.ops.export_scene.fbx(filepath=os.path.abspath('T7.fbx'),add_leaf_bones=False)
b.ops.export_scene.gltf(filepath=os.path.abspath('T7.glb'))
s.render.engine='CYCLES'
s.cycles.samples=12
s.cycles.use_denoising=False
s.render.resolution_x=s.render.resolution_y=560
s.render.resolution_percentage=100
s.world=b.data.worlds.new('Sky')
s.world.color=(.65,.72,.8)
b.ops.mesh.primitive_plane_add(size=200)
b.context.object.data.materials.append(mat('e8dbb5'))
b.ops.object.light_add(type='AREA',location=(-3,-4,7))
o=b.context.object
o.data.energy=650
o.data.shape='DISK'
o.data.size=4
o.rotation_euler=(V((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add()
cam=s.camera=b.context.object
cam.data.type='ORTHO'
cam.data.ortho_scale=5.25
for i in range(4):
    delta=ray(-1.45+pi*i/2)*9+Z*4
    cam.location=Z*1.95+delta
    cam.rotation_euler=(-delta).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=os.path.abspath(f'view{i}.png')
    b.ops.render.render(write_still=True)

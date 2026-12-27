"""Run blender -b -t 4 -P ground.py from Ground01."""
import bpy as b, os, random as R, numpy as np
from math import sin,cos,pi
from mathutils import Vector as V
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
R.seed(20)
rng=np.random.default_rng(39)
N=1024
y,x=np.mgrid[-10:10:1024j,-10:10:1024j]
def noise(n):
    u=np.linspace(0,n-1,N)
    i=u.astype(int).clip(0,n-2)
    t=u-i
    t=t*t*(3-2*t)
    g=rng.uniform(-1,1,(n,n))
    h=g[:,i]*(1-t)+g[:,i+1]*t
    return h[i,:]*(1-t[:,None])+h[i+1,:]*t[:,None]
def path(x,y):
    return abs(x-2.05-1.12*np.sin(y*.95+.25))-(1.18+.23*np.cos(y*1.6))
def radius(x,y):
    return np.hypot(x+.8,y-.48)
def mix(a,c,t):
    return a+(c-a)*np.clip(t,0,1)[:,:,None]
large,small,fine=noise(20),noise(90),noise(333)
edge=np.minimum(path(x,y),radius(x,y)-.83)+.34*large+.19*small+.075*fine
grass=mix(np.array([69,113,61]),np.array([183,191,80]),.53+.55*large+.25*small+.16*fine)
grass=mix(grass,np.array([220,200,98]),1-edge*2.4)
sand=mix(np.array([181,117,67]),np.array([255,220,153]),.63+.2*large+.16*small+.12*fine)
rgb=mix(sand,grass,edge*6+.28)
rgb*=np.clip(.58+radius(x,y)*.37,.58,1)[:,:,None]
rgba=np.ones((N,N,4),dtype='f')
rgba[:,:,:3]=np.clip((rgb+rng.normal(0,3,(N,N,1)))/255,0,1)
im=b.data.images.new('Meadow',N,N,alpha=False)
im.pixels.foreach_set(rgba.ravel())
im.filepath_raw=os.path.abspath('meadow.png')
im.file_format='PNG'
im.save()
b.ops.mesh.primitive_plane_add(size=20)
ground=b.context.object
m=b.data.materials.new('Meadow')
m.use_nodes=True
tex=m.node_tree.nodes.new('ShaderNodeTexImage')
tex.image=im
m.node_tree.links.new(tex.outputs['Color'],m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
ground.data.materials.append(m)
Z=V((0,0,1))
def ray(a):return V((cos(a),sin(a),0))
U=R.uniform
colors='426b37 709937 96b837 c2ca41 e3d252 777266 99907c b5ac93 f77537 ffd447 fff6ce 396d50 629e59 b28859 eac681'.split()
verts,faces,indices=[],[],[]
def tri(a,c,d,k):
    i=len(verts)
    verts.extend([a,c,d])
    faces.append((i,i+1,i+2))
    indices.append(k)
def blade(p,a,l,h,w,k):
    d=ray(a)*l
    t=ray(a+pi/2)*w
    if w>.037:
        prev=[p,p,p]
        for j in range(1,6):
            u=j/5
            mid=p+d*u+Z*h*(u+.39*sin(pi*u))
            row=[mid+(t*f-Z*.36*w*abs(f))*sin(pi*u)**.68 for f in (-1,0,1)]
            for z in (0,1):
                if j>1:tri(prev[z],prev[z+1],row[z],k+z)
                if j<5:tri(row[z],prev[z+1],row[z+1],k+z)
            prev=row
        return
    mid=p+d*.42+Z*h*.8
    tip=p+d+Z*h
    for sign in [-1,1]:
        side=mid+t*sign-Z*.32*w
        tri(p,mid,side,k)
        tri(side,mid,tip,k+1)
def tuft(p,size,broad=False):
    for j in range(9 if broad else 6):
        blade(p,j*2.4+U(-.2,.2),size*U(.4,1.1),size*U(.33,1.25),size*(.21 if broad else .105),R.choice([11,1,0] if broad else [0,1,2,3]))
def stone(p,r):
    ring=[p+ray(t*.898)*r*U(.8,1.1)-Z*.018 for t in range(7)]
    top=[p+(q-p)*.67+Z*r*U(.43,.75) for q in ring]
    for i in range(7):
        tri(ring[i-1],ring[i],top[i],5)
        tri(top[i],top[i-1],ring[i-1],6)
        tri(top[i-1],top[i],p+Z*r*.74,7)
for _ in range(9100):
    a,c=U(-9,9),U(-7.3,7.3)
    p=V((a,c,.004))
    dist=min(path(a,c),radius(a,c)-.84)
    if dist>-.07:
        if R.random()<.22 and sin(3*a+c)+sin(5*c-a)>.1:
            tuft(p,U(.055,.19))
        else:
            tri(p,p+V((.04,.04,0)),p+V((U(.05,.12),.024,0)),R.choice([1,2,3]))
    elif R.random()<.4:
        tri(p,p+V((.035,.026,0)),p+V((U(.045,.15),.01,0)),R.choice([13,14,14]))
for a,c,r in [(6,-2,.52),(-6,-3,.73),(-5,4,.6),(4.8,5,.53),(-3,-5,.45),(7,2,.4),(-3,1,.52),(-2,-1.6,.29),(3.7,1.5,.45),(2.8,-2.1,.32),(-3.9,3,.5),(-.2,3.6,.28),(-1.55,.2,.14),(-.12,.75,.16)]:
    p=V((a,c,0))
    stone(p,r)
    for j in range(12):
        q=p+ray(j*2.4)*r*U(.88,1.95)
        if j%3:tuft(q,r*U(.38,.89),True)
        else:stone(q,r*U(.25,.65))
for j in range(48):
    tuft(V((-.8,.48,0))+ray(j*2.4)*U(.56,1.05),U(.07,.23))
for a,c in [(-2.55,.45),(-1.94,-1.18),(.16,1.12),(3.22,1.43),(2.46,-1.92),(-3.42,2.44),(-1.48,-.18)]:
    for j in range(8):
        p=V((a+U(-.26,.26),c+U(-.25,.25),0))
        tuft(p,.15)
        q=p+Z*U(.12,.24)
        tri(p,p+V((.015,0,0)),q,0)
        for k in range(5):
            blade(q,k*1.257,.069,.044,.031,8 if j%3 else 9)
me=b.data.meshes.new('Details')
me.from_pydata(verts,[],faces)
for h in colors:
    m=b.data.materials.new(h)
    m.diffuse_color=tuple((i/255)**2.2 for i in bytes.fromhex(h))+(1,)
    me.materials.append(m)
for f,k in zip(me.polygons,indices):f.material_index=k
s.collection.objects.link(b.data.objects.new('Details',me))
b.ops.import_scene.gltf(filepath=os.path.abspath('../T7v2/T7.glb'))
tree=b.context.selected_objects[0]
tree.scale*=4/tree.dimensions.z
tree.location=V((-.8,.48,0))
s.render.engine='CYCLES'
s.cycles.samples=26
s.cycles.use_denoising=False
s.render.resolution_x=1280
s.render.resolution_y=720
s.render.resolution_percentage=100
s.world=b.data.worlds.new('Sky')
s.world.color=(.67,.75,.86)
b.ops.object.light_add(type='SUN',location=(-4,-4,9))
sun=b.context.object
sun.data.energy=3
sun.data.angle=.3
sun.rotation_euler=(-sun.location).to_track_quat('-Z','Y').to_euler()
b.ops.object.camera_add(location=(0,-10,11.3))
cam=s.camera=b.context.object
cam.data.type='ORTHO'
cam.data.ortho_scale=9.7
cam.rotation_euler=V((0,1,-1)).to_track_quat('-Z','Y').to_euler()
s.render.filepath=os.path.abspath('ground.png')
b.ops.render.render(write_still=True)
for a,c,h,rot in [(-6.1,1.4,.94,.41),(-4.5,-4.8,.81,-.32),(5.97,2.6,1.06,-.58),(6.5,-4.9,.86,.55),(-1.7,5.6,.82,.25)]:
    copy=tree.copy()
    copy.location=V((a,c,0))
    copy.scale*=h
    copy.rotation_euler.z+=rot
    s.collection.objects.link(copy)
# Full ground plane in frame for a landscape 16:9 view at size 5.
cam.data.ortho_scale=10*16/9
cam.location=V((0,-10,10))
s.render.filepath=os.path.abspath('medium.png')
b.ops.render.render(write_still=True)

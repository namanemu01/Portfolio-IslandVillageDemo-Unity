"""Blender 4.3.2, run from T7v2 using blender -b -P build.py."""
import bpy as b, random, os
import numpy as np
from math import sin,cos,pi
from mathutils import Vector as V
b.ops.wm.read_factory_settings(use_empty=True)
random.seed(44)
s=b.context.scene
# Four horizontal strips: bark, shade leaf, sun leaf, bud.
y,x=np.mgrid[0:256,0:512]
x=x/512
y=y/256
wave=np.sin
grain=wave(118*y+33*x)+wave(240*x+5*wave(22*y))
u=2*pi*(x*9+.28*wave(8*y+10*x)+.06*wave(17*y+33*x))
ridge=wave(u)+.38*wave(2*u+.6)+.21*wave(4*u+2*y)
def rgb(base,tint,f):
    return np.array(base)+np.array(tint)*f[:,:,None]
bark=rgb([154,80,43],[46,34,18],ridge*.5+.18*grain+.36*wave(11*x+4*y))
d=abs(2*x-1)
vein=wave(55*y-13*d-4*d*d+.45*wave(11*d))
light=.22*vein+.14*grain+.33*wave(17*y-6*d)+.55*y+.48*(x<.5)-.6*d
light+=1.3*np.exp(-700*d*d)+.53*(d>.94)
atlas=np.vstack([bark,rgb([42,115,72],[30,40,4],light),
                 rgb([107,159,43],[53,40,9],light),rgb([230,66,52],[21,78,14],y+.25*wave(30*x))])
rgba=np.ones((1024,512,4),dtype='f')
rgba[:,:,:3]=np.clip(atlas/255,0,1)
im=b.data.images.new('Canopy',512,1024,alpha=False)
im.pixels.foreach_set(rgba.ravel())
im.filepath_raw=os.path.abspath('canopy.png')
im.file_format='PNG'
im.save()
m=b.data.materials.new('Canopy')
m.use_nodes=True
nodes=m.node_tree.nodes
tex=nodes.new('ShaderNodeTexImage')
tex.image=im
bs=nodes.get('Principled BSDF')
bs.inputs['Roughness'].default_value=.86
m.node_tree.links.new(tex.outputs['Color'],bs.inputs['Base Color'])
Z=V((0,0,1))
def ray(a):return V((cos(a),sin(a),0))
def strip(name,rows,band,wrap=False):
    n=len(rows[0])
    faces=[]
    coords=[]
    for i in range(len(rows)-1):
        for j in range(n if wrap else n-1):
            face=[]
            for l,k in ((i,j),(i,j+1),(i+1,j+1),(i+1,j)):
                face.append(l*n+k%n)
                coords.append((.01+.98*k/(n if wrap else n-1),(band+.024+.952*l/(len(rows)-1))/4))
            faces.append(face)
    me=b.data.meshes.new(name)
    me.from_pydata(sum(rows,[]),[],faces)
    uv=me.uv_layers.new()
    for loop,xy in zip(uv.data,coords):loop.uv=xy
    for p in me.polygons:p.use_smooth=True
    me.materials.append(m)
    s.collection.objects.link(b.data.objects.new(name,me))
def stem(name,path,sizes,n=9,turn=.1,band=0):
    rows=[]
    u=V((0,1,0))
    for i,(p,r) in enumerate(zip(path,sizes)):
        t=(path[min(i+1,len(path)-1)]-path[max(0,i-1)]).normalized()
        if abs(t.dot(u))>.99:u=V((1,0,0))
        u=(u-t*u.dot(t)).normalized()
        w=t.cross(u)
        row=[]
        for j in range(n):
            a=j*2*pi/n+i*turn
            row.append(p+r*(1+.09*sin(6*pi*j/n))*(u*cos(a)+w*sin(a)))
        rows.append(row)
    strip(name,rows,band,True)
path=[V((.18*sin(2.8*z)-.08*sin(4*z),.1*sin(3*z),z)) for z in [0,.16,.35,.6,.9,1.18,1.42,1.7,1.95,2.2,2.45,2.7,2.94]]
stem('Trunk',path,[.54,.42,.36,.31,.28,.27,.25,.23,.21,.2,.175,.15,.09],14,.18)
for j in range(7):
    d=ray(.34+j*.9+random.uniform(-.15,.15))
    w=Z.cross(d)
    L=random.uniform(.76,1.26)
    stem('Root',[path[3]+.12*d,.3*d+Z*.29,.47*d+.1*w+Z*.13,.67*L*d+.19*w+Z*.062,L*d+.12*w+Z*.01],[.17,.21,.145,.082,.008],7)
for j in range(3):
    stem('Flute',[p+ray(j*2.1+z*.32)*(.29-.014*z) for z,p in enumerate(path[:11])],
         [.18,.16,.135,.12,.1,.089,.084,.077,.067,.045,.01],7)
def crown(p,size):
    for j in range(16):
        high=j>9
        a=j*2.4+random.uniform(-.25,.25)
        d=ray(a)
        w=Z.cross(d)
        L=size*random.uniform(.74,1.13)*(.78 if high else 1)
        h=random.uniform(.98,1.3) if high else random.uniform(.35,.94)
        bend=random.uniform(-.24,.24)
        rows=[]
        for i in range(7):
            t=i/6
            mid=p+L*(d*t+Z*(h*t-.91*t*t)+w*bend*t*t)
            width=L*(.005+.196*sin(pi*t)**.64)*(1+.12*sin(14*t+j))
            rows.append([mid+width*(w*x-Z*(abs(x)*.4+x*bend)) for x in [1,0,-1]])
        strip('Leaf',rows,2 if high or j%3==0 else 1)
    for j in range(3):
        d=ray(j*2.1)
        stem('Bud',[p,p+d*.14+Z*.24,p+d*.25+Z*(.34+.07*j)],[.035,.077,.004],7,0,3)
for i,end,size in [(4,(-1.18,-.36,1.8),.94),(5,(1.13,-.14,2.14),1.08),(7,(-1.02,.42,2.37),.95),(8,(1.06,.49,2.43),.72)]:
    p=V(end)
    a=path[i]
    stem('Bough',[a,a.lerp(p,.31)-Z*.08,a.lerp(p,.65)+Z*.05,p-Z*.16,p],[.19,.17,.115,.09,.04])
    crown(p,size)
p=path[-1]
crown(p,1.34)
for sign,scale in [(1,1),(-1,.77)]:
    d=ray(.05)*sign
    center=p+V((0,.22,0))+scale*(d*.54+Z*1.04)
    curl=[p,p+scale*(Z*.42+d*.12)]
    for i in range(28):
        a=pi-i*.28
        curl.append(center+scale*(d*cos(a)+Z*sin(a))*(.35-.011*i))
    stem('Curl',curl,[scale*(.09-i*.0024) for i in range(30)],8,.03,2)
b.ops.object.select_all(action='SELECT')
b.context.view_layer.objects.active=s.objects[0]
b.ops.object.join()
o=b.context.object
o.name='T7'
print('TRIS',sum(len(f.vertices)-2 for f in o.data.polygons),o.dimensions)
b.ops.export_scene.fbx(filepath=os.path.abspath('T7.fbx'),path_mode='COPY',embed_textures=True)
b.ops.export_scene.gltf(filepath=os.path.abspath('T7.glb'))

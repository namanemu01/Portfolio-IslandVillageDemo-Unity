"""Run from Hut02 with blender -b -t 4 -P hut.py"""
from pathlib import Path
import tempfile
from mathutils import Matrix
base=Path.cwd()
source=(base/'../Ground01/ground.py').read_text()
# Reuse the approved terrain and rig without regenerating the original files.
setup,rest=source.split("s.render.filepath=os.path.abspath('ground.png')")
setup=setup.replace("os.path.abspath('meadow.png')","os.path.join(tempfile.gettempdir(),'hut-meadow.png')")
exec(setup)
exec(rest[rest.index('for a,c,h,rot'):rest.index('# Full ground')])
tree.hide_render=True
existing=set(s.objects)
R.seed(88)
mats=[]
for color in '633220 844429 a95c30 c17d42 de9e58 48271e e7c386 985120 c17b28 d49636 e2ab45 f2c360 157c78 229e90 64cbb0 f5d678 a7432d'.split():
    m=b.data.materials.new(color)
    m.diffuse_color=tuple((k/255)**2.2 for k in bytes.fromhex(color))+(1,)
    mats.append(m)
def finish(o,k):
    o.name=stage
    o.data.materials.append(mats[k])
    return o
def box(p,size,k,angle=0):
    b.ops.mesh.primitive_cube_add(size=1,location=p,rotation=(0,angle,0))
    o=b.context.object
    o.scale=size
    return finish(o,k)
def log(a,c,r,k):
    v=V(c)-V(a)
    b.ops.mesh.primitive_cylinder_add(vertices=9,radius=r,depth=v.length,location=V(a)+v*.5)
    o=b.context.object
    o.rotation_euler=v.to_track_quat('Z','Y').to_euler()
    return finish(o,k)
def post(x,y,z):
    log((x,y,0),(x,y,z),.107,2)
    for level in [.38,z-.19,z-.125]:
        log((x,y,level),(x,y,level+.05),.117,6)
stage='01_Deck'
for i in range(16):
    box((0,1.42-i*.24,.43),(3.67+U(-.05,.05),.232,.14),R.choice([2,3,3,4]))
for x in [-1.56,1.56]:
    log((x,-2.24,.28),(x,1.58,.28),.13,0)
for i in range(3):
    box((0,-2.33-i*.245,.36-i*.13),(1.45,.28,.13),3)
stage='02_Frame'
for x in [-1.64,1.64]:
    for y in [-1.14,1.4]:post(x,y,2.77)
    log((x,-1.55,2.64),(x,1.77,2.64),.118,1)
    for a in [-1.49,1.7]:log((x*1.21,a,2.48),(0,a,4.12),.098,1)
    log((x,-2.1,.98),(x,-1.13,.98),.075,2)
    log((x,-2.1,.98),(.84*x/1.64,-2.1,.98),.075,2)
    post(.84*x/1.64,-2.1,1.12)
stage='03_Walls'
for i in range(13):
    x=(i-6)*.25
    for y in [1.4,-1.14]:
        if y<0 and abs(x)<.61:continue
        h=3.5-.78*abs(x)
        box((x,y,.5+h/2),(.247,.12,h),R.choice([0,1,1,2]))
for sign in [-1,1]:
    x=1.635*sign
    for i in range(10):
        y=-.99+i*.25
        if 3<=i<=6:
            box((x,y,.89),(.11,.246,.82),1)
            box((x,y,2.4),(.11,.246,.49),2)
        else:box((x,y,1.58),(.11,.246,2.2),R.choice([0,1,2]))
    for z in [1.28,2.17]:box((x,.135,z),(.21,1.23,.09),3)
    for y in [-.32,.13,.58]:box((x,y,1.71),(.14,.07,.88),2)
    log((sign*.61,-1.22,.5),(sign*.61,-1.22,2.67),.092,3)
log((-1.8,-1.22,2.67),(1.8,-1.22,2.67),.11,2)
stage='04_Thatch'
for side in [-1,1]:
    box((side*.99,.1,3.27),(2.62,3.45,.18),7,side*.675)
    # Tapered bundles, staggered overlap and drooping straw ends.
    v,f,colors=[],[],[]
    for row in range(5):
        for j in range(64):
            y=-1.67+j*.056+U(-.014,.014)
            start=row*.39-.042
            length=U(.56,.76)
            k=R.choice([8,9,9,10,10,11])
            bend=U(-.036,.036)
            for i,(t,w,drop) in enumerate([(0,.049,0),(.68,.045,0),(1,.009,.078)]):
                a=start+length*t
                z=4.39-.8*a-.037*row-drop+U(-.018,.018)
                p=len(v)
                v.extend([(side*a,y+bend*t+q*w,z-.022*abs(q)) for q in (-1,0,1)])
                if i:
                    for q in [0,1]:
                        face=(p+q-3,p+q,p+q+1,p+q-2)
                        f.append(face if side>0 else face[::-1])
                        colors.append(k-1+q)
    me=b.data.meshes.new('Reeds')
    me.from_pydata(v,[],f)
    for m in mats:me.materials.append(m)
    for poly,k in zip(me.polygons,colors):poly.material_index=k
    s.collection.objects.link(b.data.objects.new(stage,me))
log((0,-1.91,4.43),(0,2.02,4.43),.13,2)
for y in [-1.65,-.6,.65,1.73]:
    log((0,y,4.43),(0,y+.115,4.43),.151,6)
stage='05_Porch'
for x in [-1.53,1.53]:post(x,-1.91,2.38)
log((-1.68,-1.91,2.02),(1.68,-1.91,2.02),.065,1)
for i in range(32):
    x=-1.55+i*.1
    z=2.24-.09*(1-x*x/2.56)+.015*sin(i*1.4)
    k=14 if i in (2,29) else 13
    box((x,-1.58,(z+2.62)/2),(.102,1.015,.045),k).rotation_euler.x=.44
    box((x,-2.025,z-.09),(.102,.045,.18),k)
    box((x,-2.05,z-.175),(.102,.03,.037),15)
    if 5<=i<=26:
        y=-1.68+.085*sin(i*.88)
        box((x,y,(z+2.62)/2+.035+(y+1.58)*.47),(.103,.047,.012),6).rotation_euler.x=.44
for i in range(5):
    box((-1.14,-2.19,.777+i*.045),(.45,.044,.047),16 if i!=2 else 6)
box((-1.14,-2.19,.63),(.45,.045,.26),16)
for x in [-1.22,1.22]:
    log((x,-1.47,2.5),(x,-1.47,1.95),.022,0)
    log((x,-1.47,1.74),(x,-1.47,1.98),.11,15)
    for z in [1.71,1.98]:log((x,-1.47,z),(x,-1.47,z+.05),.13,1)
# Bound ridge pole, rolled fabric and woven fruit baskets outside the door.
for y in [-1.75,-.61,.65,1.71]:
    for j in range(3):
        log((0,y+j*.055,4.43),(0,y+j*.055+.041,4.43),.159,6)
colors_green=[]
for h in ["71972d","a5bb41","db9a32"]:
    fruit=b.data.materials.new("Fruit")
    fruit.diffuse_color=tuple((i/255)**2.2 for i in bytes.fromhex(h))+(1,)
    colors_green.append(fruit)
for x,y,z,r in [(-1.19,-2.56,0,.32),(1.32,-2.45,0,.25),(1.14,-1.65,.5,.26)]:
    for j in range(7):
        log((x,y,z+j*r*.155),(x,y,z+(j+1)*r*.155),r*(.78+.035*j),[3,4,3,4,3,4,6][j])
    for j in range(6):
        b.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=r*.36,location=(x+r*.58*cos(j*1.047),y+r*.58*sin(j*1.047),z+r*1.15))
        o=b.context.object
        o.name=stage
        o.data.materials.append(colors_green[j%3])
# Merge each construction layer around one shared ground anchor.
parts=[]
for name in ['01_Deck','02_Frame','03_Walls','04_Thatch','05_Porch']:
    objs=[o for o in s.objects if o not in existing and o.name.startswith(name)]
    b.ops.object.select_all(action='DESELECT')
    for o in objs:o.select_set(True)
    b.context.view_layer.objects.active=objs[0]
    b.ops.object.join()
    o=b.context.object
    b.ops.object.transform_apply(location=True,rotation=True,scale=True)
    parts.append(o)
for o in parts:o.select_set(True)
b.ops.export_scene.gltf(filepath=str(base/'hut.glb'),use_selection=True)
print('HUT TRIS',sum(len(f.vertices)-2 for o in parts for f in o.data.polygons))
for o in parts:
    o.matrix_world=Matrix.Translation((-.8,.48,0))@Matrix.Rotation(.62,4,'Z')@Matrix.Scale(.9,4)
for name,width,height in [('close',13.2,2.12),('medium',10*16/9,0)]:
    cam.data.ortho_scale=width
    cam.location=V((0,-10,10+height))
    s.render.filepath=str(base/(name+'.png'))
    b.ops.render.render(write_still=True)

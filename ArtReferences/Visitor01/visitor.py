"""Run in Visitor01 with Blender 4.3.2 in background mode."""
import bpy as b
from pathlib import Path
from mathutils import Vector as V, Matrix
from math import sin,cos,pi
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
base=Path.cwd()
palette=[]
for h in 'd88952 f6a769 40221c 62321e 24191b f5ab13 fff3c9 777043 535337 824422 bd7136 db963c 245766 82ced1 768690 d4e6dc 963e25'.split():
    m=b.data.materials.new(h)
    m.diffuse_color=tuple((v/255)**2.2 for v in bytes.fromhex(h))+(1,)
    palette.append(m)
group='Tourist'
pieces=[]
def mesh(v,f,k,smooth=True):
    data=b.data.meshes.new(group)
    data.from_pydata(v,[],f)
    data.materials.append(palette[k])
    for p in data.polygons:p.use_smooth=smooth
    o=b.data.objects.new(group,data)
    s.collection.objects.link(o)
    pieces.append(o)
    return o
def rings(rows,k,n=16):
    v=[];f=[]
    for i,(x,y,z,w,d) in enumerate(rows):
        for j in range(n):
            a=j*2*pi/n
            v.append((x+w*cos(a),y+d*sin(a),z))
            if i:
                q=(i-1)*n+j
                r=(i-1)*n+(j+1)%n
                f.append((q,r,r+n,q+n))
    f.extend([tuple(reversed(range(n))),tuple(range(len(v)-n,len(v)))])
    return mesh(v,f,k)
def oval(p,size,k,tilt=0,n=10):
    x,y,z=size
    o=rings([(0,0,z*sin(a),x*cos(a),y*cos(a)) for a in (-1.49,-.85,-.4,0,.4,.85,1.49)],k,n)
    o.location=p
    o.rotation_euler.y=tilt
    return o
def rod(a,c,r,k,r2=None,n=10):
    t=V(c)-V(a)
    o=rings([(0,0,0,r,r),(0,0,t.length,r2 or r,r2 or r)],k,n)
    o.location=a;o.rotation_euler=t.to_track_quat('Z','Y').to_euler()
    return o
def body(rows,k):
    return rings([(0,0,*r) for r in rows],k,20)
body([(.69,.18,.13),(.76,.237,.155),(.94,.227,.15)],7)
body([(.91,.234,.156),(.986,.237,.157)],2)
oval((0,-.156,.947),(.059,.012,.04),11)
body([(.977,.233,.151),(1.03,.259,.177),(1.18,.246,.172),(1.32,.303,.19),(1.406,.297,.154),(1.465,.136,.117)],5)
body([(1.4,.11,.11),(1.595,.115,.11)],0)
for sign in [-1,1]:
    x=.16*sign;y=.035*sign
    rings([(x,y,.12,.067,.065),(x,y,.22,.064,.062),(x,y+.02,.36,.092,.08),(.15*sign,y,.5,.085,.085),(.136*sign,y,.68,.107,.108)],0,12)
    oval((x,y-.051,.044),(.11,.182,.044),2)
    oval((x,y-.047,.099),(.099,.164,.061),1)
    for d in [-.121,-.032]:
        oval((x,y+d,.119),(.109,.033,.048),9)
    rod((x,y,.135),(x,y,.18),.079,9)
    rings([(.154*sign,y,.527,.124,.121),(.153*sign,y,.68,.129,.136),(.119*sign,0,.842,.126,.145)],7)
    rod((.154*sign,y,.521),(.154*sign,y,.563),.131,8)
    oval((sign*.258,y-.028,.692),(.039,.091,.096),8)
    oval((sign*.27,y-.03,.747),(.041,.091,.033),7)
    shoulder=(.251*sign,0,1.337)
    elbow=(.387*sign,.012,1.105)
    wrist=(-.445,-.14,.884) if sign<0 else (.291,-.145,.968)
    rod(shoulder,elbow,.093,0,.078)
    oval(elbow,(.08,.08,.081),0)
    rod(elbow,wrist,.085,1,.055)
    oval(wrist,(.071,.074,.093),1)
    oval((wrist[0]-.02*sign,wrist[1]-.055,wrist[2]+.007),(.039,.04,.053),1)
    oval(shoulder,(.107,.123,.112),5)
    rod(shoulder,(.345*sign,0,1.197),.113,5,.12)
    mesh([(.055*sign,-.196,1.29),(.183*sign,-.166,1.36),(.119*sign,-.13,1.46),(.025*sign,-.178,1.365)],[(0,1,2,3)],11)
    for xx,zz in [(.105,1.11),(.181,1.255),(.31,1.29)]:
        yy= -.164 if xx<.15 else (-.143 if xx<.25 else -.115)
        for j in range(5):
            a=j*1.257
            oval((sign*xx+.026*sin(a),yy,zz+.026*cos(a)),(.014,.009,.023),6,a,6)
for z in [1.04,1.16,1.28]:oval((0,-.179,z),(.012,.01,.012),6)
# Face, hair and goggles
start=len(pieces)
body([(1.55,.093,.108),(1.62,.176,.17),(1.73,.21,.2),(1.87,.214,.199),(1.98,.147,.146),(2,.07,.08)],1)
oval((0,-.043,1.619),(.187,.17,.11),2,n=18)
oval((0,-.207,1.634),(.087,.016,.03),4)
oval((0,-.216,1.644),(.071,.012,.016),6)
for i in [-1,1]:
    oval((i*.211,0,1.746),(.051,.038,.069),0)
    oval((i*.076,-.183,1.775),(.045,.02,.048),6)
    oval((i*.072,-.201,1.776),(.024,.011,.034),4)
    oval((i*.072-.006,-.211,1.79),(.008,.005,.009),6)
    oval((i*.083,-.186,1.842),(.066,.017,.016),2,.16*i)
    oval((i*.057,-.209,1.684),(.075,.033,.032),3,.21*i)
    oval((i*.177,-.075,1.672),(.03,.051,.078),2,.35*i)
oval((0,-.205,1.726),(.053,.052,.044),0)
oval((0,.042,1.9),(.233,.22,.153),2,n=16)
for j in range(12):
    a=j*pi/6
    oval((.176*cos(a),.033+.14*sin(a),1.906-.033*cos(j*2)),(.079,.084,.102),3 if j%4==1 else 2,.42)
for j in range(5):
    oval((.064*(j-2),-.055,2.018-.014*abs(j-2)),(.058,.102,.085),3 if j==2 else 2,.57)
rod((-.156,-.189,1.961),(.156,-.189,1.961),.021,9)
for i in [-1,1]:
    for yy,r,k in [(-.164,.093,9),(-.187,.081,11),(-.205,.064,12)]:
        oval((i*.093,yy,1.966),(r,.032,r),k,n=14)
    oval((i*.093-.017,-.235,1.986),(.031,.004,.009),13,-.53)
    rod((i*.158,-.164,1.96),(i*.233,.02,1.884),.029,9)
pivot=V((0,0,1.57))
for obj in pieces[start:]:
    b.context.view_layer.update()
    obj.matrix_world=Matrix.Translation(pivot)@Matrix.Rotation(-.12,4,'X')@Matrix.Translation(-pivot)@obj.matrix_world
group='Axe'
rod((-.46,.158,.96),(-.425,-.589,.761),.03,9,.038)
rod((-.459,.116,.95),(-.445,-.07,.903),.034,10)
for x,z,k in [(.0,.0,14),(.0,-.173,15)]:
    top=.846+z
    bot=.673 if k==14 else .623
    w=.068 if k==14 else .141
    d=.141 if k==14 else .148
    mesh([(-.43+a*t,-.51+h*l,r) for r,t,l in [(top,.038,w),(bot,.038 if k==14 else .008,d)] for a,h in [(1,1),(1,-1),(-1,-1),(-1,1)]],[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],k,False)
parts=[]
for name in ['Tourist','Axe']:
    b.ops.object.select_all(action='DESELECT')
    selected=[o for o in pieces if o.name.startswith(name)]
    for o in selected:o.select_set(True)
    b.context.view_layer.objects.active=selected[0]
    b.ops.object.join()
    b.ops.object.transform_apply(location=True,rotation=True,scale=True)
    parts.append(selected[0])
    pieces=list(s.objects)
b.ops.object.select_all(action='SELECT')
b.ops.export_scene.gltf(filepath=str(base/'visitor.glb'))

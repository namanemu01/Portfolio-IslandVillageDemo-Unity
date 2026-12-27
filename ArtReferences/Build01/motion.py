"""Blender background render. Animated vertices in the local axes of each group."""
import bpy as b, os, tempfile, math, random
from mathutils import Matrix,Vector
from pathlib import Path
base=Path.cwd()
exec((base/'../Hut02/hut.py').read_text().split('existing=set')[0])
cam.data.ortho_scale=14.1
cam.location=V((-.58,-10,11.93))
s.render.resolution_x=960
s.render.resolution_y=540
s.cycles.samples=3
s.cycles.use_adaptive_sampling=False
s.cycles.use_animated_seed=False
s.render.image_settings.file_format='BMP'
s.render.image_settings.color_mode='RGB'
s.render.use_persistent_data=True
b.ops.object.select_all(action='DESELECT')
b.ops.import_scene.gltf(filepath=str(base/'../Hut02/hut.glb'))
parts=sorted(b.context.selected_objects,key=lambda o:o.name)
assert len(parts)==5
groups=[]
for idx,o in enumerate(parts):
    o.matrix_world=Matrix.Translation((-.8,.48,0))@Matrix.Rotation(.62,4,'Z')@Matrix.Scale(.9,4)@o.matrix_world
    verts=o.data.vertices
    # Connected elements move as units, even if material seams split vertices.
    positions={}
    for v in verts: positions.setdefault(tuple(round(k,4) for k in v.co),[]).append(v.index)
    links=[set() for v in verts]
    for edge in o.data.edges:
        i,j=edge.vertices
        links[i].add(j);links[j].add(i)
    for same in positions.values():
        for j in same:links[same[0]].add(j);links[j].add(same[0])
    unseen=set(range(len(verts)))
    zones=[]
    while unseen:
        ids=[unseen.pop()]
        for v in ids:
            add=links[v]&unseen
            ids.extend(sorted(add));unseen.difference_update(add)
        pts=[verts[k].co.copy() for k in ids]
        mid=sum(pts,V())/len(pts)
        x,y,z=mid
        delay=[(1.55-y)/4.6,z/3.9,(x+2)/4, (z-1.8)/2.7,1-z/3][idx]
        zones.append((list(zip(ids,pts)),mid,max(0,min(1,delay))))
    groups.append((o,zones))
    print(o.name,len(zones),flush=True)
out=Path(os.environ['FRAME_DIR'])
for frame in range(61):
    for i,(o,zones) in enumerate(groups):
        t=frame-12*i
        o.hide_render=t<=0
        if t<=0 or t>12:continue
        for pts,mid,delay in zones:
            u=max(0,min(1,(t-delay*6)/6))
            rise=.34*(1-u)**2
            size=1-(1-u)**3
            for j,p in pts:
                o.data.vertices[j].co=mid+(p-mid)*size+Z*rise
        o.data.update()
    s.render.filepath=str(out/f'{frame:03}.bmp')
    b.ops.render.render(write_still=True)

"""Prepare disposable Unity copy. Only reads the baked, untransformed Hut02 GLB."""
import json, shutil, struct, tempfile
from pathlib import Path

root = Path(__file__).resolve().parents[1]
import sys
export = "--export" in sys.argv
if not export:
    out = Path(tempfile.mkdtemp(prefix="HutStudy-", dir=root/"Logs"))
    for folder in ("Assets","Packages","ProjectSettings"):
        shutil.copytree(root/folder,out/folder)
    study = out/"Assets/Study"
    study.mkdir()
    for source in ("T7v2/T7.fbx","T7v2/canopy.png","Ground01/meadow.png"):
        shutil.copy(root/"ArtReferences"/source,study)
with (root/"ArtReferences/Hut02/hut.glb").open("rb") as f:
    f.seek(12)
    size, tag = struct.unpack("<I4s",f.read(8))
    doc = json.loads(f.read(size))
    size, tag = struct.unpack("<I4s",f.read(8))
    buf = f.read(size)

def values(index, width):
    a = doc["accessors"][index]
    v = doc["bufferViews"][a["bufferView"]]
    fmt = struct.Struct("<"+{5126:"f",5123:"H",5125:"I"}[a["componentType"]]*width)
    start = v.get("byteOffset",0)+a.get("byteOffset",0)
    for i in range(a["count"]):
        yield fmt.unpack_from(buf,start+i*v.get("byteStride",fmt.size))

target = root/"Assets/Resources/Hut02.hut" if export else out/"hut.bin"
with target.open("wb") as f:
    for node in doc["nodes"]:
        assert set(node)=={"name","mesh"}
        for p in doc["meshes"][node["mesh"]]["primitives"]:
            rgb = doc["materials"][p["material"]]["pbrMetallicRoughness"]["baseColorFactor"][:3]
            verts = list(values(p["attributes"]["POSITION"],3))
            indices = list(values(p["indices"],1))
            f.write(struct.pack("<i3fii",node["mesh"],*rgb,len(verts),len(indices)))
            for x,y,z in verts:
                f.write(struct.pack("<3f",x,y,-z))
            for i, in indices:
                f.write(struct.pack("<i",i))
if export:
    sys.exit(0)
template = (root/"Tests/TreeStudy.cs").read_text()
code = template.split("            Physics.SyncTransforms();")[0].replace("TreeStudy","HutStudy").replace("treeStudy","hutStudy")
code += (root/"Tests/HutCapture.cs.txt").read_text()
(out/"Assets/Editor/HutStudy.cs").write_text(code)
print(out)

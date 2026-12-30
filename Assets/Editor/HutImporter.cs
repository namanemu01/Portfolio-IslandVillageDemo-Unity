using System.IO;
using UnityEngine;
using UnityEditor.AssetImporters;

// Offline conversion of the five baked Hut02 groups. No runtime GLB parser.
[ScriptedImporter(1, "hut")]
public sealed class HutImporter : ScriptedImporter
{
    public override void OnImportAsset(AssetImportContext ctx)
    {
        var root = new GameObject("Hut02");
        ctx.AddObjectToAsset("root",root);
        ctx.SetMainObject(root);
        var names = new[]{"Deck","Frame","Walls","Thatch","Porch"};
        foreach (var name in names) new GameObject(name).transform.SetParent(root.transform,false);
        using var r = new BinaryReader(File.OpenRead(ctx.assetPath));
        int index=0;
        while (r.BaseStream.Position < r.BaseStream.Length)
        {
            var group=root.transform.GetChild(r.ReadInt32());
            var color=new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()).gamma;
            var vertices=new Vector3[r.ReadInt32()];
            var indices=new int[r.ReadInt32()];
            for(int i=0;i<vertices.Length;i++)
                vertices[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
            for(int i=indices.Length-1;i>=0;i--) indices[i]=r.ReadInt32();
            var mesh=new Mesh {name="Mesh"+index, vertices=vertices, triangles=indices};
            mesh.RecalculateNormals();
            var mat=new Material(Shader.Find("Standard")){name="Paint"+index,color=color};
            mat.SetFloat("_Glossiness",0);
            ctx.AddObjectToAsset(mesh.name,mesh);
            ctx.AddObjectToAsset(mat.name,mat);
            var part=new GameObject("Part"+index++);
            part.transform.SetParent(group,false);
            part.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        foreach(Transform group in root.transform)
            if(group.childCount==0) throw new InvalidDataException("Empty hut group");
    }
}

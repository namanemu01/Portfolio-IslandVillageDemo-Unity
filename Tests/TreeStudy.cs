using UnityEditor;
using UnityEngine;
using System.IO;

// For a disposable project copy only. The runtime collider and logic root stay intact.
[InitializeOnLoad]
static class TreeStudy
{
    static TreeStudy()
    {
        if (SessionState.GetBool("treeStudy", false)) EditorApplication.update += Capture;
    }

    public static void Run()
    {
        EditorApplication.ExecuteMenuItem("Island/Open Camp");
        SessionState.SetBool("treeStudy",true);
        EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
    }

    static Material Paint(string name)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Study/" + name + ".png");
        if (!texture) throw new System.Exception(name);
        var material = new Material(Shader.Find("Standard")) { mainTexture = texture };
        material.SetFloat("_Glossiness",0);
        return material;
    }

    static void Capture()
    {
        if (!EditorApplication.isPlaying || Time.frameCount < 5) return;
        EditorApplication.update -= Capture;
        try
        {
            var camp=Object.FindFirstObjectByType<Camp>();
            var camera=camp.GetComponentInChildren<Camera>();
            var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Study/T7.fbx");
            var leaf=Paint("canopy");
            var ground=Paint("meadow");
            var meadow=GameObject.CreatePrimitive(PrimitiveType.Plane);
            meadow.GetComponent<Collider>().enabled=false;
            meadow.transform.localScale=Vector3.one*.9f;
            meadow.transform.rotation=Quaternion.Euler(0,180,0);
            meadow.GetComponent<Renderer>().sharedMaterial=ground;
            camp.transform.Find("Ground").GetComponent<Renderer>().enabled=false;
            var light=Object.FindFirstObjectByType<Light>();
            light.intensity=.75f;
            light.shadows=LightShadows.Soft;
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowDistance=40;
            RenderSettings.ambientLight=Color.gray*.65f;
            foreach(var id in new[]{"T7","T8","T9"})
            {
                var root=camp.transform.Find(id);
                foreach(var part in root.GetComponentsInChildren<Renderer>()) part.enabled=false;
                var visual=Object.Instantiate(model);
                var renderer=visual.GetComponentInChildren<MeshRenderer>();
                renderer.sharedMaterial=leaf;
                visual.transform.localScale *= 2f/renderer.bounds.size.y;
                visual.transform.position = new Vector3(root.position.x,-renderer.bounds.min.y,root.position.z);
                visual.transform.SetParent(root,true);
                Debug.Log($"STUDY {id} height {renderer.bounds.size.y} tris {renderer.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3}");
            }
            Physics.SyncTransforms();
            camera.targetTexture=new RenderTexture(1280,720,24);
            var frame=new Texture2D(1280,720,TextureFormat.RGB24,false);
            foreach(int size in new[]{5,7,3})
            {
                camera.orthographicSize=size;
                if(size==3)camera.transform.parent.position=new Vector3(1,0,1.7f);
                camera.Render();
                RenderTexture.active=camera.targetTexture;
                frame.ReadPixels(new Rect(0,0,1280,720),0,0);
                File.WriteAllBytes("Logs/tree-"+size+".png",frame.EncodeToPNG());
                if(size!=5)continue;
                foreach(var id in new[]{"T7","T8","T9"})
                {
                    var point=camera.WorldToScreenPoint(camp.PickPoint(id));
                    camp.Select(point);
                    if(camp.Axe.width==0 || Mathf.Abs(camp.Axe.center.x-point.x)>1)
                        throw new System.Exception("Pick failed "+id);
                    Debug.Log("STUDY picked "+id);
                }
            }
            RenderTexture.active=null;
            camera.targetTexture=null;
            EditorApplication.Exit(0);
        }
        catch(System.Exception e) {Debug.LogException(e); EditorApplication.Exit(1);}
    }
}

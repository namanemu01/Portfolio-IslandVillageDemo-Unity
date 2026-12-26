using UnityEngine;
using System.Collections;

public sealed class Camp : MonoBehaviour
{
    Camera view;
    Transform pivot, worker;
    readonly Transform[] trees = new Transform[2];
    readonly int[] cuts = new int[2];
    int selected = -1, wood;
    bool busy;
    Material bark, leaf;

    static Material Paint(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var color);
        return new Material(Shader.Find("Standard")) { color = color };
    }

    Transform Shape(string label, PrimitiveType type, Vector3 at, Vector3 size, Material paint)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = label;
        obj.transform.SetParent(transform);
        obj.transform.position = at;
        obj.transform.localScale = size;
        obj.GetComponent<Renderer>().sharedMaterial = paint;
        return obj.transform;
    }

    void Start()
    {
        pivot = new GameObject("CameraPivot").transform;
        pivot.SetParent(transform);
        view = new GameObject("Main Camera").AddComponent<Camera>();
        view.transform.SetParent(pivot);
        view.transform.localPosition = new Vector3(0,10,-10);
        view.transform.localRotation = Quaternion.Euler(45,0,0);
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new Color(.17f,.58f,.65f);
        view.orthographic = true;
        view.orthographicSize = 5;
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(55,-35,0);
        sun.intensity = 1.25f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.gray;

        bark = Paint("935D3F");
        leaf = Paint("299663");
        Shape("Ground", PrimitiveType.Cube, new Vector3(0,-.1f,0), new Vector3(9,.2f,9), Paint("ABC969"));
        Shape("Fire", PrimitiveType.Sphere, new Vector3(0,.4f,0), Vector3.one*.8f, Paint("FF832D"));
        var straw = Paint("F2CD81");
        foreach (int z in new[]{-1,1})
            Shape("Mat", PrimitiveType.Cube, new Vector3(-2,.05f,z), new Vector3(.8f,.1f,1.6f), straw);
        Shape("Rock", PrimitiveType.Cube, new Vector3(1,.4f,1), new Vector3(.9f,.8f,.9f), Paint("758598"));
        worker = Shape("Tourist", PrimitiveType.Capsule, new Vector3(-2,.6f,-1), Vector3.one*.5f, Paint("FFCE36"));
        Tree(0,2,2);
        Tree(1,3,-1);
        gameObject.AddComponent<CampInput>().Init(this, view, pivot);
    }

    void Tree(int index, int x, int z)
    {
        var trunk = Shape("T"+(7+index), PrimitiveType.Cylinder, new Vector3(x,.6f,z),
            new Vector3(.4f,.6f,.4f), bark);
        var crown = Shape("Crown", PrimitiveType.Sphere, new Vector3(x,1.55f,z), Vector3.one*1.45f, leaf);
        crown.SetParent(trunk,true);
        trees[index] = trunk;
    }

    public void Select(Vector2 screen)
    {
        selected = -1;
        if (busy || !Physics.Raycast(view.ScreenPointToRay(screen), out var hit)) return;
        for (int i=0; i<trees.Length; i++)
            if (trees[i] && hit.transform.IsChildOf(trees[i])) selected = i;
    }

    public Rect Axe
    {
        get
        {
            if (selected < 0) return Rect.zero;
            var p = view.WorldToScreenPoint(trees[selected].position + Vector3.up*1.7f);
            float s = Mathf.Clamp(Screen.height*.1f,48,112);
            return new Rect(p.x-s/2, Mathf.Max(0,Screen.height-p.y-s),s,s);
        }
    }

    public void Confirm()
    {
        if (selected < 0 || busy) return;
        int target = selected;
        selected = -1;
        busy = true;
        StartCoroutine(Harvest(target));
    }

    // Fixed clear lanes for this test layout only.
    IEnumerator Harvest(int i)
    {
        Vector3 end = trees[i].position + Vector3.left;
        Vector3 corner = new Vector3(-1,.6f,worker.position.z);
        foreach (var point in new[]{corner, new Vector3(-1,.6f,end.z), end})
        {
            while (worker.position != point)
            {
                worker.position = Vector3.MoveTowards(worker.position,point,3*Time.deltaTime);
                yield return null;
            }
        }
        yield return new WaitForSeconds(1);
        wood += 3;
        if (++cuts[i] == 5) trees[i].gameObject.SetActive(false);
        busy = false;
    }

    void OnGUI()
    {
        GUI.Box(new Rect(8,8,215,32), $"Wood {wood}    T7 {cuts[0]}/5    T8 {cuts[1]}/5");
        if (busy) GUI.Box(new Rect(8,44,105,32),"Working...");
        if (selected < 0) return;
        Rect r = Axe;
        GUI.Box(r,"");
        var matrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(35,r.center);
        GUI.color = new Color(.92f,.61f,.28f);
        GUI.DrawTexture(new Rect(r.x+r.width*.45f,r.y+r.height*.14f,r.width*.1f,r.height*.74f),Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(r.x+r.width*.24f,r.y+r.height*.18f,r.width*.53f,r.height*.27f),Texture2D.whiteTexture);
        GUI.matrix = matrix;
    }
}

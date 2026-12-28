using Island.Domain.Gathering;
using UnityEngine;
using System.Collections;

public sealed class Camp : MonoBehaviour
{
    Camera view;
    Transform pivot;
    readonly Transform[] trees = new Transform[3];
    readonly HarvestRules harvest = new HarvestRules(ResourceIds.Length);
    int selected = -1;
    readonly CampGrid grid = new CampGrid();
    readonly Transform[] workers = new Transform[2];
    readonly int[] jobs = { -1, -1 };
    string notice;
    float until;

    static readonly string[] ResourceIds = { "T7", "T8", "T9" };
    readonly Vector3[] localPickPoints = new Vector3[ResourceIds.Length];

    public int Wood => harvest.Wood;
    public string LastNotice => notice;
    public string TargetOf(int worker) => jobs[worker] < 0 ? null : ResourceIds[jobs[worker]];

    public bool IsResourceActive(string id)
    {
        int index = System.Array.IndexOf(ResourceIds, id);
        return index >= 0 && trees[index] && trees[index].gameObject.activeInHierarchy;
    }

    public Vector3 PickPoint(string id)
    {
        if (!IsResourceActive(id))
            throw new System.ArgumentException("Missing or inactive resource: " + id);
        int index = System.Array.IndexOf(ResourceIds, id);
        return trees[index].TransformPoint(localPickPoints[index]);
    }

#if UNITY_EDITOR
    public void SetBlockedForTest(Vector2Int cell, bool blocked) => grid.SetBlocked(cell, blocked);
#endif

    void Notify(string message)
    {
        notice = message;
        until = Time.time + 2;
    }
    Material bark, leaf;

    static Material Paint(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var color);
        return new Material(Resources.Load<Material>("CampPaint")) { color = color };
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
        workers[0] = Shape("Tourist 1", PrimitiveType.Capsule, new Vector3(-2,.6f,-1), Vector3.one*.5f, Paint("FFCE36"));
        workers[1] = Shape("Tourist 2", PrimitiveType.Capsule, new Vector3(-2,.6f,1), Vector3.one*.5f, Paint("486CDA"));
        grid.SetBlocked(Vector2Int.zero, true);
        grid.SetBlocked(Vector2Int.one, true);
        Tree(0,2,2);
        Tree(2,-3,3);
        Tree(1,3,-1);
        gameObject.AddComponent<CampInput>().Init(this, view, pivot);
    }

    void Tree(int index, int x, int z)
    {
        var trunk = Shape(ResourceIds[index], PrimitiveType.Cylinder, new Vector3(x,.6f,z),
            new Vector3(.4f,.6f,.4f), bark);
        var crown = Shape("Crown", PrimitiveType.Sphere, new Vector3(x,1.55f,z), Vector3.one*1.45f, leaf);
        crown.SetParent(trunk,true);
        // Keep the pick position relative to the root, independent of visual child names.
        localPickPoints[index] = trunk.InverseTransformPoint(crown.position);
        trees[index] = trunk;
        grid.SetBlocked(new Vector2Int(x,z), true);
    }

    public void Select(Vector2 screen)
    {
        selected = -1;
        if (!Physics.Raycast(view.ScreenPointToRay(screen), out var hit)) return;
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
            // Keep the bottom center on the tree. The viewport clips any overflow.
            return new Rect(p.x-s/2, Screen.height-p.y-s, s, s);
        }
    }

    static Vector2Int Cell(Transform item) =>
        new Vector2Int(Mathf.RoundToInt(item.position.x), Mathf.RoundToInt(item.position.z));

    public void Confirm()
    {
        int target = selected;
        selected = -1;
        if (target < 0 || !harvest.Occupied(target)) return;
        if (harvest.Active(target) != 0)
        {
            Notify("Already assigned");
            return;
        }

        int best = -1, distance = int.MaxValue;
        for (int i = 0; i < workers.Length; i++)
        {
            if (jobs[i] >= 0) continue;
            var route = grid.Route(Cell(workers[i]), Cell(trees[target]));
            if (route == null || route.Count >= distance) continue;
            best = i;
            distance = route.Count;
        }
        if (best < 0)
        {
            Notify(System.Array.IndexOf(jobs, -1) < 0
                ? "Both busy. Try again later or house more tourists." : "No path");
            return;
        }
        long job = harvest.Begin(target);
        if (job == 0) return;
        until = 0;
        jobs[best] = target;
        StartCoroutine(Harvest(best, target, job));
    }

    IEnumerator Harvest(int id, int target, long job)
    {
        var worker = workers[id];
        var tree = Cell(trees[target]);
        // Recheck at cell boundaries so a blocked route never keeps a job locked.
        while (true)
        {
            var path = grid.Route(Cell(worker), tree);
            if (path == null)
            {
                if (!harvest.Cancel(target, job)) yield break;
                jobs[id] = -1;
                Notify("Route blocked. Job cancelled.");
                yield break;
            }
            if (path.Count == 0) break;
            var point = new Vector3(path[0].x, .6f, path[0].y);
            while (worker.position != point)
            {
                worker.position = Vector3.MoveTowards(worker.position, point, 3 * Time.deltaTime);
                yield return null;
            }
        }
        yield return new WaitForSeconds(2);
        if (!harvest.Finish(target, job)) yield break;
        if (!harvest.Occupied(target))
        {
            trees[target].gameObject.SetActive(false);
            grid.SetBlocked(tree, false);
            if (selected == target) selected = -1;
        }
        jobs[id] = -1;
    }

    void OnGUI()
    {
        GUI.Box(new Rect(8,8,285,30), $"Wood {Wood}    T7 {harvest.Cuts(0)}/{HarvestRules.MaxCuts}    T8 {harvest.Cuts(1)}/{HarvestRules.MaxCuts}    T9 {harvest.Cuts(2)}/{HarvestRules.MaxCuts}");
        string Status(int id) => TargetOf(id) ?? "Idle";
        GUI.Box(new Rect(8,40,200,28), $"Yellow: {Status(0)}     Blue: {Status(1)}");
        if (Time.time < until) GUI.Box(new Rect(8,72,340,30), notice);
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

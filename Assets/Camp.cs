using Island.Domain.Gathering;
using UnityEngine;
using System.Collections;

public sealed class Camp : MonoBehaviour
{
    Camera view;
    Transform pivot;
    Transform[] trees;
    HarvestRules harvest;
    const int StepMs = 333;
    static long NowMs() => System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    int selected = -1;
    readonly CampGrid grid = new CampGrid();
    readonly Transform[] workers = new Transform[2];
    readonly string[] workerIds = { "R1", "R2" };
    string notice;
    float until;

    string[] resourceIds;
    Vector3[] localPickPoints;

    public int Wood => harvest.Wood;
    public string LastNotice => notice;
    public string TargetOf(int worker) => harvest.TargetOf(workerIds[worker]);

    public bool IsResourceActive(string id)
    {
        int index = System.Array.IndexOf(resourceIds, id);
        return index >= 0 && trees[index] && trees[index].gameObject.activeInHierarchy;
    }

    public Vector3 PickPoint(string id)
    {
        if (!IsResourceActive(id))
            throw new System.ArgumentException("Missing or inactive resource: " + id);
        int index = System.Array.IndexOf(resourceIds, id);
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
        var map = JsonUtility.FromJson<HarvestMap>(Resources.Load<TextAsset>("CampTrees").text);
        harvest = new HarvestRules(map, NowMs);
        foreach (var node in map.nodes)
        {
            if (node.x < -4 || node.x > 4 || node.z < -4 || node.z > 4 ||
                (node.x == 0 && node.z == 0) || (node.x == 1 && node.z == 1) ||
                (node.x == -2 && Mathf.Abs(node.z) == 1))
                throw new System.ArgumentException("Invalid camp cell for " + node.id);
        }
        resourceIds = System.Array.ConvertAll(map.nodes, node => node.id);
        trees = new Transform[resourceIds.Length];
        localPickPoints = new Vector3[resourceIds.Length];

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
        for (int i = 0; i < map.nodes.Length; i++) Tree(i, map.nodes[i].x, map.nodes[i].z);
        gameObject.AddComponent<CampInput>().Init(this, view, pivot);
    }

    void Tree(int index, int x, int z)
    {
        var trunk = Shape(resourceIds[index], PrimitiveType.Cylinder, new Vector3(x,.6f,z),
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
        if (target < 0) return;
        string key = resourceIds[target];
        if (!harvest.Occupied(key)) return;
        if (harvest.Read(key).job != 0)
        {
            Notify("Already assigned");
            return;
        }

        int best = -1, distance = int.MaxValue;
        System.Collections.Generic.List<Vector2Int> bestRoute = null;
        for (int i = 0; i < workers.Length; i++)
        {
            if (TargetOf(i) != null) continue;
            var route = grid.Route(Cell(workers[i]), Cell(trees[target]));
            if (route == null || route.Count >= distance) continue;
            bestRoute = route;
            best = i;
            distance = route.Count;
        }
        if (best < 0)
        {
            Notify(System.Array.TrueForAll(workerIds, id => harvest.TargetOf(id) != null)
                ? "Both busy. Try again later or house more tourists." : "No path");
            return;
        }
        long job = harvest.Begin(key, workerIds[best], distance * StepMs);
        if (job == 0) return;
        until = 0;
        StartCoroutine(Harvest(best, target, job, bestRoute));
    }

    IEnumerator Harvest(int id, int target, long job, System.Collections.Generic.List<Vector2Int> path)
    {
        var worker = workers[id];
        var tree = Cell(trees[target]);
        string key = resourceIds[target];
        // Anchor each step to the planned timeline so late frames do not restart work.
        while (path.Count > 0)
        {
            var point = new Vector3(path[0].x, .6f, path[0].y);
            var start = worker.position;
            long arrival = harvest.Read(key).arrivalMs;
            long stepStart = arrival - path.Count * StepMs;
            while (NowMs() < stepStart + StepMs)
            {
                worker.position = Vector3.Lerp(start, point, (NowMs() - stepStart) / (float)StepMs);
                yield return null;
            }
            worker.position = point;
            var remaining = grid.Route(path[0], tree);
            if (remaining == null)
            {
                if (harvest.Cancel(key, job)) Notify("Route blocked. Job cancelled.");
                yield break;
            }
            long revised = stepStart + (remaining.Count + 1) * StepMs;
            path = remaining;
            if (revised != arrival && !harvest.Reroute(key, job, revised)) yield break;
        }
        while (!harvest.Finish(key, job))
        {
            if (harvest.Read(key).job != job) yield break;
            yield return null;
        }
        if (!harvest.Occupied(key))
        {
            trees[target].gameObject.SetActive(false);
            grid.SetBlocked(tree, false);
            if (selected == target) selected = -1;
        }
    }

    void OnGUI()
    {
        string resources = $"Wood {Wood}";
        foreach (string key in resourceIds)
        {
            var state = harvest.Read(key);
            resources += $"    {key} {state.cuts}/{state.limit}";
        }
        GUI.Box(new Rect(8,8,Mathf.Max(285, 80 + 68 * resourceIds.Length),30), resources);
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

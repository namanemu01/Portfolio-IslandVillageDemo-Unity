using Island.Domain.Gathering;
using Island.Domain.Housing;
using UnityEngine;

public sealed partial class Camp : MonoBehaviour
{
    Camera view;
    Transform pivot;
    Transform[] trees;
    HarvestRules harvest;
    const int StepMs = 333;
    static long NowMs()
    {
#if CAMP_SAVE_PROBE
        if (ProbeTime>0) return ProbeTime;
#endif
        return System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }
    int selected = -1;
    readonly CampGrid grid = new CampGrid();
    Transform[] workers = new Transform[2];
    string[] workerIds = { "R1", "R2" };
    string notice;
    float until;
    float gainUntil;
    AudioSource pickup;
    double nextPickup;

    void PlayPickup()
    {
        if (Application.isBatchMode || AudioListener.volume <= 0 || AudioListener.pause) return;
        if (pickup && (pickup.isPlaying || AudioSettings.dspTime < nextPickup)) return;
        if (!pickup)
        {
            if (!FindFirstObjectByType<AudioListener>()) view.gameObject.AddComponent<AudioListener>();
            pickup = gameObject.AddComponent<AudioSource>();
            pickup.playOnAwake = false;
            pickup.spatialBlend = 0;
            // One reusable, short wooden tap for online harvests.
            var samples = new float[4410];
            for (int i=0;i<samples.Length;i++)
            {
                float t = i/44100f;
                samples[i] = .1f*Mathf.Min(1,t*1000)*Mathf.Exp(-64*t)*
                    Mathf.Sin(2*Mathf.PI*(540-1400*t)*t);
            }
            pickup.clip = AudioClip.Create("Harvest tap", samples.Length,1,44100,false);
            pickup.clip.SetData(samples,0);
        }
        nextPickup = AudioSettings.dspTime + .15;
        pickup.Play();
    }

    void OnDestroy()
    {
        if (pickup && pickup.clip) Destroy(pickup.clip);
    }
    int gainedWood, gainedStone, gainedGrass;
    string gain;
    public string VisibleGain => Time.time < gainUntil ? gain : "";

    void RecordGain(int wood, int stone, int grass)
    {
        if (Time.time >= gainUntil) gainedWood = gainedStone = gainedGrass = 0;
        gainedWood += wood;
        gainedStone += stone;
        gainedGrass += grass;
        gain = "";
        if (gainedWood > 0) gain += $"Wood +{gainedWood}  ";
        if (gainedStone > 0) gain += $"Stone +{gainedStone}  ";
        if (gainedGrass > 0) gain += $"Grass +{gainedGrass}";
        gain = gain.TrimEnd();
        gainUntil = Time.time + 2;
        PlayPickup();
    }

    string[] resourceIds;
    Vector3[] localPickPoints;

    [System.Serializable]
    public sealed class HutPlan
    {
        public int x, z, width, depth, doorOffset, wood, durationMs;
        public RectInt Plot => new RectInt(x,z,width,depth);
        public Vector2Int Door => new Vector2Int(x+doorOffset,z-1);

        // B1 preview: keep the minimum footprint cell fixed. Unity +Y turns
        // map (x,z) to (z,-x); shift the rotated cells back to a zero minimum.
        public CampGrid.House Candidate(Vector2Int origin, int quarterTurns)
        {
            var size = Plot.size;
            var entrance = Door - Plot.min;
            int turns = (quarterTurns%4+4)%4;
            for (int i=0; i<turns; i++)
            {
                entrance = new Vector2Int(entrance.y, size.x-1-entrance.x);
                size = new Vector2Int(size.y,size.x);
            }
            return new CampGrid.House(new RectInt(origin,size),origin+entrance);
        }

        public static HutPlan Parse(string json, bool legacy = false)
        {
            var plan = JsonUtility.FromJson<HutPlan>(json);
            if (legacy && plan != null && plan.durationMs == 0) plan.durationMs = 10000;
            if (plan == null || plan.durationMs <= 0 || plan.width < 3 || plan.depth < 1 ||
                plan.x < -4 || plan.z < -3 || plan.x > 5-plan.width || plan.z > 5-plan.depth ||
                plan.doorOffset < 1 || plan.doorOffset >= plan.width-1 || plan.wood <= 0)
                throw new System.ArgumentException("Invalid FirstHut configuration");
            return plan;
        }
    }

    HutPlan hut;
    bool relocated;
    Vector2Int hutOrigin;
    int hutTurns;
    Vector2Int CurrentHutOrigin => relocated ? hutOrigin : hut.Plot.min;
    long hutStartedMs;
    HousingRoster housing = HousingRoster.StartCamp();
    public bool HutComplete => housing.HasHut;
    public int Beds => housing.Capacity;
    bool Available(int index) => index!=builder && TargetOf(index)==null && housing.CanWork(workerIds[index]);
    bool HasHut => hutStartedMs > 0;
    public bool Building => HasHut && !HutComplete;
    public static int Progress(long started, long now, int duration)
    {
        if (started <= 0 || now <= started) return 0;
        long elapsed = now - started;
        return elapsed >= duration ? 100 : (int)(100L * elapsed / duration);
    }
    public bool SavePending => dirty;
    public Rect BuildButton => new Rect(8,104,220,28);
    public Rect RescueButton => ready && !Moving && !HutMenu && !IsResourceActive("T7") &&
        !housing.CanWork(Companion) ? new Rect(8,Screen.height-76,206,66) : Rect.zero;

    public void RescueAction()
    {
        if (RescueButton.width==0 || dirty) return;
        if (IsResourceActive("G1"))
        {
            selected=System.Array.IndexOf(resourceIds,"G1");
            return;
        }
        selected=-1;
        if (housing.Waiting==0) RescueCompanion();
        else if (!HutComplete) Notify(Building ? "Wait for the hut" : "Build a hut first");
        else if (!AdmitCompanion()) Notify("Clear the hut entrance");
        else Notify("Coral joined the camp!");
    }

    void DrawRescue()
    {
        var r=RescueButton;
        if (r.width==0 || Event.current.type!=EventType.Repaint) return;
        var color=GUI.color;
        void Fill(float x,float y,float w,float h,Color tint)
        {
            GUI.color=tint;
            GUI.DrawTexture(new Rect(r.x+x,r.y+y,w,h),Texture2D.whiteTexture);
        }
        var navy=new Color(.04f,.18f,.21f);
        var gold=new Color(1,.78f,.35f);
        Fill(0,0,r.width,r.height,navy);
        Fill(0,0,4,r.height,gold);
        Fill(24,19,16,8,gold);
        Fill(27,22,10,5,navy);
        Fill(14,25,36,23,new Color(.95f,.44f,.28f));
        Fill(20,25,3,23,gold);
        Fill(41,25,3,23,gold);
        GUI.color=Color.white;
        GUI.Label(new Rect(r.x+59,r.y+8,145,22),housing.Waiting>0 ? "Tourist waiting" : "Lost luggage");
        GUI.color=gold;
        GUI.Label(new Rect(r.x+59,r.y+33,145,24),IsResourceActive("G1") ? "Find grass G1  >" :
            housing.Waiting==0 ? "Rescue tourist  >" : HutComplete ? "Assign hut bed  >" :
            Building ? "Hut under construction" : "Build a hut first");
        GUI.color=color;
    }

    public bool StartHut()
    {
        // Recheck live state even if the cached HUD still says Ready.
        if (!ready || dirty || HasHut || Preview(out var positions)!=CampGrid.Site.Ready ||
            !AssignBuilder(hut.Candidate(hut.Plot.min,0),positions)) return false;
        for (int i=0;i<positions.Length;i++)
        {
            if (residents[i].cell == positions[i]) continue;
            residents[i].cell = positions[i];
            workers[i].position = Position(positions[i]);
        }
        return BeginConstruction();
    }

    public CampGrid.Site PreviewNewHut(Vector2Int origin,int turns)
    {
        if (!ready || dirty || HasHut) return CampGrid.Site.Blocked;
        var result = CheckSite(origin,turns,-1);
        if (result!=CampGrid.Site.Ready) return result;
        if (Wood<hut.wood) return CampGrid.Site.NeedWood;
        return PlanBuilder(hut.Candidate(origin,turns),System.Array.ConvertAll(residents,r=>r.cell),out _,out _);
    }

    public bool StartHutAt(Vector2Int origin,int turns)
    {
        var result = PreviewNewHut(origin,turns);
        if (result==CampGrid.Site.NoWorker) Notify("Both busy. Try again later.");
        if (result!=CampGrid.Site.Ready ||
            !AssignBuilder(hut.Candidate(origin,turns),System.Array.ConvertAll(residents,r=>r.cell))) return false;
        hutOrigin = origin;
        hutTurns = (turns%4+4)%4;
        relocated = origin!=hut.Plot.min || hutTurns!=0;
        return BeginConstruction();
    }

    bool BeginConstruction()
    {
        // The final step crosses the threshold. Construction time starts inside.
        hutStartedMs = NowMs() + (builderPath.Length+1)*StepMs;
        ReserveHut();
        Commit();
        return true;
    }

    Transform hutModel;
    public int HutStage { get; private set; }

    void ShowConstruction(long now)
    {
        if (!hutModel) return;
        if (builder>=0 && now<hutStartedMs)
        {
            hutModel.gameObject.SetActive(false);
            HutStage = 0;
            return;
        }
        if (!hutModel.gameObject.activeSelf) hutModel.gameObject.SetActive(true);
        int stage = HutComplete ? 5 : 1 + Mathf.Min(3,Progress(hutStartedMs,now,hut.durationMs)/25);
        if (stage == HutStage) return;
        for (int i=0;i<5;i++) hutModel.GetChild(i).gameObject.SetActive(i<stage);
        HutStage = stage;
    }

    // Hut02 faces local -Z. Align the front stair with the inner edge of the door cell.
    public static void PlaceHut02(Transform model, CampGrid.House site)
    {
        const float scale = .48f;
        const float stairDepth = 2.96f;
        var door = site.door;
        var plot = site.plot;
        var inward = new Vector3(
            Mathf.Clamp(door.x,plot.xMin,plot.xMax-1)-door.x,0,
            Mathf.Clamp(door.y,plot.yMin,plot.yMax-1)-door.y);
        if (inward.sqrMagnitude!=1) throw new System.ArgumentException("Expected adjacent door");
        model.localScale = Vector3.one*scale;
        model.SetPositionAndRotation(new Vector3(door.x,0,door.y)+inward*(.504f+stairDepth*scale),
            Quaternion.LookRotation(inward,Vector3.up));
    }

    void ReserveHut()
    {
        var site = hut.Candidate(CurrentHutOrigin,hutTurns);
        grid.ReserveHouse(site);
        terrain.SetVector("_Door",new Vector4(site.door.x,site.door.y,0,0));
        hutModel = Instantiate(Resources.Load<GameObject>("Hut02"),transform).transform;
        PlaceHut02(hutModel,site);
        ShowConstruction(NowMs());
        previewLabel = null;
    }

    // SLICE demo only. A preview never reserves land or deducts materials.
    public CampGrid.Site HutPreview()
    {
        var result = Preview(out var positions);
        return result==CampGrid.Site.Ready && !HasHut ?
            PlanBuilder(hut.Candidate(hut.Plot.min,0),positions,out _,out _) : result;
    }

    // Mats are walkable, but a house must not cover sleeping space.
    readonly System.Collections.Generic.List<Bounds> sleepingSpaces = new();

    public CampGrid.Site PreviewHutMove(Vector2Int origin, int quarterTurns)
    {
        if (!ready || dirty || !HutComplete) return CampGrid.Site.Blocked;
        return CheckSite(origin,quarterTurns,0);
    }

    CampGrid.Site CheckSite(Vector2Int origin,int quarterTurns,int movingIndex)
    {
        var candidate = hut.Candidate(origin,quarterTurns);
        if (CoversMat(candidate)) return CampGrid.Site.Blocked;
        foreach (var r in residents)
            if (r.nextStepMs!=0 && candidate.plot.Contains(r.next)) return CampGrid.Site.Blocked;
        var result = grid.PreviewPlacement(candidate,System.Array.ConvertAll(residents,r=>r.cell),movingIndex,out var future);
        if (result!=CampGrid.Site.Ready) return result;
        // A step already in progress finishes before Advance can reroute the worker.
        for (int i=0;i<residents.Length;i++)
        {
            if (residents[i].nextStepMs==0) continue;
            int target = System.Array.IndexOf(resourceIds,TargetOf(i));
            if (target<0 || future.Route(residents[i].next,Cell(trees[target]))==null)
                return CampGrid.Site.NoAccess;
        }
        return CampGrid.Site.Ready;
    }

    bool CoversMat(CampGrid.House candidate)
    {
        foreach (var mat in sleepingSpaces)
            if (mat.min.x < candidate.plot.xMax-.5f && mat.max.x > candidate.plot.xMin-.5f &&
                mat.min.z < candidate.plot.yMax-.5f && mat.max.z > candidate.plot.yMin-.5f)
                return true;
        return false;
    }

    CampGrid.Site Preview(out Vector2Int[] positions)
    {
        var plot = hut.Plot;
        positions = System.Array.ConvertAll(residents,r => r.cell);
        for (int i=0;i<residents.Length;i++)
        {
            var r = residents[i];
            if (r.nextStepMs != 0 && plot.Contains(r.next)) return CampGrid.Site.Blocked;
            if (!plot.Contains(r.cell)) continue;
            if (TargetOf(i)!=null) return CampGrid.Site.Blocked;
            // Reserve a distinct free perimeter cell for each idle resident before charging.
            var best = int.MaxValue;
            foreach (var cell in plot.allPositionsWithin)
            foreach (var step in new[]{Vector2Int.left,Vector2Int.down,Vector2Int.right,Vector2Int.up})
            {
                var exit = cell+step;
                int distance = (exit-r.cell).sqrMagnitude;
                if (plot.Contains(exit) || !grid.CanStand(exit) || distance>=best ||
                    System.Array.IndexOf(positions,exit)>=0 ||
                    System.Array.Exists(residents, other => other.nextStepMs!=0 && other.next==exit)) continue;
                positions[i]=exit;
                best=distance;
            }
            if (best==int.MaxValue) return CampGrid.Site.Blocked;
        }
        return grid.CheckHut(plot,hut.Door,Wood,hut.wood,positions);
    }

    public bool CanStand(Vector2Int cell) => grid.CanStand(cell);

    float previewAt;
    string previewLabel;

    public int Grass => harvest.Grass;
    public int Stone => harvest.Stone;
    public int Wood => harvest.Wood;
    public string LastNotice => notice;
    public string VisibleNotice => Time.time < until ? notice : "";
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
    Material foliage, terrain;
    GameObject treeModel;
    static Material Landscape(string texture)
    {
        var mat = Paint("FFFFFF");
        mat.mainTexture = Resources.Load<Texture2D>(texture);
        mat.SetFloat("_Glossiness",0);
        return mat;
    }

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
        hut = HutPlan.Parse(Resources.Load<TextAsset>("FirstHut").text);
        var map = JsonUtility.FromJson<HarvestMap>(Resources.Load<TextAsset>("CampTrees").text);
        harvest = new HarvestRules(map, NowMs);
        foreach (var node in map.nodes)
        {
            if (node.x < -4 || node.x > 4 || node.z < -4 || node.z > 4 ||
                (node.x == 0 && node.z == 0) ||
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
        sun.intensity = .75f;
        sun.shadows = LightShadows.Soft;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowDistance = 40;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Color.gray*.65f;

        treeModel = Resources.Load<GameObject>("T7");
        foliage = Landscape("canopy");
        terrain = new Material(Resources.Load<Shader>("CampPath")) { mainTexture=Resources.Load<Texture2D>("meadow") };
        terrain.SetVector("_Door",new Vector4(hut.Door.x,hut.Door.y,0,0));
        var meadow = Shape("Ground",PrimitiveType.Plane,Vector3.zero,Vector3.one*.9f,terrain);
        meadow.rotation = Quaternion.Euler(0,180,0);
        Shape("Fire", PrimitiveType.Sphere, new Vector3(0,.4f,0), Vector3.one*.8f, Paint("FF832D"));
        var straw = Paint("F2CD81");
        foreach (int z in new[]{-1,1})
            sleepingSpaces.Add(Shape("Mat", PrimitiveType.Cube, new Vector3(-2,.05f,z),
                new Vector3(.8f,.1f,1.6f), straw).GetComponent<Renderer>().bounds);
        workers[0] = Shape("Tourist 1", PrimitiveType.Capsule, new Vector3(-2,.6f,-1), Vector3.one*.5f, Paint("FFCE36"));
        workers[1] = Shape("Tourist 2", PrimitiveType.Capsule, new Vector3(-2,.6f,1), Vector3.one*.5f, Paint("486CDA"));
        grid.SetBlocked(Vector2Int.zero, true);
        for (int i = 0; i < map.nodes.Length; i++) Resource(i, map.nodes[i].x, map.nodes[i].z);
        OpenCamp(map);
        if (!ready) return;
        gameObject.AddComponent<CampInput>().Init(this, view, pivot);
    }

    void Resource(int index, int x, int z)
    {
        if (harvest.IsGrass(resourceIds[index]))
        {
            var root = new GameObject(resourceIds[index]).transform;
            root.SetParent(transform);
            root.position = new Vector3(x,0,z);
            trees[index] = root;
            for (int j=-1; j<=1; j++)
            {
                var blade = Shape("Grass", PrimitiveType.Sphere, root.position + new Vector3(j*.18f,j==0?.32f:.23f,0),
                    new Vector3(.25f,j==0?.68f:.52f,.32f), Paint(j==0?"418454":"95BD39"));
                blade.rotation = Quaternion.Euler(0,0,-j*35);
                blade.SetParent(root,true);
            }
            localPickPoints[index] = Vector3.up*.32f;
            grid.SetBlocked(new Vector2Int(x,z), true);
            return;
        }
        if (harvest.IsRock(resourceIds[index]))
        {
            trees[index] = Shape(resourceIds[index], PrimitiveType.Cube, new Vector3(x,.4f,z),
                new Vector3(.9f,.8f,.9f), Paint("758598"));
            grid.SetBlocked(new Vector2Int(x,z), true);
            return;
        }
        // Keep the cell, hit proxy and action anchor independent of the imported mesh.
        var trunk = new GameObject(resourceIds[index]).transform;
        trunk.SetParent(transform,false);
        trunk.position = new Vector3(x,.6f,z);
        var stem = trunk.gameObject.AddComponent<CapsuleCollider>();
        stem.radius = .2f;
        stem.height = 1.2f;
        var visual = Instantiate(treeModel,trunk,false);
        var canopy = visual.GetComponentInChildren<MeshRenderer>();
        canopy.sharedMaterial = foliage;
        float height = resourceIds[index]=="T8" ? 1.55f : 2f;
        visual.transform.localScale *= height/canopy.bounds.size.y;
        visual.transform.position -= Vector3.up*canopy.bounds.min.y;
        var crown = new GameObject("Crown").transform;
        crown.SetParent(trunk,false);
        crown.position = new Vector3(x,height*.775f,z);
        crown.gameObject.AddComponent<SphereCollider>().radius = height*.36f;
        localPickPoints[index] = crown.localPosition;
        trees[index] = trunk;
        grid.SetBlocked(new Vector2Int(x,z), true);
    }

    Vector2 lastPick;
    Matrix4x4 lastPickView;
    readonly System.Collections.Generic.List<int> pickOrder = new();

    int ResourceAt(Transform hit)
    {
        for (int i=0; i<trees.Length; i++)
            if (trees[i] && hit.IsChildOf(trees[i])) return i;
        return -1;
    }

    public void Select(Vector2 screen)
    {
        var ray = view.ScreenPointToRay(screen);
        var matrix = view.projectionMatrix * view.worldToCameraMatrix;
        int previous = selected;
        selected = -1;
        if (!Physics.Raycast(ray, out var hit)) return;
        selected = ResourceAt(hit.transform);
        bool repeat = previous >= 0 && selected >= 0 && lastPickView == matrix &&
            Vector2.Distance(lastPick,screen) <= Mathf.Max(6,Screen.height*.012f);
        lastPick = screen;
        lastPickView = matrix;
        if (!repeat) return;

        // Keep the first tap cheap. Only cycle distinct resources on a repeat tap.
        var hits = Physics.RaycastAll(ray);
        System.Array.Sort(hits,(a,b) => a.distance.CompareTo(b.distance));
        pickOrder.Clear();
        foreach (var candidate in hits)
        {
            int index = ResourceAt(candidate.transform);
            if (index >= 0 && !pickOrder.Contains(index)) pickOrder.Add(index);
        }
        int current = pickOrder.IndexOf(previous);
        if (current >= 0) selected = pickOrder[(current+1)%pickOrder.Count];
    }

    public Rect Axe
    {
        get
        {
            if (selected < 0) return Rect.zero;
            var p = view.WorldToScreenPoint(trees[selected].position + Vector3.up*(harvest.IsGrass(resourceIds[selected]) ? .8f : harvest.IsRock(resourceIds[selected]) ? .55f : 1.7f));
            float s = Mathf.Clamp(Screen.height*.1f,48,112);
            // Keep the bottom center on the tree. The viewport clips any overflow.
            return new Rect(p.x-s/2, Screen.height-p.y-s, s, s);
        }
    }

    static Vector2Int Cell(Transform item) =>
        new Vector2Int(Mathf.RoundToInt(item.position.x), Mathf.RoundToInt(item.position.z));

    public void Confirm()
    {
        if (!ready || dirty) return;
        int target = selected;
        selected = -1;
        if (target < 0) return;
        string key = resourceIds[target];
        if (!harvest.Occupied(key)) return;
        if (harvest.Read(key).job != 0)
        {
            Notify(key + " already assigned");
            return;
        }

        int best = -1, distance = int.MaxValue;
        bool anyAvailable = false;
        System.Collections.Generic.List<Vector2Int> bestRoute = null;
        for (int i = 0; i < workers.Length; i++)
        {
            if (!Available(i)) continue;
            anyAvailable = true;
            var route = grid.Route(Cell(workers[i]), Cell(trees[target]));
            if (route == null || route.Count >= distance) continue;
            bestRoute = route;
            best = i;
            distance = route.Count;
        }
        if (best < 0)
        {
            Notify(anyAvailable ? "No path to " + key : workers.Length==2 ? "Both busy. Try again later." : "All busy. Try later.");
            return;
        }
        long job = harvest.Begin(key, workerIds[best], distance * StepMs);
        if (job == 0) return;
        until = 0;
        if (distance > 0)
        {
            residents[best].next = bestRoute[0];
            residents[best].nextStepMs = harvest.Read(key).arrivalMs - (distance-1)*StepMs;
        }
        Commit();
    }

    public string SelectedKind => selected < 0 ? "" :
        harvest.IsGrass(resourceIds[selected]) ? "Grass" :
        harvest.IsRock(resourceIds[selected]) ? "Rock" : "Tree";

    GUIStyle toolLabel;
    void DrawTool(Rect button)
    {
        var color = GUI.color;
        var kind = SelectedKind;
        GUI.color = new Color(.04f,.13f,.15f,.95f);
        GUI.DrawTexture(button,Texture2D.whiteTexture);
        var band = new Rect(button.x,button.y+button.height*.64f,button.width,button.height*.36f);
        GUI.color = kind=="Rock" ? new Color(.24f,.34f,.52f) :
                    kind=="Grass" ? new Color(.29f,.39f,.12f) : new Color(.04f,.39f,.30f);
        GUI.DrawTexture(band,Texture2D.whiteTexture);
        GUI.color = Color.white;
        toolLabel ??= new GUIStyle(GUI.skin.label) {
            alignment=TextAnchor.MiddleCenter, fontStyle=FontStyle.Bold, padding=new RectOffset()
        };
        toolLabel.fontSize = Mathf.RoundToInt(button.height*.22f);
        GUI.Label(band,kind,toolLabel);
        var icon = new Rect(button.x+button.width*.18f,button.y,button.width*.64f,button.height*.64f);
        if (kind=="Grass") GUI.Label(icon,"Cut",toolLabel);
        else DrawAxe(icon);
        GUI.color = color;
    }

    float ChopRemaining(int index,long now)
    {
        var key = resourceIds[index];
        if (harvest.IsRock(key) || harvest.IsGrass(key)) return 0;
        var task = harvest.Read(key);
        if (task.job==0 || task.workMs<=0 || now<task.arrivalMs) return 0;
        return Mathf.Clamp01(1f-(now-task.arrivalMs)/(float)task.workMs);
    }

    void DrawChopTimers()
    {
        if (Event.current.type!=EventType.Repaint) return;
        long now = NowMs();
        var saved = GUI.color;
        for (int i=0;i<trees.Length;i++)
        {
            float remaining = ChopRemaining(i,now);
            if (remaining<=0) continue;
            var crown = trees[i].TransformPoint(localPickPoints[i]);
            var pixel = view.WorldToScreenPoint(crown);
            if (pixel.z<=0) continue;
            float radius = crown.y*.36f/.775f;
            float top = Screen.height-pixel.y-radius*Screen.height/(2*view.orthographicSize);
            if (selected==i) top = Mathf.Min(top,Axe.yMin);
            float width = Mathf.Clamp(Screen.height*.105f,54,100);
            var rect = new Rect(pixel.x-width*.5f,top-15,width,10);
            GUI.color = new Color(.025f,.12f,.08f,.94f);
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color = new Color(.3f,1f,.38f);
            GUI.DrawTexture(new Rect(rect.x+2,rect.y+2,(width-4)*remaining,6),Texture2D.whiteTexture);
        }
        GUI.color = saved;
    }

    void OnGUI()
    {
        if (saveStatus != null) GUI.Box(new Rect(8,140,440,30),saveStatus);
        if (!ready) return;
        DrawChopTimers();
        string resources = $"Wood {Wood}    Stone {Stone}    Grass {Grass}";
        foreach (string key in resourceIds)
        {
            var state = harvest.Read(key);
            resources += $"    {key} {state.cuts}/{state.limit}";
        }
        GUI.Box(new Rect(8,8,Mathf.Max(285, 210 + 68 * resourceIds.Length),30), resources);
        string Status(int id) => id==builder ? (HutStage==0 ? "To site" : "Building") : TargetOf(id) ?? "Idle";
        string extra = workers.Length==3 ? $"     Coral: {Status(2)}" : housing.Waiting>0 ? "     Waiting: 1" : "";
        GUI.Box(WorkerPanel, $"Yellow: {Status(0)}     Blue: {Status(1)}"+extra);
        if (VisibleNotice.Length > 0) GUI.Box(new Rect(8,72,200,30), VisibleNotice);
        if (VisibleGain.Length > 0) GUI.Box(new Rect(214,72,218,30), gain);
        if (previewLabel == null || Time.unscaledTime >= previewAt)
        {
            var site = HutPreview();
            previewLabel = HutComplete ? $"Hut complete   Beds {Beds}" :
                Building && HutStage==0 ? "Builder on the way" :
                Building && Progress(hutStartedMs,NowMs(),hut.durationMs)==100 ? "Waiting for a free exit" :
                Building ? $"Building {Progress(hutStartedMs,NowMs(),hut.durationMs)}%   Beds {Beds}" :
                site == CampGrid.Site.Ready ? $"Build hut (-{hut.wood} wood)" : $"Default site   /   {site}";
            previewAt = Time.unscaledTime + .25f;
        }
        DrawMovePreview();
        GUI.Box(BuildButton, Moving ? "Drag to position hut" :
            PendingCelebration ? "Hut ready!  Show +1 bed" : previewLabel);
        if (!HasHut && !Moving) GUI.Box(ChooseSiteButton,"Choose site");
        DrawCelebration();
        DrawRescue();
        if (selected >= 0) DrawTool(Axe);
    }

    void DrawAxe(Rect r)
    {
        var matrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(35,r.center);
        GUI.color = new Color(.92f,.61f,.28f);
        GUI.DrawTexture(new Rect(r.x+r.width*.45f,r.y+r.height*.14f,r.width*.1f,r.height*.74f),Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(r.x+r.width*.24f,r.y+r.height*.18f,r.width*.53f,r.height*(harvest.IsRock(resourceIds[selected]) ? .12f : .27f)),Texture2D.whiteTexture);
        GUI.matrix = matrix;
    }
}

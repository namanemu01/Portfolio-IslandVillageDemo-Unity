using UnityEngine;
using UnityEditor;
using System;


[InitializeOnLoad]
static class CampSmoke
{
    static CampSmoke() {
        if (SessionState.GetBool("smoke",false)) EditorApplication.update += Tick;
    }
    public static void Run() {
        HarvestCases.Run();
        SaveCases.Run();
        HousingCases.Run();
        PlacementCases();
        RotationCases();
        HutModelCases();
        EditorApplication.ExecuteMenuItem("Island/Open Camp");
        SessionState.SetBool("smoke",true);
        EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
    }
    static void HutModelCases()
    {
        var plan = Camp.HutPlan.Parse(Resources.Load<TextAsset>("FirstHut").text);
        var model = UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Hut02")).transform;
        try
        {
            var deck = model.Find("Deck");
            if (!deck || model.childCount!=5) throw new Exception("B1 missing Hut02 groups");
            var vertices = new System.Collections.Generic.List<Vector3>();
            var stairs = new System.Collections.Generic.List<Vector3>();
            foreach (var part in model.GetComponentsInChildren<MeshFilter>())
            foreach (var v in part.sharedMesh.vertices)
            {
                var local = model.InverseTransformPoint(part.transform.TransformPoint(v));
                vertices.Add(local);
                if (part.transform.IsChildOf(deck) && Mathf.Abs(local.z+2.96f)<.001f)
                    stairs.Add(local);
            }
            if (stairs.Count==0) throw new Exception("B1 missing stair front");
            for (int turn=0;turn<4;turn++)
            {
                var site = plan.Candidate(new Vector2Int(-1,-1),turn);
                Camp.PlaceHut02(model,site);
                var bounds = new Bounds(model.position,Vector3.zero);
                foreach (var v in vertices) bounds.Encapsulate(model.TransformPoint(v));
                var front = new Bounds(model.TransformPoint(stairs[0]),Vector3.zero);
                foreach (var v in stairs) front.Encapsulate(model.TransformPoint(v));
                var door = new Vector3(site.door.x,0,site.door.y);
                var expected = door + (Vector3.zero-door).normalized*.504f;
                var actual = front.center;
                actual.y=0;
                Debug.Log($"B1 MODEL yaw={turn*90} door={door:F3} step={actual:F3} bounds={bounds.min:F3}..{bounds.max:F3}");
                if (Vector3.Distance(actual,expected)>.001f ||
                    bounds.min.x< -1.5f || bounds.min.z< -1.5f || bounds.max.x>1.5f || bounds.max.z>1.5f)
                    throw new Exception("B1 Hut02 footprint or entrance misaligned");
            }
            Camp.PlaceHut02(model,plan.Candidate(plan.Plot.min,0));
            if (model.position!=new Vector3(plan.Door.x,0,plan.Door.y+1.9248f) ||
                model.rotation!=Quaternion.identity) throw new Exception("A4 original pose changed");
        }
        finally { UnityEngine.Object.DestroyImmediate(model.gameObject); }
    }

    static void RotationCases()
    {
        var plan = Camp.HutPlan.Parse(Resources.Load<TextAsset>("FirstHut").text);
        var original = plan.Candidate(plan.Plot.min,0);
        if (original.plot!=plan.Plot || original.door!=plan.Door)
            throw new Exception("B1 changed original plan");
        var grid = new CampGrid();
        int ready=0, noAccess=0, outside=0;
        var directions = new[]{Vector2Int.down,Vector2Int.left,Vector2Int.up,Vector2Int.right};
        for (int x=-4; x<=4; x++)
        for (int z=-4; z<=4; z++)
        for (int turn=0; turn<4; turn++)
        {
            var origin = new Vector2Int(x,z);
            var house = plan.Candidate(origin,turn);
            var door = origin+Vector2Int.one+2*directions[turn];
            if (house.door!=door || house.plot!=new RectInt(x,z,3,3))
                throw new Exception($"B1 wrong footprint or door {origin} {turn}");
            var start = new Vector2Int(x<0 ? 4 : -4,0);
            var result = grid.PreviewPlacement(house,new[]{start});
            var expected = x>2 || z>2 ? CampGrid.Site.Blocked :
                Math.Abs(door.x)>4 || Math.Abs(door.y)>4 ? CampGrid.Site.NoAccess : CampGrid.Site.Ready;
            if (result!=expected) throw new Exception($"B1 {origin} {turn}: {result} expected {expected}");
            if (result==CampGrid.Site.Ready) ready++;
            else if (result==CampGrid.Site.NoAccess) noAccess++;
            else outside++;
        }
        // An off-centre entrance catches mirrored offsets hidden by the symmetric hut.
        var wide = new Camp.HutPlan{x=1,z=1,width=5,depth=2,doorOffset=1};
        var offsets = new[]{new Vector2Int(1,-1),new Vector2Int(-1,3),
            new Vector2Int(3,2),new Vector2Int(2,1)};
        for (int turn=-4;turn<=4;turn++)
        {
            var origin = new Vector2Int(-2,-1);
            var h = wide.Candidate(origin,turn);
            var size = turn%2==0 ? new Vector2Int(5,2) : new Vector2Int(2,5);
            if (h.plot!=new RectInt(origin,size) || h.door!=origin+offsets[(turn+4)%4])
                throw new Exception($"B1 rectangular rotation {turn}");
        }
        Debug.Log($"B1 ROTATION ready={ready} noAccess={noAccess} outside={outside} rectangular=9");
    }

    static void PlacementCases()
    {
        var grid = new CampGrid();
        var starts = new[]{new Vector2Int(-3,-3)};
        var old = new CampGrid.House(new RectInt(2,1,3,3),new Vector2Int(3,0));
        grid.ReserveHouse(old);
        grid.SetBlocked(old.plot.min,true);
        grid.SetBlocked(old.plot.min,false);
        if (grid.CanStand(old.plot.min)) throw new Exception("Clearing terrain released a house");
        var center = new RectInt(-1,-1,3,3);
        var door = new Vector2Int(0,-2);
        var proposal = new CampGrid.House(center,door);
        void Expect(CampGrid.House h, CampGrid.Site expected, string name, int moving=-1)
        {
            var result = grid.PreviewPlacement(h,starts,moving);
            if (result!=expected) throw new Exception($"B1 {name}: {result} expected {expected}");
            Debug.Log("B1 OK "+name);
        }
        Expect(proposal,CampGrid.Site.Ready,"open");
        Expect(old,CampGrid.Site.Blocked,"overlap");
        grid.SetBlocked(door,true);
        Expect(proposal,CampGrid.Site.NoAccess,"blocked entrance");
        var plan = Camp.HutPlan.Parse(Resources.Load<TextAsset>("FirstHut").text);
        Expect(plan.Candidate(center.min,1),CampGrid.Site.Ready,"rotated entrance");
        grid.SetBlocked(door,false);
        // x=1 is a barrier except for the proposal's footprint.
        for(int y=-4;y<=4;y++) if(Math.Abs(y)>1) grid.SetBlocked(new Vector2Int(1,y),true);
        Expect(new CampGrid.House(new RectInt(-4,1,3,3),new Vector2Int(-3,0)),
            CampGrid.Site.Ready,"original corridor open");
        Expect(proposal,CampGrid.Site.NoAccess,"last path to existing house closed");
        grid.SetBlocked(new Vector2Int(1,-4),false);
        Expect(proposal,CampGrid.Site.Ready,"detour");
        var shifted = new CampGrid.House(new RectInt(2,0,3,3),new Vector2Int(3,-1));
        Expect(shifted,CampGrid.Site.Blocked,"partial overlap");
        Expect(shifted,CampGrid.Site.Ready,"reuse own footprint",0);
        Expect(new CampGrid.House(new RectInt(3,0,3,3),new Vector2Int(4,-1)),CampGrid.Site.Blocked,"outside",0);
        Expect(proposal,CampGrid.Site.Blocked,"invalid move handle",1);
        if (!grid.CanStand(Vector2Int.zero) || !grid.CanStand(old.door) ||
            grid.CanStand(new Vector2Int(1,3)) || grid.CanStand(old.plot.min))
            throw new Exception("B1 cancelled preview mutated source");
        Debug.Log("B1 OK cancel");
    }

    static int phase, captured;
    static void Check(bool ok,string label) {
        if (!ok) throw new Exception(label);
        Debug.Log("PASS " + label);
    }
    static void Tick() {
        if (!EditorApplication.isPlaying || Time.frameCount < 4) return;
        try {
            var c=UnityEngine.Object.FindFirstObjectByType<Camp>();
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();
            var input=c.GetComponent<CampInput>();
            void Press(Vector2 p,bool d,bool u) => input.SimulatePointer(p,d,u);
            void Tap(Vector2 p) { Press(p,true,false); Press(p,false,true); }
            Vector2 Pick(string id) => cam.WorldToScreenPoint(c.PickPoint(id));
            void Send(string tree) { c.Select(Pick(tree)); c.Confirm(); }
            void Block(bool value) {
                foreach(var cell in new[]{new Vector2Int(-4,3),new Vector2Int(-2,3),new Vector2Int(-3,2),new Vector2Int(-3,4)})
                    c.SetBlockedForTest(cell,value);
            }
            if (phase==0) {
                Physics.SyncTransforms();
                // From the north-east T7's crown is in front of the rock.
                var rig = cam.transform.parent;
                rig.rotation = Quaternion.Euler(0,225,0);
                var rock = Pick("S1");
                if (!Physics.Raycast(cam.ScreenPointToRay(rock),out var front) ||
                    front.transform.parent.name!="T7") throw new Exception("Expected T7 over S1");
                foreach (var id in new[]{"T7","S1","T7"}) {
                    Tap(rock);
                    var pickAnchor = cam.WorldToScreenPoint(c.PickPoint(id)+Vector3.up*(id=="S1"?.55f:.75f));
                    Debug.Log($"PICK expected={id} pickAnchor={Screen.height-pickAnchor.y} actual={c.Axe.yMax}");
                    if(c.Axe.width==0 || Mathf.Abs(c.Axe.yMax-(Screen.height-pickAnchor.y))>.1f)
                        throw new Exception("Overlapping pick "+id);
                }
                c.Select(new Vector2(-Screen.width,-Screen.height));
                rig.rotation = Quaternion.identity;
                // Rename the actual hit visual in this temporary scene before testing selection.
                var p=Pick("T7");
                Check(Physics.Raycast(cam.ScreenPointToRay(p), out var visual), "T7 hit");
                visual.transform.name = "RenamedVisual";
                Check(Vector2.Distance(p,Pick("T7"))<1, "stable pick after rename");
                Press(p-Vector2.right*45,true,false);
                Press(p,false,true);
                Check(c.Axe.width==0,"drag");
                var pivot = cam.transform.parent;
                var facing = pivot.rotation;
                Check(pivot.position.sqrMagnitude > 0 && facing == Quaternion.identity, "fixed pan");
                pivot.position = Vector3.zero;
                Tap(new Vector2(Screen.width-40,Screen.height-30));
                Check(pivot.rotation == facing && c.TargetOf(0)==null && c.TargetOf(1)==null, "no turn hotspot");
                var zoom = cam.orthographicSize;
                input.SimulateZoom(-10);
                Check(cam.orthographicSize == 7 && pivot.rotation == facing, "fixed far zoom");
                input.SimulateZoom(7-zoom);
                // Each half-screen middle drag should turn the view a quarter turn.

                for(int i=0;i<4;i++) {
                    Tap(Pick("T7"));
                    Check(c.Axe.width>0 && Mathf.Abs(c.Axe.center.x-Pick("T7").x)<1,"rotate "+i);
                    var before = pivot.rotation;
                    input.SimulateOrbit(Screen.width*.25f,true);
                    input.SimulateOrbit(Screen.width*.75f,false);
                    if (Quaternion.Angle(pivot.rotation,before*Quaternion.Euler(0,90,0))>.1f ||
                        pivot.position != Vector3.zero || cam.orthographicSize != zoom)
                        throw new System.Exception("Orbit changed focus, zoom or angle");
                }
                Check(Vector2.Distance(p,Pick("T7"))<1 && c.Wood==0,"return");
                var home = pivot.position;
                c.Select(Pick("T9"));
                input.SimulateZoom(10);
                Check(cam.orthographicSize == 3 && Quaternion.Angle(pivot.rotation,facing)<.1f, "fixed near zoom");
                var anchor = cam.WorldToScreenPoint(c.PickPoint("T9") + Vector3.up * .75f);
                var outside = c.Axe;
                Check(outside.yMax < 0 && Mathf.Abs(outside.yMax - (Screen.height-anchor.y)) < .1f, "axe outside");
                Tap(new Vector2(outside.center.x, Screen.height-outside.center.y));
                Check(c.Axe == outside && c.TargetOf(0)==null && c.TargetOf(1)==null, "outside tap ignored");
                float half = outside.height / 2;
                pivot.position += pivot.forward * ((half-outside.yMax)*6*Mathf.Sqrt(2)/Screen.height);
                Check(Mathf.Abs(c.Axe.yMin+half)<.1f && Mathf.Abs(c.Axe.yMax-half)<.1f, "axe half clipped");
                pivot.position += pivot.forward * (outside.height*6*Mathf.Sqrt(2)/Screen.height);
                Check(c.Axe.yMin>0 && c.Axe.width==outside.width && c.Wood==0, "axe returns");
                pivot.position = home;
                cam.orthographicSize = zoom;
                Tap(Pick("T7"));
                var a=c.Axe.center;
                Tap(new Vector2(a.x,Screen.height-a.y));
                c.Confirm();
                Send("T7");
                Check(c.TargetOf(1)=="T7" && c.TargetOf(0)==null,"nearest and exclusive");
                Send("T8");
                Send("T9");
                Check(c.TargetOf(0)=="T8" && c.LastNotice.StartsWith("Both"),"busy");
                var sample=new CampGrid();
                sample.SetBlocked(Vector2Int.one,true);
                var path=sample.Route(new Vector2Int(0,1),new Vector2Int(2,1));
                Check(path.Count==3 && !path.Contains(Vector2Int.one),"rock detour");
                phase++;
            }
            if (phase==7)
            {
                if (c.HutStage != captured)
                {
                    if (c.HutStage != captured+1) throw new Exception("Skipped stage");
                    var model = c.transform.Find("Hut02(Clone)");
                    for (int i=0;i<5;i++)
                        if (model.GetChild(i).gameObject.activeInHierarchy != (i<c.HutStage))
                            throw new Exception("Wrong stage visibility");
                    captured = c.HutStage;
                    cam.transform.parent.position = new Vector3(3,0,3.7f);
                    cam.orthographicSize = 2.6f;
                    var rt = RenderTexture.GetTemporary(960,540,24);
                    var old = RenderTexture.active;
                    cam.targetTexture=rt;
                    cam.Render();
                    RenderTexture.active=rt;
                    var frame=new Texture2D(960,540,TextureFormat.RGB24,false);
                    frame.ReadPixels(new Rect(0,0,960,540),0,0);
                    System.IO.File.WriteAllBytes("Logs/build-"+captured+".png",frame.EncodeToPNG());
                    UnityEngine.Object.Destroy(frame);
                    cam.targetTexture=null;
                    RenderTexture.active=old;
                    RenderTexture.ReleaseTemporary(rt);
                    Debug.Log("Captured stage "+captured);
                }
                if (!c.HutComplete && Time.time<85) return;
                if (captured!=5 || !c.HutComplete || c.Beds!=3 || c.StartHut() || c.Wood!=21 || c.SavePending)
                    throw new Exception("Online completion failed");
                if (c.Celebrations!=1 || c.PendingCelebration || c.AcknowledgeHut())
                    throw new Exception("Online celebration count");
                Debug.Log("Online hut complete, beds 3, celebrated once");
                EditorApplication.Exit(0);
                return;
            }
            if (Time.time>65) throw new Exception("timeout");
            if (Time.time<7 || c.TargetOf(0)!=null || c.TargetOf(1)!=null) return;
            if (phase==1) {
                Check(c.Wood==6,"no queue");
                Send("T9");
                Check(c.TargetOf(0)=="T9" || c.TargetOf(1)=="T9","dispatch");
                Block(true);
                phase++;
                return;
            }
            if (phase==2) {
                Check(c.Wood==6 && c.LastNotice.StartsWith("Route"),"cancel");
                Block(false);
                phase++;
            }
            if (c.Wood<21) {
                Check(c.IsResourceActive("T9"), "tree stays until fifth cut");
                Send("T9");
                Check(c.TargetOf(0)=="T9" || c.TargetOf(1)=="T9","retry");
                return;
            }
            if (phase == 3) Check(c.Wood==21 && !c.IsResourceActive("T9"),"fifth cut");
            if (phase < 5)
            {
                if (!c.IsResourceActive("S1") || c.Stone != (phase-3)*2) throw new Exception("Stone progress");
                Tap(Pick("S1"));
                Tap(new Vector2(c.Axe.center.x, Screen.height - c.Axe.center.y));
                if (c.TargetOf(0)!="S1" && c.TargetOf(1)!="S1") throw new Exception("Mining dispatch");
                phase++;
                return;
            }
            if (phase == 5)
            {
                Check(c.Stone==4 && c.Wood==21 && !c.IsResourceActive("S1"),"stone depleted");
                Tap(Pick("G1"));
                Tap(new Vector2(c.Axe.center.x, Screen.height - c.Axe.center.y));
                phase++;
                return;
            }
            if (c.IsResourceActive("T7"))
            {
                if (c.StartHut()) throw new Exception("Built on a tree");
                Send("T7");
                return;
            }
            var button = new Vector2(c.BuildButton.center.x,Screen.height-c.BuildButton.center.y);
            Tap(button);
            Tap(button);
            if (!c.Building || c.Wood!=21 || c.SavePending || c.CanStand(new Vector2Int(2,2)))
                throw new Exception("Build button did not charge exactly once");
            Debug.Log("Hut double tap passed");
            Check(c.Grass==1 && c.Wood==21 && c.Stone==4 && !c.IsResourceActive("G1"),"grass cleared");
            Physics.SyncTransforms();
            foreach (var cell in new[]{new Vector2Int(-3,3),Vector2Int.one,new Vector2Int(-1,-3)})
            {
                var top = new Vector3(cell.x,5,cell.y);
                if (!c.CanStand(cell) || !Physics.Raycast(top,Vector3.down,out var ground,6) ||
                    ground.transform.name != "Ground") throw new Exception("Ground not released " + cell);
            }
            var plan = Camp.HutPlan.Parse(Resources.Load<TextAsset>("FirstHut").text);
            if (plan.wood != 12 || plan.Door != new Vector2Int(3,1) || !plan.Plot.Contains(new Vector2Int(2,2)))
                throw new Exception("Demo recipe mismatch");
            plan.wood = 7;
            plan.x = -3;
            plan = Camp.HutPlan.Parse(JsonUtility.ToJson(plan));
            if (plan.wood != 7 || plan.Door.x != -2) throw new Exception("Recipe override failed");
            foreach (var invalid in new Action[]{()=>plan.x=4, ()=>plan.wood=0, ()=>plan.doorOffset=0})
            {
                plan = Camp.HutPlan.Parse(Resources.Load<TextAsset>("FirstHut").text);
                invalid();
                try { Camp.HutPlan.Parse(JsonUtility.ToJson(plan)); throw new Exception("Bad plan accepted"); }
                catch (ArgumentException) { }
            }
            Debug.Log("Hut configuration passed");
            var siteGrid = new CampGrid();
            var plot = new RectInt(2,2,3,3);
            var door = new Vector2Int(3,1);
            var starts = new[]{Vector2Int.zero};
            CampGrid.Site Preview(int wood) => siteGrid.CheckHut(plot,door,wood,12,starts);
            if (Preview(9)!=CampGrid.Site.NeedWood || Preview(12)!=CampGrid.Site.Ready ||
                !siteGrid.CanStand(new Vector2Int(2,2))) throw new Exception("Preview mutated plot");
            foreach(var offset in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.down})
                siteGrid.SetBlocked(door+offset,true);
            if (Preview(15)!=CampGrid.Site.NoAccess) throw new Exception("Isolated door");
            Debug.Log("Ground and hut preview passed");
            if (c.Beds!=2 || Camp.Progress(100,99,1000)!=0 || Camp.Progress(100,1099,1000)!=99 ||
                Camp.Progress(100,1100,1000)!=100) throw new Exception("Hut time boundaries");
            phase=7;
        } catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}

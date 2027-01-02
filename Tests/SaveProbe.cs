using UnityEngine;
using System.Collections;
using System.IO;

// Only compiled in the disposable probe. Align deadlines without changing the system clock.
public sealed partial class Camp
{
    public static long ProbeTime;
    public const long WalkStart=2000000000000L;
    public bool PanelsSeparate => !WorkerPanel.Overlaps(BedGainPanel) && BedGainPanel.xMax<=Screen.width;

    public bool HousingStep(string stage)
    {
        if (!ready || dirty) return false;
        bool Waiting() => housing.Population==3 && housing.Waiting==1 && !housing.CanWork(Companion) &&
            workers.Length==2 && transform.Find("Tourist 3")==null;
        bool Settled() => housing.Population==3 && housing.Housed==3 && housing.CanWork(Companion) &&
            System.Array.Exists(housing.Capture(),p=>p.id==Companion && p.home=="hut-1" && p.bed==0);
        Debug.Log($"ROSTER {stage} capacity={Beds} population={housing.Population} waiting={housing.Waiting} admitted={Settled()}");
        switch (stage)
        {
            case "rescueWait":
                return !HasHut && Beds==2 && housing.Population==2 && RescueCompanion() &&
                    !RescueCompanion() && !AdmitCompanion() && Waiting() && !dirty;
            case "waitBuild":
            case "emptyHut":
                if (stage=="waitBuild" ? !Waiting() : housing.Population!=2) return false;
                residents[0].cell=new Vector2Int(-2,1);
                residents[1].cell=new Vector2Int(-2,-1);
                Advance(NowMs());
                return StartHut() && BuilderInTransit && !AdmitCompanion() && Wood==3 && !dirty;
            case "waitConstruction":
                return Waiting() && BuilderInside && !AdmitCompanion() && Beds==2 && Wood==3;
            case "hutRescue":
                return HutComplete && Beds==3 && housing.Population==2 && !AdmitCompanion() &&
                    RescueCompanion() && Waiting() && !dirty;
            case "waitAdmit":
            case "hutAdmit":
                return HutComplete && Waiting() && AdmitCompanion() && !AdmitCompanion() &&
                    !RescueCompanion() && Settled() && !dirty && Wood==3;
            case "occupiedMove":
                return Settled() && ShowMovePreview(new Vector2Int(-1,-3),1)==CampGrid.Site.Ready &&
                    ConfirmMove() && CheckRelocation() && Settled();
            case "readOccupant":
                return Settled() && CheckRelocation() && !AdmitCompanion() && Wood==3;
            case "readAfter":
                return Settled() && !relocated && !RescueCompanion() && !AdmitCompanion() && Wood==3;
            case "thirdSend":
                if (!Settled() || workers.Length!=3 || !Available(2) || !workers[2].gameObject.activeSelf ||
                    residents[2].cell==residents[0].cell || residents[2].cell==residents[1].cell) return false;
                // Make R3 the closest candidate without assigning a worker directly.
                residents[0].cell=new Vector2Int(-4,4);
                residents[1].cell=new Vector2Int(-4,-4);
                Advance(NowMs());
                selected=System.Array.IndexOf(resourceIds,"T8");
                Confirm();
                Debug.Log($"THIRD start={residents[2].cell} job={TargetOf(2)}");
                return TargetOf(2)=="T8" && !Available(2) && Available(0) && Available(1) &&
                    residents[2].nextStepMs>0 && Wood==3 && !dirty;
            case "thirdWalk":
                return workers.Length==3 && TargetOf(2)=="T8" && !Available(2) &&
                    Vector3.Distance(workers[2].position,Position(residents[2].cell))>.1f && Wood==3;
            case "thirdDone":
                return Settled() && workers.Length==3 && Available(2) && Wood==6 &&
                    harvest.Read("T8").cuts==1 && !dirty;
            default: return false;
        }
    }

    public bool StartWalkProbe()
    {
        residents[0].cell=new Vector2Int(-4,-4);
        residents[1].cell=new Vector2Int(-4,4);
        Advance(NowMs());
        return Wood==15 && StartHut() && BuilderInTransit && builderPath.Length>=2 && !dirty;
    }

    public bool ResumeWalkProbe()
    {
        if (!BuilderInTransit || Wood!=3 || builderPath.Length<2 || builder!=1 ||
            hutStartedMs!=WalkStart+(builderPath.Length+1)*StepMs) return false;
        var expected=Vector3.Lerp(Position(builderPath[0]),Position(builderPath[1]),166f/StepMs);
        Debug.Log($"WALK_RESTORE worker={builder} at={workers[builder].position:F3} expected={expected:F3}");
        if (Vector3.Distance(expected,workers[builder].position)>.001f || StartHut()) return false;
        ProbeTime=hutStartedMs;
        Advance(ProbeTime);
        if (!BuilderInside || Beds!=2) return false;
        var blocked=new System.Collections.Generic.HashSet<Vector2Int>();
        foreach (var cell in hut.Plot.allPositionsWithin)
        foreach (var step in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})
            if (CanStand(cell+step)) blocked.Add(cell+step);
        foreach (var cell in blocked) grid.SetBlocked(cell,true);
        ProbeTime+=hut.durationMs;
        Advance(ProbeTime);
        Advance(ProbeTime+1);
        if (!BuilderInside || Beds!=2 || HutComplete || PendingCelebration || StartHut()) return false;
        grid.SetBlocked(hut.Door,false);
        Advance(ProbeTime+2);
        Advance(ProbeTime+3);
        foreach (var cell in blocked) grid.SetBlocked(cell,false);
        Debug.Log($"EXIT_RETRY blocked={blocked.Count} released={AtDoor} beds={Beds}");
        return AtDoor && residents[1].cell==hut.Door && workers[1].gameObject.activeSelf &&
            !HasBuilder && !dirty && Beds==3 && Wood==3;
    }

    [System.Serializable]
    sealed class OldEnvelope { public string payload,checksum; }

    // Make old-format fixtures without the v5 fields. Never open a personal save.
    public bool MakeOldSites()
    {
        if (HasHut || Wood!=15 || !harvest.TrySpendWood(hut.wood)) return false;
        residents[0].cell=new Vector2Int(-2,1);
        residents[1].cell=new Vector2Int(-2,-1);
        foreach (int version in new[]{2,4})
        {
            var data=new CampSnapshot {
                schemaVersion=version,mapVersion=CampStore.MapVersion,revision=1,
                savedAtMs=WalkStart,hutStartedMs=WalkStart-3000,paidPlan=JsonUtility.ToJson(hut),
                residents=residents,harvest=harvest.Capture(),relocated=version==4,
                hutOrigin=new Vector2Int(-1,-3),hutTurns=version==4 ? 1 : 0
            };
            var payload=JsonUtility.ToJson(data);
            int start=payload.IndexOf(nameof(data.builderId),System.StringComparison.Ordinal);
            int end=payload.IndexOf(version==2 ? nameof(data.hutComplete) : nameof(data.relocated),System.StringComparison.Ordinal);
            var file=new OldEnvelope {payload=payload.Remove(start,end-start)};
            using(var sha=System.Security.Cryptography.SHA256.Create())
                file.checksum=System.Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(file.payload)));
            var folder=Path.Combine(Application.persistentDataPath,"IslandVillage","Legacy"+version);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder,"camp-0.json"),JsonUtility.ToJson(file));
        }
        return true;
    }

    public bool ResumeOldSite(bool rotated)
    {
        if (!ready || !Building || HasBuilder || HutStage!=2 || Beds!=2 || Wood!=3 ||
            relocated!=rotated || (rotated && !CheckRelocation()) || StartHut()) return false;
        ProbeTime=WalkStart+8000;
        Advance(ProbeTime,true);
        Debug.Log($"LEGACY_SITE rotated={rotated} wood={Wood} beds={Beds}");
        return HutComplete && PendingCelebration && !dirty && Wood==3 && Beds==3 && !HasBuilder;
    }

    public bool ProbeMoveFailure()
    {
        var origin = new Vector2Int(-1,-3);
        if (!ready || relocated || hutTurns!=0 || CurrentHutOrigin!=new Vector2Int(2,2) ||
            PreviewHutMove(origin,1)!=CampGrid.Site.Ready) return false;
        var before=hutModel.position;
        ShowMovePreview(origin,1);
        var worker=residents[0];
        residents[0].next=origin;
        residents[0].nextStepMs=1;
        bool blocked=!ConfirmMove() && Moving && !relocated;
        residents[0]=worker;
        if (!blocked) return false;
        using(File.OpenRead(Path.Combine(SaveDirectory(),"camp-0.json")))
        using(File.OpenRead(Path.Combine(SaveDirectory(),"camp-1.json")))
            if (ConfirmMove() || !SavePending || Moving || relocated || hutModel.position!=before ||
                !CanStand(origin) || CanStand(CurrentHutOrigin)) return false;
        Commit();
        Debug.Log("MOVE recheck and locked save rollback OK");
        return !SavePending && !relocated;
    }

    public bool CheckRelocation()
    {
        if (!ready || !relocated || hutTurns!=1 || CurrentHutOrigin!=new Vector2Int(-1,-3)) return false;
        var door = new Vector2Int(-2,-2);
        var shaderDoor = terrain.GetVector("_Door");
        if (!CanStand(door) || shaderDoor.x!=door.x || shaderDoor.y!=door.y ||
            Vector3.Distance(hutModel.position,new Vector3(-2+1.9248f,0,-2))>.001f ||
            Vector3.Angle(hutModel.forward,Vector3.right)>.1f) return false;
        foreach(var cell in hut.Plot.allPositionsWithin) if (!CanStand(cell)) return false;
        foreach(var cell in new RectInt(-1,-3,3,3).allPositionsWithin) if (CanStand(cell)) return false;
        Debug.Log($"RELOCATED origin={CurrentHutOrigin} turns={hutTurns} door={door} model={hutModel.position:F3}");
        return !SavePending;
    }

    public CampGrid.Site PreviewStatus => moveResult;
    public bool HasBuilder => builder>=0;
    public bool AtDoor => builder<0 && System.Array.Exists(residents,r=>r.cell==hut.Candidate(CurrentHutOrigin,hutTurns).door);
    public float T7Remaining => ChopRemaining(System.Array.IndexOf(resourceIds,"T7"),NowMs());

    public bool NaturalHouse(bool complete)
    {
        var origin=new Vector2Int(0,-4);
        if (!ready || Moving || dirty || Wood!=0 || Beds!=(complete ? 3 : 2) ||
            HutComplete!=complete || Building==complete || PendingCelebration!=complete ||
            CurrentHutOrigin!=origin || hutTurns!=2 || !CanStand(new Vector2Int(1,-1)) ||
            harvest.Read("T7").cuts!=4 || !IsResourceActive("T7") || Celebrations!=0) return false;
        foreach (var cell in hut.Candidate(origin,2).plot.allPositionsWithin)
            if (CanStand(cell)) return false;
        return true;
    }

    public bool PrepareCustom()
    {
        if (!ready || HasHut || Wood!=15) return false;
        // Keep the same paid plan but start construction on a different, rotated plot.
        residents[0].cell=new Vector2Int(-2,1);
        residents[1].cell=new Vector2Int(-2,-1);
        Advance(NowMs());
        if (StartHutAt(Vector2Int.zero,0) || Wood!=15 || HasHut) return false;
        return true;
    }

    public bool CustomState(bool complete)
    {
        Debug.Log($"CUSTOM start={hutStartedMs} turns={hutTurns} origin={CurrentHutOrigin} stage={HutStage}");
        return CheckRelocation() && !StartHutAt(hut.Plot.min,0) && !StartHut() &&
            HutComplete==complete && Building!=complete && PendingCelebration==complete &&
            (complete ? HutStage==5 && builder<0 : builder>=0 && HutStage<5 &&
                workers[builder].gameObject.activeSelf==(HutStage==0) && hutModel.gameObject.activeSelf==(HutStage!=0)) && Celebrations==0 &&
            Beds==(complete ? 3 : 2) && Wood==3 && Stone==4 && Grass==1;
    }

    public bool ReturnHome(int wood=6)
    {
        if (!CheckRelocation()) return false;
        ShowMovePreview(hut.Plot.min,0);
        return ConfirmMove() && CheckHome(wood);
    }

    public bool CheckHome(int wood)
    {
        if (!ready || CurrentHutOrigin!=hut.Plot.min || hutTurns!=0 || !CanStand(hut.Door) ||
            terrain.GetVector("_Door")!=new Vector4(3,1,0,0) || hutModel.forward!=Vector3.forward)
            return false;
        foreach (var cell in hut.Plot.allPositionsWithin) if (CanStand(cell)) return false;
        foreach (var cell in new RectInt(-1,-3,3,3).allPositionsWithin) if (!CanStand(cell)) return false;
        return !SavePending && Beds==3 && Wood==wood && Stone==4 && Grass==1;
    }

    public bool ProbeDetour(bool pair=false)
    {
        int wood=pair ? 9 : 6;
        if (!CheckHome(wood)) return false;
        // In the pair case only the SECOND route is cut. Checking just worker 0 must fail.
        int crossing=pair ? 1 : 0;
        residents[crossing].cell=new Vector2Int(-4,-2);
        residents[1-crossing].cell=new Vector2Int(-4,4);
        Advance(NowMs());
        if (pair)
        {
            selected=System.Array.IndexOf(resourceIds,"T9");
            Confirm();
            if (TargetOf(0)!="T9" || residents[0].nextStepMs==0) return false;
        }
        var other=harvest.Read("T9");
        selected=System.Array.IndexOf(resourceIds,"T8");
        Confirm();
        var origin=new Vector2Int(-1,-3);
        var job=harvest.Read("T8").job;
        var arrival=harvest.Read("T8").arrivalMs;
        if (job==0 || TargetOf(crossing)!="T8" || ShowMovePreview(origin,1)!=CampGrid.Site.Ready) return false;
        // Close the bypasses after the preview. The door remains reachable on the left.
        void Barrier(bool blocked)
        {
            foreach (int z in new[]{-4,1,2,3,4}) grid.SetBlocked(new Vector2Int(0,z),blocked);
        }
        Barrier(true);
        bool rejected=!ConfirmMove() && Moving && moveResult==CampGrid.Site.NoAccess &&
            CheckHome(wood) && harvest.Read("T8").job==job && harvest.Read("T9").job==other.job;
        Barrier(false);
        if (!rejected || !ConfirmMove() || !CheckRelocation()) return false;
        Advance(residents[crossing].nextStepMs);
        var task=harvest.Read("T8");
        var direct=harvest.Read("T9");
        Debug.Log($"MOVE detour worker={crossing} job={task.job} extraMs={task.arrivalMs-arrival} direct={direct.job} blockedRejected={rejected}");
        return task.job==job && task.arrivalMs>arrival && !SavePending &&
            direct.job==other.job && direct.arrivalMs==other.arrivalMs;
    }

    public bool PairSettled(int rounds) => CheckRelocation() && Wood==9+6*rounds &&
        harvest.Read("T8").cuts==2+rounds && harvest.Read("T9").cuts==rounds &&
        Beds==3 && Stone==4 && Grass==1 && Celebrations==0;

    public bool ProbeMove(CampGrid.Site expected)
    {
        if (PreviewHutMove(new Vector2Int(-4,-2),0)!=CampGrid.Site.Blocked ||
            !CanStand(new Vector2Int(-2,-1))) return false;
        for(int turn=0;turn<4;turn++)
        for(int z=1;z>=-4;z--)
        for(int x=-4;x<=2;x++)
        {
            var origin=new Vector2Int(x,z);
            var site=hut.Candidate(origin,turn);
            if (site.plot.Overlaps(hut.Plot) || PreviewHutMove(origin,turn)!=expected) continue;
            if (expected==CampGrid.Site.Blocked && origin!=new Vector2Int(-4,-2)) continue;
            if (expected==CampGrid.Site.NoAccess && CanStand(site.door)) continue;
            var before=hutModel.localToWorldMatrix;
            var result=ShowMovePreview(origin,turn);
            Debug.Log($"GHOST {result} origin={origin} turn={turn} door={site.door}");
            return result==expected && moveGhost && moveGhost.gameObject.activeSelf &&
                moveGhost!=hutModel && moveGhost.GetComponentInChildren<Collider>()==null &&
                hutModel.localToWorldMatrix==before && !SavePending;
        }
        return false;
    }

    public bool GhostHidden => moveGhost && !moveGhost.gameObject.activeSelf;

    public void CheckMoveIsolation()
    {
        var before = new bool[81];
        for (int i=0;i<81;i++) before[i]=CanStand(new Vector2Int(i%9-4,i/9-4));
        var start = residents[0].cell;
        var target = Cell(trees[System.Array.IndexOf(resourceIds,"T8")]);
        var route = grid.Route(start,target);
        var pose = hutModel.localToWorldMatrix;
        if (route==null || PreviewHutMove(hut.Plot.min,0)!=CampGrid.Site.Ready)
            throw new System.Exception("Missing initial route or own site");
        int allowed=0;
        for (int i=0;i<81;i++)
        for (int turn=0;turn<4;turn++)
        {
            var site = PreviewHutMove(new Vector2Int(i%9-4,i/9-4),turn);
            if (site==CampGrid.Site.Ready) allowed++;
            for (int j=0;j<81;j++)
                if (before[j]!=CanStand(new Vector2Int(j%9-4,j/9-4)))
                    throw new System.Exception("Move preview changed live occupancy");
            var after = grid.Route(start,target);
            if (after==null || route.Count!=after.Count || hutModel.localToWorldMatrix!=pose)
                throw new System.Exception("Move preview changed route or house");
            for (int j=0;j<route.Count;j++)
                if (route[j]!=after[j]) throw new System.Exception("Move preview changed route cells");
        }
        if (allowed==0 || allowed==324) throw new System.Exception("Missing preview cases");
        Debug.Log($"MOVE checked=324 allowed={allowed} routeSteps={route.Count}");
    }

    public bool BusyBuildRejected()
    {
        if (Wood!=15 || TargetOf(0)==null || TargetOf(1)==null) return false;
        var site=hut.Plot.min;
        return !StartHut() && !StartHutAt(site,0) && !HasHut && builder<0 &&
            Wood==15 && !dirty && CanStand(site);
    }

    public bool BuilderInTransit => builder>=0 && HutStage==0 && !hutModel.gameObject.activeSelf &&
        workers[builder].gameObject.activeSelf && TargetOf(builder)==null && builderPath.Length>0;
    public bool BuilderInside => builder>=0 && HutStage>0 && !workers[builder].gameObject.activeSelf &&
        TargetOf(builder)==null && hutModel.gameObject.activeSelf;

    public bool BuilderReleased(bool obstructed)
    {
        var door=hut.Door;
        int index=builder;
        if (!BuilderInside || index<0) return false;
        if (obstructed) residents[1-index].cell=door;
        Advance(hutStartedMs+hut.durationMs);
        var exit=residents[index].cell;
        Debug.Log($"BUILDER released={index} occupied={obstructed} exit={exit} door={door}");
        return builder<0 && workers[index].gameObject.activeSelf && workers[index].position==Position(exit) &&
            HutComplete && Beds==3 && CanStand(exit) && (exit!=door)==obstructed && !dirty;
    }

    public void AlignCompletion(string id)
    {
        var work = harvest.Read(id);
        if (!Building || work.job==0) throw new System.InvalidOperationException("Missing concurrent jobs");
        hutStartedMs = work.arrivalMs + work.workMs - hut.durationMs;
    }

    public bool CheckSparkClearance()
    {
        var roof = view.WorldToScreenPoint(hutModel.position+Vector3.up*2.2f);
        int oldHidden=0, hidden=0;
        for (int step=0; step<90; step++)
        {
            float t=step/90f;
            var label=RoofLabel(24*t);
            int oldCount=0;
            for(int i=0;i<SparkCount;i++)
            {
                float a=i*2.4f;
                var old=new Rect(roof.x+Mathf.Cos(a)*90*t,Screen.height-roof.y-16+
                    Mathf.Sin(a)*70*t+65*t*t,5,5);
                if(label.Contains(old.center)) oldCount++;
                if(label.Overlaps(SparkBounds(label,i,t))) hidden++;
            }
            if(oldCount==SparkCount) oldHidden++;
            if(step%15==0) Debug.Log($"SPARK step={step} oldCentersCovered={oldCount}");
        }
        Debug.Log($"SPARK oldAllCentersCoveredSteps={oldHidden} newIntersections={hidden}");
        return hidden==0;
    }

    public bool CheckDefaultFraming()
    {
        // A conservative upper bound for the unrotated, 45-degree startup camera.
        float clearance = Screen.height;
        foreach (var part in hutModel.GetComponentsInChildren<MeshRenderer>())
            clearance = Mathf.Min(clearance,Screen.height-view.WorldToScreenPoint(part.bounds.max).y);
        var label = CelebrationBounds;
        Debug.Log($"FRAMING size={view.orthographicSize} pivot={pivot.position} yaw={pivot.eulerAngles.y} roofMargin={clearance} label={label}");
        return view.orthographicSize==5 && pivot.position==Vector3.zero &&
            pivot.rotation==Quaternion.identity && clearance>=0 && clearance<Screen.height &&
            label.yMin>=38 && label.yMax<=Screen.height && label.xMin>=0 && label.xMax<=Screen.width;
    }
}

// Inject only into a disposable Windows build with a dedicated product name.
public class SaveProbe : MonoBehaviour
{
    static string recoveryProfile;
    public static string Profile => recoveryProfile ?? (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-staff") >= 0
        ? "Staff" : System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-naturalSite") >= 0
        ? "NaturalSite" : System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-customSite") >= 0
        ? "CustomSite" : System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-defaultView") >= 0
        ? "DefaultView" : System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-combined") >= 0
        ? "Combined" : "Player");

    // Copy only on the first run of each scenario. Restarts must read their own writes.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ForkProfile()
    {
        var args = System.Environment.GetCommandLineArgs();
        switch (args[System.Array.IndexOf(args,"-probe")+1])
        {
            case "rescueWait": recoveryProfile="RescueFirst"; Camp.ProbeTime=Camp.WalkStart; break;
            case "waitBuild": recoveryProfile="RescueFirst"; Camp.ProbeTime=Camp.WalkStart; return;
            case "waitConstruction": recoveryProfile="RescueFirst"; Camp.ProbeTime=Camp.WalkStart+6000; return;
            case "waitAdmit": case "occupiedMove": case "readOccupant":
                recoveryProfile="RescueFirst"; Camp.ProbeTime=Camp.WalkStart+20000; return;
            case "emptyHut": recoveryProfile="HutFirst"; Camp.ProbeTime=Camp.WalkStart; break;
            case "hutRescue": case "hutAdmit": case "readAfter":
            case "thirdSend":
                recoveryProfile="HutFirst"; Camp.ProbeTime=Camp.WalkStart+20000; return;
            case "thirdWalk": recoveryProfile="HutFirst"; Camp.ProbeTime=Camp.WalkStart+20166; return;
            case "thirdDone": recoveryProfile="HutFirst"; Camp.ProbeTime=Camp.WalkStart+30000; return;
            case "seedOld": recoveryProfile="SeedOld"; break;
            case "rescueUI": recoveryProfile="RescueUI"; break;
            case "rescueReload": recoveryProfile="RescueUI"; return;
            case "old2": recoveryProfile="Legacy2"; Camp.ProbeTime=Camp.WalkStart; return;
            case "old4": recoveryProfile="Legacy4"; Camp.ProbeTime=Camp.WalkStart; return;
            case "walkSite": recoveryProfile="WalkSite"; Camp.ProbeTime=Camp.WalkStart; break;
            case "walkResume": recoveryProfile="WalkSite"; Camp.ProbeTime=Camp.WalkStart+499; return;
        }
        if (recoveryProfile==null && !(Profile=="DefaultView" && System.Array.IndexOf(args,"hud")>=0) &&
            !(Profile=="Staff" && System.Array.IndexOf(args,"busyBuild")>=0) &&
            !(Profile=="CustomSite" && System.Array.IndexOf(args,"customStart")>=0) &&
            !(Profile=="Combined" && System.Array.IndexOf(args,"simultaneous")>=0)) return;
        var root = Path.Combine(Application.persistentDataPath,"IslandVillage");
        var destination = Path.Combine(root,Profile);
        Directory.CreateDirectory(destination);
        foreach (var slot in Directory.GetFiles(Path.Combine(root,"Player"),"camp-*.json"))
            File.Copy(slot,Path.Combine(destination,Path.GetFileName(slot)));
    }

    [RuntimeInitializeOnLoadMethod]
    static void Boot() => new GameObject("SaveProbe").AddComponent<SaveProbe>();

    IEnumerator Start()
    {
        yield return null;
        var c = FindFirstObjectByType<Camp>();
        var cam = c.GetComponentInChildren<Camera>();
        var args = System.Environment.GetCommandLineArgs();
        var stage = args[System.Array.IndexOf(args, "-probe") + 1];
        bool Idle() => !c.HasBuilder && c.TargetOf(0)==null && c.TargetOf(1)==null &&
            (!c.transform.Find("Tourist 3") || c.TargetOf(2)==null);
        void Send(string id = "T7")
        {
            Physics.SyncTransforms();
            c.Select(cam.WorldToScreenPoint(c.PickPoint(id)));
            c.Confirm();
        }
        void End(bool ok)
        {
            Debug.Log($"PROBE {stage} site={c.HutPreview()} pending={c.PendingCelebration} model={c.HutStage} complete={c.HutComplete} beds={c.Beds} wood={c.Wood} stone={c.Stone} grass={c.Grass} visible={c.IsResourceActive("T7")} idle={Idle()} ok={ok}");
            Application.Quit(ok ? 0 : 2);
        }
        if (stage == "selection")
        {
            cam.transform.parent.rotation = Quaternion.Euler(0,225,0);
            Physics.SyncTransforms();
            var overlap = cam.WorldToScreenPoint(c.PickPoint("S1"));
            foreach (var kind in new[]{"Tree","Rock","Tree","Grass"})
            {
                if (kind=="Grass") cam.transform.parent.rotation = Quaternion.identity;
                c.Select(kind=="Grass" ? cam.WorldToScreenPoint(c.PickPoint("G1")) : overlap);
                yield return new WaitForEndOfFrame();
                Debug.Log($"LABEL {c.SelectedKind} bounds={c.Axe}");
                if (c.SelectedKind!=kind || !Idle() || c.Axe.width<=0) { End(false); yield break; }
                if (System.Array.IndexOf(args,"-captureHud")>=0)
                {
                    var frame=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes("label-"+kind+".png",frame.EncodeToPNG());
                    Destroy(frame);
                }
            }
            End(c.Wood==0 && c.Stone==0 && c.Grass==0);
        }
        else if (stage == "walk")
        {
            if (c.Wood != 0 || !Idle()) { End(false); yield break; }
            Send();
            yield return new WaitForSecondsRealtime(.15f);
            End(c.Wood == 0 && !Idle());
        }
        else if (stage == "four")
        {
            if (c.Wood != 3 || !Idle()) { End(false); yield break; }
            AudioListener.volume = 0;
            bool capture = System.Array.IndexOf(args,"-captureHud") >= 0;
            void Snapshot(string name)
            {
                if (!capture) return;
                var frame=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(name+".png",frame.EncodeToPNG());
                Destroy(frame);
            }
            for (int i=0; i<3; i++)
            {
                Send();
                if (i==0)
                {
                    Send();
                    yield return new WaitForEndOfFrame();
                    Debug.Log($"MUTED reject={c.LastNotice} wood={c.Wood}");
                    if (c.LastNotice!="T7 already assigned" || c.Wood!=3 || c.VisibleGain!="")
                    { End(false); yield break; }
                    Snapshot("reject");
                }
                var deadline = Time.realtimeSinceStartup + 6;
                while (!Idle() && Time.realtimeSinceStartup < deadline) yield return null;
                if (i==0)
                {
                    yield return new WaitForEndOfFrame();
                    Debug.Log($"MUTED gain={c.VisibleGain} wood={c.Wood}");
                    if (c.VisibleGain!="Wood +3" || c.Wood!=6) { End(false); yield break; }
                    Snapshot("gain");
                    if (!Application.isBatchMode)
                    {
                        if (c.GetComponent<AudioSource>()) { End(false); yield break; }
                        AudioListener.volume=1;
                    }
                }
                else if (!Application.isBatchMode)
                {
                    var source = c.GetComponent<AudioSource>();
                    if (!source || c.GetComponents<AudioSource>().Length!=1) { End(false); yield break; }
                    var tap=typeof(Camp).GetMethod("PlayPickup",System.Reflection.BindingFlags.Instance |
                        System.Reflection.BindingFlags.NonPublic);
                    for(int n=0;n<8;n++) tap.Invoke(c,null);
                    var buffer=new float[1024];
                    float max=0;
                    var stop=Time.realtimeSinceStartup+.35f;
                    do {
                        yield return null;
                        AudioListener.GetOutputData(buffer,0);
                        foreach(var v in buffer) max=Mathf.Max(max,Mathf.Abs(v));
                    } while(Time.realtimeSinceStartup<stop);
                    Debug.Log($"PICKUP wood={c.Wood} peak={max} playing={source.isPlaying}");
                    if (max<.001f || max>.13f || source.isPlaying) { End(false); yield break; }
                }
            }
            End(c.Wood == 12 && c.IsResourceActive("T7") && Idle() && c.HutPreview()==CampGrid.Site.Blocked);
        }
        else if (stage == "five")
        {
            if (c.Wood != 12 || !c.IsResourceActive("T7") || !Idle()) { End(false); yield break; }
            Send();
            End(c.Wood == 12 && !Idle());
        }
        else if (stage == "read") End(c.Wood == 15 && !c.IsResourceActive("T7") && Idle() && c.HutPreview()==CampGrid.Site.Ready && c.CanStand(new Vector2Int(2,2)));
        else if (stage=="rescueUI")
        {
            var controls=c.GetComponent<CampInput>();
            controls.enabled=false;
            var handler=typeof(CampInput).GetMethod("Pointer",System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);
            void TapControl(Rect button)
            {
                if (button.width==0) throw new System.Exception("Missing camp control");
                var p=new Vector2(button.center.x,Screen.height-button.center.y);
                handler.Invoke(controls,new object[]{p,true,false});
                handler.Invoke(controls,new object[]{p,false,true});
            }
            void CaptureUI(string name)
            {
                if (System.Array.IndexOf(args,"-captureHud")<0) return;
                var shot=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(name+".png",shot.EncodeToPNG());
                Destroy(shot);
            }
            TapControl(c.RescueButton);
            if (c.SelectedKind!="Grass") { End(false); yield break; }
            TapControl(c.Axe);
            while (!Idle()) yield return null;
            yield return new WaitForEndOfFrame();
            CaptureUI("luggage");
            TapControl(c.RescueButton);
            if (c.Grass!=1 || c.transform.Find("Tourist 3")) { End(false); yield break; }
            TapControl(c.BuildButton);
            if (!c.Building) { End(false); yield break; }
            while (!c.HutComplete) yield return null;
            yield return new WaitForEndOfFrame();
            if (!c.PanelsSeparate) { End(false); yield break; }
            CaptureUI("assign-bed");
            TapControl(c.RescueButton);
            yield return new WaitForEndOfFrame();
            CaptureUI("third-tourist");
            if (!c.transform.Find("Tourist 3") || c.RescueButton.width!=0) { End(false); yield break; }
            Send("T8");
            Send("T9");
            Send("S1");
            yield return new WaitForEndOfFrame();
            CaptureUI("three-jobs");
            Debug.Log($"THREE jobs={c.TargetOf(0)},{c.TargetOf(1)},{c.TargetOf(2)}");
            End(c.TargetOf(0)!=null && c.TargetOf(1)!=null && c.TargetOf(2)!=null && !c.SavePending);
        }
        else if (stage=="rescueReload")
            End(c.transform.Find("Tourist 3") && Idle() && c.Wood==9 && c.Stone==2 && c.Grass==1 && c.Beds==3);
        else if (stage == "gather")
        {
            AudioListener.volume = 0;
            Send("S1");
            Send("G1");
            if (c.TargetOf(0)==null || c.TargetOf(1)==null) { End(false); yield break; }
            float deadline = Time.realtimeSinceStartup + 9;
            while (!Idle() && Time.realtimeSinceStartup < deadline) yield return null;
            Debug.Log($"COMBINED gain={c.VisibleGain} stone={c.Stone} grass={c.Grass}");
            if (!Idle() || c.VisibleGain!="Stone +2  Grass +1" || c.Stone!=2 || c.Grass!=1)
            { End(false); yield break; }
            // Offset the second job so the previous gain expires before settlement.
            yield return new WaitForSecondsRealtime(.45f);
            Send("S1");
            Send("S1");
            yield return new WaitForEndOfFrame();
            Debug.Log($"COEXIST reject={c.VisibleNotice} gain={c.VisibleGain}");
            if (c.VisibleNotice!="S1 already assigned" || c.VisibleGain!="Stone +2  Grass +1")
            { End(false); yield break; }
            if (System.Array.IndexOf(args,"-captureHud")>=0)
            {
                var frame=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes("combined.png",frame.EncodeToPNG());
                Destroy(frame);
            }
            deadline = Time.realtimeSinceStartup + 9;
            while (!Idle() && Time.realtimeSinceStartup < deadline) yield return null;
            Debug.Log($"NEXT gain={c.VisibleGain} stone={c.Stone}");
            if (c.VisibleGain!="Stone +2") { End(false); yield break; }
            yield return new WaitForSecondsRealtime(2.25f);
            Debug.Log($"EXPIRED gain='{c.VisibleGain}' reject='{c.VisibleNotice}'");
            End(c.VisibleGain=="" && c.VisibleNotice=="" && c.Wood == 15 && c.Stone == 4 && c.Grass == 1 && Idle());
        }
        else if (stage == "verify") End(c.Wood == 15 && c.Stone == 4 && c.Grass == 1 &&
            !c.IsResourceActive("T7") && !c.IsResourceActive("S1") && !c.IsResourceActive("G1") && Idle());
        else if (Profile=="RescueFirst" || Profile=="HutFirst") End(c.HousingStep(stage));
        else if (stage=="seedOld") End(Idle() && c.MakeOldSites());
        else if (stage=="old2" || stage=="old4") End(c.ResumeOldSite(stage=="old4"));
        else if (stage=="walkSite") End(Idle() && c.StartWalkProbe());
        else if (stage=="walkResume") End(c.ResumeWalkProbe());
        else if (stage=="busyBuild")
        {
            Send("T8");
            Send("T9");
            End(c.BusyBuildRejected());
        }
        else if (stage=="staffStart")
        {
            c.GetComponent<CampInput>().enabled=false;
            void BuilderFrame(string name)
            {
                if (System.Array.IndexOf(args,"-captureHud")<0) return;
                var shot=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes("builder-"+name+".png",shot.EncodeToPNG());
                Destroy(shot);
            }
            if (!Idle() || !c.StartHut() || !c.BuilderInTransit) { End(false); yield break; }
            yield return new WaitForSecondsRealtime(.25f);
            yield return new WaitForEndOfFrame();
            if (!c.BuilderInTransit || Idle()) { End(false); yield break; }
            BuilderFrame("approach");
            while (c.HutStage==0) yield return null;
            yield return new WaitForSecondsRealtime(.35f);
            yield return new WaitForEndOfFrame();
            BuilderFrame("inside");
            End(c.BuilderInside && c.Wood==9 && c.Beds==2);
        }
        else if (stage=="staffExit") End(c.BuilderReleased(true) && c.Wood==9);
        else if (stage == "simultaneous")
        {
            // Keep real wheel events from changing the baseline during a visible probe.
            c.GetComponent<CampInput>().enabled=false;
            if (!c.StartHut() || !c.BuilderInTransit) { End(false); yield break; }
            Send("T8");
            if (!c.BuilderInTransit) { End(false); yield break; }
            c.AlignCompletion("T8");
            float deadline = Time.realtimeSinceStartup+12;
            while (c.Wood==3 && !c.HutComplete && Time.realtimeSinceStartup<deadline)
                yield return new WaitForEndOfFrame();
            bool together = c.HutComplete && c.AtDoor && c.Celebrations==1 && c.Wood==6 &&
                c.VisibleGain=="Wood +3" && c.Beds==3 && Idle() && !c.SavePending;
            float peak=0;
            var buffer=new float[1024];
            float start=Time.realtimeSinceStartup;
            bool capture=System.Array.IndexOf(args,"-captureHud")>=0;
            do
            {
                AudioListener.GetOutputData(buffer,0);
                foreach(var v in buffer) peak=Mathf.Max(peak,Mathf.Abs(v));
                if (capture && Time.realtimeSinceStartup-start>.12f)
                {
                    var frame=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes("simultaneous.png",frame.EncodeToPNG());
                    Destroy(frame);
                    capture=false;
                }
                yield return new WaitForEndOfFrame();
            } while (Time.realtimeSinceStartup-start<.45f);
            Debug.Log($"SIMULTANEOUS together={together} peak={peak} celebrations={c.Celebrations}");
            bool framed = c.CheckDefaultFraming() && c.CheckSparkClearance();
            if (System.Array.IndexOf(args,"-captureHud")>=0)
            {
                while (Time.realtimeSinceStartup-start<.75f) yield return new WaitForEndOfFrame();
                var middle=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes("spark-middle.png",middle.EncodeToPNG());
                Destroy(middle);
                cam.orthographicSize=3;
                yield return new WaitForEndOfFrame();
                var near=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes("near-celebration.png",near.EncodeToPNG());
                Destroy(near);
                cam.orthographicSize=5;
            }
            End(framed && together && peak>.001f && peak<.25f && c.Celebrations==1 && !c.PendingCelebration);
        }
        else if (stage=="naturalDone") End(Idle() && c.NaturalHouse(true));
        else if (stage == "preview" || stage=="seedMove" || stage=="customStart" || stage=="naturalStart")
        {
            if (stage=="seedMove" && !c.ProbeMoveFailure()) { End(false); yield break; }
            var controls=c.GetComponent<CampInput>();
            controls.enabled=false;
            if (stage=="preview" || stage=="seedMove")
            foreach (var state in new[]{CampGrid.Site.Ready,CampGrid.Site.NoAccess,CampGrid.Site.Blocked})
            {
                if (!c.ProbeMove(state)) { End(false); yield break; }
                yield return new WaitForEndOfFrame();
                if (System.Array.IndexOf(args,"-captureHud")>=0)
                {
                    var frame=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes("preview-"+state+".png",frame.EncodeToPNG());
                    Destroy(frame);
                }
            }
            c.HideMovePreview();
            var handler=typeof(CampInput).GetMethod("Pointer",System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);
            void Point(Vector2 p,bool down=false,bool up=false) =>
                handler.Invoke(controls,new object[]{p,down,up});
            void Click(Rect r)
            {
                var p=new Vector2(r.center.x,Screen.height-r.center.y);
                Point(p,true);
                Point(p,false,true);
            }
            var cameraPose=cam.transform.localToWorldMatrix;
            if (stage=="naturalStart")
            {
                // Fresh profile. Use real worker movement and wait for actual harvest deadlines.
                for (int cut=0;cut<4;cut++)
                {
                    if (!Idle() || c.Wood!=3*cut) { End(false); yield break; }
                    Physics.SyncTransforms();
                    Vector2 tree=cam.WorldToScreenPoint(c.PickPoint("T7"));
                    Point(tree,true);
                    Point(tree,false,true);
                    Click(c.Axe);
                    if (Idle()) { End(false); yield break; }
                    if (cut==0)
                    {
                        if (c.T7Remaining!=0) { End(false); yield break; }
                        while (!Idle() && c.T7Remaining==0) yield return null;
                        float first=c.T7Remaining;
                        yield return new WaitForSecondsRealtime(.7f);
                        float later=c.T7Remaining;
                        Debug.Log($"CHOP start={first:F3} remaining={later:F3}");
                        if (later<=0 || later>=first) { End(false); yield break; }
                        if (System.Array.IndexOf(args,"-captureHud")>=0)
                        {
                            yield return new WaitForEndOfFrame();
                            var timer=ScreenCapture.CaptureScreenshotAsTexture();
                            File.WriteAllBytes("chop.png",timer.EncodeToPNG());
                            Destroy(timer);
                        }
                    }
                    if (cut==3) break;
                    while (!Idle()) yield return null;
                    if (c.T7Remaining!=0) { End(false); yield break; }
                }
                Click(c.ChooseSiteButton);
                Point(cam.WorldToScreenPoint(new Vector3(3,1,3)),true);
                Vector2 destinationCell=cam.WorldToScreenPoint(new Vector3(1,1,-3));
                Point(destinationCell);
                Point(destinationCell,false,true);
                Click(c.RotateButton);
                Click(c.RotateButton);
                Click(c.ConfirmMoveButton);
                bool shortage=c.Moving && !c.Building && c.Wood==9 && c.MoveTurns==2 &&
                    c.MoveOrigin==new Vector2Int(0,-4) && c.PreviewStatus==CampGrid.Site.NeedWood;
                Debug.Log($"NATURAL shortage={shortage} origin={c.MoveOrigin} status={c.PreviewStatus} wood={c.Wood}");
                if (!shortage) { End(false); yield break; }
                bool captureSite=System.Array.IndexOf(args,"-captureHud")>=0;
                void FrameSite(string name)
                {
                    if (!captureSite) return;
                    var shot=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(name+".png",shot.EncodeToPNG());
                    Destroy(shot);
                }
                yield return new WaitForEndOfFrame();
                FrameSite("site-short");
                while (!Idle()) yield return null;
                yield return new WaitForEndOfFrame();
                FrameSite("site-ready");
                Debug.Log($"NATURAL live={c.PreviewStatus} wood={c.Wood} default={c.HutPreview()}");
                if (!c.Moving || c.Wood!=12 || c.PreviewStatus!=CampGrid.Site.Ready ||
                    c.HutPreview()!=CampGrid.Site.Blocked || cam.transform.localToWorldMatrix!=cameraPose)
                { End(false); yield break; }
                Click(c.ConfirmMoveButton);
                End(c.NaturalHouse(false));
                yield break;
            }
            if (stage=="customStart")
            {
                if (!Idle() || !c.PrepareCustom()) { End(false); yield break; }
                void Drag(Vector3 target)
                {
                    Point(cam.WorldToScreenPoint(new Vector3(3,1,3)),true);
                    Point(cam.WorldToScreenPoint(target));
                    Point(cam.WorldToScreenPoint(target),false,true);
                }
                Click(c.ChooseSiteButton);
                Drag(new Vector3(1,1,1));
                if (!c.Moving || c.MoveOrigin!=Vector2Int.zero) { End(false); yield break; }
                Click(c.ConfirmMoveButton);
                if (!c.Moving || c.Wood!=15 || c.Building) { End(false); yield break; }
                Click(c.CancelButton);
                if (c.Moving || c.Wood!=15 || c.Building) { End(false); yield break; }
                Click(c.ChooseSiteButton);
                Drag(new Vector3(0,1,-2));
                Click(c.RotateButton);
                if (c.MoveOrigin!=new Vector2Int(-1,-3) || c.MoveTurns!=1 || c.Wood!=15 ||
                    cam.transform.localToWorldMatrix!=cameraPose) { End(false); yield break; }
                if (System.Array.IndexOf(args,"-captureHud")>=0)
                {
                    yield return new WaitForSecondsRealtime(.4f);
                    yield return new WaitForEndOfFrame();
                    var frame=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes("custom-site.png",frame.EncodeToPNG());
                    Destroy(frame);
                }
                Click(c.ConfirmMoveButton);
                End(!c.Moving && c.CustomState(false));
                yield break;
            }
            Vector2 roof=cam.WorldToScreenPoint(new Vector3(3,1,3));
            Point(roof,true);
            Point(roof,false,true);
            if (c.Moving || !c.HutMenu) { End(false); yield break; }
            if (System.Array.IndexOf(args,"-captureHud")>=0)
            {
                yield return new WaitForEndOfFrame();
                var menu=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes("hut-menu.png",menu.EncodeToPNG());
                Destroy(menu);
            }
            Click(c.CancelButton);
            if (c.Moving || c.HutMenu) { End(false); yield break; }
            Point(roof,true);
            Point(roof,false,true);
            Click(c.ConfirmMoveButton);
            if (!c.Moving || c.HutMenu || c.MoveTurns!=0 || c.MoveOrigin!=new Vector2Int(2,2))
            { End(false); yield break; }
            Click(c.CancelButton);
            Debug.Log("HUT_MENU cancel and confirm OK");
            Point(roof,true);
            yield return new WaitForSecondsRealtime(.55f);
            Point(roof);
            if (!c.Moving || c.MoveOrigin!=new Vector2Int(2,2)) { End(false); yield break; }
            Vector2 destination=cam.WorldToScreenPoint(new Vector3(0,1,-2));
            Point(destination);
            Point(destination,false,true);
            if (c.MoveOrigin!=new Vector2Int(-1,-3)) { End(false); yield break; }
            Click(c.RotateButton);
            if (c.MoveTurns!=1) { End(false); yield break; }
            if (stage=="seedMove")
            {
                Click(c.ConfirmMoveButton);
                End(!c.Moving && !c.ConfirmMove() && c.CheckRelocation() && c.Wood==6 && c.Beds==3);
                yield break;
            }
            yield return new WaitForEndOfFrame();
            if (System.Array.IndexOf(args,"-captureHud")>=0)
            {
                var frame=ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes("preview-gesture.png",frame.EncodeToPNG());
                Destroy(frame);
            }
            for(int i=0;i<3;i++) Click(c.RotateButton);
            if (c.MoveTurns!=0 || cam.transform.localToWorldMatrix!=cameraPose)
            { End(false); yield break; }
            var rig = cam.transform.parent;
            var rotation = rig.rotation;
            var zoom = cam.orthographicSize;
            var savedOrigin = c.MoveOrigin;
            Vector2 middle=cam.pixelRect.center;
            foreach (float size in new[]{3f,5f,7f})
            for(int yaw=0;yaw<360;yaw+=45)
            {
                cam.orthographicSize=size;
                rig.rotation=Quaternion.Euler(0,yaw,0);
                var pose=cam.transform.localToWorldMatrix;
                Vector2 offset=cam.WorldToScreenPoint(new Vector3(1,0,1))-cam.WorldToScreenPoint(Vector3.zero);
                Point(middle,true);
                Point(middle+offset);
                Point(middle+offset,false,true);
                if (c.MoveOrigin!=savedOrigin+Vector2Int.one || !c.Moving)
                    throw new System.Exception($"Move missed grid at {yaw}/{size}");
                Point(middle+offset,true);
                Point(middle,false,true);
                if (c.MoveOrigin!=savedOrigin || pose!=cam.transform.localToWorldMatrix)
                    throw new System.Exception($"Move drift at {yaw}/{size}");
            }
            rig.rotation=rotation;
            cam.orthographicSize=zoom;
            Debug.Log("MOVE_DRAG 24 views round trip");
            var beyond=new Vector2(Screen.width+10,middle.y);
            Point(middle,true);
            Point(beyond);
            if (!c.Moving || c.MoveOrigin!=savedOrigin) { End(false); yield break; }
            Point(middle+Vector2.right*(Screen.height/(2f*zoom)));
            if (c.MoveOrigin!=savedOrigin+Vector2Int.right) { End(false); yield break; }
            Point(beyond,false,true);
            if (!c.GhostHidden || c.SavePending || !Idle()) { End(false); yield break; }
            Point(roof,true);
            yield return new WaitForSecondsRealtime(.55f);
            Point(roof,false,true);
            if (!c.Moving || c.MoveOrigin!=new Vector2Int(2,2)) { End(false); yield break; }
            Debug.Log("MOVE_OUTSIDE reentry, release cancellation and fresh origin OK");
            Click(c.CancelButton);
            Debug.Log($"MOVE_INPUT origin={c.MoveOrigin} turns={c.MoveTurns} cancelled={c.GhostHidden}");
            End(c.GhostHidden && c.Wood==6 && c.Beds==3 && c.HutComplete && Idle());
        }
        else if (stage == "restored")
            End(c.Wood==6 && c.Beds==3 && c.HutComplete && !c.PendingCelebration &&
                c.Celebrations==0 && c.VisibleGain=="" && Idle());
        else if (stage=="readMove") End(c.CheckRelocation() && c.Wood==6 && c.Stone==4 &&
            c.Grass==1 && c.Beds==3 && Idle() && !c.PendingCelebration && c.Celebrations==0);
        else if (stage=="returnHome") End(Idle() && c.ReturnHome());
        else if (stage=="detour") End(Idle() && c.ProbeDetour());
        else if (stage=="detourDone") End(c.CheckRelocation() && Idle() && c.Wood==9 &&
            c.Beds==3 && c.Stone==4 && c.Grass==1 && c.Celebrations==0);
        else if (stage=="pairMove") End(Idle() && c.ReturnHome(9) && c.ProbeDetour(true));
        else if (stage=="redispatch")
        {
            if (!Idle() || !c.PairSettled(1)) { End(false); yield break; }
            Send("T8");
            Send("T9");
            End(c.TargetOf(1)=="T8" && c.TargetOf(0)=="T9" && !c.SavePending);
        }
        else if (stage=="pairDone") End(Idle() && c.PairSettled(2));
        else if (stage=="customResume") End(!Idle() && c.CustomState(false));
        else if (stage=="customDone") End(Idle() && c.AtDoor && c.CustomState(true));
        else if (stage == "start")
        {
            var dir = System.IO.Path.Combine(Application.persistentDataPath,"IslandVillage","Player");
            using (System.IO.File.OpenRead(System.IO.Path.Combine(dir,"camp-0.json")))
            using (System.IO.File.OpenRead(System.IO.Path.Combine(dir,"camp-1.json")))
            {
                if (!c.StartHut() || !c.SavePending || c.StartHut() || c.Wood!=3)
                { End(false); yield break; }
            }
            yield return new WaitForSecondsRealtime(4);
            End(!c.SavePending && c.Building && c.Beds==2 && c.Wood==3 && !c.StartHut());
        }
        else if (stage == "restart")
        {
            c.CheckMoveIsolation();
            bool reserved = true;
            for(int x=2;x<=4;x++) for(int z=2;z<=4;z++) reserved &= !c.CanStand(new Vector2Int(x,z));
            End(c.PendingCelebration && c.Celebrations==0 && c.HutStage==5 && c.HutComplete && c.Beds==3 && !c.Building && reserved && c.CanStand(new Vector2Int(3,1)) && !c.StartHut() &&
                c.Wood==3 && c.Stone==4 && c.Grass==1);
        }
        else if (stage == "hud")
        {
            bool capture = System.Array.IndexOf(args,"-captureHud") >= 0;
            bool valid = true;
            void Frame(string name)
            {
                if (!capture) return;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                if (!tex || tex.GetPixel(tex.width/2,tex.height/2).maxColorComponent < .01f)
                    valid=false;
                if (!tex) return;
                File.WriteAllBytes((Profile=="DefaultView" ? "default-" : "")+name+".png",tex.EncodeToPNG());
                Destroy(tex);
            }
            var input = c.GetComponent<CampInput>();
            var pointer = typeof(CampInput).GetMethod("Pointer",System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);
            void Press(Vector2 p,bool down) => pointer.Invoke(input,new object[]{p,down,!down});
            void Tap(Vector2 p) { Press(p,true); Press(p,false); }
            Vector2 Center(Rect r) => new Vector2(r.center.x, Screen.height-r.center.y);
            yield return new WaitForSecondsRealtime(.4f);
            yield return new WaitForEndOfFrame();
            Frame("pending");
            if (!c.PendingCelebration || c.Celebrations!=0 || c.Beds!=3) { End(false); yield break; }
            if (Profile=="DefaultView")
            {
                var marker = Center(c.Marker);
                if (!cam.pixelRect.Contains(marker)) { End(false); yield break; }
                Tap(marker);
                Tap(marker);
            }
            else
            {
                var pivot = cam.transform.parent;
                var original = pivot.rotation;
                var size = cam.orthographicSize;
                foreach (float zoom in new[]{3f,5f,7f})
                {
                    cam.orthographicSize = zoom;
                    for(int angle=0;angle<360;angle+=45)
                    {
                        pivot.rotation = original * Quaternion.Euler(0,angle,0);
                        yield return new WaitForEndOfFrame();
                        var r = c.Marker;
                        bool overlap = r.Overlaps(c.BuildButton) || r.Overlaps(new Rect(8,40,306,28))
                            || r.Overlaps(new Rect(8,8,Screen.width-16,30));
                        Debug.Log($"ORBIT zoom={zoom} yaw={angle} marker={r} overlap={overlap}");
                        if (overlap || !c.PendingCelebration) valid=false;
                        Frame($"orbit-{zoom}-{angle}");
                        if (zoom==5)
                        {
                            foreach (string id in new[]{"T8","T9"})
                            {
                                Vector2 point = cam.WorldToScreenPoint(c.PickPoint(id));
                                Tap(point);
                                float rise = 2.3f - (id=="T8" ? 1.55f : 2f)*.775f;
                                Vector2 anchor = cam.WorldToScreenPoint(c.PickPoint(id)+Vector3.up*rise);
                                bool picked = c.Axe.width>0 && Vector2.Distance(anchor,
                                    new Vector2(c.Axe.center.x,Screen.height-c.Axe.yMax))<1;
                                Debug.Log($"HUT_PICK yaw={angle} id={id} point={point} picked={picked}");
                                if (!picked || !Idle() || !c.PendingCelebration) valid=false;
                                c.Select(new Vector2(-Screen.width,-Screen.height));
                            }
                        }
                    }
                }
                // Face the hut along screen-right, then pan until only half the label remains.
                var home = pivot.position;
                cam.orthographicSize = 3;
                pivot.rotation = original * Quaternion.Euler(0,-45,0);
                var middle = cam.pixelRect.center;
                void Pan(float dx)
                {
                    Press(middle,true);
                    Press(middle+Vector2.right*dx,false);
                }
                Pan(Screen.width-Center(c.Marker).x);
                yield return new WaitForEndOfFrame();
                var edge = c.Marker;
                if (Mathf.Abs(edge.center.x-Screen.width)>1 || pivot.position==home) valid=false;
                Frame("half-marker");
                var inside = new Vector2(Screen.width-12,Center(edge).y);
                var outside = inside+Vector2.right*24;
                Tap(outside);
                Press(inside,true);
                Press(outside,false);
                Pan(edge.width);
                if (c.Marker.xMin<=Screen.width || !c.PendingCelebration) valid=false;
                Tap(inside);
                Pan(-edge.width);
                Debug.Log($"EDGE half={edge} restored={c.Marker} pending={c.PendingCelebration}");
                if (!c.PendingCelebration || !c.Marker.Contains(new Vector2(inside.x,Screen.height-inside.y))) valid=false;
                Tap(inside);
                if (c.PendingCelebration) valid=false;
                Tap(inside);
                cam.orthographicSize = size;
                pivot.rotation = original;
                pivot.position = home;
                yield return new WaitForEndOfFrame();
            }
            var audio = new float[1024];
            float peak=0;
            float until = Time.realtimeSinceStartup+.35f;
            do {
                yield return null;
                AudioListener.GetOutputData(audio,0);
                foreach(var value in audio) peak=Mathf.Max(peak,Mathf.Abs(value));
            } while(Time.realtimeSinceStartup<until);
            yield return new WaitForEndOfFrame();
            Frame("celebrate");
            var before=cam.transform.parent.position;
            var origin=new Vector2(Screen.width*.45f,Screen.height*.5f);
            Press(origin,true);
            Press(origin+Vector2.right*60,false);
            Physics.SyncTransforms();
            Tap(cam.WorldToScreenPoint(c.PickPoint("T8")));
            Tap(Center(c.Axe));
            bool sent=!Idle();
            yield return new WaitForEndOfFrame();
            Frame("dispatch");
            Debug.Log($"HUD profile={Profile} peak={peak} moved={cam.transform.parent.position!=before} sent={sent} effects={c.Celebrations}");
            End(valid && sent && cam.transform.parent.position!=before && c.Celebrations==1 && !c.PendingCelebration && c.Beds==3);
        }
        else if (stage == "ack")
        {
            if (!c.PendingCelebration || !c.AcknowledgeHut() || c.AcknowledgeHut()) { End(false); yield break; }
            yield return null;
            yield return null;
            End(c.Celebrations==1 && !c.PendingCelebration && c.Beds==3 && !c.SavePending);
        }
        else if (stage == "quiet") End(!c.PendingCelebration && c.Celebrations==0 && c.Beds==3 && c.HutComplete);
        else End(false);
    }
}

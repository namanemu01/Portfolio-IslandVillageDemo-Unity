using System;
using System.IO;
using Island.Domain.Gathering;
using Island.Domain.Housing;
using UnityEngine;

public sealed partial class Camp
{
    CampStore store;
    CampSnapshot.Resident[] residents;
    bool ready, dirty;
    float retryAt;
    string saveStatus;

    static string SaveDirectory()
    {
#if UNITY_EDITOR
        // Batch copies must never load or overwrite a developer's Play Mode profile.
        if (Application.isBatchMode)
            return Path.Combine(Application.dataPath, "..", "Logs", "TestProfile");
        const string profile = "Editor";
#elif CAMP_SAVE_PROBE
        string profile = SaveProbe.Profile;
#else
        const string profile = "Player";
#endif
        return Path.Combine(Application.persistentDataPath, "IslandVillage", profile);
    }

    static Vector3 Position(Vector2Int cell) => new Vector3(cell.x, .6f, cell.y);

    int builder = -1;
    Vector2Int[] builderPath;

    CampGrid.Site PlanBuilder(CampGrid.House site, Vector2Int[] positions, out int chosen, out Vector2Int[] path)
    {
        chosen = -1;
        path = null;
        var check = grid.PreviewPlacement(site,positions,-1,out var future);
        if (check!=CampGrid.Site.Ready) return check;
        bool idle = false;
        for (int i=0;i<positions.Length;i++)
        {
            if (!Available(i)) continue;
            idle = true;
            var route = future.Route(positions[i],site.door,exact:true);
            if (route==null || (path!=null && path.Length<=route.Count)) continue;
            chosen = i;
            path = route.ToArray();
        }
        return chosen>=0 ? CampGrid.Site.Ready : idle ? CampGrid.Site.NoAccess : CampGrid.Site.NoWorker;
    }

    bool AssignBuilder(CampGrid.House site, Vector2Int[] positions)
    {
        var result = PlanBuilder(site,positions,out int chosen,out var path);
        if (result==CampGrid.Site.NoWorker) Notify("Both busy. Try again later.");
        if (result!=CampGrid.Site.Ready || !harvest.TrySpendWood(hut.wood)) return false;
        builder = chosen;
        builderPath = path;
        return true;
    }

    // The single reserved house cannot move until complete. Gathering can only open more cells.
    // Replay the same walk from the saved origin, even after an offline interruption.
    void DrawBuilder(long now)
    {
        var actor = workers[builder];
        actor.gameObject.SetActive(now<hutStartedMs);
        if (now>=hutStartedMs) return;
        long elapsed = Math.Max(0L,now-hutStartedMs+(builderPath.Length+1)*StepMs);
        int step = (int)(elapsed/StepMs);
        var from = step==0 ? residents[builder].cell : builderPath[step-1];
        var to = step<builderPath.Length ? builderPath[step] :
            Vector2Int.Max(CurrentHutOrigin,Vector2Int.Min(from,hut.Candidate(CurrentHutOrigin,hutTurns).plot.max-Vector2Int.one));
        actor.position = Vector3.Lerp(Position(from),Position(to),(elapsed%StepMs)/(float)StepMs);
    }

    bool TryHouseExit(out Vector2Int exit)
    {
        var site = hut.Candidate(CurrentHutOrigin,hutTurns);
        bool Free(Vector2Int cell)
        {
            if (!grid.CanStand(cell)) return false;
            for (int i=0;i<residents.Length;i++)
                if (i!=builder && (residents[i].cell==cell ||
                    (residents[i].nextStepMs!=0 && residents[i].next==cell))) return false;
            return true;
        }
        exit = site.door;
        if (!Free(exit))
        {
            int best=int.MaxValue;
            foreach (var cell in site.plot.allPositionsWithin)
            foreach (var delta in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})
            {
                var option = cell+delta;
                int distance = (option-site.door).sqrMagnitude;
                if (distance>=best || !Free(option)) continue;
                best=distance;
                exit=option;
            }
            if (best==int.MaxValue) return false;
        }
        return true;
    }

    bool ReleaseBuilder()
    {
        if (builder<0) return true; // Pre-B2 timer-only construction.
        if (!TryHouseExit(out var exit)) return false;
        residents[builder].cell=exit;
        workers[builder].position=Position(exit);
        workers[builder].gameObject.SetActive(true);
        builder=-1;
        builderPath=null;
        return true;
    }

    const string Companion = "R3";

    internal bool RescueCompanion()
    {
        if (!ready || dirty || !housing.Rescue(Companion,true)) return false;
        Commit();
        return true;
    }

    internal bool AdmitCompanion()
    {
        if (!ready || dirty || !HutComplete || !TryHouseExit(out var exit) ||
            housing.Admit(Companion,HousingRoster.FirstHut,0)!=HousingRoster.Admission.Assigned)
            return false;
        AddCompanion(new CampSnapshot.Resident { id=Companion, cell=exit });
        Commit();
        return true;
    }

    void AddCompanion(CampSnapshot.Resident person)
    {
        Array.Resize(ref workers,3);
        Array.Resize(ref workerIds,3);
        Array.Resize(ref residents,3);
        workerIds[2]=Companion;
        residents[2]=person;
        workers[2]=Shape("Tourist 3",PrimitiveType.Capsule,Position(person.cell),Vector3.one*.5f,Paint("F27962"));
    }

    static HousingRoster ReadHousing(CampSnapshot data)
    {
        if (data.roster==null)
        {
            var legacy=HousingRoster.StartCamp();
            if (data.hutComplete) legacy.CompleteHut();
            return legacy;
        }
        var restored=HousingRoster.Restore(data.hutComplete,data.roster);
        if (!restored.CanWork("R1") || !restored.CanWork("R2") ||
            !Array.Exists(data.roster,p=>p.id==Companion && p.adult))
            throw new InvalidDataException("Invalid camp residents");
        return restored;
    }

    void Validate(CampSnapshot data, HarvestMap map)
    {
        // Validate both slots before choosing one, including duplicate beds and residents.
        var roster=ReadHousing(data);
        var ids=roster.CanWork(Companion) && !data.legacyRoster ? new[]{"R1","R2",Companion} : workerIds;
        if (data.residents == null || data.residents.Length != ids.Length)
            throw new InvalidDataException("Resident count mismatch");
        var rules = HarvestRules.Restore(map, NowMs, data.harvest);
        var cells = new CampGrid();
        cells.SetBlocked(Vector2Int.zero, true);
        foreach (var node in map.nodes)
        {
            if (rules.Occupied(node.id)) cells.SetBlocked(new Vector2Int(node.x,node.z), true);
            var state = rules.Read(node.id);
            if (state.job != 0 && Array.IndexOf(ids, state.worker) < 0)
                throw new InvalidDataException("Unknown worker");
        }
        if (data.pendingCelebration && !data.hutComplete) throw new InvalidDataException("Premature completion");
        if ((data.hutComplete && data.hutStartedMs == 0) || data.hutStartedMs < 0 || (data.hutStartedMs > 0) != !string.IsNullOrEmpty(data.paidPlan))
            throw new InvalidDataException("Invalid construction record");
        if (data.hutStartedMs > 0)
        {
            var plan = HutPlan.Parse(data.paidPlan, legacy:true);
            var site = plan.Candidate(data.relocated ? data.hutOrigin : plan.Plot.min,data.hutTurns);
            if (data.relocated && (data.hutOrigin.x < -4 || data.hutOrigin.x > 4 ||
                data.hutOrigin.y < -4 || data.hutOrigin.y > 4 || CoversMat(site) ||
                cells.PreviewPlacement(site,Array.ConvertAll(data.residents,r=>r.cell))!=CampGrid.Site.Ready))
                throw new InvalidDataException("Invalid moved footprint or entrance");
            foreach (var cell in site.plot.allPositionsWithin)
            {
                if (!cells.CanStand(cell)) throw new InvalidDataException("Occupied hut plot");
                cells.SetBlocked(cell,true);
            }
            if (!string.IsNullOrEmpty(data.builderId))
            {
                int index = Array.FindIndex(data.residents,r=>r.id==data.builderId);
                if (index<0 || Array.IndexOf(workerIds,data.builderId)<0 ||
                    rules.TargetOf(data.builderId)!=null || data.residents[index].nextStepMs!=0)
                    throw new InvalidDataException("Invalid builder");
                var previous = data.residents[index].cell;
                foreach (var cell in data.builderPath)
                {
                    if (!cells.CanStand(cell) || (cell-previous).sqrMagnitude!=1)
                        throw new InvalidDataException("Invalid builder route");
                    previous=cell;
                }
                if (previous!=site.door) throw new InvalidDataException("Missing site entrance");
            }
        }
        foreach (var id in ids)
        {
            int index = Array.FindIndex(data.residents, r => r.id == id);
            if (index < 0) throw new InvalidDataException("Missing worker");
            var r = data.residents[index];
            if (!cells.CanStand(r.cell)) throw new InvalidDataException("Invalid worker cell");
            string target = rules.TargetOf(id);
            if (r.nextStepMs != 0)
            {
                if (target == null || !cells.CanStand(r.next) || (r.next-r.cell).sqrMagnitude != 1 ||
                    r.nextStepMs <= 0 || r.nextStepMs > rules.Read(target).arrivalMs)
                    throw new InvalidDataException("Invalid movement");
            }
            else if (target != null && (r.cell-Cell(trees[Array.IndexOf(resourceIds,target)])).sqrMagnitude != 1)
                throw new InvalidDataException("Worker is not beside target");
        }
    }

    void OpenCamp(HarvestMap map)
    {
        store = new CampStore(SaveDirectory());
        residents = new CampSnapshot.Resident[workerIds.Length];
        try
        {
            var data = store.Load(state => Validate(state,map));
            if (data != null)
            {
                harvest = HarvestRules.Restore(map, NowMs, data.harvest);
                housing = ReadHousing(data);
            }
            for (int i=0; i<workers.Length; i++)
            {
                string id = workerIds[i];
                residents[i] = data == null
                    ? new CampSnapshot.Resident { id = id, cell = Cell(workers[i]) }
                    : Array.Find(data.residents, r => r.id == id);
            }
            for (int i=0; i<trees.Length; i++)
                if (!harvest.Occupied(resourceIds[i])) ClearTree(i);
            if (data != null && data.hutStartedMs > 0)
            {
                PendingCelebration = data.pendingCelebration;
                hutStartedMs = data.hutStartedMs;
                hut = HutPlan.Parse(data.paidPlan, legacy:true);
                relocated = data.relocated;
                hutOrigin = data.hutOrigin;
                hutTurns = data.hutTurns;
                builder = Array.IndexOf(workerIds,data.builderId);
                builderPath = data.builderPath;
                ReserveHut();
                if (housing.CanWork(Companion))
                {
                    var person=Array.Find(data.residents,r=>r.id==Companion);
                    if (data.legacyRoster)
                    {
                        if (!TryHouseExit(out var exit)) exit=hut.Candidate(CurrentHutOrigin,hutTurns).door;
                        person=new CampSnapshot.Resident { id=Companion,cell=exit };
                    }
                    AddCompanion(person);
                }
            }
            if (store.Recovered) saveStatus = "Recovered previous save";
            ready = true;
            if (data == null) Commit();
            Advance(NowMs(),true);
        }
        catch (Exception error)
        {
            ready = false;
            saveStatus = "Save unavailable. Files preserved. Restart after checking saves.";
            Debug.LogError(error);
        }
    }

    void ClearTree(int target)
    {
        trees[target].gameObject.SetActive(false);
        grid.SetBlocked(Cell(trees[target]), false);
        if (selected == target) selected = -1;
    }

    void Commit()
    {
        if (!ready) return;
        try
        {
            store.Save(new CampSnapshot {
                roster = housing.Population>2 ? housing.Capture() : null,
                builderId = builder<0 ? null : workerIds[builder], builderPath = builderPath,
                relocated = relocated, hutOrigin = hutOrigin, hutTurns = hutTurns,
                hutStartedMs = hutStartedMs, hutComplete = HutComplete, pendingCelebration = PendingCelebration, paidPlan = HasHut ? JsonUtility.ToJson(hut) : null,
                savedAtMs = NowMs(), residents = residents, harvest = harvest.Capture()
            });
            if (dirty) saveStatus = null;
            dirty = false;
        }
        catch (Exception error)
        {
            if (!dirty) Debug.LogWarning(error);
            dirty = true;
            retryAt = Time.unscaledTime + 3;
            saveStatus = "Save failed. New jobs paused. Retrying...";
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (!ready) return;
        if (paused) Commit();
        else Advance(NowMs(),true);
    }

    void OnApplicationQuit() { if (dirty) Commit(); }
    void Update()
    {
        if (!ready) return;
        Advance(NowMs());
        if (dirty && Time.unscaledTime >= retryAt) Commit();
        if (playAfterSave && !dirty) Celebrate();
    }

    // Use scheduled cell crossings, not the frame time, when resuming after an interruption.
    void Advance(long now, bool resumed = false)
    {
        bool changed = false;
        bool stepped = false;
        if (Building && Progress(hutStartedMs,now,hut.durationMs) == 100 && ReleaseBuilder())
        {
            housing.CompleteHut();
            PendingCelebration = resumed;
            playAfterSave = !resumed;
            previewLabel = null;
            changed = true;
        }
        while (true)
        {
            int next = -1;
            long due = long.MaxValue, order = long.MaxValue;
            for (int i=0; i<workers.Length; i++)
            {
                var key = TargetOf(i);
                if (key == null) continue;
                var task = harvest.Read(key);
                long time = residents[i].nextStepMs;
                if (time == 0) time = task.arrivalMs + task.workMs;
                if (time <= now && (time < due || (time == due && task.job < order)))
                {
                    next = i;
                    due = time;
                    order = task.job;
                }
            }
            if (next < 0) break;
            string id = TargetOf(next);
            int target = Array.IndexOf(resourceIds, id);
            ref var resident = ref residents[next];
            if (resident.nextStepMs == 0)
            {
                int wood = Wood, stone = Stone, grass = Grass;
                if (!harvest.Finish(id,order)) break;
                if (!resumed) RecordGain(Wood-wood, Stone-stone, Grass-grass);
                changed = true;
                if (!harvest.Occupied(id)) ClearTree(target);
            }
            else
            {
                resident.cell = resident.next;
                stepped = true;
                resident.nextStepMs = 0;
                var path = grid.Route(resident.cell, Cell(trees[target]));
                if (path == null)
                {
                    changed = true;
                    harvest.Cancel(id,order);
                    Notify("Route blocked. Job cancelled.");
                }
                else
                {
                    long arrival = due + path.Count * StepMs;
                    if (arrival != harvest.Read(id).arrivalMs)
                    {
                        harvest.Reroute(id, order, arrival);
                        changed = true;
                    }
                    if (path.Count == 0) changed = true;
                    if (path.Count > 0)
                    {
                        resident.next = path[0];
                        resident.nextStepMs = due + StepMs;
                    }
                }
            }
        }
        for (int i=0; i<workers.Length; i++)
        {
            if (i==builder) { DrawBuilder(now); continue; }
            var r = residents[i];
            workers[i].position = r.nextStepMs == 0 ? Position(r.cell) :
                Vector3.Lerp(Position(r.cell), Position(r.next), 1f-(r.nextStepMs-now)/(float)StepMs);
        }
        ShowConstruction(now);
        if (changed) Commit();
        if (Moving && (stepped || changed || dirty)) ShowMovePreview(MoveOrigin,MoveTurns);
    }
}

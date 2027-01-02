using System;
using System.IO;
using UnityEngine;
using Island.Domain.Gathering;

static class SaveCases
{
    [Serializable]
    sealed class FutureFile
    {
        public string payload, checksum;
    }

    static void Require(bool condition)
    {
        if (!condition) throw new Exception("Save invariant failed");
    }

    public static void Run()
    {
        var folder = Path.Combine(Application.dataPath, "../Logs", Guid.NewGuid().ToString("N"));
        var map = JsonUtility.FromJson<HarvestMap>(Resources.Load<TextAsset>("CampTrees").text);
        var rules = new HarvestRules(map, () => 1000L);
        CampSnapshot Capture() => new CampSnapshot {
            harvest = rules.Capture(), savedAtMs = 1000,
            residents = new[] { new CampSnapshot.Resident { id="R1", cell=new Vector2Int(-2,-1) } }
        };
        void Validate(CampSnapshot data) => HarvestRules.Restore(map, () => 1000L, data.harvest);
        var store = new CampStore(folder);
        Require(store.Load(Validate) == null);
        store.Save(Capture());
        long job = rules.Begin("T7","R1",1000);
        store.Save(Capture());
        Require(new CampStore(folder).Load(Validate).revision == 2);
        Require(new CampStore(folder+"-other").Load(Validate) == null);
        Debug.Log("PASS independent saves and newest slot");

        var a = Path.Combine(folder,"camp-0.json");
        var b = Path.Combine(folder,"camp-1.json");
        var bytes = File.ReadAllBytes(b);
        using (var file = new FileStream(b,FileMode.Open,FileAccess.Write)) file.SetLength(bytes.Length/2);
        var fallback = new CampStore(folder);
        Require(fallback.Load(Validate).revision == 1 && fallback.Recovered);
        fallback.Save(Capture());
        var repaired = new CampStore(folder).Load(Validate);
        Require(HarvestRules.Restore(map, () => 1000L, repaired.harvest).Read("T7").job == job);
        Debug.Log("PASS interrupted write fallback");

        File.WriteAllText(a,"broken");
        File.WriteAllText(b,"incomplete");
        var bad = new CampStore(folder);
        try { bad.Load(Validate); throw new Exception("Expected refusal"); }
        catch (InvalidDataException) { }
        try { bad.Save(Capture()); throw new Exception("Expected write lock"); }
        catch (InvalidOperationException) { }
        Require(File.ReadAllText(a)=="broken" && File.ReadAllText(b)=="incomplete");
        Debug.Log("PASS damaged slots preserved");

        var retry = new CampStore(folder+"-retry");
        retry.Load(Validate);
        retry.Save(Capture());
        string path = Path.Combine(folder+"-retry","camp-1.json");
        using (var held = new FileStream(path,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None))
        {
            try { retry.Save(Capture()); throw new Exception("Expected write error"); }
            catch (IOException) { }
        }
        retry.Save(Capture());
        Require(new CampStore(folder+"-retry").Load(Validate).revision == 2);
        Debug.Log("PASS failed write retry");

        var legacy = Capture();
        legacy.schemaVersion = 1;
        legacy.mapVersion = 1;
        legacy.revision = 4;
        legacy.harvest.wood = 9;
        legacy.harvest.trees = Array.FindAll(legacy.harvest.trees, t => t.id != "S1" && t.id != "G1");
        var envelope = new FutureFile { payload = JsonUtility.ToJson(legacy) };
        using (var sha = System.Security.Cryptography.SHA256.Create())
            envelope.checksum = Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(envelope.payload)));
        var legacyFolder = folder + "-v1";
        Directory.CreateDirectory(legacyFolder);
        var legacyPath = Path.Combine(legacyFolder,"camp-0.json");
        File.WriteAllText(legacyPath, JsonUtility.ToJson(envelope));
        var upgraded = new CampStore(legacyFolder);
        var migrated = upgraded.Load(Validate);
        var restored = HarvestRules.Restore(map, () => 1000L, migrated.harvest);
        Require(restored.Wood == 9 && restored.Stone == 0 && restored.Occupied("S1") && restored.Occupied("G1") &&
            restored.Read("T7").job == legacy.harvest.trees[0].job);
        upgraded.Save(migrated);
        Require(new CampStore(legacyFolder).Load(Validate).revision == 5 &&
            File.ReadAllText(legacyPath) == JsonUtility.ToJson(envelope));
        Debug.Log("Migration v1 passed");

        legacy.mapVersion = 2;
        legacy.harvest = Capture().harvest;
        legacy.harvest.trees = Array.FindAll(legacy.harvest.trees, t => t.id != "G1");
        legacy.residents[0].cell = new Vector2Int(-1,-3);
        envelope.payload = JsonUtility.ToJson(legacy);
        using (var sha = System.Security.Cryptography.SHA256.Create())
            envelope.checksum = Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(envelope.payload)));
        Directory.CreateDirectory(folder+"-v2");
        File.WriteAllText(Path.Combine(folder+"-v2","camp-0.json"), JsonUtility.ToJson(envelope));
        var v2 = new CampStore(folder+"-v2").Load(Validate);
        Require(!HarvestRules.Restore(map, () => 1000L, v2.harvest).Occupied("G1") && v2.harvest.grass == 0);
        Debug.Log("Migration v2 occupied passed");

        // Fixed-site A4 JSON predates all three relocation fields.
        var fixedHome = Capture();
        fixedHome.schemaVersion=2;
        fixedHome.mapVersion=CampStore.MapVersion;
        fixedHome.revision=1;
        fixedHome.hutStartedMs=1;
        fixedHome.hutComplete=true;
        fixedHome.paidPlan=Resources.Load<TextAsset>("FirstHut").text;
        string oldPayload=JsonUtility.ToJson(fixedHome);
        int first=oldPayload.IndexOf(nameof(CampSnapshot.relocated),StringComparison.Ordinal);
        int last=oldPayload.IndexOf(nameof(CampSnapshot.hutComplete),StringComparison.Ordinal);
        oldPayload=oldPayload.Remove(first,last-first);
        var placementFolder=folder+"-placement";
        Directory.CreateDirectory(placementFolder);
        void Slot(string payload,int slot)
        {
            var file=new FutureFile {payload=payload};
            using(var sha=System.Security.Cryptography.SHA256.Create())
                file.checksum=Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(payload)));
            File.WriteAllText(Path.Combine(placementFolder,$"camp-{slot}.json"),JsonUtility.ToJson(file));
        }
        Slot(oldPayload,0);
        var placements=new CampStore(placementFolder);
        var home=placements.Load(Validate);
        Require(!home.relocated && home.hutTurns==0 && home.paidPlan==fixedHome.paidPlan);
        home.relocated=true;
        home.hutTurns=4;
        home.revision=2;
        Slot(JsonUtility.ToJson(home),1);
        home=placements.Load(Validate);
        Require(placements.Recovered && home.revision==1 && !home.relocated);
        for(int turn=0;turn<4;turn++)
        {
            home.relocated=true;
            home.hutOrigin=new Vector2Int(-1,-3);
            home.hutTurns=turn;
            placements.Save(home);
            Require(home.schemaVersion==3);
            home=placements.Load(Validate);
            Require(home.relocated && home.hutTurns==turn && home.hutOrigin==new Vector2Int(-1,-3)
                && home.paidPlan==fixedHome.paidPlan);
        }
        home.hutComplete=false;
        home.schemaVersion=3;
        home.revision=99;
        Slot(JsonUtility.ToJson(home),1);
        home=placements.Load(Validate);
        Require(placements.Recovered && home.hutComplete && home.revision<99);
        home.hutComplete=false;
        placements.Save(home);
        Require(home.schemaVersion==4);
        var underway=placements.Load(Validate);
        Require(!underway.hutComplete && underway.relocated && underway.hutOrigin==home.hutOrigin &&
            underway.hutTurns==home.hutTurns && underway.hutStartedMs==home.hutStartedMs);
        Debug.Log("B1 SAVE custom construction v4 and incomplete v3 rejection OK");
        Debug.Log("B1 SAVE fixed A4, invalid turn fallback and four rotations OK");

        // Simulate an intact newer version alongside an older readable backup.
        var future = Capture();
        future.schemaVersion = CampStore.Schema + 1;
        future.mapVersion = CampStore.MapVersion;
        future.revision = 3;
        var fileData = new FutureFile { payload = JsonUtility.ToJson(future) };
        using (var sha = System.Security.Cryptography.SHA256.Create())
            fileData.checksum = Convert.ToBase64String(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(fileData.payload)));
        string original = JsonUtility.ToJson(fileData);
        File.WriteAllText(path, original);
        var older = new CampStore(folder+"-retry");
        try { older.Load(Validate); throw new Exception("Expected version refusal"); }
        catch (NotSupportedException) { }
        try { older.Save(Capture()); throw new Exception("Expected version lock"); }
        catch (InvalidOperationException) { }
        Require(File.ReadAllText(path)==original);
        Debug.Log("PASS future save protected");
    }
}

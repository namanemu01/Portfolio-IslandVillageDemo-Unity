using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;
using Island.Domain.Gathering;
using Island.Domain.Housing;

[Serializable]
public sealed class CampSnapshot
{
    [Serializable]
    public struct Resident
    {
        public string id;
        public Vector2Int cell, next;
        public long nextStepMs;
    }

    public int schemaVersion, mapVersion;
    public long revision, savedAtMs, hutStartedMs;
    public string paidPlan;
    public string builderId;
    public Vector2Int[] builderPath;
    public bool relocated;
    public Vector2Int hutOrigin;
    public int hutTurns;
    public bool hutComplete, pendingCelebration;
    public Resident[] residents;
    public HousingRoster.Resident[] roster;
    [NonSerialized] public bool legacyRoster;
    public HarvestRules.Snapshot harvest;
}

// Single writer. A torn write can damage only the inactive slot.
public sealed class CampStore
{
    [Serializable]
    sealed class Envelope
    {
        public string payload, checksum;
    }

    public const int Schema = 7, MapVersion = 3;
    const int RosterSchema = 6;
    const int BuilderSchema = 5;
    const int CustomSiteSchema = 4;
    const int MovedHomeSchema = 3;
    const int FixedHutSchema = 2;
    readonly string directory;
    int current = -1;
    long revision;
    bool writable;
    public bool Recovered { get; private set; }

    public CampStore(string directory) => this.directory = directory;
    string Slot(int i) => Path.Combine(directory, "camp-" + i + ".json");

    static string Digest(string text)
    {
        using (var sha = SHA256.Create())
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
    }

    static CampSnapshot Decode(string text)
    {
        var envelope = JsonUtility.FromJson<Envelope>(text);
        if (envelope?.payload == null || envelope.checksum != Digest(envelope.payload))
            throw new InvalidDataException("Incomplete save");
        var state = JsonUtility.FromJson<CampSnapshot>(envelope.payload);
        if (state == null) throw new InvalidDataException("Missing save data");
        if (state.schemaVersion == 1)
        {
            state.schemaVersion = FixedHutSchema;
            state.hutStartedMs = 0;
            state.paidPlan = null;
        }
        if (state.schemaVersion < RosterSchema) state.roster=null;
        state.legacyRoster = state.schemaVersion==RosterSchema;
        if (state.schemaVersion < BuilderSchema)
        {
            state.builderId = null;
            state.builderPath = null;
        }
        if (state.schemaVersion == FixedHutSchema)
        {
            state.relocated = false;
            state.hutOrigin = default;
            state.hutTurns = 0;
            state.schemaVersion = Schema;
        }
        else if (state.schemaVersion == MovedHomeSchema || state.schemaVersion == CustomSiteSchema)
        {
            if (!state.relocated || state.hutStartedMs<=0 || state.hutTurns<0 || state.hutTurns>3 ||
                (state.schemaVersion==MovedHomeSchema && !state.hutComplete))
                throw new InvalidDataException("Invalid custom hut site");
            state.schemaVersion = Schema;
        }
        else if (state.schemaVersion==BuilderSchema || state.legacyRoster || state.schemaVersion==Schema)
        {
            bool assigned = !string.IsNullOrEmpty(state.builderId);
            if (state.schemaVersion>=RosterSchema && (state.roster==null || state.roster.Length!=3))
                throw new InvalidDataException("Missing housing roster");
            if ((state.schemaVersion==BuilderSchema && !assigned) ||
                (assigned && (state.builderPath==null || state.builderPath.Length>80 ||
                    state.hutComplete || state.hutStartedMs<=0)) ||
                (!assigned && state.builderPath!=null && state.builderPath.Length!=0) ||
                state.hutTurns<0 || state.hutTurns>3 || (!state.relocated && state.hutTurns!=0) ||
                (state.relocated && state.hutStartedMs<=0))
                throw new InvalidDataException("Invalid construction assignment");
            state.schemaVersion=Schema;
        }
        if (state.schemaVersion == Schema && state.mapVersion == 1)
        {
            // The old permanent obstacle at (1,1) becomes S1. No resident can occupy it.
            var old = state.harvest;
            if (old?.trees == null || old.trees.Length != 3 || old.stone != 0 ||
                Array.Exists(old.trees, t => t.id != "T7" && t.id != "T8" && t.id != "T9"))
                throw new InvalidDataException("Invalid v1 map");
            Array.Resize(ref old.trees, 4);
            old.trees[3] = new HarvestRules.State { id = "S1", limit = 2 };
            state.mapVersion = 2;
        }
        if (state.schemaVersion == Schema && state.mapVersion == 2)
        {
            var old = state.harvest;
            if (old?.trees == null || old.trees.Length != 4 || old.grass != 0 || state.residents == null)
                throw new InvalidDataException("Invalid v2 map");
            // Never add a new obstacle under a resident or their committed step.
            var cell = new Vector2Int(-1,-3);
            bool occupied = Array.Exists(state.residents, r => r.cell == cell || (r.nextStepMs != 0 && r.next == cell));
            Array.Resize(ref old.trees, 5);
            old.trees[4] = new HarvestRules.State { id = "G1", limit = 1, cuts = occupied ? 1 : 0 };
            state.mapVersion = MapVersion;
        }
        if (state.schemaVersion != Schema || state.mapVersion != MapVersion)
            throw new NotSupportedException("Unknown save or map version");
        if (state.revision <= 0 || state.savedAtMs <= 0)
            throw new InvalidDataException("Invalid save header");
        return state;
    }

    public CampSnapshot Load(Action<CampSnapshot> validate)
    {
        writable = false;
        Recovered = false;
        current = -1;
        revision = 0;
        CampSnapshot latest = null;
        for (int i = 0; i < 2; i++)
        {
            try
            {
                var state = Decode(File.ReadAllText(Slot(i)));
                validate(state);
                if (state.revision <= revision) continue;
                current = i;
                revision = state.revision;
                latest = state;
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
            catch (Exception ex) when (ex is ArgumentException || ex is InvalidDataException)
            {
                Recovered = true;
            }
        }
        if (latest == null && Recovered) throw new InvalidDataException("No valid camp save");
        writable = true;
        return latest;
    }

    public void Save(CampSnapshot state)
    {
        if (!writable) throw new InvalidOperationException("Load a compatible save before writing");
        // v3 assumes a custom pose always belongs to a finished home.
        state.schemaVersion = state.roster!=null ? Schema :
            !string.IsNullOrEmpty(state.builderId) ? BuilderSchema :
            !state.relocated ? FixedHutSchema : state.hutComplete ? MovedHomeSchema : CustomSiteSchema;
        state.mapVersion = MapVersion;
        state.revision = checked(revision + 1);
        var payload = JsonUtility.ToJson(state);
        var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Envelope {
            payload = payload, checksum = Digest(payload)
        }));
        int target = current == 0 ? 1 : 0;
        Directory.CreateDirectory(directory);
        using (var stream = new FileStream(Slot(target), FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }
        if (Decode(File.ReadAllText(Slot(target))).revision != state.revision)
            throw new IOException("Save verification failed");
        current = target;
        revision = state.revision;
    }
}

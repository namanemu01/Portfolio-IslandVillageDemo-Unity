using System;
using System.Collections.Generic;

namespace Island.Domain.Gathering
{
    public enum HarvestPhase { Idle, Moving, Working }

    public sealed class HarvestRules
    {
        [Serializable]
        public struct State
        {
            public string id;
            public int cuts, limit;
            public long job, arrivalMs;
            public string worker;
            public bool yieldsStone, yieldsGrass;
            public int reward, workMs;
        }

        [Serializable]
        public sealed class Snapshot
        {
            public int wood, stone, grass;
            public long lastJob;
            public State[] trees;
        }

        readonly Func<long> nowMs;
        readonly Dictionary<string, HarvestMap.Definition> types;
        readonly Dictionary<string, State> trees = new Dictionary<string, State>();
        readonly Dictionary<string, string> assignments = new Dictionary<string, string>();
        long lastJob;

        public int Grass { get; private set; }
        public int Stone { get; private set; }
        public int Wood { get; private set; }
        public State Read(string id) => trees[id];
        public bool IsGrass(string id) => types[id].grass > 0;
        public bool IsRock(string id) => types[id].stone > 0;
        public bool Occupied(string id) => trees[id].cuts < trees[id].limit;
        public string TargetOf(string worker) => assignments.TryGetValue(worker, out var id) ? id : null;

        public HarvestRules(HarvestMap map, Func<long> clock, int wood = 0)
        {
            if (wood < 0) throw new ArgumentOutOfRangeException(nameof(wood));
            nowMs = clock ?? throw new ArgumentNullException(nameof(clock));
            types = map.Resolve();
            foreach (var entry in types)
                trees.Add(entry.Key, new State { id = entry.Key, limit = entry.Value.maxCuts });
            Wood = wood;
        }

        public HarvestPhase Phase(string id)
        {
            var tree = trees[id];
            if (tree.job == 0) return HarvestPhase.Idle;
            return nowMs() < tree.arrivalMs ? HarvestPhase.Moving : HarvestPhase.Working;
        }

        public long Begin(string id, string worker, long travelMs)
        {
            if (travelMs < 0 || string.IsNullOrWhiteSpace(worker)) throw new ArgumentException();
            var tree = trees[id];
            if (!Occupied(id) || tree.job != 0 || assignments.ContainsKey(worker)) return 0;
            tree.arrivalMs = checked(nowMs() + travelMs);
            tree.yieldsStone = types[id].stone > 0;
            tree.yieldsGrass = IsGrass(id);
            tree.reward = tree.yieldsGrass ? types[id].grass : tree.yieldsStone ? types[id].stone : types[id].wood;
            tree.workMs = types[id].workMs;
            tree.worker = worker;
            tree.job = checked(++lastJob);
            assignments.Add(worker, id);
            trees[id] = tree;
            return tree.job;
        }

        // Called at a grid boundary. Preserve elapsed travel even when one tick spans many cells.
        public bool Reroute(string id, long job, long arrivalMs)
        {
            var tree = trees[id];
            if (job == 0 || tree.job != job || arrivalMs < 0) return false;
            tree.arrivalMs = arrivalMs;
            trees[id] = tree;
            return true;
        }

        void Release(State tree)
        {
            assignments.Remove(tree.worker);
            trees[tree.id] = new State { id = tree.id, cuts = tree.cuts, limit = tree.limit };
        }

        public bool Cancel(string id, long job)
        {
            var tree = trees[id];
            if (job == 0 || tree.job != job) return false;
            Release(tree);
            return true;
        }

        public bool Finish(string id, long job)
        {
            var tree = trees[id];
            if (job == 0 || tree.job != job || nowMs() < checked(tree.arrivalMs + tree.workMs)) return false;
            if (tree.yieldsGrass) Grass = checked(Grass + tree.reward);
            else if (tree.yieldsStone) Stone = checked(Stone + tree.reward);
            else Wood = checked(Wood + tree.reward);
            tree.cuts++;
            Release(tree);
            return true;
        }

        public bool TrySpendWood(int amount)
        {
            if (amount <= 0 || Wood < amount) return false;
            Wood -= amount;
            return true;
        }

        public Snapshot Capture() => new Snapshot {
            wood = Wood, stone = Stone, grass = Grass, lastJob = lastJob, trees = new List<State>(trees.Values).ToArray()
        };

        public static HarvestRules Restore(HarvestMap map, Func<long> clock, Snapshot data)
        {
            if (data?.trees == null || data.lastJob < 0) throw new ArgumentException("Missing snapshot");
            if (data.stone < 0 || data.grass < 0) throw new ArgumentException("Negative inventory");
            var rules = new HarvestRules(map, clock, data.wood) { Stone = data.stone, Grass = data.grass, lastJob = data.lastJob };
            var jobs = new HashSet<long>();
            var ids = new HashSet<string>();
            if (data.trees.Length != rules.trees.Count) throw new ArgumentException("Map mismatch");
            foreach (var tree in data.trees)
            {
                if (!rules.trees.ContainsKey(tree.id) || !ids.Add(tree.id) || tree.limit <= 0 ||
                    tree.cuts < 0 || tree.cuts > tree.limit || tree.job < 0 || tree.job > data.lastJob)
                    throw new ArgumentException("Invalid tree");
                if (tree.job != 0)
                {
                    if (tree.yieldsGrass != rules.IsGrass(tree.id) || tree.yieldsStone != rules.IsRock(tree.id) ||
                        tree.cuts == tree.limit || !jobs.Add(tree.job) || string.IsNullOrWhiteSpace(tree.worker) ||
                        tree.reward <= 0 || tree.workMs <= 0 || tree.arrivalMs < 0 ||
                        tree.arrivalMs > long.MaxValue - tree.workMs)
                        throw new ArgumentException("Invalid job");
                    rules.assignments.Add(tree.worker, tree.id);
                }
                rules.trees[tree.id] = tree;
            }
            return rules;
        }
    }
}

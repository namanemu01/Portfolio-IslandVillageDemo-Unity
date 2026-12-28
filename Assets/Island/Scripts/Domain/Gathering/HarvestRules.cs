using System;

namespace Island.Domain.Gathering
{
    // One shared inventory. Job zero means idle and is never a valid completion.
    public sealed class HarvestRules
    {
        public const int MaxCuts = 5;
        const int WoodPerCut = 3;
        readonly int[] cuts;
        readonly long[] active;
        long lastJob;

        public int Wood { get; private set; }
        public int Cuts(int tree) => cuts[tree];
        public bool Occupied(int tree) => cuts[tree] < MaxCuts;
        public long Active(int tree) => active[tree];

        public HarvestRules(int treeCount, int wood = 0)
        {
            if (treeCount <= 0 || wood < 0) throw new ArgumentOutOfRangeException();
            cuts = new int[treeCount];
            active = new long[treeCount];
            Wood = wood;
        }

        public long Begin(int tree)
        {
            if (!Occupied(tree) || active[tree] != 0) return 0;
            return active[tree] = checked(++lastJob);
        }

        public bool Cancel(int tree, long job)
        {
            if (job == 0 || active[tree] != job) return false;
            active[tree] = 0;
            return true;
        }

        public bool Finish(int tree, long job)
        {
            if (job == 0 || active[tree] != job) return false;
            Wood = checked(Wood + WoodPerCut);
            cuts[tree]++;
            active[tree] = 0;
            return true;
        }

        // In-memory round trip only. Disk schema and migration are separate work.
        [Serializable]
        public sealed class Snapshot
        {
            public int wood;
            public long lastJob;
            public int[] cuts;
            public long[] active;
        }

        public Snapshot Capture() => new Snapshot {
            wood = Wood, lastJob = lastJob,
            cuts = (int[])cuts.Clone(), active = (long[])active.Clone()
        };

        public static HarvestRules Restore(Snapshot data)
        {
            if (data?.cuts == null || data.active == null || data.lastJob < 0 ||
                data.cuts.Length != data.active.Length) throw new ArgumentException("Invalid harvest snapshot");
            var rules = new HarvestRules(data.cuts.Length, data.wood) { lastJob = data.lastJob };
            var assigned = new System.Collections.Generic.HashSet<long>();
            for (int i = 0; i < data.cuts.Length; i++)
            {
                int count = data.cuts[i];
                long job = data.active[i];
                if (count < 0 || count > MaxCuts || job < 0 || job > data.lastJob ||
                    (job != 0 && (count == MaxCuts || !assigned.Add(job))))
                    throw new ArgumentException("Invalid tree or job");
                rules.cuts[i] = count;
                rules.active[i] = job;
            }
            return rules;
        }
    }
}

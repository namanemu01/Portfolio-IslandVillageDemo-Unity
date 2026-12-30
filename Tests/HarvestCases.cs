using System;
using System.Collections.Generic;
using System.IO;
using Island.Domain.Gathering;
using UnityEngine;

static class HarvestCases
{
    static void CheckMining()
    {
        long time = 0;
        var map = new HarvestMap {
            definitions = new[] { new HarvestMap.Definition { id="rock", stone=2, workMs=1000, maxCuts=1 } },
            nodes = new[] { new HarvestMap.Node { id="S1", definition="rock" } }
        };
        var rules = new HarvestRules(map, () => time, 7);
        long job = rules.Begin("S1", "R1", 0);
        var saved = JsonUtility.FromJson<HarvestRules.Snapshot>(JsonUtility.ToJson(rules.Capture()));
        rules = HarvestRules.Restore(map, () => time, saved);
        if (rules.Finish("S1", job)) throw new Exception("Early mining");
        time = 1000;
        if (!rules.Finish("S1", job) || rules.Finish("S1", job)) throw new Exception("Mining settlement");
        rules = HarvestRules.Restore(map, () => time, rules.Capture());
        if (rules.Stone != 2 || rules.Wood != 7 || rules.Occupied("S1"))
            throw new Exception("Mining inventory or depletion");
        Debug.Log("Mining checks passed");
    }

    public static void Run()
    {
        var map = JsonUtility.FromJson<HarvestMap>(Resources.Load<TextAsset>("CampTrees").text);
        CheckMining();
        long now = 1000;
        var rows = File.ReadAllLines(Path.Combine(Application.dataPath, "../harvest.csv"));
        if (rows.Length != 32) throw new Exception("Expected 31 harvest cases");
        var jobs = new Dictionary<string,long>();
        HarvestRules rules = null;
        string tree = null;
        for (int i = 1; i < rows.Length; i++)
        {
            var fields = rows[i].Split(',');
            string action = fields[1], label = fields[2];
            if (action != "start" && tree != fields[0]) throw new Exception(rows[i]);
            switch (action)
            {
                case "start":
                    tree = fields[0];
                    jobs.Clear();
                    jobs.Add("-", 0);
                    rules = new HarvestRules(map, () => now, tree == "T9" ? 6 : 0);
                    break;
                case "send":
                    long job = rules.Begin(tree, "R1", 0);
                    if (job > 0 && jobs.ContainsValue(job)) throw new Exception("Reused job ID");
                    jobs.Add(label, job);
                    break;
                case "blocked": rules.Cancel(tree, jobs[label]); break;
                case "finish": now += 2000; rules.Finish(tree, jobs[label]); break;
                case "reload":
                    var json = JsonUtility.ToJson(rules.Capture());
                    rules = HarvestRules.Restore(map, () => now, JsonUtility.FromJson<HarvestRules.Snapshot>(json));
                    break;
                default: throw new Exception(rows[i]);
            }
            if (rules.Wood != int.Parse(fields[3]) || rules.Read(tree).cuts != int.Parse(fields[4]) ||
                rules.Occupied(tree) != (fields[5] == "1") || rules.Read(tree).job != jobs[fields[6]] ||
                (rules.Read(tree).job == 0) != (fields[6] == "-"))
                throw new Exception($"Harvest CSV line {i+1}: {rows[i]}");
        }
        var pair = new HarvestRules(map, () => now);
        long a = pair.Begin("T7","R1",0), b = pair.Begin("T8","R2",0);
        now += 2000;
        if (pair.Begin("T7","R2",0) != 0 || pair.Finish("T8",a) || pair.Cancel("T7",b) ||
            !pair.Finish("T8",b) || !pair.Finish("T7",a) || pair.Wood != 6)
            throw new Exception("Concurrent harvest isolation");
        Debug.Log("PASS harvest 31 rows and concurrent jobs");

        var timed = new HarvestRules(map, () => now);
        long first = timed.Begin("T7", "R1", 1000);
        if (timed.Begin("T7","R2",0)!=0 || timed.Begin("T8","R1",0)!=0 ||
            timed.Phase("T7")!=HarvestPhase.Moving || timed.Finish("T7",first))
            throw new Exception("Moving task ownership");
        var snapshot = JsonUtility.FromJson<HarvestRules.Snapshot>(JsonUtility.ToJson(timed.Capture()));
        Array.Reverse(map.nodes);
        map.definitions[0].wood = 7;
        map.definitions[0].workMs = 500;
        timed = HarvestRules.Restore(map, () => now, snapshot);
        now += 1000;
        if (timed.TargetOf("R1")!="T7" || timed.Phase("T7")!=HarvestPhase.Working)
            throw new Exception("Stable node after reorder");
        now += 1999;
        if (timed.Finish("T7",first)) throw new Exception("Early completion");
        now++;
        if (!timed.Finish("T7",first) || timed.Wood!=3 || timed.TargetOf("R1")!=null)
            throw new Exception("In-flight reward changed");
        Debug.Log("PASS stable IDs and locked terms");

        long next = timed.Begin("T7","R1",1000);
        now += 1500;
        if (next<=first || !timed.Finish("T7",next) || timed.Finish("T7",next) ||
            timed.Wood!=10 || timed.Read("T7").cuts!=2 || timed.Phase("T7")!=HarvestPhase.Idle)
            throw new Exception("Time jump must pay exactly once");
        Debug.Log("PASS configured reward and time jump");

        long detour = timed.Begin("T9","R2",1000);
        if (!timed.Reroute("T9",detour,now+3000)) throw new Exception("Detour");
        now += 1500;
        if (timed.Finish("T9",detour) || !timed.Cancel("T9",detour) || timed.TargetOf("R2")!=null)
            throw new Exception("Revised deadline");
        now += 5000;
        if (timed.Finish("T9",detour) || timed.Wood!=10) throw new Exception("Stale job");
        Debug.Log("PASS revised travel and cancellation");

        void RejectMap(HarvestMap invalid)
        {
            try { new HarvestRules(invalid, () => now); }
            catch (ArgumentException) { return; }
            throw new Exception("Invalid map accepted");
        }
        var node = map.nodes[0];
        map.nodes[0].id = map.nodes[1].id;
        RejectMap(map);
        map.nodes[0] = node;
        map.nodes[0].x = map.nodes[1].x;
        map.nodes[0].z = map.nodes[1].z;
        RejectMap(map);
        map.nodes[0] = node;
        map.nodes[0].definition = "missing";
        RejectMap(map);
        map.nodes[0] = node;
        map.definitions[0].workMs = 0;
        RejectMap(map);
        Debug.Log("PASS invalid harvest maps");
    }
}

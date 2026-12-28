using System;
using System.Collections.Generic;
using System.IO;
using Island.Domain.Gathering;
using UnityEngine;

static class HarvestCases
{
    public static void Run()
    {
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
                    rules = new HarvestRules(1, tree == "T9" ? 6 : 0);
                    break;
                case "send":
                    long job = rules.Begin(0);
                    if (job > 0 && jobs.ContainsValue(job)) throw new Exception("Reused job ID");
                    jobs.Add(label, job);
                    break;
                case "blocked": rules.Cancel(0, jobs[label]); break;
                case "finish": rules.Finish(0, jobs[label]); break;
                case "reload":
                    var json = JsonUtility.ToJson(rules.Capture());
                    rules = HarvestRules.Restore(JsonUtility.FromJson<HarvestRules.Snapshot>(json));
                    break;
                default: throw new Exception(rows[i]);
            }
            if (rules.Wood != int.Parse(fields[3]) || rules.Cuts(0) != int.Parse(fields[4]) ||
                rules.Occupied(0) != (fields[5] == "1") || rules.Active(0) != jobs[fields[6]] ||
                (rules.Active(0) == 0) != (fields[6] == "-"))
                throw new Exception($"Harvest CSV line {i+1}: {rows[i]}");
        }
        var pair = new HarvestRules(2);
        long a = pair.Begin(0), b = pair.Begin(1);
        if (pair.Begin(0) != 0 || pair.Finish(1,a) || pair.Cancel(0,b) ||
            !pair.Finish(1,b) || !pair.Finish(0,a) || pair.Wood != 6)
            throw new Exception("Concurrent harvest isolation");
        Debug.Log("PASS harvest 31 rows and concurrent jobs");
    }
}

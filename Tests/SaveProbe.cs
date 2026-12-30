using UnityEngine;
using System.Collections;

// Inject only into a disposable Windows build with a dedicated product name.
public class SaveProbe : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod]
    static void Boot() => new GameObject("SaveProbe").AddComponent<SaveProbe>();

    IEnumerator Start()
    {
        yield return null;
        var c = FindFirstObjectByType<Camp>();
        var cam = c.GetComponentInChildren<Camera>();
        var args = System.Environment.GetCommandLineArgs();
        var stage = args[System.Array.IndexOf(args, "-probe") + 1];
        bool Idle() => c.TargetOf(0) == null && c.TargetOf(1) == null;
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
        if (stage == "walk")
        {
            if (c.Wood != 0 || !Idle()) { End(false); yield break; }
            Send();
            yield return new WaitForSecondsRealtime(.15f);
            End(c.Wood == 0 && !Idle());
        }
        else if (stage == "four")
        {
            if (c.Wood != 3 || !Idle()) { End(false); yield break; }
            for (int i=0; i<3; i++)
            {
                Send();
                var deadline = Time.realtimeSinceStartup + 6;
                while (!Idle() && Time.realtimeSinceStartup < deadline) yield return null;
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
        else if (stage == "gather")
        {
            foreach (var id in new[]{"S1","S1","G1"})
            {
                Send(id);
                var until = Time.realtimeSinceStartup + 9;
                while (!Idle() && Time.realtimeSinceStartup < until) yield return null;
            }
            End(c.Wood == 15 && c.Stone == 4 && c.Grass == 1 && Idle());
        }
        else if (stage == "verify") End(c.Wood == 15 && c.Stone == 4 && c.Grass == 1 &&
            !c.IsResourceActive("T7") && !c.IsResourceActive("S1") && !c.IsResourceActive("G1") && Idle());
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
            bool reserved = true;
            for(int x=2;x<=4;x++) for(int z=2;z<=4;z++) reserved &= !c.CanStand(new Vector2Int(x,z));
            End(c.PendingCelebration && c.Celebrations==0 && c.HutStage==5 && c.HutComplete && c.Beds==3 && !c.Building && reserved && c.CanStand(new Vector2Int(3,1)) && !c.StartHut() &&
                c.Wood==3 && c.Stone==4 && c.Grass==1);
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

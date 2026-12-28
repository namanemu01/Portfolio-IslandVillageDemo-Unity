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
        void Send()
        {
            Physics.SyncTransforms();
            c.Select(cam.WorldToScreenPoint(c.PickPoint("T7")));
            c.Confirm();
        }
        void End(bool ok)
        {
            Debug.Log($"PROBE {stage} wood={c.Wood} visible={c.IsResourceActive("T7")} idle={Idle()} ok={ok}");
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
            End(c.Wood == 12 && c.IsResourceActive("T7") && Idle());
        }
        else if (stage == "five")
        {
            if (c.Wood != 12 || !c.IsResourceActive("T7") || !Idle()) { End(false); yield break; }
            Send();
            End(c.Wood == 12 && !Idle());
        }
        else if (stage == "read") End(c.Wood == 15 && !c.IsResourceActive("T7") && Idle());
        else End(false);
    }
}

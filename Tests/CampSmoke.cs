using UnityEngine;
using UnityEditor;
using System;


[InitializeOnLoad]
static class CampSmoke
{
    static CampSmoke() {
        if (SessionState.GetBool("smoke",false)) EditorApplication.update += Tick;
    }
    public static void Run() {
        EditorApplication.ExecuteMenuItem("Island/Open Camp");
        SessionState.SetBool("smoke",true);
        EditorApplication.delayCall += () => EditorApplication.EnterPlaymode();
    }
    static int phase;
    static void Check(bool ok,string label) {
        if (!ok) throw new Exception(label);
        Debug.Log("PASS " + label);
    }
    static void Tick() {
        if (!EditorApplication.isPlaying || Time.frameCount < 4) return;
        try {
            var c=UnityEngine.Object.FindFirstObjectByType<Camp>();
            var cam=UnityEngine.Object.FindFirstObjectByType<Camera>();
            var input=c.GetComponent<CampInput>();
            void Press(Vector2 p,bool d,bool u) => input.SimulatePointer(p,d,u);
            void Tap(Vector2 p) { Press(p,true,false); Press(p,false,true); }
            Vector2 Pick(string id) => cam.WorldToScreenPoint(c.PickPoint(id));
            void Send(string tree) { c.Select(Pick(tree)); c.Confirm(); }
            void Block(bool value) {
                foreach(var cell in new[]{new Vector2Int(-4,3),new Vector2Int(-2,3),new Vector2Int(-3,2),new Vector2Int(-3,4)})
                    c.SetBlockedForTest(cell,value);
            }
            if (phase==0) {
                Physics.SyncTransforms();
                // Rename the actual hit visual in this temporary scene before testing selection.
                var p=Pick("T7");
                Check(Physics.Raycast(cam.ScreenPointToRay(p), out var visual), "T7 hit");
                visual.transform.name = "RenamedVisual";
                Check(Vector2.Distance(p,Pick("T7"))<1, "stable pick after rename");
                Press(p-Vector2.right*45,true,false);
                Press(p,false,true);
                Check(c.Axe.width==0,"drag");
                cam.transform.parent.position=Vector3.zero;
                for(int i=0;i<4;i++) {
                    Tap(Pick("T7"));
                    Check(c.Axe.width>0 && Mathf.Abs(c.Axe.center.x-Pick("T7").x)<1,"rotate "+i);
                    Tap(new Vector2(Screen.width-40,Screen.height-30));
                }
                Check(Vector2.Distance(p,Pick("T7"))<1 && c.Wood==0,"return");
                var a=c.Axe.center;
                Tap(new Vector2(a.x,Screen.height-a.y));
                c.Confirm();
                Send("T7");
                Check(c.TargetOf(1)=="T7" && c.TargetOf(0)==null,"nearest and exclusive");
                Send("T8");
                Send("T9");
                Check(c.TargetOf(0)=="T8" && c.LastNotice.StartsWith("Both"),"busy");
                var sample=new CampGrid();
                sample.SetBlocked(Vector2Int.one,true);
                var path=sample.Route(new Vector2Int(0,1),new Vector2Int(2,1));
                Check(path.Count==3 && !path.Contains(Vector2Int.one),"rock detour");
                phase++;
            }
            if (Time.time>30) throw new Exception("timeout");
            if (Time.time<7 || c.TargetOf(0)!=null || c.TargetOf(1)!=null) return;
            if (phase==1) {
                Check(c.Wood==6,"no queue");
                Send("T9");
                Check(c.TargetOf(0)=="T9" || c.TargetOf(1)=="T9","dispatch");
                Block(true);
                phase++;
                return;
            }
            if (phase==2) {
                Check(c.Wood==6 && c.LastNotice.StartsWith("Route"),"cancel");
                Block(false);
                phase++;
            }
            if (c.Wood<21) {
                Check(c.IsResourceActive("T9"), "tree stays until fifth cut");
                Send("T9");
                Check(c.TargetOf(0)=="T9" || c.TargetOf(1)=="T9","retry");
                return;
            }
            Check(c.Wood==21 && !c.IsResourceActive("T9"),"fifth cut");
            EditorApplication.Exit(0);
        } catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}

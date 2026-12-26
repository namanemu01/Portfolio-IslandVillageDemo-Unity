using UnityEngine;
using UnityEditor;
using System;
using System.Reflection;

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
            void Press(Vector2 p,bool d,bool u) => typeof(CampInput).GetMethod("Pointer",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(input,new object[]{p,d,u});
            void Tap(Vector2 p) { Press(p,true,false); Press(p,false,true); }
            Vector2 Crown(string id) => cam.WorldToScreenPoint(c.transform.Find(id+"/Crown").position);
            int Wood() => (int)typeof(Camp).GetField("wood",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(c);
            object Field(string name) => typeof(Camp).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(c);
            var jobs=(int[])Field("jobs");
            var grid=(CampGrid)Field("grid");
            void Send(string tree) { c.Select(Crown(tree)); c.Confirm(); }
            void Block(bool value) {
                foreach(var cell in new[]{new Vector2Int(-4,3),new Vector2Int(-2,3),new Vector2Int(-3,2),new Vector2Int(-3,4)})
                    grid.SetBlocked(cell,value);
            }
            if (phase==0) {
                Physics.SyncTransforms();
                var p=Crown("T7");
                Press(p-Vector2.right*45,true,false);
                Press(p,false,true);
                Check(c.Axe.width==0,"drag");
                cam.transform.parent.position=Vector3.zero;
                for(int i=0;i<4;i++) {
                    Tap(Crown("T7"));
                    Check(c.Axe.width>0 && Mathf.Abs(c.Axe.center.x-Crown("T7").x)<1,"rotate "+i);
                    Tap(new Vector2(Screen.width-40,Screen.height-30));
                }
                Check(Vector2.Distance(p,Crown("T7"))<1 && Wood()==0,"return");
                var a=c.Axe.center;
                Tap(new Vector2(a.x,Screen.height-a.y));
                c.Confirm();
                Send("T7");
                Check(jobs[1]==0 && jobs[0]==-1,"nearest and exclusive");
                Send("T8");
                Send("T9");
                Check(jobs[0]==1 && ((string)Field("notice")).StartsWith("Both"),"busy");
                var sample=new CampGrid();
                sample.SetBlocked(Vector2Int.one,true);
                var path=sample.Route(new Vector2Int(0,1),new Vector2Int(2,1));
                Check(path.Count==3 && !path.Contains(Vector2Int.one),"rock detour");
                phase++;
            }
            if (Time.time>30) throw new Exception("timeout");
            if (Time.time<7 || jobs[0]>=0 || jobs[1]>=0) return;
            if (phase==1) {
                Check(Wood()==6,"no queue");
                Send("T9");
                Check(jobs[0]==2 || jobs[1]==2,"dispatch");
                Block(true);
                phase++;
                return;
            }
            if (phase==2) {
                Check(Wood()==6 && ((string)Field("notice")).StartsWith("Route"),"cancel");
                Block(false);
                phase++;
            }
            if (Wood()<21) {
                Send("T9");
                Check(jobs[0]==2 || jobs[1]==2,"retry");
                return;
            }
            Check(Wood()==21 && !c.transform.Find("T9").gameObject.activeSelf,"fifth cut");
            EditorApplication.Exit(0);
        } catch(Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}

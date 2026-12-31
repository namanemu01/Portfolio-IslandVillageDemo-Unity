using UnityEditor;
using UnityEngine;

using System.IO;
using Island.Domain.Gathering;

[InitializeOnLoad]
public static class HudView
{
    static int phase;
    static float start;
    static HudView()
    {
        if(SessionState.GetBool("a4hud",false)) EditorApplication.update+=Tick;
    }

    public static void Run()
    {
        if(!Application.isBatchMode) throw new System.Exception("Use a disposable batch project");
        var map=JsonUtility.FromJson<HarvestMap>(Resources.Load<TextAsset>("CampTrees").text);
        long time=1000;
        var rules=new HarvestRules(map,()=>time);
        for(int i=0;i<5;i++){
            long job=rules.Begin("T7","R1",0);
            time+=2000;
            if(!rules.Finish("T7",job))throw new System.Exception("Seed failed");
        }
        rules.TrySpendWood(12);
        var store=new CampStore(Path.Combine(Application.dataPath,"../Logs/TestProfile"));
        store.Load(x=>{});
        store.Save(new CampSnapshot{
            harvest=rules.Capture(),savedAtMs=time,hutStartedMs=time,paidPlan=Resources.Load<TextAsset>("FirstHut").text,
            residents=new[]{
                new CampSnapshot.Resident{id="R1",cell=new Vector2Int(-2,-1)},
                new CampSnapshot.Resident{id="R2",cell=new Vector2Int(-2,1)}
            }
        });
        EditorApplication.ExecuteMenuItem("Island/Open Camp");
        SessionState.SetBool("a4hud",true);
        EditorApplication.delayCall+=()=>EditorApplication.EnterPlaymode();
    }

    // Layout checks only. Batch cameras cannot prove IMGUI pixels were drawn.
    static void Check(Rect rect, string name)
    {
        Debug.Log($"HUD {name} {rect} at {Screen.width}x{Screen.height}");
        if(rect.yMin<38 || rect.yMax>Screen.height || rect.xMin<0 || rect.xMax>Screen.width)
            throw new System.Exception("Clipped or overlapping inventory: "+name);
    }

    static void Tick()
    {
        if(!EditorApplication.isPlaying || Time.frameCount<8)return;
        try {
            var camp=Object.FindFirstObjectByType<Camp>();
            if(phase==0){
                if(!camp.PendingCelebration)throw new System.Exception("Missing marker");
                var cam=camp.GetComponentInChildren<Camera>();
                var previous=RenderTexture.active;
                var target=RenderTexture.GetTemporary(960,540,24);
                cam.targetTexture=target;
                cam.Render();
                RenderTexture.active=target;
                var frame=new Texture2D(960,540,TextureFormat.RGB24,false);
                frame.ReadPixels(new Rect(0,0,960,540),0,0);
                File.WriteAllBytes("Logs/camp-camera.png",frame.EncodeToPNG());
                Object.Destroy(frame);
                cam.targetTexture=null;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                Check(camp.Marker,"pending");
                var pos=camp.Marker.center;
                pos.y=Screen.height-pos.y;
                var input=camp.GetComponent<CampInput>();
                input.SimulatePointer(pos,true,false);
                input.SimulatePointer(pos,false,true);
                start=Time.unscaledTime;
                phase++;
            }
            if(phase==1 && Time.unscaledTime-start>.45f){
                if(camp.Celebrations!=1)throw new System.Exception("Missed tap");
                Check(camp.CelebrationBounds,"celebrate");
                phase++;
            }
            if(phase==2 && Time.unscaledTime-start>2){
                if(camp.PendingCelebration || camp.Celebrations!=1)throw new System.Exception("Unexpected replay");
                EditorApplication.Exit(0);
            }
        }catch(System.Exception e){ Debug.LogException(e); EditorApplication.Exit(1); }
    }
}

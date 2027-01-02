using UnityEngine;

public sealed partial class Camp
{
    public bool PendingCelebration { get; private set; }
    public int Celebrations { get; private set; }
    bool playAfterSave;
    float effectEnd;
    Rect WorkerPanel => new Rect(8,40,housing.Population>2 ? 310 : 200,28);
    Rect BedGainPanel => new Rect(WorkerPanel.xMax+6,40,100,28);

    Rect RoofLabel(float rise)
    {
        var p = view.WorldToScreenPoint(hutModel.position + Vector3.up*2.2f);
        float top = Screen.height-p.y-32-rise;
        // Reserve the fixed HUD rows only while the roof anchor is on screen.
        if (p.y>=0 && p.y<=Screen.height && p.x>=0 && p.x<=Screen.width)
        {
            float left = p.x-44;
            top = Mathf.Max(42,top);
            if (left < BedGainPanel.xMax+4) top = Mathf.Max(72,top);
            if ((Time.time < until && left < 212) ||
                (VisibleGain.Length > 0 && left < 436 && left+88 > 210))
                top = Mathf.Max(106,top);
            if (left < BuildButton.xMax+4) top = Mathf.Max(BuildButton.yMax+4,top);
            if (saveStatus != null && left < 452 && top+32 > 136)
                top = Mathf.Max(174,top);
        }
        return new Rect(p.x-44,top,88,32);
    }

    public Rect CelebrationBounds => RoofLabel(24*Mathf.Clamp01(1-(effectEnd-Time.unscaledTime)/1.5f));

    public Rect Marker
    {
        get
        {
            if (!PendingCelebration || !hutModel) return Rect.zero;
            return RoofLabel(0);
        }
    }

    public bool AcknowledgeHut()
    {
        if (!ready || dirty || !PendingCelebration) return false;
        PendingCelebration = false;
        playAfterSave = true;
        Commit();
        return true;
    }

    void Celebrate()
    {
        playAfterSave = false;
        Celebrations++;
        effectEnd = Time.unscaledTime + 1.5f;
        if (Application.isBatchMode) return;
        if (!FindFirstObjectByType<AudioListener>()) view.gameObject.AddComponent<AudioListener>();
        var samples = new float[11025];
        for (int i=0; i<samples.Length; i++)
        {
            float t = i/44100f;
            samples[i] = .13f*Mathf.Sin(2*Mathf.PI*880*t)*Mathf.Exp(-18*t)*Mathf.Min(1,t*200);
        }
        var clip = AudioClip.Create("Hut ready",samples.Length,1,44100,false);
        clip.SetData(samples,0);
        AudioSource.PlayClipAtPoint(clip,view.transform.position);
        Destroy(clip,1);
    }

    GUIStyle bedText;
    void BedLabel(Rect bounds, Color text)
    {
        var saved = GUI.color;
        GUI.color = new Color(.035f,.15f,.18f,.97f);
        GUI.DrawTexture(bounds,Texture2D.whiteTexture);
        GUI.color = text;
        bedText ??= new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter, fontStyle=FontStyle.Bold };
        GUI.Label(bounds,"+1 bed",bedText);
        GUI.color = saved;
    }

    const int SparkCount = 18;

    static Rect SparkBounds(Rect label, int i, float t)
    {
        // Two fans launched clear of the text, with constant downward acceleration.
        int lane = i/2;
        float side = i%2==0 ? -1 : 1;
        float edge = side<0 ? label.xMin : label.xMax;
        float x = edge + side*(6 + lane%3*4 + (36 + lane%4*12)*t);
        float y = label.center.y + (lane-4)*3 + (lane-4)*17*t + 78*t*t;
        float size = lane%3==0 ? 5 : 4;
        return new Rect(x-size/2,y-size/2,size,size);
    }

    void DrawCelebration()
    {
        if (PendingCelebration) BedLabel(Marker,Color.white);
        float remaining = effectEnd-Time.unscaledTime;
        if (remaining<=0 || !hutModel) return;
        var label = CelebrationBounds;
        float t = 1-remaining/1.5f;
        var old = GUI.color;
        GUI.color = Color.yellow;
        GUI.Box(BedGainPanel,"Beds  +1");

        float alpha = 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1,t));
        for(int i=0;i<SparkCount;i++)
        {
            Rect spark = SparkBounds(label,i,t);
            if (spark.yMin<38 || (spark.xMin<432 && spark.yMin<132)) continue;
            GUI.color = new Color(.28f,.13f,.03f,alpha*.7f);
            GUI.DrawTexture(new Rect(spark.x-1,spark.y,spark.width+2,spark.height+1),Texture2D.whiteTexture);
            GUI.color = new Color(1,i/2%2==0?.92f:.63f,.23f,alpha);
            GUI.DrawTexture(spark,Texture2D.whiteTexture);
        }
        GUI.color = old;
        BedLabel(label,Color.yellow);
    }
}

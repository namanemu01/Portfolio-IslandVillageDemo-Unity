using UnityEngine;

public sealed partial class Camp
{
    Transform moveGhost;
    CampGrid.House moveSite;
    CampGrid.Site moveResult;
    Renderer[] ghostParts;
    readonly Color validMove = new Color(.18f,1,.72f);
    readonly Color invalidMove = new Color(1,.32f,.26f);
    public bool Moving => moveGhost && moveGhost.gameObject.activeSelf;
    public Vector2Int MoveOrigin => moveSite.plot.min;
    public int MoveTurns { get; private set; }
    float MoveWidth => Mathf.Min(112,Screen.width/3f);
    Rect MoveButton(int offset) => new Rect(Screen.width*.5f+(offset-.5f)*MoveWidth+2,Screen.height-54,MoveWidth-4,42);
    public Rect RotateButton => MoveButton(-1);
    public Rect CancelButton => MoveButton(0);
    public Rect ConfirmMoveButton => MoveButton(1);

    public bool ConfirmMove()
    {
        // Residents may have stepped into the preview since the last drag.
        if (!Moving || ShowMovePreview(MoveOrigin,MoveTurns)!=CampGrid.Site.Ready) return false;
        if (CurrentHutOrigin!=MoveOrigin || hutTurns!=MoveTurns)
        {
            var previous = (relocated,hutOrigin,hutTurns);
            (relocated,hutOrigin,hutTurns) = (true,MoveOrigin,MoveTurns);
            Commit();
            if (dirty)
            {
                // The regular save retry must write the original pose.
                (relocated,hutOrigin,hutTurns) = previous;
                HideMovePreview();
                Notify("Move failed. Hut kept in place.");
                return false;
            }
            grid.ReplaceHouse(0,moveSite);
            PlaceHut02(hutModel,moveSite);
            terrain.SetVector("_Door",new Vector4(moveSite.door.x,moveSite.door.y,0,0));
        }
        HideMovePreview();
        return true;
    }

    public bool BeginMove(Vector2 point)
    {
        if (!ready || dirty || !HutComplete || !hutModel) return false;
        var ray = view.ScreenPointToRay(point);
        foreach (var part in hutModel.GetComponentsInChildren<Renderer>())
        {
            if (!part.bounds.IntersectRay(ray)) continue;
            selected = -1;
            ShowMovePreview(CurrentHutOrigin,hutTurns);
            return Moving;
        }
        return false;
    }

    public CampGrid.Site ShowMovePreview(Vector2Int origin, int turns)
    {
        var result = PreviewHutMove(origin,turns);
        if (!ready || !HutComplete || dirty)
        {
            HideMovePreview();
            return result;
        }
        bool recolor = !moveGhost || result!=moveResult;
        if (!moveGhost)
        {
            moveGhost = Instantiate(Resources.Load<GameObject>("Hut02"),transform).transform;
            moveGhost.name = "Hut move preview";
            ghostParts = moveGhost.GetComponentsInChildren<Renderer>();
            foreach (var part in ghostParts)
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        moveSite = hut.Candidate(origin,turns);
        MoveTurns = (turns%4+4)%4;
        moveResult = result;
        PlaceHut02(moveGhost,moveSite);
        if (recolor)
        {
            var block = new MaterialPropertyBlock();
            Color tint = result==CampGrid.Site.Ready ? validMove : invalidMove;
            foreach (var part in ghostParts)
            {
                block.SetColor("_Color",Color.Lerp(part.sharedMaterial.color,tint,.48f));
                part.SetPropertyBlock(block);
            }
        }
        moveGhost.gameObject.SetActive(true);
        return result;
    }

    public void HideMovePreview()
    {
        if (moveGhost) moveGhost.gameObject.SetActive(false);
    }

    Vector2 GroundPoint(float x,float z)
    {
        var pixel = view.WorldToScreenPoint(new Vector3(x,0,z));
        return new Vector2(pixel.x,Screen.height-pixel.y);
    }

    static void PreviewLine(Vector2 a,Vector2 b,Color color)
    {
        var matrix = GUI.matrix;
        Vector2 d = b-a;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);
        GUI.color = new Color(.03f,.1f,.12f,.9f);
        GUI.DrawTexture(new Rect(a.x-2,a.y-2.5f,d.magnitude+4,5),Texture2D.whiteTexture);
        GUI.color = color;
        GUI.DrawTexture(new Rect(a.x-1,a.y-1.5f,d.magnitude+2,3),Texture2D.whiteTexture);
        GUI.matrix = matrix;
    }

    void DrawMovePreview()
    {
        if (!moveGhost || !moveGhost.gameObject.activeSelf || Event.current.type!=EventType.Repaint) return;
        var saved = GUI.color;
        var plot = moveSite.plot;
        bool valid = moveResult==CampGrid.Site.Ready;
        var color = valid ? validMove : invalidMove;
        var a = GroundPoint(plot.xMin-.5f,plot.yMin-.5f);
        var b = GroundPoint(plot.xMax-.5f,plot.yMin-.5f);
        var c = GroundPoint(plot.xMax-.5f,plot.yMax-.5f);
        var d = GroundPoint(plot.xMin-.5f,plot.yMax-.5f);
        PreviewLine(a,b,color);
        PreviewLine(b,c,color);
        PreviewLine(c,d,color);
        PreviewLine(d,a,color);
        var door = GroundPoint(moveSite.door.x,moveSite.door.y);
        var forward = ((a+c)*.5f-door).normalized;
        var right = new Vector2(-forward.y,forward.x);
        if (valid)
        {
            PreviewLine(door-forward*9,door+forward*8,color);
            PreviewLine(door+forward*8,door+right*7,color);
            PreviewLine(door+forward*8,door-right*7,color);
        }
        else
        {
            PreviewLine(door-Vector2.one*7,door+Vector2.one*7,color);
            PreviewLine(door+new Vector2(-7,7),door+new Vector2(7,-7),color);
        }
        GUI.color = saved;
        GUI.Box(new Rect(Screen.width/2f-112,Screen.height-86,224,28),
            valid ? "Move preview   /   Clear" : moveResult==CampGrid.Site.NoAccess ?
            "Keep doors and jobs accessible" : "Site blocked");
        GUI.Box(RotateButton,"Rotate 90°");
        GUI.Box(CancelButton,"Cancel");
        GUI.enabled = valid;
        GUI.Box(ConfirmMoveButton,"Confirm");
        GUI.enabled = true;
    }
}

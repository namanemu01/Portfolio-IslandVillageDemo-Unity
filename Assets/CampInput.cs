using UnityEngine;

public sealed class CampInput : MonoBehaviour
{
    Camp camp;
    Camera view;
    Transform pivot;
    Vector2 start, previous;
    bool tracking, dragged;
    bool orbiting;
    float lastOrbitX;
    bool pressedAxe, pressedBuild, pressedSite, pressedRescue;
    bool HitsRescue(Vector2 p) => camp.RescueButton.Contains(new Vector2(p.x,Screen.height-p.y)) && !HitsAxe(p);
    const float HoldSeconds = .5f;
    const int OrbitButton = 1; // Right mouse button. The wheel is reserved for zoom.
    float pressedAt;
    bool holdChecked;
    Vector2Int dragOrigin;
    enum MoveControl { Map, Rotate, Cancel, Confirm }
    MoveControl pressedControl;

    MoveControl ControlAt(Vector2 p)
    {
        p.y = Screen.height-p.y;
        if (camp.HutMenu && camp.MoveOption.Contains(p)) return MoveControl.Confirm;
        if (camp.Moving && camp.RotateButton.Contains(p)) return MoveControl.Rotate;
        if (camp.CancelButton.Contains(p)) return MoveControl.Cancel;
        if (camp.ConfirmMoveButton.Contains(p)) return MoveControl.Confirm;
        return MoveControl.Map;
    }

    Vector3 Ground(Vector2 p)
    {
        var ray = view.ScreenPointToRay(p);
        return ray.GetPoint(-ray.origin.y/ray.direction.y);
    }

    void MovePointer(Vector2 point, bool up)
    {
        if (pressedControl==MoveControl.Map && dragged)
        {
            var delta = Ground(point)-Ground(start);
            var origin = dragOrigin + Vector2Int.RoundToInt(new Vector2(delta.x,delta.z));
            if (origin!=camp.MoveOrigin) camp.ShowMovePreview(origin,camp.MoveTurns);
        }
        if (!up) return;
        tracking = false;
        if (dragged || ControlAt(point)!=pressedControl) return;
        if (pressedControl==MoveControl.Cancel) camp.HideMovePreview();
        else if (pressedControl==MoveControl.Confirm) camp.ConfirmMove();
        else if (pressedControl==MoveControl.Rotate) camp.ShowMovePreview(camp.MoveOrigin,camp.MoveTurns+1);
    }
    bool HitsBuild(Vector2 p) => (camp.BuildButton.Contains(new Vector2(p.x, Screen.height-p.y)) || camp.Marker.Contains(new Vector2(p.x, Screen.height-p.y))) && !HitsAxe(p);
    bool HitsSite(Vector2 p) => camp.ChooseSiteButton.Contains(new Vector2(p.x,Screen.height-p.y)) && !HitsAxe(p);

    public void Init(Camp owner, Camera cameraView, Transform root)
    {
        camp = owner;
        view = cameraView;
        pivot = root;
    }

    bool HitsAxe(Vector2 point) =>
        camp.Axe.Contains(new Vector2(point.x, Screen.height - point.y));

    void Zoom(float change)
    {
        view.orthographicSize = Mathf.Clamp(view.orthographicSize-change,3,7);
        tracking = false;
    }

    void Orbit(float x, bool begin)
    {
        tracking = false;
        if (!begin && orbiting)
            pivot.Rotate(0, (x-lastOrbitX)*180f/Screen.width, 0);
        lastOrbitX = x;
        orbiting = true;
    }

    void OnDisable() => CancelGesture();
    void CancelGesture()
    {
        tracking = orbiting = false;
        if (camp && camp.Moving) camp.HideMovePreview();
        if (camp) camp.CloseHutMenu();
    }
    void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelGesture();
    }

    void Update()
    {
        if ((camp.Moving || camp.HutMenu) && Input.GetKeyDown(KeyCode.Escape))
        {
            CancelGesture();
            return;
        }
        if (Input.touchCount == 0 && Input.GetMouseButton(OrbitButton))
        {
            Orbit(Input.mousePosition.x, Input.GetMouseButtonDown(OrbitButton));
            return;
        }
        orbiting = false;
        if (Input.touchCount >= 2)
        {
            Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
            var span = a.position-b.position;
            Zoom((span.magnitude-(span-a.deltaPosition+b.deltaPosition).magnitude)*8/Screen.height);
            return;
        }
        if (Input.touchCount == 1)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Canceled) { CancelGesture(); return; }
            Pointer(t.position,t.phase == TouchPhase.Began,t.phase == TouchPhase.Ended);
            return;
        }
        float wheel = Input.mouseScrollDelta.y;
        if (wheel != 0) { Zoom(wheel*.4f); return; }
        Pointer(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButtonUp(0));
    }

#if UNITY_EDITOR
    public void SimulateOrbit(float x, bool begin) => Orbit(x, begin);
    public void SimulateZoom(float change) => Zoom(change);
    public void SimulatePointer(Vector2 point, bool down, bool up) => Pointer(point, down, up);
#endif

    void Pointer(Vector2 point, bool down, bool up)
    {
        // A release outside the game window cannot confirm a clipped action.
        if ((down || up || (tracking && camp.Moving)) &&
            !new Rect(0, 0, Screen.width, Screen.height).Contains(point))
        {
            // Ignore samples beyond the window, but allow a held drag to return.
            if (up && tracking && camp.Moving) CancelGesture();
            else if (down || up) tracking = false;
            return;
        }
        if (down)
        {
            tracking = true;
            dragged = false;
            start = previous = point;
            pressedAt = Time.unscaledTime;
            holdChecked = false;
            // A map press dismisses the menu and starts the same pan/hold gesture.
            if (camp.HutMenu && ControlAt(point)==MoveControl.Map) camp.CloseHutMenu();
            if (camp.Moving || camp.HutMenu)
            {
                pressedControl = ControlAt(point);
                dragOrigin = camp.MoveOrigin;
                return;
            }
            pressedAxe = HitsAxe(point);
            pressedBuild = HitsBuild(point);
            pressedSite = HitsSite(point);
            pressedRescue = HitsRescue(point);
        }
        if (!tracking) return;
        dragged |= (point-start).magnitude > Mathf.Max(6,Screen.height*.012f);
        if (camp.HutMenu)
        {
            if (!up) return;
            tracking = false;
            if (!dragged && pressedControl==MoveControl.Confirm && ControlAt(point)==pressedControl)
                camp.ConfirmHutMenu();
            else camp.CloseHutMenu();
            return;
        }
        if (!camp.Moving && !holdChecked && !dragged && !pressedAxe && !pressedBuild && !pressedSite && !pressedRescue &&
            Time.unscaledTime-pressedAt>=HoldSeconds)
        {
            holdChecked = true;
            if (camp.BeginMove(start))
            {
                pressedControl = MoveControl.Map;
                dragOrigin = camp.MoveOrigin;
            }
        }
        if (camp.Moving) { MovePointer(point,up); return; }
        if (dragged && !pressedAxe)
        {
            Vector2 delta = (previous-point)*(2*view.orthographicSize/Screen.height);
            pivot.position = Vector3.ClampMagnitude(pivot.position +
                pivot.right*delta.x + pivot.forward*(delta.y*1.414214f),3);
        }
        previous = point;
        if (!up) return;
        tracking = false;
        if (dragged || pressedAxe != HitsAxe(point)) return;
        if (pressedRescue!=HitsRescue(point)) return;
        if (pressedRescue) { camp.RescueAction(); return; }
        if (pressedBuild != HitsBuild(point) || pressedSite != HitsSite(point)) return;
        if (pressedSite) { camp.BeginSiteSelection(); return; }
        if (pressedBuild)
        {
            if (camp.PendingCelebration) camp.AcknowledgeHut();
            else camp.StartHut();
        }
        else if (pressedAxe) camp.Confirm();
        else
        {
            camp.Select(point);
            if (camp.SelectedKind=="") camp.OpenHutMenu(point);
        }
    }
}

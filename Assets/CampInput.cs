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
    bool pressedAxe, pressedBuild;
    bool HitsBuild(Vector2 p) => (camp.BuildButton.Contains(new Vector2(p.x, Screen.height-p.y)) || camp.Marker.Contains(new Vector2(p.x, Screen.height-p.y))) && !HitsAxe(p);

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

    void OnDisable() => tracking = orbiting = false;
    void OnApplicationFocus(bool focused)
    {
        if (!focused) tracking = orbiting = false;
    }

    void Update()
    {
        if (Input.touchCount == 0 && Input.GetMouseButton(2))
        {
            Orbit(Input.mousePosition.x, Input.GetMouseButtonDown(2));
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
            if (t.phase == TouchPhase.Canceled) { tracking = false; return; }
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
        if ((down || up) && !new Rect(0, 0, Screen.width, Screen.height).Contains(point))
        {
            tracking = false;
            return;
        }
        if (down)
        {
            tracking = true;
            dragged = false;
            start = previous = point;
            pressedAxe = HitsAxe(point);
            pressedBuild = HitsBuild(point);
        }
        if (!tracking) return;
        dragged |= (point-start).magnitude > Mathf.Max(6,Screen.height*.012f);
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
        if (pressedBuild != HitsBuild(point)) return;
        if (pressedBuild)
        {
            if (camp.PendingCelebration) camp.AcknowledgeHut();
            else camp.StartHut();
        }
        else if (pressedAxe) camp.Confirm();
        else camp.Select(point);
    }
}

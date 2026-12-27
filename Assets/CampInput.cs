using UnityEngine;

public sealed class CampInput : MonoBehaviour
{
    Camp camp;
    Camera view;
    Transform pivot;
    Vector2 start, previous;
    bool tracking, dragged;
    int pressed;

    public void Init(Camp owner, Camera cameraView, Transform root)
    {
        camp = owner;
        view = cameraView;
        pivot = root;
    }

    Rect Turn => new Rect(Screen.width-78,10,68,52);
    void OnGUI() => GUI.Box(Turn,"90°");

    int Target(Vector2 point)
    {
        var gui = new Vector2(point.x, Screen.height-point.y);
        if (Turn.Contains(gui)) return 1;
        if (camp.Axe.Contains(gui)) return 2;
        return 0;
    }

    void Zoom(float change)
    {
        view.orthographicSize = Mathf.Clamp(view.orthographicSize-change,3,7);
        tracking = false;
    }

    void Update()
    {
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
            pressed = Target(point);
        }
        if (!tracking) return;
        dragged |= (point-start).magnitude > Mathf.Max(6,Screen.height*.012f);
        if (dragged && pressed == 0)
        {
            Vector2 delta = (previous-point)*(2*view.orthographicSize/Screen.height);
            pivot.position = Vector3.ClampMagnitude(pivot.position +
                pivot.right*delta.x + pivot.forward*(delta.y*1.414214f),3);
        }
        previous = point;
        if (!up) return;
        tracking = false;
        if (dragged || pressed != Target(point)) return;
        if (pressed == 1) pivot.Rotate(0,90,0);
        else if (pressed == 2) camp.Confirm();
        else camp.Select(point);
    }
}

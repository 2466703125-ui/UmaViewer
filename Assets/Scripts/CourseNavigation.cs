using UnityEngine;
using UnityEngine.EventSystems;

public sealed partial class CourseScene
{
    const float MinDistance = .25f;
    const float MaxDistance = 2400f;
    const float ClickSlop = 5f;
    enum Gesture { Idle, Click, Orbit, Look, Pan }
    Gesture gesture;
    Vector2 pressPoint, previousClick, zoomPoint;
    float clickTime = -1, zoomTime = -1;
    CursorLockMode savedLock;
    bool savedVisible;

    static bool EditingText()
    {
        var selectedObject = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        return selectedObject && (selectedObject.GetComponent<UnityEngine.UI.InputField>() ||
            selectedObject.GetComponent<TMPro.TMP_InputField>());
    }

    void OnApplicationFocus(bool active)
    {
        if (!active) SuspendNavigation();
    }

    void OnDisable() => SuspendNavigation();

    void SuspendNavigation()
    {
        if(walking)
        {
            ReleaseWalkPointer();
            // FinalIK resets the limbs in Update, even on the last frame
            // before a window switch. Sample the manual graph without
            // advancing input, movement, the idle timer or the stride.
            if(walker!=null && walker.Animated && walker.Model && walker.Model.isActiveAndEnabled)
                walker.Pose(feet,heading,0,walkSpeed,0,turnBank,torsoLean,pace.Coasting);
        }
        StopNavigation();
    }

    void StopNavigation()
    {
        if (gesture==Gesture.Look)
        {
            Cursor.lockState=savedLock;
            Cursor.visible=savedVisible;
        }
        gesture=Gesture.Idle;
        clickTime=zoomTime=-1;
    }

    void BeginLook()
    {
        StopNavigation();
        savedLock=Cursor.lockState;
        savedVisible=Cursor.visible;
        gesture=Gesture.Look;
        Cursor.lockState=CursorLockMode.Locked;
        Cursor.visible=false;
    }

    void Turn(Vector2 degrees,bool inPlace)
    {
        var eye=focus-Quaternion.Euler(pitch,yaw,0)*Vector3.forward*radius;
        yaw+=degrees.x;
        pitch=Mathf.Clamp(pitch-degrees.y,-89.9f,89.9f);
        if (inPlace) focus=eye+Quaternion.Euler(pitch,yaw,0)*Vector3.forward*radius;
    }

    void Pan(Vector2 pixels,float speed)
    {
        // At normal distances one screen of dragging moves one field of view.
        // Keep a useful travel rate when inspecting tiny details up close.
        float scale=2*Mathf.Max(8,radius)*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*.5f)/cam.pixelHeight;
        focus-=Quaternion.Euler(pitch,yaw,0)*new Vector3(pixels.x,pixels.y,0)*(scale*speed);
    }

    void Fly(Vector3 input,float speed,float seconds)
    {
        var planar=Quaternion.Euler(pitch,yaw,0)*new Vector3(input.x,0,input.z);
        var motion=Vector3.ClampMagnitude(planar+Vector3.up*input.y,1);
        focus+=motion*(Mathf.Clamp(radius*.6f,10,120)*seconds*speed);
    }

    void Zoom(Vector2 screen,float steps,float speed)
    {
        var forward=cam.transform.forward;
        var ray=cam.ScreenPointToRay(screen);
        // Measure depth once at the start of a scroll burst. The camera moves
        // along the ray, keeping the pointed-at feature under the cursor.
        if (steps>0 && (Time.unscaledTime-zoomTime>.35f || (screen-zoomPoint).sqrMagnitude>900)
            && PickCourse(screen,out var hit))
        {
            radius=Mathf.Clamp(Vector3.Dot(hit-cam.transform.position,forward),MinDistance,MaxDistance);
            focus=cam.transform.position+forward*radius;
        }
        zoomTime=Time.unscaledTime;
        zoomPoint=screen;
        float next=Mathf.Clamp(radius*Mathf.Pow(.88f,steps*speed),MinDistance,MaxDistance);
        focus+=(ray.direction/Vector3.Dot(ray.direction,forward)-forward)*(radius-next);
        radius=next;
    }

    bool FocusAt(Vector2 screen)
    {
        if (!PickCourse(screen,out var hit)) return false;
        Vector3 delta=hit-cam.transform.position;
        if (delta.magnitude<MinDistance || delta.magnitude>MaxDistance) return false;
        focus=hit;
        radius=delta.magnitude;
        yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg;
        pitch=-Mathf.Asin(Mathf.Clamp(delta.y/radius,-1,1))*Mathf.Rad2Deg;
        zoomTime=-1;
        return true;
    }

    void ClickAt(Vector2 screen,float time)
    {
        if (time-clickTime<=.34f && (screen-previousClick).sqrMagnitude<=ClickSlop*ClickSlop)
        {
            clickTime=-1;
            FocusAt(screen);
        }
        else
        {
            clickTime=time;
            previousClick=screen;
        }
    }

    static int Axis(KeyCode positive, KeyCode negative) =>
        (Input.GetKey(positive)?1:0)-(Input.GetKey(negative)?1:0);

    void NavigateCourse()
    {
        var settings=UmaViewerUI.Instance ? UmaViewerUI.Instance.CameraSettings : null;
        float speed=settings ? settings.MovementSpeed*(settings.CameraMode==0 ? 2f : 1f) : 1f;
        bool slow=Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl);
        bool fast=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        speed*=slow ? .15f : fast ? 4f : 1f;
        Vector2 pointer=Input.mousePosition;
        bool inView=cam.pixelRect.Contains(pointer) && !(EventSystem.current && EventSystem.current.IsPointerOverGameObject());
        Vector2 delta=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"));

        if (gesture==Gesture.Look && (!Input.GetMouseButton(1) || Input.GetKeyDown(KeyCode.Escape)
            || Cursor.lockState!=CursorLockMode.Locked))
        {
            StopNavigation();
            return;
        }
        if (gesture==Gesture.Idle && inView)
        {
            if (Input.GetMouseButtonDown(1)) BeginLook();
            else if (Input.GetMouseButtonDown(2)) { StopNavigation(); gesture=Gesture.Pan; }
            else if (Input.GetMouseButtonDown(0))
            {
                pressPoint=pointer;
                gesture=Gesture.Click;
                zoomTime=-1;
            }
        }
        if (gesture==Gesture.Click && (pointer-pressPoint).sqrMagnitude>ClickSlop*ClickSlop)
        {
            gesture=Gesture.Orbit;
            clickTime=-1;
        }
        switch (gesture)
        {
            case Gesture.Click:
            case Gesture.Orbit:
                if (!Input.GetMouseButton(0))
                {
                    if (gesture==Gesture.Click && Input.GetMouseButtonUp(0) && inView)
                        ClickAt(pointer,Time.unscaledTime);
                    gesture=Gesture.Idle;
                }
                else if (gesture==Gesture.Orbit) Turn(delta*3,false);
                break;
            case Gesture.Pan:
                if (!Input.GetMouseButton(2)) gesture=Gesture.Idle;
                else if (!Input.GetMouseButtonDown(2)) Pan(delta*10,speed);
                break;
            case Gesture.Look:
                if (!Input.GetMouseButtonDown(1))
                    Turn(delta*(slow ? .45f : 2f)*(settings && settings.CameraMode!=0 ? settings.RotationSpeed : 1),true);
                break;
        }
        bool looking=gesture==Gesture.Look;
        if (looking || gesture==Gesture.Idle)
        {
            float scroll=Input.mouseScrollDelta.y;
            if (!looking && inView && scroll!=0)
            {
                clickTime=-1;
                float zoom=settings ? Mathf.Sqrt(settings.ZoomSpeed/.2f) : 1;
                Zoom(pointer,scroll,zoom*(slow ? .25f : 1));
            }
            var movement=new Vector3(looking?Axis(KeyCode.D,KeyCode.A):0,
                Axis(KeyCode.E,KeyCode.Q),looking?Axis(KeyCode.W,KeyCode.S):0);
            if (movement!=Vector3.zero)
            {
                clickTime=zoomTime=-1;
                Fly(movement,speed,Mathf.Min(Time.unscaledDeltaTime,.1f));
            }
        }
    }
}

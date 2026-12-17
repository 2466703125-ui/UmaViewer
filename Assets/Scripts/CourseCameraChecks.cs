using System.Collections;
using UnityEngine;

public sealed partial class CourseScene
{
    IEnumerator CheckCourseCamera()
    {
        int failures=0;
        void Check(bool ok,string label)
        {
            if (!ok) failures++;
            Debug.Log($"[NavTest] {label} ok={ok}");
        }

        SwitchTo("10001",0);
        if (!course || !details) { Application.Quit(2); yield break; }
        yield return null;
        DetailView(1);
        yield return new WaitForEndOfFrame();
        Vector3 eye=cam.transform.position;
        Vector3 screenFace=new Vector3(-86,8,27.63f);
        Vector2 pointer=cam.WorldToScreenPoint(screenFace);
        bool picked=PickCourse(pointer,out var point);
        Check(picked && (point-screenFace).magnitude<.12f,$"screen {point}");
        ClickAt(pointer,1);
        ClickAt(pointer,1.2f);
        Place();
        Check((focus-screenFace).magnitude<.12f && (eye-cam.transform.position).magnitude<.01f,"double click");
        var pivot=focus;
        Turn(new Vector2(21,6),false);
        Place();
        Check(focus==pivot && (eye-cam.transform.position).magnitude>1,"orbit");
        eye=cam.transform.position;
        Turn(new Vector2(-32,25),true);
        Place();
        Check((eye-cam.transform.position).magnitude<.01f && pitch<0,"look up in place");
        radius=1;
        pivot=focus;
        Pan(new Vector2(0,cam.pixelHeight/4f),1);
        Check((pivot-focus).magnitude>1.5f && Vector3.Dot((pivot-focus).normalized,cam.transform.up)>.999f,"screen pan");
        pivot=focus;
        Fly(Vector3.forward,1,.1f);
        Check((focus-pivot-cam.transform.forward).magnitude<.01f,"fly forward");
        pivot=focus;
        Fly(Vector3.up,4,.1f);
        Fly(Vector3.down,.15f,.1f);
        Check((focus-pivot-Vector3.up*3.85f).magnitude<.01f,"fast and slow elevation");

        DetailView(1);
        eye=cam.transform.position;
        Zoom(pointer,2,1);
        Place();
        Check(((Vector2)cam.WorldToScreenPoint(screenFace)-pointer).magnitude<.1f &&
            (cam.transform.position-eye).magnitude>1,"zoom under pointer");
        Zoom(pointer,120,1);
        Place();
        Check(Mathf.Abs(radius-MinDistance)<.001f,"near stop");
        Zoom(pointer,-120,1);
        Check(Mathf.Abs(radius-MaxDistance)<.001f,"far stop");

        focus=new Vector3(80,0,102);
        yaw=180; pitch=89; radius=35;
        Place();
        Vector2 middle=cam.pixelRect.center;
        Check(PickCourse(middle,out point) && (point-focus).magnitude<1,$"turf {point}");
        focus.y=80;
        pitch=-60;
        Place();
        Check(!FocusAt(middle),"sky miss");
        pitch=10;
        SetGate(0,true);
        yield return null;
        Check(gateObject && PickCourse(cam.WorldToScreenPoint(goal+Vector3.up*2),out point)
            && (point-goal).magnitude<5,$"finish {point}");
        SelectRoute(0);
        yield return null;
        // The start anchor sits inside the first open stall. Target the
        // actual top rail and central upright on the near side of gate001.
        Check(startObject,"start gate loaded");
        if (startObject)
        {
            foreach(var local in new[]{new Vector3(3.43f,2.14f,-.637f),new Vector3(5.485f,1.21f,-.637f)})
            {
                var target=startObject.transform.TransformPoint(local);
                bool hit=PickCourse(cam.WorldToScreenPoint(target),out point);
                Check(hit && (point-target).magnitude<.15f,$"gate target={target} hit={point}");
            }
            var gap=startObject.transform.TransformPoint(new Vector3(0,1.6f,0));
            Check(PickCourse(cam.WorldToScreenPoint(gap),out point) && Mathf.Abs(point.y)<.4f &&
                (point-gap).magnitude>5,$"open stall to ground {point}");
        }

        var camera=cam;
        bool visible=Cursor.visible;
        var mode=Cursor.lockState;
        BeginLook();
        Close();
        Check(!pickMaterial && !pickPixel && gesture==Gesture.Idle && Cursor.visible==visible &&
            Cursor.lockState==mode && camera.transform.position==savedPos &&
            camera.transform.rotation==savedRot && camera.nearClipPlane==savedNear &&
            camera.farClipPlane==savedFar && camera.fieldOfView==savedFov &&
            (!orbit || orbit.enabled==orbitEnabled),"restore");
        Debug.Log("[CameraCheck] failed="+failures);
        Application.Quit(failures==0?0:3);
    }
}

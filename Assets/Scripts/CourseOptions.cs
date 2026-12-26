using System;
using System.IO;
using System.Linq;
using UnityEngine;

public sealed partial class CourseScene
{
    [Serializable] class Gate
    {
        public string track, title, path;
        public bool dirt;
        public Route[] routes;
        public bool Multiple => routes.Length > 1;
        public string Direction => Route.CommonDirection(routes);
        public string Surface => UiLocale.Get(dirt ? "course.dirt" : "course.turf");
        public string Name => string.Format(UiLocale.Get("course.gate"),Surface,UiLocale.TextFor(title),
            Multiple ? string.Format(UiLocale.Get("course.dist"),routes.Select(r=>r.distance).Distinct().Count())
                     : string.Format(UiLocale.Get("course.m"),routes[0].distance));
    }
    [Serializable] class Route
    {
        public string startPath;
        public Vector3 startPoint;
        public float startYaw, startRoll;
        public bool reverse;
        public int distance, loop, turn;
        // Use race_course_set.turn. Straight routes also use a forward-facing gate.
        public string Direction => turn==1 ? "顺" : turn==2 ? "逆" : "";
        public static string CommonDirection(System.Collections.Generic.IEnumerable<Route> routes)
        {
            string direction = null;
            foreach (var route in routes)
            {
                if (direction==null) direction = route.Direction;
                if (direction=="" || direction!=route.Direction) return "";
            }
            return direction ?? "";
        }
        public string Label => string.Format(UiLocale.Get("course.m"),distance) +
            (loop==2 ? " · "+UiLocale.Get("course.inner") : loop==3 ? " · "+UiLocale.Get("course.outer") :
             loop==4 ? " · "+UiLocale.Get("course.both") : "");
    }
    [Serializable] class GateList { public Gate[] items; }

    static readonly string[] WeatherCodes = {"112","122","132","442"};
    static readonly string[] WeatherNames = {"晴天","阴天","雨天","雪天"};
    CoursePanel panel;
    GameObject gateObject, precipitation;
    UmaDatabaseEntry gateEntry;
    Gate[] gates;
    Gate[] Choices => gates.Where(g => g.track == selected).ToArray();
    int weather, gateIndex;
    bool gateVisible;
    bool startVisible = true;
    int routeIndex = -1;
    Gate CurrentGate => Choices[gateIndex];
    Route CurrentRoute => !CurrentGate.Multiple ? CurrentGate.routes[0] :
        routeIndex<0 ? null : CurrentGate.routes[routeIndex];
    GameObject startObject;
    UmaDatabaseEntry startEntry;

    GameObject Spawn(string path, Transform parent)
    {
        var prefab = Acquire(path).LoadAllAssets<GameObject>().Single(x =>
            string.Equals(x.name,Path.GetFileName(path),StringComparison.OrdinalIgnoreCase));
        return Instantiate(prefab,parent,false);
    }

    void ApplyGate()
    {
        var gate = Choices[gateIndex];
        var anchor = course.GetComponentsInChildren<Transform>(true).First(t =>
            t.name == (gate.dirt ? "pos_goal_dirt" : "pos_goal_turf"));
        goal = anchor.position;
        ReplaceGate(ref gateObject,ref gateEntry,gateVisible ? gate.path : null,anchor);
        if (!gateObject) gateVisible = false;
        ApplyStart();
    }

    void ReplaceGate(ref GameObject instance, ref UmaDatabaseEntry entry, string path, Transform parent)
    {
        if (instance)
        {
            instance.SetActive(false);
            Destroy(instance);
            instance = null;
        }
        if (entry != null)
        {
            acquired.Remove(entry);
            UmaAssetManager.UnloadAssetBundle(entry,true);
            entry = null;
        }
        if (path==null) return;
        int count = acquired.Count;
        try
        {
            instance = Spawn(path,parent);
            entry = acquired.Last();
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.SetActive(true);
        }
        catch (Exception e)
        {
            if (acquired.Count > count)
            {
                UmaAssetManager.UnloadAssetBundle(acquired[count],true);
                acquired.RemoveAt(count);
            }
            Debug.LogError("[Course gate] " + e);
            UmaViewerUI.Instance.ShowMessage("Gate unavailable: " + path,UIMessageType.Error);
        }
    }

    void ApplyStart()
    {
        UpdateVisionCourse();
        var route = CurrentRoute;
        bool show = startVisible && route!=null;
        if (!show || !startObject || startEntry.Name!=route.startPath)
            ReplaceGate(ref startObject,ref startEntry,show ? route.startPath : null,course.transform);
        if (!show) return;
        if (!startObject) { startVisible=false; return; }
        startObject.transform.SetPositionAndRotation(route.startPoint,Quaternion.Euler(0,route.startYaw,route.startRoll));
        foreach (var t in startObject.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("number_",StringComparison.Ordinal)) t.gameObject.SetActive(true);
        }
    }

    void SetStart(bool visible)
    {
        if (CurrentRoute==null) return;
        StopWalk();
        startVisible = visible;
        if (course) ApplyStart();
        else SwitchTo(selected,weather);
        if (startObject) StartView();
        panel.Refresh();
    }

    void SelectRoute(int index)
    {
        routeIndex = index;
        SetStart(true);
    }

    void StartView()
    {
        if (!startObject) return;
        StopWalk();
        var route = CurrentRoute;
        var bounds = new Bounds(route.startPoint,Vector3.zero);
        foreach (var mesh in startObject.GetComponentsInChildren<MeshRenderer>())
            bounds.Encapsulate(mesh.bounds);
        yaw = route.startYaw + (route.reverse ? 0 : 180) + 12;
        pitch = 10;
        radius = Mathf.Max(16, 2.62f*bounds.size.magnitude/cam.aspect);
        // Leave room for the panel on the left.
        focus = bounds.center - Quaternion.Euler(0,yaw,0)*Vector3.right*radius*cam.aspect*0.107f;
        Place();
    }

    void SetGate(int index, bool visible)
    {
        StopWalk();
        if (gateIndex!=index) routeIndex=-1;
        gateIndex = index;
        gateVisible = visible;
        if (course) ApplyGate();
        else SwitchTo(selected,weather);
        if (gateObject) GateView();
        panel.Refresh();
    }

    void GateView()
    {
        StopWalk();
        // Longchamp includes the taller race sign behind the finish post.
        bool longchamp = selected=="10201";
        focus = goal + Vector3.up * (longchamp ? 3.1f : 2.1f);
        yaw = 188 + gateObject.transform.eulerAngles.y;
        pitch = 6;
        radius = longchamp ? 16 : 10;
        Place();
    }

    void View(int mode)
    {
        if (!course) SwitchTo(selected,weather);
        if (!course) return;
        if (mode == 1 && gateObject) { GateView(); return; }
        if (mode == 1) Finish();
        else
        {
            Overview();
            if (mode == 2) pitch = 89;
        }
        Place();
    }
}

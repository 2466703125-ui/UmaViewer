using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Owns only this course's acquired bundle references, material copies and camera state.
// Evaluate the manually-clocked runner before the character's late spring simulation and face lighting.
[DefaultExecutionOrder(-100)]
public sealed partial class CourseScene : MonoBehaviour
{
    public static readonly IReadOnlyDictionary<string,string> Courses = new Dictionary<string,string>
    {
        {"10001","札幌"}, {"10009","阪神"}, {"10201","隆尚"},
        {"10002","函馆"}, {"10003","新潟"}, {"10004","福岛"},
        {"10005","中山"}, {"10006","东京"}, {"10007","中京"},
        {"10008","京都"}, {"10010","小仓"}, {"10101","大井"},
        {"10103","川崎"}, {"10104","船桥"}, {"10105","盛冈"},
        {"10202","圣塔安妮塔"}
    };
    readonly string[] ids = Courses.Keys.ToArray();
    string selected = "10001";
    float viewScale;
    [Serializable] class Recipe
    {
        public string[] prefabs;
        public string[] distantTrees;
        public Binding[] bindings;
        public Color shadow, haze, sunlight;
        public float fogHeight;
        public string sky;
    }
    [Serializable] class Binding { public string material, property, texture; }
    readonly List<UmaDatabaseEntry> acquired = new List<UmaDatabaseEntry>();
    readonly Dictionary<Material,Material> copies = new Dictionary<Material,Material>();
    GameObject course;
    GameObject sky;
    MeshRenderer[] horizon;
    static readonly int ShadowId = Shader.PropertyToID("_Global_LightmapShadowColor");
    static readonly int FogId = Shader.PropertyToID("_Global_FogColor");
    static readonly int HeightId = Shader.PropertyToID("_Global_MaxHeight");
    static readonly int SunId = Shader.PropertyToID("_Global_LightmapColor");
    Color oldFog, oldSun;
    float oldHeight;
    Color previousShadow, previousBackground;
    CameraClearFlags previousFlags;
    Camera cam;
    CameraOrbit orbit;
    Vector3 savedPos, focus, center, goal;
    Quaternion savedRot;
    float savedFar, savedNear, savedFov, yaw, pitch, radius;
    bool orbitEnabled;
    bool testing;
    SapporoDetail details;
    bool detailed = true;
    static readonly (string name, Vector3 point,float heading,float angle,float distance)[] DetailViews = {
        ("stands",new Vector3(58,13,151),-22f,9f,91f),
        ("screen",new Vector3(-82,7.7f,28),161f,10f,35f),
        ("line",new Vector3(85,4,135),37f,7f,42f),
        ("garden",new Vector3(-81,1.5f,31),144f,12f,13f),
        ("moiwa",new Vector3(-105,5.7f,164),54f,24f,12f),
        ("tables",new Vector3(-34,1.8f,35),156f,8f,17f),
        ("rails",new Vector3(34,.61f,89.74f),65f,8f,4.2f),
        ("grove",new Vector3(-107,7,-284),-128f,5f,43f),
        ("hedge",new Vector3(-16,1,53),-128f,15f,7f),
        ("park",new Vector3(-75,1,-14),-90f,22f,126f),
        ("shrubs",new Vector3(78,1,23),-25f,12f,9f),
        ("infield",new Vector3(-74,1,-23),90f,20f,100f),
        ("pavilion",new Vector3(-92.15f,1.42f,-15.51f),63f,11f,9.7f),
        ("hall",new Vector3(10,2,-6),53f,13f,28f),
        ("rotunda",new Vector3(-36.51f,2,-3.26f),121f,18f,28f),
        ("lawn",new Vector3(-87,.25f,-33),61f,9f,10f),
        ("wings",new Vector3(-116,1.55f,-32),124f,17f,22f),
        ("annex",new Vector3(-67,1,-61),124f,16f,29f)
    };

    public void Initialize()
    {
        string[] args = Environment.GetCommandLineArgs();
        bool panelTest = args.Contains("-panel-test");
        bool qualityCheck=args.Contains("-quality-check");
        bool photoCheck=args.Contains("-photo-check");
        bool exploreCheck=args.Contains("-explore-check"), explore=args.Contains("-sapporo-explore") || args.Contains("-sapporo-race");
        testing = args.Contains("-course-test") || panelTest || qualityCheck || photoCheck || exploreCheck || args.Contains("-measure-quality");
        gates = JsonUtility.FromJson<GateList>(Resources.Load<TextAsset>("CourseGates").text).items;
        panel = new CoursePanel(this);
        speedometer=new SapporoSpeedometer(testing,panel.RoundedPanel);
        UmaAssetManager.OnLoadedBundleClear += ExitCourse;
        if (testing || (explore && args.Contains("-explore-log"))) Debug.unityLogger.logEnabled = true;
        int index = Array.IndexOf(args,"-course");
        if (panelTest || index >= 0) panel.Show();
        int liveTest = Array.IndexOf(args, "-live-test");
        bool lightCheck=args.Contains("-day-check");
        bool climateCheck=args.Contains("-weather-check") || lightCheck;
        natural=explore || exploreCheck || climateCheck || qualityCheck || photoCheck || args.Contains("-sapporo-natural") || args.Contains("-natural-check");
        InitializeQuality(args,testing || climateCheck || args.Contains("-natural-check") || args.Contains("-summer-check"));
        if(natural || args.Contains("-sapporo-hd") || args.Contains("-summer-check"))
        {
            summerTour=studyMode=true;
            emptyStands=true;
            gateVisible=true;
            if(climateCheck || args.Contains("-summer-check") || args.Contains("-natural-check"))
            {
                testing=true;
                Debug.unityLogger.logEnabled=true;
                StartCoroutine(climateCheck?CheckWeather(lightCheck):natural?CheckNatural():CheckSummer());
            }
            else
            {
                if(natural) modeExpires=Time.unscaledTime+6;
                summerRequested=true;
                SwitchTo("10001",0);
                if(course)
                {
                    if(natural) WeatherView(0);
                    else SummerView(0);
                    if(Application.isBatchMode && args.Contains("-integrated-2k-check")) StartCoroutine(IntegratedCourseChecks());
                    else if(exploreCheck) StartCoroutine(CheckExplore());
                    else if(explore) StartCoroutine(BeginWalk(args.Contains("-sapporo-race")));
                    else if(photoCheck) StartCoroutine(CheckPhotos(args));
                    else if(qualityCheck) StartCoroutine(CheckQuality());
                    else if(testing && args.Contains("-measure-quality")) StartCoroutine(MeasureQuality(args));
                }
            }
        }
        else if(args.Contains("-study-check") || args.Contains("-venue-check"))
        {
            testing=true;
            Debug.unityLogger.logEnabled=true;
            StartCoroutine(CheckStudy(args.Contains("-venue-check")));
        }
        else if(args.Contains("-sapporo-complete"))
        {
            studyMode=true;
            SwitchTo("10001",0);
            StudyView(9);
        }
        else if(args.Contains("-sapporo-study") || args.Contains("-sapporo-gardens"))
        {
            studyMode=true;
            SwitchTo("10001",0);
            StudyView(args.Contains("-sapporo-gardens")?5:0);
        }
        else if (args.Contains("-course-camera-test"))
        {
            testing = true;
            Debug.unityLogger.logEnabled = true;
            StartCoroutine(CheckCourseCamera());
        }
        else if (args.Contains("-sapporo-check"))
        {
            testing = true;
            Debug.unityLogger.logEnabled = true;
            StartCoroutine(CheckSapporo());
        }
        else if (args.Contains("-language-test"))
        {
            Debug.unityLogger.logEnabled = true;
            StartCoroutine(CheckLanguages());
        }
        else if (args.Contains("-profile-test"))
        {
            Debug.unityLogger.logEnabled = true;
            StartCoroutine(CheckProfiles());
        }
        else if (liveTest >= 0 && liveTest + 1 < args.Length && !liveCheckStarted)
        {
            Debug.unityLogger.logEnabled = true;
            liveCheckStarted = true;
            UmaSceneController.instance.StartCoroutine(CheckLive(args[liveTest+1]));
        }
        else if (args.Contains("-switch-test"))
        {
            Debug.unityLogger.logEnabled = true;
            StartCoroutine(CheckPreviewSwitching());
        }
        else if (args.Contains("-model-test"))
        {
            Debug.unityLogger.logEnabled = true;
            StartCoroutine(CheckCharacters());
        }
        else if (panelTest) StartCoroutine(CheckPanel());
        else if (testing) StartCoroutine(CheckViews());
        else if (index>=0 && index+1<args.Length) {
            if(args.Contains("-kawasaki-check") || args.Contains("-kawasaki-survey")) Debug.unityLogger.logEnabled=true;
            if(args.Contains("-kyoto-survey") || args.Contains("-kyoto-check")) Debug.unityLogger.logEnabled=true;
            if(args.Contains("-chukyo-check") || args.Contains("-chukyo-survey") || args.Contains("-tokyo-survey") || args.Contains("-tokyo-check")) Debug.unityLogger.logEnabled=true;
            if(args[index+1]=="10006" || args[index+1]=="10007" || args[index+1]=="10008"){natural=true;summerTour=studyMode=summerRequested=emptyStands=true;}
            Select(args[index+1]);
            if(args.Contains("-kyoto-survey")) StartCoroutine(KyotoSurvey());
            else if(args.Contains("-kyoto-check")) StartCoroutine(KyotoChecks());
            else if(args.Contains("-chukyo-check")) StartCoroutine(ChukyoChecks());
            else if(args.Contains("-chukyo-survey")) StartCoroutine(TokyoSurvey(true));
            else if(args.Contains("-tokyo-survey")) StartCoroutine(TokyoSurvey());
            else if(args.Contains("-tokyo-check")) StartCoroutine(TokyoChecks());
            else if(args.Contains("-kawasaki-survey")) StartCoroutine(KawasakiSurvey());
            else if(KawasakiActive && args.Contains("-kawasaki-stairs")) StartCoroutine(KawasakiStairs(args.Contains("-kawasaki-check")));
            else if(args.Contains("-kawasaki-check")) StartCoroutine(KawasakiChecks());
        }
        else if (args.Contains("-sapporo-infield")) { SwitchTo("10001",0); DetailView(11); }
        else if (args.Contains("-sapporo-landscape")) { SwitchTo("10001",0); DetailView(7); }
        else if (args.Contains("-sapporo-preview")) { SwitchTo("10001",0); DetailView(0); }
        else if (args.Contains("-sapporo")) Open();
    }

    void Select(string id)
    {
        if (course && selected == id) ExitCourse();
        else SwitchTo(id, weather);
    }

    public void ExitCourse()
    {
        if (!course) return;
        Close();
        panel.Refresh();
    }

    void SwitchTo(string id, int nextWeather)
    {
        if (!Courses.ContainsKey(id)) return;
        if (HanshinNativeWeather(id,nextWeather)) return;
        bool hanshinPrepared=HanshinNativePrepare(id,ref nextWeather,out int hanshinRequested) && !(id=="10007" && Environment.GetCommandLineArgs().Contains("-chukyo-survey")) && !(id=="10006" && Environment.GetCommandLineArgs().Contains("-tokyo-survey"));
        // The natural renderer owns precipitation, surface response and sky.
        // Keep the daylight geometry resident when changing only its weather.
        bool forecast=id=="10001" && natural && detailed && studyMode && summerRequested;
        if(forecast)
        {
            previewWeather=nextWeather;
            nextWeather=0;
        }
        if (course && selected == id && weather == nextWeather)
        {
            if(forecast)
            {
                Place();
                panel.Refresh();
                modeExpires=Time.unscaledTime+3;
            }
            return;
        }
        bool preserve = course && selected == id;
        var view = (focus, yaw, pitch, radius);
        Close();
        UmaViewerBuilder.Instance.UnloadProp();
        if (id != selected) { gateIndex = 0; routeIndex = -1; }
        if (id!=selected) walkSpot=0;
        selected = id;
        weather = nextWeather;
        Open();
        if (course && preserve)
        {
            (focus, yaw, pitch, radius) = view;
            Place();
        }
        HanshinNativeLoaded(hanshinPrepared,hanshinRequested);
        panel.Refresh();
    }

    AssetBundle Acquire(string path)
    {
        var entries = UmaViewerMain.Instance.AbList;
        if (!entries.TryGetValue(path, out var entry)) throw new FileNotFoundException(path);
        if (selected=="10006" && !File.Exists(entry.ReadPath)) entry=ResourceProfiles.TokyoGeometry(entry);
        foreach (var asset in UmaAssetManager.SearchAB(UmaViewerMain.Instance, entry))
            if (!File.Exists(asset.ReadPath)) throw new FileNotFoundException(asset.Name);
        var bundle = UmaAssetManager.LoadAssetBundle(entry);
        acquired.Add(entry);
        if (!bundle) throw new InvalidDataException(path);
        return bundle;
    }

    void Open()
    {
        if (course) return;
        try
        {
            string resource = selected=="10001" ? "SapporoDay" : "CourseDay/"+selected;
            if (weather != 0) resource = "CourseWeather/" + selected + "_" + WeatherCodes[weather];
            var recipe = JsonUtility.FromJson<Recipe>(Resources.Load<TextAsset>(resource).text);
            course = new GameObject(Courses[selected]+" "+selected+" "+WeatherNames[weather]);
            course.SetActive(false);
            foreach (var path in recipe.prefabs)
            {
                var prefab = Acquire(path).LoadAllAssets<GameObject>().Single(x =>
                    string.Equals(x.name,Path.GetFileName(path),StringComparison.OrdinalIgnoreCase));
                Instantiate(prefab,course.transform,false);
            }
            var textures = new Dictionary<string,Texture2D>();
            foreach (string path in recipe.bindings.Select(x=>x.texture).Distinct())
            {
                var tex = Acquire(path).LoadAllAssets<Texture2D>().Single(x =>
                    string.Equals(x.name,Path.GetFileName(path),StringComparison.OrdinalIgnoreCase));
                textures.Add(path,tex);
            }
            var matched = new HashSet<Binding>();
            var renderers = course.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var r in renderers)
            {
                var mats = r.sharedMaterials;
                for (int i=0;i<mats.Length;i++)
                {
                    var src = mats[i];
                    if (!src || !src.shader || !src.shader.isSupported)
                        throw new InvalidDataException("Missing material/shader: " + r.name);
                    if (!copies.TryGetValue(src,out var mat))
                    {
                        mat = new Material(src) {name = src.name};
                        copies.Add(src,mat);
                        foreach (var b in recipe.bindings)
                        {
                            if (!string.Equals(b.material,src.name,StringComparison.OrdinalIgnoreCase)) continue;
                            if (!mat.HasProperty(b.property)) throw new InvalidDataException(src.name + " " + b.property);
                            mat.SetTexture(b.property,textures[b.texture]);
                            matched.Add(b);
                        }
                        if (testing && weather == 0) Debug.Log($"[Course {selected}] {mat.name} {mat.shader.name} main={mat.mainTexture?.name}");
                    }
                    mats[i] = mat;
                }
                r.sharedMaterials = mats;
            }
            if (matched.Count != recipe.bindings.Length)
                throw new InvalidDataException("Missing material: " + recipe.bindings.First(b=>!matched.Contains(b)).material);
            // Distant flats are visible from the track but float beyond the terrain in aerial view.
            var flats = new HashSet<string>{"base01_far","base02_far","base03_far","base04_far",
                "base_01_far","base_02_far","base_03_far","base_04_far"};
            if (recipe.distantTrees != null) flats.UnionWith(recipe.distantTrees);
            // Oi's two extended canal panels belong to its remote waterfront backdrop.
            if (selected=="10101") flats.UnionWith(new[]{"pond_03","pond_04"});
            horizon = renderers.Where(r => flats.Contains(r.name) ||
                ((r.name == "alpha" || r.name == "tree_alpha") && r.sharedMaterial &&
                 r.sharedMaterial.name.StartsWith("mtl_env_race"+selected+"_6000_",StringComparison.Ordinal))).ToArray();
            var groups = course.GetComponentsInChildren<Gallop.CourseBillboardBounds>(true);
            if (testing) Debug.Log($"[Course {selected}] horizon={horizon.Length} vegetation groups={groups.Length}");
            course.SetActive(true);
            var surface = renderers.Any(r=>r.name=="turf_lm00") ? "turf" : "dirt";
            var track = renderers.Where(r=>r.name.StartsWith(surface+"_lm",StringComparison.Ordinal)).ToList();
            if (track.Count != 2) throw new InvalidDataException("Unexpected track count: " + track.Count);
            var bounds = track[0].bounds;
            bounds.Encapsulate(track[1].bounds);
            center = bounds.center;
            // Fit the actual venue, including stands and the infield, without distant scenery.
            var terrain = bounds;
            foreach (var r in renderers.Where(r=>r.name=="base_lm00" || r.name=="base_lm01"))
                terrain.Encapsulate(r.bounds);
            viewScale = Mathf.Max(bounds.extents.x/390f,bounds.extents.z/221f);
            if (selected=="10001") viewScale = 1;
            else
            {
                center = terrain.center;
                viewScale = Mathf.Max(viewScale,terrain.extents.x/505f,terrain.extents.z/315f);
            }
            goal = course.GetComponentsInChildren<Transform>(true).First(t=>t.name=="pos_goal_"+surface).position;
            Debug.Log($"[Course {selected}] parts={course.transform.childCount} renderers={renderers.Length} bindings={matched.Count}/{recipe.bindings.Length} {surface}={bounds} finish={goal}");
            var dome = Acquire(recipe.sky).LoadAllAssets<GameObject>().Single(x=>x.name==Path.GetFileName(recipe.sky));
            sky = Instantiate(dome,course.transform,false);
            if (weather >= 2)
            {
                var effect = weather == 2 ? "rain" : "snow";
                precipitation = Spawn("3d/effect/env/pfb_eff_env_"+effect+"_01_3d", course.transform);
                foreach (var ps in precipitation.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.loop = true;
                    main.simulationSpace = ParticleSystemSimulationSpace.Local;
                    ps.Simulate(3f, false, true);
                    ps.Play(false);
                }
            }
            ApplyGate();
            if (selected=="10001")
            {
                details = SapporoDetail.Create(course.transform,weather,recipe.haze);
                if (details && studyMode) details.SetStudy(true);
                if (details) details.HideAudience(emptyStands);
                if (details) details.gameObject.SetActive(detailed);
            }
            orbit = CameraOrbit.instance;
            cam = Camera.main;
            previousShadow = Shader.GetGlobalColor(ShadowId);
            oldFog = Shader.GetGlobalColor(FogId);
            oldHeight = Shader.GetGlobalFloat(HeightId);
            oldSun = Shader.GetGlobalColor(SunId);
            previousBackground = cam.backgroundColor;
            previousFlags = cam.clearFlags;
            Shader.SetGlobalColor(ShadowId,recipe.shadow);
            Shader.SetGlobalColor(FogId,recipe.haze);
            Shader.SetGlobalFloat(HeightId,recipe.fogHeight);
            Shader.SetGlobalColor(SunId,recipe.sunlight);
            cam.backgroundColor = recipe.haze;
            cam.clearFlags = CameraClearFlags.SolidColor;
            savedPos = cam.transform.position;
            savedRot = cam.transform.rotation;
            savedFar = cam.farClipPlane;
            savedNear = cam.nearClipPlane;
            savedFov = cam.fieldOfView;
            orbitEnabled = orbit && orbit.enabled;
            if (orbit) orbit.enabled = false;
            cam.farClipPlane = 5000;
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 50;
            Overview();
            Place();
        }
        catch (Exception ex)
        {
            Debug.LogError("[Course "+selected+"] " + ex);
            Close();
            UmaViewerUI.Instance.ShowMessage(Courses[selected]+": "+ex.Message,UIMessageType.Error);
        }
    }

    void Overview()
    {
        StopWalk();
        focus = center;
        yaw = 180; pitch = 59;
        radius = Mathf.Max(850,1300 / cam.aspect)*viewScale;
    }

    void Finish()
    {
        StopWalk();
        focus = goal;
        yaw = 110; pitch = 14; radius = 78;
    }

    void Place()
    {
        if(walking && !ExplorationPreview) StopWalk();
        if (NaturalPreview && weather!=0)
        {
            // Entering from a stock rain/snow scene requires removing its
            // baked seasonal textures and particle prefabs exactly once.
            SwitchTo(selected,weather);
            return;
        }
        var rot = walking ? WalkRotation : Quaternion.Euler(pitch,yaw,0);
        cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * radius,rot);
        if (precipitation) precipitation.transform.position = cam.transform.position;
        bool trackside = cam.transform.position.y < 230 && cam.transform.position.magnitude < 700;
        if(details)
        {
            details.SetSummer(summerRequested && weather==0,cam,sky,!natural?0:trace?2:1,previewWeather,CurrentLight());
            details.ApplyQuality(cam.transform.position,EffectiveQuality,ReflectionSteps);
            details.SetAerial(!trackside && !details.ClimateActive);
            float clip=details.ClimateActive?9200:5000;
            if(cam.farClipPlane!=clip) cam.farClipPlane=clip;
        }
        if (sky.activeSelf != trackside) sky.SetActive(trackside);
        // Tokyo's JR access path crosses the old tree and skyline cards.
        // Keep those in the native F8 view only, as for Nigawa.
        bool surveyed=HanshinNativeActive&&hanshin.Architecture&&
            (hanshin.Architecture.Yodo||hanshin.Architecture.Nigawa||hanshin.Architecture.Fuchu||hanshin.Architecture.ChukyoField||hanshin.Kawasaki);
        if(DetailedVenue(selected) && !details)cam.farClipPlane=surveyed?12500:5000;
        bool flatsVisible=trackside && !surveyed && !(details && details.ClimateActive);
        if (flatsShown!=flatsVisible)
        {
            foreach (var flat in horizon) flat.forceRenderingOff = !flatsVisible;
            flatsShown=flatsVisible;
        }
        UpdatePhotography();
        UpdateEnvironment();
    }

    void DetailView(int i)
    {
        if (!details) return;
        StopWalk();
        var view = DetailViews[i];
        (focus,yaw,pitch,radius) = (view.point,view.heading,view.angle,view.distance);
        Place();
    }

    void ToggleDetails()
    {
        detailed = !detailed;
        details.gameObject.SetActive(detailed);
        Place();
        panel.Refresh();
    }

    void LateUpdate()
    {
        panel?.UpdateSelectionContext();
        if(details && statsVisible) meter.Tick();
        if (testing) { runLiveStep?.Invoke(); return; }
        if (Gallop.Live.Director.instance || !Application.isFocused || EditingText())
        {
            SuspendNavigation();
            return;
        }
        if (UmaViewerUI.Instance && UmaViewerUI.Instance.LiveTime)
        {
            ExitCourse();
            return;
        }
        if (Input.GetKeyDown(KeyCode.F6)) Select(selected);
        if (!course || !cam) return;
        if (Input.GetKeyDown(KeyCode.F7))
        {
            int direction = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -1 : 1;
            Select(ids[(Array.IndexOf(ids,selected)+direction+ids.Length)%ids.Length]);
            return;
        }
        if (Input.GetKeyDown(KeyCode.Alpha1)) Overview();
        if (Input.GetKeyDown(KeyCode.Alpha2)) Finish();
        if (Input.GetKeyDown(KeyCode.Alpha3)) { Overview(); pitch = 89; }
        if (details)
        {
            if (Input.GetKeyDown(KeyCode.F8)) ToggleDetails();
            if (NaturalPreview && Input.GetKeyDown(KeyCode.F1)) panel.ToggleQuality();
            if (Input.GetKeyDown(KeyCode.F2)) ToggleStats();
            SetLightingMode();
            ClockInput();
            if(NaturalPreview)
            {
                if(Input.GetKeyDown(KeyCode.V)) ToggleWalk();
                if(walking && Input.GetKeyDown(KeyCode.R)) ToggleRace();
                if(walking && Input.GetKeyDown(KeyCode.K)) CycleSpeedometer(false);
                if(walking && Input.GetKeyDown(KeyCode.L)) CycleSpeedometer(true);
                if(walking && Input.GetKeyDown(KeyCode.B)) Travel((walkSpot+1)%WalkSpots.Length);
                if(Input.GetKeyDown(KeyCode.G)) SetWind((windMode+1)%3);
                if(Input.GetKeyDown(KeyCode.P)) TogglePhoto();
                if(Input.GetKeyDown(KeyCode.J)) SelectReconstruction((reconstructionMode+1)%4);
                if(Input.GetKeyDown(KeyCode.F11)) RequestStill();
                if(exportPending && Input.GetKeyDown(KeyCode.Escape)) CancelStill();
            }
            if(NaturalPreview && Input.GetKeyDown(KeyCode.M))
            {
                bool back=Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                int next=back ? Mathf.Max(0,materialView)-1 : materialView+1;
                MaterialView((next+MaterialViews.Length)%MaterialViews.Length);
            }
            if(NaturalPreview && (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0)))
            {
                bool backwards=Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                SwitchTo(selected,(previewWeather+(backwards?3:1))%4);
            }
            if(Input.GetKeyDown(KeyCode.F5))
            {
                bool enable=!details.SummerActive;
                if(enable)
                {
                    if(!detailed) ToggleDetails();
                    if(!details.StudyActive) details.SetStudy(true);
                    studyMode=details.StudyActive;
                    if(!summerTour)
                    {
                        summerTour=true;
                        emptyStands=true;
                        details.HideAudience(true);
                    }
                }
                summerRequested=enable;
                Place();
                panel.Refresh();
            }
            if(Input.GetKeyDown(KeyCode.F10))
            {
                if(!detailed) ToggleDetails();
                emptyStands=!emptyStands;
                details.HideAudience(emptyStands);
            }
            if(Input.GetKeyDown(KeyCode.F9))
            {
                if(!detailed) ToggleDetails();
                details.SetStudy(!details.StudyActive);
                studyMode=details.StudyActive;
                panel.Refresh();
            }
            if(Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt))
            {
                int page=Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)?9:0;
                bool scenery=NaturalPreview && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl));
                for(int i=0;i<9;i++)
                {
                    if(!Input.GetKeyDown(KeyCode.Alpha1+i)) continue;
                    if(scenery) WeatherView(i);
                    else if(page+i<StudyViews.Length) StudyView(page+i);
                }
            }
            else
            {
                int start=Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 6 : 0;
                if(Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) start=12;
                for(int i=0;i<6 && start+i<DetailViews.Length;i++)
                {
                    if(!Input.GetKeyDown(KeyCode.Alpha4+i)) continue;
                    if(start==0 && summerTour) SummerView(i);
                    else DetailView(start+i);
                }
            }
        }
        if(HanshinNativeKeys()) return;
        if(walking) NavigateWalk();
        else NavigateCourse();
        Place();
    }

    void OnDestroy()
    {
        UmaAssetManager.OnLoadedBundleClear -= ExitCourse;
        Close();
        speedometer?.Dispose();
        panel?.Dispose();
    }
    void Close()
    {
        HanshinNativeClose();
        StopWalk();
        ResetEnvironment();
        EndPhotography();
        materialView=-1;
        meter.Reset();
        StopNavigation();
        ReleasePicker();
        if (cam)
        {
            Shader.SetGlobalColor(ShadowId,previousShadow);
            Shader.SetGlobalColor(FogId,oldFog);
            Shader.SetGlobalFloat(HeightId,oldHeight);
            Shader.SetGlobalColor(SunId,oldSun);
            cam.backgroundColor = previousBackground;
            cam.clearFlags = previousFlags;
            cam.transform.SetPositionAndRotation(savedPos,savedRot);
            cam.fieldOfView = savedFov;
            cam.farClipPlane = savedFar;
            cam.nearClipPlane = savedNear;
            if (orbit) orbit.enabled = orbitEnabled;
            cam = null;
        }
        if (course) {course.SetActive(false); Destroy(course);}
        course = null;
        details = null;
        startObject = gateObject = precipitation = null;
        startEntry = null;
        gateEntry = null;
        horizon = null;
        flatsShown=true;
        sky = null;
        foreach (var mat in copies.Values) Destroy(mat);
        copies.Clear();
        foreach (var entry in acquired) UmaAssetManager.UnloadAssetBundle(entry,true);
        acquired.Clear();
    }

    IEnumerator CheckSapporo()
    {
        panel.Show();
        SwitchTo("10001",0);
        if (!details) {Application.Quit(2); yield break;}
        yield return new WaitForSecondsRealtime(.6f);
        panel.Click("Grandstand");
        yield return CapturePanel("sapporo-detail");
        int failed = 0;
        var position=cam.transform.position;
        panel.Click("DetailToggle");
        if(details.gameObject.activeSelf || cam.transform.position!=position) failed++;
        yield return null;
        panel.Click("DetailToggle");
        if(!details.gameObject.activeSelf || cam.transform.position!=position) failed++;
        yield return null;
        panel.Click("Screen");
        if(cam.transform.position==position) failed++;
        failed+=panel.Misses;
        foreach (var canvas in FindObjectsOfType<Canvas>()) canvas.enabled = false;
        var dir = Path.GetFullPath(Path.Combine(Application.dataPath,"../Views/Sapporo"));
        Directory.CreateDirectory(dir);
        for(int i=0;i<DetailViews.Length;i++)
        foreach(bool enhanced in new[]{false,true})
        {
            DetailView(i);
            if (detailed != enhanced) ToggleDetails();
            string label=DetailViews[i].name+(enhanced?"-new":"-old");
            for (int frameIndex=0;frameIndex<5;frameIndex++) yield return null;
            yield return new WaitForEndOfFrame();
            if(enhanced && (!details.ScreenReady || !details.LandscapeReady || !details.InfieldReady)) failed++;
            if(!details.TreesMatchMode(enhanced)) failed++;
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir,label+".png"),frame.EncodeToPNG());
            Destroy(frame);
        }
        for(int w=1;w<=3;w++)
        {
            SwitchTo("10001",w);
            yield return null;
            if (!details || !details.gameObject.activeInHierarchy || !details.LandscapeReady || !details.InfieldReady) failed++;
        }
        SwitchTo("10009",0);
        yield return null;
        if (!course || details || FindObjectsOfType<SapporoDetail>(true).Length!=0) failed++;
        SwitchTo("10001",0);
        yield return null;
        if (!details || FindObjectsOfType<SapporoDetail>(true).Length!=1) failed++;
        Close();
        Debug.Log("[SapporoCheck] failed="+failed);
        Application.Quit(failed==0?0:3);
    }

    IEnumerator CheckViews()
    {
        foreach (var canvas in FindObjectsOfType<Canvas>()) canvas.enabled = false;
        int failed = 0;
        foreach (var id in ids.Concat(new[]{"10001"}))
        {
            Select(id);
            if (!course) { failed++; continue; }
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath,"../Views",id));
            Directory.CreateDirectory(dir);
            foreach (var view in new[]{"overview","finish","top"})
            {
                if (view=="finish") Finish();
                if (view=="top") {Overview();pitch=89;}
                Place();
                for(int i=0;i<5;i++) yield return null;
                yield return new WaitForEndOfFrame();
                var frame = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir,view+".png"),frame.EncodeToPNG());
                Destroy(frame);
            }
            yield return null;
        }
        Close();
        Debug.Log("[Course] failed=" + failed);
        Application.Quit(failed==0?0:3);
    }
}

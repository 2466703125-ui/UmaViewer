using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public sealed partial class CourseScene
{
    // A child of Scenes inherits the existing CanvasScaler, tab and HideUI behaviour.
    sealed partial class CoursePanel
    {
        const int Width = 332;
        readonly CourseScene scene;
        readonly Dictionary<string,string> trackDirections;
        readonly Transform tab;
        readonly Sprite round;
        internal Sprite RoundedPanel => round;
        readonly Texture2D mask;
        readonly RectTransform root;
        RectTransform characterBar;
        readonly Color ink = new Color32(44,58,87,255);
        readonly Color muted = new Color32(82,99,131,255);
        readonly Color green = new Color32(99,184,8,255);
        readonly Color chosen = new Color32(215,246,170,255);
        readonly Color pale = new Color32(225,232,245,255);
        bool folded;
        enum Page { Main, Tracks, Gates, Routes, Quality, Photo, Explore }
        Page page;
        int start;
        public int Misses { get; private set; }
        const int PerPage = 8;

        public CoursePanel(CourseScene scene)
        {
            this.scene = scene;
            trackDirections = scene.gates.GroupBy(g=>g.track).ToDictionary(
                group=>group.Key, group=>Route.CommonDirection(group.SelectMany(g=>g.routes)));
            var list = UmaViewerUI.Instance.SceneList;
            tab = list.transform.parent;
            foreach (var button in tab.GetComponentsInChildren<Button>(true))
                for (int i=0;i<button.onClick.GetPersistentEventCount();i++)
                    if (button.onClick.GetPersistentMethodName(i) == "UnloadProp")
                        button.onClick.AddListener(scene.ExitCourse);
            UiLocale.Changed += Refresh;
            mask = new Texture2D(24,24,TextureFormat.RGBA32,false);
            for (int y=0;y<24;y++)
                for (int x=0;x<24;x++)
                {
                    float dx = Mathf.Max(0,Mathf.Abs(x-11.5f)-2);
                    float dy = Mathf.Max(0,Mathf.Abs(y-11.5f)-2);
                    mask.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(10-Mathf.Sqrt(dx*dx+dy*dy))));
                }
            mask.Apply();
            round = Sprite.Create(mask,new Rect(0,0,24,24),Vector2.one*0.5f,100,0,SpriteMeshType.FullRect,Vector4.one*11);
            root = Rect(tab,"CoursePanel",((RectTransform)list.transform).sizeDelta.x+12,67,Width,420);
            Refresh();
        }

        public void Show()
        {
            if (!tab.gameObject.activeSelf) UmaViewerUI.Instance.ToggleUIPanel(tab.gameObject);
        }

        public void Dispose()
        {
            if (root) Destroy(root.gameObject);
            if (characterBar) Destroy(characterBar.gameObject);
            UiLocale.Changed -= Refresh;
            Destroy(round);
            Destroy(mask);
        }

        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var rt = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rt.gameObject.layer = parent.gameObject.layer;
            rt.SetParent(parent,false);
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.up;
            rt.anchoredPosition = new Vector2(x,-y);
            rt.sizeDelta = new Vector2(w,h);
            return rt;
        }

        Image Box(string key,int x,int y,int w,int h,Color color,Transform parent=null)
        {
            var image = Rect(parent??root,key,x,y,w,h).gameObject.AddComponent<Image>();
            image.sprite = round;
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        void Label(string value,int x,int y,int w,int h,int size,Color color,bool left=false,bool bold=false,Transform parent=null)
        {
            var text = Rect(parent??root,"Label",x,y,w,h).gameObject.AddComponent<Text>();
            text.font = UiLocale.FontFor(bold ? LabelWeight.Bold : LabelWeight.Medium);
            text.fontSize = size;
            text.fontStyle = FontStyle.Normal;
            text.color = color;
            text.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = Mathf.Min(12,size);
            text.resizeTextMaxSize = size;
            text.text = UiLocale.TextFor(value);
        }

        void Button(string key,string title,int x,int y,int w,int h,Action click,
                    Color fill,int size=21,bool bright=false,bool left=false,string direction="",Transform parent=null)
        {
            var image = Box(key,x,y,w,h,fill,parent);
            var button = image.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color32(233,246,255,255);
            colors.pressedColor = new Color32(192,215,240,255);
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(()=>click());
            int margin = left && h<=46 ? (h-30)/2 : 0;
            int right = key=="Gates" || key=="Tracks" ? 32 : 6;
            if (direction!="")
            {
                int bx = x+w-right-30, by = y+(h-30)/2;
                bool clockwise = direction=="顺";
                Box("Direction",bx,by,30,30,clockwise ? new Color32(215,242,232,255) :
                    new Color32(220,234,255,255),parent).raycastTarget = false;
                Label(direction,bx,by,30,30,UiLocale.Chinese?19:12,clockwise ? new Color32(19,107,78,255) :
                    new Color32(43,81,157,255),false,true,parent);
                right += 34;
            }
            Label(title,x+(left?12:3),y+margin,w-(left?12+right:6),h-2*margin,size,
                bright?Color.white:ink,left,bright || fill==chosen,parent);
        }

        // The character tab stays open across the change back to the studio.
        void RefreshCharacterBar()
        {
            if(characterBar)
            {
                characterBar.gameObject.SetActive(false);
                Destroy(characterBar.gameObject);
                characterBar=null;
            }
            if(!scene.SelectingRunner) return;
            var ui=UmaViewerUI.Instance;
            var types=ui.SelectCharacterPannel.transform.Find("Type") as RectTransform;
            if(!types) return;
            characterBar=Rect(types,"CourseCharacterBar",525,0,270,30);
            Box("TrackMode",0,0,144,30,chosen,characterBar);
            Label(scene.selected=="10008"?(UiLocale.Chinese?"京都 · 赛道选角":"Kyoto · Track"):scene.selected=="10007"?(UiLocale.Chinese?"中京 · 赛道选角":"Chukyo · Track"):scene.selected=="10006"?(UiLocale.Chinese?"东京 · 赛道选角":"Tokyo · Track"):scene.selected=="10009"?(UiLocale.Chinese?"阪神 · 赛道选角":"Hanshin · Track"):(UiLocale.Chinese?"札幌 · 赛道选角":"Sapporo · Track"),0,0,144,30,17,ink,false,true,characterBar);
            Button("Gallery",UiLocale.Chinese?"单独观赏  ›":"Solo view  ›",148,0,122,30,
                scene.ExitCourse,Color.white,17,parent:characterBar);
            UpdateSelectionContext();
        }

        public void UpdateSelectionContext()
        {
            // The Live slot picker reuses this tab and the space next to Unload.
            if(!characterBar) return;
            bool visible=!UmaViewerUI.Instance.CurrentSeletChara;
            if(characterBar.gameObject.activeSelf!=visible) characterBar.gameObject.SetActive(visible);
        }

        public void Refresh()
        {
            if (!root) return;
            RefreshCharacterBar();
            foreach (Transform child in root)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            if (((page==Page.Quality || page==Page.Photo) && !scene.NaturalPreview) || (page==Page.Explore && !scene.ExplorationPreview)) page=Page.Main;
            int height = folded ? 50 : page == Page.Main ? 505 : 532;
            if (!folded && page==Page.Main && scene.details) height+=49;
            if (!folded && page==Page.Main && scene.NaturalPreview) height+=86;
            if (!folded && page==Page.Gates && scene.Choices.Length<=PerPage)
                height = 121 + 45*scene.Choices.Length;
            if (!folded && page==Page.Routes)
                height = scene.CurrentGate.routes.Length<=PerPage ? 156+45*scene.CurrentGate.routes.Length : 567;
            root.sizeDelta = new Vector2(Width,height);
            Box("Shadow",1,4,Width,height,new Color32(25,42,79,85)).raycastTarget = false;
            if (!folded) Box("Body",0,6,Width,height-6,new Color32(242,246,253,250));
            Button("Fold","赛场选择",0,0,Width,50,()=>{
                folded = !folded;
                page = Page.Main;
                Refresh();
            },green,25,true,true);
            Label(folded?"+":"−",277,0,50,48,32,Color.white);
            if (folded) return;
            if (page == Page.Quality) { QualityPage(); return; }
            if (page == Page.Photo) { PhotoPage(); return; }
            if (page == Page.Explore) { ExplorePage(); return; }
            if (page != Page.Main) { Options(); return; }

            var tracks = Courses.Keys.OrderBy(x=>x).ToArray();
            Label("赛道",16,56,100,36,19,muted,true,true);
            if (scene.NaturalPreview)
                Button("Quality",UiLocale.Chinese?"画质   F1  ›":"Quality   F1  ›",166,55,152,35,ToggleQuality,pale,18);
            else Label(scene.course ? "已加载" : "未加载",228,56,90,36,18,scene.course?new Color32(54,128,12,255):muted);
            Button("Tracks",UiLocale.TextFor(Courses[scene.selected])+"   "+scene.selected,14,94,304,48,()=>{
                page = Page.Tracks;
                start = Array.IndexOf(tracks,scene.selected)/PerPage*PerPage;
                Refresh();
            },Color.white,23,false,true,trackDirections[scene.selected]);
            Label("›",272,92,44,48,32,muted);
            Label("天气",16,150,100,32,19,muted,true,true);
            if (scene.ExplorationPreview)
                Button("Explore",UiLocale.Chinese?"自由探索   V  ›":"Explore   V  ›",166,148,152,35,
                    ()=>{page=Page.Explore;Refresh();},scene.walking?chosen:pale,18);
            for (int i=0;i<4;i++)
            {
                int n=i;
                Button("Weather"+n,WeatherNames[n],14+78*n,187,70,43,()=>scene.SwitchTo(scene.selected,n),
                    scene.DisplayWeather==n ? chosen : pale);
            }
            Label("终点门",16,242,120,40,19,muted,true,true);
            bool on = scene.gateVisible;
            Button("Toggle",on?"已显示":"已隐藏",208,241,110,40,()=>scene.SetGate(scene.gateIndex,!on),
                on?green:pale,19,on);
            Button("Gates",scene.Choices[scene.gateIndex].Name,14,290,304,46,()=>{
                page = Page.Gates;
                start = scene.gateIndex/PerPage*PerPage;
                Refresh();
            },Color.white,21,false,true,scene.CurrentGate.Direction);
            Label("›",272,288,44,46,32,muted);
            var gate = scene.Choices[scene.gateIndex];
            Label("起跑闸",16,347,120,40,19,muted,true,true);
            var route = scene.CurrentRoute;
            if (route!=null)
            {
                bool visible = scene.startVisible;
                Button("StartToggle",visible?"已显示":"已隐藏",208,347,110,40,
                    ()=>scene.SetStart(!visible),visible?green:pale,19,visible);
            }
            else Label("待选择距离",143,347,173,40,18,muted);
            if (gate.Multiple)
                Button("Distances",route==null?"选择比赛距离  ›":route.Label+"  ›",14,396,
                    scene.startObject?169:304,40,ShowRoutes,Color.white,19);
            if (scene.startObject)
                Button("StartView","定位到起点",gate.Multiple?190:14,396,gate.Multiple?128:304,40,
                    scene.StartView,Color.white,19);
            else if (!gate.Multiple) Label("显示起跑闸后可定位",14,396,304,40,18,muted);
            Button("Wide",scene.course?"全景":"加载赛道",14,447,98,44,()=>scene.View(0),pale,20);
            Button("Goal","终点",118,447,96,44,()=>scene.View(1),pale,20);
            Button("Top","俯视",220,447,98,44,()=>scene.View(2),pale,20);
            if (scene.details)
            {
                string mode=UiLocale.Chinese ? (scene.detailed?"精细":"原版") : (scene.detailed?"Detail":"Stock");
                Button("DetailToggle",mode+" F8",14,499,104,40,scene.ToggleDetails,scene.detailed?chosen:pale,18);
                Button("Grandstand",UiLocale.Chinese?"看台":"Stand",124,499,92,40,()=>scene.DetailView(0),pale,19);
                Button("Screen",UiLocale.Chinese?"内场":"Infield",222,499,96,40,()=>scene.DetailView(1),pale,19);
            }
            if (scene.NaturalPreview)
            {
                Label(UiLocale.Chinese?"时段   T":"Time   T",16,546,120,34,19,muted,true,true);
                Button("CycleTime",UiLocale.Chinese?"自动循环":"Time lapse",171,546,147,34,
                    ()=>scene.ChangeTime(scene.NearestPeriod,!scene.timeLapse),scene.timeLapse?green:pale,17,scene.timeLapse);
                for(int i=0;i<4;i++)
                {
                    int slot=i;
                    Button("Time"+slot,DayLabel(slot),14+78*i,586,70,40,()=>scene.ChangeTime(slot),
                        !scene.timeLapse && scene.period==slot?chosen:pale,19);
                }
            }
        }

        void ShowRoutes()
        {
            page = Page.Routes;
            start = Math.Max(0,scene.routeIndex)/PerPage*PerPage;
            Refresh();
        }

        void Options()
        {
            bool track = page == Page.Tracks;
            var ids = Courses.Keys.OrderBy(x=>x).ToArray();
            var gates = scene.Choices;
            bool distances = page==Page.Routes;
            var gate = gates[scene.gateIndex];
            int total = distances ? gate.routes.Length : track ? ids.Length : gates.Length;
            int extra = distances ? 35 : 0;
            if (distances) Label(gate.Surface+" · "+UiLocale.TextFor(gate.title),14,104,304,34,19,muted);
            start = Mathf.Clamp(start,0,((total-1)/PerPage)*PerPage);
            Button("Back","‹  返回",14,60,100,42,()=>{page=Page.Main;Refresh();},pale,20);
            Label(distances?"选择比赛距离":track?"选择赛道":"选择终点门",118,60,196,42,22,ink,false,true);
            for (int i=0;i<PerPage && start+i<total;i++)
            {
                int n = start+i;
                string title = distances ? gate.routes[n].Label : track ? ids[n]+"    "+UiLocale.TextFor(Courses[ids[n]]) : gates[n].Name;
                string direction = distances ? gate.routes[n].Direction : track ? trackDirections[ids[n]] : gates[n].Direction;
                bool active = distances ? n==scene.routeIndex : track ? ids[n]==scene.selected : n==scene.gateIndex;
                Button("Option"+n,title,14,111+extra+45*i,304,41,()=>{
                    page = Page.Main;
                    if (distances) scene.SelectRoute(n);
                    else if (!track)
                    {
                        scene.SetGate(n,true);
                        if (gates[n].Multiple) ShowRoutes();
                    }
                    else if (scene.course && scene.selected==ids[n]) Refresh();
                    else scene.SwitchTo(ids[n],scene.weather);
                },active?chosen:Color.white,21,false,true,direction);
            }
            int last = (total-1)/PerPage*PerPage;
            if (last>0)
            {
                Button("Prev","上一页",14,477+extra,100,42,()=>{start=start==0?last:start-PerPage;Refresh();},pale,19);
                Button("Next","下一页",218,477+extra,100,42,()=>{start=start==last?0:start+PerPage;Refresh();},pale,19);
                Label((start/PerPage+1)+" / "+(last/PerPage+1),114,477+extra,104,42,19,muted);
            }
        }

        public void Click(string key)
        {
            var area=key=="Gallery"?characterBar:root;
            var button = area.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b=>b.name==key);
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var canvas = area.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var pointer = new PointerEventData(EventSystem.current) {
                position = RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer,hits);
            if (hits.Count==0 || hits[0].gameObject != button.gameObject)
            {
                Debug.LogError("[Courses] missed " + key + " hit=" + hits.FirstOrDefault().gameObject);
                Misses++;
            }
            ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);
        }
    }
}

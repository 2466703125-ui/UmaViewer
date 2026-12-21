using System;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// This canvas has no input module or raycaster. Keep updates to the speed
// readout independent of the viewer's character list and settings layout.
internal sealed class SapporoSpeedometer : IDisposable
{
    internal enum Face { Dial, Bar, Number, Off }
    internal enum Corner { Right, Centre, Left }
    const float Range=80, Sweep=260;
    const string Key="Sapporo.Speedometer.v1";
    static readonly string[] Shapes={"Dial","Bar","Digits","Off"}, ShapesZh={"圆弧表","横条表","数字表","关闭"};
    static readonly string[] Sides={"Right","Centre","Left"}, SidesZh={"右下","底部居中","左下"};
    static readonly string[] Gaits={"IDLE","WALK","JOG","RUN","SPRINT"}, GaitsZh={"静止","步行","慢跑","赛跑","冲刺"};
    static readonly string[] Gears={"GEAR 1","GEAR 2","GEAR 3","GEAR 4"}, GearsZh={"1 挡","2 挡","3 挡","4 挡"};
    static readonly Color32 Ink=new Color32(76,50,77,255), Plum=new Color32(109,83,126,255);
    static readonly Color32[] Ribbons={
        new Color32(145,126,177,255),new Color32(49,170,223,255),new Color32(20,189,136,255),
        new Color32(116,195,0,255),new Color32(255,129,19,255)
    };
    static readonly Color32[] GearColors={Ribbons[3],new Color32(186,190,0,255),new Color32(255,171,12,255),Ribbons[4]};
    internal Face Style {get;private set;}
    internal Corner Position {get;private set;}
    internal string StyleName=>(UiLocale.Chinese?ShapesZh:Shapes)[(int)Style];
    internal string SideName=>(UiLocale.Chinese?SidesZh:Sides)[(int)Position];
    internal bool Visible=>canvas && canvas.isActiveAndEnabled;
    internal int Tenths {get;private set;}=-1;
    internal int Gear {get;private set;}
    readonly bool testing;
    readonly Sprite panel;
    Canvas canvas;
    RectTransform panels,settings,body,pointer;
    readonly Vector3[] corners=new Vector3[4];
    Sprite plate,arc,barTrack,barFill,shoe,marker,rim,tint,shine,card;
    Image fill,ribbon;
    Text speed,state;
    Outline lettering;
    int lastGait=-1;
    Face built=Face.Off;
    bool chinese;

    internal SapporoSpeedometer(bool check,Sprite roundedPanel)
    {
        testing=check;
        panel=roundedPanel;
        if(check) return;
        int value=PlayerPrefs.GetInt(Key,0);
        Style=(Face)(value&3);
        Position=(Corner)Mathf.Clamp(value>>2,0,2);
    }

    internal void Cycle(bool changePosition)
    {
        if(changePosition) Position=(Corner)(((int)Position+1)%Sides.Length);
        else Style=(Face)(((int)Style+1)%Shapes.Length);
        if(!testing)
        {
            PlayerPrefs.SetInt(Key,(int)Style|((int)Position<<2));
            PlayerPrefs.Save();
        }
    }

    static RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
    {
        var rt=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer=parent.gameObject.layer;
        rt.SetParent(parent,false);
        rt.sizeDelta=new Vector2(w,h);
        rt.anchoredPosition=new Vector2(x,y);
        return rt;
    }

    Text Label(float x,float y,float w,float h,int size,Color color,bool bold=true)
    {
        var t=Box(body,"Readout",x,y,w,h).gameObject.AddComponent<Text>();
        t.raycastTarget=false;
        t.font=UiLocale.FontFor(bold?LabelWeight.Bold:LabelWeight.Medium);
        t.fontSize=size;
        t.alignment=TextAnchor.MiddleCenter;
        t.horizontalOverflow=HorizontalWrapMode.Overflow;
        t.verticalOverflow=VerticalWrapMode.Overflow;
        t.color=color;
        return t;
    }

    static Image Layer(RectTransform rt,Sprite sprite,Color color)
    {
        var image=rt.gameObject.AddComponent<Image>();
        image.raycastTarget=false;
        image.sprite=sprite;
        image.color=color;
        return image;
    }

    // The source SVG uses a 512-unit grid, with (0,0) at the top left.
    // All custom layers share one texture. Only the fill and pin move.
    void LoadArt()
    {
        Texture2D atlas=Resources.Load<Texture2D>("UI/SapporoSpeedometer");
        Sprite Cut(int x,int y,int w,int h)
        {
            float k=atlas.width/512f;
            return Sprite.Create(atlas,new Rect(x*k,(512-y-h)*k,w*k,h*k),
                Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }
        plate=Cut(4,4,232,232);
        arc=Cut(260,4,232,232);
        barTrack=Cut(8,252,280,20);
        barFill=Cut(8,280,280,20);
        shoe=Cut(8,312,56,56);
        marker=Cut(81,313,28,38);
        rim=Cut(8,382,120,40);
        tint=Cut(8,430,120,40);
        shine=Cut(144,430,120,40);
        card=Resources.Load<Sprite>("UI/Common/utx_btn_square_00_sl");
    }

    void Badge(float x,float y,int w,int h,int size)
    {
        var tag=Box(body,"Pace",x,y,w,h);
        Layer(tag,rim,Color.white);
        ribbon=Layer(Box(tag,"Ribbon",0,0,w,h),tint,Color.white);
        Layer(Box(tag,"Gloss",0,0,w,h),shine,Color.white);
        state=Label(x,y+2,w,h,size,Color.white);
        lettering=state.gameObject.AddComponent<Outline>();
        lettering.effectDistance=new Vector2(1,-1);
        lastGait=-1;
    }

    void Layout()
    {
        if(body) { body.gameObject.SetActive(false); Object.Destroy(body.gameObject); }
        built=Style;
        Tenths=-1;
        bool dial=Style==Face.Dial,wide=Style==Face.Bar;
        if(!plate) LoadArt();
        int width=dial?232:wide?324:178, height=dial?232:wide?100:76;
        body=Box(canvas.transform,"Speed",0,0,width,height);
        body.anchorMin=body.anchorMax=Vector2.zero;
        if(dial)
        {
            Layer(body,plate,Color.white);
            fill=Layer(Box(body,"Arc",0,0,232,232),arc,Color.white);
            fill.fillMethod=Image.FillMethod.Radial360;
            fill.fillOrigin=(int)Image.Origin360.Bottom;
            fill.fillClockwise=true;
            for(int i=0;i<=4;i++)
            {
                float angle=(i*.25f-.5f)*Sweep*Mathf.Deg2Rad;
                Label(66*Mathf.Sin(angle),66*Mathf.Cos(angle),36,24,16,Plum).text=(i*20).ToString();
            }
            pointer=Box(body,"Marker",0,0,1,1);
            Layer(Box(pointer,"Pin",0,96,28,38),marker,Color.white);
            Layer(Box(body,"Horseshoe",0,40,31,31),shoe,Color.white);
            Badge(0,-76,120,40,21);
        }
        else
        {
            var frame=Layer(body,card?card:panel,Color.white);
            frame.type=Image.Type.Sliced;
            frame.pixelsPerUnitMultiplier=1.8f;
            if(wide)
            {
                Layer(Box(body,"Horseshoe",-127,12,48,48),shoe,Color.white);
                Layer(Box(body,"Scale",0,-25,280,20),barTrack,Color.white);
                fill=Layer(Box(body,"Fill",0,-25,280,20),barFill,Color.white);
                fill.fillMethod=Image.FillMethod.Horizontal;
                fill.fillOrigin=(int)Image.OriginHorizontal.Left;
                Badge(98,12,102,36,18);
            }
            else Badge(47,15,72,26,13);
        }
        speed=Label(dial?-2:wide?-58:-36,dial?2:wide?12:3,122,72,dial?54:wide?49:43,Ink);
        speed.fontStyle=FontStyle.Italic;
        var depth=speed.gameObject.AddComponent<Shadow>();
        depth.effectColor=new Color32(200,188,221,210);
        depth.effectDistance=new Vector2(0,-2);
        Label(dial?0:wide?16:47,dial?-35:wide?1:-12,60,26,dial?19:17,Plum).text="km/h";
        if(Style!=Face.Number) fill.type=Image.Type.Filled;
    }

    void Create(UmaViewerUI ui,Camera capture)
    {
        panels=(RectTransform)ui.SceneList.transform.parent.parent;
        settings=panels.Find("Settings") as RectTransform;
        canvas=new GameObject("Sapporo speed",typeof(Canvas)).GetComponent<Canvas>();
        canvas.gameObject.layer=ui.canvasScaler.gameObject.layer;
        canvas.renderMode=capture?RenderMode.ScreenSpaceCamera:RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=2;
        if(capture) { canvas.worldCamera=capture; canvas.planeDistance=capture.nearClipPlane+.05f; }
    }

    void Arrange(UmaViewerUI ui)
    {
        float w=Screen.width,h=Screen.height;
        float scale=Mathf.Max(.6f,Mathf.Min(w/1920,h/1080));
        float left=0,right=w;
        if(settings && settings.gameObject.activeInHierarchy)
        {
            settings.GetWorldCorners(corners);
            right=corners[0].x;
        }
        if(Position!=Corner.Right)
        {
            // Reserve only the active list columns, including outfit and head selection.
            void Reserve(ScrollRect list)
            {
                if(!list || !list.isActiveAndEnabled) return;
                ((RectTransform)list.transform).GetWorldCorners(corners);
                left=Mathf.Max(left,corners[2].x);
            }
            Reserve(ui.SceneList);
            Reserve(ui.CharactersList);
            Reserve(ui.MobCharactersList);
            Reserve(ui.CostumeList);
            Reserve(ui.HeadCostumeList);
            Reserve(ui.MobCostumeList);
        }
        float margin=24*scale;
        if(right-left<body.sizeDelta.x*scale+2*margin) left=0;
        float half=(body.sizeDelta.x*.5f+24)*scale;
        float x=Position==Corner.Left?left+half:Position==Corner.Right?right-half:Mathf.Clamp(w*.5f,left+half,right-half);
        if(canvas.scaleFactor!=scale) canvas.scaleFactor=scale;
        body.anchoredPosition=new Vector2(Mathf.Round(x)/scale,body.sizeDelta.y*.5f+22);
    }

    internal void Hide()
    {
        if(Visible) canvas.enabled=false;
    }

    internal void Show(float metresPerSecond,int gear,float gaitBlend,Camera capture=null)
    {
        var ui=UmaViewerUI.Instance;
        if(Style==Face.Off || !ui || !ui.canvasScaler || !ui.canvasScaler.isActiveAndEnabled)
        { Hide(); return; }
        if(!canvas) Create(ui,capture);
        if(!panels || !panels.gameObject.activeInHierarchy) { Hide(); return; }
        if(!Visible) canvas.enabled=true;
        if(built!=Style) Layout();
        Arrange(ui);
        int value=Mathf.RoundToInt(metresPerSecond*3.6f*10);
        // On leaving race mode, show the dominant gait as this runner slows down.
        int gait=value==0?0:Mathf.Clamp(Mathf.RoundToInt(gaitBlend),1,4);
        if(Tenths==value && Gear==gear && gait==lastGait && chinese==UiLocale.Chinese) return;
        Tenths=value;
        chinese=UiLocale.Chinese;
        speed.text=(value/10)+(built==Face.Number?"<size=24>.":"<size=29>.")+(value%10)+"</size>";
        float t=Mathf.Clamp01(value/(Range*10));
        // Show the selection immediately, even while the measured speed is
        // catching up or the runner is standing still.
        state.text=gear>0?(chinese?GearsZh:Gears)[gear-1]:(chinese?GaitsZh:Gaits)[gait];
        if(gait!=lastGait || Gear!=gear)
        {
            Gear=gear;
            lastGait=gait;
            Color color=gear>0?GearColors[gear-1]:Ribbons[gait];
            ribbon.color=color;
            lettering.effectColor=Color.Lerp(color,Ink,.46f);
        }
        if(Style==Face.Dial)
        {
            float angle=Sweep*(t-.5f);
            fill.fillAmount=(angle+180)/360;
            pointer.localRotation=Quaternion.Euler(0,0,-angle);
        }
        else if(Style==Face.Bar) fill.fillAmount=t;
    }

    public void Dispose()
    {
        if(canvas) Object.Destroy(canvas.gameObject);
        foreach(var sprite in new[]{plate,arc,barTrack,barFill,shoe,marker,rim,tint,shine})
            if(sprite) Object.Destroy(sprite);
    }
}

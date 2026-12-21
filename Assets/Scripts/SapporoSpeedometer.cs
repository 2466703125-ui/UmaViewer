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
    static readonly Color32 Cool=new Color32(88,236,225,255), Lime=new Color32(201,255,99,255),
        Amber=new Color32(255,183,76,255), Ink=new Color32(10,24,35,234);
    internal Face Style {get;private set;}
    internal Corner Position {get;private set;}
    internal string StyleName=>(UiLocale.Chinese?ShapesZh:Shapes)[(int)Style];
    internal string SideName=>(UiLocale.Chinese?SidesZh:Sides)[(int)Position];
    internal bool Visible=>canvas && canvas.isActiveAndEnabled;
    internal int Tenths {get;private set;}=-1;
    readonly bool testing;
    readonly Sprite panel;
    Canvas canvas;
    RectTransform panels,settings,body,pointer;
    readonly Vector3[] corners=new Vector3[4];
    Sprite background,track,bar;
    Image fill;
    Text speed,state;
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

    static Color32 Accent(float t)=> t<.6f ? Color32.Lerp(Cool,Lime,t/.6f) : Color32.Lerp(Lime,Amber,(t-.6f)/.22f);
    static Sprite Texture(int w,int h,Color32[] pixels)
    {
        var tex=new Texture2D(w,h,TextureFormat.RGBA32,true) {
            filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp,name="Speedometer"
        };
        tex.SetPixels32(pixels);
        tex.Apply(true,true);
        return Sprite.Create(tex,new Rect(0,0,w,h),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
    }

    // Bake the scale once at 2x. Unity UI clips the coloured layer with its
    // built-in Radial360 fill, so the gauge needs no per-frame texture updates.
    void DialSprites()
    {
        const int n=464;
        var plate=new Color32[n*n];
        var band=new Color32[n*n];
        for(int i=0;i<plate.Length;i++)
        {
            float x=(i%n+.5f)*.5f-116,y=(i/n+.5f)*.5f-116;
            float r=Mathf.Sqrt(x*x+y*y);
            if(r>113) continue;
            var c=Color32.Lerp(new Color32(14,33,45,212),Ink,r/108);
            if(r>108) c=new Color32(5,15,26,(byte)(120*(113-r)/5));
            else if(r>107) c=new Color32(205,238,246,128);
            if(r>=79 && r<=104)
            {
                float t=.5f+Mathf.Atan2(x,y)*Mathf.Rad2Deg/Sweep;
                if(t>=0 && t<=1)
                {
                    if(r>=97)
                    {
                        c=new Color32(78,97,108,255);
                        band[i]=Accent(t);
                    }
                    int mark=Mathf.RoundToInt(t*40);
                    bool big=mark%5==0;
                    if(r<=93 && r>=(big?81:87) && Mathf.Abs(mark-t*40)<(big?.115f:.061f))
                        c=big?new Color32(241,249,255,255):new Color32(161,183,198,255);
                }
            }
            plate[i]=c;
        }
        background=Texture(n,n,plate);
        track=Texture(n,n,band);
    }

    void Layout()
    {
        if(body) { body.gameObject.SetActive(false); Object.Destroy(body.gameObject); }
        built=Style;
        Tenths=-1;
        bool dial=Style==Face.Dial,wide=Style==Face.Bar;
        int width=dial?232:wide?304:174, height=dial?232:wide?98:74;
        body=Box(canvas.transform,"Speed",0,0,width,height);
        body.anchorMin=body.anchorMax=Vector2.zero;
        body.pivot=new Vector2(.5f,.5f);
        if(dial)
        {
            if(!background) DialSprites();
            Layer(body,background,Color.white);
            fill=Layer(Box(body,"Arc",0,0,232,232),track,Color.white);
            fill.fillMethod=Image.FillMethod.Radial360;
            fill.fillOrigin=(int)Image.Origin360.Bottom;
            fill.fillClockwise=true;
            for(int i=0;i<=4;i++)
            {
                float angle=(i*.25f-.5f)*Sweep*Mathf.Deg2Rad;
                Label(66*Mathf.Sin(angle),66*Mathf.Cos(angle),36,24,16,new Color32(194,214,221,255)).text=(i*20).ToString();
            }
            pointer=Box(body,"Marker",0,0,1,1);
            Layer(Box(pointer,"Pointer",0,95,5,26),panel,Color.white).type=Image.Type.Sliced;
            speed=Label(0,3,124,77,52,Color.white);
            Label(0,-34,90,26,17,new Color32(199,220,231,255),false).text="km/h";
            state=Label(0,-69,100,30,18,Cool);
        }
        else
        {
            Layer(body,panel,Ink).type=Image.Type.Sliced;
            speed=Label(wide?-83:-23,wide?8:1,120,71,wide?50:44,Color.white);
            Label(wide?0:51,wide?1:-10,64,26,17,Color.white,false).text="km/h";
            state=Label(wide?86:51,wide?6:13,wide?115:70,28,wide?18:13,Cool);
            if(wide)
            {
                if(!bar)
                {
                    var pixels=new Color32[540*12];
                    for(int i=0;i<pixels.Length;i++)
                        if(i%27<24) pixels[i]=Accent(i%540/539f);
                    bar=Texture(540,12,pixels);
                }
                Layer(Box(body,"Scale",0,-29,270,6),bar,new Color(.35f,.4f,.45f,.85f));
                fill=Layer(Box(body,"Fill",0,-29,270,6),bar,Color.white);
                fill.fillMethod=Image.FillMethod.Horizontal;
                fill.fillOrigin=(int)Image.OriginHorizontal.Left;
            }
        }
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

    internal void Show(float metresPerSecond,Camera capture=null)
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
        if(Tenths==value && chinese==UiLocale.Chinese) return;
        Tenths=value;
        chinese=UiLocale.Chinese;
        speed.text=(value/10)+"<size=28>."+(value%10)+"</size>";
        float t=Mathf.Clamp01(value/(Range*10));
        int gait=value==0?0:value<130?1:value<330?2:value<555?3:4;
        state.text=(chinese?GaitsZh:Gaits)[gait];
        state.color=Accent(t);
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
        foreach(var sprite in new[]{background,track,bar})
            if(sprite) { Object.Destroy(sprite.texture); Object.Destroy(sprite); }
    }
}

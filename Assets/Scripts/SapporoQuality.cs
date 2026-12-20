using System;
using UnityEngine;
using UnityEngine.Rendering;

// These are per-course choices. Don't change the URP asset, model viewer
// anti-aliasing, live cameras or the user's frame limit.
internal readonly struct SapporoQuality
{
    public readonly int City, Grass, Rays;
    public SapporoQuality(int city,int grass,int rays) { City=city; Grass=grass; Rays=rays; }
    public int Packed => City | Grass<<2 | Rays<<4;
    public static SapporoQuality Decode(int code) => new SapporoQuality(code&3,(code>>2)&3,(code>>4)&3);
    public static SapporoQuality Preset(int level) => new SapporoQuality(level,level,level);
    public static bool SupportsRays => SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D12 &&
                                       SystemInfo.supportsRayTracing;
}

public sealed partial class CourseScene
{
    const string QualityKey="Sapporo.Quality.v1";
    const string CustomKey="Sapporo.Custom.v1";
    const string StatsKey="Sapporo.Stats.v1";
    const int Custom=4;
    static readonly string[] QualityNames={"Low","Medium","High","Ultra","Custom"};
    static readonly string[] QualityNamesZh={"低","中","高","极高","自定义"};
    static string QualityName(int index)=>(UiLocale.Chinese?QualityNamesZh:QualityNames)[index];
    int qualityIndex;
    // F4 only toggles hardware ray tracing. Screen reflections also work
    // on DX11, and Custom keeps the High budget across individual changes.
    int ReflectionSteps => qualityIndex==0 ? 0 : qualityIndex==1 ? 13 : qualityIndex==3 ? 24 : 19;
    SapporoQuality quality, customQuality;
    // F4 is a temporary comparison. It must not overwrite a saved Custom
    // choice or leave a different preset selected after two presses.
    SapporoQuality EffectiveQuality => new SapporoQuality(quality.City,quality.Grass,
        trace?Mathf.Max(1,quality.Rays):0);
    bool statsVisible, saveQuality;
    readonly SapporoMeter meter=new SapporoMeter();

    void InitializeQuality(string[] args,bool check)
    {
        int flag=Array.IndexOf(args,"-sapporo-quality");
        bool statsFlag=Array.IndexOf(args,"-sapporo-stats")>=0;
        saveQuality=!check && flag<0 && !statsFlag;
        InitializePhotography(args,check);
        qualityIndex=check ? 3 : Mathf.Clamp(PlayerPrefs.GetInt(QualityKey,2),0,Custom);
        customQuality=check ? SapporoQuality.Preset(2) :
            SapporoQuality.Decode(PlayerPrefs.GetInt(CustomKey,SapporoQuality.Preset(2).Packed));
        if(flag>=0 && flag+1<args.Length)
        {
            int index=Array.FindIndex(QualityNames,x=>string.Equals(x,args[flag+1],StringComparison.OrdinalIgnoreCase));
            if(index>=0) qualityIndex=index;
        }
        quality=qualityIndex==Custom?customQuality:SapporoQuality.Preset(qualityIndex);
        trace=natural && quality.Rays>0;
        statsVisible=!check && (statsFlag || PlayerPrefs.GetInt(StatsKey)==1);
    }

    void SaveProfile()
    {
        if(!saveQuality) return;
        PlayerPrefs.SetInt(QualityKey,qualityIndex);
        PlayerPrefs.SetInt(CustomKey,customQuality.Packed);
        PlayerPrefs.SetInt(StatsKey,statsVisible?1:0);
        PlayerPrefs.Save();
    }

    void SelectQuality(int index)
    {
        qualityIndex=index;
        quality=index==Custom?customQuality:SapporoQuality.Preset(index);
        trace=quality.Rays>0;
        SaveProfile();
        Place();
        panel.Refresh();
        modeExpires=Time.unscaledTime+2;
    }

    void ToggleStats()
    {
        statsVisible=!statsVisible;
        meter.Reset();
        SaveProfile();
        panel.Refresh();
    }

    sealed partial class CoursePanel
    {
        public void ToggleQuality()
        {
            bool back=(page==Page.Quality || page==Page.Photo) && tab.gameObject.activeInHierarchy;
            Show();
            folded=false;
            page=back?Page.Main:Page.Quality;
            Refresh();
        }

        void QualityPage()
        {
            bool zh=UiLocale.Chinese;
            Button("Back",zh?"‹  返回":"‹  Back",14,60,100,42,ToggleQuality,pale,20);
            Button("PhotoPage",zh?"摄影与抗锯齿  ›":"Photo & AA  ›",121,60,197,42,()=>{page=Page.Photo;Refresh();},chosen,19);
            for(int i=0;i<=Custom;i++)
            {
                int n=i;
                Button("Preset"+i,QualityName(i),14+57*i,115,i==Custom?76:52,42,()=>scene.SelectQuality(n),
                       scene.qualityIndex==i?chosen:Color.white,17);
            }
            var q=scene.EffectiveQuality;
            void Row(int row,string title,int active)
            {
                int y=168+86*row;
                Label(title,16,y,296,34,18,muted,true,true);
                for(int i=0;i<4;i++)
                {
                    int n=i;
                    string text=row!=2?QualityName(n):n==0?(zh?"关":"Off"):"1/"+(5-n);
                    Button("Detail"+row+"-"+n,text,14+78*i,y+35,70,40,()=>{
                        scene.customQuality=new SapporoQuality(row==0?n:q.City,row==1?n:q.Grass,row==2?n:q.Rays);
                        scene.SelectQuality(Custom);
                    },i==active?chosen:Color.white,18);
                }
            }
            Row(0,zh?"远景建筑与树木":"Distant buildings and trees",q.City);
            Row(1,zh?"立体草叶":"Grass blades",q.Grass);
            Row(2,zh?"光追分辨率   F4":"DXR resolution   F4",q.Rays);
            string info=!SapporoQuality.SupportsRays || (scene.trace && scene.details.LightPass?.Failed!=false)
                 ? (zh?"光追不可用，使用常规光照":"DXR unavailable. Raster lighting active.")
                 : q.Rays!=scene.quality.Rays ? (zh?"F4 临时切换，再按一次还原":"Press F4 again to restore the preset.")
                 : (zh?"单独调整任一项会保存到自定义":"Adjusting a row saves it to Custom.");
            Label(info,14,423,304,35,16,muted);
            bool show=scene.statsVisible;
            Button("Stats",(zh?"帧率与帧耗时   F2   ":"Frame stats   F2   ")+(show?(zh?"开":"On"):(zh?"关":"Off")),
                   14,468,304,47,scene.ToggleStats,show?chosen:pale,19);
        }
    }
}

internal sealed partial class SapporoDetail
{
    internal int ReducedCitySectors => study ? study.ReducedCitySectors : 0;
    internal void ApplyQuality(Vector3 eye,SapporoQuality settings,int reflections)
    {
        if(StudyActive) study.ApplyQuality(eye,settings,reflections);
    }
}

internal sealed partial class SapporoStudy
{
    internal void ApplyQuality(Vector3 eye,SapporoQuality settings,int reflections)
    {
        if(ClimateActive)
        {
            UpdateCityLod(eye,settings.City);
            air.SetFloat("_ReflectionSteps",reflections);
            if(LightPass!=null) LightPass.Stride=5-Mathf.Max(1,settings.Rays);
        }
        int level=ClimateActive?settings.Grass:3;
        if(grassLevel!=level) SetGrassQuality(eye.y,level);
    }
}

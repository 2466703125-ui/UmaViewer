public sealed partial class CourseScene
{
    int walkPage;
    sealed partial class CoursePanel
    {
        void ExplorePage()
        {
            bool zh=UiLocale.Chinese;
            Button("Back",zh?"‹  返回":"‹  Back",14,60,100,42,()=>{ page=Page.Main; Refresh(); },pale,20);
            Label(scene.selected=="10008"?(zh?"京都   /   自由探索":"KYOTO   /   EXPLORE"):scene.selected=="10007"?(zh?"中京   /   自由探索":"CHUKYO   /   EXPLORE"):scene.selected=="10006"?(zh?"东京   /   自由探索":"TOKYO   /   EXPLORE"):scene.selected=="10009"?(zh?"阪神   /   自由探索":"HANSHIN   /   EXPLORE"):(zh?"札幌   /   自由探索":"SAPPORO   /   EXPLORE"),118,60,200,42,18,ink,false,true);
            bool active=scene.walking;
            string toggle=active?(zh?"返回自由镜头    V":"Free camera    V"):(zh?"第三人称探索    V":"Third person    V");
            Button("Walk",toggle,14,111,304,45,scene.ToggleWalk,green,21,true);
            Label(zh?"快速到达    B":"Travel    B",17,161,290,31,18,muted,true,true);
            var spots=scene.ActiveWalkSpots;
            bool paged=scene.HanshinNativeActive&&spots.Length>18;
            int first=0,last=spots.Length;
            if(paged){
                int pages=(spots.Length+17)/18;
                if(scene.walkPage>=pages)scene.walkPage=0;
                first=18*scene.walkPage;last=System.Math.Min(first+18,spots.Length);
                Button("TravelPage",(scene.walkPage+1)+" / "+pages+"    ›",206,158,110,32,
                    ()=>{scene.walkPage=(scene.walkPage+1)%pages;Refresh();},chosen,17);
            }
            int cols=spots.Length>8?3:2;
            int rowHeight=spots.Length>21?24:spots.Length>18?27:spots.Length>15?31:spots.Length>12?37:46;
            if(paged)rowHeight=31;
            for(int i=first;i<last;i++)
            {
                int index=i;
                var spot=spots[i];
                Button("Travel"+i,zh?spot.zh:spot.en,14+i%cols*(cols==3?104:156),195+(i-first)/cols*rowHeight,cols==3?96:148,rowHeight-6,()=>scene.Travel(index),
                    active && i==scene.walkSpot?chosen:pale,cols==3?15:19);
            }
            if(scene.NaturalPreview){
            Label(zh?"环境风力    G":"Wind    G",17,288,290,32,18,muted,true,true);
            for(int i=0;i<3;i++)
            {
                int index=i;
                Button("Wind"+i,zh?WindZh[i]:WindEn[i],14+i*104,324,96,38,()=>scene.SetWind(index),
                    i==scene.windMode?chosen:pale,18);
            }
            Button("Road",zh?"查看环路":"Ring road",14,371,148,39,scene.RoadView,pale,18);
            Button("PauseWorld",scene.pauseWorld?(zh?"恢复环境":"Resume"):(zh?"暂停环境":"Pause world"),170,371,148,39,
                ()=>{scene.pauseWorld=!scene.pauseWorld;scene.Place();Refresh();},scene.pauseWorld?chosen:pale,18);
            }else if(spots.Length>4){
                if(scene.ChukyoActive&&!active){
                    bool deployed=scene.hanshin.Architecture.ChukyoDeployed;
                    Button("JumpSetup",zh?(deployed?"收起置障    F5":"布置临时障碍    F5"):(deployed?"Stow hurdles    F5":"Set hurdles    F5"),14,383,304,29,
                        ()=>{scene.hanshin.Architecture.ToggleChukyoHurdles();Refresh();},deployed?chosen:pale,16);
                }else Label(zh?"B 循环到达    ·    F1 画质 / 时段":"B  Cycle stops    ·    F1  Quality",15,378,304,32,16,muted);
            }else Label(zh?"沿用札幌操控  ·  F1画质 / 时段":"Shared controls · F1 Quality / time",14,303,304,85,18,muted);
            bool race=scene.racing;
            Button("Race",race?(zh?"切回探索模式    R":"Switch to explore    R"):(zh?"开启赛跑模式    R":"Switch to racing    R"),
                14,418,304,38,()=>{
                    if(!scene.walking) scene.ToggleWalk();
                    if(scene.walking) scene.ToggleRace();
                },race?chosen:pale,18);
            Label(zh?"时速表":"Speedometer",17,457,104,28,17,muted,true,true);
            if(active && scene.walker!=null)
            {
                var p=scene.pace.Profile;
                Label($"{p.Basis(zh)}  ·  {p.kmh:F1} km/h",123,457,195,28,16,ink,false,true);
            }
            Button("SpeedStyle","K    "+scene.speedometer.StyleName,14,487,148,36,
                ()=>scene.CycleSpeedometer(false),pale,17);
            Button("SpeedPosition","L    "+scene.speedometer.SideName,170,487,148,36,
                ()=>scene.CycleSpeedometer(true),pale,17);
        }
    }
}

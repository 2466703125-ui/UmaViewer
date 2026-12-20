public sealed partial class CourseScene
{
    sealed partial class CoursePanel
    {
        void ExplorePage()
        {
            bool zh=UiLocale.Chinese;
            Button("Back",zh?"‹  返回":"‹  Back",14,60,100,42,()=>{ page=Page.Main; Refresh(); },pale,20);
            Label(zh?"札幌   /   自由探索":"SAPPORO   /   EXPLORE",118,60,200,42,18,ink,false,true);
            bool active=scene.walking;
            string toggle=active?(zh?"返回自由镜头    V":"Free camera    V"):(zh?"第三人称探索    V":"Third person    V");
            Button("Walk",toggle,14,111,304,45,scene.ToggleWalk,green,21,true);
            Label(zh?"快速到达    B":"Travel    B",17,161,290,31,18,muted,true,true);
            for(int i=0;i<WalkSpots.Length;i++)
            {
                int index=i;
                var spot=WalkSpots[i];
                Button("Travel"+i,zh?spot.zh:spot.en,14+i%2*156,195+i/2*46,148,40,()=>scene.Travel(index),
                    active && i==scene.walkSpot?chosen:pale,19);
            }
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
            Label(zh?"WASD 移动    ·    Shift 跑步":"WASD move    ·    Shift run",17,420,300,31,17,ink,true);
            Label(zh?"拖动环视    ·    滚轮调节远近":"Drag to orbit    ·    Scroll to zoom",17,452,300,31,17,ink,true);
            Label(zh?"可在角色页切换普通模型和服装":"Change outfit in Characters",17,484,300,31,16,muted,true);
        }
    }
}

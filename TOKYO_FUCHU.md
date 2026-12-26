# 东京竞马场 10006 · 府中

> 本文记录 `8f81af2` 的初版。后续看台、地下区、车站、启用中的启动入口和验收结果见 [看台与车站](TOKYO_GALLERY.md)。当前整合版为 27 个定位点，六组左侧电梯可以换层。

基准为 2025 年第二回东京春季赛会前六日的 A 栏位。场内采用同一米制坐标，保留原查看器、起跑选项、角色控制、姿态与天气。源代码由阪神整合版 `1a65173` 派生，分支为 `feature/tokyo-fuchu`。本机交付供现有资源持有者离线使用。

## 从这里进入

- 在 `D:\Projects\赛马娘` 打开 `启动东京10006.cmd`，默认 DX11 窗口 2560 × 1440。用 `启动赛道浏览器.cmd` 或 `启动整合赛场DX12.cmd` 时会先进入札幌，通过原选择器进入东京。三个入口接入前的副本都有 `-20261226东京接入前` 后缀。原阪神专用入口、阪神代码树和 Infield 构建保留。
- 按 **V** 自由探索，**WASD** 移动，**B** 在 18 个位置之间切换，**R** 切换跑动模式，**空格** 起跳。**Y** 换天气，**T** 换时段，**F1 / F10** 调画质，**F8** 原场景与重建版互切。退出步行后按 **F9** 切换四个东京观察位。
- 从正门坡道步入，沿亮相圈西侧进富士看台二楼。经折返梯到六层，穿过高位连廊进入纪念 60。再下到二楼沿连廊向西，在富士一楼走向赛道，沿台前向东找地下道，穿至内场花廊。电梯为静态，换层走楼梯。
- 资料在 `D:\Projects\UmaViewer-AgentProjects\Tokyo-Fuchu-20261226`。直接打开 `东京竞马场巡览.html`，图像与 CSV 都使用相对链接。保留旁边的 Survey、Track、Stand、Park、Geodata、Excursion 及对应运行记录目录。`Tokyo-Fuchu.blend` 是有分组的建模文件。Unit Scale 1，Blender X/Y/Z 对应 Unity X/Z/Y。建模参考集合只用于本机检查。材质、天气、分时采光和动态计时以 Unity 为准。
- 日服目录缺少东京日间 `0000_002` 和 `0001_002` 时，按配置只读查询本机台服同名同类预制体。角色与其他资源仍由选择中的目录加载。没有联网补游戏文件。若两个目录都缺资源，需恢复用户持有的相应本地数据。不要发布调查网格、角色原件、含参考网格的本机 Blender 文件或本地资源配置。

## 场地证据与偏差

[JRA 赛道数据](https://www.jra.go.jp/facilities/race/tokyo/course/)给出左回长度、曲线布局和最后直道。[春季马场概要](https://www.jra.go.jp/keiba/baba/overview/2025_2-3_tokyo.html)确定草种、栏位时段和砂厚。施工依据还包括[赛场平面图](https://www.jra.go.jp/facilities/race/tokyo/rcmap/index.html)、[观众厅分层图](https://www.jra.go.jp/facilities/race/tokyo/rcmap/stand/)和[现场席位照](https://www.jra.go.jp/facilities/race/tokyo/seat/)。逐段资料、图片年代与工程取舍分别列在[赛道](TOKYO_TRACK.md)、[看台](TOKYO_STAND.md)和[内场](TOKYO_PARK.md)中。

| 测量项，单位 m | 草地 A | 砂地 | 障碍 |
|---|---:|---:|---:|
| JRA 公称一周 | 2083.1 | 1899.0 | 1674.7 |
| JRA 宽度 | 31–41 | 25 | 25 |
| JRA 高差 | 2.7 | 2.5 | 3.4 |
| JRA 终点直路 | 525.9 | 501.6 | 随赛程 |
| 模型内栏轴线外偏 1 m，水平长 | 2086.566 | 1904.676 | 未量整圈 |
| 模型实跑线高差 | 2.376 | 2.500 | 分处检查 |
| 常速角色轨迹 | 2086.631 | 1904.699 | 分处检查 |
| 加速角色轨迹 | 2086.821 | 1905.000 | 分处检查 |

东京按本场草地、砂地和四条发走支线处理。内栏参考线比公称值长 3.47 和 5.68 米。保留模型原弯道、坡面和终点坐标以配准地形与可选起跑闸。原三角面落点决定可走坡度。栏顶由实际三角形配对，1547 段固定梁，22 个活动栏对象按赛程切换，分岔的开栏组合由现有网格推断。镜头附近使用固定世界种子的分格草叶，脚下保留原贴图和光照坐标。

[日本建设业联合会](https://www.nikkenren.com/kenchiku/bcs/detail.html?ci=792&currentPage=1&from=search)记录富士看台长 370 米、挑檐约 45 米。为衔接五个原出口和纪念 60，本版富士主屋面沿用约 414.7 米的原有范围。13,740 把座椅和 12 个轮椅位按售票分区总量布置，排距、柱距和室内铺位并无逐席测绘。1 至 6 层有公共通道，2 至 6 层连接两馆。地下通道实跑约 184 米，按原缓坡接出，长度及内部构造属于推定。六楼以上服务空间只做外观，未复建完整车站、地下商业区及每个铺位。电梯、儿童游具和座位小屏为静态。局部楼梯和侧墙收口仍有少量共面接触，明细见看台报告。

[2022 年三菱电机规格](https://www.mitsubishielectric.co.jp/ja/pr/2022/pdf/1006.pdf#page=2)用于西侧 66.4 × 11.2 米和东侧 26.4 × 11.2 米双屏。屏幕朝向取本机原屏，后侧设备、检修栏、格栅和色带为推定。屏幕显示本机选择和控制器的里程、速度、移动计时与百米分段，不接外部转播。按常规春场设八个固定障碍及水面，未放置临时第 9 栏与重赏替换组合。水面使用浅层材质。六处园路、微型铁路、马房和树群按导览与现场图推定。

外围采用加工后的[国土地理院 DEM](https://maps.gsi.go.jp/development/demtile.html)与 [© OpenStreetMap contributors，ODbL 1.0](https://www.openstreetmap.org/copyright)。轮廓拟合只施加平移与旋转，赛道内几何不由地图覆盖。根目录下的 Geodata/district.json 保留 5,132 个建筑轮廓、746 条道路或铁路线段、10 片水域的独立派生数据。缺层数处估高，场外作为远景，未逐栋验证。以 2019 年航片核对绿化走向，改造后的厩舍、设备和看台按相应年代资料取舍。场外地理数据时间与目标赛季并不完全一致。

## Unity 接入与复用

- Unity 2022.3.62f3c1，工程原版本标记保留 2022.3.62f3，URP 14.0.12。沿用选择器、角色加速度、跳跃、相机和独立 PhysX 查询。东京和阪神各自记录增强开关状态。按 F8、切场或卸载时释放现场材质、附加对象并恢复原始显示状态。预制体版本变化后先重测三角索引与材质岛，勿直接沿用切口。
- `TokyoVenue.cs` 读取场地、遮雨图、停靠点和活动栏。`TokyoTrack*.cs` 处理可见地面、草叶与栏位。257 个自建分组共 2,987,133 个可见三角形，其中 123 组按距离控制。添加 132,809 个落脚面和 1,067,666 个阻挡面，原地面和原栏另计。阴雨下由 4096 × 2048 遮蔽图控制顶下雨雪与角色补光。
- 预研查过 [PLATEAU SDK](https://github.com/Project-PLATEAU/PLATEAU-SDK-for-Unity/blob/main/package.json) 的 MIT 版本，考察的包目标 Unity 6000.3，与本机编辑器不一致。[Unity URP Volumetric Light](https://github.com/CristianQiu/Unity-URP-Volumetric-Light) 可支持 2022.3，MIT，需额外渲染功能，保留现有天气管线。沿用先前的 [LED 过滤实现](https://github.com/llcheesell/LEDScreenShader/blob/main/Assets/LEDScreenShader/Shaders/LEDScreenCore.hlsl) 和 [MIT 声明](HANSHIN_LED_LICENSE.txt)。无需新增 Unity 包。分工报告另列草叶、楼梯、场馆、程序树及几何工具的候选仓库和许可证。

## 最终实测 · qa4

- `full4` 和 `peer4` 分别为 DX11、DX12 的同一 Unity Player。加载本地 1001 带动画角色，以 60 Hz 调用正式移动控制器，每条路线首点放置一次，途中只改变操控方向。每轮 28 条路线、343,191 步、13,122.885 米，地面支撑、身体、头部与跟随相机均无异常。六个记录表逐字节相同，`Verified.json` 记录 SHA-256。详见 `audit-full4.json` 与 `Track/recorded-full4.json`。早期分层报告中的 full3、peer3 与新版本主轨迹相同。
- 四次完整计圈的最大首尾距离约 4 厘米。四个起跑选择检查起跑闸、计时屏联动并分别从闸后通道跑至合流后。为隔离起跑闸开合，确认显示后先隐藏起跑闸再起跑。其余包括看台 12 条、内场 6 条和双向地下道。初测在纪念看台首层末端卡住，已处理旧坡面的 23 个三角形及地下道开口，按原路径复跑。
- DX11 额外连续步行 `Excursion/journey/r4_0` 的 visitor 和 return。正门至内场花廊正反各 124 段，行程 1,728.1415 与 1,728.1412 米，各自全程不传送，共 188,716 步。未计入上面的双 API 统计。
- 八处固定障碍分别做正向、左右偏转 10 度和反向的挡停与冲刺跨越，共 32 次碰撞和 32 次跨越，另有 8 次 1.1 m/s 慢走起跳，全部在栏前落地。按 0 度导出的 1,688 步与可见顶面比对，最小采样足底净距 0.4791 米，在 7 号篱。斜向检查最初按前进方向测得最大 26.25 mm 位移。修正检查器按垂直栏面的方向测量，末 47 个间隔最大漂移 0.29 mm，另记录沿栏滑动最大 149.91 mm。未放宽 25 mm 阈值，未改角色或缩小挡体。上述结果只针对这些路径、体型和速度，尚未验证连续整场障碍赛。
- `full4/faces.csv` 三个位置各测晴、阴、雨、雪。雨天露天增益 0.7200，地下道及西厅 0.9608。实走时补光随遮蔽变化。东京直达与双 API 整合启动日志记录选择器、天气、角色、F8 和场景清理。JP 与 TW 独立走完东京、阪神、札幌、东京的切换，原配置文件校验值保持一致。

实际 2K 窗口短测 `perf4/milliseconds.csv`。RTX 5070 Laptop，DX11，URP 4× MSAA，VSync 关闭，上限 60 FPS。每处先预热 120 帧，再测 480 帧约 8 秒。平均 FPS 用 1000 除以平均帧时。1% 低帧用 1000 除以最慢 5 帧的平均帧时。无批处理计速，未做全天气持续压力测试。

| 位置 | 平均 FPS | P99 帧时 ms | 1% 低帧 FPS |
|---|---:|---:|---:|
| 草道跑动 | 59.981 | 17.137 | 57.943 |
| 富士看台转镜 | 59.988 | 17.168 | 57.939 |

## 复测和重建

从本机源码根执行。Python 3.12 使用 NumPy、SciPy、Shapely 2、Numba、Pillow、Matplotlib。Blender 5.2.6 使用本机 Yu Gothic Bold 和 Arial Bold。资源已经烘焙，常规启动无需安装这些工具。复测输出使用新标签，保留现有记录。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Tokyo-Integrated-Source'
$q='D:\Projects\UmaViewer-AgentProjects\Tokyo-Fuchu-20261226'
$py='D:\anaconda3\python.exe'
$blend='D:\Xiaoqi\Tools\Blender-5.2.6-LTS\blender-5.2.6-windows-x64\blender.exe'
& "$q\Build.ps1" -NoBuild -Tag visit11 -Api 11 -Test '-tokyo-check'
& "$q\Build.ps1" -NoBuild -Tag visit12 -Api 12 -Test '-tokyo-check -motion-only'
& "$q\Build.ps1" -NoBuild -Tag window -Api 11 -Window -Test '-tokyo-check -tokyo-perf'
& "$q\Build.ps1" -NoBuild -Tag choose -Test '-tokyo-check -test-select'
& .\Tools\TokyoExcursion.ps1 -QA $q -Python $py -Tag extra
& $py -B "$env:USERPROFILE\.codex\skills\umaviewer-racecourse\scripts\audit_laps.py" "$q\profile.json" "$q\visit11\avatar.csv" --peer "$q\visit12\avatar.csv"
& $py -B Tools\TokyoTrackRecorded.py "$q\Survey" "$q\Track" "$q\visit11"
& $py -B Tools\TokyoParkAudit.py $q "$q\visit11"
```

如需更新巡览页，执行 `& $py -B -X utf8 Tools\TokyoTour.py $q full4 peer4 perf4 r4`。末尾四个参数依次是主轮、对照轮、窗口和额外步行标签。额外步行省略时只列主轮。巡览只读既有 PNG，网页本身仅内嵌实际轨迹的抽样点。

下面是重新生成现场资产的顺序，会更新当前工作树中的场地资源和建模文件。先保存手工修改，确保查看器退出。通常复用本机原始测绘与地理缓存。需要重新测绘时可使用 `Build.ps1 -NoBuild -Tag surveyNew -Test '-tokyo-survey -resource-server tw'`，它会更新 Survey 目录。旧版运行时依赖旧版测量，换资源前应另存该目录。缺少地图缓存时用 `Tools/TokyoGeodata.py "$q\Geodata"` 拉取公开地理数据。几何版本有变化时须重新校准后再切口。

```powershell
& $py -B Tools\TokyoParkSurvey.py $q
& $py -B Tools\TokyoTrackSurvey.py "$q\Survey" "$q\Track"
& $py -B Tools\TokyoTrackChecks.py "$q\Survey" "$q\Track"
& $py -B Tools\TokyoTrackPlots.py "$q\Survey" "$q\Track"
& $py -B Tools\TokyoDistrict.py $q
& $blend -b --factory-startup --python-exit-code 3 -P "$PWD\Tools\TokyoBlender.py" -- $q "$q\Tokyo-Fuchu.blend" "$PWD\Assets\Resources\TokyoFuchu.bytes"
& $blend -b --factory-startup --python-exit-code 3 -P "$PWD\Tools\TokyoStandAudit.py" -- $q
& $py -B Tools\TokyoBake.py $q
& .\Tools\TokyoVisionAtlas.ps1 -Field "$q\Track\routes.csv"
& "$q\Build.ps1" -Tag rebuild -BuildOnly
```

本机构建调用 `HanshinIntegratedBuild.Windows`，输出到 `..\CourseViewer-Integrated-TokyoFuchu`。独立公园的实际可见面复核还有前置步骤，见 [内场复验](TOKYO_PARK.md)。发布或外发前须另行核对本机字体、底图和依赖资产的授权。

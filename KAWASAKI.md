# 川崎竞马场 · 10103

本机按 2026 年 12 月的公开资料重建。分支 `feature/kawasaki` 从整合工程 `feature/infield-links` 的 `93ba5d33232fe385cefe9ac27973155168a06595` 分出。独立工作树为 `D:\Projects\赛马娘\Kawasaki-Integrated-Source`。本次不合并、不推送，不更换整合版默认入口。

## 打开与探索

- 在本机双击 `D:\Projects\赛马娘\启动川崎10103.cmd`，或运行源码内的 [Tools/StartKawasaki.cmd](Tools/StartKawasaki.cmd)。启动 `CourseViewer-Integrated-Kawasaki\UmaViewer.exe`，参数为 `-course 10103 -force-d3d11 -screen-fullscreen 0 -screen-width 2560 -screen-height 1440`。依赖现有的本地资源配置。
- 原面板中选择川崎。`V` 切换第三人称，`B` 轮换 21 个地点，`R` 开关竞跑，方向输入、换挡、空格越栏和选角仍使用原控制器。`Y` 或 `0` 切换天气，`T` 切换时段，`F8` 切换原版和重建版。自由镜头下用 `F9` 轮换看台、砂面、大屏和草坪。
- 推荐从看台侧地下入口下阶，过直道下方的弯折通道，沿坡道进入内场。也可在一号看台上二楼，经过连廊到二号看台，或从亮相圈沿马道，经第一弯附近的地面开口横穿到内场。公共地下道和地面马道分开建模。
- 浏览 `D:\Projects\赛马娘\Kawasaki-QA\川崎竞马场-实跑验收.html`。选择路线可查看沿途照片与标高，原版对照使用相同的相机位置、方向、视场角、天气和时段。场景范围不同，部分原版机位落在原版网格之外或墙内。

## 重建依据与取舍

| 区域 | 采用的证据和模型处理 |
| --- | --- |
| 本马场 | [地方竞马全国协会的川崎数据](https://www.keiba.go.jp/guide/course/)给出左回砂地、单圈 1,200 m、宽 25 m、地势平坦、直线 400 m，第四弯到终点 300 m。保留原版起终点坐标，用两端各 7 个控制点和切线约束拟合弯道。单独并入 1,600 m 引道。按[砂面维护公告](https://www.kawasaki-keiba.jp/info/news/detail.html?did=3490)表现耙痕、浅色砂粒、蹄印和潮湿变化。砂层深度没有参与物理下陷计算。 |
| 亮相圈与颁奖区 | 依据[场方改建公告和现场照片](https://www.kawasaki-keiba.jp/info/news/detail.html?did=3309)，采用 2026 年 3 月启用的绿色人工草坪观赛阶梯与蓝色颁奖区，另建亮相圈、栏杆、花坛和马道。 |
| 看台 | 参照[楼层图第 3 至 6 页](https://www.kawasaki-keiba.jp/guide/beginners/pdf/beginnersgb2024.pdf)、[改建说明](https://www.kawasaki-keiba.jp/info/news/detail.html?did=574)、[一号看台](https://www.kawasaki-keiba.jp/seat/stand1/)和[二号看台](https://www.kawasaki-keiba.jp/seat/stand2/)。两栋各四层，含二楼连廊、露台、玻璃廊、S 席、A 席、B 席、肯塔基区、罗西塔大厅及餐饮窗口。分区脚本统计固定席 2,170 个，另有大厅和休息区的散座。数量仅描述模型。 |
| 地下道与马道 | 结合[场内地图](https://www.kawasaki-keiba.jp/assets/img/guide/park/map.jpg)、[马匹动线图](https://www.kawasaki-keiba.jp/contact/pdf/2-2-1.pdf)及道路数据推定开口。地下通道按净宽约 6 m、底部标高 −4.5 m、入口 28 级、出口 29 m 坡道建模。上方砂面连续。根据[看台侧阶梯更新](https://www.kawasaki-keiba.jp/info/news/detail.html?did=3499)和[国道 409 号沿线装饰](https://www.kawasaki-keiba.jp/info/news/detail.html?did=3250)，用自制的马匹图形装饰阶梯立面与围墙。 |
| 内场和照明 | 参照[内场设施说明](https://www.kawasaki-keiba.jp/guide/park/family/)、[川崎大屏规格](https://www.kawasaki-keiba.jp/info/news/detail.html?did=747)和[照明改修公告](https://www.kawasaki-keiba.jp/info/news/detail.html?did=2614)。搭建草坪、木马、网桥游具、棚亭、内栏观赛台、停车区、双厅、灯塔和对面直道外的 72 × 16 m 大屏。屏幕显示本机模拟计时，无直播、投注或外部比赛数据。 |
| 街区 | 用近处的围栏、人行道、建筑、树木与远处的港町站、铁路、临河塔楼、多摩川、富士见公园交代方位。各街块、立面和车位有简化。参考[京急港町站](https://www.keikyu.co.jp/ride/kakueki/KK21.html)、[富士见公园](https://fujimi-park.com/guide/tennis_court)及下列公开地理数据。 |

### 尺度与推定范围

原版 `10103` 的 `pos_goal_dirt` 在 Unity 的 `(-120, 0, 87.15)`。本机读取 `dirt_lm00/01` 后，平面合并的内边界约 1,222.34 m，原有屏幕包围盒约 42.55 × 12.30 m。重建使用航片拟合，内边界约 **1,206.15 m**，比公布圈长多约 6.15 m（0.51%）。原版闸门和分岔接入位置是保留约束。公布圈长、网格内边和角色中心路线有不同含义。模型内栏完全笔直段约 351 m，东侧相切点到终点约 274.5 m。与公布的 400 / 300 m 有差距，切点取自航片拟合，未取得场方直线分界桩坐标。模型适合探索与视觉比对，不能用来认证比赛距离。

- 以[国土地理院无缝航片](https://maps.gsi.go.jp/development/ichiran.html#seamlessphoto)为底图比对，主要读取 z18 的 x232803–232808、y103358–103361。取 (139.7094°E, 35.53324°N) 附近为局部原点，`E = Δlon × 90690`，`N = Δlat × 110951`，经纬差用度。`u = -cos(4°)E - sin(4°)N + 16.5`，`n = sin(4°)E - cos(4°)N - 2`，Unity 坐标为 `(-120-u, h, 112.15-n)`。`u` 沿终点直道前进，`n` 指向内场，单位为米。平面采用人工选点，量级约为数米，没有独立测绘控制网。
- 建筑轮廓参考国土交通省 Project PLATEAU 的[川崎区 2022 年建筑数据](https://assets.cms.plateau.reearth.io/assets/a5/0d010f-3fac-4ece-abd3-48bcf5f9c566/14130_kawasaki-shi_city_2022_citygml_4_op_bldg_3dtiles_14131_kawasaki-ku_lod2/tileset.json)。参考 `data55.b3dm` 的体量，用一号看台约 111 m 的折线立面、二号看台约 62 m 长度和 22.57 / 24.48 m 的包络高度重新放样。只使用尺寸与位置，源码中无外部建筑网格。
- 道路与地物位置参考 [© OpenStreetMap contributors，ODbL](https://www.openstreetmap.org/copyright)。地下通路参考 way 721879433–721879435，地面马道参考 964162742、1465458928、1465458926。更多游具、铁路、河道和塔楼编号见 [KawasakiPark.py](Tools/KawasakiPark.py) 与 [KawasakiContext.py](Tools/KawasakiContext.py)。
- 公开图未给全套施工尺寸。净空、楼层标高、门洞、店铺分隔、楼梯、出口坡度与远景细节均有推定。电梯与内部工作门保持关闭，远景街区主要用于取景，车辆为静态布置，未模拟动态人群。夜场泛光、室内灯和天气遮蔽采用实时着色与烘焙拼合。

## 合并与维护

合并时保留各赛场独立的资源和启用状态。只读对比开发中的京都工作树后，以下公共入口有同段改动。京都尚在开发，整合后的结果有待重新构建和验证。

| 公共文件 | 川崎侧需要保留的行为 |
| --- | --- |
| `CourseScene.cs`、`CoursePanel.cs`、`SapporoExplorePanel.cs` | 仍通过 `SwitchTo` 选择原 ID。保留 `-kawasaki-check`、`-kawasaki-survey`、实际场景远裁剪与中英文选角和探索标题。 |
| `HanshinCourse.cs`、`HanshinCommonExplore.cs`、`SapporoExplore.cs` | 让每场各有独立 F8 状态，川崎分支调用 `MakeKawasaki` 与 `KawasakiView`。保留第三人称、21 个独立传送位置、18 项分页和精确落地。仅东京重置东京车辆。 |
| `HanshinDetail.cs`、`HanshinNigawa.cs`、`HanshinWalkSurface.cs` | 关闭时恢复原渲染器的启用状态。选择川崎的玻璃、遮雨和物理流。实际地板、实体、栏顶分别进入私有 PhysX 场景，原版终点门和起跑架继续走 `AddGate`。不要把隐藏的原版地形叠入碰撞。 |
| `HanshinClimate.cs`、`HanshinClimate.shader`、`HanshinArchitecture.shader` | 川崎的 `_FieldActive=2` 只选择与东京相同的高度图规格。材质实例上的 `_KawasakiSite=1` 单独控制砂面、照明、蓝毯和人工草坪，避免与京都的值 3 冲突。川崎土壤、草地和硬化路面使用种类 63、64、65。合并时保留各自的地表坐标和夜间照明逻辑。 |
| `HanshinVenueFinish.cs`、`HanshinVision.cs` | 原地面禁用后跳过旧阴影接收器，保留新地板接收器。川崎复用动态计时，避免调用阪神专用换线。 |

川崎专有文件为 `Assets/Scripts/Kawasaki*.cs`、`Assets/Editor/KawasakiBuild.cs`、`Assets/Resources/Kawasaki*`、`Tools/Kawasaki*` 和 `Tools/StartKawasaki.cmd`。`Tools/TokyoBake.py` 只增加脚本入口保护，以便直接调用已有的 `project` 投影函数。打包的 Unity 资源可直接构建。原版资源、用户本地配置、Unity 缓存、可执行文件和验收截图都不进 Git。

### 复用检查

本机为 Unity 2022.3.62f3c1，仓库保留 2022.3.62f3 与 URP 14.0.12 的原始设置。未给其它工作树改插件或渲染管线。

- 城市与测绘阶段查看了 [PLATEAU SDK](https://github.com/Project-PLATEAU/PLATEAU-SDK-for-Unity/blob/main/package.json) 和 [CityBuilderToolkit](https://github.com/asadal12/CityBuilderToolkit)。两者均为 MIT，检查到的 SDK 4.3.0 面向 Unity 6000.3，后者工程为 Unity 6000.6 系列。此处采用公开尺寸和已有米制 HNG2 写出器，不引入 Unity 6 依赖。
- 看台阶段查看了 [seat-view](https://github.com/sesamehut/seat-view) 和 [stadium-3d](https://github.com/Simd3v/stadium-3d)。两者为 MIT 的非 Unity 方案，缺少本工程分离的地板、实体与遮蔽数据，实际使用 [HanshinBlender.py](Tools/HanshinBlender.py) 的建模和二进制导出接口。
- 着色阶段核对了 [Unity Graphics 的 2022.3 分支](https://github.com/Unity-Technologies/Graphics/tree/2022.3/staging/Packages/com.unity.render-pipelines.universal)及本地包的 Unity Companion License。复用现有 URP 相机、深度和材质实例机制，使用已有的 [LED MIT 声明](HANSHIN_LED_LICENSE.txt) 与 [札幌第三方许可](Assets/ThirdParty/Sapporo)。砂土和草地复用工程内 [Raked Dirt](https://polyhaven.com/a/raked_dirt) 和 [Grass Ground](https://polyhaven.com/a/grass_ground)，均为 [Poly Haven CC0](https://polyhaven.com/license)。
- 验收阶段核对了 [Unity Test Framework 1.1.33](https://github.com/needle-mirror/com.unity.test-framework/tree/1.1.33)，沿用工程已有的 Unity Companion License 包。角色、资产和镜头的端到端检查放在 Windows Player 内运行。检查工具依赖原工程的面板和动画角色，无新增网络服务。

## 实机结果

`Final` 为 DX11 实跑，`Final12` 为 DX12 实跑，`FinalViews` 为带截图的 DX11 复跑。角色为本机加载的 `Chara_1001_00`，体型比例 0.983，碰撞半径约 0.275 m。每条路线在指定起点定位，随后按 1/60 秒步长用方向、换挡和起跳输入推动原 `MoveWalk`，未逐航点传送。两种图形接口及带截图复跑共 9 类 CSV 逐字节一致，包含角色轨迹、通道、地点、接触、几何、跳栏、空中过程、汇总和输入哈希。完整路线的累计里程只统计一轮。

| 整圈路线 | 航段 | 采样数 | 水平里程 | 回到起点的误差 |
| --- | ---: | ---: | ---: | ---: |
| 内栏外 1.5 m，晴天竞跑 | 304 | 6,138 | 1,215.60 m | 3.19 cm |
| 内栏外 21 m，雨天竞跑 | 335 | 6,753 | 1,338.21 m | 9.09 cm |
| 内栏外 8 m，雨天反向慢跑 | 314 | 13,249 | 1,256.35 m | 1.30 cm |

- 3 圈均全程命中砂地。雨天跑完时湿润与积泥状态均达 1.0。另有 27 条连接路线，每条去回各一次，共 54 次、107,661 个移动采样、5,540.10 m。两项共 9,350.23 m、133,801 个记录点，其中 3 个整圈起点是静止样本。实跑覆盖 1,400 / 1,600 / 2,100 m 的起点连接段，三个完整比赛赛程没有分别计时。
- 单次通道前进最大约 0.0951 m，最大单步升降 0.168 m。检查体积、脚下支撑、头部和跟随镜头，最终 57 条路线的异常数为 0。检查上方跑道与下方通道时分别通过，地下通道去回各约 171.46 m。
- 21 个快速地点全部成功着地。5 处截面双向的 10 次角色挡停，停距最大绝对偏差 0.00002 m。这个数表示碰撞面与模型预期面的差距。每侧再用 0.036、0.18、0.72 m 三种步长完成共 30 次几何探测。
- 直道、对面直道、两端弯道各双向，共 8 次先正向挡停再按空格越栏并继续跑动。栏顶 0.80 m，越过横梁中心的脚底基准最小净距 0.30338 m。1,264 条记录同时检查身体、支撑、头部、镜头和两只脚尖的 25 mm 扫掠。未穷举所有服装、尾发、角色体型、自由角度和建筑边角。
- `FinalSwitch` 从独立启动脚本进入，真实面板走过川崎 → 阪神 → 东京 → 札幌 → 川崎。6 组终点门、8 次起点选择、4 种天气原地切换、F8 恢复、旧物理场景释放和回场重载角色均通过，面板点击丢失 0 次。`FinalViews` 额外拍摄晴、阴、雨、雪各清晨、正午、黄昏、夜场，共 16 种组合。
- `FinalBench` 为 DX11 窗口实测，RTX 5070 Laptop，2560×1440，垂直同步关闭，限 60 FPS，URP MSAA 4。每段预热 120 帧后取 480 帧。直道移动平均 59.98 FPS，P99 17.09 ms，1% Low 57.96 FPS。一二弯环视平均 59.90 FPS，P99 17.24 ms，1% Low 50.85 FPS，该段最长一帧 26.36 ms。两段各约 8 秒，未做长期压力测试或 DXR 性能验收。DX12 检查的是角色和碰撞一致性。

### 曾经失败的样本

1. `Pilot` 的坡道测宽基准落在墙上，实际先撞到内侧扶手。按扶手真实直径和偏移，把预期半宽改成 `3.14 − 0.23 − 0.071/2 = 2.8745 m`。保留可见扶手碰撞。`Probe` 与最终整套检查通过。
2. `Integrated` 中 `stand1-terrace-out` 的第 1453 步与 `stand-kentucky-out` 的第 1104、2480 步在相同踏步前缘出现支撑偏差 0.168 m。给可见的防滑鼻口及支撑面增加 18 mm 前伸。保留 0.12 m 支撑差阈值和原航点。正反方向及相邻楼层复跑通过。

## 复现

在 PowerShell 7 中进入 `D:\Projects\赛马娘\Kawasaki-Integrated-Source`。这里的路径都相对这个独立工作树。换机器要先配置已有的本地资源。构建助手仅在目标配置缺少时从相邻的 `CourseViewer-Integrated-InfieldLinks` 读取副本。每次重跑请选择新的结果标签，保留原始记录。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Kawasaki-Integrated-Source'
$qa = '..\Kawasaki-QA'
$py = 'D:\anaconda3\python.exe'
& .\Tools\KawasakiPlayer.ps1 -Tag MotionA
& .\Tools\KawasakiPlayer.ps1 -NoBuild -Tag MotionB -Api 12
& .\Tools\KawasakiPlayer.ps1 -NoBuild -Tag ViewsA -Test '-kawasaki-check'
& .\Tools\KawasakiPlayer.ps1 -NoBuild -Tag PairA -Test '-kawasaki-check -stock-pair'
& .\Tools\KawasakiPlayer.ps1 -NoBuild -Tag SwitchA2 -Test '-kawasaki-check -test-select'
& .\Tools\KawasakiPlayer.ps1 -NoBuild -Tag PerfA -Window -Test '-kawasaki-check -kawasaki-perf'
& $py -B -X utf8 .\Tools\KawasakiReview.py $qa --motion MotionA --peer MotionB --photos ViewsA --pair PairA --selector SwitchA2 --perf PerfA --out ReviewA.html
```

首轮构建会读取 [驻库验收输入](Tools/KawasakiRoutes/)填充空白验收目录。使用 `-BuildOnly` 可只构建。只测一条路线可用 `-Test '-kawasaki-check -motion-only -only underpass'`。现场只读测量命令为 `-Test '-kawasaki-survey'`，会在 `Survey` 下生成本地几何清单、坐标和原版机位。这些测量文件不随分支分发。

已安装 `umaviewer-racecourse` 的本机可另跑两个标准库复核脚本。以实跑前保存的计划为输入。整圈从静止起点计算闭合差，通道从移动首步累计并核对原始航点。

```powershell
$checks = Join-Path $HOME '.codex\skills\umaviewer-racecourse\scripts'
& $py -B -X utf8 "$checks\audit_laps.py" "$qa\MotionA\plan\profile.json" "$qa\MotionA\avatar.csv" --peer "$qa\MotionB\avatar.csv"
& $py -B -X utf8 "$checks\audit_links.py" "$qa\MotionA\plan\links.csv" "$qa\MotionA" --probes 5 --peer "$qa\MotionB"
```

### 重新建模

只有改动模型时才需要从下列命令开始，再运行上面的构建流程。实测环境为 Blender 5.2.6 LTS、NumPy 1.26.4、SciPy 1.13.1、Shapely 2.1.2、Numba 0.60.0 及 Windows 上的 Yu Gothic Bold 和 Arial Bold。重新生成将更新同名模型、资源和测线。改变场地时同步审阅 `Tools/KawasakiRoutes` 内独立验收输入的差异。

```powershell
$blender = 'D:\Xiaoqi\Tools\Blender-5.2.6-LTS\blender-5.2.6-windows-x64\blender.exe'
& $py -B -X utf8 .\Tools\KawasakiPlan.py $qa
& $blender -b --factory-startup --python-exit-code 3 -P .\Tools\Kawasaki.py -- $qa
& $py -B -X utf8 .\Tools\KawasakiBake.py $qa
& .\Tools\KawasakiVisionAtlas.ps1 -Field "$qa\laps.csv"
```

Blender 源场景保存在 `Kawasaki-QA\Kawasaki.blend`。保存重开前后分别导出并检查场景字节哈希。最终 110 个分区、1,114,232 个显示三角形、5,578 个地板三角形、517,734 个实体三角形、1,128 段栏顶。烘焙脚本核对索引、有限性、地板方向和退化碰撞面，另写出 4096 × 2560 的遮蔽与光照图。最终 `KawasakiGrounds.bytes` 的 SHA-256 为 `1703bff9f3674e9a3c9770944c0fedc3e0ef5556bab5f81536c2fcc17e2e2620`。

### 本机验收文件

`Kawasaki-QA` 中有 `Final_laps.json`、`Final_links.json`、Player 日志、逐步记录与 HTML。最终页含 318 张场景和实跑图、40 组同机位对照，合计 398 张 2560×1440 原图。图集和对照通过 `FinalViews` 与 `FinalPair` 两个目录联接访问 `E:\UmaViewer-UnityCache\Kawasaki-93ba5d3-Captures`。保留这两个目录，移动验收页时要连同图片和记录一起复制。工作树的 Unity `Library` 单独联接到 `E:\UmaViewer-UnityCache\Kawasaki-93ba5d3`，与其它赛场隔离。

# 川崎竞马场 · 10103

本机按 2026 年 12 月的公开资料重建。本地分支 `feature/kawasaki-2k` 合并了玻璃与实跑分支 `7a33f12` 和人像分支 `0c290f7`。保留旧启动入口和原有角色资源配置。

## 2K 合并版

- 双击 `D:\Projects\赛马娘\启动川崎合并版2K.cmd` 或运行 [Tools/StartKawasaki2K.cmd](Tools/StartKawasaki2K.cmd)。默认川崎 10103，D3D11，2560 × 1440 窗口。角色仍从本机已有资源读取。
- 双击 `D:\Projects\赛马娘\川崎2K-直达四楼楼梯.cmd` 或给上述启动命令追加 `-kawasaki-stairs`。出生在二号看台四楼后廊，对准下行一侧，按住 W 经平台直下三楼。反向也能走。两座看台四个后廊开口各补 15 级实体踏步，解决 2.52 米落差。该段为通行设计，尺寸未实地测量。
- 在此工作树用 PowerShell 7 运行 `.\Tools\KawasakiPlayer.ps1 -Combined -BuildOnly -Tag Build2K`。输出到同级的 `CourseViewer-Kawasaki-2K`，验收目录为 `Kawasaki-QA\Stair2K`。默认打包参数仍供旧版使用。

### 四楼复测

- 本次实跑包含二号看台四楼后廊、下行侧、平台、三楼、反向上楼和同一处横向通道。新增 `rear-1-1` 至 `rear-2-2` 四组路线，`descent` 检查上下楼，`below` 和 `gallery` 检查梯下和梯后横向通行。原有 21 个传送点顺序不变。
- 用本机已有的完整模型，关闭资源缺失下载。`-kawasaki-frame-step` 让每次移动都经过一次完整的角色物理更新。`-kawasaki-outfit` 每 12 步抽查蒙皮外缘，命中需要查看 `outfit.csv` 和现场图。角色本体、支撑面、头部和相机每一步均检查。动作加速回放与逐帧复测分开保存。
- 本机打开 `Kawasaki-QA\Stair2K\川崎2K-复测.html` 可查看同机位截图和逐项数据。以下命令在合并版源码根目录执行，每次换用新标签。

```powershell
& .\Tools\KawasakiPlayer.ps1 -Combined -NoBuild -Tag CheckWorld
& .\Tools\KawasakiPlayer.ps1 -Combined -NoBuild -Tag CheckStart -Test '-kawasaki-check -kawasaki-stairs -motion-only -only stops'
& .\Tools\KawasakiPlayer.ps1 -Combined -NoBuild -Tag CheckStairs -Test '-kawasaki-check -only rear-2-2-descent -kawasaki-runner 1001/00 -kawasaki-outfit -kawasaki-frame-step -view-filter shop-stairs'
& .\Tools\KawasakiPlayer.ps1 -Combined -NoBuild -Tag CheckLight -Portrait
```

本次复用工程自带的 HNG2 导出、双骨骼解算、CySpring 和原生 Player 测试。[OpenKCC](https://github.com/nicholas-maltbie/OpenKCC) 与 [IKFootPlacement](https://github.com/plonkabartosz/IKFootPlacement) 均为 MIT，前者自带控制器，后者依赖 Animation Rigging。[UnityChanSpringBone](https://github.com/unity3d-jp/UnityChanSpringBone) 为 MIT，替换现有弹性骨骼会改变角色表现。[AltTester](https://github.com/alttester/AltTester-Unity-SDK) 为 GPLv3，需额外接入测试 SDK。当前 Unity 2022.3 和 URP 14 保持原有依赖。

## 打开与探索

- 原面板中选择川崎。`V` 切换第三人称，`B` 轮换 22 个地点，最后一个为四楼后廊，`R` 开关竞跑，方向输入、换挡、空格越栏和选角仍使用原控制器。`Y` 或 `0` 切换天气，`T` 切换时段，`F8` 切换原版和重建版。自由镜头下用 `F9` 轮换看台、砂面、大屏和草坪。
- 推荐从看台侧地下入口下阶，过直道下方的弯折通道，沿坡道进入内场。也可在一号看台上二楼，经过连廊到二号看台，或从亮相圈沿马道，经第一弯附近的地面开口横穿到内场。公共地下道和地面马道分开建模。
- 浏览 `D:\Projects\赛马娘\Kawasaki-QA\川崎竞马场-精修实跑验收.html`。选择路线可查看沿途照片与标高，原版对照使用相同的相机位置、方向、视场角、天气和时段。场景范围不同，部分原版机位落在原版网格之外或墙内。
- 在 `D:\Projects\赛马娘\Kawasaki-QA\Refine\川崎-闪烁与草地对照.html` 选择卖店、坡道或距离牌，按「播放横移」或拖动进度条。草坪和商场可切换局部与全景。左边是川崎重建初版 `4486516`，右边是本次精修。

## 看台玻璃与正面光照

本地分支 `feature/kawasaki-portrait` 使用 `697a3d4` 精修版和 `c1650db` 的玻璃绘制顺序。双击 `D:\Projects\赛马娘\Kawasaki-QA\Glazing\川崎-幕墙和角色对照.html`，可拖动分隔线对照修复前后的 2K 截图。对照页使用与 HTML 文件同目录的 `Reference`、`Verified` 和 `Verified12` 图片文件夹。前后共 28 组对照，另有 TAA、TAA + FSR、FSR 与 DX12 的正脸原图。

- 旧版幕墙先绘制，随后被只包含不透明物体的天气合成画面覆盖。川崎独立玻璃材质在天气合成后、雨雪粒子前绘制。沿用两座看台的 49 块玻璃及其碰撞体。磨砂标记只落在玻璃面上，门口仍可通行。反射用共用的天空、灯带和外廊立柱位置近似，角度随镜头变化，未计算行人的镜面倒影。
- 近景原先把地面遮蔽、场地阴影等效果也叠在了角色的脸和衣服上。现在用与相机深度吻合的蒙皮像素区分角色与场景，保留原有眼睛、衣服、表情和轮廓。雨雪与昼夜对全身统一调色，湿衣、积雪和泥点仍由原控制器绘制。
- 脸颊和鼻翼的亮斑在关闭天气合成后仍可复现。仅在川崎场景相机绘制脸部皮肤时，把主光方向调到头部前上方。每次相机绘制后还原原有材质属性，退出赛场时释放遮罩。原角色资源和别的赛场保持原设置。
- 川崎 10103 自由探索中，脸部皮肤沿用独立的亮度调整。室外正午的乘数为晴天 0.9700、阴天 0.9900、雨天 0.9508、雪天 0.8900。先扣除降雨、降雪在混合云量中的份额，再单独计算阴天补光。完全遮蔽时调整幅度减半，清晨与傍晚减弱，夜间关闭。眼睛、头发、衣服和环境仍用原设置。

### 2K 合并版脸部亮度复核

在合并工作树内运行 `& .\Tools\KawasakiPlayer.ps1 -Combined -NoBuild -Tag FaceReview -Portrait`。测 DX12 时加 `-Api 12`，每次换用新标签。重建时去掉 `-NoBuild`。程序冻结同一角色的姿势，在直道、地下道出口和看台室内分别检查天气和时段。每个接口采集 33 组特写与 3 组全身对照，另验雪天和阴天的双向渐变、玻璃与门洞的双向通行。

本机打开 `Kawasaki-QA\Stair2K\Glazing\川崎2K-雪天与阴天.html`。`ToneBase` 以原版 `568aebf` 亮度系数补拍，`Weather11` 与 `Weather12` 为新版。每个文件夹中 `before-` 开头的图片是同帧跳过脸部调整的参照。可从 `CourseViewer-Kawasaki-2K-568aebf\Start2K.cmd` 打开调整前的程序。

取左上角为原点，在直道正午特写的 X=1170–1199、Y=810–839 采样 8 位 RGB 加权亮度均值（0.213 R + 0.715 G + 0.072 B）。雪天由 195.39 降到 184.84，阴天由 198.63 升到 205.63。晴天为 218.87，雨天为 194.92，均保持原值。每个图形接口内，开关肤色调整时眼睛采样区 X=1165–1198、Y=709–741 的 RGB 完全一致。跨接口比较会受栅格化差异影响。

此次沿用现有 URP 14 皮肤绘制和 Player 取样流程。[CelShadingWithFringeShadow](https://github.com/FlowingCrescent/CelShadingWithFringeShadow_URP) 与 [cel-shading-urp](https://github.com/daniel-ilett/cel-shading-urp) 均为 MIT，基于 Unity 2019 和 URP 7。[Graphics Test Framework 9.0.0-pre.43](https://github.com/needle-mirror/com.unity.testframework.graphics/blob/master/package.json) 采用 Unity Companion License，要求 Unity 6。未加入新的包或材质。

### 玻璃与角色光照的前期复核

- 本机有多个查看器同时运行，常规入口保留原来的单实例限制。另备 `Kawasaki-QA\Glazing\川崎-并行预览.cmd`，使用相邻的 `Kawasaki-Glazing-QAPlayer`。同步副本时校验构建文件，仅在副本的 `boot.config` 中移除单实例标记。使用同一个本地角色 1001/00 完成下列测试。
- DX11、DX12 各跑 3 圈与 29 条通道往返，每组 136,192 步，控制器累计约 9.46 km。身体净空、头部、脚底支撑及跟随相机的失败数均为零。复核文件为 `Glazing\GlassMotion-laps.json` 与 `Glazing\GlassMotion-links.json`。原版与重建版互切，经过阪神、东京和札幌再返回川崎，降雨与探索恢复通过。位置与负载记录见 `GlassMotion11`、`GlassMotion12` 和 `GlassSwitch-11.log`。
- 正午坡口机位对比开关场地光照的两张原图，取脸部 X=1160–1399、Y=740–849 像素。每通道绝对差的第 95 百分位从 53 降到 0（8 位色）。TAA 单独使用单采样目标，绕开连续截取侧脸与正脸时复用 4× MSAA 目标留下的轮廓。该轮抗锯齿复核使用脸部亮度微调之前的版本。
- 一号看台外廊两侧的实测碰撞面位于 Z=139.781 m 和 139.819 m。在 X=−118.5 m 双向抵近，按角色半径和安全间距扣除后，停止误差及持续推挤漂移四舍五入到 0.1 mm 均为零。在 X=−134.5 m 的相邻门口，双向行走均超过 3.8 m，无阻挡。只逐面验证了这个样本。
- 窗口测试使用 RTX 5070 Laptop、DX11、2560×1440、60 FPS 上限、垂直同步关闭、URP 4× MSAA。直道移动、弯道和草坪环视各预热 120 帧后统计 480 帧，平均分别为 59.96、59.97、59.98 FPS，P99 帧时为 17.23、17.25、17.14 ms。见 `Glazing\WindowRender-11.log`，与批处理拍摄和移动步数分开记录。

## 看台、地下道与草坪修订

- 二号看台楼梯靠近卖店的包边与墙面、柜台侧板与面板原来各有两层表面占据同一位置。将收口分开，地砖上的色带改为单面，交叉处按宽度切分。对两栋看台的门框、玻璃带和护墙也做了相同检查。折角处窗框严格止于转角，避免产生零宽碰撞片。
- 地下道墙顶原先与地面同高，移动时在草坪和路面上闪出两道白线。有顶段的墙顶下收 90 mm，接入顶板。敞口段的矮墙保留在栏杆下方。停车区与步道转角改为圆角，出入口净宽和坡道不变。
- 距离牌现为单块双面圆牌。正反面的文字相互平行，避免侧视时牌体切过数字。商场灯箱面比立柱最外沿向外多伸出 230 mm，内场两处招牌也避开了檐口。
- 仅川崎启用的 `KawasakiGrass` 从地面三角形生成 4,224 × 1,408 的单通道种植范围图。近景的两组草叶固定在世界坐标，按距离渐隐。共 123,312 个候选三角形，按地面和视距裁去不需要的部分，不加入物理场景。脚下的草叶会压低，风、雨雪和阴影沿用原有系统。中远景用札幌已有的草色与法线贴图，在相邻纹理层级间插值。未改动共享纹理的导入设置。

### 跑动时的闪烁复核

在同一台机器上用相同的 2K 镜头横移，两组各 15 帧。每处固定 639 个世界坐标，从相机记录投影到每帧，比较相邻帧，共 8,946 次。任一 RGB 通道变化超过 32/255 算一次明显变色。旧版在六处都超过预设的 1% 阈值。测试区包含面板内部、原墙顶和两处参照，未测建筑轮廓与所有角度。镜头对照与下方实际角色跑动分别采集。

| 取样区 | 重建初版 DX11 | 精修 DX11、DX12 |
| --- | ---: | ---: |
| 楼梯右侧与左侧包边 | 20.55%、52.24% | 均为 0% |
| 卖店侧板 | 46.67% | 0% |
| 地下道两侧墙顶 | 41.48%、57.43% | 均为 0% |
| 墙顶延伸到的路面 | 42.32% | 0% |
| 柜台正面、相邻草地参照 | 0%、0.01% | 均为 0% |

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
| `HanshinClimate.cs`、`HanshinClimate.shader`、`HanshinArchitecture.shader` | 川崎的 `_FieldActive=2` 只选择与东京相同的高度图规格。材质实例上的 `_KawasakiSite=1` 单独控制砂面、照明、蓝毯和人工草坪，避免与京都的值 3 冲突。川崎土壤、草地和硬化路面使用种类 63、64、65。合并时保留各自的地表坐标和夜间照明逻辑，保留川崎地面材质对 `KawasakiGrass.hlsl` 的引用。 |
| `HanshinVenueFinish.cs`、`HanshinVision.cs` | 原地面禁用后跳过旧阴影接收器，保留新地板接收器。川崎复用动态计时，避免调用阪神专用换线。 |

川崎专有文件为 `Assets/Scripts/Kawasaki*.cs`、`Assets/Editor/KawasakiBuild.cs`、`Assets/Resources/Kawasaki*`、`Tools/Kawasaki*` 和 `Tools/StartKawasaki.cmd`。`Tools/TokyoBake.py` 只增加脚本入口保护，以便直接调用已有的 `project` 投影函数。打包的 Unity 资源可直接构建。原版资源、用户本地配置、Unity 缓存、可执行文件和验收截图都不进 Git。

### 复用检查

- 玻璃与角色光照阶段检查了 [UnityURP-FakeRealGlass](https://github.com/Youssef-Afella/UnityURP-FakeRealGlass)（MIT，Unity 6000.3 和 URP 17.3）、[UnityURPToonLitShaderExample](https://github.com/ColinLeung-NiloCat/UnityURPToonLitShaderExample)（MIT，Unity 2022.3）和 [Unity-URP-Outlines](https://github.com/Robinseibold/Unity-URP-Outlines)（MIT，依赖额外的渲染器功能）。本工程为 Unity 2022.3、URP 14.0.12，已有天气、卡通皮肤和轮廓绘制，沿用现成的天空、雨滴函数与相机验证工具，未引入上述第三方代码。

本机为 Unity 2022.3.62f3c1，仓库保留 2022.3.62f3 与 URP 14.0.12 的原始设置。未给其它工作树改插件或渲染管线。

- 城市与测绘阶段查看了 [PLATEAU SDK](https://github.com/Project-PLATEAU/PLATEAU-SDK-for-Unity/blob/main/package.json) 和 [CityBuilderToolkit](https://github.com/asadal12/CityBuilderToolkit)。两者均为 MIT，检查到的 SDK 4.3.0 面向 Unity 6000.3，后者工程为 Unity 6000.6 系列。此处采用公开尺寸和已有米制 HNG2 写出器，不引入 Unity 6 依赖。
- 看台阶段查看了 [seat-view](https://github.com/sesamehut/seat-view) 和 [stadium-3d](https://github.com/Simd3v/stadium-3d)。两者为 MIT 的非 Unity 方案，缺少本工程分离的地板、实体与遮蔽数据，实际使用 [HanshinBlender.py](Tools/HanshinBlender.py) 的建模和二进制导出接口。
- 着色阶段核对了 [Unity Graphics 的 2022.3 分支](https://github.com/Unity-Technologies/Graphics/tree/2022.3/staging/Packages/com.unity.render-pipelines.universal)及本地包的 Unity Companion License。复用现有 URP 相机、深度和材质实例机制，使用已有的 [LED MIT 声明](HANSHIN_LED_LICENSE.txt) 与 [札幌第三方许可](Assets/ThirdParty/Sapporo)。砂土和草地复用工程内 [Raked Dirt](https://polyhaven.com/a/raked_dirt) 和 [Grass Ground](https://polyhaven.com/a/grass_ground)，均为 [Poly Haven CC0](https://polyhaven.com/license)。
- 验收阶段核对了 [Unity Test Framework 1.1.33](https://github.com/needle-mirror/com.unity.test-framework/tree/1.1.33)，沿用工程已有的 Unity Companion License 包。角色、资产和镜头的端到端检查放在 Windows Player 内运行。检查工具依赖原工程的面板和动画角色，无新增网络服务。
- 此次修订核对了 [unity-zfight-finder](https://github.com/AetherAllan/unity-zfight-finder) 与 [URP Grass Geometry Shader](https://github.com/Cyanilux/URP_GrassGeometryShader)，均为 MIT。前者以渲染器和子网格为单位，川崎出现问题的表面可在同一合批网格内部。后者使用细分和几何着色阶段。这里直接修改建模脚本，沿用札幌的草地材质和风场接口，用一批普通三角形绘制近草。检查还看过 [img-comparison-slider](https://github.com/sneas/img-comparison-slider)（MIT，浏览器组件），为同步播放两组横移图，沿用本地报告的独立 HTML 输出，不加载外部脚本。

## 实机结果

`Finish` 为 DX11 实跑，`Finish12` 为 DX12 实跑，`FinishViews` 为带截图的 DX11 复跑。角色为本机加载的 `Chara_1001_00`，体型比例 0.983，碰撞半径约 0.275 m。每条路线在指定起点定位，随后按 1/60 秒步长用方向、换挡和起跳输入推动原 `MoveWalk`，未逐航点传送。两种图形接口及带截图复跑共 9 类 CSV 逐字节一致，包含角色轨迹、通道、地点、接触、几何、跳栏、空中过程、汇总和输入哈希。完整路线的累计里程只统计一轮。

| 整圈路线 | 航段 | 采样数 | 水平里程 | 回到起点的误差 |
| --- | ---: | ---: | ---: | ---: |
| 内栏外 1.5 m，晴天竞跑 | 304 | 6,138 | 1,215.60 m | 3.19 cm |
| 内栏外 21 m，雨天竞跑 | 335 | 6,753 | 1,338.21 m | 9.09 cm |
| 内栏外 8 m，雨天反向慢跑 | 314 | 13,249 | 1,256.35 m | 1.30 cm |

- 3 圈均全程命中砂地。雨天跑完时湿润与积泥状态均达 1.0。另有 29 条连接路线，包括新增的二号看台卖店走廊和地下道上方草坪。每条去回各一次，共 58 次、110,052 个移动采样。按路线汇总距离计算，通道共 5,645.91 m，三圈加通道共 9,456.07 m、136,192 个记录点，其中 3 个整圈起点是静止样本。实跑覆盖 1,400 / 1,600 / 2,100 m 的起点连接段，三个完整比赛赛程没有分别计时。
- 单次通道前进最大约 0.0951 m，最大单步升降 0.168 m。检查体积、脚下支撑、头部和跟随镜头，最终 61 条路线的异常数为 0。检查上方跑道与下方通道时分别通过，地下通道去回各约 171.46 m。
- 21 个快速地点全部成功着地。5 处截面双向的 10 次角色挡停，停距最大绝对偏差 0.00002 m。这个数表示碰撞面与模型预期面的差距。每侧再用 0.036、0.18、0.72 m 三种步长完成共 30 次几何探测。
- 直道、对面直道、两端弯道各双向，共 8 次先正向挡停再按空格越栏并继续跑动。栏顶 0.80 m，越过横梁中心的脚底基准最小净距 0.30338 m。1,264 条记录同时检查身体、支撑、头部、镜头和两只脚尖的 25 mm 扫掠。未穷举所有服装、尾发、角色体型、自由角度和建筑边角。
- `FinishSwitch` 用独立查看器的真实面板走过川崎 → 阪神 → 东京 → 札幌 → 川崎。6 组终点门、8 次起点选择、4 种天气原地切换、F8 恢复、旧物理场景释放和回场重载角色均通过，面板点击丢失 0 次。`FinishViews` 额外拍摄晴、阴、雨、雪各清晨、正午、黄昏、夜场，共 16 种组合。
- `FinishBench` 在 RTX 5070 Laptop 上以 DX11 窗口运行，2560×1440，关闭垂直同步，限 60 FPS，URP MSAA 4。各机位预热 120 帧，随后记录 480 帧，约 8 秒。未做长时间压力测试或 DXR 性能验收。DX12 检查了移动镜头、角色轨迹与碰撞一致性。

| 角色机位 | 平均 FPS | P99 帧时 | 1% Low |
| --- | ---: | ---: | ---: |
| 直道移动 | 59.99 | 17.08 ms | 58.13 FPS |
| 一二弯环视 | 59.99 | 17.24 ms | 57.84 FPS |
| 内场游乐区草坪环视 | 59.99 | 17.11 ms | 58.19 FPS |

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

### 复测材质

此检查使用 OpenCV 和 NumPy。`Refine` 的镜头清单单独生成。先按上面的步骤构建 Player，使用全新标签运行。需要前后对照时保留两版分别输出的目录，名称可替换。相机位置、角度、天气或时段不匹配会中止生成对照页。

```powershell
& $py -B -X utf8 .\Tools\KawasakiSurfaceCheck.py "$qa\Refine" --plan
& .\Tools\KawasakiPlayer.ps1 -NoBuild -Surface -Tag SurfaceA
& $py -B -X utf8 .\Tools\KawasakiSurfaceCheck.py "$qa\Refine\SurfaceA"
& .\Tools\KawasakiPlayer.ps1 -NoBuild -Surface -Tag SurfaceB -Api 12
& $py -B -X utf8 .\Tools\KawasakiSurfaceCheck.py "$qa\Refine\SurfaceB"
```

本机此前已在 `Original` 留存重建初版的相同镜头。精修版两次输出为 `FixB` 和 `FixB12`。生成对照时使用 DX11 的两组截图。

```powershell
& $py -B -X utf8 .\Tools\KawasakiSurfaceReview.py "$qa\Refine\Original" "$qa\Refine\FixB" "$qa\Refine\川崎-闪烁与草地对照.html"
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

Blender 源场景保存在 `Kawasaki-QA\Kawasaki.blend`。保存重开前后分别导出并检查场景字节哈希。精修版 HNG2 共 104 个分区、1,085,556 个显示三角形、5,940 个地板三角形、518,746 个实体三角形、1,128 段栏顶。烘焙脚本核对索引、有限性、地板方向和退化碰撞面，另写出 4096 × 2560 的遮蔽与光照图。最终 `KawasakiGrounds.bytes` 的 SHA-256 为 `80ad53976867d923f323211207ed207c10706f6841d2f62eb9d3a9d7cb3c92f1`。

### 本机验收文件

`Kawasaki-QA` 中的 `Finish_laps.json`、`Finish_links.json`、`Finish*` 日志、逐步记录与精修实跑报告使用同一批次。精修实跑页含 339 张场景和实跑图、46 组同机位对照，合计 431 张 2560×1440 原图。对照两侧分别是通过 F8 切换的原生场景和川崎重建版。`Refine` 下的横移对照页单独比较两次川崎重建。

移动页面时保留各自的相对目录。`FinalViews` 与 `FinalPair` 是重建初版的图片目录联接，仍指向 `E:\UmaViewer-UnityCache\Kawasaki-93ba5d3-Captures`。工作树的 Unity `Library` 单独联接到 `E:\UmaViewer-UnityCache\Kawasaki-93ba5d3`，与其它赛场隔离。

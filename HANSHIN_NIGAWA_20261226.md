# 阪神競馬場 · 仁川至看台

2026-12-26 的本地增量。整合源工程 `D:\Projects\赛马娘\Hanshin-Integrated-Source`，从 `9a318d441e14003b4a8917ffe644acf54698b496` 建立 `feature/hanshin-nigawa-paddock`。Unity 2022.3.62f3c1，URP 14.0.12，Windows x64，Blender 5.2.6 LTS。原 Viewer 的未提交工作、上轮播放器和用户本地资源保留。没有上传。

## 打开与回退

- 从 `D:\Projects\赛马娘\启动阪神仁川.cmd` 直接到 10009。原有 `启动赛道浏览器.cmd` 和 `启动整合赛场DX12.cmd` 仍从 10001 进入。用场景中的赛道列表选择阪神，终点门可选草地大阪杯 2000 米。默认 DX11，另一入口为 DX12，F4 控制硬件光追。
- 新播放器在 `D:\Projects\赛马娘\CourseViewer-Integrated-HanshinFooting`。要回退可用两个带 `-20261226仁川升级前` 后缀的入口，目标为 `CourseViewer-Integrated-HanshinShadowFix`。各自使用自己的播放器目录。构建工程只负责生成程序，本机配置和已有角色资源不入库。
- 证据、原始数据和可编辑工程在 `D:\Projects\UmaViewer-AgentProjects\Hanshin-Fieldwork-20261226`。打开 `阪神实机导览.html` 看本地对照图与测线，并选择体型、步幅和方向对照 105 组斜向落脚结果。打开 `Hanshin-Field.blend` 看完整布局，`Hanshin-Nigawa.blend` 仅含本轮新增层和测线。Unity 实机场景为探索和角色碰撞的验收对象。

进入阪神后，在「自由探索」选择「仁川地下道」，向前穿过地道并上长梯，沿有顶连廊到转折处左转，穿过二层闸机到达遛马场。走环廊任一侧可到靠主楼的楼梯，向下到一层，向上可由餐饮柜台旁的独立楼梯进三层。向赛道一侧走中央入口，可接旧看台楼梯和终点直道。东侧设折返坡道。地图中未开放的工作门仍保留实体门墙。

| 操作 | 行为 |
| --- | --- |
| V / WASD / C | 第三人称切换、移动、环视 |
| Shift / R / Space | 原速度挡位、赛跑模式、跳跃 |
| B 或快速到达 | 原草地、砂地、内场、看台，加仁川地下道、二层正门、遛马观景廊、三层看台 |
| 0 / Shift+0 | 晴、阴、雨、雪及反向切换 |
| F1 / F10 / F8 | 阪神画质与时间面板、切换增强场景 |
| Alt / Esc | 临时或持续释放指针 |

## 哪些数据能用来定尺度

以 2025 年 3 月重开后的公共动线为目标，按 2026 年公开设施图复核。原赛场资产年代不确知，既有看台轮廓和跑道坐标是绑定基础。旧图只参考不变的结构类型。

| 区域 | JRA 一圈 | 直道 | 宽度 | 高差 | 本地辅助测线长度 | 测线高差 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A 草地内圈 | 1689.0 | 356.5 | 24–28 | 1.9 | 1687.935 | 1.894 |
| A 草地外圈 | 2089.0 | 473.6 | 24–29 | 2.4 | 2082.188 | 2.393 |
| 砂地 | 1517.6 | 352.7 | 22–25 | 1.6 | 1518.535 | 1.599 |

单位为米。官方表和内外分岔、终点起伏见 [JRA 赛道介绍](https://www.jra.go.jp/facilities/race/hanshin/course/index.html) 和 [宝塚記念](https://www.jra.go.jp/keiba/g1/takara.html)。另有 B 栏，直道和弯道位移会不同，见 [JRA 马场公告](https://www.jra.go.jp/keiba/baba/overview/2026_5_hanshin.html)。没有擅自对原栏、赛事起点或线路作统一缩放。

`Alignment.csv` 从原网格平面轮廓出发，按网格上的分岔点拆分草地两圈，再沿边缘向跑道内偏移 5 米，约每 2 米取样。高度由局部三角形内插，半径用前后 12 米的三点圆估算。所有测线点都落在相应赛道上。外圈长度较官方 A 参考少 6.812 米。测量基准和有效栏位未证实与 JRA 一致，距离零点仅为终点附近的投影，不能用于官方计时。原生草地整个网格高程跨度约 2.399 米，砂地约 1.600 米。直道抽面的全网格宽度含肩部，不能把它当成可用赛道净宽。

1. [JRA 改建公告](https://www.jra.go.jp/news/202502/021402.html)、[场区图](https://www.jra.go.jp/facilities/race/hanshin/rcmap/) 和 [楼层图](https://www.jra.go.jp/facilities/race/hanshin/rcmap/stand/pdf/stand.pdf?version=202611) 支持二层正门、一层中央通道、三层餐饮、看台后方遛马场和分层观赛关系。高层楼板和服务门保留，未逐室复原全部六层及地下一层。
2. [松田平田设计的建筑记录](https://www.mhs.co.jp/work/hanshin-racecourse/) 用于原看台体量与遛马区膜结构的关系。[JRA 到场路线](https://www.jra.go.jp/facilities/race/hanshin/access/pdf/map_hanshin.pdf)、[宝塚市现场记录](https://takarazuka-city.note.jp/n/n1352883510bf)、[重开后现场照片](https://tekutekubouya.blog.fc2.com/blog-entry-2027.html) 和 [较早的通道记录](https://ameblo.jp/pann-nyann/entry-12865924420.html) 用于识别入口、地下通道与引道形态。没有取得可测的 Google Earth、街景控制点或逐帧相机标定。地下道的 115 米覆顶段、站侧端墙、净高、架空连廊转折、柱距、升降坡、屏幕信息、辅助入口和柜台为按原场地拟合的设计值。入口止于站侧边界，未制作车站站台和未知地下工作区。
3. 周边以 OSM 轮廓及日本国土地理院的 DEM 为依据。既有模型坐标轴与地理坐标近似对齐，锚点约为北纬 34.78103、东经 135.36495，另有 130 和 26 米的平移，Unity 局部 X 向西、Z 向南。场内使用 U=(0.95246,0,−0.30465)，N=(0.30465,0,0.95246)。原生跑道和看台的相对位置优先。6,753 栋背景轮廓中 187 栋有高度或层数可参考，其余按占地估计，1,556 段道路、铁路与河道经过裁剪和简化，可能有断头、坡面接缝、宽度误差。远景不提供街道步行碰撞。高程取 z11 四块约 63 米间距的样本，向场内混合并让位给原地形。周边街区未做单体实测。
4. 本轮场地数据来自 © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)，[ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/)，经 Overpass 获取并加工。地理院地図・国土地理院「[標高タイル](https://maps.gsi.go.jp/development/demtile.html)」を加工して作成，[利用案内](https://maps.gsi.go.jp/help/use.html)。源数据、裁剪结果与重建代码留在本机。第三方数据、字体和原查看器各按原权利与条款使用。现场图只供参照，没有贴进模型。

## 制作、光照与碰撞

Blender 文件的 01 至 08 集合含新增实体和背景。09 是独立测线，10 是 Blender 内可隐藏的全场比例参考。10 中的跑道由边界和高度采样重新三角化，看台座位、栏和场中设施为尺度参照。10 不作为 Unity 第二份赛场载入。每个实体的材质种类和碰撞标记在导出时写入压缩网格，`Surface` 面属性 0 为显示、1 为支撑、2 为实体。默认单位为米。导出对垂直轴交换及三角形绕序作了处理。

运行时保留旧场的 66 组座区、3976 个座壳、484 级原踏步及原栏网。新增 74 个渲染块、893459 个三角形、400 个物理支撑三角形、77372 个实体三角形，65 块有距离限制。城市按空间分区，庭院用独立近景折叶，原草地、砂粒和树木继续沿用原来的可见块和预算机制。单个合并网格用顶点材质编号选择砂土、混凝土、铺砖、金属、玻璃、篷布等着色。城市体块、玻璃反射、远处道路、建筑表面和阴影仍有明显的实时渲染特征，未做到摄影测量级。

天气遮挡纹理 2048 × 1024，红通道储存顶面，其余通道表示三个光照方向的遮挡。包含原看台和 Unity 补建的 63 段延伸屋盖。粒子、衣物和铺地按位置判断遮雨雪，晴天与不同时段混合方向阴影。室内灯池为近似，仍可能在顶棚边界和细结构处漏光。未在全景中逐叶追踪光线，角色动态投影继续走已有实现。

碰撞仍由原隔离 PhysX 世界处理。楼梯向下先接受无阻挡的中心落脚，脚跟确实相交才保留前一级支撑。向上在实际碰撞位置复核前脚支撑、抬升净空和胶囊扫掠，不跨过立柱和赛道栏。最高单步仍为 24 厘米。建筑区减小最大步长并在边缘复核扫掠。贴墙持续前进时只对目标速度投影一次，实际位移受加速上限与第二道墙约束。起跳、离墙、松键或切换位置不积存额外速度。三层后廊局部楼板接至 8.308 米平台，原穿堂楼梯高段恢复底面碰撞。

## 实机证据与未通过的检查

测试依据保存在证据目录和播放器 `Views` 子目录，未对截图进行生成式处理。对同一条路线按脚底位置、步幅、体型、方向记录。测试时只调用用户电脑现有的角色与场景资源，关闭音频和缺失资源下载。

- `Atlas-first/FieldBefore/stride.csv` 给出了最初的对照。西侧旧楼梯 33/36，东侧 31/36，八次不通过均为下行。新版本两边各 36/36。旧窄梯的第一版测试终点碰到后墙，后改用随台阶偏移的中线，不能拿旧错误终点计算提升率。
- `Views/Field/stride.csv` 是四条旧路径、车站到跑道、折返坡道、三层连接、对侧楼梯、遛马场开放门九条路线。每条双向，三种体型 0.84、1.00、1.13 和六种步幅 0.0175 至 0.78 米。324 组无停滞、失去支撑或胶囊重叠。36 组平墙、凸柱、座壳、通道、闸机与栏杆单独记录在 `barriers.csv`。碰撞测试的目标包含应当拦住角色的实体。
- `releaseV2-field-11.log`、`releaseV2-field-12.log` 记录实机落点、朝向与移动程序。由仁川站侧经地下道、连廊、正门、观景廊、中央通道到跑道一侧，13 段总计约 647.59 米。逐段脚本重置朝向和起步状态，保持上一段足点接续，未靠传送跳过障碍。该长度含站侧与场内路线。它不能当作现实车站到正门的实测距离。
- `portal-field-11.log` 到 `releaseV2-field-11.log` 的斜擦通道墙面测试中，原先 120 帧步进 6 秒仅沿墙走出 5.81 米，调整后 15、30、60、120 帧均在时限内到达目标，沿墙约 9.6 至 9.7 米，垂直于墙面的位移仍受限。四档帧步进跑上、跑下、贴墙和正面制动共 16 组，属于确定性控制器测试。实际窗口帧率另测。
- `Views/Architecture/after-rails.csv` 有 1,594 个双向候选。可尝试的 1,336 个正面接触全部保留阻挡，1,324 个获准跨越，包括 8 次有扫掠证据的小缺口。对照上一轮 `CourseViewer-Integrated-HanshinSeamless` 的编号与方向，全部原成功样本保留。中途曾丢失 1024 号反向样本，已把小步长限制到看台和引道。12 个保守拒绝仍存在。
- `GridDelta.csv` 是同一 6,939 组原始网格短探针的差异。按可落地且行程与目标差不超过 2.5 厘米计，5,312 条持续可通过、8 条新增可通过、18 条新受阻、1,601 条两版均不通。这里也包含迎面撞墙和从设施内部出发的测试。新受阻中 17 处记录到看台背面、楼梯、观景廊、花坛和门厅实体。另一处是 U=62、N=217 的原始看台斜面，详见后面的专项复测。
- 调试记录按阶段保留。`final-run-live-11.log` 是修完沿墙速度后两个角色在两场共 12 次跨栏，`release-run-11.log` 是收尾几何的步态检查，`nigawa-shadow-11.log` 和 `nigawa-shadow-12.log` 为调整最后一轮发光阈值前的 540 帧普通和 270 帧 DXR 快检。各阶段日志文件名不可当作最终构建编号。末次构建及其后验证用 `releaseV2-*` 与 `entryV2-*`。`releaseV2-run-live-11.log` 对两场两名角色各跑三次跨栏，共 12 次成功，逐帧姿势与步态验收通过。`releaseV2-merged-11.log` 包含角色雨雪遮色、静止淋湿与跨场天气切换。`releaseV2-dxr-12.log` 确认硬件路径和 64 帧摄影采样，`releaseV2-dxr-11.log` 检查光栅回退。早期 `shipped-*` 和 `entry-*` 为修复斜向转角前的仁川版。未遍历所有服装或其他场次。
- `reopen.json` 在 Blender 重开全部 74 个运行时对象后统计，没有面积低于 1e-9 平方米的三角形。四个抽查组件的 Blender 通用拓扑验收仍标红。除了材料接触，端盖、同材质重叠与背靠背内面仍在。经独立同向法线、投影相交面积检查，01–04 组内不同材质重叠对从 10,765 降至 0，尚有 2,924 对同材质接头，见 `Planar-initial.csv` 和 `Planar.csv`。独立检查只比较同一分块内同向、平面距离小于 0.08 毫米、投影面积超过 0.00001 平方米的三角对，不能证明不存在所有重面或漏光。重开总图再按同名文件导出，资产 SHA-256 一致，见 `roundtrip.log`。
- 地形检查对场地三类面的全部相交网格单元施加至少 33 厘米的下界间隔。此前三个区域中有 23 个跑道草地抽样点过近，修后 2,893 个草地、629 个砂地、8,694 个原地面抽样点均在新背景面上方。此结果不涵盖全部路面设施的几何交接。
- 远端城市只是背景，庭院、膜屋顶及内室仍需更多近景资料。通道净空和现场标志未作现场实测。后续优先核对原看台斜面底部和楼板的实际边界，补全分层动线与建筑内侧，再按真实路网补周边街区转折、遮挡和桥梁。近景植被和浅色墙面反射仍可辨认程序化特征。

### 沿弧形台阶斜走的专项复测

首轮 324 条路线和实体接触均通过后，短网格中两条没有直接墙面碰撞的差异引出了额外检查。在 `HanshinArchitectureAudit.cs` 的 `after-local-steps.csv` 中，同一条指令连续重放至到达或连续三次没有有效进展。三种体型 × 七种外部步幅，包括一次 3 米的压力输入，分别检查四条弧形台阶路径和一处原看台斜面。测试保持起始位置和方向固定，要求前进误差与侧向偏移都小于 3 毫米，同时排除胶囊重叠。该容差用于重复测试，不表示现场建模精度。

| 重放记录 | 遛马场到达且方向符合 | 最大横向偏移 |
| --- | ---: | ---: |
| `StepReplay.csv` 原先只检查前后脚 | 36 / 84 | 1.1248 米 |
| `angle1.csv` 对斜向上行按胶囊接触点复核 | 74 / 84 | 0.0001 米 |
| `StepResolved.csv` 下行时复核整个脚底圆周 | 84 / 84 | 0.0001 米 |

斜向上行在原中心射线找不到合理踏面时，检查胶囊碰撞点里侧的实际高度，要求与接触点同高并保留净空与扫掠。下行只有在低处落脚会碰到上级边缘且高位胶囊本身无重叠时，才每隔 30° 复核半径内是否仍有同高踏面。直行下楼优先释放脚跟。所有额外采样都仅用于阪神。

其余 21 组从 U=62、N=217 向看台斜面前进。原始 `base04` 三角面复核和 Unity 支撑查询均显示，停止后前探 5 厘米时支撑比脚底高约 27.8 厘米。21 组均在 24 厘米单步限制下停住。原路径深入看台斜面下方，既有模型的可见体积与真实行走边界仍需确认。本轮保留此限制，未建立抬高的隐形通路。

## 正式播放器交付验证

三个入口均直接调用脚本实测。2026-12-26 留存的 `entryV2-native-11.log` 和 `entryV2-native-12.log` 核实图形接口、从札幌经原选择器进入阪神与切回，`entryV2-hanshin-11.log` 核实直达阪神。三份日志的失败数均为 0。用时以单机、当前资源和驱动为准。

真实窗口以 DX11 在 RTX 5070 Laptop GPU、1440 × 810、晴天、目标 60 FPS、垂直同步关闭下运行。进程启动前 GPU 使用率 4%，显存已用 2184 MiB。Unity 常规抗锯齿初值 8，URP 实际初值 MSAA ×4。表中使用 URP 初值。每处预热 1.5 秒、记录 4.5 秒，在采样区间外截屏。每个样本都有主相机渲染回调。未更改用户默认设置。

| 位置与动作 | 帧数 | 平均 FPS | 最慢 1% FPS | P95 毫秒 | P99 毫秒 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 看台平台 | 270 | 59.88 | 36.21 | 16.671 | 16.827 |
| 看台转向 | 270 | 59.99 | 59.44 | 16.671 | 16.744 |
| 看台跑动 | 270 | 59.99 | 59.12 | 16.672 | 16.815 |
| 草地跟拍 | 270 | 59.99 | 59.60 | 16.670 | 16.770 |
| 草地环绕 | 270 | 59.99 | 59.15 | 16.670 | 16.731 |
| 遛马场观景廊 | 270 | 59.99 | 59.03 | 16.672 | 16.805 |
| 二层正门 | 270 | 59.97 | 58.13 | 16.674 | 16.840 |

`releaseV2-perf-11.log`、`performance-v2-load.txt` 及 `Views/RealtimePerf/current-1440x810.csv` 保存原始证据。最慢 1% 按最慢帧的平均时间换算 FPS，帧数向下取整，本轮每处仅两帧。本轮最慢 1% 的低点出现在看台平台。早一版同条件下观景廊出现过短时抖动，最慢 1% 为 30.18 FPS，见 `shipped-perf-11.log`。另测 MSAA ×8 时看台转向和草地跟拍分别为 60.00、60.00 FPS，×2 为 59.98、59.99 FPS。受 60 FPS 目标和采样时长限制，不能据此估计显卡上限、4K、DXR 或雨雪长跑的稳定性。

`CompareFooting.py` 校验正式版两套接口各 324 次路径与 36 次实体接触、旧栏杆编号和几何统计，写入 `SummaryFooting.txt` 和 `GridDelta.csv`。其中 `maxRise` 指一次外部位移调用前后的累计高度差。0.78 米的长步会拆成多个较短子步，覆盖不止一级台阶，单次调用最高累计 0.5068 米。角色仍按逐级支撑判定。

## 技术与许可调查

以兼容当前工程和保留原控制器为准。未搬入需要重配项目或更换管线的包。未下载外部游戏素材。

| 项目 | 许可与取舍 |
| --- | --- |
| [OpenKCC 接触与台阶实现](https://github.com/nicholas-maltbie/OpenKCC/blob/a1a30ed7f7722ea82a1df6bd01849e0bfde6abf4/Packages/com.nickmaltbie.openkcc/OpenKCC/Utils/KCCUtils.cs) | MIT，1.5 系列，Unity 下限 2019.4，涉及 Input System 和自有运动管理。参考沿面速度投影、步进条件与[场景测试](https://github.com/nicholas-maltbie/OpenKCC/blob/a1a30ed7f7722ea82a1df6bd01849e0bfde6abf4/Packages/com.nickmaltbie.openkcc/Tests/PlayMode/Utils/KCCUtilsScenarioTests.cs)，保留现有输入、跳跃、动作和独立物理场景。 |
| [Unity Graphics 2022.3](https://github.com/Unity-Technologies/Graphics/tree/2022.3/staging/Packages/com.unity.render-pipelines.universal) | Unity Companion License，核对 BRDF、Lighting、屏幕空间遮挡通道。使用工程自带 URP 深度和材质管线，局部接触暗部和遮雨逻辑为本项目实现。 |
| [Unity Grass Instancer 分块](https://github.com/MangoButtermilch/Unity-Grass-Instancer/blob/main/3.%20Frustum%20Culling%20%2B%20Chunking/GrassInstancerIndirect.cs) | MIT，作者测试过 2022.3 和 URP 14。其 Terrain、计算缓冲和关闭 SRP Batcher 的整体接法与当前场地不合，沿用原自然系统和空间分块。 |
| [UnityMeshSimplifier](https://github.com/Whinarn/UnityMeshSimplifier) | MIT，3.1.1 清单下限 Unity 2018.1。边折叠可能改变楼板开口、导向字体和踏步接缝，未对碰撞源简化。 |
| [glTFast](https://github.com/atteneder/glTFast) / [PLATEAU SDK](https://github.com/Project-PLATEAU/PLATEAU-SDK-for-Unity) | 所查版本 6.20.0 的 Apache-2.0 包和 4.3 的 MIT 包分别面向 Unity 6000.0 和 6000.3，当前工程保留 2022.3，不引入上述版本。 |
| [BlenderGIS](https://github.com/domlysz/BlenderGIS) | GPL-3.0，考察地图坐标处理，未打包插件。独立按国土地理院规范解码高程。 |
| [Shapely](https://github.com/shapely/shapely/blob/2.1.2/shapely/constructive.py) | BSD-3-Clause，直接使用本机 2.1.2 和 GEOS 3.13.1 做轮廓运算、空间索引、相交及约束三角化。用于离线数据制作，与 Unity 渲染管线无二进制依赖。 |

## 复现

工程根为工作目录。先运行原本地播放器的 `-course 10009 -hanshin-refine-survey` 生成 `Views\Refinement`，或沿用本轮保留的测量数据。`$qa` 是证据目录，`$player` 为该版本目录，`$blender` 和 `$python` 指向 Blender 5.2 LTS 及装有 NumPy、SciPy、Shapely、Numba、Requests 和 Pillow 的本机 Python。首次生成用 `HanshinGeodata.py`，同名缓存存在时使用离线数据。

```powershell
& $python Tools\HanshinGeodata.py $qa
& $python Tools\HanshinSurvey.py $qa "$player\Views\Refinement"
& $python Tools\HanshinContext.py $qa "$player\Views\Refinement"
& $blender -b --factory-startup --python-exit-code 5 --python Tools\HanshinBlender.py -- "$qa\Field.json" "$qa\Hanshin-Nigawa.blend" "Assets\Resources\HanshinNigawa.bytes"
& $blender -b --factory-startup "$qa\Hanshin-Nigawa.blend" --python-exit-code 5 --python Tools\HanshinLayout.py -- "$qa\Context.json" "$qa\Hanshin-Field.blend" "$qa\Blender-Layout.png"
& $python Tools\HanshinCanopy.py "$player\Views\Refinement" Assets\Resources
& $python Tools\HanshinMeshQA.py Assets\Resources\HanshinNigawa.bytes "$qa\Planar.csv"
```

修改已有 Blender 场地请先另存，再对编辑后的文件运行 `HanshinBlender.py`，参数末尾增加 `--export`。不要用全量生成覆盖手工编辑。将编辑放在带 Hanshin 导出属性的集合对象，并保留 Surface、Distance 和颜色材质元数据，再重新烘焙遮挡。字体取本机 Windows Yu Gothic Bold 与 Arial Bold 后转换为几何，无运行时字体依赖。当前构建目标已经投入使用。下一次开发时请将构建脚本和验证脚本的输出同时改为新的播放器目录，保留可启动旧版。运行 `HanshinIntegratedBuild.Windows` 构建，或在本机工程使用 `& "$qa\Verify.ps1" -Pass audit -Checks @('field:11','architecture:11','seams:11','merged:11:-face-weather-check','studio:11','dxr:12')`。验证只在自己的独立播放器目录进行。完成后可运行 `& $python Tools\HanshinTour.py $qa $player` 更新导览。早期对照图保留在本地证据目录。正式版两套图形接口分别使用 `Views/Field` 和 `FieldDX12v2/Field` 作为对照。重做多接口验收时，务必在下一次运行前为同名输出保留独立副本。

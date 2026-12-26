# 京都竞马场　淀　10008

本分支在东京、阪神整合版的 `93ba5d3` 上开发，采用改建后的 2025 年秋京都 A 道。供现有 UmaViewer 本地资源配置使用。游戏数据、人物和配置不随分支分发。

## 本机入口

- 双击 [启动京都10008.cmd](../启动京都10008.cmd)，加载 `CourseViewer-Kyoto/UmaViewer.exe`，默认 DX12、窗口 2560 × 1440。普通启动脚本仍指向原整合版。
- 选角后按 V 探索。使用原有移动、加减速、R 跑动和跳跃操作。B 循环 30 个位置，可在探索面板翻页。推荐淀站 → 车站门 → 站桥 → 两层连廊 → 亮相圈 → 终点侧座席。从楼梯可连续换层。
- 走动时按 F9 切换草地内圈、外圈、砂地训练箭头和关闭。首次进入关闭，退出探索即隐藏。箭头仅提示路线，不切栏位、不转向、不修改里程。请选择匹配的起点和圈别。退出探索后 F9 仍切换相机。F8 可在本地原景和重建场景间切换。Y 切天气，T 切时段。
- 工作树 `D:\Projects\赛马娘\Kyoto-Integrated-Source`。本次建模、测量与实机证据放在 `D:\Projects\UmaViewer-AgentProjects\Kyoto-20261226`。打开 `Review.html` 查轨迹和截图，`Yodo.blend` 可在 Blender 5.2 LTS 中编辑。Blender 文件只保留新增几何和中性测量参照，原有草地、砂地等在 Unity 加载时对齐。Unity 的天气、材质和动态显示效果以 Player 为准。
- 保留 `Survey`、`Switches`、`Track`、`Geodata`、`Stand`、`Gate`、`Horse`、`Park`、`Plaza` 和 `profile.json`。Unity 的 `Library` 是 E 盘上本分支专用的本地可重建缓存。初期中间截图由 `intermediate-storage.csv` 索引，完整交付截图在 D 盘 `Final2K`。

## 基准与取舍

[JRA 的场内导览](https://www.jra.go.jp/facilities/race/kyoto/rcmap/)、[赛道资料](https://www.jra.go.jp/facilities/race/kyoto/course/)、[2025 秋的栏位及养护](https://www.jra.go.jp/keiba/baba/overview/2025_3-4_kyoto.html)与[2025 首场资料](https://www.jra.go.jp/keiba/baba/overview/2025_1_kyoto.html)用于区分比赛时期。形态和尺度由[安井建筑](https://www.yasui-archi.co.jp/design-dialogue/design33/)、[大林组](https://www.obayashi.co.jp/thinking/detail/project78.html)、[清水建设](https://www.shimz.co.jp/works/jp_lei_202303_kyotokeiba.html)公开记录互证。官方不同表格中的外圈长度有出入，取赛道页和年初资料一致的 1894.3 米。场地围绕终点和原生地表对齐，模型与现实存在局部偏差。

| 区域 | 已做 | 仍有的偏差及限制 |
| --- | --- | --- |
| [赛道与林带](KYOTO_TRACK.md) | 保留原跑面起伏、淀之坂、内外弯与发闸位置，适配活动栏、可见栏杆碰撞、草面修剪和砂地细纹，扩充外围林带 | 模型栏杆中轴向外一米测线相对公称值，内圈 +0.380、外圈 −2.657、砂地 −8.426 米。训练线另行拟合偏移，结果不能用作测绘精度。335 株新增树木中有 289 株为推定布点 |
| [两座看台与亮相圈](KYOTO_STAND.md) | 终点侧 1–4F，车站侧 1–7F 重点公共空间及部分包间，二、三层连接，坡道、梯道、电梯厅与 9,355 张模型阶梯椅。椭圆亮相圈取 140 米中线，另做二层环廊 | 3,329 张车站侧开放席为排布估计。电梯、售票机和扶梯未做运行模拟。终点侧高区、后勤地下室、机房内部未开放。亮相圈观众实跑距离包含进出段 |
| [弁天池与内场](KYOTO_PARK.md) | 环池步线、弁天岛、喷泉、固定障碍 1–8、9 号土坡、两条地道的 4 个出入口 | 根据原地面坡道推算地下走向和净高，实际用途未核实。岛通过独立定位点进入。土坡位置为推定，未常置直道临时障碍或模拟完整障碍赛规则 |
| 淀站与站前 | 依据[京阪淀站](https://www.keihan.co.jp/traffic/station/120/info.html)、[京都车站门](https://www.okumuragumi.co.jp/works/detail_kyotokeiba_stationgate.html)和 OSM 道路 318892773 连接桥面、门厅、阶梯和轨道高架 | 实跑约 481 米包括看台接入段。柱距、门宽、连廊接缝和室内细节为推定，站台只作环境展示 |
| 公园及画面远景 | 按 [2025 年 10 月重新开放的公园](https://www.jra.go.jp/news/202509/092701.html)建阳光广场与木构休憩区。地方建筑轮廓、道路、水系、山地为简化背景 | 不同时点的公共地图仅用于环境参照。庭园铺地、木构尺度、绿植分布、建筑高度和屋顶按公开资料和程序推定，周边城区不在步行验收范围 |
| 大屏与气候 | 64 × 10.8 米主屏、22 米宽副屏，接入计时、里程与天气。4096 × 2560 顶盖图用于遮雨、局部照明、投影与角色面光。按屏幕实际位置、廊道朝向、洞口覆盖计算夜间发光 | 副屏尺寸和字体排布为估计。本地计时内容无赛事信号。室内光池、降水遮蔽与反射为实时近似，36 盏 Blender 区域灯仅用于创作端 |

地理数据使用 [© OpenStreetMap contributors，ODbL 1.0](https://www.openstreetmap.org/copyright) 及[日本国土地理院标高瓦片](https://maps.gsi.go.jp/development/demtile.html)。处理方式见 `Tools/KyotoGeodata.py` 与 `Tools/KyotoDistrict.py`。构建目录附 [数据说明](KYOTO_GEODATA.txt) 和单独的 `Kyoto-Geodata/district.json`，保留 OSM 编号及衍生轮廓。公开地图没有提供所有建筑内部或精确施工图。

## 工程与重建

Unity 2022.3.62f3c1，URP 14.0.12，Windows x64。仓库原来的 Unity 版本标记和包源保留。图形 API 构建阶段临时指定 DX11 与 DX12，退出时恢复。已提交的 HNG2、KYT1、导向与顶盖文件可直接构建，平时不用重新测量或烘焙。

1. 在独立工作树中准备本机资源配置。用 `Tools/KyotoPlayer.ps1 -Qa $qa -BuildOnly` 构建，已有客户端配置优先。脚本仅在缺少配置时尝试从同级 `CourseViewer-Integrated-InfieldLinks` 或 `-ProfileDirectory` 指定位置复制两份本机配置。不要将配置或游戏资产加入 Git。
2. 修改几何时先复用测量目录副本。如本地游戏资源变化，先在新的空白 QA 目录运行 `-Test '-kyoto-survey'` 及 `-Test '-kyoto-survey -kyoto-switches'` 两次，取不同的 Tag。资源签名不匹配时重新审核终点、坡面、洞口原面和看台边界，不能沿用旧裁切编号。
3. 本地 Python 环境需要 NumPy、SciPy、Shapely 2、Numba、Pillow 和 requests。地形数据默认从留存目录读取。需要更新时用 `Tools/KyotoGeodata.py "$qa\Geodata"` 获取公开地图，然后复核地理坐标配准。使用 Windows 字体 Yu Gothic Bold、Arial Bold。
4. 以下命令按依赖顺序在工作树根目录执行。将 `$qa` 指向测量副本，`$py`、`$bl` 指向本地解释器和 Blender。首次需要保留完整的 `Survey`、`Switches`、`Geodata` 缓存。修改源生成脚本会替换该工作树下的二进制资源。

~~~powershell
foreach ($name in 'KyotoTrackSurvey','KyotoTrackChecks','KyotoTrackTraining','KyotoParkSurvey','KyotoCrossing','KyotoDistrict','KyotoGroves') {
    & $py -B ".\Tools\$name.py" $qa
    if ($LASTEXITCODE) { throw $name }
}
& $py -B Tools\KyotoTrackChecks.py $qa --groves
& .\Tools\KyotoVisionAtlas.ps1 -Field "$qa\Track\routes.csv"
& $bl -b --factory-startup --python-exit-code 5 --python Tools/KyotoBlender.py -- $qa "$qa\Yodo.blend" "$PWD\Assets\Resources\KyotoYodo.bytes"
if ($LASTEXITCODE) { throw 'Yodo export failed' }
& $py -B Tools\KyotoBake.py $qa
~~~

场地按米建模。重新打开保存的 Blender 文件后导出 385 组、2,838,312 个绘制三角形，155,879 个地面三角形及 954,676 个实体碰撞三角形。数字包含远近层级，不代表单帧绘制量。仅替换已识别的原场景组件，5 组局部删面先检查来源。保留原生起跑闸和栏杆切换，以当前可见几何构建独立物理场景，离场还原。

## 复测流程

在有测量输入的目录中选用新的测试名字。以下命令使用 PowerShell 7，示例为独立复测目录中的命名。内置检查仅在指定命令行参数后执行，不会自动进入日常使用流程。先确认没有其他对话同时运行独立客户端的性能测试。

~~~powershell
$check = '.\Tools\KyotoPlayer.ps1'
& $check -Qa $qa -Tag Final2K
foreach ($pass in @(@('BackJump',180),@('SkewPlus',9),@('SkewMinus',-9))) {
    & $check -Qa $qa -NoBuild -Tag $pass[0] -Test "-kyoto-check -only jump -approach-deg $($pass[1]) -motion-only"
}
& $check -Qa $qa -NoBuild -Tag SelectorDX12 -Test '-kyoto-check -test-select'
& $check -Qa $qa -NoBuild -Tag PerfDX12 -Window -Test '-kyoto-check -kyoto-perf'
$skill = Join-Path (Split-Path -Parent $PWD.Path) 'skills\umaviewer-racecourse'
& $py -B "$skill\scripts\audit_laps.py" "$qa\profile.json" "$qa\Final2K\avatar.csv" | Set-Content "$qa\Final2K\laps.json" -Encoding utf8NoBOM
& $py -B Tools\KyotoTrackChecks.py $qa Final2K
& $py -B Tools\KyotoTrackGroves.py $qa Final2K
& $py -B Tools\KyotoReview.py $qa
~~~

整圈使用技能的闭环审计。其余路线保留实际世界坐标、逐步净空、目标段和反向记录，由 `KyotoReview.py` 读取输入路线独立复算。它检查段序、步长、支撑、身体、头部、跟随相机、路径长度及终点。障碍独立复核地面接触、跨越、落地和原始飞行记录。报告还要求四种天气的室内外面光、30 个落点、2K 图片尺寸和夜间两块屏幕的亮度采样通过。

## 最终角色验收

本机构建日志 `Improved-build.log`，Unity Player 的 `Final2K-12.log`、`Final2K/acceptance.json`、`routes.csv`、`avatar.csv` 与轨迹页属于同一构建。以已有可动画角色 Chara_1001_00 驱动原探索控制器，逐段输入方向和变速，步长为 1/60 秒。每条起点单独放置，路线中间没有传送。它是自动化角色实跑，不能代表每个观众席位、任意机位和所有角色体型均已测试。

- DX12、2560 × 1440。73 条记录、4,149 段、429,364 个脚点，水平累计约 25.864 公里，包含回程与重复测线。全部跑到终点，最大终点差 0.0549 米，逐样本落地支撑、身体、头部和跟随镜头无失败。231 张 JPG 均为 2560 × 1440。
- 草地内、草地外、砂地分别跑过常速近栏、快速近栏和训练线，合计九圈。另测七条起跑支线、1,352.58 米内场环线、三片林带的正反方向、两组地下通道正反方向以及看台、连廊、车站和亮相圈。起跑支线覆盖到接入主跑道，各标称赛程未逐场跑完。
- 亮相圈二层入口旧唇边卡脚，修正后 72 段全部通过。9 号土坡下旧地面误吸附已修正，能从两个方向跳上台面再落回草地。1 到 8 号分别正向、反向、左右 9° 测试无跳阻挡与主动腾越。几何探针另测 103 条阶梯走道。未将几何检查计入角色里程。
- 30 个定位点、晴阴雨雪、F8 和阪神、东京、札幌切换回京都均验证通过。雨天室外面光系数 0.7200，三个有顶点均为 0.9608。夜景另复查主副两屏、站桥、两座看台、地道洞口和夜间墙面过渡。初版主屏随室外环境过暗，已按实际显示平面保留发光。
- 本机 RTX 5070 Laptop，DX12 隐藏窗口、60 帧上限、URP 4×。角色在内圈跑动，另四处旋转视角。每处先热身 120 帧，随后采 480 帧，合计 2,400 帧。中位数 16.670 ms，P95 为 16.978 ms。帧时间仅代表本机、当前配置和该组视角，未测无限帧率或多人比赛。

## GitHub 兼容性核对

沿用项目已有 HNG2、Unity 原生赛场选择器和角色控制器。以下是开发各阶段的复用决策，其他候选项目见各模块说明。这一分支未新增包、外部网格或远程运行时依赖。

- [Path Creator](https://github.com/SebLague/Path-Creator) 为 MIT，项目样例基于 Unity 2021。可作为曲线工具，原生栏杆与洞口的逐顶点匹配更适合现有测线。采用本地曲线与分段插值。
- [NoiseShader](https://github.com/keijiro/NoiseShader) 的 3.0.1 适配 Unity 2022.3，MIT。复用现有 HLSL 噪声和时间参数。[SingleBloomURP](https://github.com/whitecostume/SingleBloomURP) 为 MIT，工程为 2021.3.28f1。对两块 LED 屏在现有气候着色器按平面恢复亮度，无需额外后处理。另一项 [FFTConvolutionBloom](https://github.com/AKGWSB/FFTConvolutionBloom) 的项目为 2021.2.7f1c1，未能确认授权，没有引入。
- [Cesium for Unity](https://github.com/CesiumGS/cesium-unity) 1.27.0 为 Apache 2.0，兼容 Unity 2022.3。这里用公开数据离线配准和轻量化网格，运行时不接外部地球服务。
- [ProBuilder](https://github.com/Unity-Technologies/com.unity.probuilder) 6.1.4、[CharacterControllerSamples](https://github.com/Unity-Technologies/CharacterControllerSamples) Basic、[性能测试包](https://github.com/needle-mirror/com.unity.test-framework.performance) 3.7.0 的所查版本面向 Unity 6。后两项使用 Unity Companion License。保留 Blender 5.2 和现有 2022.3 角色、碰撞及性能记录流程。

## 与其他赛场分支合并

分支为 `feature/kyoto`。没有合并、变基、推送或覆盖公共入口。Kyoto 开头的脚本、着色器、资源、对应 .meta、`KStandAudit.py` 和本目录的京都文档可以一起带入。请在合并后的客户端重建及验证下列交点。

| 公共文件 | 合并要点 |
| --- | --- |
| CourseScene、CoursePanel、HanshinCourse、HanshinCommonExplore、SapporoExplore、SapporoExplorePanel | ID 10008 的增强开关和 30 个位置独立保留。按 ID 合并选择器、选角栏、切换、F8 还原、步行点分页及 F9。仅京都处于探索时占用 F9。自检参数独立使用 `-kyoto-*` 前缀 |
| HanshinDetail、HanshinNigawa、HanshinVision、HanshinClimate | 按当前 ID 建立和释放实例。保留京都恢复原生网格及活动栏逻辑。起跑切换先调整活动栏，再创建物理场景。处理其他分支时不要整段替换公共初始化 |
| HanshinWalkSurface、SapporoWalkSurface | 保留 Kyoto 专用可见面、独立物理场景与 `yodoTable` 条件。9 号土坡使用上层落点避免落入下层地面。其他场地不启用该处理 |
| HanshinCanopy.hlsl、HanshinArchitecture.shader、HanshinClimate.shader | 当前 `_FieldActive` 的 1 为阪神，2 为东京布局，3 为京都。保留京都的顶盖坐标、四个洞口平面和两块大屏。若另一个分支也使用 3 或更高值，将京都的阈值分支及赋值一起改为互斥 ID，检查其余分支是否仍共享 2 的坐标 |

合并后需要再次确认 F8 前后可见组件与碰撞一致、活动栏按圈别切换、跨场切换后能重新进探索、雨雪遮蔽和屏幕夜间发光。源文件 `Assets/Resources/KyotoYodo.bytes` 是约 65 MB 的压缩网格文件，构建时需保留完整内容。

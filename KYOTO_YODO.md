# 京都竞马场　淀　10008

本分支在东京、阪神整合版的 `93ba5d3` 上开发，采用改建后的 2025 年秋京都 A 道。供现有 UmaViewer 本地资源配置使用。游戏数据、人物和配置不随分支分发。

## 本机入口

- 双击 [启动京都10008.cmd](../启动京都10008.cmd)，加载 `CourseViewer-Kyoto/UmaViewer.exe`，默认 DX12、窗口 2560 × 1440。普通启动脚本仍指向原整合版。上版完整客户端保存在 `D:\Projects\赛马娘\CourseViewer-Kyoto-e34fa6c`，原版配置随目录保留。
- 选角后按 V 探索。使用原有移动、加减速、R 跑动和跳跃操作。B 循环 30 个位置，可在探索面板翻页。推荐淀站 → 车站门 → 站桥 → 两层连廊 → 亮相圈 → 终点侧座席。从楼梯可连续换层。
- 走动时按 F9 切换草地内圈、外圈、砂地训练箭头和关闭。首次进入关闭，退出探索即隐藏。箭头仅提示路线，不切栏位、不转向、不修改里程。请选择匹配的起点和圈别。退出探索后 F9 仍切换相机。F8 可在本地原景和重建场景间切换。Y 切天气，T 切时段。
- 工作树 `D:\Projects\赛马娘\Kyoto-Integrated-Source`。本次建模、测量与实机证据放在 `D:\Projects\赛马娘\Kyoto-Surface-QA-1227`。打开 `Review.html` 查轨迹和截图，`Yodo.blend` 可在 Blender 5.2 LTS 中编辑。Blender 文件只保留新增几何和中性测量参照，原有草地、砂地等在 Unity 加载时对齐。Unity 的天气、材质和动态显示效果以 Player 为准。
- 保留 `Survey`、`Switches`、`Track`、`Geodata`、`Stand`、`Gate`、`Horse`、`Park`、`Plaza` 和 `profile.json`。Unity 的 `Library` 是 E 盘上本分支专用的本地可重建缓存。`Baseline/Original` 保留同一机位的修订前画面，`Final2K` 保存本次验收。本次还要保留 `Apron`、`Hedges`、`Rails`、`Ground` 和旧版 `BeforeSurface` 等对照输入。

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

## 场地、植被和低栏修订

以用户提供的 11 张实机截图、当前 10008 的地形、护栏断面和改建后的看台轮廓配准。方位、照片与统计文件使用同一份本地模型坐标。全场保持米制比例，测量来自当前模型，不能充作真场施工数据。

| 部位 | 实施与依据 |
| --- | --- |
| 胜马道及赛道 | 据原始三角形恢复 542 个梁面、76 根柱。新看台前的旧北延段以封口收尾。按实测轴线安放 1,431 个托臂、2,534 个销，保留 3.52 米服务口和各栏位切换。 |
| 植被 | 从 288 处单片标记去掉 11 处看台内重叠，余下 277 处加上 265 株圆灌、53 段绿篱和 28 处花带，构成 623 个闭合体。40 株为保留路宽平移，中位 0.57 米，最大约 2.10 米。株形、叶色、近枝密度和具体种类属于推定。按区片显示，106 米及 42 米两级枝叶细节不承担角色碰撞。 |
| 弁天池及三号障碍 | 依据实测侧面补齐半开放的斜绿篱，字牌面前不种枝芽。薄层叶片使用折叶法线、局部明暗及色调贴图，树冠与碰撞共用永久外壳。 |
| 看台 | 清除 base04 的 3420 到 3596 号旧看台残面，补齐两端的柱、玻璃侧屏、板边、底面、短坡和排水收口。新增窗格、侧柱、檐条依据既有开间推定。看台前缘和车站侧两道铺带原高出约 18 和 25 毫米，已用实测标高对接短缓坡。 |
| 地面与光照 | 保留客户端的原生漫反射图集与标志，仅在京都增强模式替换六个底层网格的材质。按保留构件和新模型重算 4096 × 2560 的顶盖及三个时段遮挡，叠加叶层局部遮蔽、草地微法线、铺装和砂砾粗糙度。属于实时光照近似，未做离线路径追踪全局光照。 |
| 跳跃 | 497 个不高于 1.28 米的低矮实体与 126 个高实体分层。前进加空格时，只有检测到低栏或低灌木才预判腾越，连续检查鞋底、全身、地面和落区。有足够落脚空间才通过，空格单按保留原地跳。高篱保持阻挡。 |

## 通廊与场地材质复查

- 玻璃单独在气候合成之后、降水之前绘制。按视角、天空、灯带位置和时段估计反射强度，保留实心窗框与两排陶瓷防撞点。窗体缩入框料，门洞保持空净。反射是天空采样和灯具投影，无法反映每一位走动的角色。
- 加高铺带两侧约一米的局部坡面，统一走面与绘制面的顶点。重做竖井、门柱、吊杆、幕墙和檐口收边。旧版公共楼板可检出约 1,204 平方米向上三角面成对重合，重算后原始合计 0.009514 平方米。对同层截面单独检查，残余细条均容不下半径 0.05 毫米的圆。上述是三角形相交统计，并非实际总建筑面积。
- 砖缝按投影范围积算覆盖率，地砖配色在接缝处平滑衔接。砂地与草地用方向导数过滤微法线与细纹。立体砂砾按画面分辨率和镜头焦距渐隐，让过滤后的砂面接管远景。高低绿篱使用双层枝叶、折叶法线与三向投影，近处细枝会擦过碰撞壳边缘，碰撞沿实体外形计算。
- 独立生成 3,072 × 1,536 天空遮挡与地面漫反射数据，另存同尺寸地表颜色与高度，合并在一张线性纹理中。每格 0.375 米，16 个方位各 16 个距离样本，再按天气与时段调整。该算法估计开放地表与枝叶的一次漫反射，不能代替室内多次反弹或实时路径追踪。4096 × 2560 顶盖数据仍单独控制遮雨、投影和角色面光。
- 场地实跑与画面逐帧对照单独记录。沿玻璃通廊、砂地直道与草地各平移 14 帧，每帧 13.7 厘米。前两处平地各取 669,175 个同一地面点的亮度差，结果包含插值、JPEG 量化、粒石视差和材质对比的影响。草叶有风摆，保留人工逐帧对照。视角与时段未穷举。

## 工程与重建

Unity 2022.3.62f3c1，URP 14.0.12，Windows x64。仓库原来的 Unity 版本标记和包源保留。图形 API 构建阶段临时指定 DX11 与 DX12，退出时恢复。已提交的 HNG2、KYT1、导向与顶盖文件可直接构建，平时不用重新测量或烘焙。

1. 在独立工作树中准备本机资源配置。添加 `-Field` 可在同级临时目录 `CourseViewer-Kyoto-Field` 验收，保留当前启动目录。使用此选项构建后，复测时也带上 `-Field`。用 `Tools/KyotoPlayer.ps1 -Qa $qa -BuildOnly` 构建，已有客户端配置优先。脚本仅在缺少配置时尝试从同级 `CourseViewer-Integrated-InfieldLinks` 或 `-ProfileDirectory` 指定位置复制两份本机配置。不要将配置或游戏资产加入 Git。
2. 修改几何时先复用测量目录副本。如本地游戏资源变化，先在新的空白 QA 目录运行 `-Test '-kyoto-survey'` 及 `-Test '-kyoto-survey -kyoto-switches'` 两次，取不同的 Tag。资源签名不匹配时重新审核终点、坡面、洞口原面和看台边界，不能沿用旧裁切编号。
3. 本地 Python 环境需要 NumPy、SciPy、Shapely 2、Numba、Pillow 和 requests。地形数据默认从留存目录读取。需要更新时用 `Tools/KyotoGeodata.py "$qa\Geodata"` 获取公开地图，然后复核地理坐标配准。使用 Windows 字体 Yu Gothic Bold、Arial Bold。
4. 以下命令按依赖顺序在工作树根目录执行。将 `$qa` 指向测量副本，`$py`、`$bl` 指向本地解释器和 Blender。首次需要保留完整的 `Survey`、`Switches`、`Geodata` 缓存。修改源生成脚本会替换该工作树下的二进制资源。

~~~powershell
foreach ($name in 'KyotoTrackSurvey','KyotoTrackChecks','KyotoTrackTraining','KyotoParkSurvey','KyotoCrossing','KyotoDistrict','KyotoGroves') {
    & $py -B ".\Tools\$name.py" $qa
    if ($LASTEXITCODE) { throw $name }
}
& $py -B Tools\KyotoTrackChecks.py $qa --groves
foreach ($layer in 'Apron','Ground') {
    $dest = Join-Path $qa $layer
    New-Item -Path $dest -ItemType Directory -Force | Out-Null
    Get-ChildItem -LiteralPath ".\Tools\KyotoField\$layer" -File | Copy-Item -Destination $dest
}
& $py -B Tools\KyotoRailsSurvey.py $qa
& $py -B Tools\KyotoHedgesSurvey.py $qa
& $py -B Tools\KyotoLeafSurface.py
& $py -B Tools\KyotoFiber.py
& $py -B Tools\KyotoSurfaceViews.py $qa
& .\Tools\KyotoVisionAtlas.ps1 -Field "$qa\Track\routes.csv"
& $bl -b --factory-startup --python-exit-code 5 --python Tools/KyotoBlender.py -- $qa "$qa\Yodo.blend" "$PWD\Assets\Resources\KyotoYodo.bytes"
if ($LASTEXITCODE) { throw 'Yodo export failed' }
& $py -B Tools\KyotoBake.py $qa
& $py -B Tools\KyotoIrradiance.py $qa
& $py -B Tools\KyotoDeckAudit.py Assets/Resources/KyotoYodo.bytes "$qa\deck.json"
& $py -B Tools\KyotoHedgesSurvey.py $qa --audit "$PWD\Assets\Resources\KyotoYodo.bytes"
~~~

场地按米建模。重新打开保存的 Blender 文件后导出 601 组、3,784,044 个绘制三角形，155,991 个地面三角形及 1,202,514 个实体碰撞三角形。数字包含远近层级，不代表单帧绘制量。仅替换已识别的原场景组件，5 组局部删面先检查来源。保留原生起跑闸和栏杆切换，以当前可见几何构建独立物理场景，离场还原。

## 复测流程

在有测量输入的目录中选用新的测试名字。以下命令使用 PowerShell 7，示例为独立复测目录中的命名。先复制旧版对照目录 `Baseline/Original` 和 `BeforeSurface`，若重拍，则先用旧版客户端和同一份 `Ground/shots.csv` 执行 `-kyoto-check -photos-only -view-filter Surface-`。内置检查仅在指定命令行参数后执行，不会自动进入日常使用流程。先确认没有其他对话同时运行独立客户端的性能测试。

~~~powershell
$check = '.\Tools\KyotoPlayer.ps1'
& $check -Qa $qa -Field -Tag Final2K -Test '-kyoto-check -sprint -starts -field-test -field-rates -surface-test'
foreach ($pass in @(@('BackJump',180),@('SkewPlus',9),@('SkewMinus',-9))) {
    & $check -Qa $qa -Field -NoBuild -Tag $pass[0] -Test "-kyoto-check -only jump -approach-deg $($pass[1]) -motion-only"
}
& $check -Qa $qa -Field -NoBuild -Tag SelectorDX12 -Test '-kyoto-check -test-select'
& $check -Qa $qa -Field -NoBuild -Tag PerfDX12 -Window -Test '-kyoto-check -kyoto-perf'
$skill = Join-Path $HOME '.codex\skills\umaviewer-racecourse'
& $py -B "$skill\scripts\audit_laps.py" "$qa\profile.json" "$qa\Final2K\avatar.csv" | Set-Content "$qa\Final2K\laps.json" -Encoding utf8NoBOM
& $py -B Tools\KyotoTrackChecks.py $qa Final2K
& $py -B Tools\KyotoTrackGroves.py $qa Final2K
& $py -B Tools\KyotoApronCheck.py $qa Assets/Resources/KyotoYodo.bytes --run Final2K | Set-Content "$qa\Final2K\grade.json" -Encoding utf8NoBOM
& $py -B Tools\KyotoMotionAudit.py $qa Final2K
& $py -B Tools\KyotoReview.py $qa
~~~

整圈使用技能的闭环审计。其余路线保留实际世界坐标、逐步净空、目标段和反向记录，由 `KyotoReview.py` 读取输入路线独立复算。它检查段序、步长、支撑、身体、头部、跟随相机、路径长度及终点。障碍独立复核地面接触、跨越、落地和原始飞行记录。报告还要求四种天气的室内外面光、30 个落点、2K 图片尺寸和夜间两块屏幕的亮度采样通过。

## 阴天与雪天的面部亮度

仅京都增强探索模式的脸部皮肤调整。保留 e34fa6c 的基础系数，在露天阴天和雪天分别补回剩余面光衰减的 31% 和 37%，最多比上版高 6.5%。随着进入遮蔽、降雨或入夜逐渐收回。晴天、稳定雨天、夜间及完全遮蔽处沿用上版数值。正午露天阴天从 0.8650 调至约 0.9069，雪天从 0.8517 调至约 0.9065。头发、衣物、身体、角色积雪、地面及气候合成材质均保持原样。

对照保存在 `Kyoto-Surface-QA-1227\CloudSnow\Compare.html`。使用 `-kyoto-check -focus-test -only face,Goal-gate-3,back-Goal-gate-3,Apron-smart,back-Apron-smart -no-jump -kyoto-face-pairs -surface-test -kyoto-msaa 8`。在 2560 × 1440 的 DX12 Player 中用本机角色 `Chara_1001_00` 对草地、看台前和三层通廊分别录制 7 组同帧对照。草地每组先推进 180 帧，使雪天的头发和衣服积雪达到稳定状态，再对比面部系数。检查 `Face2K/face-pairs.csv`、`Face2K/portrait-*.png` 和 `Face2K/pixel-stats.json`。

草地正面两侧脸颊取样灰度中位数，阴天为 197 → 206，雪天为 193 → 206。相同画面的头发、手臂及紫色虹膜取样区无变化，衣服取样区单通道最大差异为 1/255。仅针对该角色该机位。另复测 16 个天气和地点组合、30 个定位点、16 组窗边通行及 4 条路线的 3,575 个角色采样点。

本轮复查了 [UnityURPToonLitShaderExample](https://github.com/ColinLeung-NiloCat/UnityURPToonLitShaderExample) 的 MIT 许可和 Unity 2022.3 LTS 的 URP 适配。工程已有按深度匹配的面部乘色通道，调整京都参数即可，未引入外部着色器。

## 京都探索角色的近景光照（e34fa6c）

晴天跑道近景的鼻梁、手臂和白袖原来会出现颗粒、条纹和三角分块。场地合成从相机深度求表面方向，接触暗部、日照和地面积水等也落到了已经完成卡通着色的角色上。仅在京都增强场景进入探索时，`KyotoRunnerMask` 才会对同一相机、同一姿势的不透明蒙皮子网格做深度相等测试。轮廓按 MSAA 实际覆盖比例混合。离开探索或换角时解除绑定并释放纹理，不改角色原始材质和资源包。

角色保留原来的腮红、衣褶、眼神光、天气面光补偿和昼夜色调。场地遮挡、反射、地面积雪及二次方向光不再给角色着色。鞋边投影和独立的湿衣、雪粒、跑道泥点仍由既有通道处理。代价是每台活动的京都探索相机需要一张同分辨率、同采样数的单通道纹理和可见角色的额外深度匹配绘制。如果设备的 R8 不支持所需采样数则尝试 RGBA8。角色不再接收场地合成的局部光追明暗。

复测资料在 `Kyoto-Surface-QA-1227\RunnerFinish`，打开 `Compare.html` 切换同帧画面。沿用下一节的命令参数并追加 `-kyoto-finish-test -kyoto-msaa 8`，同样测试 1 倍采样。每组在相同姿态下先清空遮罩、再正常绘制，另存实际轮廓。测试使用本机角色 `Chara_1001_00`、Direct3D 12 和 2560 × 1440，未遍历所有服装。两档各 8 组对照，覆盖草地跑步两侧、近脸和另一跑姿、看台晴雪、电梯厅雨天和夜间。跑步逐帧推进 105 帧、13.07 米，使头部和发饰有时间完成帧末更新。8 倍采样下，右侧脸颊 560 像素的灰度标准差从 5.83 降至 2.68，左侧前臂从 10.90 降至 2.60，两个区域均无灰度达到 250 的像素。检查结果在 `Live2K/skin-samples.json`、`Live2K/coverage.json` 和 `Live1x/coverage.json`。

天气与通行复测另含 12 组面光对照、16 个地点和天气组合、4 条路线的 3,575 个采样点、16 组窗边检查和 30 个定位点。原入口的 `Entry-12.log` 记录 F8、四种天气、阪神、东京、札幌、京都切换以及退出和重进探索时的遮罩检查。合并时请同时保留 `SapporoExplore` 的京都条件、`SapporoWalker.Dispose` 的释放逻辑和 `HanshinClimate` 的相机绑定。

开工前复查了下节的 MIT 卡通着色示例和 [urp-ssao](https://github.com/sebastianhein/urp-ssao)。后者是 Unity 2019 的样例，未核实可复用许可和 URP 14 兼容性。此处沿用现有角色和管线，只新增项目自己的深度匹配通道。

## 角色面光微调（67aa0b0）

本次复测保存在上面测量目录的 `FaceTone` 子目录。打开 `Compare.html` 对比看台前和三层通廊。保持同一姿势、天气和镜头，在同一帧先应用 6075f83 的面光公式，再恢复正常计算。所有图片来自本地角色的 2560 × 1440 Player。晴天两组图像的灰度逐像素一致。雪天看台前两侧脸颊采样的灰度中位数从 156 变为 169，通廊从 218 变为 222。数值来自固定局部采样，不能作为所有肤色与角度的亮度目标。

仅京都增强场景的角色面部皮肤沿用原始深度相等的乘色通道，减少阴雨雪时的衰减。露天补回天气损失的四分之一，雪天额外补回 6 个百分点，向入夜逐步减少。室外相对原系数最多提高 9.8%，仍以 1 为上限。室内根据头部上方的平滑遮蔽减弱补偿，保留原体感明暗差。晴天不执行补光通道。白天雪地的面光系数由 0.7850 调至约 0.8517，室内由 0.9699 调至约 0.9837。白天雨地为 0.7900，室内为 0.9769。眼睛、头发、服饰与背景没有专门调亮。夜间角色仍受场景整体光照影响。

复用 `Stand/routes.csv` 和 `Apron/routes.csv`，对测试客户端执行 `-kyoto-check -focus-test -only face,Goal-gate-3,back-Goal-gate-3,Apron-smart,back-Apron-smart -no-jump -kyoto-face-pairs -surface-test`。检查文件为 `Balanced/face-pairs.csv`、`Balanced/faces.csv`、`Balanced/windows.csv` 和 `Balanced/avatar.csv`。12 组同帧对照、16 组天气和地点、4 条往返路径的 3,575 个脚点、16 组窗边通行及 30 个定位点均通过。合并分支时保留 `SapporoRunnerFaceLight.cs` 中的 `building.Yodo` 条件，其他赛场继续按原算法运行。

[UnityURPToonLitShaderExample](https://github.com/ColinLeung-NiloCat/UnityURPToonLitShaderExample) 的公开示例采用 MIT 许可证，面向 Unity 2022.3 LTS 与 URP。[lilToon 2.4.1](https://github.com/lilxyzw/lilToon/blob/master/Assets/lilToon/package.json) 标注 MIT，要求 Unity 2022.3。现有角色有独立脸部、眼睛及表情材质，气候遮蔽也由项目自行计算，本次沿用原有面光通道，未添加外部包。

## 6075f83 场地版完整验收记录

本机构建日志 `Final2K-build.log`，Unity Player 的 `Final2K-12.log`、`Final2K/acceptance.json`、`routes.csv`、`avatar.csv` 与轨迹页属于同一构建。以已有可动画角色 Chara_1001_00 驱动原探索控制器，逐段输入方向和变速，步长为 1/60 秒。每条起点单独放置，路线中间没有传送。它是自动化角色实跑，不能代表每个观众席位、任意机位和所有角色体型均已测试。

- DX12、2560 × 1440。101 条记录、4,183 段、439,793 个脚点，水平累计约 26.314 公里，包含回程与重复测线。全部跑到终点，最大终点差 0.0549 米，逐样本落地支撑、身体、头部和跟随镜头无失败。430 张 JPG 均为 2560 × 1440。
- 草地内、草地外、砂地分别跑过常速近栏、快速近栏和训练线，合计九圈。另测七条起跑支线、1,352.58 米内场环线、三片林带的正反方向、两组地下通道正反方向以及看台、连廊、车站和亮相圈。起跑支线覆盖到接入主跑道，各标称赛程未逐场跑完。
- 亮相圈二层入口旧唇边卡脚，修正后 72 段全部通过。9 号土坡下旧地面误吸附已修正，能从两个方向跳上台面再落回草地。1 到 8 号分别正向、反向、左右 9° 测试无跳阻挡与主动腾越。几何探针另测 103 条阶梯走道。未将几何检查计入角色里程。
- 两处接坡分别沿缝和横穿跑双向，共 8 条，最大逐帧落脚高差 0.83 毫米。横穿时的最大高差分别从 12.60 和 19.95 毫米降至 0.33 和 0.51 毫米。另测看台、广场和栏杆服务口。低栏、矮灌木和高墙在 30、60、120 Hz 双向检查，另在 60 Hz 对低障碍加测左右 12° 助跑。Mound 靠近平行栏，栏侧两条斜向测试从距植物中心约 2 米的实际可站立位置助跑，平移 25 厘米。本次共 172 组，完整数据在 `vaults.csv` 与 `vault-frames.csv`。临近栏杆、墙面或没有落脚空间会限制跳跃。
- 两座看台二、三层，玻璃两侧各测贴靠和从门洞穿行，16 组记录在 `windows.csv`。靠近实窗时脚点停在玻璃中面外约 32.6 厘米，洞口均可通过。7 处机位各拍 7 种光照，晴天含 4 个时段。通廊的同点帧间亮度平均绝对差从 1.4504 降至 0.7566，砂地从 1.9220 降至 1.5041，详见 `motion.json`。这些结果只反映选定区域。
- 30 个定位点、晴阴雨雪、F8 和阪神、东京、札幌切换回京都均验证通过。这版雨天室外面光系数 0.7200，三个有顶点均为 0.9608。后续数值见上节。夜景另复查主副两屏、站桥、两座看台、地道洞口和夜间墙面过渡。初版主屏随室外环境过暗，已按实际显示平面保留发光。
- 本机 RTX 5070 Laptop，DX12 隐藏窗口、60 帧上限、URP 4×。角色在内圈跑动，另四处旋转视角。每处先热身 120 帧，随后采 480 帧，合计 2,400 帧。中位数 16.671 ms，P95 为 17.000 ms。帧时间仅代表本机、当前配置和该组视角，未测无限帧率或多人比赛。

接入原启动脚本后再用 `-kyoto-check -test-select` 实测。`Entry-12.log` 记录了 DX12、2560 × 1440、F8 切换、阪神 → 东京 → 札幌 → 京都和角色重新接入，结束时错误数为 0。`published.csv` 记录新客户端及配置的 SHA-256，`before.csv` 中的原版、配置和启动脚本共 7 项经过回读核对。

## GitHub 兼容性核对

沿用项目已有 HNG2、Unity 原生赛场选择器和角色控制器。以下是开发各阶段的复用决策，其他候选项目见各模块说明。这一分支未新增包、外部网格或远程运行时依赖。

- [Path Creator](https://github.com/SebLague/Path-Creator) 为 MIT，项目样例基于 Unity 2021。可作为曲线工具，原生栏杆与洞口的逐顶点匹配更适合现有测线。采用本地曲线与分段插值。
- [NoiseShader](https://github.com/keijiro/NoiseShader) 的 3.0.1 适配 Unity 2022.3，MIT。复用现有 HLSL 噪声和时间参数。[SingleBloomURP](https://github.com/whitecostume/SingleBloomURP) 为 MIT，工程为 2021.3.28f1。对两块 LED 屏在现有气候着色器按平面恢复亮度，无需额外后处理。另一项 [FFTConvolutionBloom](https://github.com/AKGWSB/FFTConvolutionBloom) 的项目为 2021.2.7f1c1，未能确认授权，没有引入。
- [Cesium for Unity](https://github.com/CesiumGS/cesium-unity) 1.27.0 为 Apache 2.0，兼容 Unity 2022.3。这里用公开数据离线配准和轻量化网格，运行时不接外部地球服务。
- [ProBuilder](https://github.com/Unity-Technologies/com.unity.probuilder) 6.1.4、[CharacterControllerSamples](https://github.com/Unity-Technologies/CharacterControllerSamples) Basic、[性能测试包](https://github.com/needle-mirror/com.unity.test-framework.performance) 3.7.0 的所查版本面向 Unity 6。后两项使用 Unity Companion License。保留 Blender 5.2 和现有 2022.3 角色、碰撞及性能记录流程。

本次追加核对了 [ProceduralToolkit](https://github.com/Syomus/ProceduralToolkit)（MIT，当前包要求 Unity 6000.6）、[Procedural Plant and Foliage Generator](https://github.com/adremeaux/Procedural-Plant-and-Foliage-Generator)（GPL-3.0，Unity 2022.1 及 URP 13）、[Lightmap Switching Tool](https://github.com/laurenth-personal/lightmap-switching-tool)（MIT，2019.4，依赖既有烘焙组）。三者均未引入。沿用工程内的几何流、碰撞查询、地表纹理和 Player 测试，新增的离线生成器及叶片数据随工作树保存。

本轮在 GitHub 对照了以下项目，未复制第三方实现。

- [UnitySSGIURP](https://github.com/jiaozi158/UnitySSGIURP) 使用 MIT，支持 Unity 2022.3.35f1 及以上的 URP 14。考虑共用渲染管线和现有气候合成顺序，京都单独烘焙室外漫反射，避免向全场添加渲染器功能。
- [Unity URP Mobile DrawMeshInstancedIndirect Example](https://github.com/ColinLeung-NiloCat/UnityURP-MobileDrawMeshInstancedIndirectExample) 使用 MIT，示例基于 Unity 2019.4.15f1 和 URP 7.3.1。保留按实测跑面定位的本地网格分区。
- [Unity URP Glass Shader](https://github.com/omid3098/Unity-URP-GlassShader) 使用 MIT，依赖不透明颜色纹理，未核实和本工程 URP 14 配置的完全兼容性。改在京都绘制队列内处理玻璃。
- [modular_tree](https://github.com/GoodPie/modular_tree) 面向 Blender 4.5 及以上版本，插件 GPL、核心 MIT。[trimesh](https://github.com/mikedh/trimesh) 使用 MIT，适用于 Python 3.10 及以上。保留现有 Blender 生成流程、HNG2 解析和 Shapely 面相交检查，未添加插件或安装依赖。

## 与其他赛场分支合并

分支为 `feature/kyoto`。没有合并、变基、推送或覆盖公共入口。Kyoto 开头的脚本、着色器、资源、对应 .meta、`KStandAudit.py` 和本目录的京都文档可以一起带入。请在合并后的客户端重建及验证下列交点。

| 公共文件 | 合并要点 |
| --- | --- |
| CourseScene、CoursePanel、HanshinCourse、HanshinCommonExplore、SapporoExplore、SapporoExplorePanel | ID 10008 的增强开关和 30 个位置独立保留。按 ID 合并选择器、选角栏、切换、F8 还原、步行点分页及 F9。仅京都处于探索时占用 F9。自检参数独立使用 `-kyoto-*` 前缀 |
| HanshinDetail、HanshinNigawa、HanshinVision、HanshinClimate | 按当前 ID 建立和释放实例。保留京都恢复原生网格及活动栏逻辑。起跑切换先调整活动栏，再创建物理场景。处理其他分支时不要整段替换公共初始化 |
| HanshinWalkSurface、SapporoWalkSurface | 保留 Kyoto 专用可见面、独立物理场景、低篱 BushLayer、锁定到京都的 `yodoVault` 分支与 `yodoTable` 条件。9 号土坡使用上层落点避免落入下层地面。其他场地不启用该处理 |
| Tools/HanshinBlender.py | 仅 08 Hedge 的 Low 和 Tall 分组对种类 32 做同顶点颜色和法线平滑。05 Garden 的旧规则继续生效 |
| HanshinCanopy.hlsl、HanshinArchitecture.shader、HanshinClimate.shader | 当前 `_FieldActive` 的 1 为阪神，2 为东京布局，3 为京都。保留京都的顶盖坐标、四个洞口平面和两块大屏。若另一个分支也使用 3 或更高值，将京都的阈值分支及赋值一起改为互斥 ID，检查其余分支是否仍共享 2 的坐标 |

合并后需要再次确认 F8 前后可见组件与碰撞一致、活动栏按圈别切换、跨场切换后能重新进探索、雨雪遮蔽和屏幕夜间发光。源文件 `Assets/Resources/KyotoYodo.bytes` 是约 98.6 MB 的压缩网格文件，构建时需保留完整内容。

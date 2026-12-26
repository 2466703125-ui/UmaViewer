# 阪神竞马场 10009　大屏、主看台后庭与赛道树带

2026-12-26 · 2560 × 1440 · Unity 2022.3.62f3c1 / URP 14.0.12 · Blender 5.2.6 LTS

## 直接体验

场内对照首页在 `D:\Projects\UmaViewer-AgentProjects\Hanshin-Vision-20261226\场内实机.html`。点图可跳到对应的 2K 机位。

双击 `D:\Projects\赛马娘\启动阪神仁川.cmd`。按 **V** 进入自由探索。按 **B** 轮换地点，或用面板最后一行直接到达三个新位置。原有 18 个地点和排列顺序保留。**T** 切换时段，**F1** 打开环境设置。查看器入口和 DX12 入口仍默认札幌。只有三个新地点的落地视角抬高，启用跟随并向前跑时沿用原有视角恢复。

| 起点 | 实地查看 |
| --- | --- |
| 计时大屏 | 先在选择器中设草地 2600 米。看屏下方的路线和天气。沿屏前的两条绿篱之间跑，再从一端绕到屏背，看黄线、电气柜、柱脚、梯笼和检修平台。 |
| 看台后庭 | 先看东翼入口，转身沿灯柱和花池走。穿过两翼门洞进出看台，再绕遛马场，检查内侧花床和中间留出的通路。傍晚和雨夜可看后廊灯带。 |
| 外圈弯道 | 顺着外侧栏杆看树冠、枝条和长影，回望直道时比较草地内外圈。实体栏杆与树干仍有碰撞。 |
| 仁川站口、有顶长廊 | 选择阴天或雨天，转到角色正面，沿屋檐出入。露天广场是对照点。 |

在验收目录打开 **阪神全场巡览.html**。可切换 DX11 / DX12、用左右方向键翻页、展开 2K 原图。在面部页点“前后对照”后水平拖动。整圈实跑图的橙点取自截图当步记录。在“顶撞检查”选择树干，再在小地图上指向各棵树，可读到四个方向挡停数、单向实跑推进和末段漂移。只有部分碰撞点配了照片，所有检测值均有 CSV。

## 参考范围

沿用既有模型的 2025 年春翻新后时期。建筑按场内图核对相对方向，未改周边街区和建筑。资料分别支持以下内容。

- JRA 标示多画面 Turf Vision 宽 **46.4 米**、高 **11.2 米**，本版采用该有效显示面积。[JRA 主要设施第 12 项](https://own.jra.jp/facilities/race/hanshin/rcmap/index.html)
- 改建时期及后场、遛马场和观众空间相对关系参见 [JRA 翻新说明](https://www.jra.go.jp/news/202502/021402.html) 与 [JRA 场内图](https://www.jra.go.jp/facilities/race/hanshin/rcmap/stand/pdf/stand.pdf?version=202611)。三条跑道的官方规格见 [JRA 赛道资料](https://www.jra.go.jp/facilities/race/hanshin/course/index.html)。
- 大屏原底座与槽口、既有墙轴、门洞、坡面、护栏和场地测线来自本地工程。钢架构造、检修设备、标牌文字和位置、陶板和灯具、花坛位置、树种、密度与树高均有推定。树带沿场地测线生成，未做逐株实测。没有把参考照片贴进场景，也没有从地图服务导入模型。
- 本阶段开始前搜索了 GitHub。采用 [llcheesell/LEDScreenShader](https://github.com/llcheesell/LEDScreenShader/blob/main/Assets/LEDScreenShader/Shaders/LEDScreenCore.hlsl) 的导数抗闪烁和屏缝覆盖方法，适配当前 URP 单通道材质，随源代码和播放器保留 `HANSHIN_LED_LICENSE.txt`。未导入完整渲染管线或示例工程。还核对过 [ChiliMilk/URP_Toon](https://github.com/ChiliMilk/URP_Toon) 和 [mattatz/unity-procedural-tree](https://github.com/mattatz/unity-procedural-tree) 的 MIT 许可。前者需要更改原角色着色流程，后者不能直接接入本项目按面分配的 Blender 碰撞与远近分组，因此均未引入。只有本次采用的屏幕效果在本工程中实测过。

## 实现和界限

**角色脸部**　角色在屋顶下已经停止接受雨雪，但面部仍在套用露天天气的衰减。现在用角色脚下位置、身高和跳跃高度求头顶位置，读取 2048 × 1024 屋顶高度图，经 4 × 4 加权采样和平滑过渡，在完全有顶处补回原衰减的 86%。保留一部分阴雨色调。晴天和无遮挡处沿用原值。只作用于阪神角色探索，未修改模型、头发、眼睛、衣物、全局曝光或札幌天气。

**大屏**　在约 52.9 × 12.29 米的原槽口内加装 46.4 × 11.2 米的运行时屏幕。场内图和日文字形在本地生成，数字由 GPU 从图集中取字。画面显示本机训练记录、路线选择、天气、移动时间、实际水平距离、当前速度和最近三个百米用时。快速到达时重置，传送、停步和原地顶墙不累计距离。不接入 JRA 赛果、赔率或赛事直播。三层检修钢台、侧向斜撑、格栅、散热片、灯具、电气柜及笼梯供近看，未实现攀梯操作。

**看台与植栽**　依据 24 跨后墙轴线布置门廊、窗框、雨棚、陶板、立柱、落水管、编号、导向牌和屋面机房。首层保留通行门洞。后庭增设 10 座花池、20 株树、15 处带号路灯与遛马场两条弧形花床。看台既有固定门、电梯和受限区域的开放状态不变。沿赛道另设 146 株有碰撞的树，采样原地面，避开跑道、设施和已有树干。树冠按近景枝梢、远景冠体分组，花坛和屏背细件按距离切换。树下接触遮蔽与三个太阳方向的近似阴影单独采样。树皮、落叶、磨损与砂砾材质根据观察距离衰减。

**分岔栏杆**　原场景将不同路线用的活动栏同时显示，按测线跑完整圈时会在分岔口横向拦路。依据当前选择在创建行走碰撞前同步处理 `rachi_01` 至 `rachi_05` 的整组杆、柱和影子。两圈共用或没有指定路线时开放两条线。固定护栏及 06 至 08 导栏保留，场景停用后恢复原开关。依据游戏中的可走路线拟定开闭组合，未测绘真实赛日临时布栏。

## 角色实跑与验收

在本机 Windows 播放器内，通过已有本地资源加载可动角色。每条路线只在开始时放置角色。自动驾驶调用原 `MoveWalk` 和行走碰撞，按 1/60 秒步进，整圈每段更新前进方向，往返支线在折点按当前脚下位置调整朝向和步态。记录真实脚位、头骨、地面支撑和跟随相机。实跑由脚本驱动。测试范围限于所列路线、接触点、角色和身高比例，未逐顶点检查所有服装或任意跳跃轨迹。连续帧最大脚下高差 0.015 米，步进中未发生超过 0.12 米的水平跳点。表中距离是沿工程测线的脚下水平位移。轨迹来自约 12 米分段的内缘外移线，弯道弦长和偏移会造成与官方一圈长度的差异。

| 检查范围 | 结果 | 复核位置 |
| --- | --- | --- |
| 三个闭合圈 | 草地内圈 1,687.24 米，外圈 2,081.60 米，砂地 1,517.78 米。屏幕内部累计读数与脚位双精度复算差小于 5 毫米，整数米显示向下取整。 | `DX11-vision-routes.csv`，`DX11-Vision/time-lap-*.png` |
| 三圈及 14 条往返支线合计 | 17 路，522 段，6,911.592 米，74,703 个运动采样，身体、脚下、头部、跟随视线全部通过。往返涵盖大屏前后、两翼、门洞、后庭、花坛和遛马场。 | `DX11-Vision/avatar.csv` |
| 通路与选程 | 14 路 × 双向 × 3 种身高比例 × 4 种步长，共 336 组。另有 2,000 内圈、2,600 外圈和 3,200 的两种走线共 4 组碰撞检测。选程检测用隐藏起跑闸的运动表面，实体闸门状态另做原有选择器回归。 | `stride.csv`，`selector.csv` |
| 碰撞 | 146 个赛道树干逐株做四向靠近，另有 16 个机柜、支柱、花床和灯柱等检查点。共 648 组接触，另用角色逐处持续前进 125 步，末 13 步最大漂移 0.00000 米。 | `roots.csv`，`contacts.csv`，`push.csv` |
| 屋檐 | 仁川站口按 2 厘米间距测 211 点，增益最大相邻变化约 0.00965。 | `threshold.csv` |
| 已有路线 | 看台及两翼 38 路 6,505.363 米，前场 31 路 3,668.777 米。另测六层、站口、坡道、斜墙、十二处跨栏旧用例、天气和切场。 | 两套 `Wings`、`Front`、`Field`、`Levels`、`Clearance` 及 `merged` 日志 |

护栏抽样继续区分行走挡停与起跳。1,338 个可测试方向行走均受阻，1,334 个可越过。422 正向、754 正向、755 正向、963 反向会遇到真实墙体，维持保护并沿既有开口绕行。相较前场版，592 的两个方向新进入可测范围。固定护栏碰撞仍开启。

### 脸部亮度

取同机位 2K 原图中脸颊 28 × 28 像素的 RGB 均值，按 0.2126、0.7152 和 0.0722 加权。下表为屏幕像素亮度的对比，范围 0 到 255。相机、姿态及同天气的取样区域一致，本次未测量物理照度。完整 16 组数据见 `DX11-skin.csv` 与 `DX12-skin.csv`。

| 场所 | 阴天 | 雨天 | 雪天 | 晴天 |
| --- | --- | --- | --- | --- |
| 仁川站口 | 144.2 → 171.9 | 125.5 → 167.0 | 137.6 → 170.0 | 187.2 → 187.2 |
| 有顶长廊 | 144.2 → 171.9 | 125.5 → 167.0 | 137.5 → 170.0 | 187.2 → 187.2 |
| 二层大厅 | 123.2 → 147.2 | 107.4 → 143.2 | 117.9 → 145.4 | 160.3 → 160.3 |
| 露天广场 | 123.2 → 123.2 | 99.9 → 99.9 | 117.9 → 117.9 | 160.3 → 160.3 |

### 迭代时查出的实际问题

- 旧活动栏在不同分支重复封路，逐处对照横断面和实际脚位后改为按选择器配置。场内树带有一株的接近路径与旧围栏相交，重新定位后通过全部四向测试。
- 西翼原先有一段踢脚板和矮板横跨外门，已缩回门框并保留旁边固定板。早期 `done-field-11.log` 在斜向贴墙的四种步长下失败。将一个服务跨的低窗台撤回原墙线，保留相邻旧凸柱，把高处通风百叶嵌入背框、横梁搭到立柱。旧探针、步长及限值未改。复跑 `wall-glance` 结果与前场版一致。`Fixtures-before-return.csv` 记录过 4 个未接触部件，修正后 `Fixtures.csv` 为 1,598 / 1,598。
- 后庭樱花初版过密，改成疏透花冠、小枝、三维花簇和叶尖。修正远弯树下的规则格纹，增加大屏旁磨耗、设备区接缝与土粒。只改新传送点的首帧构图，跟随、转向和行走碰撞仍由原控制器处理。
- 计时校验初版用单精度把数万次增量相加，外圈累计误差约 0.4 米。独立读数现在用双精度累计，并把通过阈值从 0.5 米收紧至 0.005 米。

## 2K 窗口和交付检查

在本机 NVIDIA GeForce RTX 5070 Laptop GPU 上，以 2560 × 1440 窗口、DX11 和当前配置实测。面板和原生选项为 8×，URP 使用 4×，帧率上限 60。每个场景先预热 1.5 秒，截帧后再等 0.5 秒，采样 4.5 秒。20 个场景共 5,399 个有效帧，单场景平均 59.72–60.00 FPS。三处新地点以固定机位观察，手动转向与完整长跑的瞬时表现可能不同。

| 场景 | 平均 FPS | 最慢 1% 平均 FPS | P99 帧时 | 最大帧时 |
| --- | ---: | ---: | ---: | ---: |
| 计时大屏 | 60.00 | 59.50 | 16.69 ms | 16.86 ms |
| 看台后庭 | 59.99 | 59.20 | 16.76 ms | 16.96 ms |
| 外圈弯道 | 59.99 | 59.38 | 16.76 ms | 16.87 ms |
| 餐饮通道行走 | 59.72 | 41.02 | 18.04 ms | 30.09 ms |

在常用设置的 5,399 帧中仅一帧超过 20 毫秒，位于餐饮通道。每段只采约 270 帧，最慢 1% 按向下取整取两帧，容易受单帧波动影响。单次测试不能判定长帧原因，也不能代表全场长时间无卡顿。另测上层环视和草地跟随，8× 时分别为 59.99 和 59.96 FPS，2× 时分别为 59.99 和 60.00 FPS。额外压力场景不计入主表。详见 `Timings.csv`、`qhd-perf-11.log` 和 `RealtimePerf/current-2560x1440.csv`。

DX11 与 DX12 分别通过七套测试，各有 499 张检查图，另有 20 张实际窗口截图。共核对 1,018 张原图的 2560 × 1440 尺寸。两个接口的 28 对 CSV 逐字节一致。与最后一次地表及初始视角调整前相比，每种接口的 28 个 CSV 和 2 个地面二进制文件也逐字节一致。不同接口的光栅化图像不作逐像素一致要求。

## 源文件、版本与复验

- 本地分支 `feature/hanshin-vision` 从 `2911dd893738eed252713a00a6b068166fe7d967` 延续。阪神整合工程位于 `D:\Projects\赛马娘\Hanshin-Integrated-Source`，默认开发入口 `D:\Projects\赛马娘\Viewer` 为原有札幌工程，未改动。Unity 输出 `D:\Projects\赛马娘\CourseViewer-Integrated-HanshinVision`，所有 QA 在 `D:\Projects\UmaViewer-AgentProjects\Hanshin-Vision-20261226`。未更改原始游戏库。上一版 `CourseViewer-Integrated-HanshinFront` 和三个 `-20261226场内升级前.cmd` 入口可回退。
- `Hanshin-Full.blend` 是附有场地参照的可编辑总布局，用于看整体关系、选部件和校准。参照组不进入 Unity。`Hanshin-Vision.blend` 是本项目建模导出层。Unity 在运行时装配原赛道、角色、大屏动态数字与气候。Blender 文件不单独包含原游戏完整资产或角色。标牌源字形依赖本机 Yu Gothic Bold，Blender 在跨盘保存时会提示字体绝对路径。Unity 使用转换后的几何和字图集。
- Blender 导出 207 组，3,060,958 个三角形，1,674 个地面三角形和 411,324 个实体三角形。检查 `reopen.json`、`landing-seams.csv`、`Fixtures.csv`、`landing-ramp.csv`。高风险前场、看台、屏幕和后廊批次没有同向共面正面积叠面。五条坡道共 92,120 点，面层高于原支撑面 7.049–11.384 毫米。复开总布局再导出与 Unity 资源字节相同。以上是指定批次和抽样的几何检查，无法穷尽全部布料顶点、视角和姿态。
- `Tools/HanshinVision.py` 和 `Tools/HanshinWings.py` 由 `Tools/HanshinBlender.py` 在同一个米制坐标系下调用。调整植栽时，先用 `Tools/HanshinGrove.py` 从既有地面、三条测线、建筑及原树清单生成 `Grove.json`、`Circuit.csv` 和 `HanshinGroveLight.bytes`。再运行图集生成和建模。更换 Blender 手工编辑网格时只执行 `--export`，避免用生成器覆盖手工件。后续轮次另设输出目录。
- 下次开发前按项目约定重新检索 GitHub、复核许可及管线兼容性。本轮重建时使用以下命令顺序。下例使用新的工作目录生成几何，图集和遮蔽图仍写入当前工作分支的 Assets。先保存本地改动。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Hanshin-Integrated-Source'
$prior = 'D:\Projects\UmaViewer-AgentProjects\Hanshin-Fieldwork-20261226'
$survey = 'D:\Projects\赛马娘\CourseViewer-Integrated-HanshinFooting\Views\Refinement'
$python = 'D:\anaconda3\python.exe'
$blender = 'D:\Xiaoqi\Tools\Blender-5.2.6-LTS\blender-5.2.6-windows-x64\blender.exe'
$resources = Join-Path (Get-Location) 'Assets\Resources'
$next = Join-Path 'D:\Projects\UmaViewer-AgentProjects' ('Hanshin-Revision-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $next
& $python -X utf8 Tools\HanshinGrove.py "$prior\Field.json" $survey $next
& .\Tools\HanshinVisionAtlas.ps1 -Field "$prior\Field.json"
& $blender --background --factory-startup --python-exit-code 5 --python Tools\HanshinBlender.py -- "$prior\Field.json" "$next\Hanshin-Vision.blend" "$resources\HanshinNigawa.bytes"
& $python -X utf8 Tools\HanshinCanopy.py $survey $resources
& $blender --background "$next\Hanshin-Vision.blend" --python-exit-code 5 --python Tools\HanshinLayout.py -- "$prior\Context.json" "$next\Hanshin-Full.blend" "$next\Layout.png"
& $blender --background "$next\Hanshin-Full.blend" --python-exit-code 5 --python Tools\HanshinBlender.py -- "$prior\Field.json" "$next\Hanshin-Full.blend" "$next\HanshinNigawa.bytes" --export
Get-FileHash -LiteralPath "$next\HanshinNigawa.bytes","$resources\HanshinNigawa.bytes"
```

本轮 `Verify.ps1` 指向独立的本机工程和播放器。下例在不构建的情况下用新标识重跑主检查，图像和 CSV 写在播放器 `Views\Vision` 下。需要本机已有的角色资源和可用的 D3D 图形设备。工程中的 `HanshinIntegratedBuild.Windows` 负责构建。

```powershell
$qa = 'D:\Projects\UmaViewer-AgentProjects\Hanshin-Vision-20261226'
$pass = 'review' + (Get-Date -Format 'yyyyMMddHHmmss')
& "$qa\Verify.ps1" -Pass $pass -Checks @('vision:11') -NoBuild
& "$qa\Verify.ps1" -Pass ($pass+'b') -Checks @('vision:12') -NoBuild
```

本轮材质和三个落地视角调整前的验收为 `arch` / `dual`，最终运行标识是 `loam` / `shade`。`RefreshGround.ps1` 是本轮已有快照的一次性比对工具。`GroundPrior` 及两个 `GroundCheck-*.csv` 保存输入文件和逐文件核验值。两套 DX 目录保存最终画面。渲染截帧采用检查相机，实时帧率单独测量。`Measure-QHD.ps1` 以窗口模式运行，无 `-batchmode` 或 `-nographics`。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Hanshin-Integrated-Source'
$qa = 'D:\Projects\UmaViewer-AgentProjects\Hanshin-Vision-20261226'
& 'D:\anaconda3\python.exe' -X utf8 Tools\HanshinVisionEvidence.py $qa
& 'D:\anaconda3\python.exe' -X utf8 Tools\HanshinVisionTour.py $qa
```

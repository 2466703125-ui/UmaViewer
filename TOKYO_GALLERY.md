# 东京 10006 · 富士与纪念 60 看台

本次从 `8f81af2` 延续 2025 年春季 A 道场景。沿用原查看器的赛场选择器、资源档案、天气与时段、角色运动、起跑和越障系统。Windows 构建使用 Unity 2022.3.62f3c1、URP 14.0.12，场景按一米一单位建模，画面基准 2560 × 1440。

## 进入与操作

在 `D:\Projects\赛马娘` 双击 `启动东京10006.cmd`。整合入口 `启动赛道浏览器.cmd` 与 `启动整合赛场DX12.cmd` 仍从札幌开始。旧构建在 `CourseViewer-Integrated-TokyoFuchu`，三个带 `-20261226看台深化前` 后缀的启动脚本仍指向它，阪神的专用版本保留。

- 按 **V** 进入角色探索。**WASD** 移动，**B** 切换位置，**R** 切换跑动模式，**空格** 起跳，**Y** 换天气，**T** 换时段，**F8** 切换原场景。自由探索面板的 **1 / 2 ›** 可进入第二页。新增东侧美食区、富士电梯厅、纪念六楼、地下美食街、映像大厅、京王正门前、竞马场正门、府中本町站及西门共九个定位点。
- 走近电梯厅**左侧**门，门会自动打开。走入厢内直到出现选层提示，用 **PgUp / PgDn** 切换目标，按 **E** 确认。出门时会面向厅廊。富士的五组覆盖 1 至 6 楼，纪念 60 的一组还通 B1。右侧为有实体碰撞的固定门。切层期间暂时接管移动输入，关门后在同一厢位换到目标层的支撑面。没有模拟贯穿井道的连续升降和多人调度。
- 推荐从第二页的京王正门前进场，经过桁架桥、正门、富士二楼，沿连廊向东进纪念 60，走折返梯至 B1，再从另一处楼梯上到二楼，向西穿过富士看台，从西门走到 JR 府中本町。可在纪念 60 改乘电梯。实跑路线的连续段全部走楼梯。
- `D:\Projects\UmaViewer-AgentProjects\Tokyo-Gallery-20261226\东京看台与车站巡览.html` 是本机离线索引。可切换楼层、日夜、同机位对照和角色实跑节点。保留同目录的 `gallery`、`two` 和相邻旧版 `Tokyo-Fuchu-20261226\full4` 目录，后两处用于对照。主相册 65 个视角，另有全部 215 张 2K 原图。

## 还原范围与证据

[JRA 全场分区](https://www.jra.go.jp/facilities/race/tokyo/rcmap/)、[各层设施](https://www.jra.go.jp/facilities/race/tokyo/rcmap/stand/)和[交通指南](https://www.jra.go.jp/facilities/race/tokyo/access/)用于确定功能分布和通行关系。建模将地下商区安排在纪念 60 下方，富士东侧 1F、西侧 2F 也有餐饮。后期图用于确认持续存在的结构，不引入 2026 年新增席区。商户分隔、厅堂净高、灯色、设备尺寸与数量有推定，别用于现实测绘或疏散判断。

| 区域 | 实现及依据 |
| --- | --- |
| [富士与纪念 60](TOKYO_INTERIOR.md) | 1–6F 主廊、后廊、挑空的东西两厅、楼梯扶手、2–6F 五层连通、餐饮厅、寄物柜、投注设备、六组电梯。保留上一版的 13,740 个实体座席。 |
| [地下商业区](TOKYO_BASEMENT.md) | B1 的 62–66 号餐饮柜台、桌椅、给茶机、影厅坡席与实时信息屏、亲子室、楼梯井和梯厅。屏幕使用本机的赛场与计时数据。自动扶梯的位置由可步行楼梯和电梯承担。 |
| [车站连接](TOKYO_ACCESS.md) | 京王站至正门，JR 府中本町临时改札至西门。桥面纵坡、钢构、柱脚、盲道、售票窗口和闸机。范围到改札端，完整站台、轨道和列车不在本轮。 |

商业运营、售票和收费逻辑未模拟。卫生间隔间、非公众设备区和厨房没有逐间建模。地上、地下、车站三个分区的取材和局部碰撞测量各自见上表，验收仅覆盖列出的路线和抽查点。

### 几何、材质和光照

Blender 5.2.6 LTS 导出并重新开启 `Tokyo-Gallery.blend`。共 433 个分组，3,584,432 个渲染三角面，134,735 个步行面，1,185,308 个阻挡面，220 个按距离显示的细节分块。数据来自 `Authored.csv` 和 `HNG2.csv`。保留原型资源校验，只在东京重建版隐藏穿过 JR 接入段的旧树木与天际线立片。在原版仍可显示。

- `Tools/TokyoIllumination.py` 按地板、实体和 1,557 个灯光采样源生成 912 × 112 × 96 的三维光场和 1536 × 960 的连廊灯光表。遮雨和上方几何采样扩大到 4096 × 2560。地上各层取各自高度的光照，B1 保持人工照明。该光场提供遮挡、色温、漫射和局部反光的近似值。
- `TokyoConcourse.hlsl` 使用近景石材颗粒、勾缝、低频色差、木纹、金属拉丝与掠射反光。区分西厅暖木和东厅绿色金属，桥面单独调低反照率。Unity 的逐时天气、运行门扇、动态屏幕和角色不属于 Blender 静态预览。
- 运行时复用原有封闭物理场景。门扇外观与碰撞同步，关闭、门槛保护和目标支撑在 `TokyoLift.cs` 内处理。只有东京启用新逻辑。

### GitHub 预研

- [LTCGI 的 Unity 版本](https://github.com/PiMaker/ltcgi/blob/main/package.json)与工程接近。[项目许可](https://github.com/PiMaker/ltcgi/blob/main/LICENSE)中核心为 MIT，附带数据另有条款。其场景与着色器接入方式无法直接承接运行时生成的 HNG2 建筑。
- [Unity URP Volumetric Light](https://github.com/CristianQiu/Unity-URP-Volumetric-Light) 使用 MIT，支持 Unity 2022.3，属于渲染器扩展。当前需求侧重逐层静态灯光和遮挡，维持现有管线配置。
- [Unity Elevator scripts](https://github.com/gbagiryan/Unity-Elevator-scripts) 未确认明确的复用许可和本版本的私有物理场景兼容性。具体建模方向的候选项目和许可证见三份分区说明。未引入第三方运行依赖，复用工程中已有的几何导出、角色和天气模块。

## 2K 实机验收

验证根目录为 `D:\Projects\UmaViewer-AgentProjects\Tokyo-Gallery-20261226`。测试用本地已绑定动画的角色，调用正式自由探索控制器和物理场景，以 1/60 秒时步输入方向和步跑切换。每条路线只在起点放置一次，节点仅用于转向。定位点、电梯和阻挡单独验收。累计路程为实际水平位移，往返及重复覆盖的通道分别计入。

| 最终新增路线 | 条数 | 分段 | 角色行程 |
| --- | ---: | ---: | ---: |
| 两看台和梯厅 | 33 | 384 | 9,947.845 m |
| 地下公共区 | 7 | 139 | 859.299 m |
| 车站及直接横贯 | 5 | 95 | 2,955.588 m |
| 京王经 B1 到 JR 及逆向 | 2 | 312 | 4,093.988 m |
| 合计 | 47 | 930 | 17,856.721 m |

- `two` 以常规步速走通全部 47 条路线。发现西门弯道有贴片穿越，补五个机位，最终对照 `gallery/cross-west-2.png`。首轮合模还修过正门与主廊间的封墙、店面终点和接缝。
- `gallery` 为最终 DX11。长直段切入慢跑，转角提前减速，峰值约 20.55 km/h。319,924 个运动采样、最大单步抬升 0.1771 m、各节点最大三维偏差 0.0555 m。身体重叠、脚底失去支撑、头骨受阻及跟随相机穿挡的报告均为零。
- `paired` 为相同顺序 DX12，14 列记录全部一致。`companion` 为 DX12 加原有 28 条路线，合计 75 条 30,979.603 m，另检 8 处障碍的阻挡、步行起跳和跑动跨越。先跑旧路线时，新增路线的头骨动画 Y 高度与 DX11 最多差 0.005 m，其余 13 列完全一致。两组差异记录分别见 `comparison.json`。与原府中版对照的四条闭环指定字段一致，见 `audit-laps.json`。
- 37 个电梯停靠点逐个验证进厢、闭门阻挡、换层和出门，共 23,609 个时步。27 个定位点通过。`gallery/contacts.csv` 保存了 28 处主动接触与设计测点的原始结果。`surfaces.csv` 另按柜台不锈钢收边及亲子台门板校核。给茶机的接水盘在腰部突出 0.3055 m，实测以托盘外缘为准。扣除角色半径与 0.018 m 的控制器安全间距后，最大法向差约 5.6 mm，出现在西门斜置的闸机。
- `gallery/gallery-weather.csv` 覆盖 12 个地点的雨天及雪夜。另有 7 处、4 种天气的 28 张面部近照，见 `faces.csv`。同一日间条件下，雨天室内脸部亮度系数 0.9608，室外 0.72。日服、台服本地档案通过原版互切、天气、东京到阪神到札幌再返回东京、角色重新附着测试。
- 本机 NVIDIA GeForce RTX 5070 Laptop GPU，DX11 普通窗口 2560 × 1440，目标 60 FPS，VSync 关闭，URP 4× MSAA。`perf/summary.csv` 汇总 12 个位置，各预热 120 帧再采 480 帧。平均 59.97–59.99 FPS，最慢位置第 95 百分位帧时间 17.06 ms。草地为移动、其余为原地环顾。帧率有上限，未测全场极端条件或其他硬件。

## 复现

保留本机 Survey、Stand、Track、Park、Geodata 与旧版巡览，勿公开本地游戏资源或含参考网格的建模文件。构建日志、PNG 和帧表均在 QA 目录。以下命令按顺序执行，新的验收用独立标签。若将生成的 .blend、场地二进制、光照或 QA 输出用于继续开发，先保留当前快照。启动 Unity 编译前确认该工作树未被交互式编辑器占用。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Tokyo-Integrated-Source'
$q='D:\Projects\UmaViewer-AgentProjects\Tokyo-Gallery-20261226'
$prior='D:\Projects\UmaViewer-AgentProjects\Tokyo-Fuchu-20261226'
$py='D:\anaconda3\python.exe'
$blender='D:\Xiaoqi\Tools\Blender-5.2.6-LTS\blender-5.2.6-windows-x64\blender.exe'
& $blender -b --factory-startup --python-exit-code 3 -P Tools\TokyoBlender.py -- $q "$q\Tokyo-Gallery.blend" "$PWD\Assets\Resources\TokyoFuchu.bytes"
& $py -B Tools\TokyoConnections.py $q
& $py -B Tools\TokyoBake.py $q
& "$q\Build.ps1" -Tag review11 -Api 11 -Test '-tokyo-check -gallery -jog-aisles'
& "$q\Build.ps1" -Tag review12 -NoBuild -Api 12 -Test '-tokyo-check -gallery -jog-aisles -motion-only'
& "$q\Build.ps1" -Tag reviewAll -NoBuild -Api 12 -Test '-tokyo-check -all-venues -jog-aisles -motion-only -walk-jump'
& $py -B Tools\TokyoInteriorQA.py $q review11 review12 reviewAll
& $py -B Tools\TokyoGalleryReview.py $q review11 $prior
```

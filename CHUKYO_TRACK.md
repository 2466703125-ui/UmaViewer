# 中京 10007 · 改建后赛道与实跑路线

**长度偏差**　保留 10007 的闸位、终点、栏杆与可行走网格。沿模型内栏顶梁中轴向外偏移 1 m 的平面测线，草 A 一周比 JRA 长 **53.522 m**，砂道长 **51.616 m**。这是查看器的量取基准。按比例缩短单独一条测线会使起跑支线和栏杆错位。复核角色移动时使用实际规划长度，另列官方值。

| 路面 | JRA 一周 m | JRA 直线 m | JRA 高差 m | 模型 1 m 测线 m | 模型跑线高差 m | 模型终点两侧顶梁轴距 m |
|---|---:|---:|---:|---:|---:|---:|
| 草 A | 1705.9 | 412.5 | 3.5 | 1759.422 | 3.461 | 30.497 |
| 砂 | 1530.0 | 410.7 | 3.4 | 1581.616 | 3.341 | 24.553 |

## 现场基准

- [JRA 中京赛道介绍](https://www.jra.go.jp/facilities/race/chukyo/course/)记录了 2012 年 3 月重开后左回单环的长度、直道、高差及第三、四弯的螺旋线。采用改建后的草地 A 栏。旧场的 1,600 m 一周和 313.8 m 直道已经不适用。以[官方立体图](https://www.jra.go.jp/facilities/race/chukyo/course/img/pic_course_3d.jpg)核对草地 1,600 与 2,200 m 各自引道、砂地 1,400 m 草上发走与行进方向，以[弯道](https://www.jra.go.jp/facilities/race/chukyo/course/img/pic_course1.jpg)及[终点近照](https://www.jra.go.jp/facilities/race/chukyo/course/img/pic_course2.jpg)核对侧栏、草色与视线。仅作参考，工程未收录照片。
- [2025 年第二回中京养护公告](https://www.jra.go.jp/keiba/baba/overview/2025_2_chukyo.html)前四日为 A 栏，对应[该赛期记录](https://www.jra.go.jp/keiba/baba/archive/2025pdf/chukyo02.pdf)中 3 月 15、16、22、23 日。野芝上补播意大利黑麦草，内栏附近第三、四弯尚有磨损。砂层养护厚度 9 cm，沿用表面高程。后两日 B 栏外移 3 m，未在 A 栏上另加一圈。颜色、割草方向、压痕和颗粒表现均属视觉模拟。
- 真实中京没有独立障碍环道。障碍赛占用主道，JRA 列出 1–7 号置障，1、2、3、5、7 为 1.30 × 1.55 m，4 与 6 为 1.20 × 1.15 / 1.80 m。平地赛默认收起全部置障，切换方法及号位依据见 [草地置障](CHUKYO_HURDLES.md)。
- [JRA 英文数据](https://japanracing.jp/en/racing/go_racing/jra_racecourses/course_details/chukyo.html)交叉核实 A / B 一周及草砂宽度。游戏原生选择器含草地 1200、1400、1600、2000、2200，砂地 1400、1800。保留可选赛事与门型，JRA 另列的其余距离在本地选择器中缺少对应闸位。

## 复用审查

- [Track Generator 1.0.0](https://github.com/rob1997/TrackGenerator/blob/39d925917f0ae8bc03c5833ebade463afa0e7c51/Runtime/Scripts/Track/TrackGenerator.cs) 使用 [MIT 许可](https://github.com/rob1997/TrackGenerator/blob/39d925917f0ae8bc03c5833ebade463afa0e7c51/LICENSE)。[清单](https://github.com/rob1997/TrackGenerator/blob/39d925917f0ae8bc03c5833ebade463afa0e7c51/package.json)目标 Unity 2022.3，需 Collections 2.5.1、Splines 2.6.1。网格本身不绑定特定管线，生成器闭合单条等宽样条，无法保留实测分岔、非等宽横断面与原生光照 UV。未引入该包或其代码。
- 离线调用已安装的 [Shapely 2.1.2](https://github.com/shapely/shapely/blob/2.1.2/shapely/linear.py)，[BSD 三条款许可](https://github.com/shapely/shapely/blob/2.1.2/LICENSE.txt)。用于平面里程、三角面索引及线段净距，不随 Player 分发，不引入运行时依赖。直接复用工程已有米制采样、URP 14.0.12 地面、近景草叶与栏杆构件。中京单独生成方向场和路径。
- 对照了 [PLATEAU SDK for Unity](https://github.com/Project-PLATEAU/PLATEAU-SDK-for-Unity) 的 [4.3.0 清单](https://github.com/Project-PLATEAU/PLATEAU-SDK-for-Unity/blob/main/package.json)和 [MIT 许可](https://github.com/Project-PLATEAU/PLATEAU-SDK-for-Unity/blob/main/LICENSE.md)。该版要求 Unity 6000.3，依赖 Splines、Collections 和 Addressables 等包。当前工程采用 Unity 2022.3。沿用阪神 HNG2 地区网格、可视距离和物理分组接口，离线更新中京坐标、街区和高程。

## 从赛道网格到跑线

1. 从原生草地和砂地各两块网格取得内缘，按主环切线排序内栏。分别识别四条 UV 顶带，沿共用对角线配对顶面。固定栏共 971 段。缺口只在计长时以直线连接，最长 3.519 m，不往开口加隐形碰撞。轴线周长为草 1753.140 m、砂 1575.334 m。
2. 以模型草地终点标记 XZ = (-91.503, 16.650) 和砂道同侧对齐点 (-86.6352, -10.6095) 起算，沿左回方向量取。每约 0.6 m 回查原三角面高程。草、砂测线最高点距终点向前约 647.5 和 562.8 m，低点约 1401.2 和 1188.6 m。约 9.6 m 跨度中心差分的最大上坡为 1.743% 和 1.269%，与 JRA 描述的末直线约 2% 急坡存在差异。
3. 外栏统计按约 1 m 间距横截。草道 1753 个断面中 1612 个命中外栏，砂道 1575 个中 1521 个命中。引道和开口附近可能截到较远的分支，不能把轴距直接当作官方净宽。JRA 标称草 A 宽 28–30 m、砂宽 25 m。
4. 角色航点沿中轴外 1.05 m 的曲线约每 9 m 取一点，首尾重复。草道 196 段、砂道 176 段，每条弦按不超过 0.15 m 复查地表。按整条弦与生效栏杆三角形边缘的水平投影测距，草、砂最小距离 0.800 和 0.732 m，均未扣角色半径。
5. 地面与草叶方向场从 XZ = (-448, -384) 开始，草、砂各 1024 × 512 格，每格 1 m。文件 `Field.bytes` 内含 CKT1 头、栏位切换表及两层 RGBA 数据。这是米制方向场分辨率，独立于 2560 × 1440 画面分辨率。渲染沿用原网格，天气由原有控制器传递。

### 闸位和支线

按原闸的朝向从门前起跑，通过每个引道、并道或直线检查段。下表中的长度只覆盖检查段。砂 1400 m 的路线从草上发走，跨过一小段底层地面，再进入砂道。离线每 0.12 m 以内回查一次脚下的最高可用支撑面，全部支线抽样最大相邻高差 2.08 mm。

| 选择器距离 | 检查段 m | 航段 | 至生效栏最短距离 m | 收起的 rachi 组 |
|---|---:|---:|---:|---|
| 草 1200 | 169.00 | 24 | 4.969 | 01、02、05 |
| 草 1400 | 194.00 | 28 | 4.882 | 02、05 |
| 草 1600 | 387.99 | 55 | 4.604 | 01、05 |
| 草 2000 | 302.25 | 43 | 5.148 | 01、02、05 |
| 草 2200 | 244.00 | 35 | 5.120 | 01、02、05 |
| 砂 1400 | 328.00 | 47 | 5.511 | 02、04 |
| 砂 1800 | 258.05 | 37 | 5.823 | 01、02、05 |

栏组开闭按本地岔口与闸位推定。默认收起 01、02、05。按父物件识别同名子网格，让立柱、顶梁与投影一起切换。离场时还原各组原始状态。

## 丰明市与名古屋市绿区远景

[JRA 交通说明](https://www.jra.go.jp/facilities/race/chukyo/access/index.html)和[周边图](https://jra.jp/facilities/race/chukyo/access/pdf/map_chukyo.pdf)用于确认西南侧的名铁名古屋本线、中京竞马场前站和西入场门的关系。街道、车站周边建筑、铁路和水域来自 [OpenStreetMap](https://www.openstreetmap.org/copyright)，地形来自[日本国土地理院标高瓦片](https://maps.gsi.go.jp/development/ichiran.html#dem)。署名、许可与加工说明见 [CHUKYO-GEODATA.txt](CHUKYO-GEODATA.txt)。

- 以北纬 35.06674°、东经 136.98944° 为近似局部经纬坐标原点，最近高程样点为海拔 42.27 m。z11 的四张 DEM10B PNG 栅格在当地每像素约 62.56 m。地形网格按 24、72、144 m 分级，最外侧延伸至世界 XZ 各 ±9504 m。近处插值加密无法提高原高程的测量精度。远处无值海域按海平面着色。
- 按 [Twin Hat 轮廓](https://www.openstreetmap.org/way/496192082)西侧塔楼对齐 U = -222.2、N = 119.85。地理平面沿东偏北 35.1° 取 U 轴，场地 U 轴沿 Unity X 正方向偏向 Z 正方向 5°。独立检查了[雨棚轮廓](https://www.openstreetmap.org/way/1506903983)西端 U ≈ -283.6 m 与列车区域西边界 -289 m，差约 5.4 m。两者用途及边界有别，这只验证大体方位。
- 城区半径约 1410 m，共 10515 个简化建筑轮廓，其中 6564 个有高度标签。其余按层数和固定种子估高。屋面、窗格、色彩、道路宽度和 622 株外围树为示意。铁路与道路铺在地形上，未逐条重建立交、站内楼层或通往车站的可导航线路。
- 地形从原生地面最外轮廓以外起铺，同时扣除 U = -210 至 -5、N = 73.45 至 186 的看台后场和 U = -289 至 -210、N = 87 至 105 的列车区域，保留地下通道。模型共有 44 个分区、362573 个渲染三角面，地面碰撞 89389 面，建筑与树木实体碰撞 207687 面。道路标线和钢轨贴面沿用下方的地形支撑。

## 离线复现与角色复查

从独立工作树根目录运行。以下版本通过了逐文件复现校验。Python 3.12.7、NumPy 1.26.4、SciPy 1.13.1、Shapely 2.1.2。高程缓存脚本另用 Pillow、requests。所有测量输入及原始日志均留在本地测试目录。脚本生成的赛道、远景数据写回当前工作树下的 `Assets/Resources/Chukyo`。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Chukyo-Integrated-Source'
$qa = 'D:\Projects\赛马娘\Course-Test\Chukyo'
$py = 'D:\anaconda3\python.exe'
& $py -B -X utf8 .\Tools\ChukyoTrackSurvey.py "$qa\Survey" "$qa\Track"
& $py -B -X utf8 .\Tools\ChukyoContextData.py "$qa\Context"
& $py -B -X utf8 .\Tools\ChukyoContext.py $qa
```

- `Survey` 来自原生 `-course 10007 -chukyo-survey -chukyo-qa "<独立根目录>"`。重新导出请选新目录，保留既有快照。初次 JP 导出遇到同名栏杆合并，另以本机同场 TW 网格按父组补齐 10 份测量表，核对包围盒及重叠组坐标。现有 `TokyoSurvey(true)` 已按父组写出 `rachi_01_rachi_stringA` 至 `rachi_05_rachi_moveA` 及其高栏文件。资源版本变化时需重新比对测量值。
- `Track` 内的 `axes.csv` 为内栏轴，`profiles.csv` 为外移 1 m 测线，`widths.csv`、`clearance.csv` 为横断面和逐栏净距，`survey.json` 为统计。其余为整圈、支线、机位与里程审核计划。闸位来自 `Assets/Resources/CourseGates.json`。
- `Context` 的原始输入为四张 `dem-11-*.png` 和 `Chukyo.json`。齐备时完全离线。缺少时缓存脚本请求 GSI 与 Overpass，公开地图变动会改变输出。地形生成只读 `Chukyo.npz`。旧测试所留同内容的 `Fuchu.npz` 不参与生成。
- 在独立目录由上述原始缓存及 `Survey` 复算，`Chukyo.npz`、`Field.bytes`、`Toyoake.bytes`、`sections.csv` 和 9 份赛道测量与计划文件的 SHA-256 均与本机交付快照相符。

完成[角色实跑](CHUKYO_CHECKS.md)的 `laps,branches` 后，可逐帧比较记录高程与原始三角面，并复核每两个连续记录之间的扫掠线。最后一个参数换成相应 Player 记录目录。

```powershell
& $py -B -X utf8 .\Tools\ChukyoTrackRecorded.py "$qa\Survey" "$qa\Track" "$qa\Tracks1"
```

首轮 DX11 轨迹测试 `Tracks1` 在加入外围远景之前完成。4 个整圈及 7 个检查段共 154846 条实际角色记录，身体、支撑、头部与镜头标志全部通过。记录脚点相对导出网格的最大高程残差 0.00998 mm，连续移动线距有效栏最少 0.75344 m。此残差只度量两种本机数据的一致性。砂 1400 m 共取得草地 8029、过渡地面 301、砂地 9571 个支撑样本。原始测量与完整结果保存在 `Tracks1` 和 `Track/recorded-Tracks1.json`。

| 首轮实际角色 | 平面里程 m | 首尾水平距离 m |
|---|---:|---:|
| 草地小跑 | 1759.453 | 0.0378 |
| 草地跑步一档 | 1759.676 | 0.0225 |
| 砂地小跑 | 1581.612 | 0.0345 |
| 砂地跑步一档 | 1582.041 | 0.0725 |

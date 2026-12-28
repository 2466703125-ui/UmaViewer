# 京都竞马场看台和亮相场

本模块以 2025 年秋季京都第 3、4 回赛事期间为基准。主看台称为ゴールサイド（终点侧），原 Big Swan 的改造部分称为ステーションサイド（车站侧）。原始看台只用于测量方向和接地条件。成品保留原赛场 ID 10008、游戏的天气和人物控制，楼板、座椅、栏杆、植被和标牌全部由脚本生成。

## 空间依据和证据边界

| 项目 | 依据 | 本次建模 |
| --- | --- | --- |
| 改建范围 | [大林组工程记录](https://www.obayashi.co.jp/thinking/detail/project78.html) 和 [竣工作品](https://www.obayashi.co.jp/works/detail/work_2815.html) 列出 2020 至 2024 年工程、两楼各地下 1 层地上 7 层，改增建与翻修面积约 65,073 与 52,491 平方米 | 以竣工项目为准。终点侧主厅、车站侧旧主体分开建模。没有把初期媒体提到的六层方案当作竣工图 |
| 主楼尺度 | [安井设计说明](https://www.yasui-archi.co.jp/topics/topics_20241021-01/) 公布约 225 m 楼长、约 200 m 玻璃面和 25 m 无柱悬挑。[设计团队访谈](https://www.yasui-archi.co.jp/design-dialogue/design33/) 还给出背面木钢挑檐的 18 m 进深 | 终点侧宽 225 m，4F 主玻璃面按 200 m 布置，前支承线至玻璃基线 25 m，背檐 18 m。高度、侧向收阶和翼端角度均为推定 |
| 公众动线 | [JRA 看台平面](https://www.jra.go.jp/facilities/race/kyoto/rcmap/stand/pdf/stand.pdf) 和 [JRA 席区与实景照片](https://www.jra.go.jp/facilities/race/kyoto/seat/) 确认两侧相对位置、户外座席、4F 临场玻璃和高层观赛露台 | 终点侧公共 1 至 4F，车站侧 1 至 7F，四组双跑楼梯、2F 和 3F 连接廊、两侧楼层入口和静态电梯厅。平面网页会更新，售票类别以同期票表为准 |
| 座席和家具 | [JRA 2025 秋票表](https://www.jra.go.jp/ticket/seat/priceandmap/pdf/20250918_kyoto_pricelist.pdf)、[冈村项目](https://www.okamura.co.jp/casestudy/public/240715/)、[东理铺装实例](https://www.toli.co.jp/product/casestudy/case_id/131) | 绿色室外椅、蓝色车站侧座椅、桌板、包间、软垫、屏风和缓水蓝色地毯。位置、排距、桌型与色值按照片近似。没有套用后期座席图出现的 C 指定团体席 |
| 亮相场 | [安井作品照片](https://www.yasui-archi.co.jp/works/detail/671604/index.html)、[重新开放现场报道](https://keiba.sponichi.co.jp/news/20230422s00004048141000c) 与 [改建说明](https://news.netkeiba.com/?pid=news_view&no=228326) 支持有直段的新椭圆、周长由 129 m 调到 140 m、二层 360 度环廊 | 用 14.25 m 半径及两段各约 25.232 m 的直线使解析中线长 140 m，实际各段分配为估计。此处没有移用原圆形亮相场的大树。表盘仅表达旧树纪念钟，当前时间固定 |
| 楼层设备 | [东芝电梯案例](https://www.toshiba-elevator.co.jp/elv/case/new/303.html) 展示更新的电梯及自动扶梯设备 | 只表现电梯门、召唤按钮和楼层标识。公众层实际通过楼梯和坡道行走。未实现升降轿厢、活动扶梯、检票控制和真实投票功能 |

1F 与 2F 通向环廊的入口、坡道与外部站桥节点已对齐到本地工程。未公开的地下后勤区、终点侧 5 至 7F 专属内装、后台机房内部及管路没有开放。屋面天窗、折板、维护走道、机房、庭园和导视按结构关系补建，不能视作逐件实测或可施工图纸。天窗采用封闭屋面上的双坡玻璃与泛水基座，未开室内采光孔。屏幕内容、餐饮柜位和售票岛为静态概括。

## 工程坐标

以米为单位，Unity 平面使用 X、Z，Y 为高度。由原生 base01 长边和测量节点得到主轴约 −8.75°。U 沿比赛方向向终点侧增加，N 自跑道指向建筑背面。下式中的角度为正 8.75°。

~~~text
U = cos(a) X - sin(a) Z
N = sin(a) X + cos(a) Z
u = U + 153
n = N - 171
h = Y - 0.14
~~~

原生终点标记 (24.257, 0, 102.409) 换算至 (U,N) 约为 (8.396,104.907)，原生场地草地直道外沿约在 N=139，建筑沿用既有前场标高关系。依据跑道和旧建筑布置选取新楼基线，缺少独立的大地测量点，不提供绝对定位精度承诺。

- 两楼前广场和后场的整体台面范围是 U∈[−353,81]、N∈[168,315]。终点侧 U∈[−147,78]，车站侧 U∈[−350,−159]。台面顶面 Y=0.14。楼面相对高程依次为 0、4.8、9.6、15.84、21.30、26.76、32.22 m。
- 车站侧 2F 站桥口 (U,N,Y)=(−306,234,4.94)，开口宽 8 m。门外接续由 Tools/KyotoGate.py 单独完成。西侧附加缓坡全长 55 m，3 段各 17 m 斜面和两个 2 m 休息平台，高差 4.8 m。
- 亮相场中心 (U,N)=(−32,274)。二层木铺环廊沿曲线半径 22 至 27 m 范围放样，入口按宽 10 m 的两块楼板接入弧形平台。模型内里程包含接入和退出段，不能拿 Paddock-ring 或 Parade-line 的测试全长替代马匹绕行线的长度。
- HNG2 的 01 Kyoto 和 02 Kyoto 分组分别包含楼体、混合公共设施及地表，03 Kyoto | Glass 分组交给透明玻璃材质。行走面与阻挡面从相同的可见多边形输出。座席外形、靠背和扶手各自参与阻挡，踏步以可踩的顶面和底面分开。较小的远景组件按分组限距显示。

## 座席清单

| 分区 | 模型独立椅壳数 | 依据 |
| --- | ---: | --- |
| Smart A、B、C | 1,314 / 1,698 / 544 | 2025 年秋票表 |
| 4F A、B 指定席 | 576 / 586 | 同期票表 |
| 5F、6F 单人私席 | 904 / 404 | 同期票表 |
| 车站侧开放席 | 3,329 | 按可用长度、梯道和排距分配 |
| 合计 | 9,355 | 不含软座、活动椅、轮椅空间和长凳 |

JRA 同期票表列出 6,648 个可发售位置，口径包含指定团体位和轮椅类别，另有开放席不计入该表。上述 9,355 仅是模型的固定阶梯椅统计。另建车站侧 7F 的 19 间普通和 2 间宽包间、6F 的 11 组五人和 11 组四人 Horseshoe 桌。售票类别中的其余团体位没有逐一还原。各排分摊与走道位置记录于 Stand/seating.csv。

## 工具与许可

在 GitHub 预先检索了程序化体育场、楼梯、阳台、屋顶和 Unity 网格编辑器。

- [Building Tools](https://github.com/ranjian0/building_tools) 为 MIT，README 的 v1.0.13 标注 Blender 4.0 兼容。其建房和屋面工具不直接保存本项目的分面行走属性，也没有据此确认 5.2.6 兼容性。
- [ProBuilder](https://github.com/Unity-Technologies/com.unity.probuilder/blob/master/package.json) 调研时主分支的 6.1.4 要求 Unity 6000.0 和 Shader Graph 17.0.3，采用 [Unity Companion License](https://github.com/Unity-Technologies/com.unity.probuilder/blob/master/LICENSE.md)。本工程采用 Unity 2022.3.62f3c1 和 URP 14.0.12。
- 因此直接复用工作树的 HanshinBlender.py 几何原语、HNG2 导出和 TokyoStandAudit.py 碰撞流核对，无需额外依赖。没有复制外部项目或现场照片、第三方纹理和网格。导视沿用本机字体生成轮廓。

## 复验与交付

在京都工作树根运行以下 PowerShell。第一种方式单独生成看台并核对路径。第二种方式读已有整合资源，只在 QA 的 Stand 子目录中写报告。第三种方式生成 2560×1440 工作台检查图。工作台图只供检查几何和视线，玻璃与最终 Unity 光照不同。

~~~powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Kyoto-Integrated-Source'
$bl = 'D:\Xiaoqi\Tools\Blender-5.2.6-LTS\blender-5.2.6-windows-x64\blender.exe'
$qa = 'D:\Projects\UmaViewer-AgentProjects\Kyoto-20261226'
& $bl -b --factory-startup --python-exit-code 2 -P Tools\KStandAudit.py -- $qa
& $bl -b --factory-startup --python-exit-code 2 -P Tools\KStandAudit.py -- $qa 'Assets\Resources\KyotoYodo.bytes'
& $bl -b --factory-startup --python-exit-code 2 -P Tools\KStandAudit.py -- $qa --preview Goal-seats Roof-service Public-stands Station-7F Paddock-open
~~~

Tools/KyotoStand.py 的 build_kyoto_stand(qa) 由 Tools/KyotoBlender.py 载入。作为与 Player 的接口，它写出 Stand 下的 routes.csv、shots.csv、spots.csv、seating.csv、cover.csv。路线和机位均使用 Unity 世界坐标，朝向从 +Z 开始转向 +X。另存的 cover.csv 是旋转包络的阶梯近似，最终天气遮蔽由整合代码烘焙。

### 问题及检查结果

1. 首轮探针发现 7F 包间中线被柱挡住、东侧梯段首步和横廊交界处出现射线漏踩。移开中柱、首踏搭接 48 mm 后复核了两侧楼梯。
2. 首次 Unity 实跑的 Paddock-ring 第 1 段在 (5.642,4.940,247.021) 附近停住。白色压边高出了 125.5 mm，初版体积探针只到离地 210 mm。把开口范围的收边下降、按实际曲线节点重铺连桥，同时把校验最下端延伸至离地 48 mm。
3. 补查室内和露天各纵向梯道。4F 玻璃压顶过宽，若干梯口有浮点接缝。已缩回窗台，首级搭接 22 mm，末级用跨缝防滑金属条收口。另将过于靠近挡墙的 Goal-seats 机位移到前场，Roof-service 机位用于检查屋顶。
4. 独立 Blender 导出共有 98 组，1,185,765 个绘制三角形，7,808 个可行走三角形，729,312 个阻挡三角形。每个物理三角形的顶点和绕序都与可见流进行了逐项比对。
5. 以不超过 111 mm 的采样间距，18 条主要路线双向共 45,964 次支撑和身体采样，13 个导航点按起止及双方向计 52 次，103 条补充梯道双向共 31,956 次。三项合计 77,972 次，当前几何失败数 0。最高相邻落差 183.5 mm。报告见 Stand/stand-export-routes.csv、stand-aisles-routes.csv 和对应 faults 表。
6. 103 条补充梯道属于 Blender 几何检查，未逐条安排角色实跑。整合 Player 的 Walk1/routes.csv 在 18 条主路线及 16 条返回路线中通过了 33 条。修复后 Cross/routes.csv 的 Paddock-ring 实跑通过 72 段，终点相差 0.0408 m。两轮合并取各路线最新记录，34 项共跑 4,552.558 m，最大终点差 0.0512 m。Cross/stops.csv 的 13 个看台导航点落地、头顶、身体和视线均通过。探针不能代表所有镜头距离、跳跃、座椅间的横向挤行或未采样的边角。

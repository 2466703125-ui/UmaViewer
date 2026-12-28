# 京都 10008　弁天池、障碍与内场地道

## 依据与边界

采用 2025 年秋第三回京都前九日 A 栏位。平赛草坪为野芝补播意大利黑麦草，障碍道只用野芝。[JRA 第三、四回马场概要](https://www.jra.go.jp/keiba/baba/overview/2025_3-4_kyoto.html)给出了栏位轮换和 9 月养护情况。[JRA 改修后赛道说明](https://www.jra.go.jp/facilities/race/kyoto/course/)确认 2020 秋至 2023 春没有大规模改变跑道形状，普通障碍环线和大障碍支线公称周长分别为 1413.8 和 1399.8 米，标称宽度 23 和 20 米。实际模型依原有跑道净宽安排横跨长度，不能把下表最后一列视为 JRA 现场丈量。

[清水建设 2023 年马场竣工记录](https://www.shimz.co.jp/works/jp_lei_202303_kyotokeiba.html)、[安井建筑的改建说明](https://www.yasui-archi.co.jp/wpctrl/wp-content/uploads/2021/04/Yasui_project_booklet_WORKS.pdf#page=6)和[京阪沿线介绍](https://www.keihan.co.jp/visiting/spot/detail/197.html)可交叉核对看台、池面和喷泉的相对关系。岛上鸟居的存在可由[改建前现场照](https://ameblo.jp/muskrat/entry-12635710002.html)及[改建后淀宿采访](https://kyotopi.jp/articles/Q5kcy)前后互证。岛上旧木结构和踏步平台沿用原场景。两组喷泉的位置、喷型、泵管，门楣字样、绳饰、踏石、护网截面、救生圈、植物品种、色彩及路肩细节均为设计推定。2025 年重新开放的[公园地区](https://www.jra.go.jp/news/202509/092701.html)没有被移植到马场内池周围。导览中“弁天岛”通过独立定位点进入，自由探索不代表公众可在现实中进入这里。

## 障碍标定

JRA 的[京都 Jump Stakes 说明](https://www.jra.go.jp/keiba/race/100.html)确认正面三个障碍、对面第四障碍之后分岔。大障碍支线依次越过树篱和上落跳台。原图按当地右回方向标定。下表全部为米，X、Z 为 Unity 位置，Y 为局部地面，纵深为顺行方向。

| 号 | 类型 | X | Z | Y | 官方高度 / 纵深 | 模型横宽 |
|---|---|---:|---:|---:|---:|---:|
|1|树篱|−234.536|91.121|0|1.40 / 1.80|16.840|
|2|水濠|−128.104|75.159|0|1.20 / 3.70|16.840|
|3|树篱|38.047|50.241|0|1.40 / 2.40|16.840|
|4|树篱|−17.183|−122.146|0|1.40 / 1.70|16.840|
|5|竹柵|−196.329|−125.752|0.382|1.20 / 1.85|16.840|
|6|树篱|−305.122|−126.179|1.084|1.40 / 2.40|16.840|
|7|转弯树篱|−441.088|9.724|0.205|1.40 / 2.40|16.840|
|8|支线树篱|−201.615|−107.985|0.416|1.50 / 2.90|12.546|
|9|跳台|−305.122|−101.060|1.082|0.80 / 15.90|14.900|

1 至 8 号位置取自本地原横梁的最小外接矩形。每处 473 个落脚点拟合承托平面，7 号外缘同时采样邻接地面，全体最大高程残差约 2.86 毫米。该残差描述本地拟合，不能代表实地测绘精度。2 号自实心篱中心向前 0.5 至 3.2 米为水槽，使用浅水膜和三侧实体边石，保留原草地承托。9 号位置取普通道 6 号同一 X 处的支线中心，非实地测点，台面可落脚。10 号为直道临时障碍，常态不放置。未模拟真实水深、流体力学或完整障碍赛事规则。

## 内场与地道

- 从两块地面围出的孔洞提取水域，保留两处岛形缺口。水位 −1.43837 米，扣除缺口的模型水面约 58,267 平方米，外岸 1,253.37 米。按原围网 7 个部件构造带柱脚、横管、斜撑和近景细网的围护，避开两块大屏及服务开口后约 1,069.65 米。仅主体为实体阻挡。水面不可站立。岛上六处树位与鸟居从原模型重新标定，另有 12 株西侧补植及 658 处岸边草木。细叶、籽穗及石屑按距离显示。
- 原有内场端墙仅移除 base04 的 1920–1921、1929–1930、1966–1967 和 1971–1972，均从 0 计数且含末端。东侧地道使用 base_lm00 的 731–734 及 703–708 坡道。池畔地道使用 1087–1088、1089–1094 和通向地平的 1095–1096。沿用斜面原三角对角线加 17 毫米面层，以三次 Hermite 曲线连接深度相同的端点，附底座、挡墙、顶板、导向条、排水条、梁、灯罩与管线。36 盏区域灯仅用于 Blender，Unity 通过材质表现灯具。
- 两组端点配对、地下走向、墙材和照明均是重建设计，尚无改建后施工图确认用途。因此使用中性名称。QA 子目录 Horse 沿用项目目录约定。巡场路和地下道保持双层各自独立的支撑面。
- Park/old-beams.csv 共 1266 个原三角面，1–8 标识旧障碍，100 为护岸，101 为旧围网，102 为鸟居纸片。Horse/old-beams.csv 为 8 个封口面。两个表均仅用于场景副本的定点替换。

## 重现及验收

在京都隔离工作树执行，先用京都本地测绘器产生 Survey。外部 Python 需要 NumPy、SciPy、Shapely 2.1。Blender 检查脚本重开工程，比较两次导出的解压字节流，并从真实几何建立 BVH。

```powershell
$qa = 'D:\Projects\UmaViewer-AgentProjects\Kyoto-20261226'
$blender = 'D:\Xiaoqi\Tools\Blender-5.2.6-LTS\blender-5.2.6-windows-x64\blender.exe'
& D:\anaconda3\python.exe -B Tools\KyotoParkSurvey.py $qa
& D:\anaconda3\python.exe -B Tools\KyotoCrossing.py $qa
& $blender -b -t 4 --factory-startup --python-exit-code 3 -P Tools\KyotoParkCheck.py -- $qa
& $blender -b -t 4 --factory-startup --python-exit-code 3 -P Tools\KyotoParkCheck.py -- $qa --crossing-only
& $blender -b -t 4 --factory-startup --python-exit-code 3 -P Tools\KyotoParkPreview.py -- $qa BentenGate LakeFence EastCutLining LakeCutPortal
```

独立 Blender 工程核查结果如下。内场 153 组 663007 三角形，地道 6 组 16524 三角形，均无小于 10⁻⁹ 平方米的三角面，重开后 HNG2 解压内容相同。Park/profile-check.csv 核查 8 处共 104 个横断面。Horse/clearance.csv 对东侧和池畔地道各方向分别检查 1122 与 1207 个点，支撑连续，中心线最低净空为 2.487 和 3.582 米。Park/routes.csv 含 1352.66 米连续巡场路、10.94 米岛上通道及 12 米跳台顶面。Horse/routes.csv 含地道往返，含两头引道各长约 115.12 米及 123.68 米。以上是几何预检。角色、镜头和天气以整合版 Unity 验收日志为准。Blender 2560×1440 预览仅含自制层与本机地表定位参考。

## GitHub 兼容性

评估了 [Stylized Water Shader](https://github.com/bmjoy/Stylized-Water-Shader-Unity-URP)（MIT，作者仅测试 Unity 2021 URP，折射依赖 Opaque Texture）、[InfiniteGrass](https://github.com/Youssef-Afella/UnityURP-InfiniteGrass)（MIT，动态绘制，需接入图层与天气）、[tree-gen](https://github.com/friggog/tree-gen)（GPL-3.0，未验证 Blender 5.2 插件兼容）及 [procedural-roads](https://github.com/PolsCommits/procedural-roads)（MIT，Unity 编辑器路段变形）。这些方案未直接提供当前 Unity 2022.3、URP 14 工程的 HNG2 面级碰撞、私有物理场景与天气遮蔽对接。实际直接复用本项目的 HanshinBlender、HanshinVision、TokyoParkSurvey 与固定障碍构造方法，未复制外部实现或媒体。

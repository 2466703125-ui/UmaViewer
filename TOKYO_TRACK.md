# 东京 10006 · 府中的地面、栏杆和实跑线

适用场地是本机 TW 导出的东京 10006。保留原网格、原生光照贴图和可跑坡面。视觉基准取 2025 年春季第二回东京前六个比赛日的 A 道。赛道几何、分岔和标高取自该游戏模型，缺少现场控制点，不能用于实地放样。

## 现场资料与取舍

- [JRA 东京赛道介绍](https://www.jra.go.jp/facilities/race/tokyo/course/)列出了左回赛道的长度、宽度、高低差及末段上坡。主直道草地 525.9 m、砂地 501.6 m。[官方立体示意](https://www.jra.go.jp/facilities/race/tokyo/course/img/pic_course_3d.jpg)和[平面示意](https://japanracing.jp/en/racing/go_racing/jra_racecourses/course_details/img/tokyo_im01.gif)用于检查四弯顺序、对面直道与发走支线。
- [第二、三回东京马场概要](https://www.jra.go.jp/keiba/baba/overview/2025_2-3_tokyo.html)和[第二回逐日记录](https://www.jra.go.jp/keiba/baba/archive/2025pdf/tokyo02.pdf)确定 4 月 26 日至 5 月 11 日的 A 道窗口。平地野芝上补播意大利黑麦草，障碍场为野芝。砂层养护厚度为 9 cm，沙粒特征见 [JRA 砂地断面](https://www.jra.go.jp/keiba/baba/dirt/)。沿用既有地面标高，未向上叠 9 cm。B、C、D 道向外移栏 3、6、9 m，未在此版本拟造新栏位。
- [5 月 11 日 NHK 英里杯](https://www.jra.go.jp/datafile/seiseki/g1/nmc/result/nmc2025.html)及[现场照片](https://www.jra.go.jp/datafile/seiseki/g1/nmc/result/photo/2025-2.jpg)用于比较近草层次、顶梁轮廓和栏色。[6 月 22 日场内开放记录](https://www.ishitomo.net/blog/?id=738)只作砂面和踩踏痕迹参考，当日已换道。外部照片未随工程分发。

## 三种量距

[JRA 施行规程第 64 条第 2 款](https://www.jra.go.jp/company/about/law/pdf/07.pdf#page=23)以距内栏向外 1 m 处量平地赛道一周，宽度从内栏量到外栏。模型中用内栏顶梁中轴代替量距原点。角色路线再外移 5 cm，按约 9 m 的弦段驱动。下表单位为米，各行保留各自的取样条件。

| 量 | 草地 | 砂地 |
| --- | ---: | ---: |
| JRA 一周 | 2083.1 | 1899.0 |
| 模型地面内边界 | 2071.447 | 1899.377 |
| 模型内栏中轴 | 2080.305 | 1898.398 |
| 中轴向外 1.00 的平面参考线 | 2086.566 | 1904.676 |
| 参考线与 JRA 差值 | +3.466 | +5.676 |
| 参考线上原三角面的空间折线 | 2086.589 | 1904.679 |
| 中轴向外 1.05 的连续线 | 2086.880 | 1904.990 |
| 角色目标折线的平面长度 | 2086.637 | 1904.675 |
| JRA 全场高低差 | 2.700 | 2.500 |
| 角色目标折线上实测高低差 | 2.376 | 2.500 |
| JRA 宽度 | 31–41 | 25 |
| 模型终点内外顶梁中轴距 | 34.782 | 25.730 |

终点标记为 `(-217.2498, 0, 178.6262)`。世界 XZ 平面中的草地参考线从终点投影沿约 `(-0.99937, -0.03559)` 出发，按左回闭合。草道距终点 460 m、300 m 处相对标高约为 -1.957 m 和 0 m，实测爬升约 1.96 m。原模型与官方一周长度有偏差，保留游戏坐标系以维持地面、栏位、起点和终点配准。

在平面求并集时只对轮廓做毫米级对齐，内栏追踪跳过非标拼角。草地中轴有 1.73、1.21、5.59 m 的三处间隔，砂地为 1.60、3.95 m。仅量距时直连，间隔处不添横梁或碰撞。横截面从每个内栏采样点沿法线搜索 12–60 m 范围内最近的同类外栏。草地命中 2005 / 2080，砂地 1820 / 1898。支线开口处可能取到支线外栏，未命中留空。

## 整圈与起跑合流

`Track/routes.csv` 的 `lap-turf`、`lap-dirt` 都从终点附近起跑，末行重复首点。两条路线共用默认组态，收起 `rachi_01` 和 `rachi_05`。离线每段最长 0.15 m 取样，草地 13921 点、砂地 12721 点都能在对应原三角面上取得高度。按折线量至有效栏投影边，最小距离为 0.791 m 和 0.674 m，分别落在单侧的 `fence07_H` 与 `fence02_H`。该测量未扣除角色半径。

`Track/branches.csv` 单独列出起跑至合流的局部验证段。各组开闭按本机栏网和通行空间推定，实际切换由 `TokyoVenue.cs` 负责。表内里程是检查区段的长度。

| run | 收起 rachi 组号 | 校验长度 m | 最小平面净距 m | 地表样本 |
| --- | --- | ---: | ---: | ---: |
| turf2000 | 05、07 | 599.86 | 2.42 | 5069 |
| turf1800 | 01、05 | 325.84 | 1.92 | 2729 |
| turf1600 | 05 | 156.02 | 2.28 | 1321 |
| dirt1600 | 04、06、08 | 245.04 | 1.63 | 2066 |

四条支线按不超过 0.12 m 采样。砂地 1600 m 从草地出发，合流时有 19 个点仅由 `base_lm` 过渡带支撑。相邻样本最大高差 6.4 mm。离线量测不涵盖角色动画、镜头及实际步进，运行结果另看 Player 各轮 `routes.csv`。

## Player 复查

本地 `full3`（Direct3D 11）和 `peer3`（Direct3D 12）均为 2560 × 1440，每轮八组轨迹共 134571 个步进样本。运行记录的身体、支撑、头部和镜头检查均通过。两份记录按 `TokyoTrackRecorded.py` 统计的各项指标相同。每步足底坐标重新投影到原始三角形，最大垂直残差 0.01371 mm，接近 CSV 数值精度。相邻记录之间按线段检查，最长一步的水平距离 0.19951 m。

| 实跑组 | 步数 | 行程 m | 距目标终点 m | 至生效栏最小平面距离 m |
| --- | ---: | ---: | ---: | ---: |
| lap-turf | 21989 | 2086.631 | 0.040 | 0.811 |
| lap-dirt | 20074 | 1904.699 | 0.029 | 0.698 |
| pace-turf | 10508 | 2086.821 | 0.015 | 0.876 |
| pace-dirt | 9596 | 1905.000 | 0.032 | 0.815 |
| turf2000 | 32730 | 599.822 | 0.039 | 2.421 |
| turf1800 | 17782 | 325.796 | 0.044 | 1.915 |
| turf1600 | 8520 | 155.971 | 0.045 | 2.284 |
| dirt1600 | 13372 | 244.987 | 0.048 | 1.628 |

砂地 1600 m 的实跑段含草地 5280 步、砂地 7967 步和过渡带 125 步。各组机位复核图、`avatar.csv` 与 `routes.csv` 在对应的 Player 输出目录中。

## 渲染和碰撞边界

- `TokyoTrack.cs` 在场地加载后为四个现有地面网格添加局部细节材质。复用[工程内既有的 CC0 草地和砂地贴图](README.zh-CN.md)，共享 `Cycle`、`Wind` 和 `WalkerProjection`。晴阴雨雪、时段、行走投影由场地主控传入。没有注册全局渲染功能，退出时释放新增的材质、网格、贴图及对象。
- `TokyoTrackPlan.bytes` 为 GZip 压缩的 TKS2 数据。两层 1024 × 512 线性 RGBA8 共 4 MiB，每格 1 m。RG 记录定点横向距离，BA 保存含覆盖权重的局部切向。每隔 0.5 m 对照 1.05 m 路线取样，草地 4174、砂地 3810 个位置均有方向。横向绝对误差第 95 百分位为 6.56、7.57 cm，朝向误差为 0.276°、0.305°。割草交替幅宽 3.6 m、整砂行宽 2.1 m、耙齿节距 68 mm、蹄印与磨耗分布均为视觉估计。
- `TokyoTrackGrass.cs` 的 3 m 和 6 m 分块分别最多显示 24、34 块。单叶根部回查原网格，排除砂面、遮挡铺装与一号水沟。近处七顶点弯叶和根部遮蔽使用同一位置种子，远层每叶五顶点。过渡距离按相机计算，普通更新分帧生成，立即拍照可请求同步补齐。草叶没有实体碰撞。
- `TokyoTrackRails.cs` 只解析有效的 `fence01_H` 至 `fence08_H`。上表面按 UV 带分组，共边三角形配对，排除没有纵向跨度的端盖。1553 段去重 6 段后得到障碍场 384、砂地 489、草地 674 段。复用 `HanshinRailwork` 生成包边、连接套和端头。名义 80 mm 原栏加左右各 4 mm 的包边，最高面高出原顶 2 mm。1547 条 `RailTops` 提供世界坐标供行走控制器使用。保留原杆和支撑的碰撞，活动栏完全沿用原生网格与组态，未烘入固定栏顶。

## 复用评估

目标工程为 Unity 2022.3.62f3c1、URP 14.0.12。以下项目在开发前核对过许可证和接口。未引入新的 Unity 包或复制外部实现。

| 项目 | 许可与版本 | 处理 |
| --- | --- | --- |
| [UnityURP-InfiniteGrass](https://github.com/Youssef-Afella/UnityURP-InfiniteGrass) | MIT，2022.3.0f1、URP 14.0.7 | 对应主版本，需额外的全局遮罩和 Renderer Feature。本场使用局部地面取样。 |
| [SplineMesh](https://github.com/methusalah/SplineMesh) | MIT，2021.1.0f1 | 面向样条变形，未标明适配目标 URP。保留原三角面的实际折点。 |
| [FenceLayout](https://github.com/AndyFenwick/FenceLayout) | MIT，2017.1 / 2019.3 | 编辑器布置工具，运行时直接以原栏网配对。 |
| [Shapely](https://github.com/shapely/shapely/blob/2.1.2/LICENSE.txt) | BSD-3-Clause，2.1.2 | 离线求轮廓、法向交点和段间最近距离。 |
| [Matplotlib](https://github.com/matplotlib/matplotlib/blob/v3.9.2/LICENSE/LICENSE) | Matplotlib License，3.9.2 | 仅离线绘制检查图。 |

## 本地复测

先以相同资源模式导出 `TokyoSurvey` 的 `Survey`，准备同级 `Park/jumps.csv`。下列 PowerShell 命令在工作树内重建图集并更新独立校验目录。已验证环境为 Python 3.12.7、NumPy 1.26.4、SciPy 1.13.1 及上表所列 Python 库。绘图需要中文字体。最后两条命令要在对应 Player 实跑结束后执行。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Tokyo-Integrated-Source'
$project = 'D:\Projects\UmaViewer-AgentProjects\Tokyo-Fuchu-20261226'
$python = 'D:\anaconda3\python.exe'
& $python -B -X utf8 Tools\TokyoTrackSurvey.py "$project\Survey" "$project\Track"
& $python -B -X utf8 Tools\TokyoTrackChecks.py "$project\Survey" "$project\Track"
& $python -B -X utf8 Tools\TokyoTrackPlots.py "$project\Survey" "$project\Track"
& $python -B -X utf8 Tools\TokyoTrackRecorded.py "$project\Survey" "$project\Track" "$project\full3"
& $python -B -X utf8 Tools\TokyoTrackRecorded.py "$project\Survey" "$project\Track" "$project\peer3"
```

`survey.json`、`profiles.csv` 和 `widths.csv` 保存量距依据。`checks.json`、`beams.csv` 和 `branch-clearance.csv` 保存顶梁、地表分区及各活动栏净距。`shots.csv` 给出九个实机机位。`track-profile.png` 和 `track-branches.png` 分别展示全场平面与标高、支线与活动栏。`recorded-*.json` 保存实跑重新投影及净距结果。全套原始三角网和验收输出保留在本地检查目录。

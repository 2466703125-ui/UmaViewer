# 中京竞马场看台与公共区

场地为 10007 中京。目标是 2012 年恢复举办赛事之后的飞马看台（Pegasus）与双帽看台（Twin Hat），以 2560 × 1440 检查。看台、亮相圈及展车固定在场地坐标上，草地栏位变化不移动建筑。

## 参照与取舍

| 依据 | 可核实的内容 | 本版应用 |
| --- | --- | --- |
| [日本建设业联合会中部支部 2015 年第 18 期第 5 页起](https://www.nikkenren.com/about/pdf/tyuubu/Mugen2015_vol.18.pdf#page=5) | 2012 年 3 月 3 日重新开放。飞马主楼矩形部分长 120 米、深 31.5 米，后方扇形突出，屋面悬挑 37 米，构件按 7.5 米分段 | 16 跨屋架、向赛道伸出的钢桁架、波形膜檐、光伏板和后部观景廊 |
| [山下设计竣工资料](https://www.yamashitasekkei.co.jp/project/post_4/)与[运营方看台资料](https://www.meikei-nhr.co.jp/shisetsu/pegasus.html) | 地下 1 层、地上 6 层，飞马 2,729 席，两座看台合计约 4,800 席 | 飞马 2,729 把观赛椅，双帽按差额估算 2,071 把。映像厅、媒体席与展车座位另计。各排分配依通道净宽调整 |
| [JRA 全场导览](https://www.jra.go.jp/facilities/race/chukyo/rcmap/)与[楼层图](https://www.jra.go.jp/facilities/race/chukyo/rcmap/stand/pdf/stand.pdf?version=202611) | 两翼、玻璃观赛区、映像厅、售票处、餐饮与亮相圈的相对位置 | 两翼六层通廊、三组折返梯、挑空中庭、跨 2 至 4 层的阶梯映像厅、带窗回场廊和亮相圈双围栏 |
| [运营方座席照片](https://www.meikei-nhr.co.jp/seats%26lights.jpg)、[JRA 车站照片](https://www.jra.go.jp/facilities/race/chukyo/rcmap/img/pic_outer_panorama.jpg)与[2023 年现场照片](https://girls.jbis.or.jp/2023/08/post-d33b-1.html) | 露天席配色、名铁全景列车的红色车身、前部展望席和上层驾驶室 | 前后端车可从站台进入，含窗框、座椅、转向架和轮组。中间车关闭，列车静态展示 |

GitHub 预研检查了 [a3geek/CityBuildings](https://github.com/a3geek/CityBuildings/blob/9395f90b290022ca646a55f4e30156107f79e27d/Assets/CityBuildings/Scripts/Creators/Builder.cs)，采用 [MIT 许可证](https://github.com/a3geek/CityBuildings/blob/master/LICENSE)，[工程版本](https://github.com/a3geek/CityBuildings/blob/master/ProjectSettings/ProjectVersion.txt) 为 Unity 2018.3.14f1。未确认其能在本项目 Unity 2022.3、URP 14 下直接生成分层人行面、空洞与对应阻挡面。沿用项目的 HanshinBlender 导出器、阪神建筑着色器、东京体素光照和切场回收逻辑，未导入外部模型或代码。

## 测量与近似

以运行时三角形的 Unity 世界坐标为准，单位为米。设 `c = cos(5°)`、`s = sin(5°)`，则 `U = cX + sZ`、`N = cZ - sX`。建模原点为 `(U,N,Y) = (-126,74,0.145)`。Blender 使用 Z 轴朝上，导出时交换轴并反转三角形绕序。

| 定位项 | 原网格实测 | 重建值 |
| --- | --- | --- |
| 飞马檐面横向范围 | `base01` 的 U 约为 −125.80 至 −7.01 | −126 至 −6，按公布长度拓宽约 1.21 米 |
| 双帽檐口横向范围 | U 约为 −209.90 至 −127.58 | −210 至 −129，跨度较原网格短约 1.32 米 |
| 西端八角塔中心 | U 约为 −222.22，N 约为 119.85 | U 为 −222.20，N 为 119.85 |
| 旧展车外壳 | `base04` 另绕 −8°，该坐标系下车身纵向 77.46 至 139.84，横向 105.62 至 108.57 | 车中心线横坐标 107.094，车站占地纵向约 76.40 至 140.90，保留原生棚顶与支柱 |

这些差值反映新旧模型之间的差异。实地标高、逐排尺寸、店铺内装、站台台阶和后场绿化按场地可用空间估计。公共楼层间隔取 5.04 米，每跑楼梯 16 级，每级 0.1575 米。地下坡道在 U 为 −119、N 为 140、Y 为 −4 米处与内场通道对接，升到 U 为 −81 的平台。观景窗后的工作区、设备塔、商店和驾驶室不开放，未模拟升降机或商用设备运行。

## 资源与复现

- `Assets/Resources/Chukyo/Stand` 提供 HNG2 建筑、室内光照、遮蔽深度、九个站点及测试计划。`Binding.json` 记录原生 `base01` 和 `base04` 中需替换的三角序号闭区间。载入时检查单子网格、面数和索引区间，复制后裁剪。切场时还原原网格与观众显示状态。若资源版本重排三角形但数量未变，需要重测区间。
- `Assets/Scripts/ChukyoStand.cs` 装配建筑与玻璃材质。中京材料单独设置 `_ChukyoStandFrame`，东京仍使用原始坐标。`Cover.bytes` 是四方向 4096 × 2560 高度图，包含保留车站棚顶的投影。地下遮挡在载入时叠加。`Lights.bytes` 从 1,024 组灯位烘焙 512 × 148 × 104 的局部光场。
- 自制网格共 34 组、715,379 个可见三角形、4,546 个可走三角形和 464,762 个阻挡三角形。碰撞取自面属性，玻璃、座席、扶手和楼梯开口分别建模。重开 `Stand/ChukyoStand.blend` 单独导出，`District.bytes` 的 SHA-256 与 Player 构建输入均为 `f9c7df95585b1979ddb869c8f42f69ffde441e8ffaec3117ab2e28a13bcd6384`。另从建模脚本重新生成七份资源和计划，逐文件比对一致。
- 本地 QA 根目录为 `D:\Projects\赛马娘\Course-Test\Chukyo`。`Stand` 下保留可编辑工程、`layout.json`、`seats.csv`、`lights.csv`、`authored.csv`、`HNG2.csv` 及两组 `geometry.csv`。工程只含自制层。原生场地从本机资源载入，生成前在 `Survey` 下准备 `base01`、`base04`、`base_lm00`、`base_lm01` 的 `-triangles.csv` 测量表。
- 使用 Blender 5.2.6 LTS、Windows 的 Yu Gothic Bold 和 Arial Bold 字体、带 NumPy、SciPy 和 Numba 的 Python。字体只在建模时从系统读取，保存时可能提示跨盘路径不能相对化。仓库内需保留 `Tools/HanshinBlender.py`、`Tools/TokyoIllumination.py` 和五个 `Tools/ChukyoStand*.py`。

以下命令用独立预览目录核对产物。要直接重建仓库资源，同时去掉头两步中的 `--preview` 并将 `$src` 指向 `Assets\Resources\Chukyo\Stand`。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Chukyo-Integrated-Source'
$qa = 'D:\Projects\赛马娘\Course-Test\Chukyo'
$src = "$qa\Stand\preview"
$bl = 'D:\Xiaoqi\Tools\Blender-5.2.6-LTS\blender-5.2.6-windows-x64\blender.exe'
$py = 'D:\anaconda3\python.exe'
& $bl -b --factory-startup --python-exit-code 3 -P Tools\ChukyoStand.py -- $qa --preview --qa
& $py -B -X utf8 Tools\ChukyoStandBake.py $qa --preview
& $py -B -X utf8 Tools\ChukyoStandThrough.py $qa $src
& $bl -b --factory-startup --python-exit-code 3 -P Tools\ChukyoStandQA.py -- $qa $src "$qa\Stand\Through\links.csv"
```

## 实跑与修订

首轮 `Stands1` 中，双帽五楼进场时在首段目标前约 0.134 米停住，亮相圈入口另有 6 帧支撑异常。调整双帽末排与通廊的间距，亮相圈路线改从柱侧的实际开口穿行。随后将展车对齐原站棚并移除重复车身，增设东门过渡坡面，去掉穿过映像厅座席与中庭挑空的立柱、梁和悬空灯。未缩小角色碰撞体。

以 `Stands3d12` 和 `Through3d12` 为例，Unity 2022.3.62f3c1、Direct3D 12、2560 × 1440，动画角色 1001，缩放 0.9829、半径 0.2752 米、皮肤余量 0.018 米。每个方向仅在起点放置，生产控制器依次走完各段。下表用 `audit_links.py` 校验原始移动记录，水平里程会重复计算重合路径。

| 计划 | 方向数 | 移动步 | 水平米 | 结果 |
| --- | ---: | ---: | ---: | --- |
| `Stand/links.csv` | 48 | 76,513 | 4,010.6485 | 身体、支撑、头部及镜头异常位均为零。四处门洞双侧共 8 次实体接触，最大绝对偏差 0.00002 米 |
| `Stand/Through/links.csv` | 6 | 38,549 | 1,865.7762 | 完成展车至双帽三楼、亮相圈至飞马五楼、前场至六楼往返。单程约 434、247、252 米，最大单步升降 0.165 米 |

Blender 的 BVH 几何预检按约 0.091 米步距检查上下层支持和壳体净空。它与 Player 实跑分开统计。以上验收只覆盖记录中的通行方向和角色体型，未逐排测试全部座位缝隙，也未逐帧检查衣饰与尾部。

```powershell
$audit = Join-Path $HOME '.codex\skills\umaviewer-racecourse\scripts\audit_links.py'
& $py -B -X utf8 $audit 'Assets\Resources\Chukyo\Stand\links.csv' "$qa\Stands3d12" --probes 4
& $py -B -X utf8 $audit "$qa\Stand\Through\links.csv" "$qa\Through3d12"
```

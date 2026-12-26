# 阪神 10009 · 春季 A 道和内场

本地版本基于 `feature/hanshin-vision` 的 `f7212647`。保留现有赛场切换、角色、跟随镜头、天气、室内补光和记分屏。主场景采用 2025 年春季重新开放后、使用 A 道的一次阪神赛期。场地尺寸、历史航片的适用范围、现地路线和各障碍规格见[参考与推定](HANSHIN_INFIELD_REFERENCES.md)。

从 `D:\Projects\赛马娘\启动阪神仁川.cmd` 进入，加载本地角色，按 V 进入自由探索。用「快速到达」或 B 切换到水沟障碍、斜穿竹栅、九号岔口。一档直线助跑约 25 米，在距障碍中心约 6 米时按空格。以 2 号为例，这次按键时距中心 5.96 米，脚离地时距中心 4.37 米，在另一侧 5.20 米落地。斜向、移速和起跳时机都会改变净空。步行抵住篱体会停下。

## 场地和可见细节

- **草地、砂地与弯道**　保留原有地形和起跑支线。用实际网格的内沿采样线生成两层 HSW1 方向场，结合边界和分岔过渡控制草坪修剪纹、弯道叶片和砂地顺行耙痕。纹理在 GPU 占用 4 MiB，向四块原生跑道和近处草叶提供一致方向。平地草道表现野芝补播黑麦草，障碍草道表现野芝。砂地以官方 9 厘米砂垫和粒径资料为依据，耙痕、浅蹄迹、雨后结团和踩踏深浅属于外观推定。修剪带约 3.75 米、耙齿约 7.2 厘米均为美术取值。保留坡面原碰撞，材质没有把跑道拉成椭圆。
- **围栏**　从 1,317 个原跨度中去除 9 份重复绘制。顺着原有杆位生成截面、白色顶梁、端帽、斜撑、套接件和接缝。8 个分区共 1,308 跨、1,267 个接头、655 个弯折连接、82 个端点。渲染细节独立于角色通行和跨越检测，沿用原实体的开口和高度。
- **障碍**　原场地 9 处底梁分别拟合中心、方向和坡面。Blender 生成实体篱体、坡脚、切面、捆扎、竹端和叶梢。1、3 为单向篱，2 为水沟，4、7、8 为双向篱，5 为人工绿墙，6 为重赏状态的 1.40 米竹栅，9 保留外侧绕行带。2 号在原承重地面上做 3 米水段、槽口和雨纹，未开挖真实水深。6 号固定高度。平地模式未摆放临时 10 号。只有对准专用篱体、速度至少 8 米/秒并且整条轨迹净空通过时才使用 1.92 米飞越峰值。
- **内场**　在弯道内侧和内场空地加入 86 株乔木及近景叶梢。按地面 UV 和通道净距选点，570 个原生内场三角面启用草甸细节，补充树下明暗和落地树干。草甸细节不提供额外墙体，树干和篱体有独立碰撞。树冠和草色随天气与观察距离变化。地理院拼接影像与 2012 年影像高度一致，只参考绿带位置与疏密。2025 年准确树位和品种有待实地核验。
- **建筑保护**　对父版和本版 HNG2 解压后逐段比较名称、距离、顶点、索引、地面及实体碰撞的 SHA-256。原 207 段内容完全一致，新增 70 段均为 `06 Infield`，共增加 664,472 三角面。比较覆盖 Blender 导出数据。原生 Unity 场地上的跑道着色、围栏渲染、内场树干以及障碍通行更新另行核验。

## 2K 角色实跑

在本地 Unity Player 中加载带动画的角色。每次选定起点后，自动给正式的 `MoveWalk` 移动器输入前进方向，以 1/60 秒积分。每圈过航点只更新朝向，保留速度和实际脚点，连跑至回到起点。慢跑约 5.70 米/秒，一档约 11.96 米/秒。常规渲染、定点拍照和物理步数频率不同，实跑步数不能用来估算 FPS。

| 路线 | JRA 圈长 m | 慢跑 m | 一档 m | 慢跑步数 | 一档步数 |
|---|---:|---:|---:|---:|---:|
| 草地内圈 | 1689.0 | 1687.240 | 1687.301 | 17,784 | 8,503 |
| 草地外圈 | 2089.0 | 2081.597 | 2081.639 | 21,935 | 10,481 |
| 砂地 | 1517.6 | 1517.775 | 1517.848 | 16,000 | 7,653 |

表内为脚点水平累计距离。两种速度下内圈、外圈和砂地的实测最大高差分别为 1.897、2.397、1.600 米，对应 JRA 公布的 1.9、2.4、1.6 米。原网格内侧约 5 米的测线、约 12 米的航点间距和转向方式都会影响结果。外圈比官方约短 7.4 米，现有资料无法把偏差准确分摊到各个弯道。仍保留原生标高、选择器和终点位置，未将里程缩放成公称值。

每种接口各完成 33 条角色路线、1,038 段、112,836 个移动步，总计 13,125.281 米，含六圈和其他往返。逐步记录脚点支撑、身体、头部与跟随视线。此次记录未出现失去支撑或上述检测范围内的穿入。另对三条跑道各做两条偏移线的正反向检查，共 12 条，以及 648 组不同体型、步幅和方向的通行检查。角色路线、几何探针和性能采样分开计数。

## 阻挡和例外

- `contacts.csv` 包含 509 个地点或方向组合，每组 4 种步长，共 2,036 次碰撞探测。`push.csv` 用角色逐处持续前进 125 步，记录最后 13 步的移动总和，最大值 0.00000 米。含 96 处栏杆梁、柱和接头，54 处篱体，232 株分区树，111 株原生树和 16 处既有场内设施。
- `jumps.csv` 与 `flight.csv` 记录 9 处固定障碍沿规定方向飞越，4、7、8 另做反向，共 12 次、2,532 步。另跑过各障碍前方、2 号水缘、9 号绕行通道和林间。没有连续模拟整场障碍重赏。
- `roots.csv` 覆盖 146 株上一版树和这次 86 株新树，每棵四向。另将原有 111 株内场树的实体截面改为 12 边，减小正撞沿平面滑偏。`timber.csv` 原始 444 个方向中 442 个正向可用。69 号树的方向 0 和 3 起点在高篱内，记录原 `snap=False` 与替代斜向接近的 `alternate=True`。保留篱体实体。
- `DX11-Clearance/sample-rails.csv` 记录围栏对侧落脚与跨越。在具备起落条件并尝试的 1,338 个方向中，普通走入都被阻挡，1,334 个可越过。下列四处保留原墙面。角色未穿入另一侧。相邻四处绕行实测均有落脚点。原始状态和现场机位见 `cases.csv`、`frames.csv` 及同目录图片。编号后的 p、m 表示正负侧。

| 编号 | 原场地墙体 | 栏位 Unity X, Z，米 |
|---|---|---|
| 422p | base02 | −436.14, −39.79 |
| 754p | base03 | 163.08, −59.02 |
| 755p | base03 | 169.60, −54.19 |
| 963m | base03 | 503.27, −178.34 |

### 建模检查边界

完整 Blender 工程含独立场地参照层。Unity 运行时从本机资源加载原有赛道。Blender 的 HNG2 导出器只写入自制层。重开工程统计 277 段，共 3,725,430 三角面，无面积低于 10⁻⁹ 平方米的三角形。重新导出与 Unity 资源一致。`ExistingGeometry.csv` 记录父版各段逐一比对。

通用 Blender QA 对 70 个新分组有 59 个给出未通过，含 17 组疑似共面重叠。独立物件和距离层产生 42,138 个疑似离散零件记录，逐类对应 39,328 片叶、2,688 个竹端、116 簇地被和 6 组编号。保留原报告供复核。早期的 `PartGaps.csv` 只在同一对象内找连接，不能判定叶梢跨 LOD 是否连接。最终按父几何复查 `Bindings.csv` 的 28 组、49,632 个叶根或竹端采样，最大距离约 14.02 毫米，叶根设计内收约 14 毫米。竹端复核底面五角。另从实际原生三角面复核全部 602 簇地被，埋深 21.21–99.22 毫米。数字面片距底板 2.486–2.508 毫米，保留用于避免闪烁的偏移。详见 `Grounded.csv` 和 `SignFaces.csv`。对导出第 06 组内部的同向面做共面正面积相交检查，`bind-seams.csv` 无命中。检测有容差，未涵盖全场所有异向面、每个动画顶点和任意相机组合。

## 2K 窗口性能

本机 RTX 5070 Laptop GPU，DX11、2560 × 1440 窗口、无音频、关闭垂直同步、目标 60 FPS。原生抗锯齿设置值为 8，URP 运行资产值为 4。每个机位预热后记录约 4.5 秒，25 个机位各 270 帧，共 6,750 帧。URP 4× 的机位平均帧率范围为 59.95–60.00，最慢 1% 的平均帧率最低值 57.34 出现在东翼电梯厅。限帧短测不代表全部天气、长时间游玩、无限帧或其他机器的性能。

| 4× MSAA 机位 | 平均 FPS | 最慢 1% FPS | P99 毫秒 |
|---|---:|---:|---:|
| 草地跟跑 | 59.99 | 59.48 | 16.742 |
| 外圈弯道 | 59.98 | 58.98 | 16.813 |
| 砂地跟跑 | 59.98 | 58.99 | 16.837 |
| 2 号水沟 | 59.98 | 58.36 | 16.762 |
| 6 号竹栅 | 59.98 | 59.28 | 16.836 |
| 9 号岔口 | 60.00 | 59.66 | 16.706 |
| 内场树丛 | 59.98 | 59.18 | 16.855 |

另测草地跟跑、上层环视的 8× 和 2×，8× 平均均为 59.99 FPS。详见 `Timings.csv` 和 `Antialiasing.csv`，最慢 1% 采用按帧时间降序截取 floor(N / 100) 帧的总耗时。

## 验收目录

`D:\Projects\UmaViewer-AgentProjects\Hanshin-Infield-20261226` 中直接打开 `阪神赛道与内场.html`，可切换 DX11 / DX12、查看早期与成品对照、实跑定位、逐步高度、障碍、顶撞和四组绕行照片。网页只选择代表机位，全部 501 张原始 2560 × 1440 画面分布于两套接口的 Infield、Clearance、Field、NativeSelector 目录各 144、59、22、13 张，以及 RealtimePerf 的 25 张。两套接口共有 21 对 CSV 的字节一致。回归包含常规选择器、阪神加载与卸载、既有场内路线、天气和遮蔽过渡。三个启动脚本各自实启的日志为 `launch-direct.log`、`launch-selector.log` 和 `launch-dx12.log`。

可编辑源文件为 `Hanshin-Infield.blend` 和带原场地参照的 `Hanshin-Full.blend`。播放器位于 `D:\Projects\赛马娘\CourseViewer-Integrated-HanshinInfield`。同目录层级的三个原启动脚本都有后缀为 `-20261226跑道升级前.cmd` 的备份，原版播放器保留。

## 实现和复现

Unity 2022.3.62f3c1、URP 14、Blender 5.2.6 LTS。先核查 [NoiseShader](https://github.com/keijiro/NoiseShader) 的 MIT 许可和项目既有的 SimplexNoise 实现。复用已有噪声、网格、天气和分块机制。[UnityURP-MobileDrawMeshInstancedIndirectExample](https://github.com/ColinLeung-NiloCat/UnityURP-MobileDrawMeshInstancedIndirectExample) 为 MIT，原示例基于旧版 Unity 2019.4.15f1。其间接绘制思路可参考，现有 URP 14 绑定和场景裁剪继续沿用。[SplineModularKit](https://github.com/innocentmiau/SplineModularKit) 为 MIT，面向 Unity 6.3。[Tube Builder](https://github.com/Brendonm17/Tube-Builder-for-Unity) 为 MIT，MeshRenderer 方法可用，贝塞尔重拟合会影响原生接头位置。本轮未引入新第三方依赖或外部场地素材。

以下给出本机路径和重建顺序。新建独立工作目录以保留已验收的记录。Python 环境需要 NumPy、SciPy 和 Shapely 2.1。重建会更新工程内的三个生成资源。游戏基础网格测量、原始角色资源以及成品部署留在本机。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Hanshin-Integrated-Source'
$py = 'D:\anaconda3\python.exe'
$bl = 'D:\Xiaoqi\Tools\Blender-5.2.6-LTS\blender-5.2.6-windows-x64\blender.exe'
$raw = 'D:\Projects\赛马娘\CourseViewer-Integrated-HanshinFooting\Views\Refinement'
$base = 'D:\Projects\UmaViewer-AgentProjects\Hanshin-Fieldwork-20261226'
$prior = 'D:\Projects\UmaViewer-AgentProjects\Hanshin-Vision-20261226'
$published = 'D:\Projects\UmaViewer-AgentProjects\Hanshin-Infield-20261226'
$qa = (New-Item -ItemType Directory -Path "$($published)-rebuild-$(Get-Date -Format yyyyMMddHHmmss)").FullName
$bin = "$PWD\Assets\Resources\HanshinNigawa.bytes"
& $py -B Tools\HanshinCourseSurvey.py $raw $qa
& $py -B Tools\HanshinGrove.py "$base\Field.json" $raw $qa
Get-Content -LiteralPath "$qa\Steeple.csv" | Add-Content -LiteralPath "$qa\Circuit.csv" -Encoding UTF8
& $py -B Tools\HanshinSward.py "$base\Field.json" $raw
& $bl --background --factory-startup --python-exit-code 5 --python Tools\HanshinBlender.py -- "$base\Field.json" "$qa\Hanshin-Infield.blend" $bin
& $bl --background "$qa\Hanshin-Infield.blend" --python-exit-code 5 --python Tools\HanshinLayout.py -- "$base\Context.json" "$qa\Hanshin-Full.blend" "$qa\Layout.png"
& $bl --background "$qa\Hanshin-Full.blend" --python-exit-code 5 --python Tools\HanshinInfieldSupports.py -- $raw
& $bl --background "$qa\Hanshin-Full.blend" --python-exit-code 5 --python Tools\HanshinBlender.py -- "$base\Field.json" "$qa\Hanshin-Full.blend" "$qa\HanshinNigawa.bytes" --export
& $py -B Tools\HanshinMeshQA.py "$qa\HanshinNigawa.bytes" "$qa\bind-seams.csv" 6
& $py -B Tools\HanshinInfieldPreservation.py "$prior\HanshinNigawa.bytes" $bin "$qa\ExistingGeometry.csv"
```

每次 HanshinGrove.py 重写 Circuit.csv 后追加一次 Steeple.csv。复核 HNG2 时比较第二次导出的文件与工程内资源。重开检查使用验收目录中 Inspect.py 和本机 Blender QA 模块。Verify.ps1 与 Measure-QHD.ps1 保存本次实际的构建与跑测参数，路径指向发布目录。再测时复制脚本、替换验收目录和输出目录，保持和 HanshinIntegratedBuild.Windows 中的目标路径一致。每轮完成后分别归档 Views 下 Vision 的对应批次、Clearance、Field、NativeSelector，避免下一轮覆盖。

```powershell
& "$qa\Verify.ps1" -Pass final11 -Checks @('vision:11','clearance:11','field:11','merged:11')
# 归档为 DX11-Infield、DX11-Clearance、DX11-Field、DX11-NativeSelector
& "$qa\Verify.ps1" -NoBuild -Pass final12 -Checks @('vision:12','clearance:12','field:12','merged:12')
# 同样归档 DX12 数据
& "$qa\Measure-QHD.ps1"
# 把本次 Views\RealtimePerf 归入验收目录
```

直接复核已归档记录时，用最后这两个命令即可。巡览页需要同目录的本地照片和对照图。

```powershell
& $py -B Tools\HanshinInfieldEvidence.py $published
& $py -B Tools\HanshinInfieldTour.py $published
```

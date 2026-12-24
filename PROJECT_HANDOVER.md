# UmaViewer 汉化与札幌赛场交接

**2026-12-24 · 札幌 10001 · Windows x64**　当前交接范围是第三人称探索、赛跑及其回归测试。操作说明见 [中文 README](README.zh-CN.md)。后续接手时，先确认本地代码、实际运行的播放器和准备推送的分支。

## 当前验证版

[`a54bf0e`](https://github.com/2466703125-ui/UmaViewer/commit/a54bf0ed47c23e13207d4312324c7cba076af9cb) 是本轮跑跳基线。`e9dea7d` 只更新了交接记录。本机 `Sapporo-Natural` 已在这套代码上加入下文的碰撞修改，原有探索和赛跑入口共用它。`Model-Test` 与 `Course-Test\RaceProfiles\Player-QA` 保留基线版本。当前分支在碰撞版基础上增加了障碍物落脚、跳跃镜头跟随和光影修复。重建时请包含五个新增脚本 `SapporoWalkFittings`、`SapporoWalkLandings`、`SapporoWalkPlants`、`SapporoWalkRails`、`SapporoWalkStand` 及其对应的 `.meta`。

日服读取 `..\tests\JP-data`。2026-12-24 从本机日服客户端成对同步了 12 月 23 日更新的 `meta` 和 `master\master.mdb`，资源包仍从客户端的 `dat` 读取。数据库是本地副本，客户端更新后需重新核对两份文件。台服配置保持原样。无声铃鹿的加大夏季校服仍缺少 `0002_00_03` 对应的 `1_1_0` 身体模型，本版未加入替代模型。

## 从哪里继续

- 本机工作目录为 `D:\Projects\赛马娘`。下文的 `..` 均以其中的 `Viewer` 为起点。只有 `Viewer` 是本项目的 Unity 工程与 Git 仓库。换机器时可按相同层级放置播放器和测试数据。
- 开发分支为 `codex/sapporo-natural-dxr`，本机跟踪 `personal/codex/sapporo-natural-dxr`。目标仓库为 [2466703125-ui/UmaViewer](https://github.com/2466703125-ui/UmaViewer)。新克隆的远端名可能不同，推送前先核对 URL。本机 `origin` 指向上游。
- 场景选角和姿势修正基线为 `5f5b6f2`。[操控基线](https://github.com/2466703125-ui/UmaViewer/commit/6c3b982fcb8bbe9d8067adcdf81cd3f22c652717) 为 `6c3b982`，包含随速度变化的转向阻尼、非线性减速和收步期间的鼠标控制。札幌镜头跟随功能在 `8bae8cf` 之后开发。下面的命令可核对接手时的实际版本。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Viewer'
git rev-parse --show-toplevel
git status --short --branch
git log -4 --oneline
git remote get-url --push personal
git ls-remote --exit-code --heads personal refs/heads/codex/sapporo-natural-dxr
```

| 本机位置 | 用途 |
| --- | --- |
| `..\00-项目导航.html` | 打开现用入口、操作指南、角色速度表和历史对比页 |
| `..\Sapporo-Natural\UmaViewer.exe` | 当前札幌预览。`..\札幌第三人称赛跑.cmd` 与 `..\预览札幌第三人称探索.cmd` 都启动这里的程序 |
| `..\Model-Test`、`..\Course-Test\RaceProfiles\Player-QA` | 分别用于 Unity 测试构建和独立回归。后者有自己的配置和截图目录 |
| `..\RaceViewer` | 构建脚本默认输出位置。测试构建务必指定 `-test-player`，以免覆盖此目录 |
| `..\tests\JP-data`、`..\tests\TW-data` | 本机两服数据库目录。资源包位置看所用播放器旁的 `ResourceProfiles.json` |
| `..\Course-Test`、`..\历史资料` | 测试记录和近期回退文件，以及已归档的旧入口、对比页与备份。移动对比页时保留其相对引用 |

这些同级目录和启动脚本不随 Git 克隆提供。新环境先按下面的构建步骤生成播放器，再用“设置 → 其他”选择对应服的数据目录。目录需要 `meta`、`master/master.mdb` 和 `dat`，也可以按 [配置示例](ResourceProfiles.example.json) 分开指定数据库与资源包。相对路径从配置文件所在目录解析。把配置复制到更深的 QA 目录后，需重新选目录或改用本机绝对路径。

## 已完成的工作与代码入口

| 功能及历史节点 | 修改时从这里看 |
| --- | --- |
| 双语界面、角色和路人译名、日台服切换、模型缓存（`1b260ed`、`674cfdf`） | [资源配置](Assets/Scripts/ResourceProfiles.cs)、[界面语言](Assets/Scripts/UI/UiLocale.cs)、[词表](Assets/Resources/Localization)、[资源管理](Assets/Scripts/UmaAssetManager.cs)。角色和剧情 NPC 用分类 `6`，路人用 `59`。同服换装、换头优先复用资源 |
| 赛场与相机、札幌内场、看台、植被和护栏（`f9cda1b`、`419f93b`） | [场景生命周期](Assets/Scripts/CourseScene.cs)、[面板](Assets/Scripts/CoursePanel.cs)、[相机](Assets/Scripts/CourseNavigation.cs)、[细节入口](Assets/Scripts/SapporoDetail.cs)、[内场](Assets/Scripts/SapporoInfield.cs)。复查滚轮缩放、旋转及原景切换 |
| 写实材质、城市、昼夜和天气（`08ad227`、`246d660`、`6e66fdd`） | [写实场景](Assets/Scripts/SapporoNatural.cs)、[城市](Assets/Scripts/SapporoCity.cs)、[时段](Assets/Scripts/SapporoTime.cs)、[天气](Assets/Scripts/SapporoWeather.cs)。默认隐藏看台观众，远景城市用于衬景 |
| 画质、湿地反射、光追和摄影（`8401cc0`、`9c771f4`、`de05430`） | [画质](Assets/Scripts/SapporoQuality.cs)、[光照](Assets/Scripts/SapporoRayLight.cs)、[摄影](Assets/Scripts/SapporoPhotography.cs)。URP 前向渲染，支持的 DX12 设备可启用 DXR。DX11 走光栅路径，静态摄影可用 DXR 累积采样 |
| 第三人称探索、交通、动作与时速表（`c012891`、`1ad0c8f`、`f251fb2`） | [探索逻辑](Assets/Scripts/SapporoExplore.cs)、[场景碰撞](Assets/Scripts/SapporoWalkSurface.cs)、[动作](Assets/Scripts/SapporoWalker.cs)、[探索面板](Assets/Scripts/SapporoExplorePanel.cs)、[时速表](Assets/Scripts/SapporoSpeedometer.cs)、[交通](Assets/Scripts/SapporoTraffic.cs) |
| 四挡速度、自由环视、选角及姿势恢复（`687500b`、`4dfdae0`、`5f5b6f2`） | [节奏和减速](Assets/Scripts/SapporoPace.cs)、[角色速度](Assets/Scripts/SapporoRaceProfile.cs)、[查看器界面](Assets/Scripts/UmaViewerUI.cs)、[模型装配](Assets/Scripts/UmaViewerBuilder.cs)、[回归用例](Assets/Scripts/SapporoExploreChecks.cs) |

`CourseScene` 是分文件实现的 `partial class`。查一次输入的去向，依次看 `NavigateWalk` 采集鼠标和按键、`UpdateWalkLook` 管理环视、`MoveWalk` 计算朝向与地面位移、`SapporoWalker` 更新动作。`SapporoPace` 提供直道目标速度。时速表使用实际水平位移，急弯和受阻时可以低于目标值。

## 本轮操控约定

1. **选角和站姿**　在札幌写实全景中打开“角色”，选择普通角色的服装进入赛道。换人、换装、换头保留位置和挡位。`V` 返回赛场自由镜头，“单独观赏”退出赛道并恢复观赏动作。停稳后先面向身体前方自然站立约 3 秒，再用约 0.6 秒过渡到角色待机。缺少比赛动作时尝试通用动作，仍缺失则保留探索。
2. **起步和换挡**　`WASD` 相对镜头移动。点按 `Shift` 切换步行和慢跑（1.10 / 5.70 m/s），起步约 0.5 / 1.2 秒。`R` 进出赛跑约 2 秒，每次进入从一挡起。赛跑时点按 `Shift` 循环 1 → 2 → 3 → 4 → 1。跑动中升挡各约 1.5 秒，四回一约 1.8 秒。`Gear` 表示所选挡，`stage` 表示当前加速段，连续点按可排队。静止预选二至四挡，或在相应挡位完全停稳后再起步，直接沿连续曲线加速到个人该挡速度。收步未结束时重新按方向键，从当前速度连续加到所选挡位。只有跑动中按 Shift 才会排队升挡。
3. **过弯**　`ForwardSteering` 处理 W 加 A/D 的渐进转向和反打。手动控制时松开 A/D 平滑回到镜头方向，自动跟随时沿实际出弯方向直跑。`StepWalkMouse` 随实际速度将水平输入系数从 2.4 降至 1.15，阻尼时间从 30 增至 95 毫秒。慢跑及以上按 `8.4 / 当前速度` 限制角速度（弧度/秒，速度用 m/s）。鼠标和按键共用该限制。
4. **看向别处**　按住 `C` 时鼠标只环视，W 加 A/D 仍能拐弯。保持 W、松开 A/D 后沿新方向跑。松开 C 后镜头约 0.32 秒回到角色后方。按住 `Alt` 操作界面或 `Esc` 释放指针时会快速停下。失焦时清除缓存的转向和按键状态。
5. **松键收步**　松开最后一个移动键，沿退出时的实际朝向减速。仍有位移时鼠标可以修正路线，停稳后只转镜头。收步中重按 W 从余速续跑，挡位保留。碰撞损失的速度不能在松键期间自行恢复。

在 `Coast` 中，令 `x = max(0, 松键时速度 − 2.6)`，第一段用时为 `x × (0.19 + 0.0002 × x²)` 秒。中段减速最明显，降至 2.6 m/s 后再用约 1.3 秒收步。低于该速度直接进入缩短的收步段。以上均为操控调校值。

### 预选挡位起步和续跑

在 `11df1a0` 的碰撞和镜头改动上调整 `SapporoPace.Step`。没有进行中的加速段时，直接把所选挡位 `g` 当作目标。以下以二至四挡从静止起步为例。设个人该挡速度为 `v`（m/s），直道无阻挡时，起步用时 `T = max(2 + (g − 1) / 3, 2v / 12)` 秒。起步进度 `t` 从 0 到 1，速度为 `v × (2t − 2t³ + t⁴)`。加速度从最多 12 m/s² 平滑降至零。起步途中按 Shift，新升的挡位排在这段起步之后。松键收步和四回一的逻辑不变。

松开方向键会结束当前加速段，保留所选挡位。收步中重新按键，若当前速度 `u` 低于该挡速度 `v`，续跑用时为 `max(0.18, T × √((v − u) / v))` 秒，速度为 `u + (v − u) × (2t − 2t³ + t⁴)`。这样越接近目标，恢复用时越短、发力越轻。只有 `Coasting` 为真时缩短用时，避免贴栏跳跃落地时突然加速。

本机从 `..\预览札幌续跑.cmd` 进入独立赛跑副本，检查记录在 `..\Course-Test\RaceStart-20261224\Resume\验证记录.csv`。`-speed-check` 分别测试静止预选、停稳后再起步、收步中途和快停稳时续跑、跑动中连按换挡。特别周二、三、四挡约用 2.33、2.67、3 秒达到 49.76、56.46、63.16 km/h。

起步距离变化会改变起跳时接触的栏杆位置。`TrySidePass` 在赛道栏杆接缝处优先按栏顶走向计算侧向意图，找不到匹配的栏顶时继续用碰撞法线。碰撞检测、越栏门槛和落点检查保持原样。`-jump-check` 覆盖二至四挡双向贴栏，验证偏 2° 时不自动越栏、偏 5° 时可以越栏，以及腾空后转向的情况。

本次核对了 [OpenKCC 的移动状态](https://github.com/nicholas-maltbie/OpenKCC/blob/main/Packages/com.nickmaltbie.openkcc/OpenKCC/Character/KCCStateMachine.cs)。[MIT 核心包](https://github.com/nicholas-maltbie/OpenKCC/blob/main/Packages/com.nickmaltbie.openkcc/package.json) 标注 Unity 2019.4 起，未绑定渲染管线，依赖 Input System 和独立状态机。[示例工程](https://github.com/nicholas-maltbie/OpenKCC/blob/main/Packages/manifest.json) 使用 URP 15，控制器按走路和冲刺状态设置目标速度。本工程使用 Unity 2022.3、URP 14，已有个人挡速、排队升挡与滑行逻辑，沿用原控制器，未增加依赖。

### 空格跳跃

第三人称捕获键盘时，空格单次触发。姿势编辑器只在编辑模式下响应空格切换 IK。跳跃由 SapporoWalker 持有。切换人物、传送或退出时重置，失焦时原姿态重采样。按下后约 0.085 至 0.22 秒完成下压与蹬伸，离地时按实速确定腾空时长。落地屈膝和恢复合计约 0.15 至 0.27 秒。各挡保持相同操作，期间不连跳。

设离地速度 v 的单位为 m/s，腾空秒数 T = 0.64 − 0.034 × clamp((v − 5.7) / 12.3, 0, 1)。离地后 t 秒的根节点相对离地瞬间再抬升 12t(T − t) 米，最高 3T² 米。相对站姿的高度还要计入 0.012 至 0.024 米乘以身材比例的提踵量。无阻挡直线路程约 vT 米。空中由 MoveWalk 限制水平加速度，转向上限取 35°/s 和 2.8 / v 弧度每秒中的较小者。落地后继续原挡位或进入收步。越栏时 SapporoWalkSurface 会先沿候选轨迹检查角色胶囊、脚底余量、地面支撑和落脚空间。影子按脚下地面投射。当前测试版在更新姿势后，按这一帧的角色根节点和身高确定镜头焦点。蹬伸、腾空、登上栏杆、落地缓冲和走下花坛时，焦点随角色等量升降。缩放、手动环视和镜头避障仍分别处理。

原地跳从按下空格时的手臂姿势开始。蹬伸时双肘带动前臂轻抬，手腕稍晚跟上，下降时双臂逐渐放松。脚尖支撑、提踵、错脚落地和髋膝缓冲沿用上一版。

跑跳将跑步动画里的一步延长。按当前步态选择下一次支撑，接近落脚时按剩余步幅调节准备时间。空中继续往前采样原动画，靠近最高点时放慢，保留躯干前倾和肩膀、手肘、手腕与对侧腿的配合。前腿额外抬膝和收小腿，下降时放松，前脚接地后带出下一步。支撑时按骨长解算膝盖，过了触地区域就解除脚部约束。按键时刻会影响起跳前跑过的距离。

贴栏时速度表按实际位移计速。持续推向障碍时，走路保持走姿，跑步逐渐转为慢跑，高速撞栏最多用约 1 秒减速。贴栏慢跑按空格会延续跑姿，并保留沿栏滑动的速度。以栏杆切线为 0°，向对面斜跑约 10° 以上时可辅助越栏。轨迹通过检查后才执行，越栏结束时恢复原来的前进方向。接近平行时沿栏跳，对面空间不足时仍受碰撞限制。

高速跑跳时，沿栏小角度起跳或离地后转向护栏，系统会检查剩余腾空时间和对侧落点。空中撞栏未能越过时，角色沿用跑跳动作直到触地。继续按住方向键会逐渐过渡到约 20 km/h 的贴栏跑姿，松键则在落地后收步。跑姿变化不改变速度表读数。

在原有脚尖、落点与蹬伸速度测试外，`-jump-check` 还检查原地双腕相对肩膀的前后偏移，以及慢跑和四个赛跑挡在不同步点起跳时的步态推进、鞋尖和腾空时手膝的相对位置。另测双向贴栏、相机相对输入、斜向越栏、落地衔接和受阻落点。

实现前对照过 [InertializationForUnity](https://github.com/portalmk2/InertializationForUnity)（BSD-3-Clause，便于平滑骨骼切换，未验证本工程的手动采样顺序）和 [Unity.Animation.Samples](https://github.com/Unity-Technologies/Unity.Animation.Samples)（Unity Companion License，旧版 DOTS 动画及 HDRP 示例）。工程使用 Unity 2022.3、URP 14 和手动采样的 PlayableGraph。直接沿用现有跑步动画和支撑腿解算，无新增依赖或外部角色资源。

#### 札幌跳栏跟随测试版（2026-12-24）

从 `..\预览札幌跳栏跟随测试.cmd` 进入 `..\Course-Test\WalkCollision-20261224\Player`。正式版 `..\Sapporo-Natural` 仍使用上一版镜头。按住方向键落到花坛或沿栏杆落下时，支撑面足够就可以在屈膝期间接着走，越出边沿前仍先完成落地。

光追阴影曾在 TAA 下成片闪烁。按 [URP 14 的相机矩阵设置](https://github.com/Unity-Technologies/Graphics/blob/2022.3/staging/Packages/com.unity.render-pipelines.universal/Runtime/ScriptableRenderer.cs#L141-L163) 统一了光栅与光追的投影顺序。先应用当前帧抖动，再按渲染目标翻转 Y 轴。深度还原和上一帧重投影共用该约定。查阅过 [Cinemachine 第三人称跟随](https://github.com/Unity-Technologies/com.unity.cinemachine/blob/main/com.unity.cinemachine/Documentation~/CinemachineThirdPersonFollow.md) 和 Unity Graphics，二者使用 Unity Companion License。当前项目用 Unity 2022.3 和 URP 14，已有环视、避障和角色采样，直接复用相机和管线接口，无新增包。

`-explore-check -follow-check` 以 30、60、144 FPS 时间步长检查连续跳栏时躯干参考点的投影。三个固定视角各预热 12 帧，再各采样 120 帧。每行按 24 个小区块统计前后帧绿色通道均值的绝对变化，任一行的平均变化大于 9（满量程 255）就记为一次突变。加 `-follow-views` 会在 `Views/Follow` 保存固定机位和跳栏的六个时刻。旧版与新版实测见 `..\Course-Test\WalkFollow-20261224` 的 `control` 和 `v2`，原测试版脚本与程序集保存在 `land5-original`。

日服 DX12 和台服 DX11 共 12 组检查，3,264 项通过。直接从已更新的测试目录启动后，日服 DX12 再次通过 49 项跟随与光照检查。高画质 TAA 加光追时，终点、看台、弯道的突变次数分别由 32、26、49 降到 0。连续跳栏时躯干参考点最大偏差从 31.808% 降到 0.002%。`镜头与闪烁实测.html` 可对照前后帧，`部署记录.csv` 记录两版程序集和本地配置的 SHA-256。

#### 二游实机参考

以下时间来自播放器逐段观察。时间点是上传视频的进度，受录制、剪辑和播放器跳转精度影响。它们说明动作先后，无法推算游戏内部重力、骨骼角度或实际按键延迟。

| 可复查片段 | 起跳到最高点 | 下降到站稳 |
|---|---|---|
| [《原神》安柏，侧面，第 44 段](https://www.bilibili.com/video/BV14Y4y1v77n/?p=44&t=1) | 约 1.57 秒仍在站立，1.61 至 1.68 秒间很快屈伸，1.75 至 1.97 秒双腿有高低差，手肘弯曲、手臂前摆。 | 2.04 至 2.11 秒一脚先向下找地，2.15 至 2.33 秒髋部继续下移，膝盖屈曲、手臂后摆。约 2.58 秒重新站稳。 |
| [《鸣潮》秧秧，正面，第 13 段](https://www.bilibili.com/video/BV1YT421e77j/?p=13&t=1) | 约 1.73 秒开始上升，1.90 至 2.16 秒双腿错开，双臂帮助平衡。 | 2.24 至 2.41 秒腿向下伸，2.50 至 2.67 秒还有明显的低位缓冲和向外平衡的动作。 |

[《异环》薄荷，第 2 段](https://www.bilibili.com/video/BV13a7a6WEws/?p=2&t=34) 约 34.7 至 35.9 秒能看到空中攻击和滑动收招。这个动作带有战斗目的，因此没有用它来定普通空格跳的节奏。

两个普通跳跃值得借鉴的共同点是**手、脚、骨盆分时到位**。脚下探的时候身体仍在下降，第一只脚触地后，髋部才降到最低点。头发和衣摆可以继续摆动。镜头只跟一小部分上升距离，让地面一直可作参照。

#### 运动学与实现参考

[立定跳远摆臂](https://pubmed.ncbi.nlm.nih.gov/12445616/)是上一版摆臂的参考。本版普通原地跳只保留轻微抬臂。[世界田联室内跳远报告表 3、4](https://worldathletics.org/download/downloadnsa?filename=2fc5df67-49b7-44d4-9a87-baf5778cc585.pdf&urlslug=three-dimensional-kinematic-analysis-of-the-l#page=5)记录的男子决赛平均压缩与伸展时间为 45 和 77 毫秒。跑跳参考该量级，落地参考[髋膝吸能研究](https://pubmed.ncbi.nlm.nih.gov/1548984/)和[跨栏恢复步](https://pubmed.ncbi.nlm.nih.gov/34313537/)。游戏内的抬升与时长独立调校。

[IKFootPlacement](https://github.com/plonkabartosz/IKFootPlacement) 采用 MIT 许可，所需 Unity 2020.2 与 Animation Rigging 1.0.3 的版本要求均满足，未见特定渲染管线要求。其地面射线和约束更新需适配独立物理场景与手动动画图，故继续使用本项目的支撑面与骨骼采样。另参考 [JumpMetrics](https://github.com/stevenhirsch/force-plate-jump-analyses) 的测力台事件划分，未引入该 Python 依赖。

复用评估见 [UnifiedPlayerController](https://github.com/OtherACTION/UnifiedPlayerController)（MIT，面向 Unity 6）和 [coavins 运动控制器](https://github.com/coavins/unity-character-controller)（基于刚体，仓库首页未见明确许可）。当前项目用 Unity 2022.3.62f3c1、URP 14.0.12 及独立物理场景，沿用自身的碰撞与动画混合，未引入第三方代码或额外动作资源。

### 赛场障碍与看台通道

- [植被](Assets/Scripts/SapporoWalkPlants.cs)在绘制网格上传前，采样每株灌木和每段绿篱的密集叶冠，交由 Unity 构建凸碰撞体。绿篱每组最多八个种植点，空隙分开处理。外围树干使用原始上下两圈顶点，保留倾斜和收窄。飞散叶尖、细枝和随风摆动的草叶不参与阻挡。
- [跑道管件](Assets/Scripts/SapporoVenue.cs)和[围网](Assets/Scripts/SapporoWalkRails.cs)复用管件的顶点和三角形。保留原赛道网格上的支架、通道及开口。高出主管 9 毫米以内的短管套并入横杆，避免小角度贴栏时碰到端面突然减速。角色胶囊半径 32 厘米，正面运动时预留 1.8 厘米间隙。
- [看台](Assets/Scripts/SapporoWalkStand.cs)从 base04 分出 260 个地面三角形，通过当前脚下高度区分门洞和上层平台。下层台阶依据可见踏面平滑过渡，尚未逐脚解算。[配件](Assets/Scripts/SapporoWalkFittings.cs)按实景网格生成门框、墙板、扶手、椅背、树池、灯柱和花槽等。凉亭 FBX 未开放运行时读取，使用建模脚本尺寸近似柱脚、桌凳及斜顶。
- [通行及跳跃](Assets/Scripts/SapporoWalkSurface.cs)在普通跳跃中按原水平速度预扫低障碍，检查整条弧线和垂直落脚空间。原来的辅助越栏只用于跑道护栏。门楣净空检查覆盖按键和实际起跳时刻。地面中断处细分最后一步，外围城市仍为远景。

本轮复用评估核对了 [OpenKCC 1.5.0 包清单](https://github.com/nicholas-maltbie/OpenKCC/blob/main/Packages/com.nickmaltbie.openkcc/package.json)（MIT，声明 Unity 2019.4 及 Input System 等依赖）与 [Mesh-Voxelization](https://github.com/Scrawk/Mesh-Voxelization)（MIT，[示例使用 Unity 2020.1.14f1](https://github.com/Scrawk/Mesh-Voxelization/blob/master/ProjectSettings/ProjectVersion.txt)）。两者的核心物理或几何计算不依赖特定渲染管线，未在本工程试装。前者需要接入另一套角色控制，后者的体素格会损失细杆及开口精度。这里复用工程已有的程序化几何和 Unity 独立物理场景，保持 Unity 2022.3.62f3c1、URP 14.0.12 及原有操控。

### 通用站姿

[SapporoWalker.cs](Assets/Scripts/SapporoWalker.cs) 在采样后按通用 homestand01 片段的权重调整髋、膝、踝和手臂方向，保留鞋底俯仰、身体起伏和手指动作。进入个人待机或正常步态时修正随权重淡出。仅在通用片段可用时启用。已比对工程现有的 [Unity Animation Rigging 1.2.1](https://github.com/needle-mirror/com.unity.animation.rigging/tree/1.2.1)（Unity Companion License，兼容 Unity 2022.3，独立于 URP）。这里用骨骼旋转直接调整已有动作，不需要增加 IK 目标、改模型或引入新包。

### 第三人称镜头跟随

在 [SapporoExplore.cs](Assets/Scripts/SapporoExplore.cs) 中，`UpdateWalkLook` 累计鼠标静止时间，`OrbitWalk` 遇到水平或竖直输入立即交还控制。约 2 秒无输入（`WalkFollowDelay`）且角色在移动时，`MoveWalk` 用 `SmoothDampAngle` 让水平镜头朝向 `yaw` 追随身体朝向 `heading`，阻尼时间 0.12 秒。第三人称默认俯角 18°、基础距离 4.15 米。恢复跟随时记录镜头和身体间的水平角差。用 SmoothStep 在约 3 秒内消除这个角差，RecenterWalkFraming 同期恢复俯角和基础距离。新产生的转弯仍用原有阻尼跟随。滚轮独立延迟 2 秒，不改变转向基准。避障距离和冲刺拉远在回正后叠加。C 环视、界面接管、失焦和传送会取消跟随。

自动跟随时，按住 A 或 D 会持续转向。单按、搭配 W 和完成掉头后搭配 S 共用 `ForwardSteering`。松开 W 保留方向键会继续转弯，松开左右键则保持到达的朝向。只有 S 触发单次掉头，`UpdateFollowReverse` 维护剩余角度，低速回转限制为 230°/秒。按住左右键时可以用鼠标接管，恢复自动跟随后会继续转向。

初次进入第三人称时可直接跟随。跟随中停稳保留已累计的鼠标静止时长，移动鼠标后仍等约 2 秒。松开所有方向键后允许正在进行的跟随平滑收尾，不能在收步中启动新的自动跟随。回归测试按实际顺序调用 `UpdateWalkLook`、`OrbitWalk` 和 `MoveWalk`，同时核对位移、朝向、最低速度、镜头方向与松键后的行为。

调研了 Unity 的 [Cinemachine 回正逻辑](https://github.com/Unity-Technologies/com.unity.cinemachine/blob/main/com.unity.cinemachine/Runtime/Core/InputAxis.cs)、[版本要求](https://github.com/Unity-Technologies/com.unity.cinemachine/blob/main/com.unity.cinemachine/Documentation~/InstallationAndUpgrade.md) 和 [Unity Companion Cinemachine Code License](https://github.com/Unity-Technologies/com.unity.cinemachine/blob/main/com.unity.cinemachine/license.txt)。该包支持 Unity 2022.3 和 URP。本工程已有相机避障、自由环视、摄影及赛道机位管理，本轮复查后沿用现有控制器、Unity 内置的角度阻尼及 SmoothStep，能分开处理滚轮与水平转向，不增加相机包或第三方源码。

### 角色数据怎样维护

- [角色档案](Assets/Resources/SapporoRaceProfiles.json) 依据身体角色编号匹配。速度表的 173 个角色中，149 个有独立记录，另 24 个沿用通用四挡 45 / 52 / 59 / 66 km/h。换头不改速度。独立记录的四挡目标乘以 `45/66`、`52/66` 和 `59/66` 得到前三挡。
- 149 条中有 2 条个人实测峰值、6 条个人分段、98 条个人末段、21 条领放段推定、14 条前段推算和 8 条全程均速。优先核对峰值与可靠短段，缺失时看可核实的最高等级胜场，同级多胜取最快有效成绩。完整规则见 [筛选脚本](Tools/race_profiles.py) 的 `choose`。保留每条记录的计时依据，分段均速不能当作瞬时峰值。
- 修改 [补充证据表](Tools/race_evidence.tsv) 后用 Python 3.10+ 和 [JRA v1 数据集](https://www.kaggle.com/datasets/takamotoki/jra-horse-racing-dataset) 复算。`--check` 比对仓库 JSON，去掉它会改写运行时数据。`--report` 另写查询表，模板在 [race_profiles.html](Tools/race_profiles.html)。赛区和赛事等级分开维护。数据许可见 [RaceResults.LICENSE.txt](Assets/ThirdParty/Sapporo/RaceResults.LICENSE.txt)。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Viewer'
python -B -X utf8 Tools/check_language.py
python -B -X utf8 Tools/race_profiles.py '..\Course-Test\RaceProfiles\jra.zip' --check
```

## 构建与验证

仓库 [工程版本](ProjectSettings/ProjectVersion.txt) 为 Unity 2022.3.62f3，本机验证使用 2022.3.62f3c1，依赖 [URP 14.0.12](Packages/manifest.json)。安装 Windows x64 Mono 构建支持。同一工程在编辑器中打开时，先关闭编辑器再做批量构建。[SapporoBuild.Windows](Assets/Editor/SapporoBuild.cs) 会同时包含 D3D11 和 D3D12 着色器，再恢复原图形 API 设置。仅给播放器加 `-force-d3d12` 无法补齐构建时缺失的 DXR 着色器。

### 1. 构建测试播放器

下面的 PowerShell 命令写入 `Model-Test`，请先退出该目录正在运行的播放器。`-rebuild-player` 清理构建缓存，适用于输出目录还原过旧版的情况。其他机器可替换 Unity 安装路径。

```powershell
$root = 'D:\Projects\赛马娘'
$repo = Join-Path $root 'Viewer'
Set-Location -LiteralPath $repo
$unity = Join-Path $env:ProgramFiles 'Unity\Hub\Editor\2022.3.62f3c1\Editor\Unity.exe'
$log = Join-Path $root ("test-build-{0:yyyyMMdd-HHmmss}.log" -f (Get-Date))
$arguments = "-batchmode -quit -nographics -projectPath `"$repo`" -buildTarget Win64 -executeMethod SapporoBuild.Windows -test-player -rebuild-player -logFile `"$log`""
$build = Start-Process -FilePath $unity -WorkingDirectory $repo -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
if ($build.ExitCode -ne 0) { throw "构建失败，检查 $log" }
Get-FileHash -LiteralPath '..\Model-Test\UmaViewer_Data\Managed\umamusume.dll' -Algorithm SHA256
```

### 2. 在独立副本做回归

从刚构建的播放器复制 `UmaViewer.exe`、`UnityPlayer.dll`、`UnityCrashHandler64.exe`、`MonoBleedingEdge`、`UmaViewer_Data` 和 `Notices` 到独立 QA 目录。保留 QA 自己的配置，核实两服数据可读。首次使用也可以直接用配置好的 `Model-Test` 跑同一组测试。下面的命令会写测试日志和截图，用专用目录避免覆盖用户截图。播放器需要图形设备。

```powershell
$root = 'D:\Projects\赛马娘'
Set-Location -LiteralPath (Join-Path $root 'Viewer')
$qa = Join-Path $root 'Course-Test\RaceProfiles\Player-QA'
$exe = Join-Path $qa 'UmaViewer.exe'
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
foreach ($server in 'jp','tw') {
    $api = if ($server -eq 'jp') { 12 } else { 11 }
    foreach ($test in 'speed','stand') {
        $tag = if ($test -eq 'speed') { '[ExploreCheck]' } else { '[StandCheck]' }
        $log = Join-Path $qa "$stamp-$server-$api-$test.log"
        $arguments = "-force-d3d$api -resource-server $server -explore-check -$test-check -screen-fullscreen 0 -screen-width 1440 -screen-height 810 -logFile `"$log`""
        $player = Start-Process -FilePath $exe -WorkingDirectory $qa -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
        if ($player.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -SimpleMatch "$tag failed=0" -Quiet)) {
            throw "检查失败或缺少结果，查看 $log"
        }
        Write-Output "$server DX$api $test 通过"
    }
}
```

`-stand-check` 会提前分流，必须和 `-speed-check` 分两次启动。正常退出且日志末尾有对应的 `failed=0` 才算通过。移动逻辑用 30 / 60 / 144 FPS 的时间步长验证，这些数值不表示机器实测帧率。需要测性能时使用 [帧耗时脚本](Tools/Measure-Sapporo.ps1) 和可见窗口。

| 改动范围 | 补充回归 |
| --- | --- |
| 模型、语言或资源切换 | 分别运行 `-switch-test` 和 `-language-test`。检查换头保留服装、同服重复切换、切语言不丢场景 |
| 动作和服装 | `-explore-check -runner-check 1001 1040` 按编号分批检查，分别核对 tested、skipped 和 failed。夏装另跑 `-explore-check -summer-costume-check` |
| 场景、天气或渲染 | 按改动分别运行 `-natural-check`、`-weather-check`、`-day-check`、`-quality-check`、`-photo-check`。对照原景和写实版，检查远近缩放、旋转与卸载。光追和光栅分别核验 |

### 3. 最近一次验证基准

**碰撞版**　2026-12-24 的日志在 `..\Course-Test\WalkCollision-20261224\v4`。用 Unity 2022.3.62f3c1 自带 Roslyn 和该工程 Win64 播放器参数编译脚本，沿用基线资源，不重烘焙场景。两服在独立副本分别启动四次，共 2,884 项通过，失败数为 0。另用安装后的 `Sapporo-Natural` 执行日服地图检查 51 项，见 `installed-jp12.log`。

| 环境 | 地图 | 跳跃 | 速度与操控 | 站姿 |
| --- | ---: | ---: | ---: | ---: |
| 日服 DX12 | 51 | 416 | 844 | 132 |
| 台服 DX11 | 51 | 416 | 842 | 132 |

`-explore-check -collision-check` 单独启动。加 `-walk-routes "D:\Projects\赛马娘\Course-Test\WalkCollision-20261224"` 使用本机的 turf.txt 和 dirt.txt，沿草地和砂地中心路线及左右偏移 3、6 米各跑一圈。两服各测 1,917 个栏顶采样点，均命中，最大高度偏差约 2.6 毫米。加 `-collision-views` 可记录七个现场机位。本机离线页为 `..\Course-Test\WalkCollision-20261224\札幌碰撞实测.html`。采样不穷举所有位置和角度。

**跑跳基线**　2026-12-24 用 `a54bf0e` 对应的播放器副本完成以下检查。日志位于 `..\Course-Test\Release-a54bf0e`，各套检查有交叉覆盖，失败数均为 0。

| 运行环境 | 跳跃 | 速度与操控 | 站姿 |
| --- | ---: | ---: | ---: |
| 日服 DX12 | 416 | 844 | 132 |
| 台服 DX11 | 416 | 842 | 132 |

日服正式程序通过大和赤骥（`1009`）的四挡赛跑检查，见 `jp12-1009.log`。另用带服装检查的独立副本验证两服各 28 项。赛场和单独查看模式均可加载她的比赛短裤和比赛灯笼裤（`0001_00_01`、`0001_00_02`），见 `jp12-final-uniform.log` 和 `tw11-xl.log`。

### 4. 历史验证记录

2026-12-22 前倾跑跳版测试记录见 ..\Course-Test\RaceProfiles\stride-6-*.log。按跳跃、速度与操控、站姿的顺序，日服 DX12 通过 89/517/132 项，台服 DX11 通过 89/515/132 项，均为 failed=0。跳跃检查采用 -explore-check -jump-check，测量 30、60、144 FPS 步长下原地、步行、慢跑和四个赛跑挡的落点、相机抬升、空中掉头、撞栏、失焦和传送复位。加 -jump-reel 可将跟随镜头、侧视帧和四挡连续三跳输出到 Views/Explore8。测试从游戏内部触发与空格相同的入口。

2026-12-22 的站姿与镜头测试日志放在 `..\Course-Test\RaceProfiles\relaxed-stand-3-*.log`。日服 DX12 探索与站姿分别通过 456 和 132 项，台服 DX11 分别通过 454 和 132 项，四份结果均为 `failed=0`。在 60 FPS 时间步长下，直道第四挡 W+A/D 一秒转过 24.55°，镜头滞后 3.07°，与上版相同。先松 W 再保持 A/D 0.4 秒，最低 63.16 km/h。步行按 D 转弯时直接切 S 或空一帧再切 S 均掉头 180°。掉头后持续按住 S，加按 A 或 D 0.3 秒，分别向左或右转 33°。快速起停、收步不新启跟随和鼠标接管也通过 30 / 60 / 144 FPS 时间步长验证。慢跑单按 A 或 D 长达 5 秒，逐帧检查连续转向、镜头跟随、速度以及松开后沿出弯方向收步。三个帧率下分别从俯角 3.6°、距离 10 米和俯角 46.8°、距离 1.7 米测试，最终镜头均为 18°、4.15 米。中途滚轮、鼠标接管、静止、C 环视、持续过弯和冲刺镜头均已覆盖。

触发回正后第 1 秒和第 2 秒的俯角与缩放进度分别约为 26% 和 74%。三个帧率都检查了手动斜行后逐渐恢复水平视角。两服均覆盖特别周、小栗帽、无声铃鹿及其 30 号服装。六次通用站姿采样中，双侧脚尖各外转 6°，双踝横距约 0.232，双腕横距约 0.51。横距在角色本地坐标测量并除以 BodyScale。小栗帽切入专属待机后，两脚各外转约 14.6° 和 6.4°，踝间距恢复为 0.278。

**默认服装额外检查**　日服 DX12 在 1920 × 1118 下单独运行 -explore-check，440 项通过，1 项未通过。特别周默认服装在冲刺采样时头部与身体朝向的夹角为 15.97°，超过原检查的 15° 上限。旧版复测同一项也为 15.97°，两次随镜头转动的头部漂移均为 0.00°。见 relaxed-stand-3-default-jp12.log、camera-recenter-1-default-jp12.log 和 camera-recenter-baseline-default-jp12.log。保留原动作和检查阈值。

下表取日服特别周草地直道、60 FPS 时间步长的独立测试。最后一列为持续约 0.1 秒、总输入 6 单位的鼠标修正测试，与不转向的停车测试分开采样。

| 松键前状态 | 速度（km/h） | 到停稳（秒） | 前进距离（米） | 同量鼠标输入最终转角 |
| --- | ---: | ---: | ---: | ---: |
| 慢跑 | 20.5 | 1.88 | 3.89 | 11.75° |
| 一挡 | 43.1 | 3.23 | 16.08 | 8.99° |
| 四挡 | 63.2 | 4.82 | 38.63 | 7.37° |

本机另用 `..\Course-Test\RaceProfiles\CheckHandling.exe` 从 `Viewer` 目录加载 `Model-Test` 的程序集，覆盖 149 组独立速度和 1 组默认值、四挡、三种时间步长、四个续跑时机，共 7,200 组通过。该辅助程序未纳入仓库。全新克隆可用上面的 Unity 回归入口。

## 部署、回退和提交

本轮只更新 `Sapporo-Natural` 的 `UmaViewer_Data\Managed\umamusume.dll`、`Notices\Daylight.md` 和外部的 `..\札幌赛场-自由探索.html`。新程序集 SHA-256 为 `862CB00F9F530AAC6C11771CA54140D11D370B627467B9D807490884C05DC57A`。关闭程序后，按 `..\历史资料\版本备份\札幌-20261224-碰撞更新前\更新后.csv` 核对当前文件，从该目录将上述三个文件恢复到对应路径，再按 `更新前.csv` 校验。两份配置均无需覆盖。

以下是本轮修改之前的基线记录。`Sapporo-Natural`、`Model-Test` 和 `Player-QA` 各有 201 个程序文件与当时的验证包一致。基线更新时只替换 `UmaViewer_Data\Managed\umamusume.dll`，SHA-256 为 `C35E173835E4DA66C82E811073161C407F94796BFC3EEE723A148A10EC092392`。原有配置、姿势和截图保留。

本机备份目录为 `..\历史资料\版本备份\札幌-20261224-a54bf0e`。`札幌播放器-a54bf0e.zip` 的 SHA-256 为 `53C732DEF932147CD9F9CFA3D73DBA4BDC04031F2E49587486A87111486D07E5`。压缩包仅含程序和说明，恢复时沿用本机配置与数据目录。

1. **部署前**　关闭目标目录的播放器，核对测试通过的副本和目标路径。记录文件清单及 SHA-256，备份将被替换的文件，保留本机 `Config.json`、`ResourceProfiles.json`、`Poses`、`Views` 和 `Screenshots`。只更新本轮验证过的程序、依赖和说明，避免把 QA 的配置和截图带入预览版。
2. **部署后**　重新比较目标文件和测试副本。用 `-sapporo-natural` 看全景，`-sapporo-explore` 看步行与慢跑，`-sapporo-race` 看赛跑。维护本机指南时同步 [自由探索页](Tools/sapporo_explore.html) 和中文 README 的探索段落，核对 `..\札幌赛场-自由探索.html` 与播放器 `Notices\Daylight.md` 的相对链接。
3. **回退**　关闭目标播放器，先按 `程序校验.csv` 的 `Hash` 核对现用程序。若仍是本版，用备份目录中的 `上一版\umamusume.dll` 还原目标的 `UmaViewer_Data\Managed\umamusume.dll`，再按 `Before` 核对。`部署记录.csv` 记录了三个目标目录与配置校验值。更早的 12 月 22 日增量备份仍在 `..\Course-Test\Sapporo-Natural-before-stride-20261222`。
4. **提交**　先检查 `git status` 和 `git diff`，按文件暂存，再看 `git diff --cached --stat` 和 `git diff --cached --check`。本机编辑器可能改写管线资产、图集、包锁、版本号和 Unity 服务配置，逐项确认与功能的关系。推送已有分支后比对 `git rev-parse HEAD` 与 `git ls-remote` 的提交号。
5. **分发**　Git 保存源码、必要资源、工具、许可和文档。构建产物、游戏数据、个人配置、原始比赛数据和测试记录留在仓库外。若需另发 Windows 包，使用 [打包工具](Tools/package_windows.py) 指定播放器目录与新 ZIP 路径，复核包内 `Notices` 和使用说明。

## 接下来优先验证什么

- **操控手感**　先试 W+A 后松 W 保留 A、A/D 连续换向、按住 D 持续转弯后切 S、掉头后保持 S 交替按 A/D。再试贴栏停稳后立刻起步、按住 C 环视和鼠标接管。自动测试已测方向和时序，节奏与镜头舒适度仍需试玩。
- **角色与窗口**　从全景选角、换装、切回单独观赏，观察第一帧及 Alt+Tab、最大化恢复时的手臂和头部。自动失焦和改尺寸检查不能覆盖每种显卡与全屏切换组合。
- **边界**　外围城市以远眺为主，步行地面按角色脚下采样，尚无逐脚台阶解算。改动碰撞或地形后重点测护栏缺口和广场。远景、DXR 摄影和全角色资源覆盖要按改动另测。
- **下一阶段**　开始新的开发阶段前，先到 GitHub 查找可复用项目，核查许可证、Unity 2022.3、URP 14 前向管线及 DX11 回退兼容性。记录采用或放弃的理由，复用代码时保留适用的第三方许可。每版交接更新功能提交号、验证范围、播放器位置、回退依据和未解决项。

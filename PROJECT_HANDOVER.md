# UmaViewer 汉化与札幌赛场交接

**2026-12-21 · 札幌 10001 · Windows x64**　当前交接范围是第三人称探索、赛跑及其回归测试。操作说明见 [中文 README](README.zh-CN.md)。后续接手时，先确认本地代码、实际运行的播放器和准备推送的分支。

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
2. **起步和换挡**　`WASD` 相对镜头移动。点按 `Shift` 切换步行和慢跑（1.10 / 5.70 m/s），起步约 0.5 / 1.2 秒。`R` 进出赛跑约 2 秒，每次进入从一挡起。赛跑时点按 `Shift` 循环 1 → 2 → 3 → 4 → 1。升挡各约 1.5 秒，四回一约 1.8 秒。`Gear` 表示所选挡，`stage` 表示当前加速段，连续点按可排队。
3. **过弯**　`ForwardSteering` 处理 W 加 A/D 的渐进转向和反打。手动控制时松开 A/D 平滑回到镜头方向，自动跟随时沿实际出弯方向直跑。`StepWalkMouse` 随实际速度将水平输入系数从 2.4 降至 1.15，阻尼时间从 30 增至 95 毫秒。慢跑及以上按 `8.4 / 当前速度` 限制角速度（弧度/秒，速度用 m/s）。鼠标和按键共用该限制。
4. **看向别处**　按住 `C` 时鼠标只环视，W 加 A/D 仍能拐弯。保持 W、松开 A/D 后沿新方向跑。松开 C 后镜头约 0.32 秒回到角色后方。按住 `Alt` 操作界面或 `Esc` 释放指针时会快速停下。失焦时清除缓存的转向和按键状态。
5. **松键收步**　松开最后一个移动键，沿退出时的实际朝向减速。仍有位移时鼠标可以修正路线，停稳后只转镜头。收步中重按 W 从余速续跑，挡位保留。碰撞损失的速度不能在松键期间自行恢复。

在 `Coast` 中，令 `x = max(0, 松键时速度 − 2.6)`，第一段用时为 `x × (0.19 + 0.0002 × x²)` 秒。中段减速最明显，降至 2.6 m/s 后再用约 1.3 秒收步。低于该速度直接进入缩短的收步段。以上均为操控调校值。

### 第三人称镜头跟随

在 [SapporoExplore.cs](Assets/Scripts/SapporoExplore.cs) 中，`UpdateWalkLook` 累计鼠标静止时间，`OrbitWalk` 遇到水平或竖直输入立即交还控制。约 2 秒无输入（`WalkFollowDelay`）且角色在移动时，`MoveWalk` 用 `SmoothDampAngle` 让水平镜头朝向 `yaw` 追随身体朝向 `heading`，阻尼时间 0.12 秒。俯仰和滚轮距离保持独立。C 环视、界面接管、失焦和传送会取消跟随。

跟随时 W 加 A/D 每步在当前朝向上累加转角，放开 A/D 就停止累加。单按方向键或后退时，`followBearing` 固定参考方向，防止相机转动带着角色不断打圈。鼠标在转弯中接管时保留已转过的方向。修改时应按实际输入顺序运行 `CheckWalkFollow`，同时核对角色朝向、位移和最终相机角度。

调研了 Unity 的 [Cinemachine 回正逻辑](https://github.com/Unity-Technologies/com.unity.cinemachine/blob/main/com.unity.cinemachine/Runtime/Core/InputAxis.cs)、[版本要求](https://github.com/Unity-Technologies/com.unity.cinemachine/blob/main/com.unity.cinemachine/Documentation~/InstallationAndUpgrade.md) 和 [Unity Companion Cinemachine Code License](https://github.com/Unity-Technologies/com.unity.cinemachine/blob/main/com.unity.cinemachine/license.txt)。该包支持 Unity 2022.3 和 URP。本工程已有相机避障、自由环视、摄影及赛道机位管理，沿用现有控制器与 Unity 内置的角度阻尼，无新增包或第三方源码。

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

2026-12-21 的镜头跟随测试日志放在 `..\Course-Test\RaceProfiles\follow-2-*.log`。日服 DX12 探索与站姿分别通过 396 和 81 项，台服 DX11 分别通过 394 和 81 项，四份结果均为 `failed=0`。用 60 FPS 时间步长在直道模拟第四挡 W+A/D 一秒，身体转过 24.55°，镜头滞后 3.07°。只保留 W 再跑 0.6 秒，身体方向不变，镜头误差约 0.001°。慢跑连续转过 188.68°，镜头通过 ±180° 边界时转向连续。

下表取日服特别周草地直道、60 FPS 时间步长的独立测试。最后一列为持续约 0.1 秒、总输入 6 单位的鼠标修正测试，与不转向的停车测试分开采样。

| 松键前状态 | 速度（km/h） | 到停稳（秒） | 前进距离（米） | 同量鼠标输入最终转角 |
| --- | ---: | ---: | ---: | ---: |
| 慢跑 | 20.5 | 1.88 | 3.89 | 11.75° |
| 一挡 | 43.1 | 3.23 | 16.08 | 8.99° |
| 四挡 | 63.2 | 4.82 | 38.63 | 7.37° |

本机另用 `..\Course-Test\RaceProfiles\CheckHandling.exe` 从 `Viewer` 目录加载 `Model-Test` 的程序集，覆盖 149 组独立速度和 1 组默认值、四挡、三种时间步长、四个续跑时机，共 7,200 组通过。该辅助程序未纳入仓库。全新克隆可用上面的 Unity 回归入口。

本次核对的 `Model-Test`、`Player-QA` 和 `Sapporo-Natural` 中，`UmaViewer_Data\Managed\umamusume.dll` 的 SHA-256 均为 `D029BD0F72E9BA28DF3FAECF934A5FA7C966CE9927F00E5A5A445CFB733B6AB3`。此值用于辨认本次本机产物，重新构建后需重新记录。

## 部署、回退和提交

1. **部署前**　关闭目标目录的播放器，核对测试通过的副本和目标路径。记录文件清单及 SHA-256，备份将被替换的文件，保留本机 `Config.json`、`ResourceProfiles.json`、`Poses`、`Views` 和 `Screenshots`。只更新本轮验证过的程序、依赖和说明，避免把 QA 的配置和截图带入预览版。
2. **部署后**　重新比较目标文件和测试副本。用 `-sapporo-natural` 看全景，`-sapporo-explore` 看步行与慢跑，`-sapporo-race` 看赛跑。维护本机指南时同步 [自由探索页](Tools/sapporo_explore.html) 和中文 README 的探索段落，核对 `..\札幌赛场-自由探索.html` 与播放器 `Notices\Daylight.md` 的相对链接。
3. **回退**　本次增量备份位于 `..\Course-Test\Sapporo-Natural-before-follow-20261221`。`manifest.csv` 的 `after` 与现用预览 201 个文件一致，`before` 与备份中的 8 个变更文件一致。回退这一次部署时，先确认目标仍对应 `after`，再按 `changed=True` 原相对路径还原，最后核对 `before`。该备份仅覆盖本轮变化，不能独立启动。配置和目录外的指南另存，按需单独恢复。
4. **提交**　先检查 `git status` 和 `git diff`，按文件暂存，再看 `git diff --cached --stat` 和 `git diff --cached --check`。本机编辑器可能改写管线资产、图集、包锁、版本号和 Unity 服务配置，逐项确认与功能的关系。推送已有分支后比对 `git rev-parse HEAD` 与 `git ls-remote` 的提交号。
5. **分发**　Git 保存源码、必要资源、工具、许可和文档。构建产物、游戏数据、个人配置、原始比赛数据和测试记录留在仓库外。若需另发 Windows 包，使用 [打包工具](Tools/package_windows.py) 指定播放器目录与新 ZIP 路径，复核包内 `Notices` 和使用说明。

## 接下来优先验证什么

- **操控手感**　不同鼠标 DPI 下对照直道微调、弯道持续转向、收步中反向修正和重按 W。另测按住 C 过弯后松开 A/D、贴栏停稳、停止后只转镜头。自动化用固定输入量，实际手感仍需试玩。
- **角色与窗口**　从全景选角、换装、切回单独观赏，观察第一帧及 Alt+Tab、最大化恢复时的手臂和头部。自动失焦和改尺寸检查不能覆盖每种显卡与全屏切换组合。
- **边界**　外围城市以远眺为主，步行地面按角色脚下采样，尚无逐脚台阶解算。改动碰撞或地形后重点测护栏缺口和广场。远景、DXR 摄影和全角色资源覆盖要按改动另测。
- **下一阶段**　开始新的开发阶段前，先到 GitHub 查找可复用项目，核查许可证、Unity 2022.3、URP 14 前向管线及 DX11 回退兼容性。记录采用或放弃的理由，复用代码时保留适用的第三方许可。每版交接更新功能提交号、验证范围、播放器位置、回退依据和未解决项。

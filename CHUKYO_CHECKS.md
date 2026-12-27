# 中京 10007 角色实跑复核

本页说明如何重跑。新增 5 条近景往返、六个坡口和图像检查见 [近景改动与验证](CHUKYO_NEAR.md)。实测结论应以对应构建的 Player 日志、计划表和导出结果为准。

[JRA 改建后赛道资料](https://www.jra.go.jp/facilities/race/chukyo/course/)记录了 2012 年 3 月重新开放后的左回路线。草 A 道和砂道各跑独立闭合圈，重点检查三、四弯、末直线约 2% 的上坡和分岔。两处可动障碍与其余五个号位只在临时障碍组装时测。开放通道按[场内设施](https://www.jra.go.jp/facilities/race/chukyo/rcmap/)和重建后的分层路面单独规划。公开资料不提供 Unity 坐标或楼板标高。

## 在本地 Player 运行

从 `D:\Projects\赛马娘\Chukyo-Integrated-Source` 运行以下 PowerShell。假设已构建当前 Player，使用独立标签保存每次运行，测试前准备好各组计划。省略 `-NoBuild` 可以先构建。选择已配置的本地资源档案，并关闭缺失资源下载。仅开 `-course 10007` 进入中京，勿混用会提前启动其他场地的专项参数。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Chukyo-Integrated-Source'
$qa = 'D:\Projects\赛马娘\Course-Test\Chukyo'
$track = "$qa\Track"
$stand = "$PWD\Assets\Resources\Chukyo\Stand"
.\Tools\ChukyoBuild.ps1 -NoBuild -Tag track11 -Api 11 -Test ('-chukyo-check -chukyo-mode laps,branches -chukyo-plan "{0}"' -f $track)
.\Tools\ChukyoBuild.ps1 -NoBuild -Tag track12 -Api 12 -Test ('-chukyo-check -chukyo-mode laps,branches -chukyo-plan "{0}"' -f $track)
.\Tools\ChukyoBuild.ps1 -NoBuild -Tag stands12 -Api 12 -Test ('-chukyo-check -chukyo-mode links,spots,photos -chukyo-plan "{0}"' -f $stand)
.\Tools\ChukyoBuild.ps1 -NoBuild -Tag ui12 -Api 12 -Test '-chukyo-check -chukyo-mode select'
.\Tools\ChukyoBuild.ps1 -NoBuild -Tag window12 -Api 12 -Window -Test '-chukyo-check -chukyo-mode perf'
```

`-chukyo-qa` 指向现有根目录，`-chukyo-pass` 为记录子目录，二者由脚本传入。默认计划目录为根目录，可以用 `-chukyo-plan` 改选。输出文件以新建模式写入，同名文件会中止本次试验。以每次日志里的 `[ChukyoQA] Finish faults=0`、实际图形设备、2560×1440 及独立审核结果共同判断。返回码 3 表示测试准备或执行异常，4 表示存在失败项。支线或单个飞越失败时保留已有记录，继续检查其他目标。

| `-chukyo-mode` 项 | 计划 CSV（首行为表头，坐标均为世界 XYZ 米，Y 向上） | 检查与输出 |
|---|---|---|
| `laps`（默认） | `routes.csv` 使用 `run,x,y,z`，名称 `lap-turf`、`lap-dirt`，末点重复首点 | 小跑和跑步一档共四圈。对应快圈名为 `pace-turf`、`pace-dirt`。保存 `avatar.csv` |
| `branches` | `branches.csv` 同上，`turf1600`、`dirt1400` 等名称触发原生闸位和距离选择 | 确认起跑闸显示后收起，重建物理场景，逐条实跑。非距离格式使用当前栏位。记录也写入 `avatar.csv` |
| `links` | `links.csv` 同上，每条路线从入口到出口 | 晴天正向 `-out`，雨天反向 `-back`，保存 `travel.csv`。无筛选且存在 `probes.csv` 时同时检查两侧阻挡 |
| `probes` | `probes.csv` 使用 `x,y,z,dx,dz,halfWidth`。末列为从中心点至两侧可见内表面的实测等距值 | 沿横向单位轴正负两侧分别投射身体胶囊并实际前进，记录首个物体、接触点、法线、站位漂移及半径和皮肤宽度修正后的误差到 `contact.csv` |
| `jumps` | `jumps.csv` 使用 `name,x,y,z,dx,dz,depth`。障碍中心地面点、跑进方向及沿跑向的全深度 | 另加 `-chukyo-hurdles` 启用临时障碍。逐个检查连续挡停，再独立助跑、起跳、落地及跑出，见 `flight.csv`、`jumps.csv`，不代表整场障碍赛 |
| `jump-controls` | 与 `jumps` 相同，可一同启用 | 每台做一次低速起跳挡停及左右各 15° 的斜向助跑飞越。按障碍法线量取进深。逐步与汇总数据分别见 `control-flight.csv` 和 `jump-controls.csv` |
| `spots` | 原导航落点 | 逐处调用原快捷到达，核对落点和碰撞，保存 `stops.csv` |
| `photos` | 可选 `shots.csv` 使用 `name,x,y,z,tx,ty,tz,fov` | 原相机渲染全景、终点四种天气、雨夜及给定视角 |
| `select` | 无 | 检查四种天气、雨量过渡、F8 开关、四次置障切换的渲染和碰撞数量、东京／中京／阪神／札幌／中京的原面板按钮命中和返回后角色动作 |
| `perf` | 无 | 仅限非批处理 Player。终点行走、飞马露台、围场、长屋绿篱与马圈前庭运镜，分开热身 120 帧，再各取 480 帧，输出 `milliseconds.csv` |

路线和机位名使用不含路径分隔符、引号及逗号的唯一名称。多模式以英文逗号分隔。`-only lap-turf,pace-turf` 按前缀筛选路线、障碍或自定义机位。`-chukyo-shots view-,lap-turf-start` 可只保存指定前缀的图片，所有路线照常检查。`-motion-only` 关闭截图，不能和 `photos` 同用。临时障碍的 `jumps`、`jump-controls` 可以一起运行，和常规平地跑圈分开执行。

## 复核约定

- 路线仅在起点调用一次 `HanshinProofPose`。使用生产探索控制器 `MoveWalk` 及角色动画，单步 1/60 s，运行中只调整转向或档位。记录 `starts.csv` 的实际起点及 `routes.csv` 的航段数、实跑距离、最大高度变化、航点误差和异常。遇到连续停滞时，在 Player 日志中搜索 `stop leg=` 可定位目标点、实际位置、前方碰撞物及法线。首个净空或支撑异常见 `first fault leg=`。
- `avatar.csv` 的首行是静止起点，帧号从 1 开始，`u,n,height` 对应 X,Z,Y。每步记录水平累计里程、实际速度、身体净空、落脚支撑、动画头骨和跟随视线。地表名来自脚下单独向下射线，台阶边缘的中心射线与足盘支撑可能不同。
- `travel.csv` 的帧 0 是移动后的首步。异常掩码 1、2、4、8 对应身体、支撑、头部、镜头。遮雨仅按头部位置采样。三维航点偏差最多 0.34 m，终点小于 0.23 m，单步升降小于 0.185 m，横向接触误差小于 0.045 m。
- 使用技能的两个独立只读脚本复核。调整目录及探针数以匹配预生成计划。仅整套未筛选的路线用于全量结论。
- 批处理的模拟步数和手动截图均不计 FPS。普通窗口中使用连续两帧的实际时间差，保留慢帧，平均 FPS 为 1000 除以平均毫秒数，P99 取升序第 ⌈0.99N⌉ 个值，1% low 取最慢 ⌈0.01N⌉ 帧平均毫秒数的倒数乘 1000。这是 Player 主循环帧间隔，不能替代显示器呈现时序或 GPU 专用计时。

```powershell
$audit = "$HOME\.codex\skills\umaviewer-racecourse\scripts"
$python = 'D:\anaconda3\python.exe'
& $python -B -X utf8 "$audit\audit_laps.py" "$track\lap-profile.json" "$qa\track11\avatar.csv" --peer "$qa\track12\avatar.csv"
$count = @(Import-Csv -LiteralPath "$stand\probes.csv").Count
& $python -B -X utf8 "$audit\audit_links.py" "$stand\links.csv" "$qa\stands12" --probes $count
& $python -B -X utf8 '.\Tools\ChukyoChecks.py' $track --branches "$qa\track12"
```

最后一条命令复核七条支线的首点、航段顺序、距离、速度、支撑和净空。还可加 `--jumps "$qa\jump12"` 复核七台正向飞越记录，加 `--controls "$qa\jump12"` 复核二十一组低速和斜向对照试验。飞越计划和运行方法见 [CHUKYO_HURDLES.md](CHUKYO_HURDLES.md)。

## 复用依据

在 GitHub 检查了 Unity Performance Testing 的 [FramesMeasurement 实现](https://github.com/needle-mirror/com.unity.test-framework.performance/blob/3.7.0/Runtime/Measurements/FramesMeasurement.cs)、[包清单](https://github.com/needle-mirror/com.unity.test-framework.performance/blob/3.7.0/package.json)及 [Unity Companion License](https://github.com/needle-mirror/com.unity.test-framework.performance/blob/3.7.0/LICENSE.md)。该实现不依赖特定渲染管线，但 3.7.0 要求 Unity 6 并依赖 Unity Test Framework，本工程采用 Unity 2022.3、URP 14.0.12。未移植外部代码或安装新包。直接复用仓库内 `TokyoChecks`、`InfieldLinkChecks` 的生产控制器和物理检查方法，以及 `CheckFrames` 的相机渲染接口。保留所有慢帧和原始 CSV，以便核查画面及移动问题。

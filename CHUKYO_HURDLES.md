# 中京 10007 的草地置障

默认平地模式保留完整草、砂路线。自由镜头状态按 F5 或使用赛场面板切换七台障碍，按 V 进入探索后，键盘入口停止接受障碍切换。要改变配置，先退出探索。命令行 `-chukyo-hurdles` 在每次进入中京时启用障碍。

## 改建后的布置

[JRA 中京赛道介绍和各号障碍参数](https://www.jra.go.jp/facilities/race/chukyo/course/)说明 2012 年 3 月重开后在芝道临时布置障碍，给出了各号的高度、纵深和竹柵尺寸。[官方立体图](https://www.jra.go.jp/facilities/race/chukyo/course/img/pic_course_3d.jpg)用于辨认对面直道、三四弯、直线和二弯引入的位置。[2020 年中京赛道分析](https://note.com/yupikeiba/n/n58a604a4db53)给出了号位顺序，[2025 年整理](https://note.com/cute_gecko3557/n/n2d7e2ea8d749)和[2020 年代替赛现场记录](https://ameblo.jp/senohia7027/entry-12626246607.html)可交叉检查二弯口袋的第七台以及两条直线的数量。折合长度、标高与坐标只在本地 10007 模型上成立。

这里选用 **3300 m 组态的七个号位**。第七台只在口袋支线，主环有六台。3000 m 从对面直道起跑，正常路线绕过第七台。游戏中没有强制起跑顺序或计分赛制，也没有另加改建前的斜穿跑道。4、6 号按可动式处理，底部加轮架。其余为片面竹栅。绿色软垫、白色斜纹和草绿色枝条参考[中京飞越照片](https://hmx12.blog72.fc2.com/blog-entry-4461.html)，支架、束带、模块数和轮架细部为重建推定。

下表的高度、纵深来自 JRA，纵深沿跑向量取。表内的模型站距和横向跨度均为本项目数值，官方未公布精确安装坐标。横向跨度由两侧实际启用的内外栏杆截面扣除两端各 0.32 m 安装余量得到。中心位置按地形分布和示意图落在相应区段。主环站距从模型终点投影沿内栏轴向左回量取，不能直接换算为比赛剩余米数。

| 号 | 区段 | 选取站距 m | 高度 m | 纵深 m | 模型横跨 m | 地面拟合最大偏差 mm |
|---:|---|---:|---:|---:|---:|---:|
| 1 | 对面直道前段 | 526 | 1.30 | 1.55 | 30.548 | 0.2 |
| 2 | 对面直道近坡顶 | 658 | 1.30 | 1.55 | 30.185 | 0.8 |
| 3 | 对面直道后段 | 790 | 1.30 | 1.55 | 29.824 | 3.0 |
| 4 | 三、四弯之间 | 1073 | 1.20 | 1.15 | 28.339 | 1.7 |
| 5 | 最后直线坡脚 | 1402 | 1.30 | 1.55 | 29.958 | <0.1 |
| 6 | 最后直线上坡后 | 1540 | 1.20 | 1.80 | 29.959 | <0.1 |
| 7 | 二弯口袋引入段 | 支线 | 1.30 | 1.55 | 30.380 | <0.1 |

## 测量和实现

`Tools/ChukyoHurdles.py` 从 `axes.csv` 以约 0.5 m 采样取最近站点，用 `(dz,-dx)` 作外法线，从 `branches.csv` 的芝 1600 m 引入线取得第七台横断面。按默认栏组投影有效顶梁，再回到 `turf_lm00` 和 `turf_lm01` 原始三角形取高。每台按 101×9 个脚印点检查横坡和纵坡，平面拟合最大的约 3 mm 是与本机网格的偏差。每条中央路线另取助跑 25 m、跑出 10 m 共 351 个支撑点。按轨迹至启用栏杆三角形水平投影的最短距离计算，七条跑道最小净距 12.111 m，未扣角色半径。这组离线几何结果不能证明角色已经成功飞越。

`ChukyoHurdles.cs` 首次启用时以现有 `Sector`、`Batch` 和 `Flush` 生成网格。软垫、竹束实体、后杆、支架和轮子的碰撞与渲染共用轮廓。柔性叶尖、贴面纹饰按近景显示。再次关闭时同步停用所有可见物并移除七个 `WalkMeshes` 实体项，下次开启直接恢复。关闭赛场时沿用原有网格生命周期。跳跃沿用生产控制器的起跳检测、弧线扫掠和落脚逻辑。

在 GitHub 查阅 [FenceWrangler 的 Fence.cs](https://github.com/ashleyseric/FenceWrangler/blob/d4f523a5f25028d1680b8683e1dd6b4e7beb6e1d/Assets/AshleySeric/FenceWrangler/Scripts/Fence.cs)，文件头提供 MIT 许可。[版本文件](https://github.com/ashleyseric/FenceWrangler/blob/d4f523a5f25028d1680b8683e1dd6b4e7beb6e1d/ProjectSettings/ProjectVersion.txt)为 Unity 2018.1.0b5。围栏分段与网格拼接可借鉴，工程未验证 Unity 2022.3 的 URP 14 和本查看器私有物理场景。选用仓库已有的参数化几何、材质与碰撞接口，没有引入外部代码、纹理或原始现场照片。

## 独立飞越结果

首轮 `Hurdles1` 的 2560×1440 DX11 Player 记录显示，动画角色 1001 的身体缩放为 0.9829，胶囊半径为 0.2752 m，皮肤间距为 0.0180 m。七次步行施压都首先命中了对应的 `Chukyo | hurdle N solids`。普通竹栅挡停在障碍中心前约 1.0682 m，4、6 号分别为 0.8682 m、1.1932 m，稳定段的漂移按四位小数计为零。

七次正向助跑各记录 211 步。按 `Tools/ChukyoChecks.py` 复核 `flight.csv` 后，离地峰值约 1.9196 m，落地位置在障碍中心之后 5.2027 至 5.2040 m，七组均继续跑出超过 9.18 m。身体、动画头骨和镜头异常均为零，最终落点支撑通过。

第二轮 `Jumps2` 使用 2560×1440 DX12。七组正向飞越的 1477 步记录和汇总表与首轮逐字节一致。另有 5978 步对照数据。七次低速起跳的速度为 1.0995 至 1.1023 m/s，均未越过障碍，落在近侧，挡停后的漂移按五位小数计为零。左右各 15° 的十四次助跑全部飞越，落地点在中心法线方向 5.0241 至 5.0270 m 处，身体、头部和镜头异常均为零。`Change2` 四次切换后，可见与物理障碍组数同步变为 7、0、7、0。

以上为分台批处理试验，未量测真实渲染帧时间，未覆盖连续赛制、所有横向位置或其他角色体型。

## 复测

在中京工作树执行以下命令。第一步要求已有 10007 的勘测和赛道生成结果。默认会比较当前源表并更新本地 `Track\jumps.csv`，仅在确认测量版本发生变化后使用 `--update` 写回 C# 常量。接着使用已构建的中京 Player 进行两次独立试验，标签必须唯一。最后用只读脚本核对实际运动轨迹。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Chukyo-Integrated-Source'
$qa = 'D:\Projects\赛马娘\Course-Test\Chukyo'
& 'D:\anaconda3\python.exe' -B -X utf8 '.\Tools\ChukyoHurdles.py' "$qa\Survey" "$qa\Track"
.\Tools\ChukyoBuild.ps1 -NoBuild -Tag jump12 -Api 12 -Test ('-chukyo-check -chukyo-hurdles -chukyo-mode jumps,jump-controls -chukyo-plan "{0}\Track"' -f $qa)
.\Tools\ChukyoBuild.ps1 -NoBuild -Tag selector12 -Api 12 -Test '-chukyo-check -chukyo-mode select'
& 'D:\anaconda3\python.exe' -B -X utf8 '.\Tools\ChukyoChecks.py' "$qa\Track" --jumps "$qa\jump12" --controls "$qa\jump12"
```

`select` 连续四次检查显隐和物理流计数。`jumps` 对每个号位先步行持续施压，确认真实挡停，再用带动画角色独立助跑、起跳和落地。起跳位置、速度、最高点、落地点及每帧身体、头部和镜头检查写入各标签的 `jumps.csv` 与 `flight.csv`，与输入计划目录分开。

`jump-controls` 在每台以低速步行起跳，检验落在近侧并持续挡停，再以左右各偏 15° 的方向助跑，检验斜向飞越和跑出。用 `--controls` 读取 `jump-controls.csv`、`control-flight.csv` 并按障碍中心和跑向复算每步进深与横向偏差。其他实跑和切场检查见 [CHUKYO_CHECKS.md](CHUKYO_CHECKS.md)。

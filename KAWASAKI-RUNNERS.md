# 川崎 10103 玻璃与步行复查

分支 `feature/kawasaki-glass-runners` 从 `feature/kawasaki` 的 `697a3d4` 分出。本机独立目录为 `D:\Projects\赛马娘\Kawasaki-Pane`。启动入口为 `启动川崎玻璃实跑.cmd`，对照页为 `Kawasaki-QA\川崎玻璃与实跑.html`。启动脚本使用 2560 × 1440 和 D3D11，本机资源路径保持独立。没有打包角色资源或要求下载角色。

## 改动

- 大气合成会读取不透明画面。川崎玻璃移到它之后、雨雪之前，读取赛场自身的天空和云层，按方向混入天空、廊柱和灯带的近似反射。立面有细线与间断防撞标记。真实出入口不放玻璃。玻璃与 `feature/kawasaki-portrait` 共享基础提交 `c1650db`，最终材质沿用 `340010e` 的同一文件。
- 重建内栏观赛台端面和正面，只保留一层外表面。草地游乐场的沙池木沿向外错开 9 mm。四块地下通道及出入口导视牌的字面与底板间距从 1 mm 增到 9 mm。共用招牌函数保留原默认值。
- 一号看台二层前排转身时，长发曾与顶栏交叠。按通行需求把实物踏面延伸 16 cm，外移同一排护栏和两端收口，碰撞与可见几何一起重新导出。该局部尺寸为通行调整。未缩放通用角色碰撞体。
- 川崎步行时，按当前模型鞋跟、前掌和鞋尖的局部形状检查相邻较高踏面。只在换角色后的首次姿态读取一次鞋形。移动过程中按原腿长和屈膝方向调整腿部，保留鞋子朝向，起跳使用调整后的支撑点。跳跃期间及其他场地跳过。保持原有选场、步态、移动速度、相机和天气逻辑。
- 诊断参数只在 `-course 10103 -kawasaki-check` 中使用。选角走原预览加载器，核对角色、头部、服装和实际缩放。要求已有本地资源、关闭缺失下载，常规启动不执行诊断。

## 复现

使用 Unity 2022.3.62f3c1、URP 14.0.12、PowerShell 7 和带 NumPy、OpenCV 的 Python。下列示例在本工作树根目录执行，测试输出标签应使用新名字。已有生成的场地资源，可直接打包。重建几何的顺序仍为 `KawasakiPlan.py`、Blender 5.2 LTS 执行 `Kawasaki.py`、`KawasakiBake.py`。

```powershell
$ErrorActionPreference='Stop'
$qa=[IO.Path]::GetFullPath((Join-Path (Get-Location) '..\Kawasaki-QA'))
$python='D:\anaconda3\python.exe'
& .\Tools\KawasakiPlayer.ps1 -BuildOnly -Tag Verify
$routes='stand1-4f,stand2-4f,stand1-terrace,stand2-terrace,stand-link,stand-kentucky,shop-aisle,underpass,above-passage,ramp-lawn,park-apron,park-horse,park-picnic,park-mesh-bridge'
$roles=@{Inari='1034/00'; Scarlet='1009/0001_00_02'; Ship='1007/00'; Akebono='1028/0002_00_00'}
foreach($tag in $roles.Keys){
    $options="-kawasaki-check -kawasaki-runner $($roles[$tag]) -kawasaki-outfit -kawasaki-burst -view-filter shop-stairs -only $routes"
    & .\Tools\KawasakiPlayer.ps1 -NoBuild -Tag $tag -Test $options
    & $python -B -X utf8 .\Tools\KawasakiMovingCheck.py "$qa\$tag" | Tee-Object -FilePath "$qa\$tag\review.json"
    if($LASTEXITCODE){throw $tag}
}
& .\Tools\KawasakiPlayer.ps1 -NoBuild -Tag VerifyWorld
& .\Tools\KawasakiPlayer.ps1 -NoBuild -Tag VerifyPanel -Test '-kawasaki-check -test-select'
& $python -B -X utf8 .\Tools\KawasakiSurfaceCheck.py "$qa\Refine" --plan
& .\Tools\KawasakiPlayer.ps1 -NoBuild -Surface -Tag SurfaceRun
& $python -B -X utf8 .\Tools\KawasakiSurfaceCheck.py "$qa\Refine\SurfaceRun"
& $python -B -X utf8 .\Tools\KawasakiWindowCheck.py "$qa\Pane" --plan
$bin=(Resolve-Path '..\CourseViewer-Integrated-Kawasaki').Path
$options="-batchmode -noaudio -course 10103 -force-d3d11 -screen-fullscreen 0 -screen-width 2560 -screen-height 1440 -kawasaki-check -photos-only -kawasaki-qa ""$qa\Pane"" -kawasaki-pass WindowRun -logFile ""$qa\Pane\WindowRun.log"""
$proc=Start-Process -FilePath "$bin\UmaViewer.exe" -WorkingDirectory $bin -WindowStyle Hidden -ArgumentList $options -PassThru -Wait
if($proc.ExitCode){throw 'WindowRun'}
& $python -B -X utf8 .\Tools\KawasakiWindowCheck.py "$qa\Pane\WindowRun"
```

## 判读

1. `travel.csv` 每步检查身体、脚下支撑、头部和跟随镜头。角色沿真实路径以 60 Hz 输入移动，不在途经点瞬移。每条连通路线正向晴天、反向雨天。
2. `outfit.csv` 每 12 步抽样当前可见蒙皮网格，记录各高度带和方向的实际外缘点。头发、头部、身体、尾巴、低于身高比例阈值的鞋区分别计数。鞋区只检查高于当前支撑面 1 cm 以上的踏面，避免将正常着地误记为问题。穿越深度超过 15 mm 记为疑点，另存现场帧。抽样不代表每个顶点、每种穿搭和每一帧。指标不覆盖角色内部布料与身体之间的自碰撞。
3. `burst.csv` 记录跟拍镜头的实际位置和朝向。楼梯、地下道、坡道、草坪和内栏台阶各 11 个连续移动步。分别在角色左右固定表面投影，比较同一点的相邻帧。任一颜色通道变化超过 32 级计一次，比例达到 1% 需复核。风、细节采样和正常遮挡也会引起亮度变化。
4. 玻璃正视对照固定天气和时间，用近裁剪面分离有无玻璃。检查画面差异和窗后对比度。横移时跟踪全程可见的五个防撞标记内部，近景立柱会经过右侧标记，因此将该遮挡区留给原图检查。另跟踪观赛台两端，防止两种颜色各自稳定却在不同视角切换。

## 本机验收

- `CheckShort` 稻荷一 139 cm 专属服，`CheckSport` 大和赤骥 163 cm 体操服，`CheckGold` 黄金船 170 cm 专属服，`CheckTall` 菱曙 180 cm 夏制服。四组各 28 段、57,674 个模拟步、2,015.204 m。合计 230,696 步、8,060.816 m、19,268 组蒙皮抽样，920,950 个外缘检查点。四份 `review.json` 的 `review` 为空。
- 首轮记录的复现位置包括稻荷一的 `underpass-out` 第 324 步及 `stand2-4f-back` 第 1272 步、大和赤骥的 `stand1-terrace-back` 第 0 步、菱曙的 `stand1-4f-back` 第 2112 步。复测各保留 `down-passage.png`、`down-stand.png`、`turn.png`、`down-wing.png`。转身紧靠护栏时，跟随镜头仍会按原逻辑拉近。
- 四组跟拍每处共 44,080 次相邻帧比较。楼梯和内栏台阶均为 0 次超过 32 级，地下通道 14 次，出口坡道 1 次，草坪 179 次。单个角色各区域比例均在 0.44% 以下。原截图对应的 8 处固定横移区域均无超过 32 级的变化。玻璃内外正视变化中位数由 0、1 提高至 22、15 级，窗后对比度分别保留 77.8%、83.0%。5 个防撞标记内区 31,950 次相邻帧比较没有超过 32 级的变化。
- `Full` 和 `Full12` 在 D3D11、D3D12 分别通过 3 条环线、58 段连接路线、21 个传送点、10 次双侧接触和 8 次护栏接近及起跳。独立核验文件 `lap-audit.json` 与 `link-audit.json` 通过，通道轨迹和接触记录一致。`Switch` 验证川崎、阪神、东京、札幌、川崎的切换、降雨恢复和角色重新挂接。
- `FrameTime` 在 RTX 5070 Laptop GPU、D3D11、2560 × 1440、关闭垂直同步、帧率限制 60 下测量。主直道、第一弯和游乐草坪每处预热 120 帧并记录 480 帧。平均帧率分别为 59.98、59.99、59.99，P99 帧时间分别为 17.20、17.10、17.16 ms。此结果不代表所有相机或其他硬件。

## 复用检查

- [Unity URP Screen Space Refraction](https://github.com/omid3098/Unity-URP-ScreenSpaceRefraction) 使用 MIT 许可。屏幕颜色折射依赖不透明画面，与本项目大气合成次序不符，沿用川崎玻璃和已有天气函数。
- [Unity Z-Fight Finder](https://github.com/AetherAllan/unity-zfight-finder) 使用 MIT 许可，面向编辑器的渲染对象检测。这里的重复面位于同一 HNG2 分组内部，采用导出三角形检查和 Player 同点投影。
- [IKFootPlacement](https://github.com/plonkabartosz/IKFootPlacement) 在说明中列出 MIT 许可，依赖 Animation Rigging 的双骨约束。项目已装 Animation Rigging 1.2.1，角色使用手动求值的 PlayableGraph，直接复用现有双骨求解函数，避免并行写骨骼。
- [Unity Test Framework 1.1.33](https://github.com/needle-mirror/com.unity.test-framework/tree/1.1.33) 适用 Unity Companion License。继续使用本项目 Player 检查器才能覆盖本地选角及图形设备。

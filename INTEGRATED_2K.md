# 六场整合版 2K

本地工作树 `D:\Projects\赛马娘\Integrated-2K\Source` 使用 `integration/venues-2k`。共享 Git 位于 `Hanshin-Integrated-Source\.git`。此分支无推送，也没有把中山作为合并源。保留原赛道选择器内已有的其他项目。

## 合入范围

|来源|场地|分支头|整合提交|
|---|---|---|---|
|feature/infield-links|札幌 10001、东京 10006、阪神 10009|93ba5d3|基线|
|feature/kyoto|京都 10008|c250b57|644839d|
|feature/chukyo|中京 10007|64c206c|fbd8ddc|
|feature/kawasaki-2k|川崎 10103|d8c8807|4e166ca|

- 各场独立创建、切换、销毁看台、地面支撑、传送点、天气和角色遮罩。F8 开关按场地保留。札幌沿用自然模式。川崎玻璃、人像、鞋底及后廊均已在完整分支内，勿叠加旧版人像参数。
- 川崎正午室外晴、阴、雨、雪脸光依次为 0.9700、0.9900、0.9508、0.8900。京都为 1.0000、0.9069、0.7900、0.9065。保留两套独立处理。
- 整合实跑暴露出阪神直道传送点依赖闸门位置，原草地落点跑 2.64 米即遇护栏。将草地及砂地改为本机 `Hanshin-Infield-20261226/Circuit.csv` 记录的直道坐标和朝向，护栏保持碰撞。两种图形接口下均通过地面类型及前进 22.03 米检查。
- 原分支独有的 304 个新增文件均保留。合并前使用 [Git](https://github.com/git/git) 自带 worktree 和三方合并流程（GPLv2 工具，不随客户端发布）。检查了 [unity-meta-audit](https://github.com/0530ry/unity-meta-audit)（MIT，独立元数据检查）和 [UnityYamlMergeDemo](https://github.com/junomation/UnityYamlMergeDemo)（未确认许可，针对场景与预制体）。本轮冲突主要在 C# 和 URP 着色器，实现按场地分派和本地 GUID 检查，无新增运行时依赖。

## 启动与复测

使用项目根目录 `启动六场整合版2K.cmd`，或 `启动六场整合版2K-DX11.cmd`。默认从札幌进入，2560 × 1440 窗口。由原选择器切场。保留 V 探索、R 赛跑和天气按钮。使用本机已有资源配置，切勿把个人配置、角色数据和实测截图加入 Git。

本轮验证来自独立 Windows Player、RTX 5070 Laptop GPU。测试程序调用界面按钮、实际模型和生产移动控制器。每种接口分别让角色在六场起跑、减速和切换晴阴雨雪，切场后检查旧的角色与场地释放。再关闭京都增强、切到中京和川崎、返回京都、恢复增强并回札幌。回归页及原始数据在工作树上一级的 `六场整合版2K-验收.html`、`QA`。正式版对应 build-C、Final-11 / 12、Run-* 和 Launcher-*。Six-* 是定位阪神旧落点的早期测试。

|场地|DX12 主要运动测试|补充检查|
|---|---|---|
|京都|101 条，26.314 km|内、外、砂地，30 个传送点，16 组玻璃与门洞，172 组栏杆和灌木检查，8 组障碍|
|中京|85 条，16.903 km|23 个传送点，22 次接触，7 组跳栏和 21 组对照|
|川崎|85 条，9.674 km|DX11 重跑 85 条。另以四种身高各跑 40 段，包含四处后廊上下与梯下横通道。双接口玻璃门、人像、雪阴双向渐变|

汇总距离按三场 DX12 的 routes.csv 累加，含往返与不同起点。服装检查每 12 步采一次蒙皮外缘。以上为固定路线抽样，不代表全地图穷举或实时帧率。构建日志有 StandaloneFileBrowser 的 System.Drawing.Font / Region 字段解析警告，文件对话框未专项验证。

## 重建

在独立工作树使用 Unity 2022.3.62f3c1、URP 14.0.12。工程上级目录应与其他构建分开。编辑器批处理入口 `HanshinIntegratedBuild.Windows2K` 输出 `..\Racecourses-2K\UmaViewer.exe`，原 `Windows` 入口不变。构建后，从源码根目录用 PowerShell 7 运行下列命令。配置使用本地绝对资源路径，打包工具保留已有用户配置，并核对数据和许可文件。

```powershell
$root='D:\Projects\赛马娘'
& .\Tools\Integrated2KPack.ps1 -ProfileDirectory "$root\Kawasaki-Pane\CourseViewer-Kawasaki-2K" -TokyoNotice "$root\CourseViewer-Integrated-InfieldLinks\TOKYO-GEODATA.txt" -KyotoDistrict "$root\Kyoto-Surface-QA-1227\Geodata\district.json"
$tag=Get-Date -Format 'yyyyMMdd-HHmmss'
& .\Tools\Integrated2KRegression.ps1 -Tag $tag -Apis 12,11 -Cases Cycle,Selector,Glass
& .\Tools\Integrated2KRegression.ps1 -Tag $tag -Apis 12 -Cases Kyoto,Chukyo,Kawasaki,Legacy
& .\Tools\Integrated2KRegression.ps1 -Tag $tag -Apis 11 -Cases Kawasaki,Runners
```

批处理开关 `-integrated-2k-check` 要求 `-batchmode -course 10001 -sapporo-natural` 与已创建的截图目录。集成测试脚本按标签隔离记录。京都测试输入在 `Tools/IntegratedKyotoPlans`，中京和川崎沿用各自原有路线文件。重测时使用新标签，勿覆盖已验收的本机版本。

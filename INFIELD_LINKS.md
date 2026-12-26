# 东京与阪神的内场通道、花园和坡道

在 `D:\Projects\赛马娘` 打开「启动东京10006」或「启动阪神仁川」。载入角色后用 V 开启自由探索，点击快速到达旁的页码，选下表里的地点。按 B 也可循环到达。整合版输出在 `CourseViewer-Integrated-InfieldLinks`。四个启动脚本只换了播放器目录，上一版入口各有一份 `-20261226内场通道前.cmd` 备份。独立的「启动阪神10009」仍指向其旧版本。

## 对照截图找位置

| 场地与按钮 | 可以走的路线 |
| --- | --- |
| 东京 · 砂地西口、砂地东口 | 截图一、二。沿两侧绿篱间的红坡下行，直走通到另一口。地下丁字口转弯，经支线接到原有地下马道，可继续往本马场或亮相圈 |
| 东京 · 内场西廊、内场东廊、内场南口 | 截图三。西廊从绿色顶棚下进入，沿黄色导向砖通往东廊，中途有通往南口的支路 |
| 东京 · 花园台阶、花园缓坡 | 截图四。正对上层平台为九级短梯，沿花架下层小路可从下平台转进折向坡道。保留花架下方的横穿路线 |
| 东京 · 东侧马道 | 东侧两段旧红坡通过短弯相连 |
| 阪神 · 内场马道、直道马道 | 四处坡口与一条下穿直道的支路，两个丁字口都能换方向 |
| 阪神 · 内场连廊、看台坡道 | 从宽坡过地下弯廊到看台侧，回程沿弧形坡道下行 |
| 阪神 · 后直马道、内场岔口 | 后直道下穿水槽，低门洞接入侧支。原看台中央马道仍通亮相圈 |

本轮按两场原模型的实际高差分别处理。阪神没有套用东京花架旁的短梯。原看台两侧关闭的服务门仍保留。角色操作、天气控制、赛道列表和场外建筑沿用原工程。

## 依据和限制

- [JRA 东京场内导览](https://www.jra.go.jp/facilities/race/tokyo/rcmap/)、[府中西地下通路现场资料](https://www.tokyokeibajo.com/s/westway.html)、[中央地下通路现场资料](https://www.tokyokeibajo.com/s/eastway.html)用来区分内场人行通道和马匹作业区。另参考[东京赛道开放记录](https://www.tokyokeibajo.com/2011/20110911.html)。已有通往富士看台的中央通道另行保留。
- [JRA 阪神场内导览](https://www.jra.go.jp/facilities/race/hanshin/rcmap/index.html)与[2025 地下马道参观记录](https://note.com/routu_note/n/na0a09567d78b)用于核对设施用途。既有场景的时代基准保持不变。
- 7 个东京口、9 个阪神口的位置、坡面边线和花园高差取自现有场地网格。未取得地下竣工图。各口的具体配对、公众或作业用途、支线、深度、照明、标识、花园步梯与沿墙缓坡均属场景设计推定。站在内场西廊顺黄色导向砖能走到东、南两口，没有据此断言现实西地下通道只在内场中穿行。此版也不提供真实场地导览或无障碍合规保证。
- 本阶段在 GitHub 查验了 [Path Creator](https://github.com/SebLague/Path-Creator)（MIT，工程标示 Unity 2021.3.2f1）与 [Tunnel Generator](https://github.com/UfukApaydin/Tunnel-Generator)（Unlicense）。前者提供路径采样，后者的 URP 14 兼容性未获验证。两者均缺少本项目 HNG2 的通行、遮蔽与物理分流，沿用了既有 Blender 导出器，无新依赖。

## 工程与修复记录

开发基线为 `28702b0`，Unity 2022.3.62f3c1、URP 14.0.12、Blender 5.2.6。独立分支 `feature/infield-links`。场地坐标采用每场自己的 U、N、高程，单位米。

- `Tools/InfieldLinks.py` 按实有入口截面插值，弯段使用带高度的二次曲线。楼梯保留每一级的表面，栏杆按实体接触，地下段独立分区。双向标牌、灯具、缝隙、排水沟、侧壁护垫、扶手、导向砖、墙上山景、花池和雨棚桁架均为程序化几何。雨天表面与遮蔽接入已有系统，材料细节在 `InfieldFinish.hlsl`。室内明暗使用近似的间接照明，未做实测照度标定。
- `InfieldLinks.cs` 校验拓扑与门洞坐标，复制并替换使用中的局部网格，卸载时恢复原引用。改动限于 16 处封口、对应坡床和花园原楔形坡。外部包不落盘改写。弯坡路面用同一组横断面生成可见几何、地面碰撞与导向砖，避免旧三角形从砖带中穿出。东京原地下马道南侧实际让出了四段墙和护栏。
- 东京花园两层相差约 1.41 米，原灰坡水平投影约 3.3 米。直接路线改为九级踏步，旁边另设约 11.65 米长的斜段，前后留平台。实跑发现转角撞栏，改为约 2.42 米宽的下平台。花架横道单独往返验证。
- 阪神后直道路径的原方案穿过已有深槽。新段在模型局部高程约 −8.91 米处下穿。支口绿篱的根部伸入门洞，保留绿篱，将入口地坪与两侧挡墙下端降低 0.655 米。阪神原遮蔽图西侧范围外用稀疏高度表补足角色的室内判断。
- 目录中的两份 `*-Links.blend` 是本轮增量源文件，使用原生比例。完整合成场景在 Unity 里加载场地时生成。原马道工程及主场资源继续参与构建。

## 2K 实跑复核

检查产物位于 `D:\Projects\UmaViewer-AgentProjects\Infield-Links-20261226`。打开同级 `内场巡览.html` 可按路线切换晴、雨天原图并查看轨迹。地面覆盖、身位、头部、跟随镜头和端点均由原角色控制器检查。每段开始时定位到起点，途中只通过转向和 `MoveWalk` 驱动角色。去程晴天，回程雨天。以 1/60 秒为模拟步长，每次更新做检查，采样数不等于渲染帧数。

| 记录 | 往返路线 | 水平累计 | 移动采样 | 接触测试 | 新增快速点 |
| --- | ---: | ---: | ---: | ---: | ---: |
| T4、Tdx4 | 8 | 2826.60 米 | 62533 | 12 | 8 |
| H4、Hdx4 | 6 | 2385.37 米 | 53270 | 10 | 6 |

两种图形接口各跑一次全套，相应 `travel.csv`、`contact.csv` 逐字节相同。表中只计一套，线路有重叠。全套 28 次单向行程和 22 次侧碰均通过，采样异常 0。旧马道另做往返，阪神前庭原 62 条路径与东京原 75 条路线通过。已验收路线之外的任意跳跃、贴边走位和镜头角度不在保证范围。截图基准 2560 × 1440，未进行稳定帧率承诺。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Tokyo-Integrated-Source'
$q='D:\Projects\UmaViewer-AgentProjects\Infield-Links-20261226'
$blender='D:\Xiaoqi\Tools\Blender-5.2.6-LTS\blender-5.2.6-windows-x64\blender.exe'
& $blender -b --factory-startup --python-exit-code 3 -P Tools\HorsePassages.py -- $q
& $blender -b --factory-startup --python-exit-code 3 -P Tools\InfieldLinks.py -- $q
& "$q\Build.ps1" -Tag T5 -Id 10006
& "$q\Build.ps1" -Tag H5 -Id 10009 -NoBuild
& "$q\Build.ps1" -Tag Tdx5 -Id 10006 -NoBuild -Api 12 -Test '-tokyo-check -links-check -motion-only'
& "$q\Build.ps1" -Tag Hdx5 -Id 10009 -NoBuild -Api 12 -Test '-tokyo-check -links-check -motion-only'
& D:\anaconda3\python.exe -B -X utf8 Tools\InfieldReview.py $q 5
```

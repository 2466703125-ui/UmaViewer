# 阪神场地断面闭合与近景自然层 — 2026-12-25

## 基线与交付
- 基线：上一轮已验收的建筑优化 `8e944f489bfe4fea6564d978767856d721e588ae`；分支 `feature/hanshin-seamless-venue-nature`。
- 独立 Windows x64 输出：`../CourseViewer-Integrated-HanshinSeamless/UmaViewer.exe`，通过 `HanshinIntegratedBuild.Windows` 构建；保留前一轮 `CourseViewer-Integrated-HanshinArchitecture` 及原仓库。
- 使用原生札幌 / 阪神赛道选择器、原角色/服装、原四挡运动控制、天气与画质界面。所有新增自然/建筑层限定阪神 10009；F8 可回退到原生阪神场景。未推送远端，未修改原游戏资源、音频或账号设置。

## 断面与物理连接
以用户反馈的看台背面空洞、悬浮斜坡/座席为切入点，实机从下方、上层和侧后观察，保存前后同向同角色同机位图。该机位为反馈方向的重现，不知道用户截图的精确世界坐标。
- `Tools/HanshinConcourseRepair.py` + `Resources/HanshinConcourseRepair.json`：以本地原始面片投影计算缺失区域；237 个原地形投影三角面，13 处缺失补面，约 5,137.83 m²，415 个受约束三角面，26.01 m² 接缝搭接在原地标高容差下，812 个挡土/边缘面。不是覆盖整张场地的平面。
- `HanshinSeamless.cs`、`HanshinVenueClosureDetail.cs`：封闭看台座席下缘的 69 处基础、原上层板与内侧屋顶，63 段屋顶跨、47 段边界，保留原有下沉通道至 y≈−2.6、闭合服务门及墙厚；新增实体柱、梁、灯具，修复 203 个原玻璃后侧/边缘和西侧 4 个确证悬空顶棚面。场地后缘用贴合原地面高程的过渡坡、可见围栏和 119 棵闭合树冠衔接远地。
- `HanshinPublicConnections.cs`：依现有上层平台两处真实通道，仅替换 8 个原网格三角面（栏杆及透明栏板），保持玻璃上楣和其余支撑；32 级真实楼梯踏面、侧厚和扶手，两座楼梯均连接桥面。禁用增强时恢复原始网格，不让角色穿越实体墙。

## 赛道和植被
- `HanshinNature.cs`、`Resources/HanshinNature.shader`、`HanshinGround.shader`：利用原地形三角面、原灌木 UV/形状，不修改赛道线路或栏位，沿白绿护栏附近选择性稀疏，近处引入实体草叶、分簇密度、地表微纹理；近绿篱用折叠叶卡形成真实裁剪轮廓，近处原树面片换为分层闭合树冠和枝干，远景退回原生细节。
- 草依据 JRA 公布的冬季野芝 6–8 cm、黑麦草 10–14 cm 作为外观参考；稀疏根据场地及遮蔽变化而非恒定全场冬季；砂地细颗粒/浅耙痕法线与湿润、积雪响应。草叶和叶卡不增加碰撞。近远 LOD 分块，配合 F8 还原原树显示和释放运行时资源。
- 真实赛场参考：官方 [看台及楼层平面图](https://www.jra.go.jp/facilities/race/hanshin/rcmap/stand/pdf/stand.pdf?version=202611)、[赛道](https://www.jra.go.jp/facilities/race/hanshin/course/index.html)、[阪神跑道维护](https://www.jra.go.jp/keiba/baba/overview/2026_5_hanshin.html)、[跑道资讯](https://www.jra.go.jp/keiba/baba/index2.html)、[砂地](https://www.jra.go.jp/keiba/baba/dirt/)；2026-12-24 JRA [内弯照片](https://www.jra.go.jp/keiba/baba/img/202605hanshin/1225_1.jpg)、[外弯照片](https://www.jra.go.jp/keiba/baba/img/202605hanshin/1225_2.jpg)、[直道照片](https://www.jra.go.jp/keiba/baba/img/202605hanshin/1225_3.jpg)。游戏原场景并不完全对应现行 JRA 建筑版本，因此室内梁柱、个别连廊和后场植被是结合本地形状做的合理近似，不是工程测绘复原。

## 最终实机验证（RTX 5070 Laptop；1440×810）
完成 `seams-after.log`、`seams-architecture.log`、`seams-merged.log`、`seams-run.log`、`seams-studio.log`、`seams-dxr.log`、`seams-dx11-fallback.log`，所有播放器退出码为 0，测试断言未报告失败。
- 5,880 个指定看台投影点的竖直探针：缺少向下实体支撑 553 → 0；地面高度无支撑 1,631 → 121（余下包含真实的封闭空间/下沉通道等，不能统称为空气墙或可走路面）。见 `Views/Seams/{before,after}-coverage.csv`。
- 从同一中央后场起点至同一赛道前场目标线的连续胶囊移动路径：约 212.09 m 原绕行 → 56.65 m 新路径（终点在同一目标线上但横向坐标不同）；角色实际走过 55.90 m、28/28 个路径节点。新西侧/东侧台阶实际角色上升 2.747/2.761 m、两侧上/下均通过；原看台台阶仍跑通约17.508 m、上升3.594 m。F8 原网格精确还原通过。
- 原建筑回归：6,939 条物理路径数据、1,336 次代表性栏杆测试，1,324 次跨越通过，1,336 个原栏杆阻挡保留，8 个空中缝隙验证通过；实体高墙、可见栏杆仍挡角色。围场内侧一条专门探针无初始步行面、围场外侧一次跳跃未越过实体围栏：它们未被强行改成可通行，不代表所有围场边界都能跳。新草/叶无碰撞影响。
- 原生赛道选择器：札幌→阪神→札幌→阪神，原 W/四挡/跳跃/单纯滑行、天气与湿泥雪、阴雨脸部减光、F8 原场景还原、卸载均通过；缺少本地东京模型的可选测试明确跳过。跑步抽搐专项：3 个角色 × 2 个赛场各12次重复跨栏和切换步/跑，全72次跨越，118 条 PASS 日志，零失败。摄影/画质：4时段×4天气16种组合，TAA/FSR与渐变雨，零失败。
- 硬件 DXR 真实运行：69实例、720×405 可见性纹理、17样本、257201有效像素、65167阴影像素，摄影64帧通过。DX11 明确使用光栅回退，零失败。
- 近草晴天：127,393片叶，404,277三角，网格数据上限估计47.55MiB，同步绘制/读取中位5.66ms；近草雨天5.08ms。近灌木：52,184折叶，564,348三角，网格数据上限估计89.35MiB，中位5.23ms。近树：5棵，162,871三角，约31.10MiB，中位5.03ms。砂地4.65ms，远景4.40ms并释放新增近几何。上述实际测量是 camera.Render+RenderTexture 同步绘制/读取，不是实时 FPS 或显存计量；动态远景不纳入当前DXR实例集。

## 图与限制
`Views/Seams` 为真实未修改 PNG 和路线 CSV；合成图保存在 `../Hanshin-Seamless-QA/Delivery`。
已在多个视角、指定探点和路线验收，不能宣称整个赛场每个三角面、每个不可进入房间或每种路线都不存在缺口；真实服务区域保持可见门墙。原赛场及原上传版不变，未更动远端。

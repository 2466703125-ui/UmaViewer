# 东京与阪神的地下马道

本轮以 2731700 的东京看台整合版为基础。使用 `feature/horse-passages` 工作树。原东京、阪神两个完整播放器仍可用。运行时只改实例上的网格副本，原资源包保持原样。

## 游览入口

在 `D:\Projects\赛马娘` 中启动下列脚本。自由探索使用已有的角色、镜头和天气控件。按 V 进入或退出第三人称，B 依次切换地点。也可以直接点自由探索面板里的位置按钮。

| 入口 | 路线 |
| --- | --- |
| 启动东京10006.cmd | 自由探索第二页选「马道入口」，沿草篱间的红坡下行，转入富士看台下方，从另一侧坡道上行，顺护栏转进亮相圈 |
| 启动阪神仁川.cmd | 选「中央马道」，穿过绿色门框，沿地下弯道走到后庭，出坡后顺护栏绕过雨篷柱位再进入亮相圈 |
| 启动赛道浏览器.cmd、启动整合赛场DX12.cmd | 仍从札幌打开，使用原赛场列表切换 |

两场均可直接点「地下马道」或「亮相圈马道」。阪神另外两处侧门仍为关闭的服务门。新版独立目录为 `CourseViewer-Integrated-Horseways`，四个带 `-20261226马道前` 后缀的入口保留旧目标。早期独立演示版「启动阪神10009」不随整合版更新。

## 参考与复原边界

- 东京连接亮相圈与本马场的用途可参考[场地介绍](https://www.tokyokeibajo.com/s/paddock.html)。[地下马道现场记录](https://moognyk.jp/entry/2017/07/12/073000)提供了赛后下行坡道、通道限速告示和工作人员区域的线索。旧影像仅用作设施类型参考。看台及站桥继续采用 [JRA 场内导览](https://www.jra.go.jp/facilities/race/tokyo/rcmap/stand/) 与既有府中春季场景。游客通道和马道分开建模。
- 阪神可参考[2025 年现场参观记录](https://note.com/routu_note/n/na0a09567d78b)和[改建后亮相圈照片](https://note.com/sasisu_bunko/n/n74dcd171fb2b)。现场记录描述了地下马道与场内的联系，未确认中央口至亮相圈的竣工走线。
- 两处入口锚点来自工程中的实有网格，后端接到既有亮相圈。地下平面、弯道半径、坡度、净高、内装、照明与标牌均属建模推定。现实中的马匹工作区在本项目的自由探索模式下开放。本轮没有扩建其他赛后分支、兽医设施或公众地道。
- 已检查 [Unity-SplineRoadUtils](https://github.com/elrod/Unity-SplineRoadUtils) 的 MIT 许可与[包清单](https://raw.githubusercontent.com/elrod/Unity-SplineRoadUtils/master/package.json)。清单面向 Unity 6000.0、Splines 2.7.2。本机工程保持 Unity 2022.3.62f3c1、URP 14.0.12，沿用现有 Blender 曲线截面和 HNG2 导出工具，没有引入新依赖。

## 几何与接缝

坐标为各赛场局部 U、N 和高程，单位米。以下为模型值。

| 项目 | 东京 | 阪神 |
| --- | --- | --- |
| 对接位置 | -179.85，225.51，-5.00 | 169.16，235.15，约 -2.56 |
| 加建段最低标高 | -5.27 | -4.19 |
| 主要墙内宽 | 4.00 | 4.40 |
| 平面弯道半径 | 6、7 | 6、7、7 |
| 露天出口 | U 从 -157 到 -126，N 为 310.1 | U 从 118 到 154，N 为 300.7 |
| 出口坡度 | 约 12.6% | 约 11.1% |

阪神原门槛上方有既有的行人楼板。保留楼上通行后，门口新建结构净高约 2.33 米，梁和灯具局部更低。当前验证覆盖查看器角色，骑手连马的实际通行净空仍待实测。东京新段结构净高约 3.33 米以上。原坡道的 3.61 米入口平顺过渡到新段。两座马道使用非实时光照近似，照明的间距、工作灯、墙面反射和露天口湿度由材质控制。没有重新烘焙整场间接光照。

- 东京 `base_lm01` 的 770、771 两个封口面在原绑定剔除前校验位置。替换亮相圈楼板、外栏和前庭设施三个分组。地面、底板和围栏使用对应几何同步开口。保留观众二层平台。原下行坡道按每个半米高差节点贴合不同墙宽。
- 阪神 `base04` 在原看台台阶修补之前按四角定位门面，门框和两侧服务门不动。去除原附加层中间的门扇、门槛、覆土和四段挡墙。对接上层公共通道时保留顶板。新出口避开两处通行楼梯和原雨篷柱。若重做 `HanshinNigawa.bytes`，需重新核对 `ClearGate` 的原分组面序与计数，不能直接沿用已经变更的面序。
- 按相同截面生成可行走路面、护栏、挡墙、顶面碰撞。顶板上方的地面保持通行。只修补遮挡纹理的垂直高度通道，露天坡口恢复雨雪，地下通道遮雨，沿用原面光系统。

## 2K 验证

本轮资料根目录为 `D:\Projects\UmaViewer-AgentProjects\Horseways-20261226`。打开「马道巡览.html」可查 57 张 2560 × 1440 截图、线路图、逐帧数据与接触记录。T3、H3 为最后版本，T1、H2 是定位问题用的早期输出。

使用本地带动画的角色 1001，调用正式的 `MoveWalk`，固定 1/60 秒输入步行、慢跑和转向。每个单程只在起点放置角色，节点只控制行进方向，去程晴天、回程雨天。单程距离是实际累计水平位移，含原坡道和亮相圈内的一段路线。测试步数不代表实时帧率。四个正式启动脚本已逐一从原路径打开，命令行测试均返回 0。

| 场地 | 去程 | 返程 | 每个图形接口记录帧数 | 双侧接触 |
| --- | ---: | ---: | ---: | ---: |
| 东京 | 260.49 m | 260.50 m | 9,987 | 8 |
| 阪神 | 221.07 m | 221.07 m | 9,670 | 6 |

两种图形接口的 travel.csv 与 contact.csv 分别逐字节相同。所有路径的身体、支撑、头部和跟随相机异常掩码均为零，抵达终点的最大误差 0.047 m。新增定位共 5 处。两座赛场各保留 4 张不同天气下的室内近照。首轮暴露的阪神补缝墙阻挡和东京顶板遮雨跳变已修正。此结果只覆盖记录的路线、模型和体型。

`Front3-11.log` 记录阪神 62 组前庭路径、24 段约 1,021 米原角色线路、28 次阻挡。东京 `Gallery3` 的 75 条原场内路线合计约 30,980 米，含 30 个定位、28 次接触、37 次电梯和 8 处障碍回归。

## 重建

使用 `D:\Projects\赛马娘\Tokyo-Integrated-Source`。Blender 脚本重开存档并检查各对象的碰撞属性后导出。生成文件为 `Tokyo-Horseway.blend`、`Hanshin-Horseway.blend`、两份路线 CSV 与工程下对应的 `Horseway.bytes`。东京三个前庭替换组由 `TokyoStand.py` 的可选参数生成。完整的原场地保留在前序档案。复跑请换新标签，先留存完整版本与验收所用的原始文件。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Tokyo-Integrated-Source'
$q='D:\Projects\UmaViewer-AgentProjects\Horseways-20261226'
& 'D:\Xiaoqi\Tools\Blender-5.2.6-LTS\blender-5.2.6-windows-x64\blender.exe' -b --factory-startup --python-exit-code 3 -P Tools\HorsePassages.py -- $q
& "$q\Build.ps1" -Id 10009 -Tag nextH
& "$q\Build.ps1" -NoBuild -Id 10006 -Tag nextT
& "$q\Build.ps1" -NoBuild -Api 12 -Id 10009 -Tag nextH12 -Test '-tokyo-check -horseway -motion-only'
& "$q\Build.ps1" -NoBuild -Api 12 -Id 10006 -Tag nextT12 -Test '-tokyo-check -horseway -motion-only'
& "$q\Build.ps1" -NoBuild -Id 10009 -Tag frontNext -Test '-hanshin-front-check -front-fast'
& "$q\Build.ps1" -NoBuild -Id 10006 -Tag allNext -Test '-tokyo-check -all-venues -motion-only -walk-jump -jog-aisles'
```

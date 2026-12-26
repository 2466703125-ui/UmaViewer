# 京都 10008 · 淀之坂、活动栏与外场林带

取 2025 年第三回京都前九个比赛日的 A 道，固定基准为 2025 年 10 月 19 日秋华赏。测量对象是本地查看器 10008 的三角面、栏杆和闸位。数字只适用于该版模型，不用作现场测量成果。

## 资料与取舍

- [JRA 京都赛道介绍](https://www.jra.go.jp/facilities/race/kyoto/course/)和[立体图](https://www.jra.go.jp/facilities/race/kyoto/course/img/pic_course_3d.jpg)说明 2020 年秋到 2023 年春的改建保留了主要线形。比赛顺时针进行。两条草道在第三弯分流，第四弯汇合。对面直道抬升，第三弯形成峰顶，第四弯前下坡。砂地 1400 米从草地起跑。
- [JRA 2025 年第三、四回养护说明](https://www.jra.go.jp/keiba/baba/overview/2025_3-4_kyoto.html)与[第三回第七日秋华赏](https://www.jra.go.jp/datafile/seiseki/g1/shuka/result/shuka2025.html)用于确定季节和栏位。平地采用野芝补播意大利黑麦草，障碍场为野芝，砂层养护厚度 9 cm。沿用现状表面高程。养护表中 A 道外圈列为 1849.3 m，宽度为 24–28 m，均与赛道介绍和[同年第一回概要](https://www.jra.go.jp/keiba/baba/overview/2025_1_kyoto.html)不一致。几何对照采用后两处一致的数据。
- [第三弯现场照片](https://www.jra.go.jp/facilities/race/kyoto/course/img/pic_course_kyoto1.jpg)与[终点照片](https://www.jra.go.jp/facilities/race/kyoto/course/img/pic_course_kyoto2.jpg)用于比较近草、树带和栏杆。照片拍摄日期未核实，仅作形态参考。
- [JRA 施行规程第 64 条第 2 款](https://www.jra.go.jp/company/about/law/pdf/07.pdf#page=23)以距内栏向外一米处量一周。模型以栏杆顶梁中轴作为原点近似。活动绳栏、终点缺口、砂地出入口和第四弯外圈无内栏的合流区有插值。插值仅用于测量与材质，保留真实开口和可通行净宽。

## 四组不同的量距

单位为米。官方值、栏杆测线、角色折线和按实跑记录积分的里程分别报告。后两组均使用原生地形和同一角色控制器。

| 指标 | 草地内圈 | 草地外圈 | 砂地 |
| --- | ---: | ---: | ---: |
| JRA 一周 | 1782.8 | 1894.3 | 1607.6 |
| JRA 终点直道 | 328.4 | 403.7 | 329.1 |
| JRA 宽度 | 27–38 | 24–38 | 25 |
| JRA 高差 | 3.1 | 4.3 | 3.0 |
| 模型内栏中轴 | 1776.898 | 1885.362 | 1592.890 |
| 中轴向外 1 m 模型参考线 | 1783.180 | 1891.643 | 1599.174 |
| 上行相对 JRA 偏差 | +0.380 | −2.657 | −8.426 |
| 24 m 跨度局部半径第 5 百分位 | 122.68 | 96.86 | 92.54 |
| 中轴向外 1.10 m 角色测试折线 | 1783.666 | 1892.073 | 1599.600 |
| 原测线实跑里程 | 1783.6826 | 1892.0771 | 1599.6446 |
| 测试折线地面高差 | 3.100 | 4.299 | 2.903 |
| 实际脚点连线至最近栏杆投影 | 0.953 | 0.903 | 0.919 |
| 实跑终点水平误差 | 0.007 | 0.017 | 0.022 |

终点前 15 m 作截面，模型的草地、砂地内外顶梁中轴间距约 31.90、26.22 m。横向和标高使用原始三角面。参考线每 0.5 m 取样，砂地有三点越出砂面边缘，最远约 4.87 cm，按附近三角面外推标高并单独记录。角色测试折线按每 0.10 m 或更短间隔复查了 53,360 个支撑点，每一点均落在相应跑面上。

### 独立训练线

`Track/official.csv` 是自动化测试读取的训练目标，`Track/training.json` 保存解和误差。用恒定横向偏移使每圈水平弦长之和接近公称里程，不改原模型、参考测线和里程计。若采用真实坡面空间折线，目标长度会稍长。

| 训练指标 | 草地内圈 | 草地外圈 | 砂地 |
| --- | ---: | ---: | ---: |
| 从模型内栏中轴向外偏移 m | 0.962313 | 1.451363 | 2.370933 |
| 水平目标 m | 1782.800 | 1894.300 | 1607.600 |
| 坡面空间折线 m | 1782.849 | 1894.386 | 1607.639 |
| 角色实际水平里程 m | 1782.8180 | 1894.3534 | 1607.6263 |
| 实际脚点连线至最近栏杆投影 m | 0.813 | 1.277 | 2.184 |

## 活动栏与地面

`ArrangeKyoto` 切换原生 `rachi_01` 至 `rachi_07` 的整个父对象，同时处理可见几何和阴影。未选距时第 3、7 组启用，允许三圈通行。选距时按平地类型、距离和内外圈分开处理。1400 与 1600 米草地有两种圈别，不能只看距离。第 1、2 组控制第三弯分叉，第 3、5、6、7 组涉及对面直道两条起跑支线，第 4 组控制 2400 米入口。砂地 1400 米启用 3、5、6，收起会横切的第 7 组。切换后的通行路径由当前启用的物体重新产生。

原场 4 块平面层保留可走三角面。1152 × 512 的双层线性向量场分别记录两种地表，草地内外弯各按自己的栏杆偏移计算，接缝附近降低不连续的纹理方向权重。分辨率为每米一个方向样本，与 2560 × 1440 的成像基准独立。近景草叶根据实际三角面扎根，排除了 2 号水濠和 9 号跳台。养护纹宽、耙痕间距和起落磨损均为表现性估计。

京都专用顶梁提取按 base00 的 547、548、648 纹理行识别青蓝、绿色和象牙白三类顶面。只处理固定栏，按同一三角对角线配对，沿用了阪神的圆角套筒算法。首轮 Player 记录为 1509 段，无未配对顶面。角色仍按原栏形和对应顶梁行走。沿草砂分隔带的原生白天鹅造型没有可靠的 2025 年现场位置依据。

## 角色验证

在 2560 × 1440 Direct3D 11 Player 中，`StageRun` 的三圈有 55,604 个实测脚点，`Cross` 的三条训练线有 55,703 个实测脚点。`Walk1` 七条进场线路有 90,597 个实测脚点，覆盖草地 1400 内外、1600 内外、1800 外、2400 外及砂地 1400。砂地 1400 依次经过草地 8719 个、原生连接底面 384 个、砂地 5273 个脚点。进场测试从闸前开放区域开始，经汇入口接通主道。

上述样本检查了角色躯干、支撑、头部和镜头四个标志，并独立以原生表面核对每步投影与高程，以启用栏杆的所有三角边核对实际脚点连线。三组均无失败项，最大脚面与模型标高差 0.0106 mm。该精度反映同源三角面和导出舍入，不代表实地精度。测试证据保存在 QA 下 `Track/recorded-*.json`，对应目录内有 `avatar.csv`、`routes.csv` 和 2K 实拍图。测试结论针对所列路径和版本。

## 外侧植被

从 135 个原生 tree 面板中保留 46 个通过筛选的中心位置，在外侧绿带增加 289 个推定树位。保留主体场地与看台前后动线，避开内场、起跑线、街道和建筑轮廓。用原地面与地理配准后的外围地形共同确定每棵树的基准标高，四向取样后再筛除边缘悬空和过陡处。树干距跑道平面最近 9.20 m。模型以阔叶、常绿和入秋变色三种冠形和色系表现树带，种类和树高未经现场逐棵确认。

335 棵树按 34 个空间分块输出。1150 m 层包含树干、分枝与冠团，共 222,440 三角。82 m 层增加外缘叶片和根颈细节，共 75,040 三角。总计 297,480 三角，仅树干使用可碰撞的分段锥台，不封树冠间隙。外围地形与道路数据的来源和许可见 `Geodata/NOTICE.txt`。

独立读取正式导出的 `KyotoYodo.bytes`，复核 18,760 个树干碰撞面。离跑道最近的树木顶点距跑面投影 6.809 m，最大单网格顶点缓冲为 917,056 字节。`Plaza` 版在三处代表性树位各顺向、逆向实跑一圈，合计 192 段，4,884 个脚点。每一段脚点连线到树干投影的距离均至少 1.051 m。支撑、躯干、头部和相机均通过，明细见 `Track/groves-Plaza.json`。实跑范围为上述六条路径。

## 复现与依赖

在京都专用工作树，先导出 `Survey` 与按父级区分的 `Switches`，完成 `Park/jumps.csv` 与 `Geodata/land.npz`、`Geodata/district.json`。本机验证使用 Python 3.12、NumPy 1.26.4、SciPy 1.13.1、Shapely 2.1.2、Matplotlib 3.9.2。树位筛选在普通 Python 完成，Blender 5.2.6 LTS 通过 `build_kyoto_groves(qa)` 读取 `Geodata/groves.json`。

```powershell
$qa = 'D:\Projects\UmaViewer-AgentProjects\Kyoto-20261226'
py -B Tools/KyotoTrackSurvey.py $qa
py -B Tools/KyotoTrackChecks.py $qa
py -B Tools/KyotoTrackTraining.py $qa
py -B Tools/KyotoTrackPlot.py $qa
py -B Tools/KyotoGroves.py $qa
py -B Tools/KyotoTrackChecks.py $qa --groves
py -B Tools/KyotoTrackChecks.py $qa StageRun
py -B Tools/KyotoTrackChecks.py $qa Walk1
py -B Tools/KyotoTrackChecks.py $qa Cross
py -B Tools/KyotoTrackGroves.py $qa Plaza
```

[Shapely](https://github.com/shapely/shapely) 为 BSD-3-Clause，直接用于离线平面和空间索引。[Matplotlib](https://github.com/matplotlib/matplotlib/blob/main/LICENSE/LICENSE) 用于生成 `Track/alignment.png`，不进入 Player。[Path Creator](https://github.com/SebLague/Path-Creator) 是 MIT 的 Unity 2021.3.2f1 路径工具，现有场地具备可直接测量的边界。[URP 实例绘制示例](https://github.com/ColinLeung-NiloCat/UnityURP-MobileDrawMeshInstancedIndirectExample) 是 MIT 的 Unity 2019.4.15f1 / URP 7.3.1 项目，与本机 Unity 2022.3.62f3c1 / URP 14.0.12 的版本有差异。[EZ Tree](https://github.com/dgreenheck/ez-tree) 使用 MIT，面向网页运行时。项目复用现有三角面种草、风场与测绘原语，在 Blender 中构造外侧植被，不引入这三个运行时依赖。

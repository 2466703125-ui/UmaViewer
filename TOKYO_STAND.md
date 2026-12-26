# 东京 10006 观众席与公共通路

基准时段为 2025 年第 2 回东京赛会春季 A 道比赛日。几何和标识均由 `Tools/TokyoStand.py` 生成。下列网页和照片仅用于比对，未打包外部图片、三方模型或游戏原始网格。

## 考据

| 依据 | 采用范围 |
| --- | --- |
| [日本建设业联合会第 50 回 BCS 赏](https://www.nikkenren.com/kenchiku/bcs/detail.html?ci=792&currentPage=1&from=search) 与 [清水建设竣工照](https://www.shimz.co.jp/works/jp_lei_200703_tokyohorse.html) | 富士看台全长 370 米，大屋盖悬挑 45 米，前端百叶、稳定板、吊杆，反向挑出的上席与屋面折线。清水建设将 2007 年 3 月列为竣工年月。 |
| [东京马主协会沿革](https://www.toa.or.jp/sp/info/) 与 [纪念看台东侧实拍](https://tokyokeibajo.com/s/mem.html) | 纪念 60 看台 1993 年建成，主体轮廓低于富士，玻璃前墙独立，屋顶台阶和端墙有别。 |
| [JRA 全场图](https://www.jra.go.jp/facilities/race/tokyo/rcmap/index.html)、[比赛日楼层导览](https://www.jra.go.jp/facilities/race/tokyo/rcmap/stand/) 与 [官方席位实拍](https://www.jra.go.jp/facilities/race/tokyo/seat/) | 面向赛道从左至右为东至西，纪念在东，富士在西。富士 1 至 4 楼室外智能席、5 至 6 楼室外 B/A/C 席。纪念 3 至 4 楼为室内智能席，5 至 6 楼为室内 S 席，2 楼有自由席。上层每两席设一台显示器。 |
| [第 2 回东京售票表，原 2025 年 4 月 10 日 PDF](https://www.jra.go.jp/card/priceandmap/pdf/20250410_tokyo_pricelist.pdf) | 原地址现可能转至最新售票页。按原 PDF 收录文本，富士 1 楼西/东 937/829，2 楼 1094/1002，3 楼 1016/1272，4 楼 1038/1058。纪念 3/4 楼 426/532。富士 5/6 楼 A 为 1078/884，B 为 504/576，C 为 294/348，另有轮椅位 12 个。纪念 S 合计 852 个。共 13,752 个可售位置，未含自由席、非销售区及工作人员席。 |
| [JRA 2026 年第 4 回起的东侧团体席变更](https://www.jra.go.jp/facilities/race/tokyo/news/20260914.html) | 当前楼层图虽可见 3 楼东侧团体席，春季 2025 仍采用原智能席。 |
| [东厅照片](https://tokyokeibajo.com/s/easthall.html)、[西厅照片和时钟](https://www.tokyokeibajo.com/s/westhall.html)、[看台外立面及屋盖照片](https://tokyokeibajo.com/s/fvs.html) | 对照 8 号及 30 号柱附近的挑空厅、暖色拱券、楼梯、绿色栏杆、屏幕和富士悬挑轮廓。早期照片用于长期结构，店铺和活动陈设未按原照片复刻。该站约 380 米、约 52 米高的说法为非测绘资料，平面尺寸以 BCS 和现场网格分别核对。 |

## GitHub 技术核对

目标工程为 Unity 2022.3.62f3 / URP 14.0.12。GitHub 检索词包括 `Tokyo Racecourse 3d`、`stadium generator`、`parametric stadium`、`blender stairs`、`archipack` 和 `com.unity.probuilder`。

- [ATSmithPB/StadiumTools](https://github.com/ATSmithPB/StadiumTools) 的 main 分支采用 MIT，核心库面向 .NET Framework 4.8+，另附 Rhino/Grasshopper 组件。没有本工程的米制网格、逐面碰撞和 Blender 保存路径。[ArupCommon/StaG](https://github.com/ArupCommon/StaG) 的 main 分支只有 README，未找到可采用的实现或授权。
- [blackears/blenderStairs](https://github.com/blackears/blenderStairs) 的 master 分支为 Apache-2.0，面向建模交互插件。[s-leger/archipack](https://github.com/s-leger/archipack) 的 master 分支为 GPL-3.0，针对 Blender 2.78/2.79。二者均未给出 5.2.6 后台导出、HNG2 踏步标记或 URP 运行时集成。
- [Unity ProBuilder](https://github.com/Unity-Technologies/com.unity.probuilder) 使用 Unity Companion License，[2022.3 支持 5.1.0](https://docs.unity3d.com/2022.3/Documentation/Manual/com.unity.probuilder.html)。通用网格可配 URP 材质，本工程未安装，无法直接保留 Blender 中的 Surface 域。
- 最终沿用工程内 `Tools/HanshinBlender.py` 的截面、阶梯、文字、按面材质、分块与 HNG2 导出，继续使用既有 URP 材质路径。未将候选库复制进工程，也未安装其他运行时依赖。


## 尺寸与约束

本地 TW 场景以米为单位。令 `c=cos(2°)`、`s=sin(2°)`，则纵向轴 `u=Xc+Zs` 向东，横向轴 `n=Zc−Xs` 从赛道朝后场，`h=Y` 向上。Unity 中的草地终点为 `(−217.24980, 0, 178.62620)`，折算 `(u,n)≈(−210.88349,186.09929)`。Blender 使用 `(X,Z,Y)` 的轴序，路径表及书签均已转回 Unity 世界坐标。

| 部位 | 原生场地测得 | 建模取值与取舍 |
| --- | --- | --- |
| 富士 | 下部主轮廓在 u 约 −319.25 到 104.5、n 约 243 到 290.5 之间。五个开口的轴线为 −264.5、−184.5、−104.5、−24.5、55.5。屋盖前缘 n 约 234.6、h 为 42.3 到 43.625。 | 保留五个场内出入口和屋盖前缘。主公共楼板 u 为 −311.5 到 103.5，后缘延伸到 n=296。主屋面宽 414.7 米，悬挑约 45 米。原生场景比现实的 370 米长，以入口、跑道、旧轮廓对接为先。 |
| 纪念 60 | u 约 122.5 到 219.06，前部 n 约 243，玻璃 n 约 255.5，屋盖高约 33 到 37 米。 | 公共楼板 u 为 122.5 到 217.25，3 至 6 楼观景玻璃位于 n=255.59，2 楼设长凳自由席。 |
| 室内与连接 | 两看台首层测得约 1 米高差。 | 富士 1 楼 h=1.055，纪念 1 楼 h=0.055。2 至 6 楼两馆共用 h=5.305、9.555、15.555、21.555、27.555，五层连廊分别连接。六处折返楼梯的轴线 u 为 −285、−199、−111、−38、65、172，主通行线 n=274.55。 |
| 北侧公共区 | 原网格与公开楼层图不足以确定全部尺寸。 | 遛马场中心估在 (−140.5,331.35)，外圈约 89.7 × 36.6 米，设地面步道、二层环廊和两段长 51 米、升高 4.25 米的正门坡道。保留圈内隔栏和坡底低净空处实体围墙。 |

模型包含 13,740 把独立座椅、5 楼两组各 6 个轮椅位、纪念 2 楼长凳。S 席按 5 楼与 6 楼各 426 个分配。普通座席的单排分布、踏步、柱距和过道依据原生场地及通行空间推算。售票数据用于分区总量，未按座号逐席测绘。

东西挑空大厅、售票机、餐饮柜台、双门电梯厅、背面拱廊、遛马场和正门平台按主要识别特征重建。电梯门和席间显示器为静态陈设，跨层使用楼梯。六楼以上服务空间只做外部结构，未建地下商业层、车站全段、所有营业铺位或动态人马。后场属于参照导览图补建的可游览区域，未取得竣工图。

## 和原生网格的交界

`Tools/TokyoBake.py` 中的下列编号来自本次 TW 测量，按子网格内三角面序号从 0 起算，两端均包含。若本地版本不同，先重新对齐测量表。表中仅列看台相关部分。

| 原生网格 | 测量总面数 | 看台范围 | 移除面数 |
| --- | ---: | --- | ---: |
| `base01` | 19,919 | 4900–7350、10243–10345、15732–15742 | 2,565 |
| `base04` | 11,552 | 5500–6722 | 1,223 |
| `base_lm00` | 3,683 | 301、310–312、315–318、357–365、385–387、400–402 | 23 |

保留原生前场铺装和两馆首层间的地形。纪念馆内两片残留旧坡曾穿过 1 楼楼板，导致实跑 `stand-grand` 第 101 段在离终点 2.25 米处卡住。上表 23 个地面三角面专门处理这两片旧坡。路线及终点保持不变。内场地道、屏幕等交界由对应模块处理。

## 生成与验证

`Tools/TokyoBlender.py` 正式生成时装入 `Tools/TokyoStand.py` 的 `build_tokyo_stand(qa)`。使用本机 Yu Gothic Bold 与 Arial Bold 生成网格字形。运行时只读取几何和材质参数。看台使用 `01 Tokyo |` 建筑、`02 Tokyo |` 座椅及近景、`03 Tokyo | Glass` 透明窗三套前缀。地面和楼梯踏面按 Surface=1 输出，扶手、栏杆和座椅等实体阻挡面按 Surface=2 输出，装饰件可使用 Surface=0。

验收根目录下 `Stand/seating.csv` 记录每排座席，`routes.csv` 给出 12 条路径，`spots.csv` 和 `shots.csv` 分别包含 8 个书签及 16 个镜位。合模后可用 Blender 5.2.6 独立重读 HNG2，有关命令在工程根目录执行。

```powershell
& $BlenderExe -b --factory-startup --python-exit-code 2 -P .\Tools\TokyoStandAudit.py -- $QaRoot .\Assets\Resources\TokyoFuchu.bytes
```

1. `Tools/TokyoStandAudit.py` 仅处理看台前缀，核对座席表、可见三角面和碰撞面，逐面比较三个顶点的坐标与顺序。结果见 `Stand/stand-export-mesh.csv`。本次看台部分共 85 组、930,670 个建模顶点、2,698,116 个导出顶点、1,345,746 个可见三角面。9,774 个可行走面和 902,822 个实体阻挡面全部在对应可见网格中找到。
2. 复验沿各段以不超过 0.107 米的水平间距找脚下支撑，每处在离地 0.52、0.83、1.14、1.45、1.67 米处检查半径 0.318 米的净空。12 条路线共 477 段、26,496 个采样点，含相邻段的重复端点，最大相邻步差 0.1771 米。结果见 `Stand/stand-export-routes.csv` 和 `Stand/stand-export-faults.csv`。这项检查不覆盖原生地形、相机或其他模块。
3. 合模 Unity 实跑记录 `full3/routes.csv` 中 12 条 `stand-*` 路线全部走完，共 150,695 个模拟步，行程 2,753.22 米，最大终点偏差 0.0517 米。身体、头部、视角冲突计数均为 0。长路线 `stand-grand` 从富士 1 楼经折返梯、6 楼、连廊、纪念馆再下到 1 楼，共 101 段。8 个看台书签落地和净空检查通过。

### 仍需留意

- 独立 Blender 连廊 2 至 6 楼通过资产检查。保留了封闭构件的背靠背接触面和部分多边形端盖，HNG2 导出时会三角化。组内同向共面检查得到 643 对局部交叠，投影面积累计约 1.160 平方米，其中 608 对同材质，35 对异材质合计约 0.0012 平方米。交叠主要集中在两端楼梯与侧墙收口，未逐一核对所有分组之间的接缝。
- 路线测试只覆盖给定动线，不能保证任意机位、跳跃轨迹或翻越栏杆后的运动。靠近透明玻璃、灯槽和细栏杆的效果以目标渲染管线内检查为准。

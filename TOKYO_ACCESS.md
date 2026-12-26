# 东京竞马场车站连廊

场景以 2025 年春季、日本德比前为基准。模型范围从京王府中競馬正門前駅的改札端，经正門、富士看台二层和西門，接到 JR 府中本町駅的临时改札端。始发站内的服务区、全部站台和轨道、车辆、收费逻辑、站房内部交通与应急疏散不在此模型范围内。画面中延伸到站房旁的屋盖与站台仅供远景定位。

## 依据与可信度

| 依据 | 已采用的事实 | 模型中的处理 |
| --- | --- | --- |
| [JRA 交通指南](https://www.jra.go.jp/facilities/race/tokyo/access/index.html) 与 [周边图](https://www.jra.go.jp/facilities/race/tokyo/access/pdf/map_tokyo.pdf?version=2023) | 京王专用桥通正門，JR 临时改札经专用桥通西門。JRA 提示分别约步行 2 分钟、5 分钟 | 保留两条独立的进场路线与两门，步行时间只用于核对关系 |
| [京王 KO46](https://www.keio.co.jp/train/station/ko46_fuchukeiba-seimommae/) 与 [JR 东日本 府中本町](https://www.jreast.co.jp/estation/station/info.aspx?StationCd=1374) | 站名、所属铁路、车站服务 | 京王侧使用 KO46 站码，JR 侧接临时改札。改札机类型、数量、窗口装修及票机陈设由场景推定 |
| [日本免震协会《MENSHIN》55 号，2007 年 2 月《東京競馬場 連絡歩道橋》页 12–13](https://www.jssi.or.jp/bussiness/shuppan_detail/kaishiback/55-menshinshokai-tokyokeiba.pdf) | 京王方向看台到正门 1 号桥约 104 m、正门到车站 2 号桥约 130 m。2 号桥采用箱型桁架，跨距 31.5、40.5、44 m，另有 13.5 m 悬臂。横梁基本间隔 4.5 m，双主梁轴距 3 m，RC 板厚 150 mm | 2 号桥设四组桥墩，沿正门往车站在 0、44.02、84.52、116.02 m。按约 8.6 m 宽敷设桥面，保留独立纵梁、斜撑及支座叠层。轴线正反、桥端搭接与连接细部为推定，支座不做动力学仿真 |
| [Fuji View Walk 现场记录](https://www.tokyokeibajo.com/s/fujiviewwalk.html)、[2013 年现场记录](https://www.tokyokeibajo.com/2013/20131019.html)、[2025 春季参考](https://totsuspo.hatenablog.com/entry/2025/05/22/234725) | JR 方向西门二层连廊、沿途德比纪念展示、导视及铺地形态 | 采用深绿色主构件，七块独立题名牌抽取 2012–2024 的偶数年冠军。题名牌为原创排版，未复制现场照片。桥宽暂按 8 m，横断面、灯位、展牌位置及西门装饰为推定 |

地理配准沿用 `Tools/TokyoDistrict.py`。平面参考 [© OpenStreetMap contributors](https://www.openstreetmap.org/copyright) 的道路中心线和建筑轮廓，遵循 ODbL 1.0。坐标旋转、局部剪裁、连接看台的引桥和下表的高程均为本工程处理。地面依据加工的[国土地理院标高数据](https://maps.gsi.go.jp/development/demtile.html)与竞马场原始网格。公开地图后续会更新，2025 年春的逐日实测线形和绝对标高尚未取得。

| 位置 | 地图参考与长度 | 接入及调整 |
| --- | --- | --- |
| 京王看台侧 | [1 号桥 way 565998212](https://www.openstreetmap.org/way/565998212) 约 100.79 m | 地图中心线比论文约数短约 3.2 m，桥台前另加 28.66 m 引道衔接既有二层和原马场台地。看台局部坐标 U = −48，N = 307.5，地板 H = 5.305 m。主桥从 6.30 m 升至 10.02 m，最大坡度约 3.69% |
| 京王正门与车站 | [门区 way 699238172](https://www.openstreetmap.org/way/699238172) 约 30.58 m，[2 号桥 way 172050737](https://www.openstreetmap.org/way/172050737) 约 129.52 m | 桥面与两端厅堂平接，H = 10.02 m。四个桥墩位置桥面高出地面约 8.50、8.00、6.73、5.11 m，地形向车站抬升。论文道路上空约 9 m 的描述仅核对量级，不等于整段净空 |
| JR 府中本町 | [连廊 way 260050601](https://www.openstreetmap.org/way/260050601) 约 404.73 m | 从既有看台西端 U = −311.5、N = 274.55、H = 5.305 m 绕开西翼，折向西门与地图线接合。过西门 H = 8.88 m，抵达临时改札 H = 14.14 m。最陡引道约 5% |

## 再生成与验收

`Tools/TokyoBlender.py` 加载 `Tools/TokyoAccess.py` 的 `build_access(qa)`，几何以 `11 Access |` 分组输出。为避免双层建筑穿插，只有在这些分组存在时 `Tools/TokyoContext.py` 才跳过与桥厅和站房重合的七块 OSM 占位体。富士看台侧由 `TokyoStand.py` 保留原有遛马场坡道和上层平台，并在 N = 296 及西端开口相接。

`qa/Access` 下使用下列文件。XYZ 坐标以 Unity 世界米表示，Y 向上。

- `profiles.csv` 给出桥轴折点、半宽和高程，`supports.csv` 记录 52 组支承的地面采样值。`clearance` 为桥面与柱心地面高差，量值包含梁板厚度。
- `lights.csv` 给出 210 组照明采样，按近景灯具布置传递给场馆烘焙。桥梁主体、护栏与碰撞持续保留，次要金属件、地面触条及纪念牌按距离切换。
- `spots.csv` 含京王正门前、竞马场正门、府中本町站、西门四个落点。`shots.csv` 的 12 个机位覆盖站厅、桥身、门厅、看台接驳、纪念廊和两侧鸟瞰，检查分辨率为 2560 × 1440。
- `routes.csv` 含京王往返 `access-keio-in/out`、JR 往返 `access-honmachi-in/out`，单程设计线长分别约 329.75 m、562.39 m。跨站 `access-through` 从京王闸机另一侧穿过富士看台二层前往 JR 临时改札，设计线长约 1,171.68 m。线路延伸至看台内，与结构中心线起止不同。实际角色跑动距离、落地和碰撞记录以同版 Unity 的 `routes.csv` 及 `avatar.csv` 为准。
- 步行面沿折点斜接，坡面细分至 5.45 m 以内并保留中心接缝。三角面标记 3 表示上表面承重、下表面可碰撞、内部拼接边不封堵。桥栏、站房墙、闸机与指示牌具有独立实体碰撞。票机面板、细沟槽与拉丝装饰沿用基座碰撞。改动桥宽、节点或高度后复核柱脚、转角、屋脊拼缝和两端门槛，再重跑五条路线。

## GitHub 技术评估

检索了 [procedural-bridge-builder](https://github.com/Pravat-Blender-Labs/procedural-bridge-builder) 和 [Procedural Bridge Generator](https://github.com/PacktPublishing/Blender-Geometry-Nodes-for-Beginners---Procedural-Bridge-Generator)。前者采用 GPL-3.0，面向 Blender 3.0 以上的悬索桥生成。后者为 MIT 授权的 Geometry Nodes 教学项目。二者均缺少本项目 HNG2 逐面碰撞标记、路线表和 Unity 运行时接口。本次沿用既有 HanshinBlender 构件与导出器，使用 Blender 5.2.6 LTS、Unity 2022.3.62f3c1、URP 14.0.12，无新增第三方插件或外部模型。

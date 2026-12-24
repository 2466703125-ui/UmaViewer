# Uma Viewer

[English](README.md) | [简体中文](README.zh-CN.md) | [项目交接文档](PROJECT_HANDOVER.md)

## 本分支使用说明

本分支基于 v2.1.35，增加双语界面、赛场选择和台服、日服本地资源切换，并修复 Live 将时间轴预留节点当作演员、后排灯光覆盖主唱的问题。游戏客户端、数据库和资源包需自行准备。

1. 使用 Unity 2022.3.62f3 系列打开工程。Windows x64 构建入口为 `SapporoBuild.Windows`，输出到工程同级的 `RaceViewer`。加 `-test-player` 可输出到 `Model-Test`。如果输出目录曾还原成旧版，可加 `-rebuild-player` 完整重建，避免增量构建沿用旧资源。
2. 首次打开 `UmaViewer.exe`，在引导或 **设置 → 其他** 中点 **选择日服数据目录** 或 **选择台服数据目录**。选择含 `meta`、`master/master.mdb` 和 `dat` 的数据目录，也可以选其 `dat` 或 `master` 子目录。日服支持选择包含 `umamusume_Data/Persistent` 的安装目录。请先用游戏客户端下载完整资源。
3. 查看器根据数据库中的角色名识别版本，选错服时会提示。一个可用目录会自动启用对应服。添加另一服时保留当前模型，两服都可用后可用 **服务器** 切换，或传入 `-resource-server tw` / `-resource-server jp`。切服或替换当前服数据目录会重新加载场景，请先保存姿势。已有 [ResourceProfiles.json](ResourceProfiles.example.json) 仍支持单独配置数据库和 dat 路径，相对路径以配置文件所在目录为准。
4. 在场景（Scenes）→ 赛场选择中切换天气、终点门、比赛距离和起跑闸。可用 `-course 10001` 直接打开札幌。按 F6 退出赛场后再播放演唱会。
5. 在设置 → 其他里，**角色名语言**支持简体中文、English、日本語。下方的**界面语言**支持简体中文和 English，默认简体中文。两项分别保存在程序目录下的 `Config.json` 中，切换时保留当前场景和模型。校服、运动服、便服、决胜服和头部款式名称跟随角色名语言，歌曲名、资源路径和用户输入保留原文。服装译名采用项目自译，新服装缺少译名时显示数据库原名或编号。台服可使用离线日文名表，配置日服后优先查询其数据库。
6. 本地预览时，先选角色和服装，再从**头部**选择其他造型，可以保留当前服装。已打开的模型资源包可在同一服内复用，清除已加载资源、切服或退出后需要重新读取。

分享时只打包查看器程序和依赖，请勿带上个人 `Config.json`、`ResourceProfiles.json`、用户数据或游戏资源。

打包 Windows 版可在工程根目录执行 `python Tools/package_windows.py ../Model-Test ../UmaViewer.zip`，指定一个尚不存在的压缩包文件名。

## 赛场相机

所有赛场都支持下面的操作。数字键 1、2、3 可随时返回全景、终点和俯视机位。

| 操作 | 效果 |
| --- | --- |
| 左键拖动 | 围绕当前焦点旋转 |
| 双击场景中的模型 | 将点击的表面设为焦点，原地转向该点 |
| 中键拖动 | 沿屏幕左右、上下移动，近距离仍保留最低速度 |
| 滚轮 | 沿指针方向推进或后退 |
| 右键按住并拖动 | 原地转向，松开右键或按 Esc 退出 |
| 右键按住 + W、A、S、D | 朝视线方向前后移动或左右平移 |
| Q、E | 沿世界竖直方向下降、上升 |
| Shift、Ctrl | 加速移动、低速微调 |

右侧相机设置中的相机速度和缩放速度也作用于赛场。镜头可穿过物体。近看时先双击感兴趣的区域再滚动，能让环绕中心落在目标上。运行 `UmaViewer.exe -course-camera-test` 可测试拾取、移动和退出时的状态还原。

## 札幌精细化预览

启动时加 `-sapporo-preview` 可直接查看主看台。也可以在场景页选择札幌（10001），用面板下方的按钮或 F8 原地切换原版和实景参考版。数字键 4 至 9 依次查看主看台、内场大屏、终点旁入口、大屏近景、藻岩露台和内场餐座。切换到其他赛场时，查看器会卸载新增模型。

实景参考版保留游戏里的赛道、闸门和建筑位置。看台外形与配色参考[札幌观光照片](https://www.sapporo.travel/spot/facility/sapporo-racecourse/)和[建筑案例](https://www.biz-lixil.com/case/pdf/hoka_ke_1401.pdf)。藻岩露台及内场餐座参考 [JRA 札幌设施指南](https://www.jra.go.jp/facilities/race/sapporo/rcmap/)。构件尺寸、间距和颜色按游戏模型和照片估算。程序在本地生成新增模型，内场屏幕展示场内固定机位渲染的静态画面。

启动时加 `-sapporo-landscape` 可直接查看外圈树列。按住 Shift 再按主键盘上的 4 至 8，依次查看护栏、树列、绿篱、内场和圆灌木。F8 可在同一机位恢复原模型，包括原来的平面树木。

护栏和绿篱沿札幌资源里的网格分段生成，保留原有出入口。树木沿用原模型的位置和宽高比例。护栏配色及植被轮廓参考 [JRA 场边照片](https://www.jra.go.jp/facilities/race/sapporo/rcmap/img/pic_outer_turfside-sheet.jpg)和[札幌第二弯道照片](https://www.nikkansports.com/keiba/photonews/photonews_nsInc_202508150000735-3.html)。具体接头、枝叶和树形由程序生成。识别规则只适用于当前札幌模型的纹理坐标和网格命名。

启动时加 `-sapporo-infield` 或进入札幌后按 Shift + 9 可查看内场全景。Ctrl + 4 至 9 依次查看凉亭、长楼、圆顶、草地步道、双楼和园区小屋。F8 可在当前视角对比原版。

内场的十座凉亭、两座圆形建筑和长楼沿用原模型的位置。木柱、檐边和花槽配色参考 [JRA 的内场餐座和舞台照片](https://www.jra.go.jp/facilities/race/sapporo/rcmap/)。屋顶构造、家具和门窗按游戏模型补绘。草坪沿用原有阴影，叠加修剪条纹、细纹和立体草叶，步道边石按原始地面网格生成。

运行 `UmaViewer.exe -resource-server jp -sapporo-check` 可检查切换、天气、绿化覆盖和卸载，并将同机位截图输出到 `Views/Sapporo`。台服测试将 `jp` 改为 `tw`。

### 札幌全场写实版（10001）

使用 `UmaViewer.exe -sapporo-complete` 从主看台进入全场写实版，也可以用 `-sapporo-gardens` 从榆树露台进入，或用 `-sapporo-study` 从内场凉亭进入。按 F9 在精细版和全场写实版之间切换，按 F8 在同一机位查看游戏原景，再按一次恢复。F10 切换札幌观众的显示与隐藏，适合近看露台。仅札幌按需创建这些细节，切换赛场时卸载。

| 快捷键 | 机位 |
| --- | --- |
| Alt + 1 至 3 | 凉亭、长椅、树荫 |
| Alt + 4 至 5 | 护栏、泥地 |
| Alt + 6 至 8 | 露台入口、四人桌、赛道侧花箱 |
| Alt + 9 | 树下花境 |
| Alt + Shift + 1 至 3 | 主看台、全场、弯道 |
| Alt + Shift + 4 至 6 | 对面直道、起跑引道、内场 |
| Alt + Shift + 7 至 9 | 藻岩露台、外围楼群、广场 |

露台以游戏模型的位置、屋脊和赛道侧台阶为基准。木柱、绿檐和公园侧入口参考 [JRA 场内设施照片](https://www.jra.go.jp/facilities/race/sapporo/rcmap/)，桌椅参考 [JRA 四人席说明](https://www.jra.go.jp/facilities/race/sapporo/seat/index.html)。座位数量、标牌、铺砖和花境为示意设计。仅对匹配的札幌网格实例替换局部三角形，关闭写实版后还原原网格，游戏文件保持不变。

赛道与起跑引道沿用游戏网格，按原有护栏支架分段生成管件、接头和螺栓。十座凉亭采用同一套木构件。树冠与灌木增加近景叶片，草叶根据地表高度和相机位置生成。看台、露台和内场建筑参考 [JRA 札幌设施图](https://www.jra.go.jp/facilities/race/sapporo/rcmap/)和[赛道资料](https://www.jra.go.jp/facilities/race/sapporo/course/)。构件、植被及周边街区属于美术补充，未进行实地测绘。保留原有观众和部分远景贴图。

用 Blender 4.5 后台执行 `Tools/sapporo_shelter.py` 可重新生成 FBX。纹理来自 Poly Haven 的 [Grass Ground](https://polyhaven.com/a/grass_ground)、[Raked Dirt](https://polyhaven.com/a/raked_dirt)、[Japanese Cedar Planks](https://polyhaven.com/a/japanese_cedar_planks) 和 [Japanese Zelkova Bark](https://polyhaven.com/a/japanese_zelkova_bark)，使用 [CC0 许可](https://polyhaven.com/license)。日光方向固定，地面使用全场及随镜头移动的近景高度投影。阴天、雨天和雪天会减弱光照。

使用 `-resource-server jp -venue-check` 或 `-resource-server tw -venue-check` 测试全部 18 个机位、切换天气及卸载。只测试前 9 个近景时使用 `-study-check`。输出在 `Views/Study`，old 是精细版，new 是全场写实版。露台机位在两版中都暂时隐藏平面观众，方便检查前排的花箱和栏杆。两种服务器使用同一输出目录，需分别留存时先复制截图。测试进程会隐藏界面，关闭垂直同步和帧率上限。日志记录固定机位的短时帧率和写实版创建耗时。创建耗时包含 CPU 构建与绘制提交，不含整个赛场加载和 GPU 执行时间。

在源码目录运行 `python Tools/sapporo_gallery.py <截图目录> <输出文件.html>` 可生成同机位滑动对比页。图片路径相对 HTML 文件保存，移动页面时需保留目录结构。可在 Study 的同级目录 QHD 中放置同名的高清 new 图片，供查看大图使用。

### 札幌盛夏直道样板

运行 `UmaViewer.exe -sapporo-hd` 进入晴天的终点直道。在札幌也可按 F5 开启样板，再按 F5 在当前机位和全场写实版对比。开启后，滚轮缩放、环绕、原地转头和切换全景均保留盛夏效果。新增的看台构件、树列和花箱仍在终点直道一带。切换到其他天气时，盛夏效果自动关闭。使用右上角的隐藏界面按钮可扩大视野。样板启动时显示终点门并隐藏平面观众，按 F10 可恢复观众。按 F8 查看游戏原景时也会恢复原始观众。

| 按键 | 4 | 5 | 6 | 7 | 8 | 9 |
| --- | --- | --- | --- | --- | --- | --- |
| 机位 | 终点直道 | 贴地草坪 | 内栏 | 主看台 | 花带 | 入口树列 |

六个机位沿用相同焦距，切换 F5 时保留视角。样板沿用札幌的跑道和看台结构，增加花箱、入口树列、砖铺广场、长椅、看台反射玻璃、檐下灯带和彩旗。配色与布置为示意设计。首次进入时用 GPU 预计算云层全景，之后缓慢移动全景。玻璃反射复用这张天空图。草地、旗面和叶片随风摆动。日光方向固定，阴影不会随每片树叶的摆动刷新。

- 风场和云丝使用 [keijiro/NoiseShader](https://github.com/keijiro/NoiseShader) 的 Common、SimplexNoise2D 和 SimplexNoise3D，包含路径改为项目内相对路径。[MIT 授权](Assets/ThirdParty/Sapporo/NoiseShader.LICENSE.txt)
- 云层计算复用 [jiaozi158/UnityVolumetricCloudsURP 的两个函数](https://github.com/jiaozi158/UnityVolumetricCloudsURP/blob/main/Assets/VolumetricClouds/VolumetricCloudsUtilities.hlsl) `DensityRemap` 和 `PowderEffect`。[MIT 授权](Assets/ThirdParty/Sapporo/CloudLighting.LICENSE.txt)

使用 `-resource-server jp -summer-check` 或 `-resource-server tw -summer-check` 输出六组实机图到 `Views/Summer`。同一机位的 old 为全场写实版，new 为盛夏高清样板。切换资源服前先保存截图。通过 `python Tools/sapporo_gallery.py --summer <截图目录> <输出文件.html>` 生成本地对比页。发布独立播放器时请一并保留两份许可文本。

### 札幌全场光影、城市、昼夜与天气

用 `UmaViewer.exe -force-d3d12 -sapporo-natural` 进入札幌晴天正午全景。看台观众默认隐藏。在“场景”面板可单独选择时段和天气。手动切换时段约需 1.6 秒，晴天、阴天、雨天和雪天之间的过渡约需 1.25 秒。切换时保留当前机位、赛场和光追场景。

#### 第三人称自由探索

用 `UmaViewer.exe -force-d3d12 -sapporo-explore` 从草地直道出发，或用 `-sapporo-race` 直接进入赛跑模式。也可以在札幌写实版按 **V** 或点“场景 → 自由探索 → 第三人称探索”。优先使用已选的普通角色和服装，空场时按编号寻找本机已有的基础服装。

**赛道选角**　加载札幌写实版后，打开顶部“角色”，会看到“札幌 · 赛道选角”。点名字可以浏览服装，选定服装后进入第三人称，点击场景空白处开始控制。已经在赛道上时，换人、换装和换头都保留当前位置和挡位。按 **V** 回到之前的赛场镜头。

**单独观赏**　点角色页“卸载”右侧的“单独观赏”退出赛道，当前角色会直接恢复观赏动作，也可以改选迷你模型。其他赛场及未加载赛道时沿用普通查看器的选角方式。

**跳跃落点**　空旷直道上的水平距离取决于实际离地速度和腾空时间。以特别周为例，慢跑约跳 3.65 米，四挡约跳 10.65 米。数值从离地算到接地，包含起跳准备或落地收步的全程距离会更长。换人和换挡会影响实际速度。空格在第三人称控制中生效，操作界面时先点击场景取回控制。

**跑圈时自动跟随**　从启动脚本进入第三人称后，直接用键盘即可跟随。移动鼠标可随时接管。按着方向键移动时，约 2 秒不动鼠标后开始自动回正。镜头用约 3 秒平滑跟到身后，同时把俯角和远近恢复到默认值（向下 18°、距离 4.15 米）。停稳后再起步不用重新等 2 秒。松开所有方向键后，已经开始的跟随会平滑收尾，镜头不会在滑行途中突然开始绕转。站着不动或按住 C 环视时，镜头不会自动调整高度和远近。

| 操作 | 作用 |
| --- | --- |
| R | 每次进入赛跑都从一挡开始。移动时约 2 秒升到当前角色的一挡速度，再按一次约 2 秒减至原先的步行或慢跑速度。面板的模式按钮也能切换 |
| K | 依次切换圆弧表、横条表、数字表和关闭。默认使用圆弧表 |
| L | 依次切换右下、底部居中和左下。表盘样式与位置会分别记住 |
| 空格 | 单按跳一次。原地、步行、慢跑和赛跑四挡均可起跳。原地跳时屈膝，蹬地时双臂轻抬。跑跳延续原来的对侧摆臂，单脚蹬地。超过慢跑速度后越快跳得越低。空中松开 W 保持惯性，A/D 小幅修正，落地后继续跑或收步。保持方向可跳过低栏，按住空格不会连跳。 |
| WASD | 手动转镜头时相对镜头方向移动，自动跟随时 W 沿角色朝向前进。松开全部移动键后仍能用鼠标转向，停稳后鼠标只转动镜头。减速途中再按 W 会从当前速度直接加到所选挡位，完全停下也保留挡位。静止起步到步行约 0.5 秒，到慢跑约 1.2 秒，到赛跑一挡约 2 秒 |
| W + A / D | 轻点微调，长按转弯。跟随时松开 A/D 沿出弯方向直跑，先松 W 则延续转弯。鼠标手动控制期间，松开 A/D 后平滑回到镜头方向。速度越高，同样时间内转过的角度越小 |
| 单按 A / D，按住 S | 自动跟随时，单独按住 A 或 D 就能持续向左或向右转弯。松开 A/D 时，如果仍按着 W 就沿出弯方向直跑，全部松开则沿该方向收步。按住 S 会减速掉头一次，掉头后继续按 S 向前跑，此时 A 向左、D 向右，松开 A/D 沿新方向跑 |
| 点按 Shift | 探索时切换步行（约 4.0 km/h）和慢跑（20.5 km/h）。步行时标准身高角色每秒约 1.9 步。赛跑时按一挡 → 二挡 → 三挡 → 四挡 → 一挡循环。跑动中每次升挡约 1.5 秒，连按仍逐挡提速，四挡回一挡约 1.8 秒。静止时可预选二、三、四挡 |
| 移动鼠标，滚轮 | 进入第三人称后隐藏指针。左右移动鼠标控制朝向，跑得越快转向越缓。静止、步行和按住 C 环视时保留原灵敏度。上下看和滚轮缩放不受速度影响。滚轮会暂停高度和远近的回正，约 2 秒后可恢复，不打断键盘转弯。遇到遮挡时镜头靠近，离开后回到设定距离 |
| 按住 C | 鼠标自由环视，滚轮缩放。按住 W，用 A 或 D 转弯，松开 A 或 D 后沿新方向直跑，镜头保持原视角。松开 C 后镜头约 0.32 秒跟到角色身后，保留挡位。继续移动且没有新的鼠标操作，约 2 秒后俯角和距离也会回正 |
| 按住 Alt | 临时显示鼠标，方便操作界面。松开后恢复镜头控制 |
| Esc | 释放鼠标。点击场景空白处恢复控制。切出窗口后再回来也可这样恢复 |
| B | 轮换草地直道、砂地跑道、内场公园、入口广场。面板可以直接选地点 |
| V | 返回进入前的自由镜头。选固定机位、切至原景或切换赛场也会退出探索 |
| G | 在微风、自然风、强风间切换。切换时保留云层当前位置 |

**停步待机**　完全停稳后先自然站立、平视前方 3 秒。双脚略分开，脚尖微微朝外，双手自然垂在衣摆两侧。随后用约 0.6 秒过渡到角色专属的待机动作。中途起步会取消等待，下次停稳重新计时。没有专属动作时沿用通用站姿。

**预选挡位起步和续跑**　静止时预选二、三或四挡，或在这些挡位跑到完全停稳后，按 W 会连续加速到所选挡位。起步时提速快，越接近目标速度，加速越缓。特别周在直道上达到二、三、四挡分别约需 2.33、2.67、3 秒。极速较高的角色用时可能稍长。松开 W 后还没停稳就重新按住 W，会按余速缩短加速时间。只在跑动中按 Shift 升挡时逐挡提速。

**松键收步**　松开最后一个移动键，角色先靠惯性向前跑，中段减速最明显，最后缩短步幅站稳。高速时要更早松键。以特别周在草地直道上为例，慢跑约 1.9 秒、4 米，一挡约 3.2 秒、16 米，四挡约 4.8 秒、39 米。收步时不动鼠标会沿松键时的方向继续前进，左右移动鼠标可以调整路线。只想环视时按住 C。重新按 W 可从当前速度续跑，已低于一挡时会逐挡恢复。按住 Alt 操作界面或按 Esc 释放鼠标时仍会快速停下。

**过弯手感**　从慢跑起，角色每秒能转过的最大角度随速度升高而减小。鼠标和键盘共用这一限制。过缓弯时持续小幅移动鼠标即可保持速度，急转时角色会减速并向内倾。设计参考了[赛马转向研究](https://pubmed.ncbi.nlm.nih.gov/21147799/)和 [Unity 开源游戏 Chop Chop 的平滑转向](https://github.com/UnityTechnologies/open-project-1/blob/608eac98df29cd97821a6115cd52dfb9027345b1/UOP1_Project/Assets/Scripts/Characters/StateMachine/Actions/RotateActionSO.cs)。转向、收步时间和距离均为本项目的操控调校值。

冲刺时相机稍微拉远，放大视野，减速后恢复。角色根据本机数据库的 `race_running_type` 选择比赛动作，按移动距离和身高校准步幅。各角色的一挡和四挡分别对应常规跑和冲刺，二、三挡逐步混合两种动作。若该套动作缺失，会尝试通用比赛动作，仍不可用则保留探索模式。

**角色速度**　按住 Alt 打开「场景 → 自由探索」，时速表旁显示本角色的四挡目标和计时依据。149 个角色各有一条[速度记录](Assets/Resources/SapporoRaceProfiles.json)。按身体角色编号匹配，换装或换头不会改变速度。赛跑中换人会保留挡位并平滑过渡到新目标。前三挡分别取四挡的 45/66、52/66 和 59/66。特别周对应 43.1、49.8、56.5、63.2 km/h。其余没有可靠对应成绩的角色使用通用四挡 45、52、59、66 km/h。

四挡是直道目标，只有标为「实测峰值」的记录来自该场比赛的个人峰值计时。其他记录为分段或全程平均速度。优先核对个人峰值和短分段，领放段由领跑情况及该段计时推算。缺少短段记录时，先取可核实的最高等级胜场，同级多胜取最快有效成绩。前段速度按本马全程减去本马末段的距离和用时计算。若可靠长分段快于已找到的峰值或短分段，保留更高值。无胜场的春乌拉拉取有计时的 1300 米比赛。不同年代、距离和场地的计时精度不同，不能据此排出生涯极速名次。

时速表默认显示在右下角，避开设置栏。数字按角色在地面上的实际位移计算，精确到 0.1 km/h。彩色标签在探索时显示步态，赛跑时显示所选挡位。圆弧和横条的量程为 0–80 km/h。圆弧表的粉色指针标出当前速度。在「场景 → 自由探索 → 时速表」也能切换样式和位置。拍照、隐藏界面和返回自由镜头时，时速表自动隐藏。

**贴栏与越障**　靠近终点的外栏有缺口，可以直接走向入口广场。朝低栏对面斜跑并单按空格，轨迹和落脚空间都足够时能越栏。接近平行时会沿栏跳。贴栏时继续按住方向键，走路保持走姿，跑步逐渐转为慢跑。速度表显示实际移动速度。

圆灌木和绿篱按密集枝叶的轮廓阻挡，零散叶尖可以擦过。栏杆的横杆、斜撑和底座分别参与判定。跳过长椅时要给椅背留出高度和落脚空间。普通障碍沿当前速度检测，不提供越栏助推。

**主看台**　从中央入口沿地砖可以走到关闭的后门，也可以从广场侧门穿过门洞。下层楼梯沿扶手和座椅之间通行。踏步之间平滑过渡，脚底在阶沿可能略有偏差。探索范围以有地面支撑的赛场为限，外围城市用于远眺。角色投影由当前骨骼姿势生成，随光照变化。

草叶、树梢、旗帜、降水和云影共用风向与时间。雨停后路面逐渐变干。外围环路模拟 110 辆车，另有 8 只飞鸟。点“查看环路”可退回自由镜头看车流，黄昏和夜间可看车灯。点“暂停环境”可暂停风、雨雪运动、车流和飞鸟，仍能切换时段和天气。静止摄影累积期间自动冻结环境，结束后从原相位继续。

风场继续复用 [NoiseShader](https://github.com/keijiro/NoiseShader) 的二维噪声实现。镜头使用查看器已有的赛场相机。碰撞采用独立的 Unity 物理场景，可直接使用日服或台服加载的地面网格，无需预烘焙导航网格。

#### 赛场与光影快捷键

| 快捷键 | 作用 |
| --- | --- |
| T 或 Shift + T | 按清晨、正午、黄昏、夜晚正向或反向切换，手动选时段会停止循环 |
| Ctrl + T | 开关“自动循环”，每 96 秒一轮，停止时过渡到最近的时段 |
| 0 或 Shift + 0 | 正向或反向切换天气，自动循环时也可使用 |
| Ctrl + Alt + 1 至 9 | 依次查看看台全景、远山、街区、终点直道、屋盖、主楼背面、东配楼、入口树列、跑道近景 |
| 7、9、6 | 查看主看台、入口玻璃、护栏与草叶 |
| M 或 Shift + M | 正向或反向切换入口广场、看台玻璃、砂地直道和草地护栏四个近景，保留天气与时段 |
| Alt + Shift + 2 至 6 | 依次查看全场、弯道、对面直道、起跑引道和内场 |
| F1 | 打开札幌画质面板，再按一次返回赛场选择 |
| J | 依次切换 MSAA、TAA、TAA + FSR 1、MSAA + FSR 1 |
| P | 开关静止摄影。移动时恢复游览，停稳后重新采样 |
| F11 | 在当前机位单独渲染 3840 × 2160 PNG。导出时按 Esc 取消 |
| F2 | 在画面上方显示或隐藏帧率、平均帧耗时、P95 帧耗时和实际光追分辨率 |
| F3 | 在盛夏样板与写实材质间切换，保留光追偏好 |
| F4 | 临时开关 DXR 作对比，再按一次恢复，保留自定义档 |
| F5 | 开关终点直道样板 |
| F8 | 从写实版切到游戏晴天原景，再按一次恢复写实版、天气和时段设置 |

使用 `-force-d3d11 -sapporo-natural` 可直接进入不带光追的写实版。DX12 设备未报告光追支持时也会保留写实材质。缩放和转动不会关闭写实材质或重建光追场景。光追阴影随物体距离逐渐淡出，远景保留材质和天空。离开札幌或关闭样板会释放光追资源。其他赛场仍使用游戏自带的天气资源。从原版雨雪场景切进写实版时，需要先载入一次晴天的基础模型。

日月方位按画面构图设置，未按札幌当地日期和天文数据校准。主光方向随时段变化，DXR 模式实时追踪主光阴影，非光追版在低角度光照下使用额外的投影贴图。看台檐灯、入口路灯、内场照明和城市窗灯在傍晚逐步亮起。屋顶板缝、玻璃反光和铺砖湿润度随光照或天气变化。灯下的光斑、雨夜路面的灯影由着色器近似计算。

大气散射相函数、沿视线的大气密度积分和月面投影改编自 ysm6666 的 [Sky-Rendering](https://github.com/ysm6666/Sky-Rendering/tree/eda313c7ef3fb187aeaa02cebb53d4738095743f/Assets/SkySystem/Shaders)。改编代码和 MIT 许可位于 `Assets/ThirdParty/Sapporo/SkyRendering.hlsl` 和 `Assets/ThirdParty/Sapporo/SkyRendering.LICENSE.txt`。运行时无需额外安装该项目。

看台补齐了顶棚、背面和东侧配楼。外围街区、道路、行道树和三层山脊用于远景构图，采用程序生成的概略布局，未经实地测绘。街区使用独立的静态阴影贴图，不加入赛场的光追加速结构。雨丝、雪花随视点覆盖近景，湿地反光、雨滴和积雪由着色器模拟，不改变地形或碰撞。

主看台依据游戏网格的立面和坡度补上分层座椅、预制混凝土台阶、入口、窗框与钢梁。座椅数量、配色和节点构造为美术设计。外圈树木增加分叉枝梢，近景叶片带透光效果。草坪的修剪纹理随视角变化，近景草叶弯曲，泥地的车辙与堆沙由颜色和法线模拟，不改变赛道地形。天空和看台玻璃共用 Greg Zaal 和 Jarod Guest 制作的 [Kloofendal 48d Partly Cloudy (Pure Sky)](https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky) 4K 全景，使用 [CC0](https://polyhaven.com/license)。程序按场内日照方向调整天光。该素材拍摄于其他地点，仅作天空参考。

主画面由 URP 绘制。自定义渲染通道使用 Unity 的 [RayTracingShader](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Experimental.Rendering.RayTracingShader.html) 从相机深度还原表面位置。光追缓冲区宽高按画质档位缩放。全场日光阴影距相机 940 至 1,350 米逐渐淡出。环境遮蔽和一次漫反射间接光在 145 至 270 米间淡出。二次交点按顶点色、材质色或地表类型估计反照率，并单独检查能否照到太阳。主看台的玻璃反射静态场景，射线未命中时保留天空反射。

实时游览时，光追结果在静止 32 帧后使用指数平滑。移动时按上一帧的相机矩阵重投影，根据深度、表面朝向和亮度波动筛选历史样本，玻璃倒影随视角重新计算。快速跳转机位会清空历史。加速结构收录整圈赛道、地面、看台和内场的主要静态网格。草叶、树梢和旗帜的逐帧风动以及角色动画不更新光追几何。

#### 摄影与抗锯齿

在札幌写实预览按 F1，进入“摄影与抗锯齿”。默认保留原生 MSAA。TAA 适合沿跑道移动时减少细线闪烁，快速运动时可能有残影。FSR 1 将内部宽、高各缩到 77%，再恢复到窗口尺寸，细节可能变软。两者复用工程的 URP 14 实现。AMD [FSR 1](https://github.com/GPUOpen-Effects/FidelityFX-FSR) 许可随播放器保存在 `Notices/FSR1.LICENSE.txt`。这些设置只作用于写实赛场相机，关闭预览后恢复查看器设置。

开启 DXR 后按 P，镜头停稳约 0.32 秒且天气过渡结束后开始累积。拍摄期间固定赛场时钟、降水与风动相位。可选 64、128、256 次采样，默认 128 次。达到目标后停止提交新的光线，移动、切换天气或改动时段会使旧采样失效。建议用 M 依次观察雨夜广场和正午玻璃，按 Shift + M 可反向切到草地护栏。

摄影保留 URP 绘制的主画面，使用原生输出尺寸，光追缓冲区为半宽、半高。每个光照像素对太阳、环境遮蔽、玻璃反射和最多两次漫反射反弹做渐进采样。近处间接光在 250 至 480 米间淡出。入口的 5 盏顶灯和 7 盏路灯参与局部照明与遮挡计算。远景、细草和湿地倒影仍含近似处理，采样数仅针对光照，无法消除所有几何锯齿。

可在游览或摄影中直接按 F11。相机会按 16∶9 重新渲染，4K 对应 1920 × 1080 的光照缓冲区，文件写入播放器旁的 `Screenshots/Sapporo`，不含界面。移动相机会中止正在渲染的照片。DX11、硬件不支持或关闭 DXR 时保存 4K 光栅单帧。

#### 札幌材质与光影

在写实预览中按 M 到入口广场，按 0 两次切到雨天，再按 T 看黄昏和夜晚。入口石砖的深浅、磨损和积水按场地坐标固定。檐灯光斑按灯具位置投影，近处用屏幕深度检查树干、花池和座椅的遮挡。画面外的物体无法参与屏幕空间反射，远处及画面边缘会逐渐过渡到天空与建筑的近似倒影。积水反射作用于入口两处铺地和榆树露台外侧的铺砖。砂地按车辙、颗粒和含水量表现湿润度。

第二个近景可查看窗框、雨痕和室内视差。窗后空间、隔断和百叶由着色器模拟。第三、第四个近景可对比湿砂、拉丝金属、护栏涂层、背光草叶和阵风。接触阴影利用屏幕深度重建局部表面方向，减少斜坡误暗。

积水反射的步进搜索和边缘淡出改编自 [jiaozi158/UnitySSReflectionURP](https://github.com/jiaozi158/UnitySSReflectionURP/blob/555d94651b8ec61f8795ed5018301989dfef315f/Assets/ScreenSpaceReflection/ScreenSpaceReflection.hlsl)。项目沿用 Unity 2022.3 的 URP 14 前向渲染，仅在原有光照通道采样颜色和深度，无需另装渲染功能。MIT 许可证见 [ScreenSpaceReflection.LICENSE.txt](Assets/ThirdParty/Sapporo/ScreenSpaceReflection.LICENSE.txt)。低档使用近似倒影，中、高、极高档的屏幕空间搜索上限分别为 13、19、24 步，自定义档沿用高档预算。F4 只切换 DXR。

使用 `-day-check -day-shots -material-shots` 生成日照天气组及四个近景，使用 `-natural-check -offscreen-check` 生成写实组。两次输出都在独立播放器的 `Views` 下。用 `python Tools/sapporo_gallery.py --materials <旧版Views> <新版Views> <输出.html>` 生成离线对照，旧版需提供同一分辨率的 Day 和 Natural 两组截图。

#### 札幌画质与帧耗时

在写实预览中按 F1，或打开「场景 → 画质」。首次启动使用高档。调整单项会自动记入自定义档。切换预设保留自定义值、相机位置、天气和时段。预设与监测开关保存在本机，不改模型查看器的抗锯齿或帧率设置。

| 档位 | 行道树分区开始简化的距离 | 长草 / 短草完全淡出的相机高度 | 2560 × 1440 时的光追缓冲区 |
| --- | --- | --- | --- |
| 低 | 140 米 | 7 米 / 关闭短草 | 关闭，使用常规光照 |
| 中 | 265 米 | 14 米 / 4 米 | 640 × 360 |
| 高 | 440 米 | 21 米 / 8 米 | 854 × 480 |
| 极高 | 保留完整网格 | 28 米 / 14 米 | 1280 × 720 |
| 自定义 | 分别设定远景、草叶和光追 | 沿用选定档位 | 关、1/4、1/3 或 1/2 |

距离取相机至分区包围盒的最短距离。外围树木和屋顶小设备比行道树晚 320 米简化。返回时再靠近 32 米才恢复细节，避免在边界来回闪动。楼体、坡屋顶、路灯与连续草坪一直保留。光追比例仅作用于光照计算的宽和高，切换比例会重新累积光照，保留加速结构。关闭光追会释放加速结构，重新启用时需要重建。

F2 显示最近约一秒的应用帧间隔，每秒更新四次。P95 表示这段时间里约 95% 的帧耗时不超过该值。显示 Raster 时正在使用常规光照。可在启动参数中加入 `-sapporo-quality low|medium|high|ultra` 或 `-sapporo-stats` 临时指定画质或开启监测。

用 `-force-d3d12 -resource-server jp -quality-check` 检查预设切换、自定义恢复、光追输出和原景切换，截图写入 `Views/Quality`。加 `-quality-ui-shot` 可在可见窗口内额外保存面板。切换至 `-force-d3d11` 可检查无光追模式。

用 `-force-d3d12 -resource-server jp -explore-check` 或 `-force-d3d11 -resource-server tw -explore-check` 检查落点、护栏、步态、实测跑速、转向、刹停、镜头、环境时钟、换人和退出恢复。实机画面写入 `Views/Explore8`。另加 `-explore-reel` 可改为固定步长采集 30 帧/秒的五段画面序列。测实际游览帧耗时请给 `Tools/Measure-Sapporo.ps1` 加 `-Walk`，可配合 `-Rain`，与 `-Tour` 二选一。

`-explore-check` 配合 `-jump-check` 可单独检查跳跃并保存侧面和跟随视角。加上 `-jump-reel` 还会导出逐帧画面。

`-explore-check -collision-check` 单独检查护栏、通道、楼梯、配件和植被。加 `-collision-views` 可将障碍物和跳栏落脚画面保存到 `Views/Collision`。

`-explore-check -follow-check` 检查跳上栏杆、花坛和走下障碍物时的镜头跟随，以及三个固定机位的光影闪烁。加 `-follow-views` 可将实机画面保存到 `Views/Follow`。

`-explore-check` 会检查鼠标控制、Shift 换挡和组合键，并按 30、60、144 FPS 的时间步长验证起步、逐级提速、减速续跑，以及按住 C 环视和松键回正时的行进方向。加上 `-speed-check` 可验证时速表按钮和读数，并保存同一冲刺画面的九种表盘组合，供 `Tools/sapporo_explore.html` 的“时速表对比”页使用。测试时用默认样式和位置，不会覆盖用户偏好。再加 `-explore-reel` 可录制带时速表的演示帧。

用 `-explore-check -stand-check` 检查特别周、无声铃鹿和铃鹿夏装的头部朝向、失焦前后的手腕位置及“单独观赏”第一帧。窗口模式下还会改变一次窗口尺寸并恢复。日志标记为 `[StandCheck]`，截图保存在 `Checks/stand-*.png`。

用 `-resource-server jp -explore-check -runner-check 1001 1040` 按编号范围逐个加载本机角色，检查动作类型、四挡位移速度、动作混合及冲刺视野。台服改用 `tw`。日志中的 `[RunnerCheck]` 会分别统计实测、跳过及失败数量。建议每轮不超过 40 个模型，以限制资源缓存。

历史数据基于 takamotoki 的 [JRA Horse Racing Dataset v1](https://www.kaggle.com/datasets/takamotoki/jra-horse-racing-dataset)（netkeiba，[CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)），筛选获胜场次并换算速度，补充资料及来源在 [race_evidence.tsv](Tools/race_evidence.tsv)。运行时完全离线。开发时用 Python 3.10 以上执行 `python Tools/race_profiles.py jra.zip --check --report 札幌角色赛跑速度.html`，指定原始 ZIP 即可复核数据并生成查询表。去掉 `--check` 会重新生成 Unity 资源。

时速表美术源文件为 `Tools/SapporoSpeedometer.svg`。修改后将整张画布导出为 1024×1024 透明 PNG，覆盖 `Assets/Resources/UI/SapporoSpeedometer.png`，保留原有导入设置。各图层的裁切区域见 `SapporoSpeedometer.LoadArt()`，数字和中英文标签由查看器实时绘制。

Windows 可运行 `Tools/Measure-Sapporo.ps1` 对独立测试目录做 2K 窗口测试。每轮使用新的输出目录。加 `-Tour` 测试旋转和缩放。可选参数 `-PresentMon` 接受本机 [PresentMon](https://github.com/GameTechDev/PresentMon) 控制台程序路径，采集仅限本次测试进程。脚本不提权。缺少 ETW 权限时可直接使用 Unity 的 `[Measure]` 结果。

```powershell
.\Tools\Measure-Sapporo.ps1 -Player ..\Model-Test -OutputDir ..\Course-Test\run01 -Quality high -Server jp -Seconds 10 -Tour
```

加 `-Rain` 可在黄昏降雨的入口广场测量近景，可搭配 `-Tour`。脚本会确认雨量和黄昏光照都已稳定，再开始计时。

#### 构建和回归测试

用 `-force-d3d12 -resource-server jp -photo-check -photo-4k` 检查摄影、抗锯齿、运动恢复与实际导出。换成 `-force-d3d11 -resource-server tw` 运行相同检查可验证光栅回退。测试画面在 `Views/Photos`，下一轮会覆盖同名测试图。以 1280 × 720 运行，另存日服光追图并加入第六阶段同机位的 `track-before.png`、`glass-before.png`、`plaza-before.png`，执行 `python Tools/sapporo_photo_gallery.py 截图目录 对照.html` 生成三机位对比。移动网页时需保持图片相对路径。

使用 `-sapporo-aa 0` 至 `-sapporo-aa 3` 可按 J 的顺序指定游览抗锯齿方案。帧率脚本 `Tools/Measure-Sapporo.ps1` 对应参数为 `-Reconstruction 0` 至 `-Reconstruction 3`。

使用 Unity 编辑器入口 `SapporoBuild.Windows` 构建 Windows 版。它在构建时同时指定 Direct3D 11 与 12，以保留 DXR 着色器，结束后恢复原来的图形 API 设置，并将札幌使用的第三方着色器许可复制到播放器的 Notices 目录。

```text
UmaViewer.exe -force-d3d12 -resource-server jp -natural-check
UmaViewer.exe -force-d3d12 -resource-server tw -natural-check
UmaViewer.exe -force-d3d11 -resource-server jp -natural-check
python Tools/sapporo_gallery.py --natural <DXR截图目录> <输出文件.html>
UmaViewer.exe -force-d3d12 -resource-server jp -natural-check -circuit-shots -movement-shots
python Tools/sapporo_gallery.py --circuit <上一版Natural目录> <新版Natural目录> <输出文件.html>
UmaViewer.exe -force-d3d12 -resource-server jp -weather-check -weather-shots
python Tools/sapporo_gallery.py --weather <Views/Weather目录> <输出文件.html>
UmaViewer.exe -force-d3d12 -resource-server jp -day-check -day-shots
python Tools/sapporo_gallery.py --day <Views/Day目录> <输出文件.html>
```

`-day-check` 额外检查手动过渡、自动循环和主光方向，默认保存 4 个时段与 4 种天气组合的 16 张全景到 `Views/Day`。加上 `-day-shots` 后拍摄 9 个机位共 144 张图。用同一轮完整的光追截图生成昼夜对比页。在网页中按 T 切换时段、0 切换天气、1 至 9 选机位，横向拖动图片与相同机位和天气的正午画面对比。选中正午时，参照图改为黄昏。

`-weather-check` 检查面板切换、相机位置、光追资源复用、原景还原和跨场景清理，默认拍摄四张全景。加上 `-weather-shots` 后拍摄九个机位共 36 张图，保存在 `Views/Weather`。每轮会覆盖同名图。对比页按相对路径引用图片，移动时请保留相对目录结构。

`-natural-check` 每轮会覆盖 `Views/Natural` 里的 18 张图，请在下一轮前另存。测试固定风动相位，检查 GPU 回读、缩放与旋转、原景切换、天气及卸载。加上 `-movement-shots` 可将缩放和旋转过程的实机图保存到 `Views/Natural/Movement`。隐藏窗口运行时可加 `-offscreen-check`，由赛场相机直接渲染到纹理。`old` 为盛夏样板，`material` 为写实材质，`new` 为请求光追后的画面。仅用通过 DX12 光追检查的截图生成三组对比页，DX11 下后两组应一致。

`-circuit-shots` 额外保存 12 个机位到 `Views/Natural/Circuit`，在 DX12 下检查全景远处阴影、玻璃反射、间接光和连续转向时的历史采样。生成 `--circuit` 对比页时，两版需要用相同分辨率和资源服运行上述命令，分别保存含 `Circuit` 的目录。

## 界面与验证

中英文界面词条位于 [Localization](Assets/Resources/Localization)。正文、控件与标题分别使用 400、500、700 字重。ViewerSansSC-Regular 和 ViewerSansSC-Medium 是用 fontTools 从 Noto Sans SC 可变字体导出的固定字重版本，粗体使用 Noto Sans CJK SC Bold。字体遵循 [SIL OFL 1.1](Assets/Text%20Mesh%20Pro/Fonts/NotoSansCJK-OFL.txt)。

简体中文名保存在 [names-zh-CN.json](Assets/Resources/Localization/names-zh-CN.json)。角色和剧情 NPC 用分类 `6`，路人用分类 `59`，同一个 ID 在两类中可能指不同的人。角色表基于旧汉化版的 168 条有效译名，另外补译 4 条，并校正 6 个名字。其中 1090 对应“极峰”，1091 对应“强击”，9005 和 9007 分别为“安心泽刺刺美”和“美丽安心泽”。旧表中 1139 的占位值 `nan` 已跳过，沿用内置译名“赌城大道”。路人表共收录 1113 条。可选路人包含台服 685 条转简体译名和日服独有的 101 条项目自译（8624–8633、9100–9190）。另有 327 条隐藏记录（`use_live = 0`）只补充名称，不加入选择列表。其中 260 条由台服原名转简体，66 条保留原编号并加上中文标识，9923 为日服 BC 篇序章用条目。查不到时使用查看器内置名称或当前数据库原名。只配置日服也能离线显示中文。

在工程根目录执行 `python Tools/check_language.py` 可检查词条、格式参数和字体字重。在测试副本中执行 `UmaViewer.exe -resource-server jp -language-test -logFile locale.log` 可自动切换赛场、角色名和界面语言并退出。结果记录在 `[LocaleCheck]` 行，`Checks` 目录存放只渲染界面的布局截图。可将 `jp` 改为 `tw`。

在测试副本中执行 `UmaViewer.exe -resource-server jp -switch-test -logFile switch.log` 可验证换头是否保留服装，以及连续切回三个角色时能否复用缓存。日志的 `[SwitchCheck]` 行记录按钮处理耗时、等待帧数和新打开的资源包数。将 `jp` 改为 `tw` 可复测台服。

在程序目录执行 `UmaViewer.exe -resource-server jp -live-test 1001 -return-test -logFile live.log`，可检查选歌、18 人站位、动画、音频与返回流程。将 `jp` 改为 `tw` 可复测台服。检查结果在日志的 `[LiveCheck]` 行。源码对照请在工程根目录执行 `python Tools/check_live.py`。

## 原版说明

Uma Viewer 是一个 Unity 应用程序，可以方便地查看《赛马娘 Pretty Derby》的游戏资源。

| 版本 | 支持情况 |
|------|----------|
| JP (DMM) | ✅ |
| JP (Steam) | ✅ |
| KR | ✅ |
| Global | ✅ |

---

## ⚠️ 🌍 EN / Global 用户 ⚠️

在 UmaViewer 的 **Other** 设置页面中，将 **WorkMode** 设置为 **Default**，并将 **Region** 设置为 **Global**。

目前只支持 Default 工作模式。你需要先在游戏设置中使用 **Download All** 按钮下载全部资源，Viewer 才能正常工作。

---

### 要求 / 安装

1. 运行 Viewer 前，需要安装 [Uma Musume: Pretty Derby](https://dmg.umamusume.jp/) 并完整下载游戏数据。

2. 根据你的游戏版本和更新情况，游戏数据可能存放在 **不同的位置**：

   - **DMM / Steam 旧版安装：**

     `C:\Users\<你的用户名>\AppData\LocalLow\Cygames\umamusume(?)\`

   - **DMM / Steam 新版安装：**

     `...\<Umamusume 安装目录>\Umamusume_Data\Persistent(?)\`

   - 无论是哪一种情况，请确认所选目标文件夹包含 Viewer 所需的游戏数据。常见的目录结构大致如下：

     ```text
     Target Folder\
       meta
       master\
         master.mdb
       dat\
         2A\
         2B\
         ...
     ```

3. 在 [Releases](../../releases) 页面下载最新的 `UmaViewer-<版本号>.zip`。

4. 将压缩包解压到任意位置，也可以直接覆盖旧版本。

5. 运行 `UmaViewer.exe`。

6. UmaViewer 会尝试自动检测游戏数据文件夹。

   - 如果自动检测失败或出现错误，请前往：

     **Settings → Other → Change DataPath**

     然后手动选择目标文件夹。

---

## 开发者 / Contributors

1. 推荐使用 [Unity Hub](https://unity3d.com/get-unity/download) 和 [Unity Engine 2022.3.62f1](https://unity.com/releases/editor/archive)。

   较新的 Unity 2022.3.X 版本理论上也应该可以运行。

2. Clone 本仓库，或者下载并解压本仓库。

3. 使用 Unity Hub 导入并打开项目，缺失的文件通常会自动修复。

4. 打开：

   `Assets/Scenes/Version2`

   - 注意：如果 Console 中出现错误，可能需要安装：

     [JSON .NET For Unity](https://assetstore.unity.com/packages/tools/input-management/json-net-for-unity-11347)

PMX 导出器的维护者还应该阅读：

[PMX Export Standard and Postmortem](docs/pmx-export-standard-and-postmortem.md)

> 脚本里面有错误的单词不要改！  
> （Cy 拼错一堆单词，我都无语了 😓）

---

### 功能

| 状态 | 含义 |
|------|------|
| ✓ | 已完成 / 可用 |
| / | 未完成 |
| x | 不支持 |

| 功能 | 状态 |
|------|------|
| 查看主要角色模型 / 动画 | ✓ |
| 在不同角色之间交换服装 / 动画 | ✓ |
| 查看 Q 版角色模型 / 动画 | ✓ |
| 查看 Mob（NPC）模型 | ✓ |
| 播放面部动画、自定义滑块 | ✓ |
| 衣服 / 头发物理 | ✓ |
| 播放 Live 音频和歌词 | ✓ |
| 导出动画到 MMD | ✓ |
| 录制动画（.gif）、截图 | ✓ |
| 查看道具、场景、Live 舞台 | / |
| 导出模型 | / |

支持所有角色和动画。

<img src="https://user-images.githubusercontent.com/59540382/222418271-a6e4ce82-b3a5-47ba-9fc9-4d85120218ec.png" height="350" />

也支持 Mob / 背景角色。

<img src="https://user-images.githubusercontent.com/32562737/219174232-7d0a0eec-8b1c-4571-9c08-8474e06dd3a8.png" height="350" />

支持混合角色服装和动画。

<img src="https://user-images.githubusercontent.com/59540382/222420757-609e1f77-d762-4b39-a7d0-d1fb2d3b79a3.png" height="350" />

支持截图和 `.gif` 录制。

<img src="https://user-images.githubusercontent.com/59540382/222421579-582be5db-5839-4f7c-bf1b-80efc812c4e0.gif" height="350" />

以及更多功能。

<img src="https://user-images.githubusercontent.com/59540382/222422871-12e80e0b-778b-4f42-b581-5e4af5cd6df9.png" height="350" />

---

### 其他推荐项目

[UmaChat by kagari](https://github.com/kagari-bi/UmaChat)

这是一个模型查看器的 Fork，可以让你通过 AI + TTS 和赛马娘角色聊天。

---

### 特别感谢

MarshmallowAndroid：

[UmaMusumeExplorer](https://github.com/MarshmallowAndroid/UmaMusumeExplorer)

感谢该项目提供的 acb / awb 解码器。


# 中京外圈与场内近景复核

## 范围与依据

[JRA 场内设施图](https://www.jra.go.jp/facilities/race/chukyo/rcmap/)可用于核对场地功能。屋面轮廓、墙段尺寸、坡面标高、绳塔脚点和通道均在本地 `10007` 的 `Survey` 导出网格上量取。立面饰材、分格、门窗、踏步数、色彩及金属配件按原场轮廓推定，没有取得逐栋施工图或测绘图。

复用检索包括 [Cinemachine 的相机组取景](https://github.com/Unity-Technologies/com.unity.cinemachine/blob/main/com.unity.cinemachine/Documentation~/CinemachineGroupFraming.md)、[安装要求](https://github.com/Unity-Technologies/com.unity.cinemachine/blob/main/com.unity.cinemachine/Documentation~/InstallationAndUpgrade.md)和[许可](https://github.com/Unity-Technologies/com.unity.cinemachine/blob/main/com.unity.cinemachine/LICENSE.md)，以及 [ProBuilder 的运行时挤出示例](https://github.com/Unity-Technologies/com.unity.probuilder/blob/master/Samples~/Runtime/Procedural%20Mesh/ExtrudeRandomEdges.cs)、[管线安装说明](https://github.com/Unity-Technologies/com.unity.probuilder/blob/master/Documentation~/installing.md)与[许可](https://github.com/Unity-Technologies/com.unity.probuilder/blob/master/LICENSE.md)。两者均采用 Unity Companion License。当前 Unity 2022.3 和 URP 14 达到相关说明的最低环境要求。ProBuilder 在 URP 上需配套着色器。项目已有固定视角输入、原生网格导出、气候和物理分组接口，故直接复用本地实现，未安装新包或移植第三方代码。

## 外圈构造

`ChukyoOutbuildings.cs` 读取保存的原始三角编号，在检查网格规模之后逐面计算局部轴向和标高。独立饰面挂在中京增强场景下，由架构层统一持有和释放。原生网格、图集以及主看台与马房的裁切记录不在此处改写。F8 切换沿用原有生命周期。

| 原生网格 | 对应部位及处理 |
|---|---|
| base01 | 西侧两层服务房和弧形西楼。按各段外墙宽高分配门窗、立柱、百叶和卷帘，保留中段低屋面。 |
| base02 | 外围钢板墙。沿直道和西侧转折逐段补压型板、连接件、压顶与底座，保留原斜撑。 |
| base03 | 双绳塔、大棚与游乐场遮棚、活动舞台。绳索弧线取自原始八段轮廓，舞台入口按八块弧面贴合。两侧舞台梯段底部均有 0.70488 m 高实心挡面。各补四段、每段七级踏步和扶手，入口用关闭的检修门示意。这里没有新开公共登台路线。 |
| base04 | 展车棚与八角木饰柱、通廊、门房及两栋东侧设备房。沿原坡屋面补金属压缝，外墙加通风格栅、门与卷帘，维持原过车口开度。 |

`ChukyoOuter.shader` 使用世界尺度面板、砖缝、压型板、卷闸、框玻璃和木饰面。窄缝按屏幕导数减弱，并接入太阳方向、天气、积水和昼夜权重。原有道路、平地、绿篱、观众席、马房和原生栏杆的材质及可行走面保持独立。玻璃在不同窗扇上使用纵向渐变、可见百叶和不同高度的遮阳帘，按反射向量计算低强度天际线和树影。这是近似效果，不额外渲染反射相机。卷帘、门窗底板和实体门楣与渲染几何共用接触面，细压条和拉手随门板受阻。

## 固定机位与角色路线

`Tools/ChukyoPlans/Near` 中的 `shots.csv` 采用 `name,x,y,z,tx,ty,tz,fov`。首张以砂道内栏和路缘透视线估算，第二、三张分别通过长屋檐口和绿门角点拟合。超宽窗口取景转换到 2560×1440 时，第三张把垂直视场调至 33.2°，以保留较多两侧建筑。所有固定机位均使用自由镜头，动画角色连续实跑单独验证。

| 编号 | 取景 |
|---|---|
| 01–03 | 砂道旁服务路、黄屋前绿篱、马圈前庭 |
| 04–09 | 排水边缘、路缘石、叶面、长屋门窗、绿色门廊和铺装 |
| 10–12 | 计时屏下缘、攀爬设施、活动舞台入口 |
| 13–16 | 对面直道外侧绿钢墙、西门服务房、西楼、过车廊 |
| 17–19 | 马房、东侧绿色设备房、大屏背面的附楼 |
| 20–22 | 西侧库房内部、旗杆下斜坡花坛、花钟正向视角 |
| check 系列 | 前场铺装、六个坡口、马圈前庭接缝，另计 8 处 |

`links.csv` 包含服务路、绿篱外侧草地、黄屋与绿篱间窄道、马圈前庭和西侧库房五条路线。晴天正向和雨天反向各跑一次。西侧库房入口使用原有地坪，内部三个航点高度设为 0.198 m。`probes.csv` 的两个横断面在长屋北侧，世界 X 约为 122、134 m，按墙裙向外加厚 35 mm 后的两侧净距计算。原场使用同一计划时，房侧会多出约 35 mm。实跑分别检查墙裙收口与绿篱的触点。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Chukyo-Integrated-Source'
$plan = "$PWD\Tools\ChukyoPlans\Near"
$qa = 'D:\Projects\赛马娘\Course-Test\Chukyo'
.\Tools\ChukyoBuild.ps1 -NoBuild -Tag OuterView -Api 12 -Test ('-chukyo-check -chukyo-mode photos -only near -chukyo-plan "{0}"' -f $plan)
.\Tools\ChukyoBuild.ps1 -NoBuild -Tag OuterWalk -Api 12 -Test ('-chukyo-check -chukyo-mode links -motion-only -chukyo-plan "{0}"' -f $plan)
& 'D:\anaconda3\python.exe' -B -X utf8 "$HOME\.codex\skills\umaviewer-racecourse\scripts\audit_links.py" "$plan\links.csv" "$qa\OuterWalk" --probes 2
```

按当前构建路径执行时改用新的标签。限定机位可用 `-only near0`、`-only near1` 或 `-only near2`，运行全套角色路线及触点时省略筛选参数。原版的 `NearBase`、`NearBaseB`、`NearBaseD` 共 22 张 2K 固定照。原版的四组路线与西侧库房路线分别保存在 `NearBaseB`、`NearBaseD`，用 `audit_links.py` 的 `run_stats` 和 `contacts` 逐段复核，合计 10 条单向线路、9795 步、403.8565 m，四侧触点的最大绝对偏差为 0.03501 m。以上数值仅供原版对照。

# 中京 10007 的绿篱和场内树木

## 对照与定位

[JRA 中京赛道照片](https://www.jra.go.jp/facilities/race/chukyo/course/)和[场内图](https://www.jra.go.jp/facilities/race/chukyo/rcmap/)用于核对修剪后的灌木轮廓、向阳叶色和场内绿化分布。叶型与树形是程序化重建，未按照片逐株鉴定品种。原始拍摄位置依照本机 10007 的地面和建筑坐标定位。

反馈图中，黄屋墙面 X 118.65–140.87、Z −60.02 至 −49.31。靠草地一侧是 `base03` 的长绿篱，X 约 111–142、Z 约 −49 至 −46.5，檐前高度约 2.3 m。绿篱和住宅共用大网格。按三角形三个 UV 必须同时落在同一绿篱区域的规则测量。2048² 图集以左上角为原点，各区域向外容差为 2 像素。

| 区域 | X 像素 | Y 像素 | 用途 |
|---|---|---|---|
| 1 | 0–543 | 1407–1536 | 场内绿篱和矮灌木 |
| 2 | 0–280 | 1535–2048 | 外侧高绿篱 |
| 3 | 1243–1386 | 1805–1936 | 东侧篱段端面 |

| 原生网格 | 绿篱三角面 | 表面积 m² |
|---|---:|---:|
| base01 | 448 | 1373.87 |
| base02 | 2136 | 9236.13 |
| base03 | 2250 | 11106.18 |
| base04 | 1568 | 4658.37 |

合计 6402 面。实测 `base_lm00/01`、`base0*_far` 无命中，原生主看台与七处场内房屋裁切区间均不含上述绿篱面。大图集只用于定位，运行时不放大或重用其绿篱像素。

## 近景与远景

- 原生层保留开口、树篱走向及实体碰撞。新建渲染层将长达约 21 m 的三角面按最长边细分，焊接共边，平均相邻法线，沿外法线略微鼓起。冠肩高处比底缘蓬松，根部暗化。微小枝梢和叶缘可以在风中越过原轮廓，不加整排阻挡。
- `ChukyoHedgeLeaf.bytes` 是独立的 512² 线性数据图。930 组嫩枝共 4650 片弯曲的叶片计算亮度、叶龄、叶团与相对高度。沿三个轴按世界米制投影，用三线性与各向异性过滤控制斜视模糊和闪烁。地面接触阴影由铺装层处理。
- 近景以 13 m 单元索引，距离不超过 19 m 时首次准备顶点，之后重复使用。几何着色器让一个根点长出一枝、六片有主脉和折面的叶片。绿篱最多 14 m、树冠最多 17 m，沿距离收小并撤去几何枝梢。相机移出范围时禁用该区渲染。缺少几何着色支持的设备保留基础叶面层。风向、雨湿、积雪与昼夜使用现有天气变量。
- `ChukyoPark` 中的 240 株绿化沿用原分布，包括额外种植的两行共 16 株。树干原有半径、高度、九边形碰撞与遮挡位置保留。渲染增加平滑干身、树皮纵裂和苔色、分叉及七团非对称树冠。场外 `Toyoake.bytes` 的 622 株远景树木使用独立几何。按固定随机种子在各树冠周围加五团侧枝，原树干与主冠的碰撞流保持不变。

## 复用与许可

- [forestrf/foliage-wind 的 URP 分支](https://github.com/forestrf/foliage-wind/tree/URP)演示 Unity 2020 的风场和自定义渲染步骤。该分支根目录未找到 LICENSE 或 LICENSE.md，示例另依赖演示素材。未移植代码、渲染步骤或素材。
- [mattatz 的树形生成实现](https://github.com/mattatz/unity-procedural-tree/blob/05374e1d9f8a2b24d58f78b319248922d52bc6db/Assets/Packages/ProceduralTree/Scripts/ProceduralTree.cs)使用 [MIT 许可](https://github.com/mattatz/unity-procedural-tree/blob/05374e1d9f8a2b24d58f78b319248922d52bc6db/LICENSE)。按代次随机分枝，输出 Unity 网格。仓库未列出对 Unity 2022.3 与 URP 14 的验证。为了固定现有树干位置、半径和通行包络，沿用工程的 `Batch`、`Sector`、`Flush` 和原有树位，不分发外部生成器。
- 运行时使用既有 SapporoStudy/Cycle、Wind、UnityCG 接口。Wind 引用工程已含的噪声实现，其声明见 [NoiseShader.LICENSE.txt](Assets/ThirdParty/Sapporo/NoiseShader.LICENSE.txt)。本改动没有增加外部材质、照片或包。

## 复现

在独立工作树运行，使用 NumPy 1.26.4 和 SciPy 1.13.1。脚本先读取本机测量表并核对面数，再生成数据。省略 Survey 参数时只重新生成数据。不访问网络。

```powershell
Set-Location -LiteralPath 'D:\Projects\赛马娘\Chukyo-Integrated-Source'
& D:\anaconda3\python.exe -B -X utf8 .\Tools\ChukyoHedges.py ..\Course-Test\Chukyo\Survey
```

在本机 Survey 上用双精度离线模拟细分得到 137808 面。各顶点平均法线与所属原生面法线的最小点积为 0.1163，均朝外。此结果用于排查朝内、翻折风险。运行时以单精度和实际裁切结果为准。重复生成后，数据文件的 SHA-256 为 `4d0766d50195e8937598d7e7d0c94d058c1606a64aa229039ced69610d7f4343`。

可沿用 `Tools/ChukyoPlans/Near` 中的 `near02-lodge`、`near06-leaves` 机位，分别检查整排轮廓和近处叶片。用 `near-hedge`、`near-lodge` 双向复核草坪侧及外墙侧的角色通行。

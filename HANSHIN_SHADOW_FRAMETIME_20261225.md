# 阪神影子闪烁与连续帧时间优化（2026-12-25）

## 当前状态
- 独立分支 feature/hanshin-shadow-frametime，基线 5cf7f75176a9727f362835bd003ffe77156d4095，原阪神建筑/草地无断面版完整保留。
- 新独立播放器 ../CourseViewer-Integrated-HanshinShadowFix/UmaViewer.exe 已构建（Unity 2022.3.62f3c1、URP14.0.12、DX11/DX12）；尚未切换用户常规入口，等待最后低干扰GPU回归。
- 仅改阪神真实地面阴影接收和自然层可见性/缓存、共享投影的诊断接口；不改原赛道几何、实体碰撞、跑步动作、天气/阴雨脸部、原赛道选择器。未推送，未改用户原配置、账号或原游戏音频资源，不安装第三方插件。

## 录像定位与根因
原始用户录屏11.53秒/30fps/2070×1582，只解码画面。原生相机UI为MSAA×8，实际当次日志DX11。帧92→93（3.07→3.10s）整片投影出现，96→97（3.20→3.23s）消失；246→247→248（8.20→8.23→8.27s）和274→275→276（9.13→9.17→9.20s）仅一帧不见，动画连续，静止相对稳定。
真实蒙皮mask、同一姿态和相机分别绘制旧接收片、仅容差深度、新草叶接影、关闭对照。旧ZTest Equal地面接收片与原地形具有不同顶点程序/深度量化，经相机运动整片三角深度不相等。初次真实GPU诊断(DX11、960×736、实际8×MSAA、各90帧)：阪神跑动13次、固定角色绕相机40次整影缺失；铺地0。正常深度比较与最小偏置偏置单独即全部恢复。修后0/270；札幌跑、环视、静止0/270，540帧mask始终非空。影子仍由实际蒙皮投影生成。以上是合并接收片范围筛除与植被缓存前的诊断构建，最终组合版本全套GPU回归待完成。

## 修复和优化
- HanshinContactShadow.shader：完全相等→实际地面三角的正常深度测试（LEqual）及小幅坡度/深度偏置；不写深度，鞋、栏杆等前景保持遮挡，真正投影不关闭不烘焙。仅诊断可恢复旧逻辑。
- HanshinNature.shader：真实草叶使用同一蒙皮mask和世界太阳投影，避免地面已暗但叶片不接影；保留原风、湿、雪及叶面材质。
- HanshinVenueFinish.cs：根据角色真实落脚位置，以保守AABB先筛除超出7m水平、.38m高度范围的整片无关接收网格；无角色时不提交额外接收面。共享投影仍逐帧生成。
- HanshinNature.cs：实际源面高度/3D距离及扩边视锥过滤；细草离面超过5.2m退中层，中草高过12m退原贴图。保持近处草和叶片的网格制造密度；稳定候选列表，位移约1.15m/角度约12°才重新规划；普通帧目标3ms预算（一次Mesh上传不可拆，可能超预算），细/中/植物未激活缓存上限20/28/12MiB，退出或F8释放；重用裁剪和几何缓冲。记录创建、复用、回收与CPU计时。无额外碰撞。
- 阪神座席LOD跳过重复无变化的renderer查询，0.75m内不反复更新原245m座席LOD，F8阶梯生命周期保持。

## GitHub参考（参考策略，不直接复制代码或引入不兼容依赖）
- [Unity Graphics 2022.3/staging ShadowCasterPass](https://github.com/Unity-Technologies/Graphics/blob/2022.3/staging/Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl)，[CopyDepthPass](https://github.com/Unity-Technologies/Graphics/blob/2022.3/staging/Packages/com.unity.render-pipelines.universal/Shaders/Utils/CopyDepthPass.hlsl)：查阅实际偏置和MSAA2/4/8深度处理；[Unity Companion License](https://github.com/Unity-Technologies/Graphics/blob/2022.3/staging/LICENSE.md)。借鉴稳定深度，不替换URP或原动画shadow pass。
- [Unity-Grass-Instancer](https://github.com/MangoButtermilch/Unity-Grass-Instancer) / [MIT许可](https://github.com/MangoButtermilch/Unity-Grass-Instancer/blob/main/LICENSE)：作者实测Unity2022.3/URP14.0.11；其说明示范分块和视锥，但完整项目依赖Terrain、compute实例化、禁用SRP Batcher，且本项目原资源为真实网格，因此参考空间过滤策略，不移植完整实现。（README及许可已核实；具体目录页面无法读取，未声称搬运源码。）
- [Unity官方MDI sample](https://github.com/Unity-Technologies/mdi-sample) / [Unity Companion License](https://github.com/Unity-Technologies/mdi-sample/blob/main/LICENSE.md)：核查共享索引/实例缓冲、compute过滤及间接多绘制例程；要求Unity6.7b/Vulkan UGK，与当前Unity2022.3/DX11/12不兼容，未采用。

## 可核实的真实帧时间（最终仍需控制干扰复测）
- 用户物理显示2560×1600，Windows逻辑1707×1067。原Config.AntiAliasing=3（UI×8），TargetFrameRate=60。UI只调用QualitySettings.antiAliasing，实际启动URP asset.msaaSampleCount=4。未改用户默认AA、60帧限制或桌面设置。QA临时强制真实4×、8×、2×后还原。
- 实际可见窗口连续游戏帧：相机endCameraRendering次数、Time.unscaledDeltaTime、FrameTimingManager CPU/GPU时长、NVIDIA-SMI整卡采样。无同步ReadPixels/手工Render计时。主测试2560×1600/60帧上限，每镜头4.5s；1%低为最慢1%平均帧时倒数。1440×810不限帧仅补充；隐藏窗口渲染0次的数据作废。
- 实际2.75m平台代表性同地材场景（用户截屏精确坐标未知）旧版4×静止、转镜头、沿平台行进均约60FPS，P99 16.76/16.78/16.81ms，未复现该机位持续低帧。不是对整个后场每个机位的保证。
- 实际4×/2560×1600旧→优化版，草地跟跑：59.49→59.99平均FPS，32.89→59.74 1%低，P99 20.678→16.723ms，GPU中位1.927→2.000ms，活跃最大三角473790→248145、分块84→46；草地绕相机59.84→60.00平均FPS，44.94→59.69 1%低，P99 17.010→16.703ms，GPU中位2.273→2.202ms，活跃最大三角468561→294087。2×跟跑1%低37.29→59.28，P99 24.028→16.834ms。
- 优化版测试时另一个游戏约20:51启动，专用显存4.19GiB，整卡约7/8GiB、77–78℃。8×末段57.58平均FPS、20.05 1%低、P99 34.37ms；与空闲基线不能严格比较，不能声称8×改善。保留干扰样本并等待同等空闲条件复测，不关闭其他游戏。NVIDIA-SMI是整卡使用，非本进程显存；当前4×跟跑/环视未激活自然缓存11.2/22.4MiB，Unity内部总分配约441MiB不是显存。4×Nature更新峰值11.017ms，受干扰8×44.21ms。
- 1440×810前一轮建筑对照为相同程序下 -hanshin-seams-baseline 禁用本轮闭合及近景植被，非旧二进制逐字节运行；上层初始落脚高度不同，不作严格同机位比较。主要在相同5cf地形比较旧/新阴影及植被。

## 证据和后续
../Hanshin-Shadow-QA/Original-Depth-Probe、Baseline-1440、Baseline-2560、Optimized-2560-background-game；同帧实机四宫格保存同目录。第一阶段540帧证明深度修复；最终组合播放器完成物理分辨率帧率采样。等待其他GPU负载结束后，做全量DX11/DX12、DXR/TAA、天气、原选择器和原有结构回归，再切换普通入口。旧玩家和原入口始终保留。

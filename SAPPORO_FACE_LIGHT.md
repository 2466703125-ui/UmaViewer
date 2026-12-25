# 札幌 / 阪神：阴雨雪天气的角色面部亮度

基线是合集提交 e0e194d4655ff544deb8730fc5d107865b344209。此功能修正第三人称模式中脸部比颈部和服装明显偏亮的问题，不替换原角色 shader 或灯光。原 `UmaContainerCharacter.UpdateFaceLightRuntime()` 的鼻部/面部阴影矩阵、表情和材质继续工作。

- 只选择当前角色 `M_Face` 上真实不透明 Face/ToonFace 皮肤子网格。排除眼睛、眉、睫毛、泪、嘴、腮红、透明和描边层。
- 通过单独的 URP RGB 乘色，在 opaque 和 Outline 完成之后、CameraOpaqueTexture 拷贝前调整皮肤。精确深度相等，保留原透明度、遮挡、贴图及表情。这使札幌与阪神原有天气合成仍可统一受光，也避免盖住透明刘海、眼部与雨雪颗粒。
- 实际混合后的天气向量决定亮度，真实日时段向量微调。正午晴、阴、雨、雪的线性 RGB 增益分别为 1、约 .82、.72、.785；低光时段额外适度压低（最多降低至 .65）。晴天不提交面部绘制，单独观赏或退出赛场完全不使用此通道。
- 由原来的 WeatherCoat 跟随角色选择和销毁；没有直接写共享材质、角色纹理或全局照明设置，也不读游戏资源或改变原资源加载逻辑。
- 改动已准备，**需要合集负责人实际编译并验证正式角色；本分支没有独立启动 Unity/GPU 或更改原合集安装**。若正式 face 材质深度不匹配，验证会明确失败，不以纯数值冒充画面修复。

## 现场验收
使用合集已具备本地资源、禁下载的 `-hanshin-merged-check -face-weather-check` 入口（其他原有参数保持），其原本的本地角色验证过程中额外输出以下同姿势、同机位、同曝光、同天气 A/B 图片：
- hanshin-rain-face-original-face / ambient-face
- hanshin-clear-face-original-face / ambient-face
- sapporo-rain-face-original-face / ambient-face
- sapporo-snow-face-original-face / ambient-face
- sapporo-clear-face-original-face / ambient-face

`[RunnerFaceCheck]` 输出 gain、slots、draws、faceRegion、darkened、brightened 与 outsideDelta。晴天 gain=1 且 draws=0，雨雪必须真正绘制且脸部投影区域出现至少 100 个显著变暗像素；查看正面截图确认脸不过暗、眼睛清晰、头发和衣服原样。也可正常进入任一赛场，切换「阴/雨/雪/晴」看脸部的连续改变后离开探索、换装复查。

若需微调：`SapporoRunnerFaceLight.WeatherGain` 是唯一用于脸部环境压光的系数，不改其他天气或角色材质。回退可逆转本次 Git 提交；旧播放器完全不受影响。

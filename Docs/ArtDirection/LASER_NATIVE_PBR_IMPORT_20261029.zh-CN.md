# English Strike｜写实科幻枪械 Unity 原生 PBR 导入（2026-10-29）

## 用户视觉目标

用户要求按此前认可的真实军事+科幻效果图继续开发真实安卓游戏，明确拒绝旧XR24积木枪/原Sentry方块机器人。不再将效果图、低模提交次数等同完成的游戏画面。

## 已有真实资产及最新可核实结果

- 作者：**Sotudios**，源 `FPS Weapons Pack v1.0.0` 的 `models/glb/laser.glb`。许可 **CC BY 4.0**，署名要求 `FPS Weapons Pack by Sotudios`，<https://sotudios.com/Assets/FPS-WeaponsPack/>、<https://creativecommons.org/licenses/by/4.0/>。模型不是本工程原创，正式游戏Credits仍必须保留署名。
- 源GLB：**8,000个真实三角面，6,846个顶点**，源尺寸 1.2×0.45948×0.13907 米（长轴是X），含两张2048×2048的KTX2压缩PBR纹理，源SHA-256 `7ff08e21a0af7c59b1b9c917d281a28bb88a57727336dd1a92fd014e8398d5d5`。
- **实际完成KTX2解码**：通过Khronos KTX Software v4.4.2及gltf-transform进行解压，得到可由常见PNG/JPG和Unity本地纹理导入工具读取的图像。
- **实际完成GLB → Unity OBJ源网格转换**：保留原始8,000个面/6,846个顶点、逐顶点UV与法线。独立从OBJ重新载入后与GLB数值比对：所有顶点坐标匹配、所有三角面索引一致、包围盒一致。
- **移动端第一版材质**：1024×1024 JPG基础色 `ES_Laser_BaseColor.jpg`，1024×1024 `ES_Laser_MetallicSmoothness.png`。金属度取glTF纹理B通道，光滑度A=255−roughness(G通道)；打包到Unity URP Lit的R/A通道。
- **明确的艺术处理差异**：原GLB的 `metallicFactor=0`，而Unity实验材质选择`_Metallic=1`乘B通道，目的是探索更符合写实机械的金属感。这不是“无损原样材质”。只有实际Unity渲染对比后才能决定是否保留这一风格化调整。**源GLB没有图片法线贴图**，仅保留网格顶点法线；不要宣称已引入枪械PBR normal map。
- 已在真实Chrome浏览器图形渲染验证原GLB，同时把它加入 <https://english-strike-model-preview.vercel.app/> 与Maul机器人切换预览，手机尺寸Chrome测试已正确加载两份GLB，未见控制台异常。**网页预览并非Unity游戏截图**。

## GitHub永久保存的转换后真实资产

不再仅依靠外部可过期链接。在本Draft PR的分支新增 `Assets/EnglishStrike/ArtSource/Combat/HighFidelityLaserNative/`：

- `ES_Laser_UnityNative_SourcePack.zip.part01` 至 `part06`，共6个二进制Git Blob，前5个180,000字节，最后54,921字节。
- 无损拼接后的原始ZIP：954,921字节，SHA256 `5e1f9f5253763067ea3601620f2a6c0633a1aa6eacd8ee76c79bb7e5955efeda`。
- ZIP内容与SHA256：
  - `ES_Laser_Rifle.obj` (985,461字节，8,000面)：`a8a3a6de694c6bbaa25984e5bc8e38c1eb6dd3e5de4a5456b3062094432bc0ad`
  - `ES_Laser_Rifle.mtl` (100字节)：`2d57b5bc74ac05c5a38b0afd4296950df34c1ccdd65a5815bf5630b2db18b3f6`
  - `ES_Laser_BaseColor.jpg` (325,953字节)：`125d77343e65b7c7c57dac4d47a68790b9efb99537954433fddf3ce18c87b128`
  - `ES_Laser_MetallicSmoothness.png` (362,081字节)：`2031ae03dea22bcce3e05b4fd64c56f0504324512c493eed63cb711273c3bf5a`
  - `LICENSE_CC_BY_4.0.txt` (282字节)：`d994f469a78d1cbb3ef57ddc0141d2c13d27506f38913fa85acf626fa60330d7`
- 真实分段及sha归档在 `ES_Laser_UnityNative.manifest.json`，不使用虚构图片或空白模型代替文件。

## Unity实际集成入口（源码已提交，尚待Unity执行）

1. 菜单：`English Strike > Art > Experimental > Prepare Native Laser PBR Rifle (Offline, No APK)`
   - 编辑器 `LaserNativeArtImporter.cs` 本地拼接Git跟踪的6个分段，SHA256检查完成前不写任何生成文件；校验ZIP固定的5份真实内容和作者署名；
   - 生成 `Assets/EnglishStrike/Generated/HighFidelityLaserNative/` 中可原生导入的OBJ、PNG/JPG、URP Lit材质与实验Prefab；按8,000面和UV有效性拒绝错误模型；
   - 无需GLB/KTX2导入包，无需额外下载、网络访问或Unity Cloud Build。生成目录不提交Git。
2. 菜单：`English Strike > Art > Experimental > Preview Native Laser on Selected Weapon (No APK)`
   - `LaserNativeVisualPreview.cs` 在已经生成的场景中**开发者选中现有Weapon且确认存在model/muzzle**后，才尝试把实验Prefab加载到原Weapon.model的子对象。
   - 原网格隐藏前必须检测8,000面/UV/URP材质。新增组件`ExperimentalVisualRestoreState`保存各旧Renderer的原始enabled状态，恢复时逐个复原；不能误将原本隐藏的灰盒也变成可见。
   - 只调整实验视觉物体局部绕Y轴90°和0.8缩放，目的是让原来长轴-X的枪管方向朝向现有+Z枪口；**此方向未Unity实测，需根据真实第一人称截图确认**。
   - **原Weapon.muzzle、枪口火焰、后坐力、开火、EnglishTarget、移动输入、音频、HUD、存档均保持在原场景中，不替换**；普通ProjectBuilder仍使用旧XR24，不会自动激活新模型。
   - `WuhanCombatSilhouettePass.RestoreImportedVisuals()`额外先恢复实验Laser，再还原原模型；恢复原有灰盒/可见网格不会丢失原启用状态。

## 检查边界

- 实际已做：转换文件、校验源ZIP、确认OBJ/GLB面和顶点一致、在GitHub存储二进制资产、检查C#调用链、提交EditMode测试定义 `LaserNativeArtImporterTests.cs`。
- **尚未做**：Unity C#真实编译、NUnit EditMode真实执行、Unity模型/材质实际导入、第一人称可见性/ADS/射击动画及真机性能。当前没有安装好的Unity Editor和可用的Unity Cloud额度，不应声称这些已完成。
- 原网页预览依然可以自由旋转，但为真实游戏效果图目标，还需要武汉场景引擎实拍、枪械动画与深度材质完善、机器人骨骼动画和Android性能测试。
- 保持Draft PR，不动main，不启动任何可能收费的Unity云构建、Muse、Codex生成。

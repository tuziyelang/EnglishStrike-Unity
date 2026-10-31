# 武汉老街店铺模块 rev6：真实PBR资产候选（2026-10-31）

**状态：候选，不是最终画质验收，不是Unity/安卓截图。** 本模块仍偏游戏风格化，缺少可核验的武汉实景测绘/摄影测量依据，不能作为黄鹤楼或整个武汉街区的完成证明。

## 真实来源与可回滚性

- 用户已有的私有 Higgsfield 3D Jutsu 场景 `English Strike - Wuhan Old Street Shopfront Module 20261030`，项目 `0450492e-98df-4a22-b3bf-aea8e65fd811`；基于 rev5 现有 25 个网格、16 种材质制作 **rev6**，未重建/删除原始建筑几何。
- rev6 Blender EEVEE 从原 `CAM_Main` 相机生成的实际渲染证据：`Docs/ArtDirection/RenderEvidence/ES_Wuhan_Shopfront_rev6_actual_Blender_20261031.jpg`。这不是Unity截图或AI概念图。
- 为已有 `MAT_Grey_Stone`、`MAT_Paving`、`MAT_Warm_Lime_Plaster`、`MAT_Aged_Wood` 四种材质生成并**实际打包进 .blend/.glb** 的512×512切线空间法线和粗糙度图；保留原256基础色贴图。GLB结构独立核查：12张PNG贴图（4 BaseColor + 4 Normal + 4 MetallicRoughness），4个法线贴图引用、4个粗糙度贴图引用，25个网格节点、16种材质。纹理不是照片级材质，细节为确定性程序生成。
- 源 GLB SHA256：`56667ea3f77f746517216713d37b336b792ac18798f2046eab81af528a568640`；原始 GLB 2,947,572字节，保留在上述 rev6 项目中。

## Unity原生可导入的真实源（无需GLB/KTX2插件）

- 本分支的 `Assets/EnglishStrike/ArtSource/WuhanArchitecture/ShopfrontRev6Native/` 内保存 **5份二进制ZIP片段**，依次180,000×4+109,563字节。完整ZIP 829,563字节，SHA256 `c775ef5ebe942d4793d8d5b4a50bcf388790fa55910759210fc4724e2881aedd`。
- ZIP含真正的 `ES_Wuhan_Shopfront.obj`、MTL、12张Unity用贴图（4×基础色JPG、4×切线法线JPG、4×URP R=metallic/A=smoothness PNG）、JSON清单和来源说明。源 glTF 金属/粗糙度通道已按GLTF→URP重新打包。纹理有压缩损失（法线图使用JPG），需在Unity核验伪影。
- 独立OBJ索引检查：**25组、28,102个顶点记录、25,214个UV记录、28,102个法线记录、13,794个三角面**，0个越界索引。Y-up米制包围盒：X -4.50~4.6595，Y 0~8.497，Z -3.2~4.8。已转换节点矩阵和UV-V方向；Unity内正反面/朝向仍需实际检查。
- 新的 `WuhanShopfrontRev6NativeImporter.cs` 仅在Unity编辑器**手动执行** `English Strike/Art/Experimental/Prepare Wuhan Shopfront Rev6 Native PBR (Offline)` 时，才验证ZIP哈希、解压到独立 `Generated/WuhanShopfrontRev6Native/`、配置URP Lit材质、导入OBJ并生成实验Prefab。默认场景/EnemyBrain/Weapon/EnglishTarget/碰撞器/导航/游戏逻辑不改。
- **安全策略**：哈希、数量、ZIP路径/解压大小检查先于写文件；模型导入时核对13,794个三角面及UV，映射材质失败时拒绝生成Prefab；实验资产仅供开发者检查，不自动启用。生成文件可以删掉，源文件不变。

## 可重复验证与尚未完成的闸口

- 本次在独立Python处理环境通过：完整ZIP CRC测试、SHA256、16个文件哈希、OBJ面数/UV/法线/材质组、全部面索引合法性；`tools/verify-wuhan-shopfront-native.py` 可离线复核。
- **未执行** Unity 6.3 Editor编译、NUnit EditMode、真实URP材质/贴图显示、Android APK、帧率/内存/DrawCall。C#源文件是候选导入入口，不能当成已成功导入。
- rev5与rev6真实Blender渲染已目视对比：主要是材质微表面细节升级，远景整体仍偏风格化、未达到用户认可的写实武汉效果图。不能将“4种PBR材质”夸大成“游戏画质达标”。
- 仍需：真正武汉街道立面与黄鹤楼实景辨识度、道路/店铺连续街区构建、近景高质量贴图与光照、Unity真实截图、机器人/无人机/枪械整体风格统一和安卓性能验证。

本轮**没有**触发 Muse、Codex、付费生成、Unity Cloud Build、APK构建或修改/合并main；PR保持Draft。资产原生源文件与渲染证据分开保存，方便回滚和审查。

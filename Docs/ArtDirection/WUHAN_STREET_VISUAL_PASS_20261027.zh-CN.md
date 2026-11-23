# English Strike｜武汉训练街景 + 黄鹤楼五层模型（场景生成器 v0.1）

日期：2026-10-27。基线：`feature/alpha-ui-visual-spec-20261027` / PR #13。

## 实际源码状态

**已提交的可执行 Unity Editor 美术生成代码**（不是游戏实机截图或已生成并提交的 .unity 场景）：

- `Assets/EnglishStrike/Editor/WuhanStreetVisualPass.cs` + `.meta`：`WuhanStreetVisualPass.BuildVisuals(Camera)`。
- `Assets/EnglishStrike/Editor/ProjectBuilder.cs`：`GenerateScene(NewSceneMode.Single)` 完成原场景/烘焙NavMesh/放置主角后，写场景前调用武汉视觉生成；`GenerateForTests()` 的 Additive 测试模式继续使用旧灰盒地图，以免改坏现有PlayMode测试。
- `Assets/EnglishStrike/Tests/EditMode/WuhanStreetVisualTests.cs` + `.meta`：资源脚本GUID和入口签名测试代码，**尚未执行**。

### 视觉层包含

1. **训练场路面**：程序化细颗粒沥青、中央分道线、路沿与铺装人行道、井盖；零碰撞体。
2. **武汉街区临街立面**：浅色灰泥/红褐砖商铺、深色玻璃、雨棚、窗框、门头与檐口。替换的是玩家的“视觉观感”，原灰盒碰撞墙、NavMesh不删除。
3. **城市背景**：建筑群、窗面和楼顶檐口，位于可射击训练场边界外，形成武汉城市场景尺度。
4. **绿化与蛇山方向远景**：非交互树冠/灯杆、地形轮廓占位；不将该部分标记为真实 DEM。
5. **黄鹤楼五层楼体**：五层不同宽度的基座/立柱/回廊/窗格 + 自建曲面飞檐网格、金色屋面与独立深色背面。近似高度约 51 米，远处作为地标；**尚不是照片级或测绘级重建**。
6. **机器人细节**：在现有 Sentry/Drone 的 `EnemyBrain.visual` 子节点下添加可见胸甲、护肩、机械护腿、眼灯、无人机机翼等非碰撞部件；不改变 `EnemyBrain`、`EnglishTarget` 和机器人 NavMesh。
7. **第一人称 XR24 外观**：向现有 `Weapon.model` 添加机匣侧板、瞄具框、导轨、弹匣侧面和散热片；不移动 `Weapon.muzzle`、不增加射击遮挡碰撞体，保持换弹/瞄准逻辑。
8. **材质**：Unity 编辑器运行时创建并持久化 URP Lit PBR 参数、瓷瓦/沥青/砖/石材的简单程序化平铺纹理，生成至 `Assets/EnglishStrike/Generated/WuhanLookDev/`。此目录不在PR里预生成，因为当前没有运行 Unity Editor。

建筑参考来自武昌区文旅局对黄鹤楼的五层描述和现实照片；比例仅用于远景辨识，不应将屋顶曲面当作#10/#11既有 V7 屋檐的验收替身。

## 获取场景的准确方式（暂未执行）

- 若尚无 `Assets/EnglishStrike/Generated/CombatLab.unity`，在 Unity 6000.3.22f1 内通过菜单 `English Strike → 1. Generate Milestone A Scene`；正常场景生成会自动叠加武汉视觉层。
- 若已有该场景，菜单 `English Strike → Art → Apply Wuhan Street + Huanghelou Visual Pass` 会将视觉层更新到当前源工程内的 CombatLab 场景，并保存（注意事先保存手头编辑内容）。
- 视觉层根节点：`WUHAN_STREET_ALPHA_VISUAL_PASS`。**恢复旧画面必须用** `English Strike → Art → Remove Wuhan Visual Pass (Restore Graybox)`；它先恢复被隐藏的旧灰盒 MeshRenderer、旧灯光，再删除新增视觉根节点和机器人/武器的可见外观装饰。**只手动删根节点不能恢复原 Renderer 状态。** 完全保留旧碰撞/机器人/导航数据。
- Cloud Build 的首次缺失场景生成路径可能会调用普通场景生成器并包含该视觉层；**本轮没有触发任何云构建或实际场景生成**。

## 当前技术界限与可验证项

- 当前远景建筑、树叶、屋面纹理属于**代码生成占位资产**，未接入 #8/#10/#11 美术分支的数据；避免将不同版本屋檐候选包未经筛选地混合。
- 屋面曲面网格带独立正面/背面法线和材质，创建可保存的 Mesh .asset；但仍需Unity导入渲染检查其朝向、阴影与绘制批次。
- 程序化街区包含较多静态 MeshRenderer，虽已标记静态以供批处理，但手机实际 FPS、内存及包体大小未知。
- 扩大玩家相机远裁剪距离至 190，使远景塔楼理论上进入视锥；实景能否清晰可见需Unity场景摄像机验收。
- 机器人和枪械仅增加透明渲染之外的非碰撞网格装饰，暂不能等同于用户认可的高精度机器人/枪械资产；需要 Unity 检查武器视锥、角色动画/枪口火焰、安卓材质表现。
- 未改 `GameSession`、`FpsMotor`、`InputRouter`、`TouchControls`、`ListeningCombatModel`、`ListeningCombatDirector` 的核心逻辑，未改 main。
- **尚未执行**：Unity C# 编译、EditMode、PlayMode、场景真正打开/渲染、Material导入、NavMesh/遮挡/触控/画质验证、真实APK、安卓真机。
- **后续美术差距**：根据已通过的12屏概念图，还需要高质量写实建筑网格与PBR纹理、黄鹤楼完整多角度模型、机器人与武器模型，以及真正的蛇山地形数据和晴/暮光设置。

## 与原美术分支的关系

- #8 `feature/art-direction-catalog-20261019`：独立风格源资料、低保真地图/参考模型；不得直接当写实成果。
- #10 `feature/huanghelou-unity-prep-20261021`：局部屋顶 ZIP 拆分包。
- #11 `feature/huanghelou-unity-review-20261021`：独立的屋檐网格数据和 PBR 材质检视工具。
- 本视觉层侧重**先生成可用的街区+完整5层远景体量**，后续在Unity里择一整合真正细节屋檐，再替换当前原型屋顶。暂不 merge #10/#11。

## 下一步

1. 基于已添加的机器人/枪械细节层，继续替换更高质量的实际3D模型和动画，保留碰撞与枪口绑定。
2. 提升临街门头、交通元素、窗户材质与真实武汉色调，降低程序化重复感。
3. 所有主要画面完成后，经用户同意再批量跑 Unity、EditMode/PlayMode 和安卓APK；禁止默默用掉付费额度。

## 2026-10-28 第二次美术迭代（已提交代码，未实际生成场景）

本次具体解决了上一版“灰盒训练馆仍露在武汉街区里”的问题，同时提高地形和地标的几何表现：

- **旧灰盒遮挡修正**：`WuhanStreetVisualPass.SetLegacyVisualsVisible(false)` 只把原 `GRAYBOX_A_NotFinalArt` 下的地面、墙面、横梁等 `MeshRenderer.enabled` 关闭；训练用的掩体、箱体、桶继续显示；**Collider / NavMeshAgent / Health / EnglishTarget 无修改**。新增的 `RemoveVisuals()` / 编辑器恢复菜单可以把原渲染开关恢复。
- **室外灯光**：旧 `KeyLight` / `CeilingLight` 临时 `enabled=false`；新街景根节点下增加一个暖色方向光 `Wuhan_Outdoor_Afternoon_Sun`。卸载视觉层时恢复老灯，不修改灯光资源，也不引入多个实时阴影太阳。
- **蛇山远景**：新增 `WuhanStreetPolish.BuildHillMesh` 的连续曲面网格，替代9块远景山体盒子的可见 Renderer；网格用持久化 Mesh .asset，配合固定种子的圆形远景植被。
- **树木**：将原方块树冠的 Renderer 隐藏，改为多团球形树冠，以减少盒子绿化感。树干与街灯保留。
- **街道**：新增斑马线、路侧反光桩、花坛及绿化，全部是非碰撞外观层；不得视作可行走/过马路路线的物理完善。
- **黄鹤楼檐下细节**：每一层增加合并网格的斗拱装饰和金色屋脊细节。斗拱 `BoxMeshBatch` 每层生成单个 Mesh，而非数十个独立 GameObject Renderer，便于后续安卓绘制调用优化。
- **新增代码**：`Assets/EnglishStrike/Editor/WuhanStreetPolish.cs` + `.meta`；`Assets/EnglishStrike/Tests/EditMode/WuhanStreetPolishTests.cs` + `.meta`。
- **新增待运行测试**：蛇山曲面顶点和索引有效性、斗拱面法线与三角绕序一致性、禁用灰盒渲染仍保留 Collider、脚本 GUID 有效性。

**仍然不等于完成写实3D**：城市招牌为几何概念占位，楼体与黄鹤楼几何缺少实测尺度/PBR实拍贴图；场景 Render Pipeline、Android 的实际显示、批处理是否有效、帧率和渲染问题全部待真实 Unity 运行验证；不把任何新生成效果图伪装为引擎截图。

### 操作顺序（手动Unity；尚未执行）

1. 项目需要先由正常 BuildScene 生成 `CombatLab.unity`，或在已存在场景用 `English Strike → Art → Apply Wuhan Street + Huanghelou Visual Pass` 重新生成视觉层。
2. **要回滚**，用 `English Strike → Art → Remove Wuhan Visual Pass (Restore Graybox)`，而不是直接删除 `WUHAN_STREET_ALPHA_VISUAL_PASS` 根节点。
3. 检查同一机器人仍有 `EnglishTarget`，枪口挂点没变化，NavMesh 原始数据存在。场景 Renderer 层与场景烘焙 Collider 必须分别核对。


## 2026-10-28 第三轮：街区细节 + 摄影PBR资源实际接入

### 真实提交内容

1. **建筑细节模块**：`Assets/EnglishStrike/Editor/WuhanFacadeDetailPass.cs` + .meta；
   - 基于现有8×2组沿街店面，创建更多有辨识度的店门、窗格、卷帘/百叶、檐线、空调外机和部分露台；
   - 基于现有10×2组远景建筑，添加女儿墙、屋顶储水/机电箱；
   - `WuhanStreetPolish.BoxMeshBatch` 将每一栋的相似材质装饰合成少量 Mesh .asset，且新对象不带Collider；
   - 已在 `WuhanStreetVisualPass.BuildVisuals` 的场景链中挂接，非单纯未调用的代码。
2. **真实摄影衍生资源复用**：从仓库原 `feature/huanghelou-unity-review-20261021`（PR #11）逐Blob复用**9张**512×512纹理到 `Assets/EnglishStrike/ArtSource/WuhanRoofPBR/`，含 `glaze/timber/lacquer` 各自 BaseColor、Normal、MetallicSmoothness。Git对象二进制原样复制，不修改来源；另提交9个 `.png.meta` 与2个目录元数据，纹理类型明确：颜色sRGB、法线NormalMap/线性、金属度遮罩线性，带mipmap。总计约2.5MB原始PNG文件；**不等于实机显存占用**。
3. **材质真正绑定**：`WuhanStreetVisualPass.ApplyRoofPhotoPbr` 将三组纹理绑定至原五层地标原型的琉璃金瓦、深色木制檐下和红漆立柱；使用URP Lit的 `_BaseMap`、`_BumpMap`、`_MetallicGlossMap`。着色器变体采用URP实际使用的 `_METALLICSPECGLOSSMAP` 和 `_NORMALMAP`；原Built-in Standard后备才使用 `_METALLICGLOSSMAP`。如果导入失败，记录警告并保留原有程序化纹理，避免整个场景因缺贴图不可用。
4. **待执行验证**：`WuhanFacadeDetailPassTests.cs` 检查批量网格索引/脚本导入；`WuhanPhotoPbrImportTests.cs` 检查9张纹理的颜色空间、法线类型、mipmap及Unity URP材质关键词。

### 重要边界：不能误报实景还原

- 这九张纹理是原V7 CC0 ambientCG `RoofingTiles005` / `Wood039` 的艺术变色版，**不是现场采集的黄鹤楼表面**；保留 `Docs/ArtDirection/WuhanSouthGate/UnityReview/RoofBayV7/` 原来源与SHA-256清单。
- **没有混入原 #11 的几何模型**，因为它只是独立屋檐且坐标系/LOD/位置尚需审查。仅复用已经明确来源和转换通道的纹理。
- 贴图和新窗框可以改善单调感，但**当前仍是程序化几何原型**，距离用户认可的真实武汉摄影级场景仍有显著距离；需要多视角真实参照建立更精确的黄鹤楼建筑形态、独立机器人/枪械高质量模型与可交互的真实场景。
- 当前这批材质和新增装饰**没有 Unity Editor 实际导入、场景生成、画面截图、运行测试、APK与手机验证**。不能把新增EditMode测试的存在当作已通过；尚未运行付费云作业。

## 2026-10-28 第四轮：屋面轮廓和战斗模型（源码已提交；Unity未运行）

### 黄鹤楼五层屋面

新增 `Assets/EnglishStrike/Editor/WuhanRoofSilhouettePass.cs` + `.meta`，由 `WuhanStreetVisualPass.BuildVisuals` 自动调用，在原有五层塔楼每一层的 `Wuhan_Roof_Silhouette_Detail` 子节点下添加：

- 根据 `CreateCurvedEaves` 原有尺寸计算的弯曲瓦脊：每面17条，共68条/层，每条18段横截网格；**一层合并为一个 MeshRenderer**。
- 四条贴合屋角的隆起脊线：每层在同一个网格里生成4条曲面管状屋脊，另用一个 MeshRenderer；相机能否看到细节仍须在Unity实际检查。
- 每层两个保存至 `Assets/EnglishStrike/Generated/WuhanLookDev/` 的共享、持久化 `.asset` 网格。自动重新生成时采用 `EditorUtility.CopySerialized` 更新已有网格，避免反复创建资产/变化GUID。
- 不改变塔楼坐标、不添加Collider、不替换/覆盖来源V7独立局部屋檐；目前屋脊属于**造型研究**，并非照片级写实建筑或黄鹤楼现状测绘。

### 机器人、无人机与XR24第一人称枪

新增 `Assets/EnglishStrike/Editor/WuhanCombatSilhouettePass.cs` + `.meta`，为现有 `EnemyBrain.visual` 和 `Weapon.model` 添加 `Wuhan_Bevelled_Combat_Shell`：

- 用 `BeveledBlock` 八角截面体块取代简单锐角方盒造型的部分表面，机械胸甲、头盔、肩甲、膝盖、腿甲、无人机机背与翼片、XR24机匣和前护木等；复用现有战术金属、灰石、红色眼灯材质。
- 仅增加已有模型骨架下的 **MeshRenderer/MeshFilter**；枪口、开火角度、武器弹药、敌人移动/听力目标判定、NavMesh和碰撞体没有新增或挪动。
- 同一种部件尺寸和切角宽度用确定性路径缓存单个Mesh资源，供多个机器人共享，避免每个敌人都复制同样几何资产。
- `WuhanStreetVisualPass.RemoveVisuals` 更新为能同时删除原旧装饰和切角外壳；原有实体碰撞与输入系统保留。
- 这些仍是**程序生成硬表面原型**，不是精修雕刻模型、骨骼动画或高质量枪械原画模型。

### 新增待执行测试

- `WuhanRoofSilhouetteTests.cs`：瓦脊/角脊网格顶点数、索引、尺寸、屋角起翘、脚本GUID。
- `WuhanCombatSilhouetteTests.cs`：倒角装甲网格的三角面朝向、顶底盖、有效尺寸、脚本GUID。
- 以上仅**提交了NUnit测试代码**；没有实际Unity EditMode、PlayMode、Android编译、渲染或游戏截图。不能将静态代码检查写为引擎测试通过。

### 当前待解决的视觉验收问题

1. 在真实Unity摄像机下检查五层屋顶局部是否发生穿插、贴图拉伸、背面消失、法线反向、黄鹤楼是否被城市前景遮挡。
2. 在真实手机横屏视角检查HUD与新武器模型是否遮挡准星；确认机器人装甲随 `EnemyBrain.visual` 更新且没有破坏射击碰撞。
3. 进行真实武汉建筑的多视角细化与材质归一化，再将既有V7屋檐研究件择优应用为精模资产，不能直接堆叠模块冒充整栋建筑。
4. 如需使用 Unity Cloud Build 进行后续真实APK验证，仍须用户单独批准；本轮没有触发付费作业。

## 2026-10-28 第五轮：Git追踪的真实OBJ机器人资源与听力界面兼容修复

相对于前四轮仅在 Unity Editor 运行后才能生成的机器人切角外壳，本次实际向 Git 仓库写入可直接导入标准OBJ的硬表面机器人源网格：

- `Assets/EnglishStrike/ArtSource/Combat/ES_Sentry_A1.obj` + `.obj.meta`：**真实ASCII三维模型数据**，54个语义物件、1,402个顶点、2,328个有效三角面，包含头盔、胸甲、动力舱、手臂关节、腿部连杆、足部、背包与信号灯，单位米、+Y为上、+Z为正面。
- `ES_Sentry_A1.mtl` + `.mtl.meta`：6组可区分材料。此文件是本项目此次原创的非扫描原型，不是高精度商业模型、摄影级3D雕刻或真实厂商授权模型；没有贴图UV、骨骼、独立碰撞、蒙皮和动画。
- 第一次写入OBJ时，16组圆柱/连杆网格的400个顶点带无效坐标；**已在同一分支后续提交修复**，并清掉108个零面积三角形。最后从Git远端重新解析实际OBJ：1,402个顶点均是有限值、2,328个三角形索引有效，零面积三角形为0。
- `Assets/EnglishStrike/Editor/WuhanCombatSilhouettePass.cs`：创建场景时，**只给Sentry机器人**优先尝试 `AssetDatabase.LoadAssetAtPath<GameObject>` 导入OBJ，再用 `PrefabUtility.InstantiatePrefab` 放在现有 `EnemyBrain.visual`。材质从源 MTL 名/部件名称映射到URP本项目材质。若导入缺失或无法实例化，保留上一轮可生成切角外壳作为视觉后备。
- 新 OBJ 显示时，仅隐藏既有低保真 `MeshRenderer`。**不禁用原Collider、不移动 `EnemyBrain.muzzle`、不更改 `EnglishTarget`/ListeningCombatModel的答题语义**。手动还原视觉层时恢复旧渲染、删除OBJ实例，和原训练场灰盒回退菜单协调。
- `Assets/EnglishStrike/Runtime/EnglishTarget.cs`：兼容性修复。之前 `SetSolved(false)` 无条件显示全部原始机器人 Renderer，使新的OBJ外观被旧方块穿透。现在在首次 Bind 时保存原始 Renderer/Collider启用状态，每轮重新出题时只恢复原本启用的网格/碰撞；不触碰 XP、语音、射击判定与错题记录。
- 新增 `SentryA1ModelImportTests.cs` 和 `EnglishTargetVisibilityTests.cs` + 对应 .meta：计划在 Unity EditMode 检查 OBJ 导入后顶点坐标、三角形、Collider，以及下一轮仍隐藏旧方块的行为。**测试只提交，未运行。**

### 当前完成证明与剩余差距

- **已实证**：GitHub实际存在可导入的OBJ/MTL源文本与 `.meta`；对远端OBJ进行独立三维顶点、三角形、几何零面积检查通过，确认不只是截图、提示词或者缺少源文件的生成器。
- **尚未实证**：Unity 6000.3.22f1 的 ModelImporter 能否按预期绑定 `.mtl` 子材质、Prefabs实例化和VR视角显示、机器人关节摆动/碰撞一致性、安卓性能、真实阴影和光照。尤其当前源模型**无骨骼动画**，不应宣称已达到用户同意的照片级机器人效果。
- **后续**：若导入成功，再将无人机与XR24的高质量原生网格源文件按同一流程逐个替换，避免只靠程序化方盒；最后才能共同执行Unity/安卓画面验收。

## 2026-10-28 第六轮：独立无人机与第一人称XR24模型入库

用户已确认继续视觉优先路线。本轮完成**两份Git追踪的实际三维 OBJ 资源**，不再只留Editor运行后才产生的资产：

- `Assets/EnglishStrike/ArtSource/Combat/ES_Drone_A1.obj` + `ES_Drone_A1.mtl` +各自 `.meta`：原创四旋翼科幻无人机（39个OBJ物件、1248个顶点、2356有效三角形），含中央机身、光学传感器、四个电机、旋翼保护环、桨叶和起落架。模型坐标单位米，根与现有 `Drone EnemyBrain.visual` 对齐（机身中心约1.9米）。**无旋翼动画和真实螺旋桨物理**。
- `Assets/EnglishStrike/ArtSource/Combat/ES_XR24_A1.obj` + `ES_XR24_A1.mtl` +各自 `.meta`：原创第一人称XR24科幻枪械外观（32个OBJ物件、552顶点、976有效三角形），含枪身、枪管、战术导轨、瞄具、弹匣、能量线和散热片。仅为静态网格，原 `Weapon` 控制射击/换弹/动画。
- 远端Git逐个解析两份OBJ并检查：顶点全部有限，面索引合法，零面积三角形0；对应包围尺寸分别约1.45m×0.58m×1.37m（无人机含旋翼）以及0.24m×0.55m×0.96m（枪）。这是OBJ文本检查，**不是Unity导入验证**。

### 实际Unity接入

- 更新 `Assets/EnglishStrike/Editor/WuhanCombatSilhouettePass.cs`：在现有 `EnemyBrain.visual`（无人机）和 `Weapon.model`（XR24）下面实例化对应的Git源OBJ，不建立新输入/AI/武器对象；仅禁用旧低精度 MeshRenderer 及占位装甲的显示。原 `Collider`、AI、`Weapon.muzzle`、枪口火焰粒子对象、HUD和英语判题不动。
- 只有 `AssetDatabase.LoadAssetAtPath<GameObject>` 实际返回模型、实例化有至少一个 `MeshRenderer` 时才使用新模型，否则保留现有切角装甲生成器作为后备。
- 清除任何由模型导入意外带来的 `Collider`，避免新增不可见碰撞导致听音目标射击失败；正确命中仍来自ProjectBuilder原来的碰撞体。
- XR24 OBJ 视觉子模型向本地Z后移0.08m，使素材枪管最前端接近既有功能性 `Weapon.muzzle`，但**不移动枪口坐标或射击方向**。此偏移尚未经过FPS视角确认。
- 回滚入口现在调用 `WuhanCombatSilhouettePass.RestoreImportedVisuals`，恢复地面机器人、无人机与枪械被隐藏的源 MeshRenderer，并删除新OBJ节点，然后沿原流程清理装饰。旧 `main`、原本的碰撞逻辑和场景保持可恢复。
- 新增 `Assets/EnglishStrike/Tests/EditMode/DroneAndXR24ModelImportTests.cs` + `.meta`，在未来Unity Test Runner中检查模型真实导入、几何合法性、无替换Collider、资源GUID与生成器路由。**测试目前只是存在，还没执行。**

### 实际质量边界

这两份OBJ是原创低/中面数硬表面**静态美术原型**，仅有MTL颜色分组和几何，暂无UV贴图、动画蒙皮或高分辨率PBR纹理。导入Unity后的材质正确性、阴影、第一人称枪口位置、四旋翼表现和Android帧率都未知。**不能用OBJ文本合法性代替引擎运行和视觉验收**，也不能声称已经达到用户认可的真实武汉游戏效果图。


### 第六轮模型修复记录：网格法线与导入后备

- 第一次提交 Drone/XR24 原生OBJ后，对三角面的向外朝向做进一步数学审计，发现部分壳体、旋翼圈和枪身存在背面绕序问题；同一独立美术分支的后续提交已经逐面修正（Drone翻转1764面、XR24翻转784面）。
- 从 GitHub **重新读取最终版本**进行解析：`ES_Drone_A1.obj`：1248顶点、2356三角面、39组；`ES_XR24_A1.obj`：552顶点、976三角面、32组。两份均无NaN/Inf顶点、无超范围索引、无零面积三角形，面朝向相对于局部几何中心/旋翼环中线的判定未发现剩余反向面。
- 统一了Sentry/Drone/XR24的 `TryReplaceSourceVisual` 加载路径，使新增 Collider 检查、层级/材料映射、失败后备对三类模型采用同一套逻辑。
- 对 OBJ 导入器漏掉MTL材质槽的情况，最少补一个URP材质槽，避免模型几何存在但纯白/不可见。
- 新增 `DroneAndXR24ModelImportTests.cs` + `.meta`；将未来Unity运行后的真实Mesh有效性、GUID以及无额外Collider列为明确验收项。
- 枪械可见网格在 `Weapon.model` 下向后8厘米，**只影响模型显示**，枪口 `Weapon.muzzle`、枪口火焰挂点和弹道逻辑保持原状。
- **不能替代Unity渲染**：这里的面朝向是OBJ原始面坐标的静态计算，未运行 Unity ModelImporter，也没有实机性能、实际材质、动画或射击演示结果。

## 2026-10-28 第七轮：完整五层黄鹤楼A2 OBJ源文件入库

本轮由“Unity Editor运行后才生成楼体”进一步推进到GitHub存储的可独立导入 `Wavefront OBJ + MTL` 完整五层建筑几何：

### 原始文件与出处

- `Assets/EnglishStrike/ArtSource/WuhanArchitecture/ES_Huanghelou_A2.obj`（Git Blob `ad4fc1f19a68bf1a612b6966dfdfd810ca184fbc`，2,299,116字节）+ `.obj.meta`。
- `ES_Huanghelou_A2.mtl` + `.mtl.meta`：8组原型材质，分别用于石台基、红漆柱、深色木构、金色琉璃瓦、镀金饰件、玻璃、匾额基板和红灯笼。
- **按公开官方数据约束**：武汉市政府黄鹤楼介绍：总高约51.4米、底层边宽30米、顶层边宽18米；湖北省外办资料：外观5层、72根承重柱、60处向上起翘的屋角。来源：`https://english.wuhan.gov.cn/travel/tourist4attractions4an4incomplete4list/202110/t20211026_1819226.shtml` 和 `https://webadmin.fohb.gov.cn/info/2024-06/20240615211000_5261.html`。
- 原创非测绘性外观研究模型：五层逐级缩小的楼体、每层12处檐尖抬升、弯曲金瓦屋面、水平瓦脊、回廊栏杆、红色立柱、木造梁枋、窗格、石台基、入口台阶、屋顶宝顶、匾额基板及灯笼，建模单位为米，Y向上，正前方为Z负方向。**匾额尚没有已核实字形纹理**，不是完整旅游景点可漫游模型。
- 源模型提交前的程序几何检查：`35,048`顶点、`17,524`三角面、`69`组模型对象，未生成NaN/无效数值或零面积三角形；世界边界约 X[-18.5,18.5]、Z[-19.15,18.5]、Y[0,51.4]。远端Git树再次确认OBJ Blob存在且大小一致。此处的几何检查发生在脚本生成与提交时，**未运行Unity ModelImporter**。
- 外观尺寸借鉴官方文本，细节和每个屋角的形状仍由程序设计近似，**不声称是黄鹤楼测绘级/摄影测量级精模**；摄影衍生的9张PBR纹理仍来自原V7源资源，并非黄鹤楼现场真实瓦片纹理。

### 接入、后备与性能

- 新增 `Assets/EnglishStrike/Editor/WuhanHuanghelouModelPass.cs` + `.meta`，`WuhanStreetVisualPass.BuildVisuals` 在原有五层生成器及屋脊细节生成完毕后优先载入A2 OBJ，按源MTL名/对象名绑定现有 `WuhanLookDev` URP材质（瓦/木/红漆可继续使用此前摄影衍生PBR）。导入材质映射发生于场景生成时，未提前声称已显示成功。
- 成功导入且合计超过10,000个实际三角面时，关闭旧黄鹤楼旧版 `MeshRenderer`，防止两套建筑重影/重复绘制；旧版模型保留在Hierarchy以备回退。
- 缺文件、Unity导入无渲染器或三角面不足时会删除不完整导入实例并显示旧版塔楼；清除新几何的任何额外Collider，不改变场景NavMesh、射击目标、触控、游戏存档、黄鹤楼所处位置。
- 导入建筑按静态场景对象标记，便于安卓后续批处理；但**没有测量实际DrawCall、内存、帧率**。OBJ自身约2.3MB，不是Android最终压缩包大小或显存占用。
- 原视觉根节点 `WUHAN_STREET_ALPHA_VISUAL_PASS` 的一键移除仍可以删除整个新地标，并恢复旧灰盒；独立 `WuhanHuanghelouModelPass.Restore(tower)` 可以恢复旧塔楼的MeshRenderer。
- 新增 `Assets/EnglishStrike/Tests/EditMode/HuanghelouA2ModelImportTests.cs` + `.meta`，待Unity运行时检查模型真实导入、至少16k三角面、51.4m高度、无Collider及回退功能；这些都是**待执行测试**。

### 当前真实阻碍

- GitHub内容API对本2.3MB源文件的正文检索没有返回文本，但Git Blob SHA和字节大小已通过远端树确认。程序生成时的结构检测与真实Unity导入需要区分，不将远端大小确认误当Unity编译通过。
- 完整塔楼不等于已完成“武汉写真级”画质：离用户认可效果图仍缺真实摄影纹理、精雕窗花/瓦作、地形真实DEM和周边建筑的高度还原。当前以可以独立导入替换的**真实源网格**为阶段成果。
- 没有使用Unity Editor、没有播放动画、没有触发Unity Cloud/付费构建；下一步仍需在用户允许后统一通过Unity和Android验证。


## 2026-10-28 第八轮：Unity 场景可视化可靠性与武汉户外光影

本轮没有宣称场景真实运行或新3D截图；重点是修复整套“武汉场景 + A2 黄鹤楼”导入后的可见性、比例和环境光状态风险。

### 1. A2 黄鹤楼的事务式导入

- `WuhanHuanghelouModelPass.ValidateSource` 新增场景比例与完整性校验：真实三角面不少于10,000，建筑高度必须处在49–53米内；使用变换后的 Mesh.Bounds 而非遍历源OBJ文本，以便在Unity真实ModelImporter结果上发现“厘米误当米”等比例错误。
- `Apply` 将替换用的全部 `MeshRenderer.sharedMaterials` **先规划并校验成功**，再关闭旧塔楼；实例化或材质挂接异常时删除部分导入实例，恢复旧塔楼的可见渲染器。新建筑仍不添加碰撞体或改变场景AI/英语射击。
- `ClassifyMaterial` 根据OBJ的Mtl名及模型部件名进行兜底：金瓦/翘脊/宝顶、木檐、红漆柱/窗框/灯笼、玻璃回廊、匾额基板、石质地台分别映射到已有Unity URP材质。只用分类并不等同导入器真实保留物件/材质命名，因此仍需Unity检查。
- `HuanghelouA2ModelImportTests` 增加错误模型自动拒绝、无材质资源依赖的部件材质归类测试；尚未执行。

### 2. 可恢复的户外武汉天空/远景层次

- 新增运行时序列化组件 `Assets/EnglishStrike/Runtime/WuhanVisualEnvironmentState.cs` + .meta，**在Editor场景生成时**保存旧相机ClearFlags、背景色、远裁剪距离，旧天空材质、太阳、环境色和雾效参数；移除或重新生成武汉视觉层时准确恢复之前的值。
- `WuhanStreetVisualPass` 新增 `Sky_WuhanAfternoon.mat` 的场景生成逻辑：优先Unity原生Procedural Skybox；若未找到Skybox Shader，仅使用浅蓝户外相机ClearColor作为后备。已存在时不会重复创建材质资产。
- 暖色方向光与更明亮的 Trilight 环境光协调，添加低密度 ExponentialSquared 距离雾（0.0033），以减轻场景仅有简陋平面城市剪影的强烈分层感。**这些设置尚未在Unity/Android实测，不能声称实际光影达到照片级。**
- `WuhanStreetVisualPass.RemoveVisuals` 在删除视觉根节点前调用 `WuhanVisualEnvironmentState.Restore`；对重复点击生成或移除、恢复旧灯光有明确链路。
- 新增 `WuhanVisualEnvironmentTests.cs` + .meta，包括重复Apply不会覆盖原状态、原相机与 RenderSettings 环境恢复、无Camera时不污染场景；同样是**待运行的EditMode测试定义**。

### 后续真实验收点

1. Unity 6000.3.22f1：C#全工程编译、相关EditMode测试真实运行、A2OBJ ModelImporter的层级/材质、安卓URP Shader和天空渲染。
2. 从玩家起点 z=-16 朝 +Z 拍摄真实Unity截图，核查黄鹤楼位于z≈84是否能在画面中清楚看到、街道遮挡、远裁剪距离190、雾效效果和夕阳色调。
3. 确认A2建筑实际渲染高度51.4米以及默认材质名缺失时的后备映射，防止整栋变成白/灰。
4. 确认“Remove Wuhan Visual Pass”将相机/天空/雾效/太阳/旧灰盒与枪械机器人原状态一起恢复；确保不触发付费Unity云构建。

本轮全为GitHub实际源码、编辑器生成能力和测试代码更新。**没有Unity运行、没有新安卓APK、没有引擎渲染截图，也没有消耗云构建额度**。

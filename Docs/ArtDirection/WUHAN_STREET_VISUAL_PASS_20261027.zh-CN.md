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
- 视觉层根节点：`WUHAN_STREET_ALPHA_VISUAL_PASS`。完整可逆：只移除此节点，即可退回原训练灰盒；不会移除旧碰撞/机器人。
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

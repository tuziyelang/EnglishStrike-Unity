# 不用 Unity 云额度，在安卓手机上检查 English Strike 的真实 OBJ 3D 模型

本功能在 2026-10-28 加入 `feature/wuhan-street-tower-visual-20261027`（Draft PR #14）。核心文件：
`tools/offline-obj-viewer.html`。

## 能做到什么

这个页面是**没有外部依赖的 WebGL2 本地模型查看器**，可以在支持WebGL2的安卓 Chrome 等浏览器中，读取你手里的 `.obj` 和 `.mtl` 文件：单指旋转、双指缩放，切换已经加载的模型，显示三角面数量、模型原始坐标跨度和跳过的异常面数。

- **真实输入**：当前GitHub仓库四个独立OBJ模型，而非AI概念图：
  - `Assets/EnglishStrike/ArtSource/WuhanArchitecture/ES_Huanghelou_A2.obj`（黄鹤楼五层建筑）；
  - `Assets/EnglishStrike/ArtSource/Combat/ES_Sentry_A1.obj`（步兵机器人）；
  - `Assets/EnglishStrike/ArtSource/Combat/ES_Drone_A1.obj`（无人机）；
  - `Assets/EnglishStrike/ArtSource/Combat/ES_XR24_A1.obj`（第一人称枪械）。
- **显示材质**：同时选择相应 `.mtl` 文件时使用 `newmtl` / `Kd` 颜色；未附MTL时根据对象/材料名称使用简化色板。使用实时方向光的基础明暗计算。
- **不需要**：Unity Personal / Unity Cloud Build、APK、账号登录、第三方CDN、联网渲染、付费服务。
- **不做**：Unity URP真正PBR、贴图法线、黄鹤楼+武汉街景的一体化运行场景、机器人动画、射击/触屏HUD、真实场景遮挡或Android FPS测量。因此它是 **源模型检查器**，不是Unity游戏实机渲染。

## 仅用安卓手机的操作

1. 打开 GitHub 私有仓库 `tuziyelang/EnglishStrike-Unity`，切换到 `feature/wuhan-street-tower-visual-20261027` 分支。
2. 在 `tools/` 中找到 `offline-obj-viewer.html`，点 **Raw / Download raw file** 保存到手机本地。
3. 在 `Assets/EnglishStrike/ArtSource/` 下选择你想看的模型 `.obj`，以及相邻的同名 `.mtl`，都下载到手机。例如先下载 `Combat/ES_Sentry_A1.obj` 和 `Combat/ES_Sentry_A1.mtl`，文件较小（机器人OBJ约74KB）。
4. 从手机文件管理器使用 Chrome（或支持WebGL2的浏览器）打开刚保存的 `offline-obj-viewer.html`。
5. 点页面右上角 **选择OBJ/MTL**，一次选择下载的 `.obj` 和 `.mtl`。浏览器如果限制多选，可以先只选OBJ，查看结构（颜色将使用默认色板）。
6. 单指旋转、双指缩放；用顶部下拉选择其它已导入模型。

浏览器若将 HTML 当作文本打开，请先从文件管理器选择 **在浏览器中打开**。个别手机浏览器限制本地HTML/WebGL2，这不意味着OBJ模型或Unity工程一定损坏。

## 哪些事情仍需要完成

- 本次已将离线预览**工具源码**真实提交GitHub，但还没有用户手机实际打开成功反馈；不能声称该页面已通过安卓真机验证。
- 模型尺寸、真实取景、材料和建筑造型必须用真实预览结果逐项核查，特别是目前和用户认可的三张摄影级目标图之间还有显著差异。
- 现有武汉街景仍有一部分在 Unity `WuhanStreetVisualPass` 中程序生成，并非独立 OBJ；所以这个HTML当前不会加载整个武汉街区。这部分应在实际 Unity Editor 或以后单独导出时验收。
- 不触发Unity Cloud计费，不合并 `main`，PR保持Draft。

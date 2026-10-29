# G03 rev10 真正 Blender 战术枪灰材质试验（2026-10-29）

## 真实可追溯的三维操作

- 原始项目：Higgsfield 3D Jutsu `83155412-bc6d-454c-9350-92860ca5a3ed`，从已提交的 **revision 9** 以 Blender 5.2 修改 **9个真实 Principled BSDF 材质**，保存为 **revision 10**。274个 Mesh 不变，没有AI概念图替代模型。
- 更换象牙白/瓷白主装甲为灰蓝枪灰与钛合金面，橙色零件改为深红战术标识，保留真实模型轮廓、摄像机和灯光。
- 使用 `CAM_G03_StudioFront`、`BLENDER_EEVEE` 实际渲染了630×770像素图，原始渲染在项目 revision 10 的生成记录，压缩JPG证据见 `Docs/ArtDirection/RenderEvidence/ES_G03_rev10_tactical_actual_blender_20261029.jpg`。
- **实际目视检查**：比rev9亮白服务机器人更偏深色军事机甲，但脸部比例、胸甲形状、武器细节仍偏风格化，**没有达到用户此前确认的写实军事+科幻效果图标准**。

## 可转移到 Unity 的内容

- 新增 `G03TacticalPbrPalette.cs`，以真实Blender rev10 的9组 `Base Color / Metallic / Roughness` 参数生成原生Unity URP Lit实验材质；`Smoothness = 1 - Roughness`。
- `SentryG03VisualPreview.MaterialFor` 仅在开发者**主动预览G03**时优先使用对应战术材质，未知材质继续使用原来的安全回退。普通ProjectBuilder、EnemyBrain、Collider、EnglishTarget、枪械、关卡和main均未改。
- 三项EditMode测试定义了数值与未知材质回退；**没有执行Unity编译或Test Runner**。
- 原rev9程序化Noise/Bump微表面**没有烘焙为跨工具的PBR贴图**；这里仅是可移植的PBR标量材质，不能宣称已有法线/粗糙度贴图、已通过Unity/安卓画面验证。

## 真实边界与后续

3D Jutsu 项目链接：<https://higgsfield.ai/3d-jutsu/83155412-bc6d-454c-9350-92860ca5a3ed>。新增候选必须先在Unity 6.3 Editor测试导入和材质、采集真正游戏内截图并验证安卓性能；目前未达标，不向用户发送完成通知。保持Draft PR，不启动付费3D生成、Muse/Codex或Unity Cloud。

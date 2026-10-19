# 武汉地图 Phase 2 审核与集成准备

日期：2026-10-19。起点：`feature/wuhan-map-phase2`，`2291e46a2f2756d0a6312c8863510fe15c376098`。
审核修复分支：`fix/wuhan-phase2-mesh-audit`。

本次完成源码修复、独立数据检查和 Unity 验证准备。**没有运行 Unity，也没有生成 WuhanSample、Editor 截图或 APK。不能据此判定 Unity 编译、渲染或 Android 验收已通过。**

## 优先审核项

| 项目 | 发现与修改 | 证据/限制 |
|---|---|---|
| scene.name | 删除赋值，以 SaveScene 路径命名；改为 Additive，不关闭现有场景 | 未执行 Editor |
| 建筑网格 | XZ CCW 的叉积朝 −Y，屋顶反转为朝上、底面朝下、侧面朝外；基础闭合；分离墙/屋顶材质 | 独立源索引数学检查通过；Unity 网格测试待运行 |
| 凹多边形 | 归一化重复/共线点，拒绝自交、重叠、重复非相邻顶点和退化轮廓；耳切必须完整，失败不返回半个屋顶 | Python 参考算法可完整处理样本 67 个轮廓；不是 C# 执行 |
| 道路 | 修复朝下绕序；逐段四边形处理重复点/U 型转向，拒绝退化面，左右边缘采样地形，加 MeshCollider | 交叉口与接缝仍为体块级，不能视为完整道路系统 |
| OSM 输入 | InvariantCulture；拒绝非有限坐标；冲突节点 ID 失效；缺节点整条要素跳过，不做捷径；不擅自闭合开放建筑；building=no 不造建筑 | 实际 XML 无重复节点 ID、无缺失 way 节点引用 |
| relations | 检测并告警所有 multipolygon；有建筑 relation 时跳过其成员，避免把内洞填实 | 样本 4 个都是带洞步行广场，建筑 relation 为 0；当前 67 个带建筑标签的 way 不因此遗漏。扩区时建筑完整性仍无保证 |
| 广场 | 5 个 area=yes highway way 不再错误生成边界道路 | 4 个 relation 广场和 5 个独立广场未建模，需支持带洞面三角化 |
| 坐标/裁剪 | 保持原点与轴向，修正文档比例；中心精确 300m 方形碰撞边界；保留完整外围建筑，路面按下载边界裁剪 | 8 个建筑跨 bbox，原 XML 保持不变；没有武汉导航/玩家关卡集成 |
| 地形 | 建筑不再固定传 0；顶点基础高度和道路边缘通过 IWuhanTerrain 获取 | 默认仍为未验证平面，不声称已获取 DEM |
| 署名/序列化 | OsmAttribution 移入独立 Runtime 脚本，OnGUI 显示署名和可点版权链接；WuhanBuildingInfo 也移到匹配文件名 | Android 实际显示、刘海/安全区、多点触摸与 HUD 遮挡仍待后续真机检查 |
| 持久化 | 网格、材质保存至 WuhanMap/Generated，重建复用资源；新增保存后重开验证入口 | 尚无真实生成资源/场景交付；不提交手写或伪造 scene |
| URP | 复用当前 URP 配置；未配置时优先引用既有 MobileURP；全新 checkout 才创建独立 SampleURP（沿用现有移动配置参数） | 不修改已有 URP 资产，不调用 CombatLab 生成器；全新 checkout 会产生 GraphicsSettings 指派，需随真实验证审查 |
| meta/程序集 | 新增地图文件及文件夹 meta，保留 6 个原脚本 GUID；独立 Runtime/Editor/Test asmdef | 检查了现有 83 加新增 15，共 98 个 meta，无 GUID 重复；真实 Unity 导入待做 |

OSM `height` 标签仅说明数据来源，不证明实测。为兼容保留 `HeightSource.Surveyed` 的数值/枚举名，显示改成 `OSM height tag (unverified)`；层数估算和缺失默认值继续标记。历史 Phase 1 的“全部真实测绘”“精度小于 1cm”不作为本次验证结论。

## 实际运行的检查

- `python3 Tools/WuhanAudit/audit.py --output Docs/WuhanMap/Validation/independent-audit.json`：8/8 通过。检查真实 XML、独立参考几何与从源码提取的索引算术、坐标比例、meta；未运行 C# 控制流或 Unity API。
- XML：2,122 节点、234 ways、35 relations；67 建筑 way、121 highway way，其中 5 个为面积。116 是裁剪前道路候选数，**不是 Unity 已生成道路数**。
- 67 个轮廓可用 Python 参考算法完整三角化，推算建筑共 1,792 三角形；**不是 Unity 实测网格统计**。
- 1 个建筑有 height 标签，10 个有层数标签（包含这个有 height 的建筑）；其余为未知高度体块。
- 原始 XML Git blob SHA 保持 `46021fbda4a80a8ea48ac07613fe0e5391b1bbc5`。
- 环境探测：无 Unity、Hub、dotnet、csc、mcs、mono；许可与 Package Manager 未验证。下载编译器的网络探测失败于现有代理连接，不据此声称安装成功。

原始日志见 [Validation/independent-audit.log](Validation/independent-audit.log)、[JSON](Validation/independent-audit.json)、[环境](Validation/environment.json)。准备了 **24 个 Unity EditMode 测试用例**，包括凹多边形双绕序、顶/底/墙面、道路各方向及 U 转向、缺节点、文化区解析、地形、裁剪、重复点、署名程序集等，全部尚未运行。

## 真正执行 Unity 验证的步骤

1. 在有图形桌面和有效 Unity 许可的机器中，用 Unity Hub 安装 **6000.3.22f1**（发行归档 https://unity.com/releases/editor/archive）。Hub 登录自己的 Unity 账号，使用现有许可；符合条件时可激活 Personal，不购买任何服务。当前任务只做 Editor 验证，Android 模块非必须。
2. 将上述独立分支检出到**新的完整仓库副本**，不要用本地已有未提交素材的目录。让 Package Manager 解析锁定的 URP 17.3.0 和现有包；不要升级依赖。保留原副本及成功试玩 APK。
3. 从仓库根目录运行：

   ```sh
   bash Tools/WuhanAudit/run-unity-validation.sh /absolute/path/to/Unity
   ```

   顺序是完整项目编译入口 → 全部 EditMode → 全部 PlayMode → 武汉生成/保存/重开检查。现有 PlayMode fixture 会生成 CombatLab 测试资源，所以只在隔离副本运行；脚本不调用 APK、Cloud Build，也不更改 Build Settings。输出位于 `Logs/`。Linux 无图形桌面时需已有可用显示环境；不能用无图形结果代替画面验收。
4. Editor 菜单 **EnglishStrike > Wuhan > Build Sample Scene** 可单独执行生成。若已打开 WuhanSample，请先保存并关闭它；工具拒绝覆盖打开的样板场景。场景及其资源由真实 Editor 生成后，提交 `WuhanSample.unity(.meta)`、`Generated/**(.meta)`，不要提交 CombatLab 测试生成物或无关配置改动。
5. **EnglishStrike > Wuhan > Validate Saved Sample** 检查资源引用、缺失脚本、朝向、非退化三角形、碰撞体、署名和场景结构。批处理额外保存后重开检查，并输出 `Logs/WuhanValidation.json`（真实建筑/道路/三角形统计、Console 警告/错误）。编译失败时入口可能尚未到达，以完整 Editor 日志为准。
6. 交互打开生成场景，隔离关闭其他场景后检查 Console。`TopView` 为俯视相机；将其禁用并启用 `PlayerReferenceView` 可检查 1.7m 高度视角，必要时将相机移动到实际无遮挡道路上。保存**真实 Editor**的俯视与低位视角截图及 Console 截图。低位参考相机不是已集成玩家玩法的证明。
7. 将真实 XML 测试结果、Editor 日志、统计、场景资源和截图附到审核分支，修复失败项后再安排集成。此次仍不触发 Unity Cloud/APK。

## 距离真实建筑外观的工作

当前仅为 OSM 轮廓拉伸体块，**不是实际建筑外观，也不是最终游戏画面**。还需：可靠建筑高度/屋顶和地标参考资料及授权、DEM/坐标校准、带洞广场/建筑 relation 支持、地标独立模型与比例验证、立面和屋顶材质/UV、LOD/合批/遮挡剔除及碰撞体优化、武汉导航与现有听音射击系统集成，以及真实安卓性能与交互测试。

main、Muse 原开发分支、CombatLab 代码、现有射击/听音/语音/存档代码均不在本次修改范围。未触发云构建、未设置自动构建、未启用付费服务。

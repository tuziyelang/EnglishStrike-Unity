# 黄鹤楼 V7 屋檐：Unity 独立检视资源准备

2026-10-21。基于 `feature/art-direction-catalog-20261019` 的固定提交 `4fc1e61abd5437f5ae06fce2565cedc6dd65518d`。

**本次交付是已有真实 3D 屋檐的转换资源和 Unity 菜单工具；没有新建整栋黄鹤楼，没有完成 Unity 导入或渲染验收。** 原模型、贴图来源、旧失败原型和所有游戏代码都保留。参考照片只是比对依据。

## 可以直接检查的成果

`Data/` 中已有实际转换文件，合计 6,278,016 bytes，无需额外 glTF 插件、联网下载模型或让手机用户中转文件：

| 内容 | 数量/状态 |
| --- | --- |
| 已有 V7 网格的 Unity 坐标数据 | 3 份 gzip JSON，18 个语义网格，31,720 / 11,476 / 6,372 三角面 |
| 基础色 PNG | 6 张，512×512，sRGB |
| 切线空间法线 PNG | 6 张，512×512，NormalMap/线性 |
| 金属度/光滑度 PNG | 6 张 RGBA，512×512，线性；R=金属度，A=光滑度 |
| 输入校验清单 | `Data/manifest.json`，21 个实际载荷文件逐项 SHA-256 |
| Unity 工具 | `Assets/EnglishStrike/WuhanArtReview/Editor/RoofBayV7ReviewBuilder.cs` |
| 本地验证 | 9 项 Python 用例通过；2 份 C# 源码语法解析通过；见 `Validation/` |
| 待执行 Unity 用例 | 5 项 EditMode（3 档真实数据建网格/切线、manifest 与坏索引拒收），未执行 |

本次没有改变原几何形状、源法线或 UV。模型仍是约 15.27m 宽、8.21m 高、6.68m 深的独立屋檐研究模块；并非按黄鹤楼某一层测绘。不得简单叠五层冒充实景建筑。

## Unity 6000.3.22f1 的实际接入步骤（尚未执行）

1. 在本独立分支打开工程，等待正常编译。项目已经声明 URP 17.3.0。本工具没有自动初始化/构建钩子；原工程已有的 `FirstImport` 行为保持原样，空场景的首次打开仍可能运行原 `ProjectBuilder`。
2. 菜单选择 `English Strike → Art Review → Create Huanghelou V7 Review Assets`。工具先校验全部载荷并解析三档数据，再开始写新资源。
3. 工具设计为创建独立新目录 `Assets/EnglishStrike/ArtReview/HuanghelouRoofBayV7`（重复执行自动另取名称），生成 6 个 URP Lit 材质、18 个 Mesh 资源、三档 LOD Prefab 和 `RoofBayV7_Review.unity`。不覆盖旧输出。异常时保留本次新目录用于排查。
4. 检视场景采用 additive 创建、保存后关闭，并恢复原活动场景。它不加入 Build Settings，不添加玩家/敌人/碰撞体/NavMesh，不设置地理坐标，不修改项目渲染管线。相机和定向光仅供检视；实际显示仍依赖现有有效 URP 管线。
5. 先跑 `EnglishStrike.WuhanArtReview.Tests`，再打开新检视场景，检查正反面、纹理方向、法线凹凸、LOD 切换、材质绑定和错误日志。随后以 1.7m 视点补拍检视画面，和 `../../Models/RealPhotoGuide/` 真实照片比对。生成日志不能替代截图或测试 XML。

上述 Prefab、材质 `.mat`、Mesh `.asset` 和 `.unity` **需实际执行菜单后才会产生**；当前提交不把生成器源码当作已经导入成功的 Unity 成品。

## 已实现的转换约定

- 此转换器只支持校验和固定的 V7 数据，不充当通用 glTF 导入器。遇到额外节点变换、skin、animation、稀疏/归一化 accessor、纹理变换/不支持属性等直接拒收，避免悄悄丢失信息。
- 位置与法线反射 Z，索引反向一次；UV0 完全保留。图像上下翻转一次以适应 Unity 图像采样，**没有同时再翻 V 或翻法线绿色通道**。Unity 真实切线/后端渲染仍需用待执行用例和检视确认。
- 从 glTF 金属粗糙图的 B/G 通道计算 `R=round(B×metallicFactor)`、`A=round(255−G×roughnessFactor)`；不对这些数据做 sRGB 转换。本 V7 的 metallicFactor 都是 0，金色琉璃瓦仍属于非金属。
- URP Lit 使用 `_MetallicGlossMap`、`_Smoothness=1` 和 Metallic Alpha 来源，基础色 sRGB，法线 NormalMap，遮罩线性；法线强度保留源值 0.26，重复寻址和 mipmap 开启。原硬边法线保留，Unity 端调用 `RecalculateTangents()`。
- 六材质跨三档 LOD 共享，转换前已核对三档的原贴图字节/材质完全一致。LOD 屏占比 0.60 / 0.25 / 0.06 是检视起点，未做手机实测调优。
- 检视纹理刻意采用无压缩配置。按 18 张 RGBA32/512²/完整 mip 估算约 **24 MiB**，仅为预算估计；不是 profiler 结果。正式安卓需另做 ASTC/显存、加载峰值和帧率测量。
- 原 GLB 已把法线/粗糙度有损存成 JPEG；转 PNG 只防止新增损失，不能恢复源精度。双面材质沿用源定义，URP Lit 背面法线照明不等同 glTF 所有实现，需要实景检视后再选合适双面着色方案。

官方技术依据：[glTF 2.0 纹理原点、材质通道](https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html)、[Unity URP Lit](https://docs.unity.com/en-us/engine/6000.0/manual/materials-and-shaders/built-in/shaders-in-universalrp/reference/lit-shader)、[Mesh.RecalculateTangents](https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/mesh/recalculatetangents)、[LODGroup.SetLODs](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/lodgroup/setlods-1)。这些文档不证明本工程已编译。

## 现有武汉资源核查与阻碍

详见 `Validation/source-audit.json`。本次真正重组并核对了 7 个原 GLB：V7 三档、蛇山纯地形三档、摄影 PBR 道路模块，所有完整 SHA-256 与原交接记录一致。总计 68,112 三角面；未发现退化三角面。

**道路额外发现**：`ES_V5_EmbankmentRight_mesh` 中零起始三角形 297、644 的几何叉积方向与平均顶点法线相反（点积约 -0.007249 / -0.897004）。这是几何诊断，尚未渲染确认根因，不能径直认定整个道路反面。本次保留原件，未把道路自动接进检视场景。后续需检查护坡边缘、平滑法线与曲面是否折返。

**坐标说明存在冲突**：地形文档称 +Z South，道路文档提到 -Z South。原 GLB 范围已记录，但范围不足以解决方向真值。需对照原始 OSM 经纬度、DEM 导出源码及至少三个对应点统一坐标；本屋檐是局部模块，反射 Z 只用于其独立检视，不能无审核套用到已有地理场景。

**视觉仍未通过**：实景照片中黄鹤楼有多层复杂转角屋面、栏廊、斗拱、主体与基座。V7 只有一片重复瓦纹屋檐和简化支撑，缺少完整建筑比例、非重复角饰、可信斗拱和场地衔接。蛇山约 30m 原生 SRTM 不是基座/台阶测量；道路宽度、人行道与护坡属于既有美术假设。没有可验收的写实武汉场景，也没有新 Unity/安卓截图。

后续顺序：先用合法多视角实景校准整栋建筑比例与转角结构，再制作可信斗拱/栏廊/材质；统一地理坐标与基座；最后做真实 Unity 和安卓视觉/性能验收。保留旧 V4/V5 失败结论，不继续用堆几何或参考图替代成品验收。

## 复现和许可

已有源模型重组：

```sh
python3 Docs/ArtDirection/WuhanSouthGate/Models/RoofBayV7/unpack_and_validate.py
python3 -m pip install -r Tools/WuhanArt/requirements.txt
python3 Tools/WuhanArt/prepare_roofbay_v7.py
python3 Tools/WuhanArt/test_roofbay_review.py
```

第三行会重新生成本目录 Data 转换文件。若还要复现全资源审核，先运行原道路重组脚本、按原地形 README 解压三份 XZ，再运行 `python3 Tools/WuhanArt/audit_wuhan_sources.py`。

源材质为原 V7 中的 ambientCG `RoofingTiles005` / `Wood039` CC0 摄影派生与艺术调色，非黄鹤楼现场扫描。实际建筑比对依据为原 `RealPhotoGuide` 的 Gary Lee Todd CC0 照片；没有将照片投成假 3D 楼体。许可与来源继续遵循原 V7/实景参考 README。蛇山 SRTM/USGS/Mapzen 与道路 © OpenStreetMap contributors / ODbL 为独立来源。

本次仅本地转换/核查和独立 Draft PR 提交；不改 main 或来源分支，不合并现有 PR，不启动 Muse/Codex 会话，不触发 GitHub Actions、Unity Cloud、APK 或付费生成。

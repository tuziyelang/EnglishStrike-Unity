# 黄鹤楼 V7：Unity 接入准备，仍为待审核局部资产

2026-10-21。来源固定为美术分支提交 `4fc1e61abd5437f5ae06fce2565cedc6dd65518d`。
本轮是已有真实模型的格式、材质通道和审核流程准备，**没有新建完整黄鹤楼，没有通过写实美术验收，没有运行 Unity 或构建 APK**。

## 已交付的实际文件

`RoofBayV7_UnityCandidate.zip.part01..part47` 是真实 ZIP 二进制的分段，不是图片、文本指针或下载链接。完整包 5,573,230 bytes；SHA-256 `faab8a0aadd5295cdd593af9ae41fa59f1a064f57f54d533458ec7046591abfb`。每段大小及 SHA-256 见 `package_report.json`。

解包产生 23 个真实文件：3 个网格数据文件、18 张 512×512 PNG（六组颜色/法线/金属光滑度），以及 manifest 与来源说明。采用小型、明确版本的二进制网格格式，由本次 Editor 工具创建 Unity 原生 Mesh；**它不是 FBX，也不要求安装 glTF 插件**。原始 GLB、分段、历史模型、照片和源脚本全部保留。

| 档位 | 顶点 | 三角面 | 语义网格 |
|---|---:|---:|---:|
| LOD0 | 23,007 | 31,720 | 6 |
| LOD1 | 6,200 | 11,476 | 6 |
| LOD2 | 3,469 | 6,372 | 6 |

没有增加楼体、捏造斗拱细节、改动造型或把单片屋檐叠成五层楼。此资产约宽15.27m、高8.21m、深6.68m，是继承的研究尺度，**不是黄鹤楼实测构件尺寸**。

## 可执行步骤（均不触发云构建）

只需 Python 标准库即可解包已提交的成品包：

```sh
python3 Tools/Art/unpack_roofbay_unity.py
```

工具先校验所有分段、总包和文件哈希，再写入本目录 `Unpacked/`。已有修改过的解包文件会阻止覆盖。该目录不自动进入 Unity Assets，也不会进入游戏包。

需要从原 GLB 完整复现时，Python 3 环境另需 NumPy、Pillow：

```sh
python3 Docs/ArtDirection/WuhanSouthGate/Models/RoofBayV7/unpack_and_validate.py
python3 Tools/Art/prepare_roofbay_unity.py
python3 Tools/Art/test_roofbay_preparation.py
```

未来在本地 Unity 6000.3.22f1、URP 配置正确且工程编译通过后，执行菜单：
`English Strike → Art Review → Create Huanghelou Roof Bay V7 Preview`。

Editor 工具是本轮新增的 `Assets/EnglishStrike/Editor/ArtReview/HuanghelouRoofBayReview.cs`，没有启动回调和构建钩子。它校验 manifest、网格和纹理，生成独立目录 `Assets/EnglishStrike/ArtStaging/HuanghelouRoofBayV7/`：18 个 Mesh 资源、6 个 URP Lit 材质、18 张导入纹理、一个 LODGroup prefab，以及独立 `.unity` 审核场景。**这些 Unity 资源是工具未来运行时生成，本轮没有声称已经生成或导入成功。**

暂时以附加模式创建再保存/关闭审核场景，恢复原活动场景。已有审核输出目录存在时直接停止，保留用户修改。之后单独打开保存的审核场景，检查三分之四视角和1.7m眼高相机；相机位置只是局部构件研究，不能当作武汉现场机位。未写入 Build Settings，未放入游戏关卡，无碰撞、寻路或可玩流程。本工具使用未压缩诊断纹理，**尚未配置 Android ASTC 或测量显存/帧率**。

## 转换约定

- 本局部模型：glTF `(x,y,z)` → Unity `(x,y,-z)`；翻转三角面顺序及法线 Z。直接创建 Mesh，避免 OBJ/FBX 自动轴变换产生二次镜像。**不得把这个局部变换直接套到现有 GIS/蛇山坐标。**
- UV `(u,v)` → `(u,1-v)`，PNG 保持解码后的像素行顺序；法线贴图 G 取 `255-G` 补偿 UV-V 翻转引起的副切线方向变化。Editor 禁止再次翻 G，并调用 `Mesh.RecalculateTangents()`。数学基底测试通过，真实 Unity 法线光照仍需验收。
- 原 glTF 粗糙度在 G；新线性 RGBA mask 的 R=0（金属因子原本为0）、A=`255-roughnessG`，G/B留0。URP Lit 使用 Metallic Alpha，Smoothness 倍率1，不把黄色琉璃瓦当金属。
- BaseColor 以 sRGB 导入；NormalMap 和 mask 为线性数据；重复采样、mipmap、三线性过滤，保留原法线强度0.26。几何不重新计算顶点法线。
- 颜色、法线是从既有 JPEG 解码到 PNG，**不恢复 JPEG 已损失的信息，不声称提升摄影分辨率**。每个 LOD 的纹理字节一致性也有检查。

通道与 API 依据：[Unity URP Lit 文档](https://docs.unity.com/en-us/engine/6000.0/manual/materials-and-shaders/built-in/shaders-in-universalrp/reference/lit-shader)、[RecalculateTangents](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/mesh/recalculatetangents)。
原材质摄影来源：ambientCG [RoofingTiles005](https://ambientcg.com/a/RoofingTiles005)、[Wood039](https://ambientcg.com/a/Wood039)，CC0；金黄/朱红是艺术调色，并非从黄鹤楼现场采集的扫描材质。建筑形体仍以已有 `../Models/RealPhotoGuide/` 的 CC0 实景照片审核，AI氛围图只用于光线参考。

## 当前阻碍与后续验收

本环境没有 Unity Editor、dotnet/C#编译器、Android SDK/adb，故本次只完成 Python 与二进制/像素检查；**未验证 C# 编译、URP shader实际效果、LOD切换和安卓运行**。详见 `WORK_REPORT_20261021.md`。

实景对照仍未通过：现有局部屋檐是均匀瓦片与简化梁架，没有实景的整楼轮廓、重檐折角/山花、完整斗拱咬合、栏杆与牌匾。不要通过堆叠此模块宣称完整黄鹤楼完成。
蛇山地形只有约30m原生 DEM；东路宽度、铺装、边坡仍是设计假设。道路交接文字对 Z 方向存在不一致表述，整合时必须用原始经纬度和至少两个地标做方向/高程核对，不能凭文档一句轴说明就拼接。

下一步先做 Unity 编译与独立场景材质验证，再在可信实景多视角依据下推进完整楼体的几何修正。此轮不启动 Muse/其他 Codex 任务，不合并 PR，不改变 main，不启动任何云构建。

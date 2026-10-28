# English Strike 安卓原生3D模型预览｜零Unity额度

**状态：单文件HTML内置了三种来自仓库的真实OBJ和MTL，已提交GitHub；尚未在用户Android设备实际运行验证。**

## 手机操作：只需下载一个网页

1. 打开 GitHub 私有仓库 `tuziyelang/EnglishStrike-Unity`，切换到分支 `feature/wuhan-street-tower-visual-20261027`。
2. 进入 `tools/offline-obj-viewer.html`，选择 **Raw（原始文件）** 并下载到手机。不要直接以GitHub的代码文本页面当作可运行的预览。
3. 在手机文件管理器中打开下载的 `offline-obj-viewer.html`，选择用新版Chrome等支持WebGL2的浏览器打开。
4. **无需下载其他模型文件**。默认打开仓库中真实的 Sentry A1 步兵机器人；顶部菜单可切换到 Drone A1 无人机、XR24 A1 枪械。单指旋转，双指缩放。
5. 点 **保存预览PNG**，导出当前角度供后续讨论美术问题。文件名带 `OBJ_not_Unity` 以避免误当Unity实际游戏截图。若浏览器禁止从`file://`网页下载，可使用手机原生系统截图。

### 内置源数据与可验证性

单个HTML文件现在直接内嵌以下三个真实 OBJ / MTL 的**完整原始文本**（不是生成的图片和手工替代模型）：

| 内置模型 | 顶点数 | 三角面数 |
|---|---:|---:|
| Sentry A1 地面机器人 | 1,402 | 2,328 |
| Drone A1 无人机 | 1,248 | 2,356 |
| XR24 A1 枪械 | 552 | 976 |

每个内置OBJ保留了源Git Blob SHA。提交时通过GitHub远端重新读取对比，三套内置OBJ和MTL内容与原工程文件**逐字一致**。对应内置脚本和文件的持续一致性可用 **Node.js（只读，无第三方库）**执行：

```sh
node tools/verify-offline-obj-viewer.mjs
```

这个脚本在本地检验HTML的JavaScript语法、Git Blob SHA一致性、顶点/三角面拓扑以及无外部CDN依赖；**本次没有宣称已执行该Node脚本或在Chrome完成图形测试**。

## 黄鹤楼：源文件仍可通过手机单独载入

`ES_Huanghelou_A2.obj` 是一个约2.3MB的完整五层建筑研究网格；为避免手机预览HTML本身过大，当前版本**没有将黄鹤楼内嵌**。要查看真实建筑，仍可另外下载：

- `Assets/EnglishStrike/ArtSource/WuhanArchitecture/ES_Huanghelou_A2.obj`
- `Assets/EnglishStrike/ArtSource/WuhanArchitecture/ES_Huanghelou_A2.mtl`

网页右上角选择这两个文件后可加载。大模型加载时间和内存会高于三种战斗模型，手机性能差异需真机验证。

## 质量边界

这是纯本地WebGL2 **OBJ网格+MTL基础色+方向光的几何预览器**。它不是Unity编辑器截图，不能验证游戏内真实PBR材质、按键/射击/弹药/听力模式、场景遮挡、安卓实际FPS，也不会生成APK。

武汉街景的一部分仍由Unity `WuhanStreetVisualPass` 代码运行时生成，尚未导出为独立OBJ，因此这版网页不是可步行的武汉游戏地图。

**不调用Unity Cloud Build，不需要购买额度。main不改，PR保持Draft。**

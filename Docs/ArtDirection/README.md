# English Strike 美术资源总目录（V2）

更新日期：2026-10-20。**13张图片的原始二进制均已实际提交并校验**。本分支 `feature/art-direction-catalog-20261019`，草稿 PR #8。**不代表任何3D模型、Unity场景或UI功能已经实现**。

## 唯一正式图像来源

所有图片均位于 `Docs/ArtDirection/Originals/`，不需要 Muse、Codex 访问 ChatGPT 文件库，也不需要用户转发图片：

- `01_Approved_Game_Art/`：5张确认的整体FPS、A3未来基地、G-03机器人、ES-AR01枪、安卓英语射击HUD概念图
- `WuhanPhotoMood/`：2张武汉氛围参考，**原始中文文件名保留**：`暮色江城与霞光古塔.png`、`暴雨暮光下的跨江都市大桥.png`
- `03_Current_Game_Before_Screenshots/`：2张原有游戏画面对比截图
- `04_3D_Modeling_Refs/`：4张机器人正反面、枪械侧面和斜角建模辅助参考

详细文件清单、原始 SHA-256、Git Blob SHA-1：`manifest_sha256.json`。**GitHub树中全部13张二进制图文件的Git Blob SHA-1已逐项与原件校验一致**。

## 怎么使用

1. Muse/Codex 直接读取本分支的 `Docs/ArtDirection/Originals/`。不需要要求用户重新上传ZIP、访问私人文件库或获取 ChatGPT token。
2. 完全保留原图；如果提取按钮/贴图或优化分辨率，作为派生资源放在 `Assets/EnglishStrike/...`，与源图分开；不要把全部高清参考图打进游戏APK。
3. 参考图是**美术设计标准而非Unity模型**。HUD需真正可点击控件；武器和机器人需可导入并运行的真实3D mesh/材质与合理的动画连接。
4. 两张武汉图只参考光影、潮湿路面和城市氛围，不能代替准确测绘地形、黄鹤楼实景模型或真实街道布局。
5. 本美术 PR 不修改主游戏功能，不修改武汉审查 PR #7，不合并 main，不触发 Unity Cloud 构建。

详细实施和验收要求：`HANDOFF_MUSE_CODEX.md`。

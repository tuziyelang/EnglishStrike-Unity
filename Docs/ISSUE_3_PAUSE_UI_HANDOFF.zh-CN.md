# Issue #3：暂停与 Muse UI 集成交接

## 分支与执行顺序

- 工作分支：`fix/issue-3-pause-muse-ui`，PR 目标为 `integration/android-validation-20261019`，不以 main 为目标。
- 第一步：基于 `510b023f70385a1ef8cd64ce99250afede06a5ea` 提交暂停修复 `252e505779aa54b86f0000fb4bbb8257faad943a`。
- 第二步：整合 Muse UI `7441706f2c9ad7dac0422994fd80b4cced8ce4b1`，保留其圆形按钮、细长 HUD、底部字幕和浮动摇杆设计，再补布局编辑及回归测试。整合提交保留 Muse 提交作为第二父提交，原分支不改动。
- 构建 #7（`52fb9771f28a490b7f64a73fc25988359937015f`）继续保留。没有改动既有集成分支、Muse 分支或 main，没有触发构建/设置自动构建。构建 #10 须用户批准，由 Muse 触发。

## 暂停问题：确定事实与待验证原因

1. 启动暂停可由源码直接解释：旧 GameSession.Start 无条件 SetPause(true) 和 ShowMenu；仅在 GameHud.Awake 隐藏菜单会被 Start 覆盖。本次改为未通关存档自动进入游戏，已通关存档仍显示完成菜单。
2. 源码没有发现“任意触摸调用 TogglePause”：TouchControl 不调用暂停，SetButton 不包含 Pause，暂停按钮锚点也不是全屏。不能据此声称真机触摸问题已经复现或根因已经证实。
3. 本次将移动端前台焦点变化与后台事件分开：Android 仅由专用 PAUSE 按钮或真实 OnApplicationPause(true) 暂停，不再因 OnApplicationFocus(false) 或键盘/Back 模拟输入暂停。桌面仍支持 Escape 和失焦暂停。恢复前台后保留暂停，须手动 Continue，避免恢复时误开火。
4. 增加 ES_START、ES_FOCUS、ES_APPLICATION_PAUSE、ES_PAUSE 和开发包 ES_TOUCH 日志，供 #10 确认真正的触发路径；如果每次触摸仍弹菜单，必须根据相邻帧日志继续诊断，不能仅凭本补丁认定彻底解决。

## Muse UI 接入补充

- 暂停菜单新增 EDIT CONTROLS，可点选/拖动六个动作按钮，调整大小及透明度；NEXT BUTTON 可选择被其他控件遮挡的按钮。保存后通过原 PlayerPrefs JSON 布局跨场景加载；取消恢复上次保存；重置先预览，保存才落盘。
- 编辑过程保留暂停并屏蔽玩法输入，退出或切后台时清除拖拽指针；通过 Continue 离开编辑时不会把输入错误地继续锁住。
- 布局加载补齐缺失按钮、忽略未知 ID、限制尺寸/透明度/位置、修复 NaN/Infinity，损坏 JSON 回退默认布局。未改变游戏存档 schema。
- 修复浮动摇杆把父坐标误当 anchoredPosition 的问题，减去锚点参考位置，使初次触摸居中、松手回原位。
- 移除重叠且无效果的 UI OPACITY 滑块，透明度实现在布局编辑器内；灵敏度上限与现有存档 .35 一致。
- 圆形按钮共用运行时 Sprite 并释放纹理/Sprite；补齐新增脚本 .meta，PlayMode 测试直接引用 UnityEngine.UI 程序集。

## 测试与素材的真实状态

- 已实施测试代码：启动自动进入游戏、焦点平台策略、动作输入不暂停、后台/前台恢复、UI 射线命中与专用暂停按钮、浮动摇杆坐标与复位、编辑时不射击、布局保存/取消/重载、损坏布局和范围修复。测试会隔离并还原原有游戏存档和布局偏好。
- 本环境未发现 Unity Editor 或 C# 编译器，C# tree-sitter 解析器也未安装成功。因此完整 Unity 编译、EditMode/PlayMode 执行、APK、真机复测、Profiler 性能指标全部未完成，不能把静态文件检查算作上述结果。
- 静态检查记录在 Logs/issue-3-static-review.json：程序集 JSON、冲突标记、GUID 唯一性和远端文件树/哈希检查。没有将任何测试源码计为已通过的运行测试。
- 工作区附件和当前 Muse UI Git 树均没有 base-textures.zip、detail-textures.zip 或六张 PNG；也没有 FBX/OBJ。纹理导入与可选 3D 替换未执行，未花费 AR-T64 预算。拿到真实文件后再检查授权、Rig、URP 和移动端导入参数；未测量 draw calls / 三角面，不声称达标。

## 用户批准后由 Muse 执行的验证清单

1. 先审查 PR 并确认要构建的精确 SHA；未经批准不触发 #10，不开启提交自动构建。
2. Unity 6000.3.22f1：完整导入和编译，执行 EditMode / PlayMode 测试并保留 XML、编辑器日志；不得关闭测试失败阻断。场景预构建继续使用保留 Test Runner bootstrap 的现有逻辑。
3. 云构建用本工作分支获准的 SHA，保持包名和 #7 签名，使用高于当前已安装版本的 versionCode，输出 ARM64 / IL2CPP APK；保存构建记录与 APK SHA-256。
4. 新存档及 #7/#9 升级存档分别验证：进入未通关场景不显示暂停菜单、TimeScale 为 1；移动/转向/开火/ADS/跳/蹲/换弹/冲刺分别至少 20 次；双指移动瞄准和移动开火时不弹菜单、不残留按键。
5. 专用 PAUSE 必须暂停；Continue 恢复；切桌面/锁屏/系统遮罩后回到游戏需手动继续。区分焦点变化与真正后台事件，检查 ES_* 日志；死亡/通关菜单仍正常。
6. 编辑布局：移动按钮、调整大小/透明度、保存、取消、重置、切后台、Continue；确认编辑中不耗弹、不移动，重启后布局保持，多分辨率/安全区不遮挡 PAUSE。
7. 英语问候/姓名/重播、机器人 AI、击败敌人、换弹守恒和存档恢复仍需真机回归。若任何触摸仍导致暂停，附复现录像和完整 ES_* 日志交回 Codex，不宣布修复通过。

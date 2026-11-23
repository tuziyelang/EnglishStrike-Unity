# 安卓验收表（尚未完成真机验证）

首批设备：华为仍兼容安卓 APK 的鸿蒙 4.2 手机、一加 ColorOS 安卓手机。精确型号、芯片、内存及 OS 构建号尚未读取；系统名称不能代替兼容性测试。不要把原生鸿蒙设备的支持情况与鸿蒙 4.2 安卓兼容设备混为一谈。

构建约束：ARM64 / IL2CPP、最低 Android API 26、横屏、首批采用 OpenGL ES 3；不使用 GMS、广告、联网登录或 Supabase。支持是否达成以实机结果为准。

| 验收动作 | 通过标准 | 当前结果 |
| --- | --- | --- |
| APK 签名/架构 | apksigner verify 通过；ARM64 libunity.so/libil2cpp.so 存在 | 待 APK |
| 安装与启动 | 两台设备安装成功，无黑屏、崩溃、粉色材质 | 未测 |
| 多点触屏 | 左摇杆+右视角+开火可同时操作，手指抬起或系统切后台不粘键 | 未测 |
| 战斗 | 射线命中、掩体遮挡、弹药减少、换弹守恒；敌人会移动与反击 | 未测 |
| A 测试场 | 击败 6 个敌人、到撤离标记、奖励只领取一次 | 未测 |
| 存档 | 正常退出、强制结束、重启手机后继续；损坏主存档可恢复备份 | 未测 |
| 画质和温度 | 低/中/高各运行 15 分钟，记录平均与低分位 FPS、卡顿、峰值内存、温度、功耗 | 未测 |
| 30/60 FPS | 中画质先稳定 30FPS；只有实机 60FPS 持续稳定才建议启用 | 未测，不保证 |
| B/C 首关 | 高品质素材、语音、任务、Boss 两阶段、通关读档 | 尚未实现 |

电脑开启 USB 调试后使用（把路径换成实际 APK；只连接自己的测试设备）：

```bash
adb devices
adb shell getprop ro.product.model
adb shell getprop ro.build.version.release
adb shell getprop ro.product.cpu.abilist
adb install -r Builds/EnglishStrike-A.apk
adb logcat -c
adb shell am start -n com.englishstrike.training/com.unity3d.player.UnityPlayerActivity
adb logcat -d > Logs/device-launch.log
```

Unity 可能根据 PlayerSettings 使用另一 Activity；若上述启动失败，以 `adb shell cmd package resolve-activity --brief com.englishstrike.training` 查到的组件为准。本工程未依赖固定 Activity 进行自动验收。Profiler 需要 Development Build；记录温度使用设备可读传感器，不能把没有传感器读数说成“未过热”。

同包名、同签名、递增 versionCode 时用 `adb install -r` 升级可保留应用数据。不要为了安装新版本先卸载；卸载通常会删除存档。正式发布前保存自己的签名密钥，不能把私钥放进公开工程。当前构建脚本使用开发签名，不代表已完成正式发布签名流程。

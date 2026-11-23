# 云构建 #2 场景测试修复
2026-10-18。用户提供日志：CombatIntegrationTests.cs:22 的 LoadSceneAsync 无法加载场景，提示未加入 active build profile/shared scene list。Test run completed, exit code 2。
新增 IPrebuildSetup，在 PlayMode 测试启动前调用原 ProjectBuilder.Generate（仅场景缺失时），并登记 CombatLab 到 EditorBuildSettings.scenes。保留原三项 PlayMode 断言、测试失败阻止构建设置和存档保护。
修改 PlayMode 测试属性、EditMode 测试程序集对 Editor 的引用；新增 Editor-only 测试准备类及 meta。未修改运行时游戏、main 或原有 meta。
此修复独立于 UBA Pre-Export 时序，使用 Unity Test Framework 的 PrebuildSetup；不能将此次源码提交视为测试通过。需重新云构建，核对 ENGLISH_STRIKE_TEST_READY、测试 XML、完整编译及 APK。
尚未运行此补丁的 Unity 编译或测试；没有 APK、签名或真机验证。
参考：https://docs.unity.cn/6000.3/Documentation/Manual/test-framework/reference-setup-and-cleanup.html

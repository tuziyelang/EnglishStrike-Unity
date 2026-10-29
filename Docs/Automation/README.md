# 自动化（免费阶段）使用说明

**本阶段已实现的代码是只读队列、模拟派单和安全门禁；不是全自动 Codex 编程。**

## 手机查看
1. 在 GitHub 打开自动化 Draft PR（它的链接会列在实施报告里）。
2. 打开 Files changed，检查 `Docs/Automation/TASK_QUEUE.json`、`AGENTS.md`、`Docs/Automation/QUALITY_GATES.md`。
3. GitHub Actions → `English Strike | free queue and policy checks` 可以看运行记录（需要工作流已在默认分支并且 Actions 可用）。
4. 如果显示任务 ES-AUTO-001 被“选择”，只是模拟选择，**不是 Codex 已开工**。

## 谁来实际启动？
PR 的质量检查在配置允许时随 PR 事件启动；每30分钟的 cron 只对默认分支生效。当前不允许自动合并 main，因此正式定时检查需用户审核 PR 后另行决定合并。

## 不消耗的额度
- 不调用 Unity Cloud Build。
- 不调用 Codex、OpenAI 或 Muse API。
- 不生成 APK，也不更新现有美术分支。
GitHub Actions 是另一类资源，私有仓库运行会计入自己的免费分钟与账单限制。请核对 GitHub Billing / Actions spending limit，避免免费分钟耗尽后继续计费。

## 未来步骤（当前未实施）
确认免费 GitHub Action 能稳定运行后，再决定是否接入人工触发 Codex、免费自托管 Unity Editor、以及自动报告。每一项都需要另行验证连接与费用。

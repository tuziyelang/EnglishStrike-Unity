# Unity 云端验证可行性报告（待批准，不执行）

核查日期：2026-10-19。仓库：私有 `tuziyelang/EnglishStrike-Unity`；PR #7 保持 Draft。
本次基于审核提交 `5138d51e73901f384f1dc1e8df7bfd60a836c75a`，只增加 CI 配置、测试生命周期入口和证据收集工具，不扩展地图功能。

## 结论

**技术镜像存在，但“仅有 Personal、没有已激活电脑、直接在临时 GitHub runner 免费运行”目前不能认定可行。** 许可、首次工作流登记和 runner 磁盘尚有前提。本次不触发任何 Actions，不拉取大型镜像、不激活许可证、不构建 APK、不使用 Unity Cloud Build、不购买或启用付费服务。

建议优先找 Muse/项目成员是否已有一台可合法使用、经 Hub 激活的 Unity 6000.3.22f1 电脑；由该机器执行，你不必在安卓手机上安装 Editor。是否存在这台机器尚未确认。如果只有手机且无人有可用机器/许可，当前没有已核实的零成本立即执行方案；应先解决这一个前提，而不是反复发起 CI 尝试。

## 1. 镜像核实

Docker Hub 发布页面明确列出：

- `unityci/editor:ubuntu-6000.3.22f1-android-3.2.2`
- 平台 `linux/amd64`，Ubuntu 22.04；页面压缩尺寸约 8.04 GB。
- 单平台 manifest digest：`sha256:4f2c6d45c36be987dd57b8335fab9314e99af5e753c137fc652351e3c0f2093d`。
- 页面还给出 index digest `sha256:5468c4854a9cd41ac72675af86f5a215ecd22373d3db1498b2f1119518363dd8`。工作流固定前者，避免 tag 漂移。

[发布记录](https://hub.docker.com/layers/unityci/editor/ubuntu-6000.3.22f1-android-3.2.2/images/sha256-4f2c6d45c36be987dd57b8335fab9314e99af5e753c137fc652351e3c0f2093d)。这证明存在该版本的已发布镜像，**不等于已成功 docker pull 或启动 Editor**。当前执行环境的代理连接失败，未能直接访问 registry manifest；浏览器可读取上述发布页面。不能将 base 镜像猜测为可用，所以配置暂固定已核实镜像。

镜像包含 Android 模块，但本工作流只运行 Editor 编译/测试/场景生成，没有 Unity Builder、Gradle、IL2CPP 或 APK 步骤。批准运行时只先查询一次 manifest；缺失、限流、网络错误均停止，不自动换版本或重试。

## 2. Personal 许可：官方支持范围与 GameCI 文档的区别

[Unity 6.3 激活方式](https://docs.unity3d.com/6000.3/Documentation/Manual/LicenseActivationMethods.html)明确将 Hub 列为 Personal 激活与返还的唯一方式。[命令行许可管理](https://docs.unity3d.com/6000.3/Documentation/Manual/ManagingYourUnityLicense.html)中的无界面激活流程针对 Pro，不适用于 Personal；[手动激活说明](https://docs.unity3d.com/6000.3/Documentation/Manual/ManualActivationCmdMac.html)也排除 Personal。

[GameCI 当前激活文档](https://game.ci/docs/github/activation/)仍介绍“先在 Hub 本地激活，再把 ULF 和凭据放到 Secrets”的方式。但这不是免 Hub 的首次激活方案，也不能单凭第三方文档确认 Unity 6.3 下跨临时机器移植 Personal 许可已得到许可方支持。

因此本配置：

- **不提供 hosted-Personal 模式**；不生成 Personal ALF，不提取 Personal 序列号，不恢复隐藏网页选项，不改机器身份，也不复制 Personal ULF 到容器。
- `self-hosted-hub`：由有权使用该席位/Personal 的人员，在原生机器通过 Hub 正常激活；runner 与 Editor 使用同一 OS 账号。CI 不登录账号、不导出或移植许可。这条路径仍需确认使用者资格、适用条款、机器/席位和自动化使用权限。
- `hosted-existing-pro`：仅当项目**已经拥有适用且确认允许该 runner 使用的 Pro 序列号授权**时才开放。不是购买建议，也不假设所有 Pro assigned-seat 许可都有可用于 CLI 的序列号。不支持时停止，不能用 Personal 内容填进 `UNITY_SERIAL`。
- 未来若 Unity 明确提供适用于当前账号的官方 Personal CI 方法，再单独审核配置；本次不会把它假定为已解决。

GameCI test-runner 按其文档处理支持的激活/返还。取消或硬超时后不能保证席位立即释放，许可所有者需核对分配状态；不自动再次运行抢占席位。

## 3. GitHub 配额、费用和磁盘

[GitHub Actions 计费](https://docs.github.com/en/billing/concepts/product-billing/github-actions)公布的私有仓库额度按账号计划计算：Free 每月 2,000 分钟/500 MB artifact，Pro 为 3,000 分钟/1 GB；均不是“本项目当前剩余额度”。额度由账号多个仓库共享，实际计划、已用分钟、存储和消费限额，本连接无读取权限，**尚未确认**。

标准 Linux x64 2 核超额价格目前为 **US$0.006/分钟**。单次选择一条路径、单 job 最多 30 分钟：若全部计入超额，runner 时间预算上限约 **US$0.18/次**（不含存储、税费或已有授权成本）。20 分钟仅作算例为 US$0.12，不是本工程测速。已有自托管机器不消耗 GitHub-hosted 分钟，但自身机器/电力/网络及 artifact 存储并非自动免费。

配置不缓存 Library，artifact 保留 3 天、总量限定 100 MiB（场景资源 50 MiB 上限），仅上传必要结果。存储超额公开价格为 US$0.25/GB/月，需按账号实际累计用量计算。GameCI 当前 wrapper 可能缓存其小型 CLI 安装包；不能称为完全没有 cache。未启用更大的 runner 或增加任何存储额度。

[GitHub 私有标准 runner 规格](https://docs.github.com/en/actions/reference/runners/github-hosted-runners)为 Linux x64 2 核、8 GB RAM、14 GB SSD。8.04 GB 压缩镜像加解包层、UPM/Library 可能超出可用空间，冷启动是否能在 25 分钟内结束也未测量。为避免下载后耗尽空间，配置先要求 Docker 文件系统至少 **20 GiB 可用空间**；标准 runner 的最低规格不能保证这一点。若不足立即停止，不自动清理系统、升级付费机器或重跑。后续可在批准前离线核实更小的同版本 base 镜像，或直接使用已有机器。

批准前，账号所有者可用手机浏览器检查：GitHub 个人 Settings → Billing & licensing → Usage / Budgets and alerts（界面名称可能随账号不同）。确认 Actions 余额、Artifacts/Packages 已用存储，设置可用的 **$0 超额预算与停止使用**策略；若界面无法提供硬阻断，不把邮件提醒视为消费上限。不要为了尝试本任务添加付款方式或开启 larger runners。

## 4. 默认分支登记是独立前提

[GitHub 手动运行工作流规则](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow)要求工作流存在于默认分支，才能正常注册首次 `workflow_dispatch`/显示 Run workflow。本仓库默认分支是 main；本配置只提交在 PR #7 的独立分支，**目前不能承诺手机 Actions 页面已有按钮**。

本次不会合并 main、改默认分支、创建验证仓库或试发 dispatch。批准后的选择：

1. 单独审核“仅工作流登记”的 main 变更，不含 PR #7 地图/玩法代码；仍需你另行批准，当前不会创建/合并它。
2. 或经批准使用单独私有验证仓库作为默认分支工作流入口；读取私有源码需要安全授权，当前未创建仓库/令牌。
3. 完全不改 main 的最低成本方案：Muse/成员在已有合法激活机器的隔离 checkout 直接运行原生脚本，交回日志和资源；无需先注册 Actions。

不能通过把触发器改为 push/PR 或临时变更仓库设置绕过这项交接限制。

## 5. 已提交但默认关闭的配置

文件：`.github/workflows/wuhan-validation.yml`。

- 唯一事件为 `workflow_dispatch`，无 push、pull_request、schedule、repository_dispatch、workflow_call。
- 必须人工勾选本次执行、许可确认、预算检查；都默认 false。
- 必须配置 `ES_WUHAN_CI_ENABLED=true`、与许可匹配的 `ES_WUHAN_LICENSE_MODE` 和完整的 `ES_WUHAN_APPROVED_SHA`。未设置时 job 直接跳过；本次没有配置这些变量。
- `target_sha` 必须与批准 SHA 相同，检出后再次核对 HEAD 和干净状态，证据校验本次 run/attempt/SHA，拒绝旧运行残留；不跟随最新分支、不允许运行任意未审查代码。
- 原生路径还需 `ES_UNITY_EDITOR_PATH` 与专用 Linux x64 runner 标签 `unity-6000.3.22f1-hub`。尚未注册任何 runner。
- 仅首次 run attempt 允许执行，禁用通过 Re-run 自动再次消耗；同组排队、不自动取消正在返还许可的任务。并发手动发起多个新 run 仍是多次执行，操作人员只批准一次。
- checkout、upload-artifact、GameCI action 均固定审核过的 commit SHA；GameCI CLI 固定 v0.1.72，镜像固定 digest。只授予 contents:read，checkout 不持久化凭据，不给测试步骤发布 checks/提交资源的写权限。
- 不启用覆盖率，避免额外包和计算；不跑 PlayMode，因此也不调用现有生成 CombatLab 的测试 fixture。

托管 Pro 路径**仅**在 GitHub Settings → Secrets and variables → Actions → Secrets 配置 `UNITY_EMAIL`、`UNITY_PASSWORD`、`UNITY_SERIAL`，不能放 Repository Variables、YAML 常量、Issue、PR、聊天或提交中。当前无这些凭据被读取或配置。工作流不需要手动提供 GitHub PAT，checkout 使用 GitHub 提供的临时 token。原生路径依赖机器原有 Hub 会话，不把密码或许可文件加入仓库/Actions artifact。

## 6. 真实运行后的验收与交付

一次 Unity EditMode 会话完成脚本编译后，CI 专用 SetUpFixture 先调用 CompileGate，执行原有 **24 项**测试，再调用武汉场景生成/保存/重开验证；只有命令参数 `-esWuhanSceneValidation` 才启用这些 hooks。没有新增测试题数或游戏功能。普通交互 Test Runner 不触发场景生成。

收集器必须同时看到：

- 6000.3.22f1 实际到达编译入口的标记。
- Unity NUnit XML 恰好 24 项通过，且整个 suite 通过（不能掩盖 teardown 失败）。
- 实际 `WuhanValidation.json` 通过、无错误/缺脚本，完整 67 栋建筑及实际道路/三角形统计。
- 保存的 WuhanSample、meta、持久网格与材质资源和 Editor 日志。

缺任何一项都报告失败，不能用 exit 0 或空结果代替。通过后 artifact 包括批准的源码 SHA、脱敏日志/XML、实际统计、场景资源及 SHA256 清单。失败时只交付可用诊断，不发布半成品场景。先作为 artifact 交回，**不自动提交生成资源、不自动合并代码**。

采用文件白名单，不上传 Library、UserSettings、完整工作区、激活日志/ULF/ALF、账号目录或私钥；对已知 Secrets 和认证会话行脱敏。硬超时/突然断连可能导致 artifact 不完整，届时明确报告，不重跑补齐。Headless 场景结构通过仍不是 Editor 视觉截图、安卓触摸或真机性能验证。

## 7. 本次实际验证与等待事项

本次只执行了本地 YAML/脚本和证据收集器检查，包含模拟 XML 的失败路径测试，**不是 Unity 结果**：

```sh
PYTHONDONTWRITEBYTECODE=1 python Tools/WuhanCI/test_configuration.py
bash -n Tools/WuhanCI/run-native.sh
```

12/12 配置测试通过；日志见 `Validation/ci-configuration-tests.log`。未启动容器、Unity、Actions 或 APK 构建，无实际场景资源与统计交付。PR #7 仍 Draft，原有修复、玩法、main 和 Muse 分支保留。

推荐审批顺序：先确认 Muse/成员是否已有合法激活机器；若有，批准一次该机器的原生验证即可。若没有，再确认已有适用 CI 授权及免费 runner 资源是否足够；两项均未满足时暂停，向 Unity 核实官方 Personal CI 路径，避免为不确定激活反复消耗额度。本报告和工作流配置不构成执行批准。

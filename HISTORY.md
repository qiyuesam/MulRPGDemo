# MulRPGDemo AI 工作历史

本文件是项目的永久、只追加（append-only）工作记录。所有参与本项目的 AI 在开始工作前都必须阅读本文件，并在本次工作结束前追加一条记录，用于说明修改点、修改思路、验证结果以及遗留问题。

## 强制规则

1. 本文件只允许在末尾追加内容，禁止删除、覆盖、改写、移动、合并或重新排序任何已有内容。
2. 已有记录即使存在错误，也不得直接修改。需要纠正时，必须在文件末尾追加“更正记录”，并明确引用原记录 ID、错误内容和更正结论。
3. 对本文件规则的调整同样只能通过在末尾追加“规则补充”完成，不得修改本节已有文字。
4. 每次 AI 工作都必须追加记录，包括代码、场景、Prefab、资源、配置、测试、文档修改，以及仅分析但未修改文件的工作。
5. 记录必须同时描述“改了什么”和“为什么这样改”，不能只罗列文件名或提交结果。
6. AI 不得隐瞒失败的尝试、未完成事项、测试失败、已知风险或未经验证的假设。
7. 不得在记录中写入密码、密钥、Token、个人隐私或其他敏感信息。
8. 如果同一任务由多个 AI 处理，每个 AI 都要追加自己的工作记录，并引用相关的既有记录 ID。
9. 对仓库的实际修改与本文件记录应处于同一次工作中；完成修改却未追加历史记录，视为任务未完成。
10. 记录使用项目可读的相对路径；时间使用 `Asia/Shanghai` 时区，格式为 `YYYY-MM-DD HH:mm`。

## 记录 ID 规则

普通记录使用：`HISTORY-YYYYMMDD-NNN`

- `YYYYMMDD`：记录日期。
- `NNN`：当天从 `001` 开始递增的三位序号。
- 新记录追加前，必须检查当天已有记录，避免 ID 重复。

更正记录使用：`CORRECTION-YYYYMMDD-NNN`。

规则补充使用：`RULE-YYYYMMDD-NNN`。

## 统一记录模板

追加记录时复制下面的结构，并填写所有字段。没有对应内容时填写“无”，不要删除字段。

```markdown
## HISTORY-YYYYMMDD-NNN

- 时间：YYYY-MM-DD HH:mm（Asia/Shanghai）
- 执行者：AI 名称或会话标识
- 任务：本次工作的目标
- 关联记录：无，或相关 HISTORY/CORRECTION ID

### 修改思路

说明问题判断、设计依据、主要取舍，以及为什么采用当前方案。

### 修改点

- `相对路径`：说明具体修改内容。
- 如果没有修改文件，明确写“无文件修改”，并说明本次分析产生的结论。

### 验证

- 列出实际执行的检查、测试及结果。
- 没有运行验证时，写明“未运行”，并说明原因。

### 风险与后续

- 说明已知风险、限制、待办事项或建议的下一步。
- 没有时填写“无”。
```

## 历史记录

## HISTORY-20261112-001

- 时间：2026-11-12（Asia/Shanghai）
- 执行者：Codex
- 任务：建立项目级 AI 工作历史文档和只追加记录规范。
- 关联记录：无

### 修改思路

在项目根目录建立统一入口，使后续参与项目的 AI 能在开始工作前看到记录要求。使用只追加规则保留完整决策轨迹；错误通过新增更正记录处理，规则变化通过新增规则补充处理，从而避免历史被覆盖或重写。

### 修改点

- `HISTORY.md`：新增 AI 工作记录要求、禁止操作、记录 ID 规则、统一模板及首条建档记录。

### 验证

- 确认创建前项目中不存在同名或大小写变体的 History 文档。
- 确认未修改当前工作区中已有的脚本改动。

### 风险与后续

- 当前仓库没有发现 `AGENTS.md`。仅创建 `HISTORY.md` 依赖后续 AI 主动读取；若需要让兼容仓库指令的 AI 自动遵守，应后续新增项目级 `AGENTS.md`，并在其中要求先读取和追加本文件。

## CORRECTION-20261112-001

- 时间：2026-11-12 19:21（Asia/Shanghai）
- 执行者：Codex
- 更正对象：`HISTORY-20261112-001`

### 错误内容

原记录的时间只写为 `2026-11-12（Asia/Shanghai）`，没有包含强制规则要求的小时和分钟。

### 更正结论

`HISTORY-20261112-001` 的准确记录时间为 `2026-11-12 19:21（Asia/Shanghai）`。遵循只追加规则，保留原记录并通过本条更正，不回改原文。

## HISTORY-20261112-002

- 时间：2026-11-12 19:22（Asia/Shanghai）
- 执行者：Codex
- 任务：建立项目级 AI 工作规范，并强制关联只追加历史记录流程。
- 关联记录：`HISTORY-20261112-001`、`CORRECTION-20261112-001`

### 修改思路

使用工具和仓库通常能够自动识别的根目录文件名 `AGENTS.md`，让后续 AI 在进入项目时获得统一约束。规范覆盖开始前检查、工作范围、Unity 项目边界、网络权威原则、验证要求和完成检查，并将追加 `HISTORY.md` 设为任务完成的必要条件。

### 修改点

- `AGENTS.md`：新增适用于整个仓库的 AI 工作规范，要求先阅读历史、保护已有修改、按授权范围工作、执行可靠验证，并在结束前追加历史记录。
- `HISTORY.md`：仅在文件末尾追加本次工作记录，未修改任何已有记录。

### 验证

- 确认创建前仓库内不存在 `AGENT.md`、`Agent.md` 或 `AGENTS.md`。
- 检查新文件内容包含 `HISTORY.md` 只追加约束和完整的任务完成流程。
- 检查工作区状态，确认已有的四个脚本修改仍被保留且未被本次工作改动。

### 风险与后续

- `AGENTS.md` 能被遵循通用仓库指令约定的 AI 自动识别；不支持该约定的工具仍需人工要求其先阅读本文件和 `HISTORY.md`。

## HISTORY-20261119-001

- 时间：2026-11-19 17:53（Asia/Shanghai）
- 执行者：Codex
- 任务：分析为项目制作函数与事件调用关系图工具的可行性和实施边界。
- 关联记录：`HISTORY-20261112-002`

### 修改思路

先检查项目规模、Unity 与网络框架版本、现有事件及 RPC 使用方式，再判断图分析需要覆盖的调用语义。项目目前约有 68 个业务 C# 脚本，并同时存在普通方法调用、Unity 生命周期、C# `Action/event`、`UnityEvent`、协程以及 Netcode for GameObjects 的 ServerRpc/ClientRpc；因此建议第一阶段实现基于源码的静态关系图，并将不同调用类型和客户端/服务器权威边界分别标色，第二阶段再叠加运行时次数、耗时和真实触发路径。

### 修改点

- 无业务代码、场景或资源修改。
- `HISTORY.md`：仅在文件末尾追加本次可行性分析记录。
- 分析结论：可实现 Unity Editor 内的调用关系查看器；最小可用版本应支持方法调用、事件订阅与触发、Unity 生命周期入口、RPC 方向、节点过滤、上下游展开和双击跳转源码，避免直接绘制全项目全量图造成信息噪声。

### 验证

- 完整阅读根目录 `HISTORY.md`，并检查根目录仅存在一份 `AGENTS.md`。
- 执行 `git status --short --branch`，确认工作区原有 `CombatSystem.cs`、`HybridMotionTypes.cs`、`PlayerController.cs`、`PlayerMotor.cs` 修改以及未跟踪的 `AGENTS.md`、`HISTORY.md`；本次未改动这些业务脚本。
- 检查 `Packages/manifest.json` 与 `ProjectSettings/ProjectVersion.txt`，确认项目使用 Unity 2022.3.17f1c1、Netcode for GameObjects 1.7.1 和 UI Toolkit/Visual Scripting 等相关包。
- 使用 `rg` 扫描 `Assets/Scripts/**/*.cs`，确认存在 68 个脚本，并实际发现 `Action/event`、`UnityEvent`、生命周期方法、ServerRpc/ClientRpc、事件订阅/退订和 `Invoke` 等关系类型。
- 未运行 Unity 编译或场景测试：本次仅进行设计分析，没有修改可执行代码、场景或资源。

### 风险与后续

- 纯静态分析无法完整解析反射、字符串式调用、Inspector 中序列化的 `UnityEvent`、运行时动态订阅和接口的实际派发对象，需要通过场景/Prefab 扫描及可选运行时追踪补足。
- Unity 2022 中可使用的实验性 GraphView API 存在长期维护风险；正式实现前应在 GraphView 与自建 UI Toolkit 图画布之间做一次小型技术验证。
- 若继续实施，建议先以战斗输入链路作为纵向样例，验证客户端意图、ServerRpc、服务器权威处理、事件通知和 ClientRpc 的分层展示，再扩展到全项目索引。

## HISTORY-20261119-002

- 时间：2026-11-19 18:31（Asia/Shanghai）
- 执行者：Codex
- 任务：连接并验证当前 `MulRPGDemo` Unity Editor 的 MCP 会话。
- 关联记录：`HISTORY-20261119-001`

### 修改思路

按照 Unity MCP 的资源优先流程，先检查自定义工具和运行实例，再将会话显式固定到项目名及根路径均匹配的唯一编辑器实例，最后读取项目信息和编辑器状态确认连接可用于后续操作。此次任务仅建立和验证连接，不改动业务代码、场景或资源。

### 修改点

- 无业务代码、场景或资源修改。
- `HISTORY.md`：仅在文件末尾追加本次 Unity MCP 连接记录。
- Unity MCP 会话：将当前会话的活动实例设为 `MulRPGDemo@4957eeb33f3224b7`。

### 验证

- 读取 `mcpforunity://instances`，确认仅有一个已连接实例，项目名为 `MulRPGDemo`，Unity 版本为 `2022.3.17f1c1`。
- 调用 `set_active_instance` 成功将会话固定到 `MulRPGDemo@4957eeb33f3224b7`。
- 读取 `mcpforunity://project/info`，确认项目根路径为 `E:/Unity Program/MulRPGDemo`，目标平台为 `StandaloneWindows64`。
- 读取 `mcpforunity://editor/state`，确认活动场景为 `Assets/Scenes/Game.unity`，编辑器空闲、未进入 Play Mode、未在编译或刷新资源，且 `ready_for_tools=true`、无阻塞原因。
- 检查 `git status --short`，确认原有四个业务脚本修改和未跟踪文件仍存在，未被本次连接操作覆盖或清理。

### 风险与后续

- MCP 连接依赖 Unity Editor 与 MCP Bridge 持续运行；若编辑器关闭、域重载或会话重启，后续操作前需重新检查实例和编辑器状态。

## HISTORY-20261119-003

- 时间：2026-11-19 18:34（Asia/Shanghai）
- 执行者：Codex
- 任务：读取并概括项目最新工作历史。
- 关联记录：`HISTORY-20261119-002`

### 修改思路

完整读取根目录 `HISTORY.md`，以文件末尾的既有记录作为“上次历史”，并核对工作区状态，避免把当前查询产生的新记录误当成用户希望回顾的前次工作。

### 修改点

- 无业务代码、场景或资源修改。
- `HISTORY.md`：仅在文件末尾追加本次历史读取记录。
- 读取结论：上次工作已成功连接并验证 `MulRPGDemo` 的 Unity MCP 会话，活动场景为 `Assets/Scenes/Game.unity`，当时编辑器处于可用且无阻塞状态。

### 验证

- 完整读取 `HISTORY.md`，确认追加前的最新记录为 `HISTORY-20261119-002`。
- 执行 `git status --short`，确认原有四个业务脚本修改及未跟踪的 `AGENTS.md`、`HISTORY.md` 仍存在；本次未触碰业务文件。
- 未运行 Unity 编译或场景测试：本次仅读取和概括历史，没有修改可执行代码、场景或资源。

### 风险与后续

- `HISTORY-20261119-002` 记录的是当时的 MCP 状态；若要继续操作 Unity，应重新读取实例与编辑器状态确认连接仍然有效。

## RULE-20261119-001

- 时间：2026-11-19 18:40（Asia/Shanghai）
- 执行者：Codex
- 规则主题：将 `HISTORY.md` 的记录条件收敛为仅业务代码修改时写入。
- 关联记录：`HISTORY-20261112-001`、`HISTORY-20261112-002`、`HISTORY-20261119-001`、`HISTORY-20261119-002`、`HISTORY-20261119-003`

### 规则补充

自本条规则起，`HISTORY.md` 不再要求每次 AI 工作都追加普通记录。仅当本次工作实际修改了项目业务代码时，才必须追加 `HISTORY-YYYYMMDD-NNN` 记录；未修改业务代码时不得追加普通工作记录。

“业务代码”指项目自有、直接实现或改变游戏运行逻辑或项目工具行为的 C# 源码，通常位于 `Assets/Scripts/`。纯分析、咨询、代码阅读、MCP 连接或状态检查，以及仅修改文档、场景、Prefab、资源、配置、测试文件，不触发普通历史记录。

历史纠错和规则变更属于例外：即使没有修改业务代码，仍可分别追加 `CORRECTION-YYYYMMDD-NNN` 或 `RULE-YYYYMMDD-NNN`。一旦触发记录，既有的只追加约束、模板、时间格式、内容完整性和敏感信息限制继续有效。

本条规则取代文件前文及既有记录中“每次 AI 工作均须记录”“仅分析或未修改文件也须记录”“修改任意仓库文件均须记录”等与本条冲突的要求；不追溯删除或改写已有历史。

### 本次同步修改

- `AGENTS.md`：将强制记录流程改为仅业务代码修改时触发，并同步调整完成检查。
- `HISTORY.md`：只在文件末尾追加本规则补充，未改写任何既有内容。

### 验证

- 完整读取修改前的 `HISTORY.md` 与 `AGENTS.md`，确认旧规则及只追加约束。
- 确认本规则明确了触发条件、不触发场景、业务代码范围、例外记录类型及对冲突旧规则的取代关系。
- 检查工作区状态，确认原有四个业务脚本修改仍被保留，本次未修改这些业务代码。

### 风险与后续

- “直接实现或改变游戏运行逻辑或项目工具行为”是业务代码判断边界；若某个非 `Assets/Scripts/` 的 C# 文件承担同等职责，也应按业务代码处理并记录。

## HISTORY-20261119-004

- 时间：2026-11-19 18:53（Asia/Shanghai）
- 执行者：Codex
- 任务：实现 Unity Editor 内的函数、事件与 RPC 静态调用关系图工具。
- 关联记录：`HISTORY-20261119-001`、`RULE-20261119-001`

### 修改思路

采用 Editor-only 的源码静态索引器和自绘 IMGUI 画布，避免依赖 Unity 2022 中实验性的 GraphView API。索引分为声明发现和关系解析两阶段：先建立类型、方法、生命周期、RPC 与委托事件节点，再依据接收者类型、方法名和参数数量保守解析调用；无法唯一确定的全局同名调用不强行连边，以降低误报。界面以单个焦点节点为中心按层展示上下游，避免一次绘制全项目导致信息噪声。

### 修改点

- `Assets/Editor/CallGraph/CodeCallGraphModel.cs`：新增节点、边、类型枚举及去重后的图数据模型。
- `Assets/Editor/CallGraph/CSharpCallGraphIndexer.cs`：新增轻量 C# 词法扫描和两阶段索引，支持普通方法调用、Unity/Netcode 生命周期、`ServerRpc`/`ClientRpc` 方向、委托事件订阅/触发、协程内嵌调用和字符串式 `Invoke`。
- `Assets/Editor/CallGraph/CodeCallGraphWindow.cs`：新增 `Tools/Code Call Graph` 窗口，提供搜索、节点类型过滤、调用/事件/RPC 边过滤、调用者与被调用者切换、1–6 层扩展、平移缩放、颜色图例及双击跳转源码。
- `Assets/Editor/CallGraph.meta`、`Assets/Editor/CallGraph/*.meta`：由 Unity 导入新目录和脚本时自动生成的资源元数据。
- `HISTORY.md`：仅在文件末尾追加本次业务工具代码修改记录。

### 验证

- 使用 Unity MCP 对 3 个新增脚本执行标准级 `validate_script`，结果均为 0 错误、0 警告。
- 触发 Unity 脚本刷新与编译并等待域重载完成；编辑器返回 `ready_for_tools=true`、无阻塞原因，最终 Console 检查为 0 条错误。
- 在 Unity Editor 内直接执行索引器：成功扫描 `Assets/Scripts` 下 68 个脚本，生成 611 个节点和 749 条关系，耗时约 86 ms，解析警告为 0。
- 节点分类实测为 426 个普通方法、115 个生命周期方法、13 个 ServerRpc、5 个 ClientRpc、52 个事件；边分类实测为 664 条普通调用、13 条发往服务器 RPC、5 条发往客户端 RPC、32 条事件订阅、35 条事件触发。
- 抽查战斗链路，确认能解析 `PlayerController.Update` 到移动/攻击意图、`PlayerMotor.ProcessAttackIntent` 到 `CombatSystem.HandleAttackCommand`、攻击时间线与伤害结算、`CombatSystem.OnCombatResolved` 事件触发，以及 `CombatSystem.StartAttack` 到 `PlayAttackOwnerClientRpc`。
- 抽查 RPC 方向，确认 `PlayerMotor.QueueCommandForSend -> SubmitInputBatchServerRpc` 标记为发往服务器，`PlayerMotor.SendPredictionStatePacket -> ReceivePredictionStateClientRpc` 标记为发往客户端。
- 通过 Unity 打开 `Code Call Graph` 窗口并读取编辑器窗口列表，确认窗口类型和标题存在；窗口打开后 Console 无错误。
- 未运行 Play Mode、Host 或独立客户端测试：新增内容仅存在于 `Assets/Editor`，不参与玩家构建，也未修改运行时网络逻辑。

### 风险与后续

- 当前解析器是保守的静态启发式分析，无法完整解析反射、Inspector 序列化的 `UnityEvent`、运行时动态订阅、复杂泛型调用、接口实际派发对象及无法唯一确定的同名重载；这些关系需要后续场景/Prefab 扫描或运行时追踪补足。
- 索引在窗口打开或点击 `Rebuild Index` 时重建，当前未监听每次脚本导入自动刷新，以避免频繁扫描影响编辑体验。
- 编译刷新期间 MCP Bridge 曾产生一次自身 WebSocket 未初始化警告并自动恢复；该警告来自 MCP 包而非本工具，恢复后编辑器状态和 Console 错误检查均正常。

## HISTORY-20261119-005

- 时间：2026-11-19 19:08（Asia/Shanghai）
- 执行者：Codex
- 任务：修复代码调用关系图的搜索交互，将窗口 UI 全面中文化，并避免默认显示孤立节点。
- 关联记录：`HISTORY-20261119-004`

### 修改思路

将原本拥挤且无标签的单行工具栏拆为两行，使搜索框、定位动作和关系筛选保持清晰可用。搜索继续即时过滤左侧列表，同时增加 Enter/“定位”直接聚焦首个最佳匹配结果、“×”清空和无结果提示。默认焦点不再选取字母排序后的第一个生命周期函数，而是优先选择关联数最多且非孤立的生命周期节点，避免初次打开只看到一个函数。

### 修改点

- `Assets/Editor/CallGraph/CodeCallGraphWindow.cs`：将窗口标题、菜单项、工具栏、筛选项、状态统计、侧栏说明、空状态、警告、节点类型、操作提示和图例改为中文。
- `Assets/Editor/CallGraph/CodeCallGraphWindow.cs`：新增明确的搜索标签、即时过滤、清空按钮、定位按钮、Enter 定位、精确/前缀/包含匹配优先级和未找到提示。
- `Assets/Editor/CallGraph/CodeCallGraphWindow.cs`：新增“视图复位”，并将默认焦点改为关联度最高的非孤立生命周期节点，修复首次打开只显示 `ArmorData.OnValidate` 单节点的问题。
- `HISTORY.md`：仅在文件末尾追加本次项目工具代码修改记录。

### 验证

- 对修改后的 `CodeCallGraphWindow.cs` 执行两次标准级 `validate_script`，结果均为 0 错误、0 警告。
- 两次触发 Unity 脚本刷新与编译并等待域重载完成；编辑器恢复为 `ready_for_tools=true`，最终 Console 检查为 0 条错误。
- 在 Unity 内通过反射执行窗口搜索流程：输入 `PlayerController.Update` 后正确聚焦 `PlayerController.Update`，该节点具有 7 条上下游关系；索引仍为 611 个节点、749 条关系。
- 验证重建后的默认焦点为 `PlayerMotor.OnNetworkDespawn`，具有 8 条上下游关系，不再是零关系的孤立节点。
- 读取 Unity 编辑器窗口状态，确认窗口标题为“代码调用关系图”；扫描窗口源码中的可见英文旧文案，仅剩内部控件名和 Unity 内置样式名，不属于用户界面文本。
- 第一次反射测试误用了不存在的 `UnityEditor.Resources`，导致临时执行代码编译失败；随后改用 `UnityEngine.Resources`，相同验证成功。该失败仅发生于内存测试代码，没有修改项目文件或影响 Unity 项目编译。
- 尝试使用 Windows 界面控制实际截图并输入搜索词，但 Unity 主窗口在 Windows 层处于最小化状态，工具无法绑定截图；未强行恢复窗口。搜索输入行为改由 Unity 内部反射调用和状态读取验证。
- 未运行 Play Mode、Host 或独立客户端测试：修改仅涉及 Editor-only 工具界面和交互，不影响运行时网络逻辑。

### 风险与后续

- 搜索会即时过滤左侧列表，按 Enter 或点击“定位”才会改变画布焦点；此行为在界面说明和按钮中已明确。
- 因 Unity 主窗口最小化，未完成截图级视觉验收；用户恢复 Unity 窗口后可直接从 `Tools/代码调用关系图` 检查实际排版。
- 编译刷新期间 MCP Bridge 仍会短暂产生自身 WebSocket 未初始化警告并自动恢复；该警告来自 MCP 包，与本工具无关。

## HISTORY-20261120-001

- 时间：2026-11-20 07:03（Asia/Shanghai）
- 执行者：Codex
- 任务：配置项目玩家的大剑和太刀 Animator，并验证联机动画播放。
- 关联记录：RULE-20261119-001

### 修改思路

让玩家共用一套移动和攻击状态。太刀沿用基础动作，大剑使用 Override Controller 替换待机、走跑和普通攻击。大剑采用原包四连段，太刀采用已有的第一套五连段，武器数据使用实际 Clip 时长。攻击动画由服务器连段序列触发，连段归零后返回移动。服务器向观察者同步装备武器的物品 ID，供各端选择正确的动画，伤害和连段窗口沿用现有服务器时间轴。

### 修改点

- `Assets/Animation/PlayerAnimatorController.controller`：以 Locomotion 为默认状态，添加 Attack01 至 Attack05 和按 ComboIndex 归零返回移动的过渡。
- `Assets/Animation/GreatSword.overrideController`、`Assets/Animation/Katana.overrideController`：配置两套武器的动画映射。
- `Assets/Item/Data/item14.asset`、`Assets/Item/Data/item15.asset`、`Assets/Item/Database/ItemDatabase.asset`、`Data/Tables/items.csv`：注册大剑和太刀，设置四段及五段攻击数据。两件武器的初始属性与图标取自现有铁剑。
- `Assets/Scripts/Equipment/Equipment.cs`：同步服务器确认的可见武器 ID。
- `Assets/Scripts/Player/PlayerAnimation.cs`、`Assets/Scripts/Combat/CombatSystem.cs`：将武器 Override Controller 切换移至动画组件，按攻击序列播放匹配的状态。CombatSystem 继续推进服务器判定。

### 验证

- Unity 2022.3.17f1c1 重新导入并编译通过，最终 Console 为 0 条错误。检查了 Player Prefab 的 Animator 绑定、5 个攻击状态的 Motion 和返回过渡，以及武器配表的 Clip 时长。
- Windows 独立 Host 和客户端在本机回环下验证通过，零人为延迟、抖动和丢包。两端都观察到大剑四段和太刀五段播放，并返回移动。两端的首段来自各自角色输入，续段由测试程序在服务器连段窗口内触发。
- 双向模拟单程 45 ms、抖动 ±12 ms、目标丢包率 2%（实测 9/477）时，由服务器启动的两套攻击在双方均完整播放并返回移动。单程 25 ms、抖动 ±8 ms、目标丢包率 2%，以及单程 45 ms 的输入测试中，独立客户端发起的太刀首段未进入服务端判定，完整输入链路未通过。未改动该输入传输。
- 启动批处理因项目已打开而失败，随后通过已连接的 Unity MCP 执行编辑器配置。临时验证脚本和场景已移除，构建造成的文本字体资源与 Unity 服务设置变动已还原。任务相关的已跟踪文件通过 git diff --check。

### 风险与后续

- 验证使用无图形独立构建，过程中出现无图形模式的 Shader 提示及移动预测位置校验警告。结果覆盖 Animator 和联机播放，尚未评估手部握姿、脚滑和位移精度。
- 命中点使用项目现有默认比例，仍需按各招式的出手帧校准。
- 两件武器已注册进物品数据库，当前没有游戏内获取来源或玩家武器模型挂载。独立客户端在模拟网络下的输入问题仍需单独诊断。

## HISTORY-20261120-002

- 时间：2026-11-20 10:24（Asia/Shanghai）
- 执行者：Codex
- 任务：构建并启动本机无头服务器，为客户端联机攻击测试提供可配置入口。
- 关联记录：HISTORY-20261120-001

### 修改思路

在现有 Game 场景和 Netcode 会话层加入 StartServer 入口，复用连接审批、客户端所有权与刷玩家流程。专用启动默认监听回环地址，只有显式指定时才发放测试武器或记录攻击输入。纯服务器关闭场景里的预览玩家，独立客户端在自己的联网角色就绪后也隐藏未生成的预览玩家，避免它参与碰撞。当前 Unity 缺少 Windows Dedicated Server 构建模块，采用 Windows Player 构建和 -batchmode -nographics -server 启动方式。

### 修改点

- `Assets/Scripts/Manager/DedicatedServerOptions.cs`、`Assets/Scripts/Manager/GameManager.cs`：解析监听地址、端口、测试武器 ID 和攻击追踪选项，支持启动失败以非零状态退出。
- `Assets/Scripts/Manager/GameFlowController.cs`、`Assets/Scripts/Manager/NetworkSessionController.cs`：添加独立服务器模式与 StartServer 路径。
- `Assets/Scripts/Player/PlayerSpawner.cs`：为加入的客户端创建玩家并按选项正式装备，处理场景预览角色。
- `Assets/Scripts/Player/PlayerMotor.cs`：按需记录攻击输入的客户端 tick、服务器 tick、过期和开始结果。
- `Assets/Editor/DedicatedServerBuild.cs`、`Tools/Start-DedicatedServer.ps1`：提供编辑器构建与 PowerShell 启动，返回服务端 PID 和日志路径。

### 验证

- Unity 2022.3.17f1c1 构建 Windows 播放器成功，使用 PowerShell 启动脚本确认监听 127.0.0.1:7777，日志显示 Null Graphics Device。
- 独立 Windows Client 在本机回环成功连接纯服务器，服务端主动装备 item15，场景仅有一个活动玩家。服务端确认遥控攻击序列为 1，客户端进入 Attack01 并播放太刀修正 Clip。
- 单独的 Windows Host 回归通过，场景仅有一个活动玩家。Host 正常装备 item14 并播放大剑修正 Clip。两条联机验证均未模拟延迟、抖动或丢包。
- 测试客户端断开后无头服继续运行。临时验证脚本已移除，相关源文件通过 git diff --check，最终 Unity Console 为 0 条错误。

### 风险与后续

- Windows Player 构建包含图形资源，运行时使用无图形模式。此配置适用于本机联机调试。
- 弱网条件下的攻击输入仍待验证，服务端攻击日志可用于区分过期输入和已开始的攻击。当前测试武器仅用于本次显式指定的进程。

## HISTORY-20261120-003

- 时间：2026-11-20 10:35（Asia/Shanghai）
- 执行者：Codex
- 任务：为本机无头服务器提供可停靠的 Unity 管理和日志窗口。
- 关联记录：HISTORY-20261120-002

### 修改思路

在 Unity Editor 内管理已有的 Windows 服务端进程和日志，复用同一个服务端构建和启动参数。通过可执行文件路径、PID 和启动时间识别进程，通过项目的日志文件名匹配启动批次。将端口和武器选项留在启动配置，应用配置时重启对应进程。增量读取服务端 UTF-8 日志，显示在线客户端数量、开始攻击和过期输入记录的计数。

### 修改点

- `Assets/Editor/DedicatedServerConsoleWindow.cs`：新增 Tools → 联机 → 无头服务器控制台，提供接管、启动、停止、应用配置并重启、复制地址、实时筛选和打开日志。
- `Assets/Editor/DedicatedServerBuild.cs`：构建与控制台共用发布可执行文件路径。

### 验证

- Unity 2022.3.17f1c1 编译和域重载后 Console 为 0 条错误。
- 在主项目 Unity 内打开实际窗口并接管已有的 127.0.0.1:7777 服务端。验证了太刀测试配置、攻击开始计数和攻击筛选，随后用新窗口复核自动接管。
- 在本机回环的独立临时端口验证窗口启动、换端口和武器配置后重启、停止。原 7777 服务端在验证结束后仍在运行。
- 本次变动仅在 Editor 工具层。未执行游戏网络回归或注入延迟、抖动和丢包。

### 风险与后续

- 启动配置在新进程生效，停止或重启会断开对应服务端的客户端。
- 自动日志关联适用于通过本项目启动脚本或控制台生成的标准命名日志。过期计数反映日志记录条数。

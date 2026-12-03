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

## HISTORY-20261127-001

- 时间：2026-11-27 12:05（Asia/Shanghai）
- 执行者：Codex
- 任务：按矿区怪物系统方案实现单人及双人 PvE 首版，完成联机、弱网及容量验证。
- 关联记录：HISTORY-20261120-001、HISTORY-20261120-002、HISTORY-20261120-003

### 修改思路

矿区从现有矿工公告板向外布置。先使用用户确认的占位模型和表现，保留可独立替换的 Prefab 视觉子节点。沿用玩家攻击 Tick 时间线和任务、背包入口，使用共享伤害入口对接独立的怪物生命、招式和刷怪生命周期。本地和联机使用同一套怪物规则。联机由服务器结算伤害、参与资格、任务进度和个人掉落。弱网下，攻击输入可在原 Tick 之后最多 15 Tick 内按当前服务器时间处理，移动、跳跃及 Root Motion 仍按各自原始 Tick 处理。客户端断线后在 NGO 完成会话清理时恢复本地模式。

### 修改点

- Assets/Scripts/Enemy/ 与 Assets/Enemy/：接入木桩、矿洞游荡者、碎岩投掷者及矿坑守卫。实现导航与巡逻、仇恨和脱战、近战和固定落点预警、50% 血量阶段切换、世界血条、死亡和刷新。网络快照包括生命、阶段、出生序号和当前招式。
- Assets/Scripts/Combat/CombatDamage.cs、CombatSystem.cs 及 Assets/Scripts/Player/PlayerStats.cs：共用受击与伤害结算，接入持续伤害和反伤归因，矿区内使用玩家与怪物阵营规则。
- Assets/Scripts/Enemy/EnemyLoot.cs、EnemyLootMarker.cs 及 Assets/Prefabs/Player.prefab：个人掉落由服务器按参与者发放。领取校验归属、距离、存活和有效期。整批检查背包容量，支持释放空间后重试。
- Assets/Scenes/Game.unity、Assets/DefaultNetworkPrefabs.asset 及 Assets/Quest/：布置矿区、烘焙导航和配置四个刷怪点，注册四个 Prefab，将三个击杀目标配置为矿工公告板任务「肃清矿道」。
- Assets/Scripts/Player/PlayerMotor.cs、Assets/Scripts/Manager/GameFlowController.cs 和 NetworkSessionController.cs：补处理稍晚到达的攻击并按 Tick 去重，修复独立客户端断线后模式未重置的问题。
- Assets/Editor/MineEncounterValidator.cs：增加 Tools → 联机 → 检查矿区配置，检查怪物与掉落配表、网络注册和哈希、实体碰撞体、出生与巡逻点。

### 验证

- Unity 2022.3.17f1c1 的 Windows 独立发行构建成功，0 个构建错误。最终编译后检查 Unity Console，0 条错误。矿区配置检查返回 0 个问题，样例导航路径为 PathComplete。图形模式确认了占位守卫血条及橙色地面预警。
- 本地模式验证两种武器均可打中木桩、守卫进入第二阶段、持续伤害击杀后只结算一次、木桩满血刷新、三项击杀计数、接取及交付任务。验证背包装满时整批拒绝、超距及无效领取拒绝、腾出空间后重复请求只入包一次。Local → Host → Local 清除前一模式实例并恢复至四只怪物。
- 零人为延迟、抖动、丢包的本机回环验证了 Host 与独立客户端攻击，独立客户端 3/3 起手。无头服两名独立客户端通过实际任务及掉落 RPC 各自接取、领取及交付。此用例通过测试脚本施加两人的伤害，用来单独验证参与和结算链路。
- 无头服运行两名独立客户端，Unity Transport 模拟参数为每方向单程 45 ms、抖动 ±12 ms、目标丢包 2%。使用输入系统按键事件、分开站位，并记录起手时血量。大剑及太刀各 30/30 起手，服务器日志确认各 30 次，最晚到达相差 14 Tick。初版复现了攻击因过期丢弃。第一次修复后的试跑中一名角色的后四次请求未起手，隔离战斗与输入验收后两种武器均通过。
- 独立客户端中途加入读取到守卫的当前生命和生效中的预警。修正断线目标销毁后原预警仍会继续的问题，并复验原招式取消。第一次组合测试的服务端重连断言超时，日志已记录重连角色生成。独立复测让重连客户端保持在线，服务端和客户端均确认四个网络敌人，客户端无本地重复实例。
- 本机 AMD Ryzen 7 7840H（16 逻辑核），无头服和双客户端运行 5 分钟，活体 19–20，脚本触发 99 次击杀与刷新，主线程帧时 P95 约 11.12 ms，GC 分配 P95 为 3698 字节/帧。修正采样设置后以相同规模补测 30 秒，获得 1199 条怪物模拟样本，P95 为 0.058 ms，低于方案的 2 ms 首轮预算。
- 应用过程中发现新 Prefab 的自动网络哈希重复，重新生成并验证每个注册项的唯一性。修复 NavMeshPath 在组件构造期间初始化的问题。临时验证脚本已清理。git diff --check 通过。

### 风险与后续

- 首版采用占位模型和程序化表现，出手动作和最终美术资源待替换后重新校准。
- 弱网测试记录了模拟器的目标丢包，未直接计量实际丢包与容量测试带宽。五分钟压测使用测试脚本推进击杀和恢复角色状态，未覆盖两名玩家手动连续战斗五分钟。
- 当前验证覆盖 Windows 和本机回环。跨机器网络环境与持续伤害、反伤同时触发的组合边界仍未单独跑测。

## HISTORY-20261129-001

- 时间：2026-11-29 11:19（Asia/Shanghai）
- 执行者：Codex
- 任务：显示玩家和怪物的实际攻击判定范围，并修复普通游戏中玩家攻击命中后没有扣血的问题。
- 关联记录：HISTORY-20261127-001

### 修改思路

在权威端的命中 Tick 采集判定形状、方向和扣血结果。玩家显示 Physics.OverlapSphere 检索球与独立的朝向筛选角，怪物显示招式区域及垂直范围。线框停留 1.5 秒，以绿色、黄色、红色区分扣血、选中目标未扣血和无有效目标。编辑器与开发构建默认显示，普通构建可使用 -attack-hitboxes。联机调试时由服务器下发显示数据。

### 修改点

- Assets/Scripts/Combat/AttackHitboxDebug.cs：绘制玩家检索球、朝向弧和选中目标连线，以及怪物圆柱或扇柱判定轮廓。
- Assets/Scripts/Combat/CombatSystem.cs、CombatDamage.cs：把伤害结算从 OnCombatResolved 的可选调用参数移到独立语句，并返回实际扣血值。普通游戏无订阅者时也执行结算。此前木桩测试临时订阅了该事件，未覆盖无订阅者的路径。
- Assets/Scripts/Enemy/EnemyCombatant.cs：从实际结算的招式快照绘制范围，并复用高度阈值。

### 验证

- 使用 Unity 2022.3.17f1c1 的 Roslyn 与本项目程序集引用编译业务脚本，0 错误，3 个既有生命周期覆盖警告。git diff --check 通过。
- 独立验证副本的 Unity 批处理已尝试启动，在停止验证前未取得构建日志。用户按 Esc 停止了 Windows 界面操作，未完成 Unity Play Mode、线框截图、Host 或独立客户端联机验证，未注入延迟、抖动或丢包。

### 风险与后续

- 当前编译验证未覆盖 NGO 代码生成或运行时材质、可见性与网络显示，仍需实际验证。

## HISTORY-20261203-001

- 时间：2026-12-03 06:23（Asia/Shanghai）
- 执行者：Codex
- 任务：让玩家使用 WASD 控制出刀方向。
- 关联记录：HISTORY-20261120-001、HISTORY-20261127-001

### 修改思路

在点击攻击时读取本帧移动输入，沿用移动系统的镜头平面坐标换算。没有方向输入时使用角色当前朝向。联机继续通过现有的 AttackYaw 提交这次攻击的方向，服务器负责起手和命中结算。缓冲的接招沿用本次点击时的方向。

### 修改点

- `Assets/Scripts/Combat/CombatSystem.cs`：本地攻击和联机输入共用新的攻击方向采样。
- `Assets/Scripts/Player/PlayerMotor.cs`：将已有的移动方向换算开放给战斗组件复用。

### 验证

- Unity 2022.3.17f1c1 编译及域重载成功，Play Mode 验证后 Console 为 0 条错误。git diff --check 通过。
- 在 Game 场景中以虚拟键鼠触发现有输入绑定，W、A、S、D、W+D 和无方向键六种本地出刀方向均与预期一致。
- 在 Host 验证 S+A 出刀，点击后修改镜头及移动输入，服务器仍使用点击时的 256°。首次检查把本地进入 Host 后的攻击序列误判为必须从 1 开始，修正验证条件后通过。
- 检查独立客户端使用的输入路径，并在同一 Unity 实例中用 Netcode 序列化及反序列化攻击指令，再调用服务器处理入口。向右出刀保留了 161°，应用角度误差为 0°。首次编译验证片段时序列化调用漏了 ref，修正后通过。

### 风险与后续

- 未启动独立客户端进程。本轮网络检查覆盖 Host 和指令序列化及服务端处理，未覆盖跨进程传输或模拟延迟、抖动和丢包。


## HISTORY-20261203-002

- 时间：2026-12-03 06:46（Asia/Shanghai）
- 执行者：Codex
- 任务：把现有大剑与太刀的主动翻滚动画接入玩家控制和联机同步。
- 关联记录：HISTORY-20261120-001、HISTORY-20261203-001

### 修改思路

用左 Shift 或手柄右侧面键发起翻滚，沿用移动输入的镜头坐标换算。大剑按起手时角色朝向选择四向滚动，太刀和空手使用前后滚，侧向输入转身前滚。服务器根据落地、存活和战斗状态判定起手，在固定 Tick 内推进 CharacterController 并同步动作和起始 Tick，客户端可沿现有的移动回放推进已确认的翻滚。六段片段统一到 0.9 秒，默认平地位移 2.2 米，翻滚期间锁定普通移动、跳跃和攻击，不授予无敌帧。

### 修改点

- `Assets/Input/PlayerInputControls.inputactions` 及其生成的 C# 包装：增加 Roll 输入绑定。
- `Assets/Animation/PlayerAnimatorController.controller` 及 `Assets/Scripts/Player/PlayerAnimation.cs`：增加六个动画状态，由翻滚快照选择播放位置并恢复移动状态。
- `Assets/Scripts/Player/PlayerController.cs`、`PlayerMotor.cs` 及 `HybridMotionTypes.cs`：提交方向意图，处理权威起手、定向位移、停止条件和移动对账。
- `Assets/Scripts/Combat/CombatSystem.cs`：翻滚期间拒绝起手和缓冲攻击起手。
- `Assets/Scripts/Item/ScriptObject/WeaponData.cs` 及 `Assets/Item/Data/item14.asset`：为大剑配置四向翻滚。
- `Assets/Scripts/Network/PredictionStatePacket.cs` 及 `Assets/Scripts/Manager/NetworkSessionController.cs`：同步翻滚片段和起始 Tick，联机协议版本改为 1。

### 验证

- 用 Unity 2022.3.17f1c1 的 Roslyn 与项目程序集引用编译业务代码，0 个错误，3 个既有 OnDestroy 覆盖警告。
- 核对输入资源和生成代码一致，确认左 Shift、手柄 buttonEast、六个 Animator 状态、原始 FBX GUID 与 0.9 秒播放倍率。相关文件通过 git diff --check。
- 主工作区的独立构建遇到并行 Java 房间改动短暂缺少 JavaRoomClient 类型，随后 Unity MCP 未响应。独立验证副本的批处理未生成构建日志，已停止该进程并清理临时副本和验证脚本。未完成 Unity Play Mode、Host 或独立客户端实测，也未注入延迟、抖动或丢包。

### 风险与后续

- 运行时 Animator 状态切换、碰撞下实际滚动距离、移动回放和跨端可见性仍待实测。
- 联机快照结构有变化，Host 和客户端需要使用相同版本构建。

## HISTORY-20261203-003

- 时间：2026-12-03 06:48（Asia/Shanghai）
- 执行者：Codex
- 任务：将联机菜单接入纯 Java 战斗服，交付双人训练房首版。
- 关联记录：HISTORY-20261127-001、HISTORY-20261203-001、HISTORY-20261203-002

### 修改思路

用 JDK 21 自带 TCP 将首版协议直接接入 Unity，启动只需要 JDK。Java 房间以 50 Hz 推进，由房间线程校验玩家输入、计算移动和大剑招式、结算木桩命中与重生。攻击使用独立序号，按服务器收到请求时的 Tick 判断连招窗口，并回传缓存、起手、过期或窗口不可用，以及命中和挥空。Unity 接收快照展示角色和动作，单人模式继续使用原场景模拟。

### 修改点

- `JavaServer/ArenaServer.java`、`JavaServer/README.md`：实现最多 8 人的训练房，并提供 JDK 21 启动、局域网连接和操作说明。
- `Assets/Scripts/Network/JavaRoomConnection.cs`、`JavaRoomClient.cs`：实现异步连接、输入发送、快照和大剑动作播放、木桩血量和攻击反馈、超时与离房。
- `Assets/Scripts/Manager/GameManager.cs`、`GameFlowController.cs` 及 `Assets/Scenes/Game.unity`：两个联机菜单入口连接 Java 房间，增加 Java 房间模式和独立客户端地址配置。原 Unity 无头服工具仍保留用于既有流程。

### 验证

- JDK 21 编译与源码启动成功。两条本机 TCP 连接验证进房、移动广播、首刀命中、提前接招经过 BUFFERED 和 STARTED、背向挥空、血量广播、断开后移除玩家。前两次测试分别因共享房间上局血量及读取旧快照失败，加入空房复位并按快照时间复测通过。
- 使用实际 C# 连接类对接 Java，验证两连接、跨端命中、离房与连接被拒绝。测试工程的 NuGet 配置不可读，改用本机 .NET 引用直接编译该验证程序后通过。
- Unity 重新导入并完成域重载。Play Mode 通过两个联机入口连接，确认 NGO 没有开启监听。实际 Java 命中让木桩降到 76 HP，同时播放 Attack01。独立协议连接加入后可在 Unity 看到远端移动，断开后其角色移除。退出 Play Mode 后 Console 为 0 条错误。
- 本机回环测试未注入延迟、抖动或丢包。测试基于一个 Unity 编辑器和独立协议连接，未运行两份独立 Unity 构建。git diff --check 通过。

### 风险与后续

- Java 训练房目前覆盖平面移动、大剑连招和木桩。正式矿区地形、怪物 AI、翻滚、跳跃、其他武器、现有背包任务及持久化仍待迁移。
- 首版使用 TCP 和服务器快照插值。跨机器、弱网下的输入延迟和本地预测手感仍待验证。

## HISTORY-20261203-004

- 时间：2026-12-03 07:07（Asia/Shanghai）
- 执行者：Codex
- 任务：修复 Java 训练房角色挥大剑时手持太刀的表现错误。
- 关联记录：HISTORY-20261203-003

### 修改思路

Java 房间原来复制 Player Prefab 里带太刀的角色模型，再指定大剑动画。改从 item14 同时读取角色模型和动画覆盖控制器，使用素材包中已配好大剑模型和骨骼的角色 Prefab。训练房的本地和远端角色都从同一配置生成。

### 修改点

- `Assets/Scripts/Item/ScriptObject/WeaponData.cs`、`Assets/Item/Data/item14.asset`：增加角色模型 Animator 引用，并将大剑配置指向 `Unity_Grruzam_BaseModeling_GreatSword` 的根 Animator。
- `Assets/Scripts/Network/JavaRoomClient.cs`：由物品配置实例化模型，继续用原大剑覆盖控制器和服务器快照播放动作。

### 验证

- Unity 2022.3.17f1c1 刷新和域重载成功，确认资产引用有效，两个角色 Prefab 使用同一 Avatar。
- 在 Unity Play Mode 连接临时 Java 房间并加入第二条协议连接。检查本地与远端角色都有已启用的大剑 Renderer 和 GreatSword Animator Override。验证本地 Attack01 播放，且 Java 判定把木桩血量从 100 降至 76。
- 测试使用本机回环，未模拟延迟、抖动或丢包。git diff --check 通过。

### 风险与后续

- 验证范围是 Play Mode 下的 Java 房间，以运行时对象和 Animator 状态检查模型。未重新构建独立客户端或进行逐帧视觉检查。
- 控制台在验证前已有 XLua 生成和 Unity 编辑器构建相关错误。本次确认模型引用和 Java 房间运行通过。


## HISTORY-20261203-005

- 时间：2026-12-03 07:09（Asia/Shanghai）
- 执行者：Codex
- 任务：使用 AssetBundle 和 xLua 搭建 Windows 客户端首版热更新，并在任务界面验证。
- 关联记录：HISTORY-20261203-003

### 修改思路

用 Windows x64 AssetBundle 发布任务排序 Lua。客户端启动时使用内置脚本，配置发布地址后先读取可用缓存，再校验清单的接口版本、目标平台及补丁的大小和 SHA-256。脚本通过预检后启用，并原子替换缓存。Lua 接收任务 ID 和状态，返回显示顺序。任务进度与奖励仍走原有业务调用链。发布时先上传以哈希命名的包，再更新清单，历史清单可用于回滚。

### 修改点

- `Assets/XLua/`、`Assets/Plugins/x86_64/xlua.dll`：引入腾讯官方 xLua 2.1.16 源码、许可证及 Windows x64 Lua 5.3 原生库。
- `Assets/Scripts/HotUpdate/QuestUiPatch.cs`、`QuestUiLua.cs`：实现客户端启动、清单与资源下载、校验、缓存和内置回退。Lua 使用独立环境与指令预算。
- `Assets/Scripts/Quest/QuestUI.cs`：在任务列表渲染前稳定排序，补丁启用后刷新打开的任务界面，并保留当前选中任务。
- `Assets/Resources/HotUpdate/QuestUiDefault.bytes`、`Assets/HotUpdate/QuestUiPatch.bytes`、`Assets/Editor/QuestUiPatchBuild.cs`、`Tools/HotUpdate.md`：添加默认脚本、替换排序的示例脚本、Windows 补丁构建菜单和发布说明。

### 验证

- 核对官方原生发行压缩包 SHA-256，通过 Unity 2022.3.17f1c1 导入和编译。首次 AssetBundle 构建因暂存目录名以点开头被 Unity 拒绝，改为常规目录名后成功。通过实际 AssetBundle 和 xLua 确认可交付与已完成的任务排序优先级分别为 0 和 3。
- Game 场景 Play Mode 中用临时任务状态验证真实 QuestUI，默认显示顺序为 1001、1002、1003，应用补丁后为 1002、1001、1003。确认选中项保留，并在退出前恢复任务数据。另验证 Lua 语法错误、非法返回值、超出指令预算和访问未提供的 C# 全局均被拒绝。
- 构建并运行 Windows x64 Mono 独立客户端，确认产物包含 xLua 原生 DLL。同一可执行文件通过首次缺失补丁、加载本机包、移走清单后使用缓存及拒绝 SHA-256 不匹配的包。直接调度构建时遇到 Unity Editor 窗口异常，改用 Unity MCP 构建入口后取得可运行产物。域重载导致构建任务状态丢失，实际产物及独立进程运行已验证。
- 最后检查 Unity Console，有两条来自 UnityEditor Inspector/SceneView 的空引用，调用栈无热更新或游戏脚本。任务 UI 代码的 git diff --check 通过。

### 风险与后续

- 本次使用本机文件清单验证下载入口，正式 HTTPS 地址尚未配置，未实测远程主机和 CDN 缓存行为。
- 本次覆盖 Windows x64 Mono。未测试其他平台或 IL2CPP。变更仅用于客户端任务展示，没有改动服务端判定、同步或 RPC，未另跑 Host、独立联机客户端或延迟、抖动、丢包模拟。

## HISTORY-20261203-006

- 时间：2026-12-03 07:31（Asia/Shanghai）
- 执行者：Codex
- 任务：为 Java 房间的持大剑角色接入待机与跑步之间的过渡动作。
- 关联记录：HISTORY-20261203-004

### 修改思路

原先 Java 房间将快照中的移动标记直接换算为 0 或 5，Animator 的 Locomotion Blend Tree 因此直接从待机切到跑步。使用大剑素材包中的原地起跑和收步片段，在快照的移动标记变化时播放一次，再淡入原混合树。攻击有优先权，避免进入或退出攻击时的移动变化误触发过渡。位移继续使用服务端快照。

### 修改点

- `Assets/Animation/PlayerAnimatorController.controller`：加入 `GreatSwordMoveStart` 和 `GreatSwordMoveStop`，分别使用素材包中的 `Idle_To_Run_ver_A` 和 `Run_to_Idle_ver_A`，从片段 85% 处用 0.08 秒淡入 Locomotion。
- `Assets/Scripts/Network/JavaRoomClient.cs`：记录每个角色上一份快照的移动标记，仅在相邻的非攻击快照之间检测起步和收步。首次快照和攻击起手继续走现有播放分支。

### 验证

- Unity 2022.3.17f1c1 刷新和域重载成功，确认两个片段均为非循环，时长分别约 0.37 秒和 0.67 秒。git diff --check 通过。
- 在 Game 场景 Play Mode 连接临时 Java 房间，并通过第二条协议连接生成远端角色。本地和远端都通过起步、持续奔跑、收步及回到待机的 Animator 状态检查。第二次起步期间发起攻击时，Attack01 正常打断起步并在结束后返回 Locomotion。
- 测试使用本机回环，未注入延迟、抖动或丢包。Console 中两条空引用的首帧来自 UnityEditor Inspector，未出现本次动画代码的报错。

### 风险与后续

- 本轮验证覆盖运行时 Animator 状态，未逐帧评估脚底接地或独立构建的视觉表现。

## HISTORY-20261203-007

- 时间：2026-12-03 07:54（Asia/Shanghai）
- 执行者：Codex
- 任务：将 Java 房间当前支持的大剑动作统一接入 Root Motion。
- 关联记录：HISTORY-20261203-004、HISTORY-20261203-006

### 修改思路

使用大剑原始待机、起跑、跑步、收步和四段攻击片段。将模型的平面根位移采样到 Java 的 50 Hz 时间线。起跑和跑步按移动输入转向，收步按松键前的实际速度缩放位移，攻击方向按起手输入确定。Java 先应用当 Tick 的动作位移和边界校验，再计算攻击命中。Unity 按快照阶段和已过 Tick 播动作，角色位置由服务端快照更新。当前房间采用平面碰撞，Y 方向由场地保持。

### 修改点

- `JavaServer/ArenaServer.java`：加入移动和四段攻击的逐 Tick 平面位移。服务端处理动作中断、收步、循环跑步、场地边界和木桩避让。按握手版本输出快照，继续接收原版协议。
- `Assets/Animation/PlayerAnimatorController.controller`：切换 Java 房间的起跑和收步片段，增加原始根位移跑步和四段攻击状态，待机使用原大剑待机片段。
- `Assets/Scripts/Network/JavaRoomConnection.cs`、`JavaRoomClient.cs`：新版客户端用协议 2 获取权威移动阶段及其时间，切换 Animator。客户端关闭自动应用 Root Motion，避免与服务器同步位移叠加。

### 验证

- 在 Unity 2022.3.17f1c1 验证片段引用，离线评估四个攻击片段的实际 Animator 根轨迹。大剑待机根轨迹为零。Unity 脚本编译和域重载成功。
- Java 21 启动本机测试服，同时验证协议 2 和协议 1 快照。通过起跑、循环跑、带位移收步、四段连续攻击及回到待机的验证。第一轮验证脚本的 PowerShell 变量重名影响了连段断言，修正后通过。
- Java 第一刀朝木桩攻击，中心距离最低约 0.807 米，符合 0.8 米碰撞限制，木桩血量从 100 降到 76。初次碰撞脚本误匹配了攻击前的一条快照，改为等待起手后通过。
- Game 场景 Play Mode 连接临时 Java 房间及一条第二协议连接。本地八个 Animator 状态和远端的待机、起跑、跑步、收步均通过。第一次试跑未观察到第四段，后续用服务端快照的攻击时机触发连招，验证完整四段。测试为本机回环，零人为延迟、抖动和丢包。
- Unity Console 看到两条已有的 Inspector 空引用，未出现本次业务代码的错误。git diff --check 通过。

### 风险与后续

- 使用新客户端进入 Java 房间前需要重启旧 Java 进程。前一版客户端仍可连接新服务器，使用原快照格式。
- 未打包或运行独立 Unity 客户端，未测试弱网手感。此变更覆盖 Java 房间已实现的动作。

## HISTORY-20261203-008

- 时间：2026-12-03 15:07（Asia/Shanghai）
- 执行者：Codex
- 任务：修复 Java 房间双客户端下攻击可能继续显示走路动画的问题。
- 关联记录：HISTORY-20261203-007

### 修改思路

将客户端的快照接收和 Animator 更新分开。每帧消费完快照后，逐角色根据该角色最新的服务端状态播放。服务器仍处于攻击阶段时，直接进入对应攻击状态，并在 Animator 被移出该状态时按攻击已过 Tick 重新对齐。角色在镜头之外时也推进 Animator。

### 修改点

- `Assets/Scripts/Network/JavaRoomClient.cs`：将攻击序号、攻击进度和移动阶段保存在各自的 Avatar，区分接收状态与播放状态。集中处理攻击优先级、移动过渡和动画纠偏。

### 验证

- Unity 编译及域重载通过。Game 场景 Play Mode 内运行两个独立的 JavaRoomClient TCP 连接。两个玩家以相同输入序号几乎同时发起第一刀，其中一人先进入起跑状态。确认两个客户端各自的本地和远端 Animator 均进入大剑根位移攻击状态。
- 在其中一个远端 Animator 正处于服务器确认的攻击期间，强制切到跑步并确认切换生效。下一个客户端更新将其切回该次攻击。退出 Play Mode 后 Unity Console 无错误。
- 测试为本机回环，未人为注入延迟、抖动或丢包。原报告所对应的日志只记录了连接，未启用攻击追踪，无法回溯当时的具体输入和服务器响应。
- 检查本次文件的空白格式并确认历史记录只追加。

### 风险与后续

- 未运行两份独立构建或实际跨主机网络。镜头外更新 Animator 会增加房间客户端的动画开销。

## HISTORY-20261203-009

- 时间：2026-12-03 15:16（Asia/Shanghai）
- 执行者：Codex
- 任务：修复 Java 房间大剑动作的脚底浮空和陷地。
- 关联记录：HISTORY-20261203-007、HISTORY-20261203-008

### 修改思路

Java 房间使用平坦的场地和服务器同步的平面位移。实测剥离垂直根位移后的姿势会让大剑第三段最低鞋底穿地约 37 厘米、第四段最高鞋底离地约 41 厘米。使用从现有大剑模型鞋底蒙皮采样的十个脚骨局部点，在 Animator 求值后按最低鞋底点校正视觉模型高度，保留约 1 厘米的采样余量。角色逻辑根仍使用服务器位置。

### 修改点

- `Assets/Scripts/Network/JavaRoomClient.cs`：生成角色时缓存接地点对应的 Humanoid 骨骼，在 LateUpdate 对各客户端的本地与远端模型进行垂直接地校正。

### 验证

- Unity 编译及域重载成功。逐段抽样当前八个大剑动画状态的足部蒙皮，校正后的最低鞋底相对地面在约 -0.6 毫米至 +10.1 毫米。
- 在 Game 场景 Play Mode 中建立两个独立的 Java 客户端连接，四个角色视角均经过跑步、收步及第一段攻击。测量 1180 个运行时足部样本，最低鞋底误差约 -1.4 毫米至 +10.1 毫米，所有逻辑根保持场地高度。
- 使用本机回环，未人为注入延迟、抖动或丢包。退出 Play Mode 后 Unity Console 无错误，git diff --check 通过。

### 风险与后续

- 接地点针对当前大剑模型及平地校准。测试在同一编辑器内运行，未验证独立构建、弱网或其他场地。

## HISTORY-20261203-010

- 时间：2026-12-03 15:23（Asia/Shanghai）
- 执行者：Codex
- 任务：把 Java 房间持大剑的持续移动动画调为原来的 0.8 倍。
- 关联记录：HISTORY-20261203-007、HISTORY-20261203-009

### 修改思路

让循环移动的 Animator 和服务器使用同一 0.8 倍相位。服务器在 50 Hz 下按比例分摊相邻的根位移样本，客户端按慢速循环的相位恢复动画。起步、收步、待机和攻击沿用各自的播放速率。

### 修改点

- `JavaServer/ArenaServer.java`：按 0.8 倍时间推进循环移动的根位移曲线，支持跨样本和循环末尾。
- `Assets/Scripts/Network/JavaRoomClient.cs`：Java 房间的循环移动 Animator 播放倍率改为 0.8，按同一倍率计算首次播放时的片段偏移。

### 验证

- Unity 编译和域重载成功。Game 场景 Play Mode 内用两条独立 Java 连接检查四个视角的循环移动与收步。循环播放均为 0.8 倍，服务端坐标测速约 2.55 米每秒，收步仍按 1 倍播放。
- 测试使用本机回环，未注入延迟、抖动或丢包。git diff --check 通过。
- Unity Console 有原 PlayerMotor 插值路径的空引用日志，测速、状态切换和客户端连接测试通过。

### 风险与后续

- 已在运行的 Java 服务端需重新启动才能加载新曲线。未运行独立构建或弱网测试。

## HISTORY-20261203-011

- 时间：2026-12-03 15:30（Asia/Shanghai）
- 执行者：Codex
- 任务：修复 Java 房间大剑跑步因全程贴地造成的跳步。
- 关联记录：HISTORY-20261203-009、HISTORY-20261203-010

### 修改思路

根据 Run_ver_A_Root 片段的脚底高度采样标定左右脚支撑区间。单脚支撑时校正该脚，换脚及进入、退出跑步时以平滑权重过渡，腾空时使用该姿势的基础模型高度。全程对最低鞋底点施加防穿地限制。

### 修改点

- `Assets/Scripts/Network/JavaRoomClient.cs`：按实际 Animator 状态、循环相位和混合进度处理跑步接地。使用当前大剑模型校准的 4 厘米基础高度。该处理在客户端视觉层运行。

### 验证

- Unity 编译和域重载成功。逐帧抽样跑步、收步和第一段攻击。跑步支撑样本鞋底距离地面约 1 厘米，腾空最高约 14 厘米。收步和第一段攻击继续通过鞋底高度抽样。
- Game 场景 Play Mode 使用两个独立 Java 客户端连接，本地和远端共四个角色视角均完成至少 2.2 个跑步循环并经过收步回到待机。确认支撑与腾空、中途逻辑根高度、退出及 Unity Console 均通过检查。
- 联机验证在本机回环进行，人为延迟、抖动和丢包均为零。git diff --check 通过。

### 风险与后续

- 支撑区间针对当前大剑跑步片段标定。本轮未打包验证独立客户端、弱网和跨机器表现。

## HISTORY-20261203-012

- 时间：2026-12-03 15:41（Asia/Shanghai）
- 执行者：Codex
- 任务：排查并修复 Java 房间接地调整后仍可感觉到的跑步顿挫。
- 关联记录：HISTORY-20261203-010、HISTORY-20261203-011

### 修改思路

旧客户端每帧追赶 25 Hz 到达的最新坐标，恒速输入也会造成画面速度反复升降。以服务器 Tick 保存一小段快照，让位置、朝向和动作切换沿同一条时间线显示。正常显示延后约 3 Tick。服务端的跑步根位移片段按完整循环均匀重采样，避免末尾较短的样本形成一次减速。

### 修改点

- `Assets/Scripts/Network/JavaRoomClient.cs`：缓存每个角色的有序快照，按显示 Tick 在相邻位置和旋转之间插值，并从同一时点取动作阶段和播放进度。
- `JavaServer/ArenaServer.java`：将循环跑步根位移按全片 37 个等长区间重采样，每圈前进距离仍约 2.365 米。

### 验证

- 旧插值用 60 FPS 和恒速 25 Hz 快照复算，约 2.55 米每秒输入产生约 1.60 至 3.47 米每秒的显示起伏。
- 新临时 Java 服与 Unity Play Mode 通过两条本机连接验证。四个角色视角均跑过两圈，并通过收步、回待机和两人起手。60% 移动输入下 80 个持续跑步显示速度样本在 1.496 至 1.557 米每秒之间。
- 本机回环，未人为注入延迟、抖动或丢包。Unity Console 仅见 InspectorWindow 的既有空引用。git diff --check 通过。

### 风险与后续

- 用户常用的 7777 端口仍由 15:02 启动的旧 Java 进程监听，早于 0.8 倍和本次采样调整。需要重启该进程并让客户端重新进房。独立包以及跨机器弱网仍待验证。

## HISTORY-20261203-013

- 时间：2026-12-03 15:53（Asia/Shanghai）
- 执行者：Codex
- 任务：将仓库内现有 JavaServer 收敛为项目唯一的联机服务端。
- 关联记录：HISTORY-20261203-011、HISTORY-20261203-012

### 修改思路

沿用现有 Java 房间、进程、协议和 CMD 启动脚本。Unity 的联机入口提交玩家意图并消费 Java 权威状态。单人仍由原本地控制链处理。

### 修改点

- 移除 GameFlowController 和 NetworkSessionController 中旧 Unity Host、Client 和 Dedicated Server 的会话启动入口。GameManager 收到旧服务端参数时输出 Java 启动说明并退出。
- 停用旧 Unity 无头服构建及控制台启动功能。原 PowerShell 启动脚本转发现有 Start-JavaServer.bat，在当前终端运行。
- 在 AGENTS.md 和 JavaServer/README.md 中明确后续联机功能统一接入现有服务端及房间连接。

### 验证

- Unity 编译并进入 Game 场景 Play Mode。验证本机按钮、指定地址按钮、两条同时在线的 Java 客户端连接及双方角色可见，NGO 始终未监听。验证单人进入、退房回单人及从 Java 房间直接切回单人。
- 使用独立临时回环端口验证 CMD 批处理、日志、status 和 stop。PowerShell 7 兼容入口通过同样的控制台检查。Windows PowerShell 5.1 受本机脚本签名策略限制，直接调用被拒。Unity Console 有已知的 InspectorWindow 空引用。
- 回环测试未注入延迟、抖动或丢包。git diff --check 通过。

### 风险与后续

- 跳跃、翻滚、完整矿区、其他武器、任务和存档的联机逻辑待接入 Java。独立客户端构建、旧 Unity 服务二进制和跨机器弱网条件未做运行验证。
- 自动审批拒绝了整文件删除方案，因为两份旧 Unity 会话源码存在未提交的修改。最终只修改相应启动入口，保留了文件及其他已有修改。

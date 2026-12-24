---
title: "PII 脱敏工作台 Pii redaction"
summary: "隐私防护工作台：在提示词发送给模型前自动检测并脱敏个人与敏感信息，并在回复流式返回后于本地还原原始数值。"
---

<Demo name="Interactive Playground" />

## 何时使用

`PiiRedaction` 将 AI 隐私护栏的工作流程直观呈现在界面中。扫描会标出提示词中的姓名、邮箱、电话号码、银行卡号、SSN、API 密钥和 IPv4 地址，同步更新各分类过滤格，并将匹配片段替换为带编号的占位符胶囊（如 `[EMAIL_1]`）或黑色遮罩条动画（`[REDACTED]`）。点击发送后，安全提示词沿着 `You → PII guard → Model` 三节点流程条传输，模型带着占位符流式返回回复，最终由本地护栏还原原始文本。`Show original` 开关可在不改变文本高度的前提下原地切换安全提示词与原文。

- **向用户解释或验证隐私防护**：适用于客服助手、医疗或金融副驾驶、企业级 AI 对话产品的合规展示。
- **管理后台与启用前预览**：让管理员在开启 DLP / PII 策略前直观确认拦截范围与占位效果。
- **交互式合规测试沙箱**：支持粘贴真实工单或日志片段，精确检查实际发往上游模型的安全提示词。

## 何时不用

- **常规对话输入流程**：在 [AI chat](/arc/ai-chat) 或 [AI composer](/arc/ai-composer) 中应在后台静默完成脱敏，仅在需要解释或调试护栏规则时展示本卡片。
- **生产级合规审计**：内置 `PiiRedactor` 基于正则与 Luhn 校验；真实业务请务必通过 `Detector` 接入服务端 DLP 或 NER 模型。
- **展示通用智能体工具步骤**：对话记录里的工具参数与结果请使用 [Tool call](/arc/tool-call)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题 Token 与 AI 运维控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// 在你的 UIRoot 挂载时：
ArcTheme.Attach(root);
```

通过 `Detector` 与 `Sender` 接入后端脱敏检测服务和模型推理接口。正式产品界面请将 `AutoPlay` 保持为 `false`；若要从空白可编辑输入框开始，可设置 `Message=""` 且 `Simulation="null"`。

```xml
@using AwA.Arc.Special.Ai

<PiiRedaction AutoPlay="false"
              MaskStyle="PiiMaskStyle.Token"
              ShowExtendedCategories="true"
              ModelName="Claude Sonnet 4"
              OnRedacted="@(res => AuditRedaction(res.Entities))"
              OnReplyRestored="@(reply => LogReply(reply))" />
```

```csharp
var card = new PiiRedaction
{
    Names = [currentUser.DisplayName],
    AutoPlay = false,
    MaskStyle = PiiMaskStyle.Token,
    ShowExtendedCategories = true,
    Detector = async (text, ct) => await dlpClient.ScanAsync(text, ct),
    Sender = async (safePrompt, ct) => await chatClient.CompleteAsync(safePrompt, ct),
    OnRedacted = result => audit.Log("pii.redacted", result.Entities.Count),
    OnReplyRestoredDetail = info => telemetry.Record(info.Restored, info.IsSimulated),
};
```

### 结构与阶段

1. **头部**：盾牌图标、`"PII guard"` 标题、滚动更新的脱敏计数徽标，以及未配置 `Sender` 时显示的 `"Simulated"` 标记。
2. **消息区**：`Idle` 阶段为可编辑文本框，`Scanning` 阶段逐个错峰高亮原文，之后切换为安全提示词；`Show original` 通过堆叠图层原地交叉淡化，点击单个遮罩片段也可临时偷看原文（`PeekEntity`）。
3. **分类过滤格**：默认展示 `Name`、`Email`、`Phone`、`Card`（开启 `ShowExtendedCategories` 或命中对应类型时显示 `SSN`、`API Key`、`IP`）。点击单元格可原地开关该分类过滤并重算脱敏结果。
4. **流程条**：`You → PII guard → Model` 三节点传输路径，带圆点动画与工作节点的微光标签。
5. **回复区**：分块流式显示模型原始占位符回复，随后本地还原原始值并附带彩色标记线。
6. **页脚**：状态图标与文字、复制安全提示词按钮（`ShowCopyButton`）、Reset 按钮，以及贯穿全流程的单个主操作按钮（`Scan` → `Stop` → `Send` → `Stop` → `Run again` / `Retry`），保证键盘焦点稳定。

### 安全事件与黑条擦除遮罩

开启 `ShowExtendedCategories="true"` 与 `MaskStyle="PiiMaskStyle.BlackBar"`，可在姓名与邮箱之外同步检出泄露的 API 密钥、IPv4 地址和美国 SSN，并以动画黑色遮罩条（`[REDACTED]`）覆盖敏感片段，同时在本地回复中完整还原。

<Demo name="Security Incident & Black-Bar Wipe" />

### 自动循环护栏演示

在 `Full` 动效下开启 `AutoPlay="true"`，组件会基于 `Simulation` 自动循环演示 `Scan → Send → Stream → Restore → Reset` 全过程，直至用户编辑文本、切换分类、点按遮罩片段或点击任意按钮。

<Demo name="AutoPlay Guardrail Loop" />

### 后端纯工具方法（`PiiRedactor`）

在后端把提示词发往外部模型前，可直接调用静态辅助类 `PiiRedactor`：

```csharp
var matches = PiiRedactor.Detect(message, [user.Name]);
var redacted = PiiRedactor.Redact(message, matches);
var rawReply = await model.CompleteAsync(redacted.SafePrompt, ct);
var restored = PiiRedactor.Restore(rawReply, redacted.Entities);
```

### 设计 Token

`PiiRedaction` 使用 `--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`，并支持通过 `NameColor`、`EmailColor`、`PhoneColor`、`CardColor`、`SsnColor`、`ApiKeyColor`、`IpAddressColor` 覆盖各分类颜色。

## 动效

`PiiRedaction` 通过单一 `UIClock` 循环驱动全部阶段切换、图层交叉淡化、传输圆点与流式文本，严格保持零逐帧 DOM 重建：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| 扫描高亮标记 | 每隔 120 ms 错峰出现，160 ms 分类着色 | 同时出现 | 同时出现 |
| 安全提示 / 原文切换 / 黑条擦除 | 堆叠图层交叉淡化（100 ms 淡出 / 160 ms 淡入）或黑条擦除 | 交叉淡化，无平移动效 | 立即到位 |
| 流程条节点跃迁 | 460 ms 缓入缓出圆点移动 + 工作节点文字微光 | 无圆点移动 | 无圆点移动 |
| 回复流式输出与还原 | 每次 3–6 词、160 ms 淡入，随后交叉淡化为还原文本 | 整段淡入后还原 | 立即到位 |
| 自动循环演示 | `Full` 动效挂载期间循环播放，用户交互即停 | 关闭 | 关闭 |

## 无障碍与键盘

- **实时状态播报**：具备 `role="status"` 与 `aria-live="polite"` 的播报区会朗读每个阶段变化、脱敏项数量、复制成功状态，并在无 `Sender` 时补充 `"Simulated, nothing was sent"`。
- **焦点不丢失的主按钮**：`Scan`、`Stop`、`Send`、`Run again` 与 `Retry` 共用同一个按钮元素，流程推进时焦点不会丢失；点击 `Reset` 会将焦点移回消息输入框。
- **非纯色提示**：分类过滤格暴露 `aria-pressed` 并展示令牌文本（如 `EMAIL_1`）或 `"None found"` / `"Filter off"`；`Show original` 暴露 `role="switch"` 与 `aria-checked`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 依次经过消息编辑器（`Idle` 时）、`Show original` 开关、分类过滤格、Copy 按钮、Reset 与主操作按钮。 |
| `Enter` / `Space` | 激活聚焦按钮、切换 `Show original`、开关分类过滤格或临时查看被遮罩的令牌原文。 |
| `Cmd/Ctrl + Enter` | 在可编辑消息输入框内直接发起扫描。 |
| `Escape` | 取消编辑或清除临时焦点与浮层状态。 |

## API 参考

`PiiRedaction` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ApiKeyColor` | `Color?` | `null` | API 密钥标记与分类格的可选自定义颜色。 |
| `AutoPlay` | `bool` | `false` | 在 `Full` 动效下循环播放 `Scan → Send → Stream → Restore`，直到用户交互。 |
| `CardColor` | `Color?` | `null` | 银行卡号标记与分类格的可选自定义颜色。 |
| `EmailColor` | `Color?` | `null` | 邮箱标记与分类格的可选自定义颜色。 |
| `InitialPhase` | `PiiRedactionPhase?` | `null` | 可选初始工作流阶段（为 `null` 时，若开启 `AutoPlay` 或消息为空则默认 `Idle`，否则默认 `Redacted`）。 |
| `IpAddressColor` | `Color?` | `null` | IPv4 地址标记与分类格的可选自定义颜色。 |
| `IsEditable` | `bool` | `true` | 允许用户在扫描前原地编辑消息内容。 |
| `Labels` | `PiiRedactionLabels` | `Default` | 全部可见文本、分类格文案与屏幕阅读器播报的本地化表。 |
| `MaskStyle` | `PiiMaskStyle` | `Token` | 遮罩风格：`Token`（`[EMAIL_1]` 彩色胶囊）或 `BlackBar`（黑色遮罩条擦除动画）。 |
| `Message` | `string?` | `Default / Simulation` | 待扫描脱敏的初始用户消息；为 `null` 时使用 `Simulation.Message`。 |
| `ModelName` | `string` | `"Claude Sonnet 4"` | 显示在流程条和回复上方的模型名称。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `NameColor` | `Color?` | `null` | 姓名标记与分类格的可选自定义颜色。 |
| `PhoneColor` | `Color?` | `null` | 电话号码标记与分类格的可选自定义颜色。 |
| `ShowCopyButton` | `bool` | `true` | 是否在页脚显示 Copy → Check 复制按钮。 |
| `ShowExtendedCategories` | `bool` | `false` | 是否始终显示扩展分类格（`SSN`、`API Key`、`IP`），即使未检出。 |
| `ShowOriginal` | `bool` | `false` | `Show original` 开关的初始状态。 |
| `Simulation` | `PiiRedactionSimulation?` | `Default` | 离线演示使用的自包含提示词、姓名列表、模型名与占位符回复。 |
| `SsnColor` | `Color?` | `null` | SSN 标记与分类格的可选自定义颜色。 |
| `Names` | `IReadOnlyList<string>?` | `Simulation names` | 除了内置自我介绍模式之外始终标记的已知姓名列表。 |
| `Detector` | `Func<string, CancellationToken, Task<IReadOnlyList<PiiMatch>>>?` | `null` | 可选异步 DLP/NER 检测器，用于替换内置 `[GeneratedRegex]` `PiiRedactor`。 |
| `OnCopy` | `Action<string>?` | `null` | 点击 Copy 按钮时触发，传入已复制的安全提示词。 |
| `OnPhaseChanged` | `Action<PiiRedactionPhase>?` | `null` | 脱敏阶段发生变化时触发。 |
| `OnPhaseTransition` | `Action<PiiRedactionPhase, PiiRedactionPhase>?` | `null` | 每次阶段切换时触发，传入 `(oldPhase, newPhase)`。 |
| `OnReady` | `Action<PiiRedaction>?` | `null` | 组件挂载完成时回调，传出实时组件实例。 |
| `OnRedacted` | `Action<PiiRedactionResult>?` | `null` | 提示词完成脱敏时触发。 |
| `OnReplyRestored` | `Action<string>?` | `null` | 模型回复完成本地实体还原时触发。 |
| `OnReplyRestoredDetail` | `Action<PiiReplyRestoredInfo>?` | `null` | 回复还原时触发，包含原始回复、还原回复及是否模拟等完整元数据。 |
| `Sender` | `Func<string, CancellationToken, Task<string>>?` | `null` | 可选异步模型发送回调，接收安全提示词并返回带占位符的原始回复。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |
| `CurrentMaskStyle` | `PiiMaskStyle` | `Token` | 只读属性，返回当前激活的遮罩风格。 |
| `Entities` | `IReadOnlyList<PiiEntity>` | `[]` | 只读属性，返回最近一次扫描按原文顺序排列的脱敏实体。 |
| `IsShowingOriginal` | `bool` | `false` | 只读属性，指示当前是否正在显示原始消息。 |
| `IsSimulated` | `bool` | `true` | 只读属性，指示当前是否处于模拟回复模式（`Sender` 为 `null`）。 |
| `Phase` | `PiiRedactionPhase` | `Redacted` | 只读属性，返回当前工作流阶段。 |
| `Reply` | `string?` | `null` | 只读属性，阶段到达 `Done` 后返回本地还原后的回复。 |
| `SafePrompt` | `string?` | `null` | 只读属性，扫描完成后返回带占位符的安全提示词。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整物理弹簧、错峰扫描标记、流程圆点与擦除动画。 |
| `Reduced` | `1` | 减弱动效：短时淡入淡出，禁用传输圆点与擦除位移。 |
| `Off` | `2` | 关闭动效：阶段、标记与回复立即到位。 |

### `PiiEntity` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Type` | `PiiType` | `—` | 检出的 PII 类型（`Name`、`Email`、`Phone`、`Card`、`Ssn`、`ApiKey`、`IpAddress`）。 |
| `Start` | `int` | `—` | 实体在原始提示词中的起始索引（含）。 |
| `End` | `int` | `—` | 实体在原始提示词中的结束索引（不含）。 |
| `Value` | `string` | `—` | 从提示词中匹配提取的原始子串。 |
| `Token` | `string` | `—` | 不带方括号的编号令牌标识（如 `"EMAIL_1"`）。 |
| `PromptStart` | `int` | `—` | 占位符在 `SafePrompt` 中的起始索引（含）。 |
| `Placeholder` | `string` | `—` | 插入 `SafePrompt` 的方括号占位符（如 `"[EMAIL_1]"`）。 |
| `PromptEnd` | `int` | `—` | 占位符在 `SafePrompt` 中的结束索引（不含）。 |

### `PiiMaskStyle` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Token` | `0` | 带编号的彩色占位符胶囊，如 `[EMAIL_1]`（默认）。 |
| `BlackBar` | `1` | 带擦除动画的黑色脱敏遮罩条 / `[REDACTED]` 样式。 |

### `PiiMatch` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Type` | `PiiType` | `—` | 匹配区间所属的敏感信息类型。 |
| `Start` | `int` | `—` | 在被扫描文本中的从零起始索引（含）。 |
| `End` | `int` | `—` | 在被扫描文本中的结束索引（不含）。 |
| `Length` | `int` | `—` | 匹配片段字符长度（`End - Start`）。 |

### `PiiRedactionLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 卡片标题及流程条中护栏节点的名称。 |
| `CardName` | `string` | `—` | 卡片容器的无障碍名称。 |
| `Simulated` | `string` | `—` | 回复为模拟时显示在标题旁的标签文字。 |
| `SimulatedNotice` | `string` | `—` | 模拟回复时附加在实时播报后的提示后缀。 |
| `Message` | `string` | `—` | 扫描前消息区的标题文字。 |
| `SafePrompt` | `string` | `—` | 展示脱敏后提示词时的消息区标题。 |
| `Original` | `string` | `—` | 展示带标记原文时的消息区标题。 |
| `Placeholder` | `string` | `—` | 空消息输入框内的占位提示文字。 |
| `ShowOriginal` | `string` | `—` | 在安全提示词与原文间切换的开关标签。 |
| `Name` | `string` | `—` | Name 分类单元格名称。 |
| `Email` | `string` | `—` | Email 分类单元格名称。 |
| `Phone` | `string` | `—` | Phone 分类单元格名称。 |
| `Card` | `string` | `—` | Payment Card 分类单元格名称。 |
| `Ssn` | `string` | `—` | SSN 分类单元格名称。 |
| `ApiKey` | `string` | `—` | API Key 分类单元格名称。 |
| `IpAddress` | `string` | `—` | IP Address 分类单元格名称。 |
| `NotChecked` | `string` | `—` | 扫描前分类单元格的状态文案。 |
| `Checking` | `string` | `—` | 扫描进行中分类单元格的状态文案。 |
| `NoneFound` | `string` | `—` | 未检出该类型实体时的分类格文案。 |
| `FilterOff` | `string` | `—` | 关闭该类型过滤时分类格的状态文案。 |

### `PiiRedactionPhase` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Ready` | `0` | 扫描前的可编辑就绪状态（主按钮显示 `Scan`）。 |
| `Idle` | `0` | `Ready` 的别名，对应 `PiiRedactionPhase.Idle`。 |
| `Scanning` | `1` | 检测器正在运行并依次标记检出实体。 |
| `Redacted` | `2` | 提示词已完成脱敏；展示安全提示词并可点击 `Send`。 |
| `Replied` | `3` | 回复已在本地完成原始数值还原。 |
| `Done` | `3` | `Replied` 的别名，对应 `PiiRedactionPhase.Done`。 |
| `Sending` | `4` | 安全提示词正由用户经 PII 护栏发往模型。 |
| `Thinking` | `5` | 正在等待上游模型生成回复。 |
| `Streaming` | `6` | 模型回复带着占位符分块流式返回中。 |
| `Restoring` | `7` | 护栏正在将本地原始实体值还原进回复。 |
| `Error` | `8` | 检测器或模型发送失败；点击 `Retry` 可重试失败步骤。 |

### `PiiRedactionResult` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `SafePrompt` | `string` | `—` | 已将敏感片段替换为占位符的安全提示词字符串。 |
| `Entities` | `IReadOnlyList<PiiEntity>` | `—` | 按原文顺序排列的已检出与替换实体列表。 |
| `Prompt` | `string` | `—` | 向后兼容的 `SafePrompt` 别名属性。 |

### `PiiRedactionSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Message` | `string?` | `—` | 模拟流程默认扫描的示例用户输入文本。 |
| `Names` | `IReadOnlyList<string>?` | `—` | 当 `PiiRedaction.Names` 未设置时默认标记的已知姓名列表。 |
| `ModelName` | `string?` | `—` | 当 `PiiRedaction.ModelName` 未设置时流程条展示的模型名称。 |
| `Reply` | `string?` | `—` | 包含占位符（如 `[NAME_1]`）的模拟模型回复，将由护栏还原。 |

### `PiiReplyRestoredInfo` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Raw` | `string` | `—` | 模型返回的带有占位符的原始回复文本。 |
| `Restored` | `string` | `—` | 经过本地实体还原后的最终回复文本。 |
| `IsSimulated` | `bool` | `—` | 为 `true` 表示由内置模拟生成，未调用外部 `Sender`。 |

## 相关组件

- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数与结果卡片。
- [Agent status](/arc/agent-status)：紧凑的实时智能体运行状态胶囊。
- [Switch](/arc/switch)：用于二元开关偏好的独立切换控件。
- [Copy button](/arc/copy-button)：带形变确认效果的一键复制按钮。
- [AI chat](/arc/ai-chat)：通常在后台运行 PII 脱敏逻辑的完整对话界面。

## 源码

- `src/AwA.Arc.Special.Ai.Ops/Ai/PiiRedaction.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`

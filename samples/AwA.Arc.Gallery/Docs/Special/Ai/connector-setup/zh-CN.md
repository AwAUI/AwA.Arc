---
title: "Connector setup"
summary: "AI 助手的 OAuth/API 数据连接器配置卡片：行内完成跳转、授权与带进度细线的首次同步，展开查看已授予的权限范围，并提供带二次行内确认的安全断开操作。"
---

<Demo name="Interactive Playground" />

## 何时使用

`ConnectorSetup` 让用户在设置页或引导流程中直接把团队的工作区工具授权给 AI 助手。每个应用占据固定的 60 px 行，包含中性 `ConnectorMark` 图标方块、名称、单行实时状态以及右侧操作按钮（`Connect`、`Cancel`、`Retry` 或 `Connected`）。点击 `Connect` 即可在同一行内完成 OAuth 握手与首次同步（2 px 底部进度细线随进度填满，同步条数以等宽数字滚动递增）；已连接应用可点击展开权限抽屉查看可读权限清单，并通过安全的两步行内确认断开连接。

- **AI 助手集成设置页**：让用户搜索应用、核对已连接账号与同步数量，并管理 OAuth 授权。
- **首次使用引导清单**：在不弹出多层模态窗的情况下，原地完成 Chat、Code Host、Docs 或 CRM 的连接与同步。
- **权限范围审计与回收**：以自然语言向用户清晰列出助手拥有的权限（如 `"Read and search messages"`）并支持一键撤销。

## 何时不用

- **按分类浏览数十款大型应用市场**：需要网格分类浏览与目录筛选时，请使用 [Integrations](/arc/integrations)。
- **单次工具调用的运行时审批**：确认智能体即将执行的某个具体动作时，请使用 [Tool call](/arc/tool-call) 或 [Dialog](/arc/dialog)。
- **列表之外的独立危险操作确认按钮**：仅需单个原地变形确认按钮时，请使用 [Confirm morph](/arc/confirm-morph)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

在 `.awaui` 标记中挂载 `<ConnectorSetup>`，配置助手名称、搜索栏与隐私页脚：

```xml
@using AwA.Arc.Special.Ai

<ConnectorSetup
    AssistantName="Atlas"
    IsSearchable="true"
    IsFooterVisible="true"
    AutoPlay="false" />
```

在 C# 中传入 `Connectors` 与初始 `ConnectedIds`，并将 `ConnectHandler` 与 `DisconnectHandler` 接入 OAuth 与同步服务（通过 `ConnectorConnectContext` 调用 `ReportAuthorizing()` 与 `ReportSyncing(synced, total)`，并响应 `CancellationToken`）：

```csharp
var setup = new ConnectorSetup
{
    AssistantName = "Atlas",
    Connectors = apps,
    ConnectedIds = savedConnectedIds,
    ConnectHandler = async (app, ctx) =>
    {
        var grant = await oauthClient.OpenGrantAsync(app.Id, ctx.CancellationToken);
        ctx.ReportAuthorizing();
        var approved = await grant.WaitForApprovalAsync(ctx.CancellationToken);
        long synced = await syncService.RunInitialSyncAsync(
            app.Id,
            approved,
            count => ctx.ReportSyncing(count, app.SyncCount),
            ctx.CancellationToken);
        return new ConnectorConnectResult(approved.Account, approved.Scopes, synced);
    },
    DisconnectHandler = (app, ct) => oauthClient.RevokeAsync(app.Id, ct),
    OnConnectedIdsChanged = ids => SaveConnectedApps(ids),
};
```

在 `ConnectHandler` 中抛出带有简短可读消息（如 `"Needs admin approval"`）的异常时，行内会展示红色警示图标与 `Retry` 按钮。未设置 `Connectors` 与 `ConnectHandler` 时，卡片播放内置 `Simulation`（Atlas 默认工作区）。

### 结构

1. **页眉与搜索栏**：卡片 `Title`（`"Connect your tools"`）、引用 `EffectiveAssistantName` 的 `Description` 以及零 DOM 重建实时搜索框（`IsSearchable`，匹配名称、描述、账号与 `Keywords`）。
2. **60 px 连接器行**：`36 px` `ConnectorMark` 图标方块、应用名称、交叉淡化状态行（`Idle` 描述、`Redirecting`、`Authorizing`、滚动 `Syncing` 计数、`Connected` 账号与同步摘要、`Failed` 错误或 `Disconnecting`）及 32 px 操作按钮（`Connect`、`Cancel`、`Retry`、`Connected`）。
3. **2 px 进度细线**：沿行底边在各步间以 `240 ms` 缓动推进，并在同步阶段线性追踪已同步条目数，完成后平滑淡出。
4. **权限详情与行内断开确认**：点击 `Connected` 展开弹簧抽屉，展示自然语言 `Scopes`（`"Atlas can"`）以及先聚焦 `Cancel` 的两步行内 `Disconnect` 确认框。
5. **隐私页脚（`IsFooterVisible`）**：带锁图标与隐私说明（`Footer`），默认包含当前助手名称。

### 脚本化自动播放模拟

<Demo name="Scripted AutoPlay Simulation" />

配置带 `Steps`（`ConnectorSetupSimulationStep`）的 `ConnectorSetupSimulation` 并启用 `AutoPlay="true"`，即可观看 Atlas 自动连接 `Chat`、在 `CRM` 上触发 `"Needs admin approval"` 并自动重试完成。任意鼠标点击或键盘按键都会立即终止自动播放。宿主代码也可直接调用 `StartConnect(id)`、`CancelConnect(id)`、`SetAccessOpen(id, open)`、`IsAccessOpen(id)`、`Disconnect(id)`、`StopAutoPlay()` 与 `CurrentConnectedIds()`。

### ConnectorMark 图标方块

<Demo name="ConnectorMark Tiles" />

`ConnectorMark` 在安静的 36 px 圆角方块（10 px 圆角、1 px 细边框）内渲染中性 Lucide 图标，覆盖全部 `ConnectorMarkKind`（`Chat`、`Code`、`Docs`、`Drive`、`Issues`、`Calendar`、`Mail`、`Crm`、`Database`、`Analytics`、`Cloud`），支持自定义 24×24 `Glyph`，并在 `Kind == ConnectorMarkKind.None` 且无 `Glyph` 时自动回退为大写首字母徽标。

### 组合与外壳属性

`ConnectorSetup` 支持 AwAUI 标准组合钩子：`Class` 将工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **状态与按钮交叉淡化**：每个固定 60 px 行内的状态文案与操作按钮原地交叉淡化（100 ms 淡出 / 160 ms 淡入并上移 2 px），连接过程绝不引发行高跳动。
- **进度细线与滚动数字**：步骤推进以 `240 ms` 缓动填充；`Syncing` 期间 2 px 细线线性推进，同时等宽数字在预留宽度内滚动递增。
- **权限详情弹簧抽屉**：展开或折叠权限列表采用无回弹 `0.24 s` 弹簧动画，配合弹簧旋转箭头。
- **主题与时钟规范**：遵守 `ArcThemeManager.MotionLevel`（`Full`、`Reduced`、`Off`）及 `MotionLevelOverride`，由 AwAUI `UIClock` 驱动。

## 无障碍与键盘

- **结构化列表语义**：卡片暴露带标题的 `group` 与 `list`，每个可见应用项在当前搜索过滤结果中报告准确的 `aria-posinset` 与 `aria-setsize`。
- **安全的断开焦点策略**：点击 `Disconnect` 展开行内确认后，焦点首先移至安全的 `Cancel` 按钮，避免误触撤销授权；按 `Escape` 可安全退出确认。
- **礼貌型实时播报**：连接各阶段、同步完成总数、失败原因、取消与断开结果均通过 `aria-live="polite"` 播报（未接入 `ConnectHandler` 时自动附加模拟提示）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在搜索框、各行的 `Connect`/`Cancel`/`Retry`/`Connected` 按钮以及已展开的权限和断开控件之间移动焦点。 |
| `Enter` / `Space` | 发起或取消连接、重试失败连接、展开/收起权限详情，或确认/取消断开连接。 |
| `Escape` | 焦点在搜索框时清空搜索词；正在确认断开连接时取消并返回。 |

## API 参考

`ConnectorSetup` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AssistantName` | `string?` | `null` | 插值用于副标题、权限标题、断开确认提示与隐私页脚的助手名称。 |
| `AutoPlay` | `bool?` | `null` | 挂载后是否播放 `Simulation.Steps`；首次指针或键盘交互后永久停止。 |
| `Description` | `string?` | `null` | 标题下方的说明行；为 `null` 时根据 `EffectiveAssistantName` 生成。 |
| `IsFooterVisible` | `bool` | `true` | 是否显示带锁图标的底部隐私说明页脚。 |
| `IsSearchable` | `bool` | `true` | 是否在应用列表上方显示实时搜索过滤框。 |
| `Labels` | `ConnectorSetupLabels` | `Default` | 标题、按钮、连接阶段文案、计数格式与无障碍播报的完整本地化配置表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | 单实例动效级别覆盖（`Full` / `Reduced` / `Off`）。 |
| `SearchPlaceholder` | `string?` | `null` | 自定义搜索框占位文本（为 `null` 时显示 `"Search apps"`）。 |
| `SearchText` | `string?` | `""` | 当前搜索过滤文本（匹配名称、描述、账号与 `Keywords`）。 |
| `Simulation` | `ConnectorSetupSimulation?` | `Atlas default` | 内置演示应用列表、初始已连接 ID 与脚本步骤；设为 `null` 显示空列表。 |
| `Title` | `string?` | `null` | 卡片主标题（为 `null` 时显示 `"Connect your tools"`）。 |
| `ConnectedIds` | `IReadOnlyList<string>?` | `null` | 初始已连接应用 ID 列表；随着连接与断开操作自动更新。 |
| `Connectors` | `IReadOnlyList<ConnectorApp>?` | `Simulation apps` | 按序展示的应用列表；为 `null` 时回退到 `Simulation.Apps`。 |
| `Footer` | `object?` | `null` | 可选自定义页脚（`string` 或 `Node`）；为 `null` 时显示默认隐私说明。 |
| `ConnectHandler` | `ConnectorSetupConnectHandler?` | `null` | 自定义异步 OAuth 处理器，通过 `ConnectorConnectContext` 上报授权与同步进度。 |
| `DisconnectHandler` | `ConnectorSetupDisconnectHandler?` | `null` | 行内确认断开后调用的自定义异步撤销处理器。 |
| `OnAppConnected` | `Action<ConnectorApp, ConnectorConnectResult>?` | `null` | 应用连接完成时触发，传入完整 `ConnectorConnectResult`。 |
| `OnConnected` | `Action<ConnectorApp>?` | `null` | 应用连接完成时触发的简写回调。 |
| `OnConnectedIdsChanged` | `Action<IReadOnlyList<string>>?` | `null` | 连接或断开完成后触发，传入最新已连接 ID 列表。 |
| `OnDisconnected` | `Action<ConnectorApp>?` | `null` | 应用断开连接时触发。 |
| `OnReady` | `Action<ConnectorSetup>?` | `null` | 组件挂载完成后触发一次，传入实例引用。 |
| `OnSearchTextChanged` | `Action<string>?` | `null` | 用户在搜索框中输入内容时触发。 |
| `Class` | `string?` | `null` | 合并到外层卡片的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整交叉淡化、240 ms 进度细线、滚动同步数字与 0.24 秒弹簧抽屉。 |
| `Reduced` | `1` | 减弱动效：抽屉与数字直接落位，配合短暂交叉淡化。 |
| `Off` | `2` | 立即切换状态，无动画也无活动计时器。 |

### `ConnectorApp` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 在 `ConnectedIds` 中追踪的唯一连接器标识符。 |
| `Name` | `string` | `—` | 行内展示名称，同时用于无图标时的首字母徽标生成。 |
| `Description` | `string` | `—` | 处于 `Idle` 状态时显示的单行功能描述。 |
| `Kind` | `ConnectorMarkKind` | `None` | 内置中性 Lucide 图标分类（`Chat`、`Code`、`Docs` 等）。 |
| `Account` | `string?` | `null` | 连接成功后显示的账号或工作区名称。 |
| `Scopes` | `IReadOnlyList<string>?` | `null` | 展开权限抽屉后展示的自然语言权限说明列表。 |
| `Glyph` | `SvgDocument?` | `null` | 可选自定义 24×24 描边 SVG 图标，优先级高于 `Kind`。 |
| `Host` | `string?` | `null` | `Redirecting` 阶段显示的登录域名（如 `"Opening chat.example.com…"`）。 |
| `SyncCount` | `long?` | `null` | 已知首次同步条目总数，用于预留滚动计数宽度。 |
| `SyncNoun` | `string?` | `null` | 同步计数后缀的复数单位名词（`"messages"`、`"files"`、`"repositories"`）。 |
| `Keywords` | `IReadOnlyList<string>?` | `null` | 供 `SearchText` 匹配的额外搜索关键词列表。 |

### `ConnectorConnectResult` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Account` | `string?` | `null` | 授予访问权限的账号或工作区名称。 |
| `Scopes` | `IReadOnlyList<string>?` | `null` | 实际授予的权限列表，设置后覆盖 `ConnectorApp.Scopes`。 |
| `Synced` | `long?` | `null` | 首次连接完成同步的总条目数。 |

### `ConnectorMarkKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 无内置图标：优先渲染 `Glyph`，否则渲染 `Name` 的大写首字母。 |
| `Chat` | `1` | 团队聊天工具图标（对话气泡）。 |
| `Code` | `2` | 代码托管平台图标（分支符号）。 |
| `Docs` | `3` | 文档与知识库图标（文档页）。 |
| `Drive` | `4` | 云端网盘图标（文件夹）。 |
| `Issues` | `5` | 议题追踪工具图标（虚线圆点）。 |
| `Calendar` | `6` | 日历与日程工具图标。 |
| `Mail` | `7` | 电子邮件图标（信封）。 |
| `Crm` | `8` | 客户关系管理图标（多用户）。 |
| `Database` | `9` | 数据库连接图标（圆柱体）。 |
| `Analytics` | `10` | 数据分析与指标图标（柱状图）。 |
| `Cloud` | `11` | 云基础设施与部署平台图标。 |

### `ConnectorSetupLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Connect your tools"` | `Title` 为 `null` 时的默认卡片标题。 |
| `Description` | `Func<string, string>` | `—` | `Description` 为 `null` 时根据助手名称生成副标题的格式化函数。 |
| `SearchPlaceholder` | `string` | `"Search apps"` | `SearchPlaceholder` 为 `null` 时的默认搜索占位文本。 |
| `NoMatches` | `Func<string, string>` | `—` | 搜索无匹配结果时提示文案格式化函数。 |
| `Footer` | `Func<string, string>` | `—` | `Footer` 为 `null` 时根据助手名称生成隐私说明的函数。 |
| `Connect` | `string` | `"Connect"` | 空闲行操作按钮文本。 |
| `Cancel` | `string` | `"Cancel"` | 连接中与断开确认里的取消按钮文本。 |
| `Retry` | `string` | `"Retry"` | 连接失败后的重试按钮文本。 |
| `Connected` | `string` | `"Connected"` | 已连接行用于展开权限详情的按钮文本。 |
| `Redirecting` | `Func<string, string>` | `—` | 跳转阶段状态格式化函数，接收 `Host` 或 `Name`（`"Opening chat.example.com…"`）。 |
| `Authorizing` | `Func<string, string>` | `—` | 授权等待阶段状态格式化函数，接收应用名称。 |
| `Syncing` | `string` | `"Syncing"` | 滚动同步计数前的状态前缀词（`"Syncing 1,240 messages"`）。 |
| `DefaultNoun` | `string` | `"items"` | 未设置 `SyncNoun` 时的默认复数单位词。 |
| `Synced` | `Func<string, string, string>` | `—` | 同步完成状态格式化函数，接收格式化数量与单位词（`"2,480 messages synced"`）。 |
| `ConnectedStatus` | `string` | `"Connected"` | 无账号也无同步数量时的默认已连接状态文案。 |
| `ConnectFailed` | `string` | `"Couldn't connect"` | `ConnectHandler` 未提供错误消息时的默认失败提示。 |
| `ScopesHeading` | `Func<string, string>` | `—` | 权限清单抽屉标题格式化函数（`"Atlas can"`）。 |
| `NoScopes` | `string` | `"No scopes reported"` | 已连接应用未报告任何权限范围时的提示文本。 |
| `Disconnect` | `string` | `"Disconnect"` | 权限详情内发起断开连接的按钮文本。 |
| `ConfirmDisconnect` | `Func<string, string, string>` | `—` | 行内断开确认提示格式化函数（`"Disconnect Chat? Atlas loses access."`）。 |

### `ConnectorSetupSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AssistantName` | `string?` | `null` | `ConnectorSetup.AssistantName` 未设置时使用的模拟助手名称。 |
| `Apps` | `IReadOnlyList<ConnectorApp>?` | `null` | `Connectors` 为 `null` 时展示的模拟应用列表。 |
| `Connected` | `IReadOnlyList<string>?` | `null` | `ConnectedIds` 为 `null` 时初始标为已连接的应用 ID 列表。 |
| `Steps` | `IList<ConnectorSetupSimulationStep>?` | `null` | `AutoPlay` 期间按序执行的脚本化连接步骤列表。 |

### `ConnectorSetupSimulationStep` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AppId` | `string` | `—` | 目标连接器 ID（若已在连接中或已连接则自动跳过）。 |
| `Pause` | `TimeSpan` | `—` | 执行该步骤前的等待时长。 |
| `Failure` | `string?` | `null` | 授权后可选模拟的失败原因（如 `"Needs admin approval"`）。 |

## 相关组件

- [Integrations](/arc/integrations)：按分类浏览海量集成的目录网格。
- [Tool call](/arc/tool-call)：可展开的结构化工具调用参数、审批与结果卡片。
- [Agent status](/arc/agent-status)：紧凑型实时智能体活动状态胶囊。
- [Confirm morph](/arc/confirm-morph)：独立的可变形危险操作原位确认按钮。

## 源码

- `src/AwA.Arc.Special.Ai.Ops/Ai/ConnectorSetup.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`

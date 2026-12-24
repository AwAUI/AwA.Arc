---
title: "A2UI 界面"
summary: "使用 AwA.Arc 控件渲染 A2UI 1.0（智能体到用户界面）JSONL 协议载荷：智能体声明式描述界面，视图负责绘制、维护 JSON Pointer 双向数据绑定，并将用户的操作传回智能体。"
---

<Demo name="Agent-Driven A2UI v1.0 Surface & Live JSONL" />

## 何时使用

`A2UISurfaceView` 用于在 AwAUI 应用中渲染声明式的 A2UI v1.0 协议界面。当用户需要填写表单、进行选项对比或查看实时指标时，AI 智能体无需只返回纯文本，而是流式推送 JSONL 信封（`createSurface`、`updateComponents`、`updateDataModel`、`deleteSurface`），由 `A2UISurfaceView` 使用原生 AwA.Arc 控件实时物化界面。

- **结构化智能体响应**：用模型直接生成的交互表单、审批确认卡、方案对比或图表替代多轮纯文本问答。
- **受设计系统约束的运行时服务端界面**：在运行时渲染由模型或后端生成的界面，同时严格限制为已注册目录中的组件，绝不执行任意脚本或未样式化的 HTML。
- **流式渐进渲染**：可在所有组件到达前先挂载 `A2UISurfaceView`；尚未到达的子组件引用会显示骨架占位，并在后续 JSONL 行到达后原位替换。
- **多端统一协议**：在桌面端、Web 与移动端之间共用同一套 A2UI v1.0 Schema 契约，并复用 AwA.Arc 的语义设计令牌。

## 何时不用

- **编译期即可确定的静态业务页面**：请直接使用 [表单](/arc/form) 和 [卡片](/arc/card) 在 `.awaui` 或 C# 中编写，无需绕行 JSON 协议。
- **长篇叙述或技术文档回复**：如果智能体只输出富文本、表格和代码块而无交互状态绑定，请使用 [Markdown](/arc/markdown)。
- **多轮对话消息流**：需要气泡布局、时间戳与作者元数据时，请使用 [对话流](/arc/chat-thread) 承载界面消息。

## 用法

安装 `AwAUI.Arc.A2UI`，并在应用启动时注册 Arc 主题令牌与 A2UI 控件：

```bash
dotnet add package AwAUI.Arc.A2UI
```

```csharp
ArcTheme.Register();
AwA.Arc.A2UI.ArcA2UIControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

在组件状态或服务中创建并驱动 `A2UIRenderer`，随后与目标 `SurfaceId` 一同传给 `<A2UISurfaceView />`：

```xml
@using AwA.Arc.A2UI

<div class="rounded-panel border border-border bg-surface p-4">
    <A2UISurfaceView Renderer="@_renderer"
                     SurfaceId="deploy_form"
                     ShowErrorPlaceholders="true" />
</div>
```

### 编程式 C# 用法

监听 `A2UIRenderer.Outbound` 将用户动作、函数调用与校验错误发回智能体通道，并通过 `ProcessJsonl` 或 `ProcessAsync` 喂入 JSONL 数据流：

```csharp
using AwA.Arc.A2UI;

var renderer = new A2UIRenderer(new A2UIRendererOptions
{
    Catalogs = [A2UICatalogs.Basic, A2UICatalogs.Arc],
    ValidationMode = A2UIValidationMode.Lenient,
});

renderer.Outbound += (_, e) => SendToAgent(e.Envelope.ToJsonString());
renderer.UrlOpening += (_, e) => OpenSafeExternalUri(e.Uri);

renderer.ProcessJsonl(jsonlStream);

var view = new A2UISurfaceView
{
    Renderer = renderer,
    SurfaceId = "deploy_form",
    ShowErrorPlaceholders = true,
};
```

### 双向 JSON Pointer 绑定与校验

输入组件（基础目录中的 `TextField`、`CheckBox`、`ChoicePicker`、`Slider`、`DateTimeInput`，以及 Arc 目录中的 `Switch` 和 `Rating`）可绑定到 `A2UIDataModel` 中的指针路径（例如 `{"@path": "/service"}`）。用户输入会立即同步到绑定同一路径的所有组件，但不会主动发往网络，直到触发动作按钮；若 `createSurface` 开启了 `sendDataModel`，数据模型会随出站信封一同发送。

组件还支持通过 `@checks` 调用目录函数（`required`、`email`、`regex`、`length`、`numeric`、`and`、`or`、`not`）执行校验；存在阻塞型校验失败时，关联动作按钮会自动禁用。`action.functionCall` 可运行本地函数（如经由 `A2UIRenderer.UrlOpening` 的 `openUrl`），或通过 `callAgentFunction` 路由至智能体侧执行。

### 基础目录与 Arc 目录

`A2UIRenderer` 默认内置两个目录：

- **基础目录（`A2UICatalogs.Basic`）**：`https://a2ui.org/specification/v1_0/catalogs/basic/catalog.json`，包含 18 个基础布局、文本、媒体、按钮与表单组件，以及 14 个校验和格式化函数。
- **Arc 目录（`A2UICatalogs.Arc`）**：`https://github.com/AIDotNet/AwA.Arc/a2ui/catalogs/arc/v1`，包含 18 个基于 AwA.Arc 控件构建的组件（`BarChart`、`LineChart`、`DonutChart`、`Sparkline`、`Metric`、`Table`、`Timeline`、`Stepper`、`Progress`、`Alert`、`Badge`、`Avatar`、`Markdown`、`CodeBlock`、`Accordion`、`Switch`、`SegmentedControl`、`Rating`），在组件 JSON 中通过 `"@catalogId"` 指定即可启用。

你也可以加载自定义的 JSON Schema 目录并注册对应视图工厂：

```csharp
var customCatalog = A2UICatalog.FromJson(customCatalogJson);
var options = new A2UIRendererOptions
{
    Catalogs = [A2UICatalogs.Basic, A2UICatalogs.Arc, customCatalog],
};
var registry = A2UIComponentRegistry.CreateDefault()
    .Register(customCatalog.Id, "CustomCard", (node, ctx) => BuildCustomCard(node, ctx));
```

## 结构与状态

1. **界面容器**（`data-slot="a2ui-surface"`）：占满宽度的块级包装节点，解析成功后附加 `data-surface-id`，并合并 `Class` 与 `Rest`。
2. **等待状态**（`data-slot="a2ui-pending"`）：在 `createSurface` 或根节点到达前显示；若提供 `PendingContent` 则展示自定义内容，否则默认绘制三行 `Skeleton` 骨架屏。
3. **子组件流式占位**：在 `Lenient` 模式下遇到尚未到达的子组件 ID 时，使用 `PendingTemplate` 生成占位节点。
4. **诊断错误占位**：当 `ShowErrorPlaceholders` 为 `true` 时，未知组件类型或循环引用会调用 `ErrorTemplate` 或渲染紧凑的错误提示条，避免整个界面崩溃。

### 组合与外壳属性

`A2UISurfaceView` 支持 AwAUI 标准组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器上，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传至根元素。

### 设计令牌

本组件及其渲染目录控件引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

`A2UISurfaceView` 本身不叠加额外容器动画；各组件节点直接沿用对应 AwA.Arc 控件的动效行为，并遵循 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）。流式消息到达时，待定骨架会直接原位替换为真实组件，不推动周围元素。

## 无障碍与键盘

- 组件的 `@accessibility` 元数据会将 `Label` 映射为无障碍名称，`Description` 映射为描述文本，`Live` 映射为实时区域播报级别，`Hidden` 映射为辅助技术可见性。
- 由基础目录和 Arc 目录生成的交互控件保留其原生的焦点顺序、键盘快捷键与语义 ARIA 角色。
- 当独立智能体区域嵌入在大型仪表盘中时，建议通过 `Rest` 为 `A2UISurfaceView` 提供清晰的 `aria-label`。

## 响应式与性能说明

- **布局适应**：`A2UISurfaceView` 默认带有 `w-full min-w-0`，内部行、列与卡片会随父容器宽度自适应；当智能体可能输出较长内容时，请将其放入可滚动容器。
- **增量更新**：视图仅订阅 `Surface.RootChanged` 与 `Renderer.SurfaceCreated` / `SurfaceDeleted`，只有结构变化才会触发视图重建，双向输入绑定直接通过 `A2UIDataModel` 订阅局部刷新。

## API 参考

`A2UISurfaceView` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Registry` | `A2UIComponentRegistry?` | `null` | 组件注册表；为 `null` 时使用 `A2UIComponentRegistry.Default`。 |
| `Renderer` | `A2UIRenderer?` | `null` | 处理 `createSurface`、`updateDataModel` 和 `updateComponents` 的协议状态机。 |
| `ShowErrorPlaceholders` | `bool` | `false` | 为未知或存在循环引用的组件渲染紧凑诊断错误条。 |
| `Surface` | `A2UISurface?` | `null` | 直接传入要展示的界面实例；优先级高于 `SurfaceId`。 |
| `SurfaceId` | `string?` | `null` | 从 `Renderer` 中解析的目标界面标识符。 |
| `PendingContent` | `Node?` | `null` | 界面或根节点尚未到达时显示的内容；为 `null` 时显示骨架屏。 |
| `ErrorTemplate` | `Func<A2UIFallbackInfo, Node?>?` | `null` | 为未知或循环节点构建自定义占位。 |
| `PendingTemplate` | `Func<A2UIFallbackInfo, Node?>?` | `null` | 为尚未到达的子节点构建自定义占位。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |
| `ShownSurface` | `A2UISurface?` | `null` | 只读属性，返回当前已解析且未被删除的 `A2UISurface`。 |

## 配套类型

### `A2UIAccessibility`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string?` | `—` | 映射自 `@accessibility.label` 的无障碍名称。 |
| `Description` | `string?` | `—` | 映射自 `@accessibility.description` 的说明文本。 |
| `Live` | `string` | `—` | 实时区域播报策略（`off`、`polite` 或 `assertive`）。 |
| `Hidden` | `bool` | `—` | 是否对辅助技术隐藏该节点。 |

### `A2UICatalog`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | URI 形式的目录标识（`catalogId`）。 |
| `ProtocolVersion` | `string` | `—` | 目录所针对的协议版本（例如 `1.0`）。 |
| `Instructions` | `string?` | `—` | 可选的目录使用说明，可用于模型提示词。 |
| `Title` | `string?` | `—` | 来自 JSON Schema 文档的可读目录标题。 |
| `Document` | `JsonObject` | `—` | 定义目录的不可变 JSON Schema 文档对象。 |
| `Components` | `IReadOnlyDictionary<string, A2UIComponentDefinition>` | `—` | 按组件类型名索引的组件定义字典。 |
| `Functions` | `IReadOnlyDictionary<string, A2UIFunctionDefinition>` | `—` | 按函数名索引的目录函数定义字典。 |

### `A2UIComponentDefinition`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Catalog` | `A2UICatalog` | `—` | 定义该组件的所属目录。 |
| `Name` | `string` | `—` | 组件类型名称（如 `Text`、`Button`、`BarChart`）。 |
| `Schema` | `JsonObject` | `—` | 该组件在目录文档中的 JSON Schema 定义。 |
| `Properties` | `IReadOnlyDictionary<string, A2UIPropertyShape>` | `—` | 已解析的属性定义及其数据绑定形态。 |
| `Required` | `IReadOnlyCollection<string>` | `—` | Schema 中标记为必填的属性名称集合。 |
| `AllowedParents` | `IReadOnlyList<string>?` | `—` | 允许的父组件类型列表（`null` 表示不限，`Surface` 表示根节点）。 |
| `AllowedChildren` | `IReadOnlyList<string>?` | `—` | 允许的子组件类型列表（`null` 表示不限）。 |
| `IsCheckable` | `bool` | `—` | 为 true 时表示该组件支持 `@checks` 校验规则。 |
| `Description` | `string?` | `—` | Schema 中的组件描述信息（如有）。 |

### `A2UIComponentModel`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 组件在当前界面内的唯一标识符。 |
| `Type` | `string` | `—` | 解析后的组件类型名（如 `Text`、`Button`）。 |
| `Catalog` | `A2UICatalog?` | `—` | 组件解析到的目录（宽松模式下未解析时为 `null`）。 |
| `Definition` | `A2UIComponentDefinition?` | `—` | 目录中的类型定义；未知类型时为 `null`。 |
| `Properties` | `JsonObject` | `—` | 去除 `id`、`component` 和 `@` 信封键后的组件属性集。 |
| `Accessibility` | `JsonObject?` | `—` | 原始 `@accessibility` 元数据对象（如有）。 |
| `Metadata` | `JsonObject?` | `—` | 原始 `@metadata` 对象（如有）。 |
| `Checks` | `JsonArray?` | `—` | 原始 `@checks` 校验规则数组（如有）。 |
| `Raw` | `JsonObject` | `—` | 接收到的原始完整组件 JSON 对象。 |

### `A2UIComponentRegistry`（class）

将 `(catalogId, componentType)` 映射为 AwAUI 节点工厂的注册表。使用 `A2UIComponentRegistry.Default` 或 `A2UIComponentRegistry.CreateDefault()` 可继承全部基础与 Arc 目录视图，再链式调用 `.Register(catalogId, typeName, factory)` 注册自定义组件。

### `A2UIDataModel`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Version` | `int` | `—` | 每次 JSON Pointer 数据变更后单调递增的版本号。 |
| `SubscriptionCount` | `int` | `—` | 当前界面上活跃的数据路径响应式订阅数量。 |

### `A2UIFallbackInfo`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ComponentId` | `string` | `—` | 待定、未知或循环组件的标识符。 |
| `ComponentType` | `string` | `—` | 声明的组件类型名。 |
| `CatalogId` | `string?` | `—` | 目标目录标识符（若已指定）。 |
| `State` | `A2UINodeState` | `—` | 触发兜底占位模板时的节点解析状态。 |

### `A2UIFunctionDefinition`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Catalog` | `A2UICatalog` | `—` | 声明该函数的目录。 |
| `Name` | `string` | `—` | 函数名称（如 `required`、`openUrl`）。 |
| `Schema` | `JsonObject` | `—` | 目录文档中的函数 JSON Schema。 |
| `ReturnType` | `string` | `—` | 声明的返回值类型（`string`、`number`、`boolean`、`array`、`object`、`validationResult`、`any`、`void`）。 |
| `AllowedCallers` | `A2UIAllowedCallers` | `—` | 允许的调用方（渲染器、智能体或两者皆可）。 |
| `RequiresUserActivation` | `bool` | `—` | 为 true 时表示函数只能在用户手势内触发（如 `openUrl`）。 |
| `Args` | `IReadOnlyDictionary<string, A2UIPropertyShape>` | `—` | 声明的参数形态与类型字典。 |
| `Implementation` | `A2UIFunction?` | `—` | 渲染器侧的委托实现；智能体侧函数为 `null`。 |
| `Description` | `string?` | `—` | Schema 中的函数说明（如有）。 |

### `A2UINode`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Surface` | `A2UISurface` | `—` | 所属的 `A2UISurface` 实例。 |
| `Parent` | `A2UINode?` | `—` | 已解析树中的父节点；根节点为 `null`。 |
| `InstanceId` | `string` | `—` | 在同级节点中唯一且在增量更新期间保持稳定的键。 |
| `ComponentId` | `string` | `—` | 对应 `A2UIComponentModel` 的标识符。 |
| `Type` | `string` | `—` | 组件类型名称（`Text`、`Button` 等）。 |
| `State` | `A2UINodeState` | `—` | 节点当前的解析状态。 |
| `DataPath` | `string` | `—` | 当前数据作用域的 JSON Pointer（`/` 或列表模板中的元素路径）。 |
| `Index` | `int?` | `—` | 位于列表模板内部时的从零开始的项索引；否则为 `null`。 |
| `Component` | `A2UIComponentModel?` | `—` | 对应的组件模型；等待到达期间为 `null`。 |
| `Definition` | `A2UIComponentDefinition?` | `—` | 已解析的目录定义；等待中或未知类型时为 `null`。 |
| `Props` | `JsonObject` | `—` | 求值后的属性对象（子引用与动作保留原始声明形态）。 |
| `Validation` | `IReadOnlyList<A2UIValidationResult>` | `—` | 该节点上 `@checks` 规则的校验结果列表。 |
| `IsValid` | `bool` | `—` | 无阻塞型校验失败时为 true。 |
| `Accessibility` | `A2UIAccessibility` | `—` | 解析后的 `@accessibility` 元数据。 |
| `IsDisposed` | `bool` | `—` | 节点从活跃渲染树中移除后为 true。 |

### `A2UINodeState`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Resolved` | `0` | 组件已到达且其类型已在对应目录中解析。 |
| `Pending` | `1` | 组件 ID 已被父节点引用，但自身定义尚未到达。 |
| `UnknownType` | `2` | 组件类型不存在于已解析的目录中。 |
| `Cyclic` | `3` | 继续解析该子节点将在组件树中形成环路。 |

### `A2UISurface`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Renderer` | `A2UIRenderer` | `—` | 拥有该界面的渲染器实例。 |
| `Id` | `string` | `—` | 界面唯一标识符（`surfaceId`）。 |
| `ProtocolVersion` | `string` | `—` | 协商的协议版本号（`1.0`）。 |
| `DefaultCatalog` | `A2UICatalog?` | `—` | `createSurface` 指定的默认目录（未指定时为 `null`）。 |
| `AvailableCatalogs` | `IReadOnlyList<A2UICatalog>` | `—` | 该界面上组件可引用的全部可用目录列表。 |
| `SendDataModel` | `bool` | `—` | 为 true 时每次出站动作信封均附带完整数据模型。 |
| `Metadata` | `JsonObject?` | `—` | 随 `createSurface` 传入的可选 `metadata` 载荷。 |
| `DataModel` | `A2UIDataModel` | `—` | 该界面的实时 JSON Pointer 数据模型。 |
| `Components` | `IReadOnlyDictionary<string, A2UIComponentModel>` | `—` | 按组件 ID 索引的已物化组件模型集合。 |
| `Root` | `A2UINode?` | `—` | 已解析的根节点树；根节点到达前为 `null`。 |
| `IsDeleted` | `bool` | `—` | 收到 `deleteSurface` 并移除后为 true。 |

### `A2UIValidationResult`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Valid` | `bool` | `—` | 校验规则通过时为 true。 |
| `Message` | `string?` | `—` | `Valid` 为 false 时展示的校验提示信息。 |
| `Severity` | `string` | `—` | 校验严重级别（`error`、`warning` 或 `info`）。 |
| `Code` | `string?` | `—` | 可选的机器可读校验错误码。 |
| `IsBlocking` | `bool` | `—` | 为 true 时失败会阻塞并禁用关联动作触发器。 |

## 相关组件

- [Markdown](/arc/markdown)：渲染同一智能体直接返回的富文本、表格与代码块。
- [对话流](/arc/chat-thread)：支持在消息流中内嵌交互式界面的多轮对话容器。
- [表单](/arc/form)：使用 `.awaui` 或 C# 直接构建静态表单与结构化校验。
- [停靠布局](/arc/dock-layout)：IDE 级停靠工作区，支持分割窗格、文档标签、自动隐藏边栏、浮动窗口、MRU 切换与 AOT JSON 布局持久化。
- [工作流画布](/arc/workflow-canvas)：支持类型化端口、贝塞尔/正交连线、小地图、缩放控制、自动排布、剪贴板与撤销重做的节点流程图编辑器。

## 源码

- `src/AwA.Arc.A2UI/Rendering/A2UISurfaceView.cs`
- NuGet 包：`AwAUI.Arc.A2UI`

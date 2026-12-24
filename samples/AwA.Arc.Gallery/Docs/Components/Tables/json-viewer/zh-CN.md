---
title: "JSON 查看器"
summary: "支持浅/深色 OKLCH 语法着色、保留祖先路径搜索、视口虚拟化与 JSONPath 复制的可折叠 JSON 树查看器。"
---

<Demo name="Interactive inspector" />

## 何时使用

`JsonViewer` 基于零反射的 `System.Text.Json.JsonDocument` 树模型解析 `Json`、`JsonNode` 或 `JsonElement` 负载，以可逐层展开/收起的树形界面呈现数据，具备语法着色基本值、折叠摘要预览、垂直缩进参考线、实时搜索定位与行级值/路径复制能力。

- **Webhook 投递负载排查**：展示 `invoice.paid` 或 `order.updated` 事件体，设置 `InitialExpandDepth="2"` 让开发者一眼看到顶层元数据与 `data` 键，深层分支按需展开。
- **API 响应调试**：将接口返回 JSON 置于请求构造器旁，点击任意行即可在底部路径栏查看标准 JSONPath（如 `$.data.customer.roles[0]`）并一键复制值或路径。
- **结构化日志与审计详情**：嵌入可观测性抽屉或事件时间线，支持跨嵌套 `metadata` 对象的键与值即时搜索并逐步跳转匹配项。
- **大型配置与遥测数据集**：保持 `Virtualized="true"`（超过 40 个可见行自动开启），即使展开数千个节点也仅实例化当前视口范围内的 DOM 行。

## 何时不用

- **需要将整份静态代码或配置作为纯文本整体复制**：使用 [代码块](/arc/code-block)，提供行号槽和统一的标题栏复制按钮。
- **浏览文件夹、文档导航或非 JSON 层级结构**：使用 [树视图](/arc/tree-view)，面向节点选择、文件类型图标与拖放移动场景。
- **对结构一致的记录按列排序和对比**：使用 [数据表格](/arc/table) 进行列排序与多选操作。
- **原地编辑 JSON 或纯文本**：`JsonViewer` 为只读视图，需要编辑内容请使用 [代码编辑器](/arc/code-editor) 或 [多行文本框](/arc/textarea)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与表格控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<JsonViewer Json="@_webhookJson"
            InitialExpandDepth="2"
            MaxTreeHeight="420"
            IsSearchable="true"
            IsCopyable="true"
            IsPathVisible="true"
            OnCopied="@HandleCopied" />
```

### 命令式 C# 用法

```csharp
var viewer = new JsonViewer
{
    RootName = "$",
    InitialExpandDepth = 2,
    Density = JsonViewerDensity.Regular,
    Json = webhookPayload,
    OnRowSelected = (path, type) => UpdateInspectorStatus(path, type),
    OnCopied = (kind, path, text) => ShowCopyToast(kind, path),
};
```

### 结构剖析

1. **工具栏**（`ShowToolbar`、`IsSearchable`）：包含搜索胶囊框（`data-slot="arc-json-viewer-search-pill"`）、匹配计数器（`1/3` 或 `0/0`）、上/下一个匹配按钮、清空搜索按钮以及「全部展开 / 全部收起」图标按钮。
2. **树主体区**（`MaxTreeHeight`、`ViewportHeight`）：默认最大高度 `420 px` 的纵向滚动区域，绘制 1 px 垂直缩进参考线（`ShowGuides`），并高亮当前悬停或聚焦所在的活动分支。
3. **树节点行**：显示键名或数组索引、冒号、按类型着色的基本值（`String`、`Number`、`Boolean`、`Null`）、折叠状态预览（如 `{ id, name, ... }` 或子项计数），以及悬停/选中行右侧的「复制值」与「复制路径」按钮（`IsCopyable`）。
4. **分支分页行**（`PageSize`）：当 `PageSize > 0` 且子节点较多时，分支末尾显示 `"Show N more"` 按钮按页展开剩余子项。
5. **底部 JSONPath 状态栏**（`IsPathVisible`）：展示当前活动行的完整路径（以 `RootName` 开头，默认 `"$"`）、`JsonViewerValueType` 类型徽标及快捷复制路径按钮。
6. **解析错误提示**（`data-slot="arc-json-viewer-error"`、`role="alert"`）：当 `Json` 文本格式不合法时，代替树主体渲染内联危险态诊断信息。

### 数据输入优先级（`Json`、`Value`、`Element`）

`JsonViewer` 支持三种数据源并按固定优先级生效：`Element`（`JsonElement?`）优先级最高，其次是 `Value`（`JsonNode?`），最后是 `Json`（`string`）。当输入数据变更时，展开状态会重置为 `DefaultExpandDepth ?? InitialExpandDepth`，活动搜索重新计算，滚动条回到顶部。

### 5,000 节点视口虚拟化

通过扁平可见行投影与视口窗口裁剪（`Virtualized="true"`、`VirtualizationThreshold="40"`、`Overscan="5"`），即使全部 5,000 个节点均处于展开状态，实际挂载的 DOM 行数也始终控制在可见视口范围内（约 15–30 行）。

<Demo name="5,000-node virtualized viewport" />

### 非法 JSON 错误状态

组件内部安全捕获 `JsonException` 而不会抛出未处理异常，直接在树区渲染具备无障碍语义 `role="alert"` 的错误诊断条，并通过 `ParseError` 属性对外暴露详情。

<Demo name="Malformed JSON error state" />

```xml
@using AwA.Arc

<JsonViewer Json="@("{ \"broken\": [1, 2, }")" />
```

### 密度预设与命令式 API

- **行密度**（`JsonViewerDensity`）：`Regular` 采用 30 px 行高、16 px 缩进和 13 px 等宽字体；`Compact` 采用 24 px 行高、12 px 缩进和 12 px 字体。当 `Density` 为 `null` 时自动跟随 `ArcThemeManager.Tokens.Density`。
- **命令式方法**：可通过组件引用（或 `OnReady` 回调）调用 `ExpandAll()`、`CollapseAll()`、`Expand(path)`、`Collapse(path)`、`Toggle(path)`、`SetQuery(query)`、`NextMatch()`、`PreviousMatch()`、`FocusPath(path)`、`SetScrollTop(offset)` 与 `CopyRow(path, kind)`。

### 组合与通用属性

所有 AwA.Arc 控件均支持统一的 AwAUI 组合挂钩：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **分支手风琴弹簧**：在非虚拟化且 `ArcMotionLevel.Full` 模式下展开分支时，新显现的子行通过 `RowAccordionAnimator` 以平滑高度弹簧与 18 ms 级联延迟（`slideFromX: -4`）渐入。
- **虚拟化自动接管**：一旦可见行数超过 `VirtualizationThreshold` 或处于虚拟化窗口模式，行手风琴计时器会自动取消，确保滚动保持 O(1) 渲染开销。
- 遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：**Full** 播放手风琴与微交互过渡，**Reduced** 立即更新行状态并保留柔和淡入淡出，**Off** 立即直达最终状态。

## 无障碍与键盘

- **语义角色**：树主体暴露 `role="tree"`，解析错误条暴露 `role="alert"`，装饰性缩进参考线与图标均标记 `aria-hidden="true"`。
- **ARIA 属性**：搜索与跳转按钮分别设置 `aria-label="Search JSON"`、`"Previous match"`、`"Next match"` 与 `"Clear search"`，支持完整的键盘树导航与复制快捷键。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` / `ArrowUp` | 移动焦点到上一行或下一行可见节点并自动滚动入视口。 |
| `ArrowRight` | 展开已收起的分支；若分支已展开则进入其第一个子节点。 |
| `ArrowLeft` | 收起已展开的分支；若已收起或为叶子节点则跳转到父节点。 |
| `Home` / `End` | 跳到第一行（根节点）或最后一行可见节点。 |
| `Enter` / `Space` | 切换分支展开/收起状态；在 `"Show N more"` 行上加载下一页子节点。 |
| `Ctrl+C` / `Cmd+C` | 复制当前聚焦行的 JSON 值（`JsonViewerCopyKind.Value`）。 |
| `Ctrl+Shift+C` / `Cmd+Shift+C` | 复制当前聚焦行的 JSONPath 路径（`JsonViewerCopyKind.Path`）。 |
| `Enter` / `Shift+Enter`（搜索框中） | 跳转到下一个或上一个搜索匹配项。 |
| `Escape`（搜索框中） | 当搜索关键字非空时清空当前查询。 |

## API 参考

`JsonViewer` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultExpandDepth` | `int?` | `null` | 设置后覆盖 `InitialExpandDepth` 的初始展开深度。 |
| `Density` | `JsonViewerDensity?` | `null` | `Regular`（30 px）或 `Compact`（24 px）行高密度；为 null 时跟随主题密度。 |
| `Element` | `JsonElement?` | `null` | 可选 `JsonElement` 输入源（安全克隆，优先级最高）。 |
| `FilterMatchesOnly` | `bool` | `true` | 搜索时是否仅保留匹配节点及其祖先路径并隐藏无关节点。 |
| `InitialExpandDepth` | `int` | `2` | 首次加载时自动展开的树嵌套层级深度。 |
| `IsCopyable` | `bool` | `true` | 是否显示行悬停复制值/复制路径操作与底部路径复制按钮。 |
| `IsPathVisible` | `bool` | `true` | 是否显示底部的活动 JSONPath 路径栏与类型徽标。 |
| `IsSearchable` | `bool` | `true` | 是否启用不区分大小写的键值实时搜索及匹配计数跳转。 |
| `Json` | `string` | `"{}"` | 通过零反射 `System.Text.Json.JsonDocument` 解析的原始 JSON 字符串。 |
| `MaxTreeHeight` | `double` | `420` | 树主体滚动区域的最大高度（px）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级动效级别覆盖；为 null 时跟随 `ArcThemeManager.MotionLevel`。 |
| `Overscan` | `int` | `5` | 在可见视口上下额外预渲染的缓冲行数。 |
| `PageSize` | `int` | `0` | 可选单分支子节点分页大小（`0` 表示不分页并依赖视口虚拟化；`> 0` 显示 `"Show N more"`）。 |
| `Query` | `string?` | `null` | 受控搜索关键字；为 null 时由组件内部管理搜索状态。 |
| `RootName` | `string` | `"$"` | JSONPath 格式化根节点前缀（例如 `$.user.roles[0]`）。 |
| `SearchPlaceholder` | `string` | `"Search keys and values"` | 搜索输入框的占位提示文本。 |
| `ShowGuides` | `bool` | `true` | 是否绘制 1 px 垂直缩进参考线并高亮当前活动分支。 |
| `ShowToolbar` | `bool` | `true` | 是否显示顶部搜索与全部展开/收起工具栏。 |
| `Value` | `JsonNode?` | `null` | 可选 `JsonNode` 输入源（优先级高于 `Json`）。 |
| `ViewportHeight` | `double?` | `null` | 显式指定的滚动视口高度（px），默认取 `MaxTreeHeight`。 |
| `VirtualizationThreshold` | `int` | `40` | 自动启用视口行虚拟化的总行数阈值。 |
| `Virtualized` | `bool` | `true` | 在超过 `VirtualizationThreshold` 时启用视口行虚拟化。 |
| `OnCopied` | `Action<JsonViewerCopyKind, string, string>?` | `null` | 执行复制操作时触发，参数为 `(kind, path, copiedText)`。 |
| `OnReady` | `Action<JsonViewer>?` | `null` | 首次挂载完成后触发一次，传入当前组件实例。 |
| `OnRowSelected` | `Action<string, JsonViewerValueType>?` | `null` | 活动行变化时触发，参数为 `(path, valueType)`。 |
| `QueryChanged` | `Action<string>?` | `null` | 搜索关键字变化时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根渲染元素的未匹配属性字典。 |
| `ActiveMatchIndex` | `int` | `0` | 只读属性，当前高亮匹配项的从 0 开始的索引。 |
| `BuildCount` | `int` | `0` | 只读属性，`Build()` 累计执行次数，用于性能诊断。 |
| `CurrentPath` | `string?` | `null` | 只读属性，当前活动行的完整 JSONPath。 |
| `HasActiveAnimationTimer` | `bool` | `false` | 只读属性，指示展开/收起手风琴动画计时器是否处于活动状态。 |
| `IsVirtualized` | `bool` | `false` | 只读属性，指示当前渲染是否已激活视口窗口化。 |
| `MatchCount` | `int` | `0` | 只读属性，当前搜索查询命中的总匹配数。 |
| `ParseError` | `string?` | `null` | 只读属性，JSON 解析错误信息；解析成功时为 `null`。 |
| `RealizedRowCount` | `int` | `0` | 只读属性，当前视口窗口内实际渲染的 DOM 行数。 |
| `TotalVisibleRowCount` | `int` | `0` | 只读属性，展开并过滤后树模型的总可见行数。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整的弹簧物理效果与行展开/收起动画。 |
| `Reduced` | `1` | 减弱动效：保留快速淡入淡出，禁用高度与位移动画。 |
| `Off` | `2` | 关闭所有动画计时器，状态切换立即生效。 |

### `JsonViewerCopyKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Value` | `0` | 复制当前行的基本值或格式化后的子 JSON 文本。 |
| `Path` | `1` | 复制当前行对应的格式化 JSONPath 路径（如 `$.data.items[0]`）。 |

### `JsonViewerDensity` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Regular` | `0` | 标准行密度（30 px 行高、16 px 缩进、13 px 字体）。 |
| `Compact` | `1` | 紧凑行密度（24 px 行高、12 px 缩进、12 px 字体）。 |

### `JsonViewerValueType` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Object` | `0` | JSON 对象节点（`{ ... }`）。 |
| `Array` | `1` | JSON 数组节点（`[ ... ]`）。 |
| `String` | `2` | JSON 字符串基本值。 |
| `Number` | `3` | JSON 数值基本值。 |
| `Boolean` | `4` | JSON 布尔基本值（`true` 或 `false`）。 |
| `Null` | `5` | JSON `null` 字面量。 |

## 相关组件

- [代码块](/arc/code-block)：以只读等宽文本展示完整源码或 JSON 片段并提供整体复制。
- [树视图](/arc/tree-view)：用于文件、目录或可选项的层级导航树。
- [数据表格](/arc/table)：适合结构一致记录的多列排序与比较表格。
- [复制按钮](/arc/copy-button)：适合单独复制 ID、令牌或 URL 的轻量内联按钮。

## 源码

- `src/AwA.Arc.Tables/Tables/JsonViewer.cs`
- NuGet 包：`AwAUI.Arc`

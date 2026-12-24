---
title: "流式标签页"
summary: "支持胶囊与下划线两种外观的流式标签条，具备零重建平滑指示器、BlurSwap 面板切换与完整键盘导航。"
---

<Demo name="Playground" />

## 何时使用

`FluidTabControl` 通过统一的 `Items` 数据模型驱动标签页与内容面板：激活指示器支持悬浮胶囊（`Pill`）和底部下划线（`Underline`）两种风格，在初次挂载后通过 `SetStyleOverrides` 直接更新位移与宽度，实现零 VDOM 重建的 60 fps 滑动；切换面板时则借助 `ArcBlurSwap` 完成自然的模糊交叉过渡。

- **监控与集群仪表盘**：在 `Overview`、`Metrics`（带 `"Live"` 状态徽标）、`Webhooks`（带数量徽标）和 `Settings` 之间快速切换，保持顶部指标状态清晰直观。
- **设置面板与模态抽屉**：在设置页或侧边抽屉中配合 `FluidTabVariant.Underline` 与 `FullWidth = true`，让 `General`、`Members`、`Security` 等标签等宽铺满容器。
- **数据驱动的标签栏**：直接传入包含 `Icon`、`Badge`、`Disabled` 与 `Content` 的 `FluidTabItem` 集合，无需手写多组触发器与面板节点。
- **受控导航状态同步**：绑定 `ActiveId` 与 `ActiveIdChanged`，将当前标签页状态同步到路由参数或视图模型。

## 何时不用

- **需要完全自由组合的子节点结构**：若希望分别编写 `TabsList`、`TabsTrigger`、`TabsContent` 或使用 `ForceMount` 保留非激活面板状态，请使用[标签页](/arc/tabs)。
- **不带内容面板的紧凑值切换**（如按日/周/月切换统计周期）：请使用[分段控制器](/arc/segmented-control)。
- **适合同屏顺序展开阅读的折叠段落**：请使用[手风琴](/arc/accordion)。
- **分页数据或分步向导**：长列表翻页请使用[分页](/arc/pagination)，有序流程请使用[步骤条](/arc/stepper)。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册一次 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<FluidTabControl Variant="FluidTabVariant.Pill"
                 DefaultActiveId="overview"
                 Items="@_tabs" />

@code {
    IReadOnlyList<FluidTabItem> _tabs =>
    [
        new("overview", "Overview", new Text("All 12 edge nodes healthy."), ArcIcons.Activity),
        new("metrics", "Metrics", new Text("P99: 28.1ms · 14.2k req/s."), ArcIcons.ChartLine, Badge: "Live"),
        new("settings", "Settings", new Text("Configure retention and alerts."), ArcIcons.Settings),
    ];
}
```

### 编程式 C# 用法

```csharp
using AwA.Arc;
using AwAUI.UI;

var tabs = new FluidTabControl
{
    Variant = FluidTabVariant.Pill,
    DefaultActiveId = "overview",
    Items =
    [
        new FluidTabItem("overview", "Overview", new Text("All 12 edge nodes healthy."), ArcIcons.Activity),
        new FluidTabItem("metrics", "Metrics", new Text("P99: 28.1ms · 14.2k req/s."), ArcIcons.ChartLine, Badge: "Live"),
        new FluidTabItem("webhooks", "Webhooks", new Text("3 active webhook endpoints."), ArcIcons.Zap, Badge: "3"),
        new FluidTabItem("billing", "Billing", new Text("Managed by org owner."), ArcIcons.Lock, Disabled: true),
    ],
    ActiveIdChanged = id => OnTabSelected(id),
};
```

### 结构剖析

1. **标签列表**（`data-slot="arc-fluid-tab-list"`，`role="tablist"`）：在 `Pill` 模式下渲染带圆角边框的浅色轨道，在 `Underline` 模式下渲染全宽底边框轨道。
2. **滑动指示器**（`data-slot="arc-fluid-tab-indicator"`）：单个非交互 `Span`（`aria-hidden="true"`），通过 `ArcLayoutWatch` 测量激活标签的几何矩形，并以 `translateX(...)` 与 `width` 实时贴合。
3. **标签按钮**（`data-slot="arc-fluid-tab"`，`role="tab"`）：支持可选的 `14px` 图标（`Icon`）、单行截断 `Label` 与胶囊徽标（`Badge`）。禁用标签透明度降至 `40%`，且键盘方向键会自动跳过。
4. **BlurSwap 面板**（`data-slot="arc-fluid-tab-panel"`，`role="tabpanel"`）：当激活项的 `Content` 不为 `null` 时，通过 `ArcBlurSwap`（`Mode = ArcSwapMode.BlurSwap`）承载面板内容并记录切换方向。

### 外观变体与布局

- **`FluidTabVariant.Pill`**（默认）：带抬升表面卡片感的分段胶囊指示器（`rounded-pill border border-border bg-surface shadow-resting`），适合卡片顶部与工具栏。
- **`FluidTabVariant.Underline`**：简约底边线标签条，底部带有 `2px` 强调色滑动指示条（`bg-accent`），适合全宽页面头部、设置抽屉与弹窗页眉。
- **`FullWidth`**：设为 `true` 时，所有标签按钮均分（`flex-1`）整行可用宽度。

## 示例

### 全宽下划线标签页

在设置面板和模态抽屉中搭配 `FluidTabVariant.Underline` 与 `FullWidth = true`，让多个设置分组均匀分布于标题栏。

<Demo name="Full-width underline tabs" />

```xml
@using AwA.Arc

<FluidTabControl Variant="FluidTabVariant.Underline"
                 FullWidth="true"
                 Items="@_settingsTabs" />
```

```csharp
new FluidTabControl
{
    Variant = FluidTabVariant.Underline,
    FullWidth = true,
    Items = settingsTabs,
};
```

## 动效

- **零重建滑块指示器**：初次挂载测量完成后，后续切换 `ActiveId`、变更 `Variant`/`FullWidth` 或调整容器尺寸时，仅通过 `Element.SetStyleOverrides` 直接更新指示器的 `transform: translateX(...)` 与 `width`，不会触发组件树重建。
- **BlurSwap 内容过渡**：面板切换由 `ArcBlurSwap` 依据 `ContentKey = activeId` 驱动平滑的模糊与淡入淡出，并通过 `data-direction`（`"next"` / `"prev"`）记录前进或后退方向。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放完整弹簧与模糊过渡，**Reduced** 退化为无空间位移的短时交叉淡化，**Off** 立即切换完成。

## 无障碍与键盘

- **ARIA 角色与属性**：标签容器具备 `role="tablist"`，每个标签按钮具有 `role="tab"`、`aria-selected` 及选中时的 `data-state="active"`，内容面板具备 `role="tabpanel"`；装饰性指示器设置 `aria-hidden="true"`。
- **禁用状态跳过**：`Disabled = true` 的标签无法点击，且在使用 `ArrowLeft`、`ArrowRight`、`Home`、`End` 移动焦点时会自动跳过。
- **多标签组命名**：同一页面存在多组标签页时，建议通过 `Rest` 传入语义明确的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在标签列表与当前激活面板内部的可聚焦控件之间移动焦点。 |
| `ArrowRight` | 聚焦并选中下一个可用标签（到达末尾时循环回首项）。 |
| `ArrowLeft` | 聚焦并选中上一个可用标签（到达首项时循环至末项）。 |
| `Home` | 聚焦并选中第一个可用标签。 |
| `End` | 聚焦并选中最后一个可用标签。 |

## API 参考

`FluidTabControl` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<FluidTabItem>` | `[]` | 按顺序排列的标签项集合，包含 `Id`、`Label`、可选 `Content`、`Icon`、`Badge` 与 `Disabled`。 |
| `ActiveId` | `string?` | `null` | 受控模式下的当前激活标签 ID；需配合 `ActiveIdChanged` 使用。 |
| `DefaultActiveId` | `string?` | `null` | 非受控模式下的初始激活标签 ID（未指定时默认选中第一项）。 |
| `ActiveIdChanged` | `Action<string>?` | `null` | 激活标签变化时触发的回调，传入新的标签 ID。 |
| `Variant` | `FluidTabVariant` | `FluidTabVariant.Pill` | 标签条视觉风格（`Pill` 胶囊或 `Underline` 下划线）。 |
| `FullWidth` | `bool` | `false` | 为 `true` 时所有标签等宽拉伸铺满容器宽度。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性。 |

## 配套类型

### `FluidTabItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 标签项的唯一稳定标识符，同时用作元素 `Key`。 |
| `Label` | `string` | `—` | 标签按钮上显示的文本名称。 |
| `Content` | `Node?` | `null` | 该标签激活时通过 `ArcBlurSwap` 渲染的面板内容。 |
| `Icon` | `SvgDocument?` | `null` | 显示在标签文字左侧的可选 `14px` 图标。 |
| `Badge` | `string?` | `null` | 显示在标签文字右侧的可选胶囊徽标文本（如 `"Live"` 或 `"3"`）。 |
| `Disabled` | `bool` | `false` | 禁用该标签的点击与键盘选中，方向键会自动跳过。 |

### `FluidTabVariant`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pill` | `0` | 圆角浅底轨道，激活标签背后带有抬升表面质感的滑动胶囊指示器。 |
| `Underline` | `1` | 带底边框的极简标签条，激活标签下方带有 `2px` 强调色滑动下划线。 |

## 相关组件

- [标签页](/arc/tabs)：支持 `TabsList` / `TabsTrigger` / `TabsContent` 组合写法及 `ForceMount` 的基础标签页。
- [分段控制器](/arc/segmented-control)：不带内容面板的紧凑型行内选项切换器。
- [面包屑](/arc/breadcrumb)：展示页面层级路径与返回入口的导航组件。
- [分页](/arc/pagination)：支持省略号折叠与上下页导航的页码选择器。
- [变形巨型菜单](/arc/mega-menu-morph)：带滑动高亮胶囊与共享变形浮层视口的顶部导航栏。

## 源码

- `src/AwA.Arc.Primitives/Navigation/FluidTabControl.cs`
- NuGet 包：`AwAUI.Arc`

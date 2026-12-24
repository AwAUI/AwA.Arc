---
title: "面包屑"
summary: "显示页面在层级结构中位置的导航路径，支持箭头或自定义分隔符及当前页强调。"
---

<Demo name="Default" />

## 何时使用

`Breadcrumb` 用于展示从区域根节点到当前页面的完整层级路径（例如 Workspace → Design System → Navigation → Breadcrumb）。它通常位于页面标题上方，回答“我当前在哪里”，并提供一键返回任意上级层级的入口。在桌面端或单页应用中，它也可以表示客户端内部路径（例如文件夹目录），点击上级节点时通过 `OnClick` 回调切换当前视图。

- **管理后台账单与账户层级**：显示 `Workspace > Billing > Invoices > inv_2026_0412`，让管理员一眼确认所属工作区与板块，并快速返回上级列表。
- **文件浏览器与资源库**：映射嵌套目录（`src > AwA.Arc > Navigation > Breadcrumb.cs`），点击任一祖先节点即可回到对应目录。
- **深层设置树**：用户从搜索结果或深链接直达 `Organization > Security > Single sign-on` 时，面包屑提供清晰的回退路径。
- **排障记录与资源详情**：当同一编号可能出现在多个团队下时，通过路径明确归属上下文（`Platform > Incidents > INC-2026-114`）。

## 何时不用

- **浏览可展开收起的完整层级树**：请使用[树形视图](/arc/tree-view)，以便同时查看各层兄弟节点并保持分支展开。
- **在同一对象的并列视图间切换**（如概览、动态与设置）：请使用[标签页](/arc/tabs)或[流式标签页](/arc/fluid-tab-control)。
- **在分页集合中前后翻页**：请使用[分页](/arc/pagination)，它负责页码窗口与总页数计算。
- **必须按固定顺序完成的步骤流程**（如配送、付款与确认）：请使用[步骤条](/arc/stepper)表达进度与步骤状态。
- **在表单中从列表选取单个值**：请使用[选择器](/arc/select)或[组合框](/arc/combobox)。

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

<Breadcrumb Items="@trail" />

@code {
    IReadOnlyList<BreadcrumbItem> trail =>
    [
        new BreadcrumbItem("Workspace", OnClick: GoWorkspace),
        new BreadcrumbItem("Design System", OnClick: GoDesignSystem),
        new BreadcrumbItem("Navigation", OnClick: GoNavigation),
        new BreadcrumbItem("Breadcrumb", IsCurrent: true),
    ];
}
```

### 编程式 C# 用法

```csharp
using AwA.Arc;

var breadcrumb = new Breadcrumb
{
    Items =
    [
        new BreadcrumbItem("Workspace", OnClick: GoWorkspace),
        new BreadcrumbItem("Design System", OnClick: GoDesignSystem),
        new BreadcrumbItem("Navigation", OnClick: GoNavigation),
        new BreadcrumbItem("Breadcrumb", IsCurrent: true),
    ],
};
```

### 结构剖析

1. **导航地标**（`role="navigation"`）：包裹有序语义列表（`role="list"`），采用 `flex-wrap` 自动换行与 `6px`（`gap-1.5`）间距；`aria-label` 默认为 `"Breadcrumb"`，可通过 `Rest` 覆盖。
2. **分隔符**（`data-slot="arc-breadcrumb-separator"`）：默认渲染 `ArcIcons.ChevronRight`（`size-3.5`），使用弱化颜色并设置 `aria-hidden="true"`，除首项外在每一项前渲染。
3. **可交互祖先节点**（`data-slot="arc-breadcrumb-link"`）：当 `IsCurrent` 为 `false` 且设置了 `OnClick` 或 `Href` 时渲染。若提供 `Href` 则使用 `Role.Link`，否则使用 `Role.Button`，悬停时变色并具备 `focus-visible:ring-2` 焦点环。
4. **静态中间节点**（`data-slot="arc-breadcrumb-label"`）：既无 `OnClick` 也无 `Href` 时渲染为纯文本，适合仅用于分组展示而无独立页面的路径段。
5. **当前节点**（`data-slot="arc-breadcrumb-current"`）：当 `IsCurrent` 为 `true` 时以 `font-semibold text-foreground` 强调渲染并附带 `aria-current="page"`，不会生成指向自身的无效链接。

### 链接与页内回调

每个 `BreadcrumbItem` 同时支持 `Href` 与 `OnClick`：

- 页内视图切换优先使用 `OnClick`，在当前窗口中直接更新状态。
- 需要标准 URL 跳转时提供 `Href`（可与 `OnClick` 共用），组件会自动设置 `Role.Link` 与 `href` 属性。
- 两者均省略时，该节点以纯文本呈现且不参与 Tab 聚焦。

### 换行与长路径处理

内部列表启用了 `flex-wrap`，当容器宽度较窄时路径会自动换行而不会产生横向溢出。建议将每个节点的文案控制在 1–2 个词，并使最后一项 `IsCurrent: true` 的文案与下方页面标题保持一致。

## 示例

### 自定义分隔符

向 `Separator` 传入任意 `Node`（如 `/` 文本或自定义图标），即可替换默认的右尖括号分隔符。

<Demo name="Custom Separator" />

```xml
@using AwA.Arc

<Breadcrumb Separator="@slash" Items="@pathItems" />

@code {
    Node slash => new Text("/") { Class = "px-0.5 text-muted" };
    IReadOnlyList<BreadcrumbItem> pathItems =>
    [
        new BreadcrumbItem("src", OnClick: OpenSrc),
        new BreadcrumbItem("AwA.Arc", OnClick: OpenArc),
        new BreadcrumbItem("Navigation", OnClick: OpenNav),
        new BreadcrumbItem("Breadcrumb.cs", IsCurrent: true),
    ];
}
```

## 动效

`Breadcrumb` 保持克制轻量的交互反馈：可点击节点仅在悬停与聚焦时执行颜色过渡（`transition-colors`），不引入引发排班抖动的位移变换，确保在各种 `ArcThemeManager.MotionLevel` 设置下都能立即响应返回操作。

## 无障碍与键盘

- **语义地标与列表**：根节点具备 `role="navigation"`（默认 `aria-label="Breadcrumb"`，可通过 `Rest` 自定义），内部使用 `role="list"` 与 `role="listitem"` 组织路径层级。
- **当前页标识**：`IsCurrent = true` 的节点渲染为带 `aria-current="page"` 的非交互文本，屏幕阅读器会播报其为当前页面，且不会占用键盘焦点顺序。
- **隐藏分隔符**：分隔符设置 `role="presentation"` 与 `aria-hidden="true"`，避免读屏器重复朗读装饰性符号。
- **多地标区分**：当页面存在多个导航区域时，请通过 `Rest` 传入更具语义的 `aria-label`（例如 `"文件路径"`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在可交互的祖先路径节点之间移动焦点；静态文本与当前页节点自动跳过。 |
| `Enter` / `Space` | 激活当前聚焦的路径节点，并触发其 `OnClick` 回调（未调用 `DefaultPrevented` 时）。 |

## API 参考

`Breadcrumb` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<BreadcrumbItem>?` | `null` | 按顺序排列的路径段集合，包含 `Label`、`Href`、`OnClick` 与 `IsCurrent`。 |
| `Separator` | `Node?` | `ChevronRight` | 相邻路径段之间渲染的自定义分隔符节点。 |
| `Class` | `string?` | `null` | 合并到根导航容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性（如自定义 `aria-label`）。 |

## 配套类型

### `BreadcrumbItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `""` | 路径段在界面上显示的文本标签。 |
| `Href` | `string?` | `null` | 可选目标链接地址；非空时以 `Role.Link` 渲染并附带 `href` 属性。 |
| `OnClick` | `Action?` | `null` | 点击或键盘激活可交互非当前节点时触发的回调。 |
| `IsCurrent` | `bool` | `false` | 标记为当前所在页面，应用粗体前景色与 `aria-current="page"`。 |

## 相关组件

- [标签页](/arc/tabs)：支持 Pill 与 Line 变体的标签页组件，协调触发器与内容面板切换。
- [流式标签页](/arc/fluid-tab-control)：带零重建滑块指示器、BlurSwap 面板切换与键盘导航的流式标签条。
- [分页](/arc/pagination)：支持省略号折叠与上一页/下一页导航的页码选择器。
- [页头](/arc/page-header)：将面包屑路径、页面标题与操作按钮整合为一体的标准页头区块。
- [树形视图](/arc/tree-view)：用于展开与浏览多层级目录结构的树形组件。

## 源码

- `src/AwA.Arc.Primitives/Navigation/Breadcrumb.cs`
- NuGet 包：`AwAUI.Arc`

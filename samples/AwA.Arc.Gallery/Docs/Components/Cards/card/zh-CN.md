---
title: "卡片"
summary: "模块化的 Arc 表面容器，提供 CardHeader、CardTitle、CardDescription、CardContent 与 CardFooter 插槽，并支持浮起阴影与交互状态。"
---

<Demo name="Status Updates" />

## 何时使用

`Card` 是 AwA.Arc 中最基础的分组表面容器，使用统一的边框、圆角、内边距和阴影令牌，将项目摘要、版本发布信息、账单概览或可选择的工作区磁贴收拢在同一视觉边界内。配合 `CardHeader`、`CardTitle`、`CardDescription`、`CardContent` 与 `CardFooter` 五个插槽组件，网格中的所有卡片都能保持一致的纵向节奏，无需在每个页面重复手写间距。

- **工作区与项目网格**：在控制台或列表页中为每个项目、环境或代码库提供一张卡片，包含标题、简短说明、状态徽章以及底部的操作按钮。
- **设置与摘要面板**：通过 `Elevated="true"` 启用抬升表面与更强的阴影层级，将配置分组、发布状态或账号概览从背景画布中区分出来。
- **可点击的选择磁贴**：设置 `Interactive="true"` 或绑定 `OnClick`，使整张卡片成为可点击目标，自动获得手型指针、悬停边框强调、抬升阴影与键盘聚焦环。
- **结构化记录预览**：用 `CardHeader` 展示身份与标题，用 `CardContent` 放紧凑的元数据或进度指示，用 `CardFooter` 承载一到两个操作按钮。

## 何时不用

- **仅展示单个核心 KPI 与涨跌趋势标签**：请使用 [指标卡（Metric card）](/arc/metric-card)，内置等宽数字、趋势徽章、角标图标与底部折线插槽。
- **无数据、搜索无结果或首次引导占位**：请使用 [空状态（Empty state）](/arc/empty-state)，提供居中虚线框、图标徽章、说明文案与主行动按钮。
- **需要点击后在原位展开/收起正文**：请使用 [可展开卡片（Expandable card）](/arc/expandable-card)。
- **按列对比大量结构化记录**：请使用 [表格（Table）](/arc/table) 或 [数据网格（Data grid）](/arc/data-grid)，以便在对齐的列中扫描与排序字段。
- **阻塞式的确认或独立编辑表单**：请使用 [对话框（Dialog）](/arc/dialog)，以浮层形式承载独立任务。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件样式：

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

<Card class="w-full max-w-md">
    <CardHeader>
        <CardTitle>Weekly digest</CardTitle>
        <CardDescription>Highlights from every team, every Friday.</CardDescription>
    </CardHeader>
    <CardContent>
        <text class="text-sm text-secondary">Active release: v0.1.0-rc4</text>
    </CardContent>
    <CardFooter class="justify-end">
        <Button Variant="@ButtonVariant.Secondary" Size="@ControlSize.Small">View logs</Button>
        <Button Size="@ControlSize.Small">Deploy now</Button>
    </CardFooter>
</Card>
```

### C# 组件用法

```csharp
using AwA.Arc;
using AwAUI.UI;

var card = new Card
{
    Class = "w-full max-w-md",
    Children =
    [
        new CardHeader
        {
            Children =
            [
                new CardTitle { Children = ["Weekly digest"] },
                new CardDescription { Children = ["Highlights from every team, every Friday."] },
            ],
        },
        new CardContent
        {
            Children = [new Text("Active release: v0.1.0-rc4") { Class = "text-sm text-secondary" }],
        },
        new CardFooter
        {
            Class = "justify-end",
            Children =
            [
                new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = ["View logs"] },
                new Button { Size = ControlSize.Small, Children = ["Deploy now"] },
            ],
        },
    ],
};
```

### 结构组成

`Card` 由根容器与同一文件内提供的五个轻量插槽组件构成：

1. **根容器（`Card`）**：渲染纵向 Flex 容器（`flex flex-col rounded-panel border border-border text-foreground`），根据 `Elevated` 切换静止表面（`bg-surface shadow-resting`）或抬升表面（`bg-surface-raised shadow-raised`）。
2. **`CardHeader`**：顶部内边距区域（`gap-1.5 px-6 pt-6 pb-3`），用于组织标题、状态徽章与描述。
3. **`CardTitle`**：语义化标题节点（`Role.Heading`），默认使用 `text-lg font-semibold leading-tight tracking-tight text-foreground`。
4. **`CardDescription`**：辅助说明文本（`text-sm leading-relaxed text-secondary`）。
5. **`CardContent`**：主体内容插槽（`px-6 py-3`），可放置正文、标签列表、状态栏或表单控件。
6. **`CardFooter`**：底部横向操作栏（`flex items-center gap-3 px-6 pt-3 pb-6`），可通过 `Class` 追加 `justify-end` 或 `justify-between` 控制对齐。

### 插槽与组合方式

所有插槽组件（`CardHeader`、`CardTitle`、`CardDescription`、`CardContent`、`CardFooter`）均支持 `Class`、`Children` 与 `Rest`，并通过 `TailwindMerge` 合并类名，确保自定义内边距或背景色不会与默认样式冲突。不需要的区域可直接省略——例如精简信息卡可以只放 `CardHeader`，而不必渲染 `CardContent` 或 `CardFooter`。

### 文案与排版建议

- **标题**：使用简短的名词短语（如“每周摘要”“账单概览”），保持网格列之间的标题行高一致。
- **描述**：控制在 1–2 句话内，补充卡片的用途或覆盖范围，避免与标题语义重复。
- **底部操作**：建议每张卡片底部只保留一个主操作和至多一个次操作；多步骤编辑请放到独立页面或 [对话框（Dialog）](/arc/dialog) 中。

## 示例

### 浮起阴影与交互状态

通过 `Elevated` 启用抬升背景与阴影层级（`bg-surface-raised shadow-raised`）；通过 `Interactive`（或绑定 `OnClick`）启用可点击表面，在悬停时强化边框与阴影（`hover:border-border-strong hover:shadow-raised`）并输出 `data-interactive="true"`。

<Demo name="Elevated & Interactive" />

```xml
@using AwA.Arc

<div class="grid w-full max-w-xl grid-cols-1 gap-4 sm:grid-cols-2">
    <Card Elevated="true">
        <CardHeader>
            <CardTitle>Elevated surface</CardTitle>
            <CardDescription>Uses bg-surface-raised and shadow-raised for floating emphasis.</CardDescription>
        </CardHeader>
    </Card>
    <Card Interactive="true" @onclick="SelectCard">
        <CardHeader>
            <CardTitle>Interactive card</CardTitle>
            <CardDescription>Hover to see border emphasis — click anywhere on this card.</CardDescription>
        </CardHeader>
    </Card>
</div>
```

```csharp
var elevated = new Card
{
    Elevated = true,
    Children =
    [
        new CardHeader
        {
            Children =
            [
                new CardTitle { Children = ["Elevated surface"] },
                new CardDescription { Children = ["Uses bg-surface-raised and shadow-raised."] },
            ],
        },
    ],
};

var interactive = new Card
{
    Interactive = true,
    OnClick = _ => SelectCard(),
    Children =
    [
        new CardHeader
        {
            Children =
            [
                new CardTitle { Children = ["Interactive card"] },
                new CardDescription { Children = ["Hover to see border emphasis."] },
            ],
        },
    ],
};
```

## 设计令牌

`Card` 及其插槽使用的主要令牌包括：

`--arc-background`、`--arc-surface`、`--arc-surface-raised`、`--arc-foreground`、`--arc-secondary`、`--arc-border`、`--arc-border-strong`、`--arc-focus-ring`、`--arc-shadow-resting`、`--arc-shadow-raised`、`--arc-radius-panel`

## 动效

- `Card` 表面在布局中保持静止，确保多列网格在窗口缩放和状态更新时维持稳定对齐。
- 当启用 `Interactive` 或绑定 `OnClick` 时，指针悬停会平滑过渡边框对比度（`--arc-border` 到 `--arc-border-strong`）和阴影层级（`--arc-shadow-resting` 到 `--arc-shadow-raised`），不会引发布局抖动。
- 在 `ArcThemeManager.MotionLevel` 设为减弱或关闭时，状态变化会直接生效，不依赖位移动画传达交互性。

## 无障碍与键盘

- `CardTitle` 自动带有 `Role.Heading` 语义，方便屏幕阅读器用户按标题快速浏览卡片网格。
- 交互式卡片（`Interactive="true"` 或设置了 `OnClick`）会应用 `focus-visible:ring-2 focus-visible:ring-focus-ring` 与 `data-interactive="true"`。若整张卡片充当触发器，建议通过 `Rest` 补充 `tabindex="0"` 与键盘激活处理，或在 `CardFooter` 中提供标准的 `Button` / 链接。
- 避免将卡片级点击事件与底部的独立按钮混在一起造成焦点冲突；如果 `CardFooter` 中存在仅图标按钮，请务必通过 `Rest` 传入描述性的 `aria-label`。
- 基于 OKLCH 色彩令牌构建，在浅色、深色与高对比度外观下均保持清晰的文本与边框对比度。

## API 参考

`Card` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Elevated` | `bool` | `false` | 启用抬升背景 `bg-surface-raised` 与阴影 `shadow-raised`，替代默认的静止表面样式。 |
| `Interactive` | `bool` | `false` | 启用 `data-interactive="true"`、手型指针、悬停边框/阴影强调与键盘焦点环样式。 |
| `OnClick` | `Action<PointerEvent>?` | `null` | 可选的指针点击回调；设置后会自动启用交互式表面样式。 |
| `Children` | `NodeList?` | `null` | 卡片内容节点集合，通常由 `CardHeader`、`CardContent` 与 `CardFooter` 组成。 |
| `Class` | `string?` | `null` | 通过 `TailwindMerge` 合并到根容器上的附加 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配的附加属性并转发到渲染后的根元素。 |

## 配套类型

与 `Card` 配套提供的插槽组件：

| 类型 | 插槽标识 | 支持属性 | 说明 |
| --- | --- | --- | --- |
| `CardHeader` | `arc-card-header` | `Class`、`Children`、`Rest` | 顶部内边距容器（`px-6 pt-6 pb-3`），用于组织标题与描述。 |
| `CardTitle` | `arc-card-title` | `Class`、`Children`、`Rest` | 带 `Role.Heading` 的卡片标题组件。 |
| `CardDescription` | `arc-card-description` | `Class`、`Children`、`Rest` | 弱化辅助副标题（`text-sm leading-relaxed text-secondary`）。 |
| `CardContent` | `arc-card-content` | `Class`、`Children`、`Rest` | 主体内容插槽（`px-6 py-3`），承载正文、徽章或控件。 |
| `CardFooter` | `arc-card-footer` | `Class`、`Children`、`Rest` | 底部横向操作行（`flex items-center gap-3 px-6 pt-3 pb-6`）。 |

## 相关组件

- [指标卡（Metric card）](/arc/metric-card)：展示核心指标数值、涨跌趋势胶囊、角标图标与可选底部折线。
- [指标行情条（Metric ticker）](/arc/metric-ticker)：横向 KPI 实时行情带，支持涨跌标签与可选自动轮播。
- [空状态（Empty state）](/arc/empty-state)：居中的无数据占位面板，带图标徽章、引导文案与主行动按钮。
- [可展开卡片（Expandable card）](/arc/expandable-card)：支持在标题下方原地展开更多详情的卡片容器。
- [卡片堆叠（Card stack）](/arc/card-stack)：支持拖拽与键盘逐张处理的卡片队列。

## 源码

- `src/AwA.Arc.Primitives/Cards/Card.cs`
- NuGet 包：`AwAUI.Arc`

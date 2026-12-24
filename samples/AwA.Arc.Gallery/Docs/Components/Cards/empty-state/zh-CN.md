---
title: "空状态"
summary: "居中无数据占位组件，包含柔和图标徽章、标题、引导文案以及内置主行动按钮或自定义操作行。"
---

<Demo name="First Use" />

## 何时使用

`EmptyState` 用于填补列表、表格、筛选结果或工作区面板在暂无数据时的空缺。它在虚线边框面板（`border-dashed`）内居中呈现图标徽章、标题、限制行宽的说明文字，以及内置主按钮（`ActionLabel` / `OnAction`）或自定义操作按钮行（`Actions`），让用户一眼看懂当前为空的原因以及下一步操作。

- **首次使用的引导占位**：在项目列表或表格尚未创建任何数据时，展示 `"No projects yet"` 并配合 `"New project"` 主行动按钮引导用户创建首条记录。
- **搜索或筛选零结果**：搭配 `ArcIcons.Search` 图标与 `"No matching components"` 标题，并通过 `Actions` 同时提供 `"Reset filters"` 与 `"Browse docs"`，让用户一键恢复，无需重新输入。
- **已清空的待办或已结清队列**：使用 `ArcIcons.Check` 展示已完成状态（例如所有账单均已结清），说明下次更新条件即可，不附加多余操作按钮。
- **局部区域的空占位**：嵌入 [卡片（Card）](/arc/card) 内容区、侧边栏标签页或分栏详情区，表达单一子区域的无数据状态。

## 何时不用

- **数据仍在加载中**：请使用 [骨架屏（Skeleton）](/arc/skeleton) 保留即将呈现的内容结构；在请求进行中显示空状态会误导用户以为没有数据。
- **请求失败或已有内容的页面出现错误提示**：请使用 [警告提示（Alert）](/arc/alert) 放置在内容上方，保留已加载数据并给出重试路径。
- **保存或状态变更后的短暂确认**：请使用 [轻提示（Toast）](/arc/toast)，避免替换当前页面主体内容。
- **包含完整元数据和底部操作的常规列表项**：请使用 [卡片（Card）](/arc/card)；空状态仅用于无数据占位，不应伪装成数据条目。
- **需要多场景组合的整页空状态区块**：请使用 [空状态集合（Empty states）](/arc/empty-states) 区块。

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

<EmptyState Icon="@ArcIcons.Package"
            Title="No projects yet"
            Description="Projects keep your files, people and conversations in one place."
            ActionLabel="New project"
            OnAction="CreateProject" />
```

### C# 组件用法

```csharp
using AwA.Arc;

var empty = new EmptyState
{
    Icon = ArcIcons.Package,
    Title = "No projects yet",
    Description = "Projects keep your files, people and conversations in one place.",
    ActionLabel = "New project",
    OnAction = () => CreateProject(),
};
```

### 结构组成

`EmptyState` 渲染一个居中纵向容器（`flex w-full flex-col items-center justify-center gap-2 rounded-panel border border-dashed border-border bg-surface px-6 py-12 text-center`），并带有 `data-slot="arc-empty-state"`：

1. **图标徽章（`Icon`）**：48 px（`size-12`）的圆角控件框，使用 `border-border bg-surface-muted text-secondary shadow-resting`，内部居中绘制 20 px（`size-5`）的 SVG 图标。`Icon` 为 `null` 时默认显示 `ArcIcons.Inbox`。
2. **标题（`Title`）**：可选主标题（`text-base font-semibold leading-snug text-foreground`），仅在非空时渲染。
3. **描述（`Description`）**：可选说明文字（`max-w-sm text-sm leading-relaxed text-secondary`），通过 `max-w-sm` 控制最大行宽以保证居中多行可读性。
4. **操作行（`ActionLabel` / `OnAction` 与 `Actions`）**：可选的居中换行容器（`mt-2 flex flex-wrap items-center justify-center gap-2`）。设置 `ActionLabel` 时会自动渲染胶囊形主按钮（`rounded-pill bg-accent text-accent-foreground`）；传入 `Actions` 时可追加或完全替换为自定义按钮组合。

### 内置主按钮与自定义 `Actions`

单一行动引导场景直接使用 `ActionLabel` 与 `OnAction` 即可（例如 `"New project"`）。当用户同时需要主恢复路径与次级导航路径（如清除筛选条件与浏览文档）时，可以省略 `ActionLabel`，在 `Actions` 中传入一组 [按钮（Button）](/arc/button)。

### 文案建议

- **标题**：平实客观地说明当前状态，不使用感叹号（如“暂无项目”“未找到匹配组件”“所有检查已通过”）。
- **描述**：用一两句话解释为何为空或如何产生内容；若由筛选条件引起，需点明可调整筛选条件。
- **操作文案**：使用“动词 + 对象”的明确表达（如“新建项目”“重置筛选”），避免“提交”或重复标题名词。

## 示例

### 零结果与多操作恢复

当用户同时需要主恢复按钮与辅助浏览入口时，通过 `Actions` 传入自定义按钮组合。

<Demo name="Zero Results" />

```xml
@using AwA.Arc

<EmptyState Icon="@ArcIcons.Search"
            Title="No matching components"
            Description="No entries matched your active filters. Try clearing your query or browsing all categories."
            Actions="@recoveryActions" />

@code {
    NodeList recoveryActions =>
    [
        new Button { Size = ControlSize.Small, Children = ["Reset filters"], OnClick = _ => ResetFilters() },
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = ["Browse docs"] },
    ];
}
```

```csharp
var zeroResults = new EmptyState
{
    Icon = ArcIcons.Search,
    Title = "No matching components",
    Description = "No entries matched your active filters. Try clearing your query or browsing all categories.",
    Actions =
    [
        new Button { Size = ControlSize.Small, Children = ["Reset filters"], OnClick = _ => ResetFilters() },
        new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = ["Browse docs"] },
    ],
};
```

## 设计令牌

`EmptyState` 引用的主要令牌：

`--arc-background`、`--arc-surface`、`--arc-surface-muted`、`--arc-foreground`、`--arc-secondary`、`--arc-border`、`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-focus-ring`、`--arc-control-sm`、`--arc-radius-panel`、`--arc-radius-control`、`--arc-radius-pill`

## 动效

- `EmptyState` 在数据请求返回零条结果后立即以静态布局呈现，不额外延迟内容显示，让用户第一时间看到引导信息。
- 内置主行动按钮在指针悬停时通过 `transition-colors` 平滑过渡强调色（`--arc-accent` 到 `--arc-accent-strong`），并在不同 `ArcThemeManager.MotionLevel` 设置下保持清晰的交互反馈。

## 无障碍与键盘

- 装饰性图标带有 `aria-hidden="true"` 与 `pointer-events-none`，屏幕阅读器会直接朗读 `Title` 与 `Description`，不会被冗余图形打断。
- `EmptyState` 根容器本身不参与 Tab 焦点停靠，键盘焦点会直接落到内置 CTA 按钮（`type="button"`）或 `Actions` 中的可交互控件上。
- 内置按钮具备 `focus-visible:ring-2 focus-visible:ring-focus-ring`，支持 `Enter` 与 `Space` 激活；如果在 `Actions` 中放置仅图标按钮，请补全 `aria-label`。
- 借助 OKLCH 令牌在浅色、深色及高对比度主题下保持稳定可读性。

## API 参考

`EmptyState` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Icon` | `SvgDocument?` | `null`（`ArcIcons.Inbox`） | 居中 48 px 图标徽章内渲染的 Lucide SVG 图标；为 `null` 时默认显示 `ArcIcons.Inbox`。 |
| `Title` | `string?` | `null` | 位于图标徽章下方的主标题文案。 |
| `Description` | `string?` | `null` | 说明为何为空及后续操作建议的辅助文案（最大宽度 `max-w-sm`）。 |
| `ActionLabel` | `string?` | `null` | 可选的内置主行动胶囊按钮文案。 |
| `OnAction` | `Action?` | `null` | 点击内置 `ActionLabel` 按钮时触发的回调。 |
| `Actions` | `NodeList?` | `null` | 居中操作行内渲染的自定义按钮节点集合，可与 `ActionLabel` 共用或替代它。 |
| `Class` | `string?` | `null` | 合并到虚线框根容器上的附加 Tailwind 类名。 |

## 相关组件

- [骨架屏（Skeleton）](/arc/skeleton)：数据加载过程中的结构占位形状。
- [警告提示（Alert）](/arc/alert)：在已有内容的页面上展示错误或状态提醒。
- [卡片（Card）](/arc/card)：用于承载真实数据记录、设置分组或摘要内容的容器。
- [空状态集合（Empty states）](/arc/empty-states)：适用于应用外壳的多场景空状态区块。

## 源码

- `src/AwA.Arc.Primitives/Cards/EmptyState.cs`
- NuGet 包：`AwAUI.Arc`

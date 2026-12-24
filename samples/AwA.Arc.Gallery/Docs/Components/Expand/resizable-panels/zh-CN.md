---
title: "可调整面板 (ResizablePanels)"
summary: "带键盘无障碍 Arc 抓手的可拖拽双窗格分栏布局。"
---

<Demo name="Default" />

## 何时使用

`ResizablePanels` 将容器划分为 `First` 和 `Second` 两个交互式窗格，中间由可拖拽的 Arc 分隔抓手隔开。用户可以通过拖拽分隔条灵活调配空间、双击抓手平滑重置回 `InitialRatio`，或使用方向键精确微调，非常适合桌面工作区布局。

- **邮件与收件箱工作区**：将邮件列表（`First`）与阅读窗格（`Second`）并排展示，阅读长会话时随时拉宽阅读区。
- **后台工单与订单分诊**：左侧保留待处理队列，右侧展示选中项详情，需要专注排查时可将队列缩窄。
- **查询与代码编辑器**：将编辑器置于结果表上方（`Vertical="true"`），或与结构浏览器左右分栏。
- **带侧边检查器的仪表板**：主图表区与筛选器或令牌配置面板并排，随时平衡两者宽度。

## 何时不用

- **临时覆盖页面的浮层面板**：需要从侧边滑出并在操作后关闭的辅助面板，请使用[抽屉 (Drawer)](/arc/drawer)。
- **同一时间仅需查看一个视图的互斥切换**：请使用[选项卡 (Tabs)](/arc/tabs)。
- **上下堆叠且独立开合的分节列表**：请使用[手风琴 (Accordion)](/arc/accordion)。
- **手机等极窄屏幕**：左右并排会导致内容过窄难以阅读，窄屏下请改用 `Vertical="true"` 或切换为[选项卡 (Tabs)](/arc/tabs)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与基础控件：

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

<ResizablePanels InitialRatio="0.36"
                 MinRatio="0.2"
                 MaxRatio="0.8"
                 Ratio="@_ratio.Value"
                 RatioChanged="r => _ratio.Value = r"
                 First="@foldersPane"
                 Second="@readingPane"
                 class="h-48 w-full" />

@code {
    readonly State<double> _ratio = new(0.36);
}
```

### C# 代码用法

```csharp
using AwA.Arc;

var ratio = new State<double>(0.4);

new ResizablePanels
{
    InitialRatio = 0.4,
    MinRatio = 0.2,
    MaxRatio = 0.8,
    Ratio = ratio.Value,
    RatioChanged = next => ratio.Value = next,
    Class = "h-64 w-full",
    First = new Div { Class = "p-4 text-sm text-secondary", Children = [new Text("导航树")] },
    Second = new Div { Class = "p-4 text-sm text-foreground", Children = [new Text("文档预览")] },
};
```

## 示例

### 垂直堆叠

设置 `Vertical="true"` 可将 `First` 与 `Second` 上下堆叠并呈现水平调整抓手，适合“编辑器在上、终端输出在下”或“图表在上、数据表在下”的布局。

<Demo name="Vertical" />

## 结构与状态

### 结构组成

1. **外层容器**（`arc-resizable-panels`）：带 `rounded-panel border border-border bg-surface` 的弹性容器（水平为 `flex-row`，`Vertical="true"` 时为 `flex-col`），并标注 `data-orientation="horizontal" | "vertical"`。
2. **第一窗格**（`data-slot="arc-resizable-pane"`）：通过 `flex: 0 0 {ratio}%` 与 `min-w-0 min-h-0 overflow-auto` 控制尺寸，比例被限制在 `MinRatio` 与 `MaxRatio` 之间（内部安全区间为 `0.05..0.95`）。
3. **分隔抓手**（`role="separator"`、`tabindex="0"`、`data-slot="arc-resizable-handle"`）：`1 px` 分隔线搭配扩展的 `12 px` 隐形抓取热区（`-left-1.5 -right-1.5` 或 `-top-1.5 -bottom-1.5`）、居中的圆角胶囊抓手（`data-slot="arc-resizable-grip"`）以及 `GripVertical` / `GripHorizontal` 图标。
4. **第二窗格**（`data-slot="arc-resizable-pane"`）：通过 `flex: 1 1 0%` 与 `overflow-auto` 占满剩余空间。

### 受控与非受控状态

- 需要持久化保存分栏比例或由外部按钮重置时，传入 `Ratio` + `RatioChanged`。
- 若由组件自行管理比例，保持 `Ratio` 为 `null` 并设置 `InitialRatio`（默认 `0.5`）；双击抓手总是会重置回 `InitialRatio`。
- 可在 `First` 或 `Second` 内再嵌套一个 `ResizablePanels`（例如水平布局内嵌套垂直分栏），以组合三窗格工作台。

### 最佳实践

- 务必为 `ResizablePanels` 提供明确高度（例如 `h-64` 或放入 `flex-1` 父容器），以便两个窗格在有界区域内独立滚动。
- 合理设定 `MinRatio` 与 `MaxRatio` 保证内容可读，必要时在窗格内配合[滚动区域](/arc/scroll-area)管理长列表溢出。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 指针拖拽时通过 `SetStyleOverride` 与 `SetAttributeOverride` 命令式更新第一窗格 `flex` 比例与 `aria-valuenow`，逐帧零 DOM 重建。
- 在 `400 ms` 且位移不超过 `4 px` 内双击抓手，会通过 `ArcSpring.Smooth` 弹簧平滑回弹至 `InitialRatio`。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放双击重置弹簧动画；**Reduced** 与 **Off** 立即跳转至 `InitialRatio`。

## 无障碍与键盘

- 分隔抓手带有 `role="separator"`、`tabindex="0"`、`aria-label="Resize panels"`、`aria-orientation`（左右分栏时为 `"vertical"`，上下堆叠时为 `"horizontal"`）、`aria-valuemin`、`aria-valuemax` 及实时更新的 `aria-valuenow`（`0..100` 百分比）。
- 若同一页面嵌套了多组 `ResizablePanels`，建议通过 `Rest` 传入更具辨识度的 `aria-label`，方便屏幕阅读器用户区分内外层分隔条。

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 水平分栏时每次按 `2%`（`0.02`）调整第一窗格比例 |
| `ArrowUp` / `ArrowDown` | 垂直堆叠（`Vertical="true"`）时每次按 `2%`（`0.02`）调整第一窗格比例 |
| `Shift` + 方向键 | 按更大的 `10%`（`0.1`）步长调整比例 |
| `Home` | 立即移至 `MinRatio` |
| `End` | 立即移至 `MaxRatio` |

## API 参考

`ResizablePanels` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `InitialRatio` | `double` | `0.5` | 非受控时的初始分栏比例（`0..1`），也是双击抓手时的重置目标。 |
| `MaxRatio` | `double` | `0.85` | 第一窗格允许的最大比例（上限约束为 `0.95`）。 |
| `MinRatio` | `double` | `0.15` | 第一窗格允许的最小比例（下限约束为 `0.05`）。 |
| `Ratio` | `double?` | `null` | 受控分栏比例（`0..1`），需与 `RatioChanged` 配合使用。 |
| `Vertical` | `bool` | `false` | 为 `true` 时上下堆叠窗格，为 `false` 时左右并排。 |
| `First` | `Node?` | `null` | 主窗格（左侧或顶部）渲染的内容节点。 |
| `Second` | `Node?` | `null` | 次窗格（右侧或底部）渲染的内容节点。 |
| `RatioChanged` | `Action<double>?` | `null` | 受控拖拽期间及松手提交或键盘微调后触发，返回最新比例。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |

## 相关组件

- [滚动区域](/arc/scroll-area)：支持纵向、横向或双向滚动的受限溢出视口。
- [手风琴](/arc/accordion)：支持单项或多项展开的折叠区块列表，配有旋转指示箭头与简洁分隔线。
- [可展开卡片](/arc/expandable-card)：点击标题栏即可平滑展开或收起正文的 Arc 卡片容器。
- [选项卡](/arc/tabs)：同一时间只需查看单个面板时切换同级视图。
- [抽屉](/arc/drawer)：从页面边缘滑出的临时覆盖层面板。

## 源码

- `src/AwA.Arc.Primitives/Expand/ResizablePanels.cs`
- NuGet 包：`AwAUI.Arc`

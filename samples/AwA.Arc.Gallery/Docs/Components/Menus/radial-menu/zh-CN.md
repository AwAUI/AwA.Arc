---
title: "径向菜单"
summary: "自绘扇区底盘的环形命令菜单，支持标记手势与完整键盘导航。"
---

<Demo name="Canvas tools" />

## 何时使用

径向菜单将 4 到 8 个高频切换的命令排布在中心死区周围的圆环或扇区中。由于每个扇区到指针的距离相等且占据明确的罗盘方位，熟练用户很快就能形成方向肌肉记忆——按下后朝目标方向轻甩并松开即可完成选择，无需阅读列表文字。

- **绘图与设计画布**：在光标所在位置直接切换选择、钢笔、文本、形状、图片与删除工具，无需移动指针到边缘工具栏。
- **图表与节点编辑器**：在指针下的元素上快速触发添加节点、连线、批注或复制操作，把最常用的指令放在最顺手的方向。
- **标记手势工作流**：搭配 `RadialMenuTriggerZone`，通过右键按下或长按 400 ms 在按下位置弹出圆环，朝目标方向拖动并松开即可一步触发。
- **屏幕底部的紧凑添加扇区**：设置 `StartAngle="-90"` 与 `SweepAngle="180"`，在底部浮动按钮上方展开半圆形快速插入菜单。

## 何时不用

- **超过八个命令或需要分组的命令层级**：请使用 [上下文菜单](/arc/context-menu) 或 [下拉菜单](/arc/dropdown-menu)。扇区过多会导致夹角过窄而难以瞄准，且圆环不适合放置分隔线与快捷键提示。
- **首次使用必须让用户一眼发现的功能**：请同时在可见工具栏或 [下拉菜单](/arc/dropdown-menu) 中提供入口。
- **为表单字段选择输入值**：请使用 [选择器](/arc/select)、[单选组](/arc/radio-group) 或 [分段控制器](/arc/segmented-control)。
- **在大型工作区按名称搜索命令**：请使用 [命令面板](/arc/command-palette)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<RadialMenu Label="画布工具"
            CenterLabel="工具"
            Items="@canvasTools"
            OnItemSelected="OnToolSelected" />

@code {
    IReadOnlyList<RadialMenuItem> canvasTools =>
    [
        new("select", "选择", ArcIcons.Move),
        new("pen", "钢笔", ArcIcons.Pencil),
        new("text", "文本", ArcIcons.Type),
        new("delete", "删除", ArcIcons.Trash2, Danger: true),
    ];

    void OnToolSelected(RadialMenuItem item) => Console.WriteLine($"Tool: {item.Label}");
}
```

### C# 组合用法

```csharp
new RadialMenu
{
    Label = "画布工具",
    CenterLabel = "工具",
    InnerRadius = 44,
    OuterRadius = 124,
    SectorGap = 4,
    Items =
    [
        new("select", "选择", ArcIcons.Move),
        new("pen", "钢笔", ArcIcons.Pencil),
        new("text", "文本", ArcIcons.Type),
        new("shape", "形状", ArcIcons.Square),
        new("delete", "删除", ArcIcons.Trash2, Danger: true),
    ],
    OnItemSelected = item => status = $"Tool: {item.Label}",
};
```

## 示例

### 扇形布局

设置 `StartAngle="-90"` 与 `SweepAngle="180"` 可在底部操作按钮上方展开半圆扇区。在扇形模式（`SweepAngle < 360`）下，`StartAngle` 对齐首个扇区的前缘，底盘也会自动渲染为圆角环形带与中心圆盘的组合。

<Demo name="Sector layout" />

### 标记菜单

使用 `RadialMenuTriggerZone` 包裹画板并设置 `Trigger = RadialMenuTrigger.RightPress | RadialMenuTrigger.Hold` 与 `DrawGestureTrail = true`。右键按下或长按后朝罗盘方向轻甩（上：复制、右：重做、下：粘贴、左：撤销）并松开，即使拖出圆环外也能按方向选中；移回中心 `InnerRadius` 内松开则取消。

<Demo name="Marking menus" />

```csharp
new RadialMenuTriggerZone
{
    Label = "编辑",
    CenterLabel = "编辑",
    Trigger = RadialMenuTrigger.RightPress | RadialMenuTrigger.Hold,
    DrawGestureTrail = true,
    Items =
    [
        new("copy", "复制", ArcIcons.Copy),
        new("redo", "重做", ArcIcons.Redo2),
        new("paste", "粘贴", ArcIcons.ClipboardPaste),
        new("undo", "撤销", ArcIcons.Undo2),
    ],
    OnItemSelected = item => status = item.Label,
    Children = [boardContent],
};
```

### 自定义项内容

在 `RadialMenuItem` 上指定 `SwatchColor` 并设置 `IsItemLabelVisible="false"`，即可在每个扇区中渲染颜色色块，同时由中心圆盘播报当前高亮的色板名称。

<Demo name="Custom item content" />

### 命令与动态工具

动态增减 `Items` 时，可见扇区会自动重新均分角度（`Visible: false` 会收拢占位）；将 `Disabled` 设为 `true`（例如锁定画布时禁用删除命令）则会保留扇区槽位但阻止高亮与触发。

<Demo name="Commands and dynamic tools" />

## 结构与状态

1. **凸起底盘**（`data-slot="arc-radial-menu-plate"`）：通过 AwAUI 的 `DrawingSurface` 原生绘制，默认在 `OuterRadius`（`124px`）外延伸 `PlatePadding`（`6px`），形成 `260px` 总直径。
2. **圆角环形扇区**：等宽平行间隙（`SectorGap = 4px`）分隔各个扇区；高亮扇区以 `1.04x` 向外微幅弹出并叠加强调色或危险色填充（`Danger = true`）。
3. **扇区内容**：支持 `20px` Lucide 图标（或设置 `SwatchColor` 时显示 `26px` 色块圆盘），以及当 `IsItemLabelVisible` 为 `true` 时位于图标下方的 `12px` 单行标签。
4. **中心圆盘**（`data-slot="arc-radial-menu-hub"`）：覆盖 `InnerRadius`（默认 `44px`），充当标记手势死区、内联展开/收起切换按钮，并在 `CenterLabel` 与当前高亮项标签之间平滑交叉淡入（`IsCenterLabelVisible`）。
5. **收起中心盘**：当内联菜单关闭（`Open = false`）且 `ShowCollapsedHub` 为 `true` 时，保留一个紧凑开关圆盘方便用户重新展开。

### 最佳实践与文案规范

- 保持 **4 到 8 个命令**且跨版本固定位置顺序，以保护用户的方向肌肉记忆。
- 扇区标签控制在 **1–2 个简短词语**（如“选择”“复制”）；较长文字在窄扇区中会截断，并由中心圆盘展示完整名称。
- 靠近视口边缘时使用扇形布局（`SweepAngle < 360`）或依赖 `RadialMenuTriggerZone`（`ViewportMargin = 8`）自动向内偏移。
- 避免把破坏性指令放在最易误触的正上方默认轻甩方向。

### 组合属性与设计令牌

`RadialMenu` 基于 AwAUI 保留模式 `DrawingSurface` 绘制，动画期间零 DOM 重建，并在主题或 DPI 变化时自动重绘。`Class` 将工具类合并到根容器，`Rest` 透传未匹配属性。

本组件引用的令牌：`--arc-accent`、`--arc-accent-subtle`、`--arc-border`、`--arc-danger`、`--arc-foreground`、`--arc-muted`、`--arc-secondary`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`。

## 动效

- 遵循 `ArcThemeManager.MotionLevel`：
  - **Full**：展开时圆环以 `ArcSpring.Snappy` 从 `0.86` 缩放至 `1.0` 并伴随 `160 ms` 淡入；高亮扇区以同款弹簧向外微移（`1.04x`）；关闭时在 `120 ms` 内缩至 `0.94`；中心标签在 `140 ms` 内交叉淡化。
  - **Reduced**：移除弹簧缩放与外移位移，保留 `120 ms` 的快速透明度过渡。
  - **Off**：立即切换缩放、高亮与中心文字状态。

## 无障碍与键盘

- **ARIA 属性**：舞台元素设置 `Role.Menu`、`aria-label`（`Label`）、`data-open`、`data-active-index` 与 `data-sector`；每个可见扇区配有轻量语义覆盖层（`Role.MenuItem`、`aria-label` 与禁用时的 `aria-disabled="true"`）；中心圆盘暴露 `aria-expanded` 与 `aria-label`。
- **键盘导航**：

| 按键 | 操作 |
| --- | --- |
| `ArrowRight` / `ArrowDown` / `Tab` | 顺时针高亮下一个可用扇区（自动循环并跳过禁用项）。 |
| `ArrowLeft` / `ArrowUp` / `Shift+Tab` | 逆时针高亮上一个可用扇区。 |
| `Home` / `End` | 跳转至第一个或最后一个可用扇区。 |
| 字母或数字键 | 按首字符快速跳转到下一个 `Label` 匹配的可用扇区。 |
| `Enter` / `Space` | 触发当前高亮扇区；若内联圆环已关闭，则重新打开并高亮首项。 |
| `Escape` | 不选择任何项并关闭圆环。 |
| `ContextMenu` / `Shift+F10` | 在聚焦的 `RadialMenuTriggerZone` 中心打开菜单并高亮第一项。 |

## API 参考

`RadialMenu` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<RadialMenuItem>` | `[]` | 从 `StartAngle` 起按顺时针排布的命令扇区列表。 |
| `Open` / `IsOpen` | `bool?` | `null` | 受控展开状态；为 `null` 时进入由 `DefaultOpen` 初始化的非受控模式。 |
| `DefaultOpen` | `bool` | `true` | 非受控模式下的初始展开状态。 |
| `InnerRadius` | `double` | `44` | 中心死区与中心标签圆盘的逻辑像素半径。 |
| `OuterRadius` / `Radius` | `double` / `float` | `124` | 扇区外缘半径（含默认底盘时总直径为 `260px`）。 |
| `StartAngle` | `double` | `0` | 从 12 点方向顺时针计算的起始角度（整圆时居中于首项；扇形时对齐首项前缘）。 |
| `SweepAngle` | `double` | `360` | 各项共享的总弧度（`360` 为整圆，小于 `360` 为扇形）。 |
| `SectorGap` | `double` | `4` | 相邻扇区之间的等宽平行间隙（逻辑像素）。 |
| `PlatePadding` | `double` | `6` | 凸起底盘超出 `OuterRadius` 的边距。 |
| `CenterLabelPadding` | `double` | `10` | 中心标签相对 `InnerRadius` 边缘的内边距。 |
| `SelectedId` | `string?` | `null` | 受控或初始选中/高亮的扇区 `Id`。 |
| `CenterLabel` | `string` | `"Menu"` | 未高亮任何扇区时中心圆盘显示的默认文字。 |
| `IsCenterLabelVisible` | `bool` | `true` | 是否在中心圆盘内展示当前高亮扇区的完整名称。 |
| `IsItemLabelVisible` | `bool` | `true` | 是否在图标下方展示扇区文本标签；纯图标或色块圆环可设为 `false`。 |
| `CloseOnSelect` | `bool` | `false` | 选中扇区后是否自动关闭圆环。 |
| `ShowCollapsedHub` | `bool` | `true` | 内联菜单关闭时是否显示紧凑的中心开关圆盘。 |
| `ShowGestureTrail` | `bool` | `false` | 在按住拖动标记手势期间是否绘制强调色轨迹线。 |
| `Label` | `string` | `"Radial menu"` | 菜单舞台的无障碍 `aria-label` 名称。 |
| `OnItemSelected` | `Action<RadialMenuItem>?` | `null` | 通过点击、标记手势或键盘选中某一项时触发。 |
| `OnSelectionChanged` | `Action<RadialMenuItem?>?` | `null` | 高亮扇区变化时触发（清空高亮时传入 `null`）。 |
| `OpenChanged` | `Action<bool>?` | `null` | 展开状态变化时触发的回调。 |
| `OnOpened` | `Action?` | `null` | 菜单打开时触发的回调。 |
| `OnClosed` | `Action?` | `null` | 菜单关闭时触发的回调。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |

## 配套类型

### `RadialMenuItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 必填的命令扇区唯一标识。 |
| `Label` | `string` | `—` | 必填的扇区显示与无障碍标签。 |
| `Icon` | `SvgDocument?` | `null` | 扇区内显示的可选 `20px` Lucide 图标。 |
| `Disabled` | `bool` | `false` | 保留扇区占位但以 `0.4` 不透明度置灰，禁止高亮与触发。 |
| `Danger` | `bool` | `false` | 为破坏性命令的图标、文字与高亮应用危险语义色。 |
| `OnInvoke` | `Action?` | `null` | 激活该扇区时触发的可选单项回调。 |
| `SwatchColor` | `Color?` | `null` | 替代图标渲染的 `26px` 颜色色块圆盘。 |
| `Visible` | `bool` | `true` | 为 `false` 时隐藏该项，由其余可见项重新均分扇区角度。 |

### `RadialMenuTriggerZone` (component) 与触发枚举

| 类型 / 成员 | 默认值 | 说明 |
| --- | --- | --- |
| `RadialMenuTrigger` | `RightPress \| Hold` | 标志枚举（`None`、`RightPress`、`Hold`、`Click`），决定触发浮动 `RadialMenuTriggerZone` 的手势类型。 |
| `RadialMenuPlacement` | `Center` | `Click` 或 `OpenMenu()` 打开时的定位中心（`Center` 或 `Pointer`）。 |
| `RadialMenuTriggerZone` | `—` | 浮动径向菜单触发容器，内置 `400 ms` 长按检测（`8px` 容差）、边缘防溢出偏移（`ViewportMargin = 8`）与 `DrawGestureTrail`。 |

## 相关组件

- [下拉菜单](/arc/dropdown-menu)：锚定在可见触发按钮后的纵向命令菜单。
- [上下文菜单](/arc/context-menu)：锚定在指针处的右键列表菜单，支持快捷键提示与分隔线。
- [用户菜单](/arc/user-menu)：带在线状态圆点与账户操作的紧凑头像触发器。
- [分段控制器](/arc/segmented-control)：始终可见的行内互斥选项切换条。

## 源码

- `src/AwA.Arc.Primitives/Menus/RadialMenu.cs`
- NuGet 包：`AwAUI.Arc`

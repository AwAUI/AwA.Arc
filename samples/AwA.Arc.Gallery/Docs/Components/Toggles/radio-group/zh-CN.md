---
title: "单选组"
summary: "带清晰强调色圆点指示器的互斥单选列表。"
---

<Demo name="Preview" />

## 何时使用

`RadioGroup` 通过共享上下文向子级 `RadioGroupItem` 提供单选状态，将一组互斥选项同时展示在界面上。每个选项可附带 `Description` 说明或自定义子节点，方便用户在做出唯一选择前完整对比各个方案。

- **动效、密度或行为预设**：让用户在 `"Instant"`、`"Balanced"` 与 `"Reduced motion"` 等模式之间选择，并在每项下方附上一句说明。
- **结账配送或导出格式选择**：列出 CSV、Parquet、JSON 等导出格式，或标准/加急配送方式及对应时效。
- **邀请表单中的角色分配**：提供只读、编辑者、管理员等单选项，并通过单个 `RadioGroupItem` 的 `Disabled="true"` 保留不可用但需展示的权限级别。
- **紧凑横向单选行**：将 `Orientation` 设为 `Orientation.Horizontal`，横向排列 `"Compact"`、`"Comfortable"`、`"Spacious"` 等短选项。

## 何时不用

- **选项较多的长列表（超过 6 项）**：请使用 [选择器](/arc/select) 或 [组合框](/arc/combobox) 收纳到下拉菜单中。
- **允许同时选择多项**：请使用 [复选框](/arc/checkbox)。
- **需要卡片边框、图标与徽标对比**：请使用 [单选卡片](/arc/radio-cards)。
- **在面板上方即时切换内容视图**：请使用 [分段控件](/arc/segmented-control)。
- **单一二元开关设置**：请使用 [开关](/arc/switch)。

## 用法

安装 `AwAUI.Arc`，并确保在应用启动时注册 Arc 主题令牌与控件：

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

<RadioGroup Value="@_mode.Value" ValueChanged="v => _mode.Value = v">
    <RadioGroupItem Value="instant"
                    Label="Instant"
                    Description="Snappy 120Hz spring response for desktop precision." />
    <RadioGroupItem Value="balanced"
                    Label="Balanced"
                    Description="Arc's default physical damping curve." />
    <RadioGroupItem Value="reduced"
                    Label="Reduced motion"
                    Description="Gentle opacity crossfades without overshoot." />
</RadioGroup>

@code {
    readonly State<string> _mode = new("balanced");
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var mode = new State<string>("balanced");

new RadioGroup
{
    Value = mode.Value,
    ValueChanged = v => mode.Value = v,
    Children =
    [
        new RadioGroupItem { Value = "instant", Label = "Instant", Description = "Snappy 120Hz spring response for desktop precision." },
        new RadioGroupItem { Value = "balanced", Label = "Balanced", Description = "Arc's default physical damping curve." },
        new RadioGroupItem { Value = "reduced", Label = "Reduced motion", Description = "Gentle opacity crossfades without overshoot." },
    ],
};
```

### 文案建议

- **标签结构保持一致**：同组内所有 `RadioGroupItem` 的 `Label` 尽量采用相同的词性（例如全部为名词或全部为形容词）。
- **用描述补充关键差异**：仅当标签本身不足以区分选项时再填写 `Description`，且控制在简短的一句话以内。

## 示例

### 水平布局

设置 `Orientation="Orientation.Horizontal"` 即可将选项横向并排展示，也可单独对某个 `RadioGroupItem` 设置 `Disabled="true"`。

<Demo name="Horizontal layout" />

## 结构与状态

### 结构

1. **分组容器（`arc-radio-group`）**：默认纵向排列（`flex-col gap-2.5`）；当 `Orientation == Orientation.Horizontal` 时改为横向自动换行排列（`flex-row flex-wrap items-center gap-4`），并向子树提供 `RadioGroup.Scope`。
2. **单选项按钮（`arc-radio-item`）**：透明背景的 `Role.Radio` 按钮，将单选圆环与文本首行顶部对齐（`items-start gap-2.5`）。
3. **指示圆环（`arc-radio-indicator`）**：`17×17 px` 圆形（`border-border-strong bg-surface`），选中时填充 `border-control-on bg-control-on`。
4. **中心圆点**：选中圆环内部展示 `7×7 px` `bg-control-glyph` 圆点，并通过 `animate-arc-dot-pop` 弹性出现。
5. **标签、描述与自定义内容**：可选 `text-sm font-medium` 的 `Label`、`13px` `text-secondary` 的 `Description`，以及任意追加在 `Children` 中的自定义节点。

### 交互状态

- **选中态（`data-state="checked"`）**：圆环填充 `bg-control-on` 并显示中心圆点。
- **未选中态（`data-state="unchecked"`）**：悬停时加深圆环边框（`group-hover:border-foreground`）。
- **禁用态（`Disabled`）**：在 `RadioGroup` 上设置 `Disabled` 会禁用组内全部子项（`aria-disabled="true"`）；在单个 `RadioGroupItem` 上设置 `Disabled` 则仅锁定该项（`opacity-50 cursor-not-allowed`）。
- **受控与非受控**：传入 `Value` + `ValueChanged`（或 `OnValueChange`）由外部接管状态；省略 `Value` 并使用 `DefaultValue` 可自管理状态。

### 组合与通用属性

`RadioGroup` 与 `RadioGroupItem` 均支持 `Class`、`Children` 与 `Rest`（向各自根元素透传未匹配属性，如 `aria-label`），`RadioGroupItem` 还支持 `Id`。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-control-on`, `--arc-control-glyph`, `--arc-surface`, `--arc-border-strong`, `--arc-foreground`, `--arc-secondary`, `--arc-focus-ring`, `--arc-background`

## 动效

- **圆点弹出动效**：选中某项 `RadioGroupItem` 时，中心 `7px` 圆点以 `animate-arc-dot-pop` 弹性弹出。
- **动效等级**：遵循 `ArcThemeManager.MotionLevel`：**Full** 播放圆点弹出动画，**Reduced** 减弱动效，**Off** 立即显示。

## 无障碍与键盘

- **语义角色**：`RadioGroup` 容器设置 `role="radiogroup"`，每个 `RadioGroupItem` 渲染为 `Role.Radio` 按钮。
- **ARIA 属性**：分组节点维护 `aria-orientation="vertical"|"horizontal"` 及 `aria-disabled="true"`（禁用时）；每个子项设置 `aria-checked="true"|"false"`，装饰性圆环标注 `aria-hidden="true"`。若分组上方没有可见标题，请通过 `Rest` 提供 `aria-label`。
- **键盘交互**：使用 `Tab` / `Shift+Tab` 在各选项之间移动焦点（显示 `focus-visible:ring-2 focus-visible:ring-focus-ring`），按 `Space` 或 `Enter` 选中当前聚焦项。

## API 参考

`RadioGroup` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | 非受控模式下的初始选中值。 |
| `Disabled` | `bool` | `false` | 禁用组内所有单选项。 |
| `Orientation` | `Orientation` | `Vertical` | `RadioGroupItem` 子项的排列方向（`Vertical` 或 `Horizontal`）。 |
| `Value` | `string?` | `null` | 受控选中的子项值。 |
| `OnValueChange` | `Action<string>?` | `null` | 选中值变化后触发的别名回调。 |
| `ValueChanged` | `Action<string>?` | `null` | 选中项变化时以新选中项的 `Value` 触发回调。 |
| `Children` | `NodeList?` | `null` | 渲染在分组内的 `RadioGroupItem` 子元素集合。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |

## 配套类型

### `RadioGroupItem`（组件）

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `""` | 与 `RadioGroup.Value` 匹配的选项值。 |
| `Label` | `string?` | `null` | 主选项标签文本。 |
| `Description` | `string?` | `null` | 显示在 `Label` 下方的可选说明文字。 |
| `Disabled` | `bool` | `false` | 单独禁用此选项。 |
| `Id` | `string?` | `null` | 赋予选项按钮的稳定 DOM 标识符。 |
| `Children` | `NodeList?` | `null` | 渲染在选项主体内的自定义子节点。 |
| `Class` | `string?` | `null` | 合并到选项按钮的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到选项按钮的未匹配属性集合。 |

## 相关组件

- [单选卡片](/arc/radio-cards)：带标题、描述、徽标与强调色选中边框的选项卡片。
- [枚举选择器](/arc/enum-selector)：AOT 安全的枚举单选与 `[Flags]` 位掩码三态复选框选择器。
- [复选框](/arc/checkbox)：支持勾选、未勾选与半选状态的圆角复选框。
- [分段控件](/arc/segmented-control)：带凸起滑块的紧凑模式切换器。
- [开关](/arc/switch)：42x24 / 34x20 胶囊开关，具备弹簧滑块位移动效。

## 源码

- `src/AwA.Arc.Primitives/Toggles/RadioGroup.cs`
- NuGet 包：`AwAUI.Arc`

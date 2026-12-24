---
title: "复选框"
summary: "圆角复选框，支持勾选、未勾选及部分选中的不确定（半选）状态。"
---

<Demo name="Preview" />

## 何时使用

`Checkbox` 用于在表单、列表或工具栏中收集独立的布尔选择或多选状态，并支持通过 `Indeterminate` 表达子项部分选中时的“半选”汇总态。当变更需要等待提交确认或彼此独立组合时使用复选框，而非像即时硬件开关那样立即生效。

- **表单同意与确认项**：例如“同意服务条款”或“将发票副本发送至财务联系人”，选项值随表单提交一并保存。
- **父子联动全选框**：如“包含所有 Arc 模块”，当仅部分子项勾选时父框呈现半选横杠，点击后可一键全选或全清。
- **表格与数据网格行选择**：在 [表格](/arc/table) 或 [数据网格](/arc/data-grid) 表头与行首用于批量导出、批量删除等操作。
- **多条件筛选清单**：允许用户在导出弹窗或侧边栏筛选器中同时勾选多个状态或标签。

## 何时不用

- **立即生效的二元设置**：变更无需保存按钮即刻生效时（如“开启邮件通知”），请使用 [开关](/arc/switch)。
- **互斥单选**：一次只能选择一项时，请使用 [单选组](/arc/radio-group) 或 [单选卡片](/arc/radio-cards)。
- **高频切换的紧凑筛选标签**：列表上方的横向筛选条请使用 [标签组](/arc/chip-group)。
- **视图或工具栏模式切换**：请使用 [分段控件](/arc/segmented-control) 或 [切换按钮组](/arc/toggle-group)。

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

<div class="flex flex-col gap-2.5">
    <Checkbox Label="Include all Arc modules"
              Checked="@AllSelected"
              Indeterminate="@(SomeSelected && !AllSelected)"
              CheckedChanged="SetAll" />
    <div class="ml-6 flex flex-col gap-2 border-l border-border pl-4">
        <Checkbox Label="Design tokens (OKLCH ramps)" Checked="@_tokens.Value" CheckedChanged="v => _tokens.Value = v" />
        <Checkbox Label="Physical spring motion" Checked="@_springs.Value" CheckedChanged="v => _springs.Value = v" />
        <Checkbox Label="Corner shape themes" Checked="@_corners.Value" CheckedChanged="v => _corners.Value = v" />
    </div>
</div>

@code {
    readonly State<bool> _tokens = new(true);
    readonly State<bool> _springs = new(true);
    readonly State<bool> _corners = new(false);
    bool AllSelected => _tokens.Value && _springs.Value && _corners.Value;
    bool SomeSelected => _tokens.Value || _springs.Value || _corners.Value;
    void SetAll(bool next) { _tokens.Value = next; _springs.Value = next; _corners.Value = next; }
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var accepted = new State<bool>(false);

new Checkbox
{
    Label = "Accept terms and conditions",
    Checked = accepted.Value,
    CheckedChanged = v => accepted.Value = v,
};
```

### 半选（`Indeterminate`）父项联动

当 `Indeterminate` 为 `true` 时，点击复选框会以 `true` 触发 `CheckedChanged` / `OnCheckedChange`，并以 `false` 触发 `IndeterminateChanged`。作为“全选”父项时，根据子项状态计算 `Indeterminate`，并在 `CheckedChanged` 中批量更新所有子项。

## 示例

### 状态总览

展示未勾选、已勾选、半选与禁用态复选框。

<Demo name="States" />

## 结构与状态

### 结构

1. **选框主体（`arc-checkbox`）**：`18×18 px` 圆角方框（`rounded-[5px]`），未勾选时使用 `bg-surface` 与 `1px` `border-border-strong` 边框；勾选或半选时填充 `bg-control-on` 与 `border-control-on`。
2. **状态图形（`arc-checkbox-indicator`）**：居中渲染 `12px` 对勾（`ArcIcons.Check`）或横杠（`ArcIcons.Minus`），颜色取 `text-control-glyph`。
3. **标签文本**：可选的可点击 `text-sm` 标签，距选框 `10px`（`gap-2.5`）；启用状态下点击标签同样会切换勾选状态。

### 交互状态

- **已勾选 / 未勾选 / 半选**：同步反映在 `data-state="checked"|"unchecked"|"indeterminate"` 与 `aria-checked="true"|"false"|"mixed"`。
- **禁用态（`Disabled`）**：拦截指针与键盘操作（`cursor-not-allowed opacity-50`），并将标签文字置弱（`text-muted`）。
- **受控与非受控**：传入 `Checked` + `CheckedChanged`（或 `OnCheckedChange`）由外部接管状态；省略 `Checked` 并使用 `DefaultChecked` 可作为非受控组件。

### 组合与通用属性

支持 `Class`（存在 `Label` 时作用于外层 `arc-checkbox-field` 容器；无 `Label` 时直接作用于按钮）、`Rest`（透传未匹配属性到按钮）与 `Ref`（获取底层按钮 `Element`）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-control-on`, `--arc-control-glyph`, `--arc-surface`, `--arc-border-strong`, `--arc-muted`, `--arc-foreground`, `--arc-focus-ring`, `--arc-background`

## 动效

- **描边绘制动画**：在 `ArcThemeManager.MotionLevel == ArcMotionLevel.Full` 下由用户点击勾选时，通过 `ArcStrokeDraw` 平滑绘制对勾或横杠。
- **大列表零开销挂载**：初始已勾选的复选框（例如 `Table` 或 `DataGrid` 中的上百行）默认渲染轻量静态 SVG（`ArcParts.Glyph`），仅在用户实际交互切换时才启用描边动画。
- **按压缩放反馈**：应用 `arc-press-95`，按压时轻微收缩并在松手时回弹。

## 无障碍与键盘

- **语义角色**：底层交互按钮具备 `Role.CheckBox`。
- **ARIA 属性**：自动设置 `aria-checked="true"`、`"false"` 或 `"mixed"`（`Indeterminate` 为 `true` 时）；内部图形指示器标注 `aria-hidden="true"`。
- **无标签选框**：当省略 `Label`（例如表格行首选择框）时，请务必通过 `Rest` 提供清晰的 `aria-label`。
- **键盘交互**：`Tab` / `Shift+Tab` 移动焦点（显示 `focus-visible:ring-2 focus-visible:ring-focus-ring`），按 `Space` 或 `Enter` 切换状态。

## API 参考

`Checkbox` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | 受控勾选状态；省略时以非受控方式运行。 |
| `DefaultChecked` | `bool` | `false` | 非受控模式下的初始勾选状态。 |
| `Disabled` | `bool` | `false` | 禁用用户交互并置灰选框与标签。 |
| `Id` | `string?` | `null` | 赋予按钮元素的稳定标识符。 |
| `Indeterminate` | `bool` | `false` | 显示部分选中的横杠图形，并设置 `aria-checked="mixed"`。 |
| `Label` | `string?` | `null` | 选框旁可选的可点击标签文本。 |
| `CheckedChanged` | `Action<bool>?` | `null` | 勾选状态变化时触发的回调。 |
| `IndeterminateChanged` | `Action<bool>?` | `null` | 点击半选状态的复选框时以 `false` 触发的回调。 |
| `OnCheckedChange` | `Action<bool>?` | `null` | 与 `CheckedChanged` 组合调用的别名回调。 |
| `OnClick` | `Action<PointerEvent>?` | `null` | 用户激活控件时触发的指针事件回调。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 用于测量、聚焦或访问底层按钮元素的引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染按钮元素的未匹配属性集合。 |

## 相关组件

- [开关](/arc/switch)：42x24 / 34x20 胶囊开关，具备弹簧滑块位移与按压拉伸效果。
- [单选组](/arc/radio-group)：带清晰强调色圆点指示器的互斥选项列表。
- [单选卡片](/arc/radio-cards)：带标题、描述、徽标与强调色选中边框的选项卡片。
- [枚举选择器](/arc/enum-selector)：AOT 安全的枚举单选与 `[Flags]` 位掩码三态复选框选择器。
- [切换按钮组](/arc/toggle-group)：支持单选滑动高亮与多选融合胶囊的扁平切换行。

## 源码

- `src/AwA.Arc.Primitives/Toggles/Checkbox.cs`
- NuGet 包：`AwAUI.Arc`

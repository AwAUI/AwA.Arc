---
title: "枚举选择器"
summary: "AOT 安全的枚举单选与 [Flags] 位掩码三态复选框选择器。"
---

<Demo name="Plain enum & [Flags] bitmask" />

## 何时使用

`EnumSelector` 无需运行时反射即可将 .NET 枚举直接渲染为可交互的选项组。使用泛型 `EnumSelector<TEnum>` 绑定强类型枚举时，普通枚举会自动呈现为单选按钮，而标记了 `[Flags]` 的位掩码枚举会自动呈现为支持按位组合的三态复选框（组合枚举成员在部分置位时显示半选横杠，零值成员点击后清除所有位）。当选项由动态位掩码数据驱动时，可使用非泛型 `EnumSelector` 配合 `EnumSelectorOption`。

- **基于枚举的设置与偏好**：直接将 `ThemeMode`、`Density` 或 `Priority` 枚举绑定到 `EnumSelector<TEnum>`，自动把 PascalCase 成员名格式化为可读标签，或通过 `LabelFormatter` 自定义文案。
- **权限与令牌作用域（`[Flags]`）**：展示 `Read`、`Write`、`Execute` 及组合项 `ReadWrite`、`None`，勾选或取消组合项会同步更新对应的所有底层标志位。
- **多列筛选与分诊工具栏**：通过 `Columns` 将状态或优先级枚举整齐排列为两列或三列网格。
- **只读或受管策略视图**：通过 `Disabled="true"` 锁定整个枚举组，或针对单个 `EnumSelectorOption` 设置 `IsEnabled = false`。

## 何时不用

- **选项超过 8 个的较长枚举**：请使用 [选择器](/arc/select) 或 [组合框](/arc/combobox)，将选项收纳到可滚动或可搜索的下拉菜单中。
- **非枚举类型的字符串选项**：纵向纯文本单选请使用 [单选组](/arc/radio-group)，带图标与徽标的富卡片选择请使用 [单选卡片](/arc/radio-cards)，独立布尔项请使用 [复选框](/arc/checkbox)。
- **单一二元开关**：两个状态的开/关设置请直接使用 [开关](/arc/switch) 或 [复选框](/arc/checkbox)。
- **编辑整个对象的多类型属性**：请使用 [属性网格](/arc/property-grid)。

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

<div class="flex flex-col gap-6">
    <EnumSelector TEnum="Priority"
                  Header="Issue priority"
                  Value="@_priority.Value"
                  ValueChanged="v => _priority.Value = v" />

    <EnumSelector TEnum="TokenScopes"
                  Header="Token scopes ([Flags])"
                  Columns="2"
                  Value="@_scopes.Value"
                  ValueChanged="v => _scopes.Value = v" />
</div>

@code {
    readonly State<Priority> _priority = new(Priority.Medium);
    readonly State<TokenScopes> _scopes = new(TokenScopes.Read | TokenScopes.Export);
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var priority = new State<Priority>(Priority.Medium);
var scopes = new State<TokenScopes>(TokenScopes.Read | TokenScopes.Export);

new EnumSelector<Priority>
{
    Header = "Issue priority",
    Value = priority.Value,
    ValueChanged = v => priority.Value = v,
};

new EnumSelector<TokenScopes>
{
    Header = "Token scopes ([Flags])",
    Columns = 2,
    Value = scopes.Value,
    ValueChanged = v => scopes.Value = v,
};
```

## 示例

### 显示模式与自定义标签

可在 `Auto`、`Radio` 与 `Check` 三种 `DisplayMode` 之间显式覆盖，或提供 `LabelFormatter` 自定义成员显示文案，无需改动枚举定义。

<Demo name="Display modes & custom labels" />

### 多列网格与禁用状态

通过 `Columns = 2` 或 `3` 编排紧凑的多列选项，或使用 `Disabled` 锁定选择。

<Demo name="Multi-column grid & disabled state" />

## 结构与状态

### 结构

1. **分组标题（`arc-enum-selector-header`）**：位于选项网格上方可选的 `13px` 中等字重标题，同时会自动写入根容器的 `aria-label`。
2. **选项网格（`arc-enum-selector-grid`）**：采用 CSS Grid（`gap-x-4 gap-y-2`），按 `Columns` 等分宽度（`minmax(0, 1fr)`）。
3. **选项节点（`arc-enum-selector-option` 或 `Checkbox`）**：
   - 在 **Radio** 模式下，每项渲染一个包含 `17px` 单选圆环（`arc-radio-indicator`）、标签及可选描述的 `Role.Radio` 按钮。
   - 在 **Check** 模式下，每项渲染一个 Arc [复选框](/arc/checkbox)，支持已勾选、未勾选与 `[Flags]` 组合半选态。

### `[Flags]` 位掩码语义

当枚举带有 `[Flags]` 特性（或非泛型 `EnumSelector` 设置 `IsFlags="true"`）时：

- **零值成员（`BitValue == 0`，如 `None`）**：仅当 `current == 0` 时处于勾选状态；点击零值成员会清零所有标志位（`0UL`），启用任意非零标志位会自动取消零值成员的勾选。
- **组合成员**：当其所有标志位均已置位时显示为勾选；仅部分置位时显示为半选（`aria-checked="mixed"`）；点击组合成员会统一置位或清除它所包含的全部位。
- **有符号与 64 位底层类型**：`EnumSelector<TEnum>` 通过 `Type.GetTypeCode` 完整支持 `sbyte`、`short`、`int`、`long` 及其无符号类型（包括符号位与 `ulong` 最高位）。

### 交互状态

- **禁用态（`Disabled`）**：禁用网格中的全部选项（`disabled:opacity-50`）并保持布局稳定；也可通过 `EnumSelectorOption.IsEnabled` 单独禁用某一项。
- **受控与非受控**：传入 `Value` + `ValueChanged`（或 `SelectedBits` + `SelectedBitsChanged`）由外部接管状态；省略时可通过 `DefaultValue` / `DefaultBits` 自管理状态。

### 组合与通用属性

`EnumSelector<TEnum>` 与 `EnumSelector` 均支持 `Class`（合并到 `flex flex-col gap-2` 根容器）及 `Rest`（透传未匹配属性到根元素）。

### 设计令牌

本组件及其包样式表引用的令牌：

`--arc-control-on`, `--arc-control-glyph`, `--arc-surface`, `--arc-border-strong`, `--arc-foreground`, `--arc-secondary`, `--arc-focus-ring`

## 动效

- **选项微交互**：单选模式下切换时指示圆环边框与填充平滑过渡；复选框模式下的 `[Flags]` 选项继承 `Checkbox` 的 `ArcStrokeDraw` 描边动画与 `arc-press-95` 按压反馈。
- **动效等级**：遵循 `ArcThemeManager.MotionLevel`：**Full** 播放描边绘制与颜色过渡，**Reduced** 减弱动效，**Off** 立即到位。

## 无障碍与键盘

- **语义角色**：`Radio` 模式下根节点设置 `role="radiogroup"`，`Check` 模式下设置 `role="group"`。
- **ARIA 属性**：设置 `Header` 时自动将其作为根节点的 `aria-label`；单选项具备 `Role.Radio` 与 `aria-checked="true"|"false"`，复选项具备 `Role.CheckBox` 与 `aria-checked="true"|"false"|"mixed"`。
- **键盘交互**：使用 `Tab` / `Shift+Tab` 在选项之间移动焦点（显示 `focus-visible:ring-2 focus-visible:ring-focus-ring`），按 `Space` 或 `Enter` 选中或切换聚焦项。

## 响应式与性能说明

- **AOT 友好枚举解析**：`EnumSelector<TEnum>` 将 `Enum.GetValues<TEnum>()` 与 `[Flags]` 元数据缓存在每个闭合泛型类型的静态字段中，避免针对属性的运行时反射，全面兼容 Native AOT 与代码裁剪。
- **网格响应**：`Columns` 直接控制 CSS Grid 列数（`repeat(cols, minmax(0, 1fr))`）；在窄面板中建议将 `Columns` 控制在 `1` 到 `3` 列，避免标签过度折行。

## API 参考

非泛型 `EnumSelector` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Columns` | `int` | `1` | 选项网格的列数。 |
| `DefaultBits` | `ulong` | `0` | 非受控模式下的初始位掩码或序数值。 |
| `Disabled` | `bool` | `false` | 禁用所有枚举选项。 |
| `DisplayMode` | `EnumSelectorDisplayMode` | `Auto` | 显示模式：`Auto`（普通枚举为单选，`[Flags]` 为复选）、`Radio` 或 `Check`。 |
| `IsFlags` | `bool` | `false` | 标识所代表的枚举是否具有 `[Flags]` 位掩码语义。 |
| `SelectedBits` | `ulong?` | `null` | 受控选中的位掩码或序数值。 |
| `Options` | `IReadOnlyList<EnumSelectorOption>` | `[]` | 表示各个枚举成员的选项列表。 |
| `Header` | `string?` | `null` | 显示在选项网格上方的可选标题。 |
| `SelectedBitsChanged` | `Action<ulong>?` | `null` | 选中位掩码或序数值变化时触发的回调。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |

泛型 `EnumSelector<TEnum>` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `TEnum?` | `null` | 受控选中的枚举值。 |
| `DefaultValue` | `TEnum` | `default` | 非受控模式下的初始枚举值。 |
| `ValueChanged` | `Action<TEnum>?` | `null` | 选中枚举值变化时触发的回调。 |
| `LabelFormatter` | `Func<TEnum, string>?` | `null` | 可选的标签格式化函数（默认将 PascalCase 转为易读文本）。 |
| `Header` | `string?` | `null` | 显示在选项网格上方的可选标题。 |
| `DisplayMode` | `EnumSelectorDisplayMode` | `Auto` | 呈现模式（`Auto`、`Radio` 或 `Check`）。 |
| `Columns` | `int` | `1` | 网格列数。 |
| `Disabled` | `bool` | `false` | 禁用所有选项。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性集合。 |

## 配套类型

### `EnumSelectorDisplayMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 普通枚举显示为单选按钮；`[Flags]` 枚举显示为复选框。 |
| `Radio` | `1` | 强制以单选按钮呈现（包括 `[Flags]` 枚举中的组合成员，一次只选一项）。 |
| `Check` | `2` | 强制以复选框呈现（`[Flags]` 枚举按位组合；普通枚举仍保持互斥单选）。 |

### `EnumSelectorOption`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BitValue` | `ulong` | `—` | 选项对应的位掩码或序数数值。 |
| `Label` | `string` | `—` | 显示在单选点或复选框旁的文本标签。 |
| `Description` | `string?` | `null` | 单选模式下显示在标签下方的可选辅助描述。 |
| `IsEnabled` | `bool` | `true` | 控制该单独选项是否允许交互。 |

## 相关组件

- [单选组](/arc/radio-group)：带清晰强调色圆点指示器的互斥选项列表。
- [复选框](/arc/checkbox)：支持勾选、未勾选与半选状态的圆角复选框。
- [单选卡片](/arc/radio-cards)：带标题、描述、徽标与强调色选中边框的选项卡片。
- [选择器](/arc/select)：适合长列表的可搜索下拉选择器。
- [属性网格](/arc/property-grid)：用于集中编辑对象属性（包含枚举字段）的检视面板。

## 源码

- `src/AwA.Arc.Primitives/Toggles/EnumSelector.cs`
- NuGet 包：`AwAUI.Arc`

---
title: "数量变形步进器"
summary: "从“添加”按钮平滑展开为数量步进器，同时将右侧 + 按钮锚定在原位：支持数字滚动、触底切换为删除图标、归零收起与超限弹簧拒止反馈。"
---

<Demo name="Add to cart" />

## 何时使用

`QuantityMorph` 是专为商品卡片、菜单项和购物车列表设计的变形数量步进器。当数量为 `0`（且 `Removable` 为 `true`）时，它折叠为紧凑的 `"Add +"` 胶囊按钮；点击后向左平滑展开为 `[减号/删除 | 滚动数字 | 加号]`，并让右端的 `+` 按钮始终停留在用户指尖/光标之下，方便连续快速加购。

- **商品列表与外卖点餐卡片**：未加购时节省横向空间，加购后无需移动指针即可连续点击 `+` 增加份数。
- **购物车抽屉与清单行项目**：当 `Value == Min` 且允许移除时，减号平滑切换为危险色垃圾桶图标，减至 `0` 时自动折叠回添加按钮。
- **整箱/多件起购场景**：搭配 `Min`、`Max` 与 `Step`（例如 5 件起订且 `Removable="false"`），强制保留起购数量并在触及上下限时弹出浮动提示说明原因。

## 何时不用

- **需要键盘直接键入较大精确数字**：请使用 [数字输入框](/arc/number-field)，方便用户直接输入 `"125"` 而非多次点击步进。
- **设计面板中的连续精细调参**：请使用 [拖动数值](/arc/scrub-input) 或 [滑块](/arc/slider)。
- **需要货币符号与角分精度的金额输入**：请使用 [金额输入框](/arc/money-input)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### `.awaui` 声明式写法

```xml
@using AwA.Arc

<QuantityMorph Name="notebook"
               Min="1"
               Max="3"
               Value="@_qty.Value"
               ValueChanged="v => _qty.Value = v" />

@code {
    readonly State<int> _qty = new(0);
}
```

### C# 组件写法

```csharp
using AwA.Arc;

var stepper = new QuantityMorph
{
    Name = "espresso shot",
    DefaultValue = 0,
    Min = 1,
    Max = 5,
    Step = 1,
    Removable = true,
    LimitMessage = (reason, limit) => reason == QuantityRefuseReason.Max
        ? $"每杯最多添加 {limit} 份"
        : $"至少保留 {limit} 份",
    ValueChanged = qty => Console.WriteLine($"当前数量：{qty}"),
    OnRefuse = reason => Console.WriteLine($"触及边界拒绝：{reason}"),
};
```

### 结构

1. **折叠态添加按钮**（`data-slot="arc-quantity-add"`）：当 `Value == 0` 且 `Removable` 为 `true` 时渲染，左侧展示 `AddLabel` 文案，右侧锚定圆形 `+` 徽章。
2. **减少 / 移除按钮**（`data-slot="arc-quantity-minus"`）：在 `Value == Min` 且允许移除时，通过 `ArcBlurSwap` 在减号与危险色 `Trash2` 垃圾桶图标之间切换。
3. **滚动数量旋转框**（`data-slot="arc-quantity-value"`）：可聚焦的 `role="spinbutton"` 插槽，在 `Full` 动效下通过 `ArcRollingDigits` 滚动数字，并按 `Max` 位数预留宽度。
4. **锚定加号按钮**（`data-slot="arc-quantity-plus"`）：在展开与收起动画全过程中始终固定在胶囊右边缘。
5. **浮动限值提示**（`data-slot="arc-quantity-note"`）：触及上下限被拒时在右上方显示 1,800 ms 的气泡提示（对读屏器标记 `aria-hidden="true"`，同时通过实时区域播报）。

### 整包步进、不可移除锁定与自定义拒止文案

当 `Removable="false"` 时，步进器始终保持展开在 `Min` 以上（初始值 `0` 会自动提升至 `Min`），屏蔽 `Delete`/`Backspace` 删除操作，并在向下步进触及 `Min` 时触发 `OnRefuse(QuantityRefuseReason.Min)` 与回弹反馈。可结合 `Step`（如 `Min = 5`、`Max = 25`、`Step = 5`）实现整包增减，并通过 `LimitMessage` 定制浮动提示内容。

<Demo name="Packs of five" />

### 组合与通用属性

所有 AwA.Arc 控件均支持通用组合钩子：`Class` 合并根节点样式类，`Style` 追加内联样式，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **宽度变形与右端锚定**：展开采用 `ArcMotionPresets.Morph` 弹簧曲线，收起采用临界阻尼弹簧（`SpringSpec.FromVisual(0.28, 0.0)`），通过 `SetStyleOverride` 命令式驱动宽度，零逐帧 DOM 重建。
- **数字滚动、图标切换与超限冲量**：数字通过 `ArcRollingDigits` 滚动切换，减号/删除图标通过 `ArcBlurSwap` 过渡，触及 `Min` 或 `Max` 时在 `Full` 动效下触发刚性弹簧横向冲量（`VisualProps.TranslateX`）。
- **动效等级响应**：遵循 `MotionLevelOverride` 或 `ArcThemeManager.MotionLevel`：**Reduced** 保留温和图标过渡并取消宽度弹簧与横向冲量；**Off** 立即切换数值与图标，不启动动画定时器。

## 无障碍与键盘

- **语义角色与 ARIA**：根容器使用 `role="group"`（设置 `Name` 时以其命名），中间区域作为可聚焦的 `role="spinbutton"` 暴露 `aria-valuenow`、`aria-valuemin`、`aria-valuemax` 与 `aria-label`，并配合 `aria-live="polite"`（`aria-atomic="true"`）实时区域播报添加、移除、当前数量与超限提示。
- **焦点连续性**：在聚焦状态下点击添加按钮会自动将焦点移入 `spinbutton`；移除归零后焦点会自动返回折叠态添加按钮。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Enter` / `Space`（折叠态） | 激活添加按钮并展开至 `Min`。 |
| `ArrowUp` / `ArrowRight` | 按 `Step` 增加数量（到达 `Max` 时触发超限拒绝）。 |
| `ArrowDown` / `ArrowLeft` | 按 `Step` 减少数量（当 `Removable` 为 `true` 且位于 `Min` 时移除归零）。 |
| `PageUp` / `PageDown` | 按 `5 × Step` 快速增减数量。 |
| `Home` / `End` | 直接跳转至 `Min` 或 `Max`。 |
| `Delete` / `Backspace` | 当 `Removable` 为 `true` 时移除商品归零；否则触发 `Min` 拒绝反馈。 |
| `Tab` / `Shift+Tab` | 在单个可聚焦 `spinbutton`（或折叠态添加按钮）与页面其他控件间切换焦点。 |

## API 参考

`QuantityMorph` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AddLabel` | `string` | `"Add"` | 折叠态添加按钮上显示的文案。 |
| `DefaultValue` | `int` | `0` | 非受控模式下的初始数量（当 `Removable` 为 `true` 时，`0` 显示折叠按钮）。 |
| `Disabled` | `bool` | `false` | 禁用所有按钮点击与键盘步进。 |
| `Max` | `int` | `10` | 允许的最大数量；数值槽位会按该值的位数预留宽度。 |
| `Min` | `int` | `1` | 购物车中的最小有效数量（点击添加后直接跳至 `Min`）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选单实例动效等级覆盖（`Full`、`Reduced`、`Off`）。 |
| `Name` | `string?` | `null` | 商品名称，用于无障碍标签与实时播报。 |
| `Removable` | `bool` | `true` | 达到 `Min` 后是否允许继续递减或删除至 `0`。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 控件高度预设：`Small`（`36px`）或 `Medium`（`44px`）。 |
| `Step` | `int` | `1` | 每次按压的增减步长（`PageUp`/`PageDown` 移动 `5 × Step`）。 |
| `Value` | `int?` | `null` | 受控数量（`0` 显示折叠态添加按钮）。 |
| `LimitMessage` | `Func<QuantityRefuseReason, int, string>?` | `null` | 操作被拒时显示在胶囊上方的自定义提示文本生成器。 |
| `OnRefuse` | `Action<QuantityRefuseReason>?` | `null` | 超出 `Min` 或 `Max` 被拒时触发的回调。 |
| `ValueChanged` | `Action<int>?` | `null` | 数量变化时触发的回调（包含移除归零时的 `0`）。 |
| `Class` | `string?` | `null` | 合并到根元素的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `Style` | `string?` | `null` | 追加到根元素的内联 CSS 样式字符串。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧宽度展开、滚动数字、图标切换与超限物理冲量。 |
| `Reduced` | `1` | 减弱动效：保留轻量切换，移除位移弹簧与抖动。 |
| `Off` | `2` | 关闭动效：立即更新状态与文本，不调度动画定时器。 |

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑型 36 px 胶囊高度与 34 px 步进单元格。 |
| `Medium` | `1` | 默认 44 px 胶囊高度与 40 px 步进单元格。 |
| `Large` | `2` | 在 `QuantityMorph` 中回退为默认 44 px 胶囊尺寸。 |

### `QuantityRefuseReason` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Min` | `0` | 当 `Removable` 为 `false` 时尝试低于 `Min` 递减或删除。 |
| `Max` | `1` | 尝试超过 `Max` 继续递增。 |

## 相关组件

- [数字输入框](/arc/number-field)：带 +/- 步进按钮、支持键盘直接输入与预设芯片的有界数字框。
- [拖动数值](/arc/scrub-input)：Figma 风格的标签拖拽数字输入器，支持算术表达式求值与单位循环。
- [金额输入框](/arc/money-input)：带可搜索货币选择器、快捷加值标签与范围校验的 ISO 4217 货币输入器。
- [滑块](/arc/slider)：沿轨道拖拽选择连续区间值的滑块组件。

## 源码

- `src/AwA.Arc.Primitives/SpecialInputs/QuantityMorph.cs`
- NuGet 包：`AwAUI.Arc`

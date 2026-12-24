---
title: "金额输入框"
summary: "支持 ISO 4217 货币格式化、保持光标稳定的实时千分位分组、可搜索货币选择器、快捷加值标签与最小单位输出的金额字段。"
---

<Demo name="Playground" />

## 何时使用

`MoneyInput` 是专为货币金额设计的输入框。用户在输入时它会实时进行区域化千分位分组并保持光标位置稳定，用淡色占位小数位显示尚未输入的小数位，支持 0 位、2 位和 3 位小数的 ISO 4217 货币切换，并同时暴露主单位 `decimal?`（例如 `12.50m`）与支付和账务接口所需的整数最小单位 `MinorUnits`（例如 `1250`）。

- **支付与结账表单**：让客户输入小费、捐款或自定义转账金额，配合快捷加值标签（`+$10`、`+$50`、`+$100`）与匹配卡限额或订单总额的 `Maximum` 上限。
- **账单后台中的退款与额度处理**：让客服输入不超过已付总额的退款金额，输入前即可在字段下方看到允许区间提示。
- **多币种发票与报销单**：通过可搜索的货币下拉菜单切换币种时保留已输入的数值，并自动适配小数精度（0 位小数的 JPY/KRW、2 位小数的 USD/EUR、3 位小数的 KWD/BHD）。
- **预算、限额与资金调拨**：`Minimum` 在失去焦点时校验，使用户能从容输入多位数；而超过 `Maximum` 则立即触发弹簧拒止回弹与范围闪烁提示。
- **财务报表与人民币大写合规场景**：通过 `NegativeStyle`（负号、会计括号、红色警示等）和 `ShowChineseUppercase` 展示会计负数格式与人民币中文大写。

## 何时不用

- **不带货币含义的数量、计数或百分比**：请使用 [数字输入框](/arc/number-field)，它提供 +/- 步进按钮以及百分比/比率模式，不会引入货币符号或最小单位取整。
- **通过区间滑动选取近似值**：当相对位置比精确数字更重要时，请使用 [滑块](/arc/slider)。
- **在紧凑属性面板中拖动调参**：请使用 [拖动数值](/arc/scrub-input)，用户可直接拖拽标签快速调节数值。
- **发票号、银行账号、邮政编码等数字标识符**：请使用 [文本输入框](/arc/input)，因为 `MoneyInput` 会插入分组分隔符并过滤非数字字符。
- **从预设方案中选取价格档位**：请使用 [选择器](/arc/select) 或 [组合框](/arc/combobox)，让用户直接选择已有记录而非手动输入。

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

<MoneyInput Label="转账金额"
            DefaultValue="250.00m"
            DefaultCurrency="USD"
            Minimum="5"
            Maximum="2500"
            Description="方向键每次步进 1 个单位，按住 Shift 可步进 10。" />
```

### C# 组件写法

```csharp
using AwA.Arc;

var amount = new MoneyInput
{
    Label = "退款金额",
    DefaultValue = 84.50m,
    DefaultCurrency = "USD",
    Minimum = 5m,
    Maximum = 120m,
    QuickAddAmounts = [10m, 25m],
    Description = "将在 3–5 个工作日内退回原支付方式。",
    OnValueChanged = change =>
    {
        Console.WriteLine($"{change.Formatted} ({change.Currency}), minor={change.MinorUnits}, via {change.ChangeSource}");
    },
};
```

### 结构

1. **外壳容器**：圆角表面外框，获得键盘焦点时显示焦点环，校验失败时呈现危险色边框。
2. **货币符号与金额区**：依据 `Culture` 显示前置或后置货币符号、保持光标稳定的分组数字，以及用于提示未填小数位的淡色幽灵小数。
3. **货币选择器**：显示当前 ISO 4217 代码与下拉箭头的按钮，点击打开可搜索、支持键盘导航的货币列表；当 `Currencies` 仅包含单一币种时退化为静态文本。
4. **快捷加值标签**：外壳下方的胶囊按钮（默认为 `+$10`、`+$50`、`+$100`），点击按主单位累加金额；传入空列表即可隐藏。
5. **范围提示**：显示允许区间的弱化文本（如 `"$5.00 to $2,500.00"`、`"Up to ..."` 或 `"At least ..."`），在输入被拒时以危险色闪烁提醒。
6. **字段外饰**：通过 `Field` 提供的 `Label`、`Description`、`ErrorMessage`，以及可选的 `ShowChineseUppercase` 人民币大写行。

### 多精度 ISO 4217 与货币选择器

`Currencies` 控制选择器中展示的货币代码（默认 `DefaultCodes` 包含 USD、EUR、GBP、JPY、CAD、AUD、CHF 和 INR）。内置目录涵盖 40 多种常用货币，完整支持 0 位（JPY、KRW、VND、CLP、ISK）、2 位（USD、EUR、GBP、CNY、INR）与 3 位（KWD、BHD、OMR、JOD、TND）小数精度，其余代码自动回退至 .NET 区域元数据。切换币种时保留当前主单位金额并重新计算最小单位。

<Demo name="Multi-precision ISO 4217 (0, 2 & 3 decimals)" />

### 区域格式、错误与交互状态

- **区域文化（`Culture`）**：默认使用 `en-US` 而非当前线程文化，确保同一金额在不同设备上的分组和小数分隔符完全一致。设置 `Culture`（例如 `de-DE`）可切换分隔符与后置符号规则。
- **校验与 `ErrorMessage`**：`Maximum` 在输入和步进时实时拦截（超出触发回弹与范围闪烁）；`Minimum` 在失去焦点时检查，避免用户刚输入前几位数字就被报错；设置 `ErrorMessage` 会覆盖内置范围提示。
- **受控与非受控**：传入 `Value` + `ValueChanged`（或 `OnValueChanged`）及 `Currency` + `CurrencyChanged`（或 `OnCurrencyChanged`）进行受控管理，或使用 `DefaultValue` / `DefaultCurrency` 进行内部托管。
- **禁用与只读**：`Disabled` 禁用所有交互并降低对比度；`ReadOnly` 允许聚焦与选中文本，但禁止修改金额或点击快捷标签。

<Demo name="Locale suffix, error & disabled states" />

### 组合与通用属性

`MoneyInput` 支持全部 AwA.Arc 通用组合钩子：`Class` 合并根节点样式类，`Rest` 透传未匹配属性，`Ref` 获取挂载的 `Element`，`OnReady` 回调暴露组件实例以调用 `OpenCurrencyMenu()` 或 `CloseCurrencyMenu()`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **拒止回弹与范围闪烁**：输入或步进超过 `Maximum`（或当 `AllowNegative` 为 `false` 时低于 `0`），会通过 `SetVisualOverride` 在外框上触发命令式弹簧横向位移（`VisualProps.TranslateX`），同时将范围提示闪烁为危险色令牌。
- **符号切换与菜单高亮滑动**：切换币种时货币符号平滑过渡，货币列表中的高亮条通过命令式动画跟随移动，整个过程零逐帧 DOM 重建。
- **动效等级响应**：遵循 `MotionLevel` 覆盖或 `ArcThemeManager.MotionLevel`：**Full** 启用弹簧物理与高亮滑动；**Reduced** 移除位移回弹并改用短淡变；**Off** 立即跳转且不启动动画定时器。

## 无障碍与键盘

- **语义角色与实时播报**：使用 `role="status"`（`aria-live="polite"`）礼貌地播报货币切换、超限拦截与方向键/快捷标签步进结果，同时在逐字输入时不频繁打断读屏器。
- **ARIA 属性**：在货币按钮、快捷加值标签和输入框上自动维护 `aria-expanded`、`aria-haspopup="listbox"`、`aria-label`、`aria-invalid` 与 `aria-disabled`。
- **无障碍命名**：务必设置 `Label`（或通过 `Rest` 传入 `aria-label`），确保屏幕阅读器能够准确读出金额字段用途。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowUp` / `ArrowDown` | 按 `Step` 步进金额（配合 `Shift` 步进 `10 × Step`）。 |
| `PageUp` / `PageDown` | 按 `10 × Step` 快速增减金额。 |
| `Enter` | 将草稿结算为标准小数精度并将光标移至末尾。 |
| `Backspace` / `Delete` | 光标位于千分位分隔符旁时直接删除相邻数字，避免无效按键。 |
| 触发按钮上按 `ArrowDown` / `ArrowUp` | 打开货币选择器弹窗。 |
| 菜单中按 `Home` / `End` | 跳至过滤后货币列表的第一项或最后一项。 |
| 菜单中按 `Enter` / `Space` | 确认高亮货币并保留当前主单位金额。 |
| 菜单中按 `Escape` | 关闭货币选择器并将焦点返回货币按钮。 |
| `Tab` / `Shift+Tab` | 在输入框、货币触发器和快捷加值标签之间移动焦点（并关闭打开的菜单）。 |

## API 参考

`MoneyInput` 的公开属性、回调及只读状态成员：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllowNegative` | `bool` | `true` | 是否允许输入及步进到负数。 |
| `Culture` | `CultureInfo?` | `en-US` | 控制千分位分隔符、小数点及货币符号位置的区域文化。 |
| `Currency` | `string?` | `null` | 受控的 ISO 4217 货币代码。 |
| `DefaultCurrency` | `string` | `"USD"` | 非受控模式下的初始货币代码。 |
| `DefaultValue` | `decimal?` | `null` | 非受控模式下的初始金额。 |
| `Description` | `string?` | `null` | 显示在输入框下方的辅助说明文案。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘交互。 |
| `DisplayDigits` | `int?` | `null` | 可选显示小数位数覆盖，默认取当前货币的 ISO 小数位数。 |
| `ErrorMessage` | `string?` | `null` | 显式错误提示，会覆盖内置最小/最大值校验信息。 |
| `Label` | `string?` | `null` | 可选字段标签。 |
| `Maximum` | `decimal?` | `null` | 允许的最大金额（超出时触发拒止回弹与范围闪烁）。 |
| `MaximumErrorFormat` | `string` | `"The maximum is {0}"` | 失焦后超出最大值时的内置错误格式。 |
| `MaximumOnlyFormat` | `string` | `"Up to {0}"` | 仅设置 `Maximum` 时的范围提示格式。 |
| `Minimum` | `decimal?` | `null` | 允许的最小金额（失焦时校验）。 |
| `MinimumErrorFormat` | `string` | `"The minimum is {0}"` | 失焦后低于最小值时的内置错误格式。 |
| `MinimumOnlyFormat` | `string` | `"At least {0}"` | 仅设置 `Minimum` 时的范围提示格式。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选动效等级覆盖（`Full`、`Reduced`、`Off`）。 |
| `NegativeStyle` | `MoneyNegativeStyle` | `MoneyNegativeStyle.Minus` | 负数金额的视觉呈现方式。 |
| `Placeholder` | `string` | `"0.00"` | 输入框为空时显示的占位文本。 |
| `RangeFormat` | `string` | `"{0} to {1}"` | 同时设置上下限时的范围提示格式（`{0}` 为最小值，`{1}` 为最大值）。 |
| `ReadOnly` | `bool` | `false` | 禁止编辑，但保持可聚焦与文本可选。 |
| `RoundingMode` | `MidpointRounding` | `MidpointRounding.AwayFromZero` | 结算、步进、格式化及最小单位换算使用的舍入策略。 |
| `SearchableCurrencyMenu` | `bool` | `true` | 是否在货币选择器弹窗内启用实时搜索过滤。 |
| `ShowChineseUppercase` | `bool` | `false` | 为 `true` 时在输入框下方显示人民币中文大写金额。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 控件尺寸预设（`Small`、`Medium`、`Large`）。 |
| `Step` | `decimal` | `1m` | `ArrowUp`/`ArrowDown` 步长（按住 Shift 乘以 10）。 |
| `StorageDigits` | `int?` | `null` | 可选存储小数位数覆盖，默认取当前货币的 ISO 小数位数。 |
| `Value` | `decimal?` | `null` | 受控主单位金额（例如 `12.50m` 表示 `$12.50`）。 |
| `Currencies` | `IReadOnlyList<string>?` | `DefaultCodes` | 可选货币列表；仅一项时以静态文本展示。 |
| `QuickAddAmounts` | `IReadOnlyList<decimal>?` | `[10, 50, 100]` | 快捷加值按钮列表；传空列表可隐藏。 |
| `CurrencyChanged` | `Action<string>?` | `null` | 货币变更时触发的回调。 |
| `OnCurrencyChanged` | `Action<MoneyInputCurrencyChange>?` | `null` | 包含旧/新货币代码与变更来源的详细货币变更回调。 |
| `OnReady` | `Action<MoneyInput>?` | `null` | 组件首次挂载完成时触发的实例回调。 |
| `OnValueChanged` | `Action<MoneyInputValueChange>?` | `null` | 包含最小单位、格式化文本与变更来源的详细金额变更回调。 |
| `ValueChanged` | `Action<decimal?>?` | `null` | 金额变更时触发的回调。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `Draft` | `string` | `not extracted` | 只读规范化编辑草稿（如 `"1234.5"`）。 |
| `FormattedValue` | `string` | `not extracted` | 按当前负数样式与显示精度生成的只读格式化金额文本。 |
| `IsCurrencyMenuOpen` | `bool` | `not extracted` | 只读状态，指示货币选择器弹窗是否处于打开状态。 |
| `IsKicking` | `bool` | `not extracted` | 只读状态，指示拒止回弹弹簧动画是否正在运行。 |
| `IsLimitFlashing` | `bool` | `not extracted` | 只读状态，指示范围提示是否正在危险色闪烁。 |
| `MinorUnits` | `long?` | `not extracted` | 当前金额的整数最小单位（如 `$12.50` 对应 `1250` 美分），为空时返回 `null`。 |
| `Palette` | `MoneyInputPalette` | `not extracted` | 只读当前解析的 OKLCH 调色板快照。 |
| `RangeText` | `string` | `not extracted` | 只读当前格式化后的范围提示文本。 |
| `ShownError` | `string?` | `not extracted` | 只读当前展示的校验或显式错误消息。 |
| `SubtreeStats` | `MoneyInputSubtreeStats` | `not extracted` | 只读性能与动画遥测快照。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：短时淡入淡出，移除位移回弹动画。 |
| `Off` | `2` | 关闭动效：状态立即切换，不调度动画定时器。 |

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑控件高度与文字尺度。 |
| `Medium` | `1` | 默认控件高度与间距尺度。 |
| `Large` | `2` | 适合大屏重点区域或触控优先表单的较大尺寸。 |

### `MoneyInputChangeSource` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Programmatic` | `0` | 由代码或受控属性更新设置的值。 |
| `Type` | `1` | 编辑器内的键入、退格、删除或剪切操作。 |
| `Paste` | `2` | 向编辑器中粘贴内容。 |
| `Key` | `3` | `ArrowUp`、`ArrowDown`、`PageUp` 或 `PageDown` 键盘步进。 |
| `Chip` | `4` | 点击快捷加值标签触发的增量。 |
| `Currency` | `5` | 切换货币时沿用原金额并重新换算。 |
| `Automation` | `6` | 辅助技术或自动化辅助接口设置的值。 |

### `MoneyInputCurrencyChange` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldCurrency` | `string` | `—` | 变更前的 ISO 4217 货币代码。 |
| `NewCurrency` | `string` | `—` | 变更后的 ISO 4217 货币代码。 |
| `ChangeSource` | `MoneyInputCurrencyChangeSource` | `—` | 货币变更来源（`Programmatic` 或 `Menu`）。 |

### `MoneyInputCurrencyChangeSource` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Programmatic` | `0` | 由代码或受控属性变更。 |
| `Menu` | `1` | 用户在货币选择器菜单中选择。 |

### `MoneyInputPalette` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsDark` | `bool` | `—` | 当前解析的主题调色板是否为暗色模式。 |
| `Foreground` | `Color` | `—` | 数字与标签的主前景色。 |
| `TextSecondary` | `Color` | `—` | 货币代码与辅助文案使用的次要文字色。 |
| `TextMuted` | `Color` | `—` | 占位符与范围提示使用的弱化文字色。 |
| `GhostDigitColor` | `Color` | `—` | 未输入小数位幽灵数字的淡色前景色。 |
| `HighlightFill` | `Color` | `—` | 货币菜单中当前高亮项的背景填充色。 |
| `Surface` | `Color` | `—` | 输入框主体表面背景色。 |
| `SurfaceRaised` | `Color` | `—` | 货币菜单浮层的抬升表面背景色。 |
| `SurfaceMuted` | `Color` | `—` | 快捷标签与悬停状态使用的柔和背景色。 |
| `Border` | `Color` | `—` | 静止状态下的外框与标签边框色。 |
| `BorderStrong` | `Color` | `—` | 悬停或聚焦时的强调边框色。 |
| `Accent` | `Color` | `—` | 焦点环与菜单选中指示的强调色。 |
| `AccentSubtle` | `Color` | `—` | 浅色强调背景色调。 |
| `Warning` | `Color` | `—` | 语义警告颜色令牌。 |
| `Danger` | `Color` | `—` | 错误与超限闪烁使用的语义危险色。 |

### `MoneyInputSubtreeStats` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `MountedOptions` | `int` | `—` | 货币菜单当前挂载的选项行数。 |
| `IsMenuOpen` | `bool` | `—` | 货币选择器弹窗是否打开。 |
| `ActiveAnimationTimers` | `int` | `—` | 当前处于调度中的帧或延时定时器数量。 |
| `ImperativeFrames` | `int` | `—` | 未触发 DOM 重建的命令式动画累计执行帧数。 |
| `DomBuilds` | `int` | `—` | 组件实例累计执行的 `Build()` 次数。 |

### `MoneyInputValueChange` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldValue` | `decimal?` | `—` | 变更前的主单位金额，此前为空时为 `null`。 |
| `NewValue` | `decimal?` | `—` | 变更后的主单位金额，清空时为 `null`。 |
| `Currency` | `string` | `—` | 变更发生时的 ISO 4217 货币代码。 |
| `MinorUnits` | `long?` | `—` | 换算后的整数最小单位，为空时为 `null`。 |
| `Formatted` | `string` | `—` | 结合 `NegativeStyle` 与 `DisplayDigits` 生成的格式化文本。 |
| `ChangeSource` | `MoneyInputChangeSource` | `—` | 触发本次金额变更的来源。 |

### `MoneyNegativeStyle` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Minus` | `0` | 在金额前加负号（如 `-$1,234.50`）。 |
| `Parentheses` | `1` | 使用会计括号包裹金额（如 `($1,234.50)`）。 |
| `RedAccent` | `2` | 在金额前加负号并以危险/红色高亮显示。 |
| `ParenthesesRed` | `3` | 使用会计括号包裹并以危险/红色高亮显示。 |

## 相关组件

- [数字输入框](/arc/number-field)：带 +/- 步进按钮、上下限钳制与键盘方向键步进的数字框。
- [数量变形步进器](/arc/quantity-morph)：从“添加”按钮平滑展开为数量步进器，触底折叠回按钮并带超限回弹。
- [拖动数值](/arc/scrub-input)：Figma 风格的标签拖拽调参输入框，支持算术表达式与单位循环切换。
- [文本输入框](/arc/input)：适合自由文本与标识符的单行输入框。
- [电话输入框](/arc/phone-input)：带可搜索国家选择器的国际电话输入框，支持本地格式化与 E.164 输出。

## 源码

- `src/AwA.Arc.Primitives/SpecialInputs/MoneyInput.cs`
- NuGet 包：`AwAUI.Arc`

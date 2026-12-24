---
title: "电话输入框"
summary: "内置 210+ 国家/地区虚拟化可搜索选择器、输入即时本地格式化、格式引导提示、E.164 标准化输出与失焦长度校验的国际电话字段。"
---

<Demo name="Interactive playground" />

## 何时使用

`PhoneInput` 将电话号码与所属国家/地区组合在同一控件中，自动处理普通文本框容易出错的环节：国际区号选择、实时本地格式掩码、长途前缀 `0` 剥离、粘贴国际号码自动识别，以及标准化的 E.164 输出（例如 `+14155550132`）。用户只需选好国家/地区（或直接粘贴完整国际号码），对照淡色格式引导输入本地号码，应用即可稳定获取规范化的 E.164 字符串与实时校验状态。

- **注册登录与短信验证码流程**：在发送验证短信前检查号码位数是否完整，并在失焦时提示所属国家/地区的预期位数。
- **电商结账与物流收货信息**：使用 `DefaultCountry` 预选收货国家，并通过 `PreferredCountries` 将常用市场置顶到推荐分组。
- **CRM 客户档案与客服系统**：在数据库中原样存储 `Value` 返回的 E.164 字符串，确保外呼系统、短信网关与 Webhook 读取同一标准值。
- **区域合规与限定业务市场**：通过 `Countries` 白名单将可选国家/地区限制在产品实际覆盖的地区集合内。

## 何时不用

- **自由文本或内部短分机号**：若不需要国际区号与电话格式掩码，请使用 [文本输入框](/arc/input)。
- **短信或动态一次性验证码**：请使用 [验证码输入框](/arc/otp-input) 收集分格的 4–8 位验证码。
- **非国家/地区类的固定选项列表**：选择方案、部门或服务等级请使用 [选择器](/arc/select) 或 [组合框](/arc/combobox)。
- **数量或货币金额**：请分别使用 [数字输入框](/arc/number-field) 或 [金额输入框](/arc/money-input)。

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

<PhoneInput
    Label="电话号码"
    DefaultCountry="US"
    DefaultValue="+14155550132"
    OnValueChanged="info => HandlePhone(info)" />
```

### C# 组件写法

```csharp
using AwA.Arc;

var phone = new PhoneInput
{
    Label = "手机号码",
    DefaultCountry = "GB",
    PreferredCountries = ["GB", "US", "DE", "FR"],
    IsRequired = true,
    Description = "配送当天快递员将通过此号码联系您。",
    OnValueChanged = info =>
    {
        Console.WriteLine($"{info.NewValue} ({info.Country.Iso}) · {info.Status} · valid={info.IsValid}");
    },
};
```

### 结构

1. **国家触发按钮**：展示国旗、区号（如 `+1`）与下拉箭头（`data-slot="arc-phone-country-trigger"`），点击打开虚拟化国家选择器弹窗。
2. **本地号码编辑框**：单行 `tel` 输入框，在用户输入时按所选国家的格式掩码实时插入分隔符。
3. **实时输入引导**：开启 `ShowFormatGuide="true"` 时在已输入数字后显示淡色剩余格式提示。
4. **清除按钮**：开启 `ShowClearButton="true"` 且存在数字时显示，点击清空号码并重置校验状态。
5. **虚拟化国家选择器**：包含 `combobox` 搜索框、清除搜索按钮与支持 210+ 国家/地区的虚拟化 `listbox`（分为 `Suggested` 与 `All countries` 两组）。
6. **字段外饰**：可选的 `Label`、`Description` 与 `ErrorMessage`（或内置失焦位数校验消息）。

### 国际号码自动识别与粘贴

在空号码框中输入 `+` 会立即打开国家选择器并聚焦区号搜索。输入或粘贴以 `+` 或 `00` 开头的国际号码（例如 `"+44 (0)7911 123456"`、`"+1 416 555 0148"` 或 `"0081 90 1234 5678"`）时，组件会通过 `PhoneNumbers.Parse` 自动识别最匹配的区号（支持通过 `+1` 区号区分美国与加拿大）并自动剥离长途前缀 `0`。

<Demo name="International auto-detection & paste" />

### 常用国家置顶与区域白名单

`PreferredCountries`（默认 `["US", "CA", "GB"]`）将高频地区固定在列表顶部的 `Suggested` 分组；传入空数组可取消分组仅显示完整字母排序列表。传入 `Countries` 可将选择器限制为指定 ISO 代码白名单（不在白名单中的推荐国家会自动过滤）。

<Demo name="Preferred countries & regional pools" />

### 校验、错误、只读与禁用状态

开启 `IsValidationEnabled` 时，包含数字的输入框在失焦后会核对本地数字长度是否符合 `PhoneCountry.Lengths`，若为 `Incomplete` 或 `TooLong` 则显示 `ValidationTextFormat`（默认 `"Numbers in {0} have {1} digits"`）。设置 `ErrorMessage` 会立即覆盖内置校验信息。`ReadOnly` 禁止编辑与打开选择器但保留文本可选性；`Disabled` 禁用全部交互并降低对比度。

<Demo name="Validation, error, read-only & disabled states" />

### 组合与通用属性

所有 AwA.Arc 控件均支持通用组合钩子：`Class` 合并根节点样式类，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **弹窗展开与箭头旋转**：在 **Full** 动效下，打开国家选择器会播放弹窗进入动画（`animate-arc-menu-in`）并平滑旋转触发器箭头。
- **动效等级响应**：遵循 `ArcThemeManager.MotionLevel`：**Reduced** 降级为短时透明度过渡（`transition-opacity duration-100`）；**Off** 立即展开/收起并即时切换高亮。

## 无障碍与键盘

- **语义角色与 ARIA**：国家触发按钮具备 `aria-haspopup="listbox"` 与 `aria-expanded`；搜索框使用 `role="combobox"`，列表使用 `role="listbox"`；`IsRequired` 为 `true` 时附加 `aria-required`，并通过 `role="status"`（`aria-live="polite"`）实时区域播报国家切换与搜索匹配数量。
- **本地化标签**：可通过 `SearchLabel`、`SearchPlaceholder`、`ListLabel`、`SuggestedLabel`、`AllCountriesLabel`、`ClearSearchLabel`、`ClearNumberLabel` 与 `CloseListLabel` 完整定制无障碍名称与提示文案。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在国家触发按钮、号码输入区与清除按钮之间移动焦点（在搜索框内则关闭弹窗并移交焦点）。 |
| 触发按钮上按 `ArrowDown` / `ArrowUp` | 打开国家选择器弹窗。 |
| 触发按钮上键入可打印字符 | 打开国家选择器并将该字符填入搜索框。 |
| 空号码框中输入 `+` | 打开国家选择器并进入区号搜索。 |
| 搜索框中按 `ArrowDown` / `ArrowUp` | 将高亮选项上下移动一行。 |
| 搜索框中按 `PageDown` / `PageUp` | 将高亮选项上下翻页 8 行。 |
| 空搜索框中按 `Home` / `End` | 跳至列表第一行或最后一行。 |
| 搜索框中按 `Enter` | 选中高亮国家，按新国家长度限制裁剪数字并将焦点返回号码框。 |
| 搜索框中按 `Escape` | 关闭选择器并将焦点返回国家触发按钮。 |

## API 参考

`PhoneInput` 的公开属性、回调与运行时只读状态：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllCountriesLabel` | `string` | `"All countries"` | 显示推荐分组时下方完整列表的分组标题。 |
| `ClearNumberLabel` | `string` | `"Clear phone number"` | 清除号码按钮的无障碍名称。 |
| `ClearSearchLabel` | `string` | `"Clear search"` | 清除搜索关键词按钮的无障碍名称。 |
| `CloseListLabel` | `string` | `"Close country list"` | 关闭国家选择器按钮的无障碍名称。 |
| `Country` | `string?` | `null` | 受控 ISO 3166-1 alpha-2 国家代码。 |
| `DefaultCountry` | `string` | `"US"` | 非受控模式下的初始国家 ISO 代码。 |
| `DefaultValue` | `string` | `""` | 非受控模式下的初始 E.164 电话号码。 |
| `Description` | `string?` | `null` | 显示在字段下方的辅助说明文本。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘交互。 |
| `ErrorMessage` | `string?` | `null` | 显式错误提示，会覆盖内置长度校验消息。 |
| `IsRequired` | `bool` | `false` | 为表单与辅助技术标记必填状态。 |
| `IsValidationEnabled` | `bool` | `true` | 是否在失焦后启用国家位数校验。 |
| `Label` | `string?` | `null` | 可选的可见字段标签。 |
| `ListLabel` | `string` | `"Countries"` | 国家列表 `listbox` 的无障碍名称。 |
| `NoMatchesTextFormat` | `string` | `"No countries match “{0}”"` | 搜索无匹配时的提示格式（`{0}` 为搜索词）。 |
| `ReadOnly` | `bool` | `false` | 禁止编辑与切换国家，但保持内容可选中。 |
| `SearchLabel` | `string` | `"Search countries or calling codes"` | 选择器搜索框的无障碍名称。 |
| `SearchPlaceholder` | `string` | `"Country or code"` | 选择器搜索框的占位提示。 |
| `ShowClearButton` | `bool` | `true` | 输入框内存在数字时是否显示清除按钮。 |
| `ShowFormatGuide` | `bool` | `true` | 是否在输入数字后显示淡色格式引导。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 控件高度预设（`Small`、`Medium`、`Large`）。 |
| `SuggestedLabel` | `string` | `"Suggested"` | 推荐国家分组的标题。 |
| `ValidationTextFormat` | `string` | `"Numbers in {0} have {1} digits"` | 内置校验错误格式（`{0}` 为国家名，`{1}` 为期望位数）。 |
| `Value` | `string?` | `null` | 受控 E.164 电话号码（如 `"+14155550132"`）。 |
| `Countries` | `IReadOnlyList<string>?` | `null (all 210+)` | 可选 ISO 白名单，用于限定选择器中展示的国家范围。 |
| `PreferredCountries` | `IReadOnlyList<string>?` | `["US","CA","GB"]` | 置顶于推荐分组的国家代码；传空数组可隐藏推荐分组。 |
| `CountryChanged` | `Action<string>?` | `null` | 通过选择器或自动识别切换国家时触发的回调。 |
| `OnValueChanged` | `Action<PhoneInputValueChangedInfo>?` | `null` | 包含旧/新值、国家、格式化文本、状态与有效性的详细变更回调。 |
| `ValueChanged` | `Action<string>?` | `null` | 标准化 E.164 值变更时触发的回调。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `ActiveOptionIndex` | `int` | `not extracted` | 只读当前高亮列表行索引（无高亮时为 `-1`）。 |
| `CurrentStatus` | `PhoneNumberStatus` | `not extracted` | 只读当前号码校验状态。 |
| `FilteredCountryCount` | `int` | `not extracted` | 只读匹配当前搜索词的国家总数。 |
| `IsPickerOpen` | `bool` | `not extracted` | 只读状态，指示国家选择器弹窗是否打开。 |
| `LastAnnouncement` | `string` | `not extracted` | 只读最近一次礼貌实时播报文本。 |
| `RenderedOptionCount` | `int` | `not extracted` | 只读当前虚拟化窗口内实际渲染的行数。 |
| `SelectedCountry` | `PhoneCountry` | `not extracted` | 只读当前选中的 `PhoneCountry` 对象。 |
| `TotalCountryCount` | `int` | `not extracted` | 只读当前选择器池中的国家总数。 |

## 配套类型

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑控件高度预设。 |
| `Medium` | `1` | 默认控件高度预设。 |
| `Large` | `2` | 适合醒目表单或触控优先场景的较大高度预设。 |

### `PhoneCountry` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Iso` | `string` | `—` | ISO 3166-1 alpha-2 二位国家代码（如 `"US"`）。 |
| `Name` | `string` | `—` | 英文国家/地区名称（如 `"United States"`）。 |
| `Dial` | `string` | `—` | 不含加号的国际区号（如 `"44"`）。 |
| `Patterns` | `IReadOnlyList<string>` | `—` | 本地号码格式掩码列表（`#` 代表数字，其余字符为分隔符）。 |
| `Example` | `string` | `—` | 用于占位文本和格式引导的示例本地号码。 |
| `Trunk` | `string` | `—` | 标准化为 E.164 时需剥离的国内长途前缀（如 `"0"`）。 |
| `AreaCodes` | `IReadOnlyList<string>?` | `—` | 用于区分共享同一区号国家的地区码列表（如 `+1` 中的加拿大）。 |
| `Flag` | `string` | `—` | 对应 `Iso` 的区域指示符国旗字形。 |
| `Lengths` | `IReadOnlyList<int>` | `—` | 根据 `Patterns` 计算的有效本地号码位数集合。 |
| `MinLength` | `int` | `—` | 最短有效本地号码位数。 |
| `MaxLength` | `int` | `—` | 最长有效本地号码位数。 |

### `PhoneInputValueChangedInfo` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldValue` | `string` | `—` | 变更前的 E.164 值（空时为 `""`）。 |
| `NewValue` | `string` | `—` | 变更后的 E.164 值（清空时为 `""`）。 |
| `Country` | `PhoneCountry` | `—` | 变更后处于激活状态的 `PhoneCountry`。 |
| `Formatted` | `string` | `—` | 格式化后的本地显示文本（保留用户输入的长途前缀）。 |
| `Status` | `PhoneNumberStatus` | `—` | 当前号码相对于 `Country.Lengths` 的校验状态。 |
| `IsValid` | `bool` | `—` | 当 `Status` 为 `PhoneNumberStatus.Valid` 时返回 `true`。 |

### `PhoneNumberStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Empty` | `0` | 没有本地有效数字（仅输入长途前缀仍视为空）。 |
| `Incomplete` | `1` | 位数少于有效长度，或介于两个有效长度之间。 |
| `Valid` | `2` | 符合当前国家/地区的某个有效位数。 |
| `TooLong` | `3` | 位数超过当前国家/地区允许的最长有效长度。 |

## 相关组件

- [文本输入框](/arc/input)：适用于自由文本或普通编号的单行输入控件。
- [验证码输入框](/arc/otp-input)：适用于短信一次性验证码的分段输入组件。
- [金额输入框](/arc/money-input)：带货币选择器、快捷加值标签与范围校验的 ISO 4217 货币输入器。
- [数字输入框](/arc/number-field)：带 +/- 步进按钮、上下限钳制与键盘方向键步进的数字框。
- [选择器](/arc/select)：从固定选项列表中选择一项的下拉控件。

## 源码

- `src/AwA.Arc.Primitives/SpecialInputs/PhoneInput.cs`
- NuGet 包：`AwAUI.Arc`

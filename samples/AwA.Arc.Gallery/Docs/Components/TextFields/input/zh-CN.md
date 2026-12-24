---
title: "输入框 (Input)"
summary: "单行文本输入控件，支持 Outline/Ghost 外观、三种尺寸预设、校验危险环以及 Leading/Trailing 前后缀插槽。"
---

<Demo name="Playground" />

## 何时使用

`Input` 是用于在表单、工具栏与设置面板中采集简短单行自由文本的标准控件。它在原生 `AwAUI.UI.Input` 外包裹了基于 `Cva<FieldVariant, ControlSize>` 的外壳，支持透传 `Rest` 属性，并与[表单与表单项 (Form & FormItem)](/arc/form)、[表单字段 (FormField)](/arc/form-field) 及[字段与外框 (Field & FieldFrame)](/arc/field) 无缝配合提供标签、辅助说明与错误提示。

- **身份、联系与账单表单**：结合 `FormItem` 或 `FormField` 采集姓名、工作邮箱（`InputType="email"`）、公司名称或账单地址。
- **管理与开发者控制台设置**：采集项目标识、Webhook URL 或 API 密钥名称，通过 `Leading` 放置图标或前缀、通过 `Trailing` 放置快捷键徽章或操作按钮。
- **需要复制的只读标识符**：以 `ReadOnly="true"` 展示工作区 ID 或租户密钥，允许用户聚焦、选中并复制，但禁止修改内容。
- **表格或卡片内的无框行内输入**：设置 `Variant="FieldVariant.Ghost"`，使输入框融入背景直到悬停或聚焦才显露边框。

## 何时不用

- **多行备注、评论或长描述**：请使用[多行文本框 (Textarea)](/arc/textarea)，支持文本换行、`Rows` 高度控制与内置字数统计。
- **密码或密钥输入**：请使用带显示/隐藏切换按钮的[密码框 (PasswordField)](/arc/password-field)，在设置新密码时可搭配[密码强度 (PasswordStrength)](/arc/password-strength)。
- **带清空按钮或结果弹层的搜索场景**：原位筛选列表请用[搜索框 (SearchField)](/arc/search-field)，需要自定义非抢焦弹出面板请用[搜索弹出框 (SearchBox)](/arc/search-box)，紧凑顶栏请用[展开式搜索 (ExpandingSearch)](/arc/expanding-search)。
- **需要解析与格式化的数值、金额或电话**：请使用[数字输入框 (NumberField)](/arc/number-field)、[拖拽调值输入框 (ScrubInput)](/arc/scrub-input)、[金额输入框 (MoneyInput)](/arc/money-input) 或[电话输入框 (PhoneInput)](/arc/phone-input)。
- **从固定选项列表中选择**：请使用[选择器 (Select)](/arc/select) 或[组合框 (Combobox)](/arc/combobox)；原位重命名标题请使用[原位编辑 (InlineEdit)](/arc/inline-edit)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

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

<FormItem Label="工作邮箱" For="work-email" Required="true" Error="@_emailError.Value">
    <Input Id="work-email"
           InputType="email"
           Placeholder="you@company.com"
           Value="@_email.Value"
           Invalid="@(!string.IsNullOrEmpty(_emailError.Value))"
           ValueChanged="v => { _email.Value = v; _emailError.Value = null; }" />
</FormItem>

@code {
    readonly State<string> _email = new("");
    readonly State<string?> _emailError = new((string?)null);
}
```

### C# 代码用法

```csharp
using AwA.Arc;
using AwAUI.UI;

var email = new State<string>("");

new Input
{
    Value = email.Value,
    ValueChanged = v => email.Value = v,
    Placeholder = "you@company.com",
    InputType = "email",
    Leading = new AwAUI.UI.Svg(ArcIcons.Mail) { Class = "size-4 text-muted" },
    Trailing = new Kbd { Text = "@" },
};
```

### 尺寸预设

`ControlSize` 提供三种高度、内边距与字号比例：`Small`（36 px，`--arc-control-sm`）、`Medium`（44 px，`--arc-control-md`，默认）与 `Large`（50 px，`--arc-control-lg`）。

<Demo name="Sizes" />

### 变体与插槽

可选 `FieldVariant.Outline`（带边框的 `bg-surface` 外壳，默认）或 `FieldVariant.Ghost`（透明无框，悬停呈现 `bg-surface-muted`、聚焦显现边框）。通过 `Leading` 与 `Trailing` 可嵌入图标、单位文案、`Kbd` 徽章或图标按钮；点击外框任意位置（`<button>` 子元素除外）都会自动聚焦内部输入框。

<Demo name="Variants & Slots" />

### 校验与状态

结合 `Invalid="true"` 与 `FormItem` 或 `FormField` 可展示 `--arc-danger` 边框并设置 `aria-invalid="true"`。使用 `ReadOnly="true"` 允许复制但禁止编辑，使用 `Disabled="true"` 降低透明度（`opacity-50`）并阻止指针与键盘交互。

<Demo name="Validation & States" />

## 结构与状态

### 结构组成

1. **外层外壳**（`data-slot="arc-input"`）：渲染为 `div`，携带 `data-variant`（`"outline"` 或 `"ghost"`）、`data-size`（`"sm"` / `"md"` / `"lg"`），以及按状态附加的 `data-invalid` / `data-disabled`。
2. **前置插槽**（`data-slot="arc-input-leading"`）：位于输入框前方的不收缩弹性容器（`text-secondary`）。
3. **内部输入框**（`data-slot="arc-input-control"`）：占满剩余宽度的无边框 `AwAUI.UI.Input`（`flex-1 min-w-0`），接收 `Id`、`InputType`、`Placeholder`、`Value`、`Disabled`、`ReadOnly`、`Ref`、`Rest` 属性，以及 `Invalid` 为 `true` 时的 `aria-invalid="true"`。
4. **后置插槽**（`data-slot="arc-input-trailing"`）：位于输入框后方的不收缩弹性容器（`text-secondary`）。

### 最佳实践

- 始终通过[表单与表单项 (Form & FormItem)](/arc/form)、[表单字段 (FormField)](/arc/form-field) 或[字段与外框 (Field & FieldFrame)](/arc/field) 提供可见 `<label>`；若紧凑布局无可见标签，请通过 `Rest` 传入 `aria-label`。
- 在用户开始修改字段时即于 `ValueChanged` 中清除 `Invalid`，不要在聚焦时过早清除错误提示。
- 保持 `Leading` 与 `Trailing` 内容精简，确保窄屏下仍有充足的文本编辑空间。

### 组合与通用属性

`Class` 会合并到外层 `arc-input` 容器，`Ref` 转发至内部 `AwAUI.UI.Input` 元素（因此调用 `.Current?.Focus()` 可直接聚焦输入控件），`Rest` 会将未匹配属性合并到内部输入框元素上。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-sm`, `--arc-control-md`, `--arc-control-lg`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## 动效

- 在静止、悬停、`focus-within` 与无效状态间平滑过渡 `border-color`、`background-color` 与 `box-shadow`，保持尺寸稳定不推挤周围元素。

## 无障碍与键盘

- 当 `Invalid="true"` 时，自动在内部 `<input>` 上设置 `aria-invalid="true"`。
- 点击外框容器（包括 `Leading` / `Trailing` 留白区域，排除 `<button>` 子元素）时会自动将焦点移入内部输入框。
- `ReadOnly="true"` 保留在 `Tab` 焦点顺序中并支持选中与复制；`Disabled="true"` 禁用指针事件并退出交互。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 移入或移出输入框（`Disabled="true"` 时跳过）。 |
| `Enter` | 触发 `OnSubmit`（或在 `<Form>` 内提交表单）。 |
| 文本编辑与剪贴板快捷键 | 原生文本选区、光标导航、撤销/重做及复制粘贴快捷键。 |

## API 参考

`Input` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | 禁用内部输入框、降低透明度（`opacity-50`）并阻止指针交互。 |
| `Id` | `string?` | `null` | 赋予内部 `<input>` 的元素 ID（用于 `<label for="...">` 关联）。 |
| `InputType` | `string?` | `null` | 原生输入类型（如 `"text"`、`"email"`、`"url"`、`"search"`）。 |
| `Invalid` | `bool` | `false` | 应用危险色边框（`border-danger`）并设置 `aria-invalid="true"`。 |
| `Placeholder` | `string?` | `null` | 值为空时显示的弱化提示文本。 |
| `ReadOnly` | `bool` | `false` | 允许聚焦、选中与复制，但禁止修改内容。 |
| `Size` | `ControlSize` | `Medium` | 控件高度与字号预设（`Small`、`Medium` 或 `Large`）。 |
| `Value` | `string?` | `null` | 当前输入的文本值。 |
| `Variant` | `FieldVariant` | `Outline` | 外观变体（`Outline` 描边或 `Ghost` 无框）。 |
| `Leading` | `Node?` | `null` | 渲染在输入框前方的插槽节点。 |
| `Trailing` | `Node?` | `null` | 渲染在输入框后方的插槽节点。 |
| `OnChange` | `Action<InputEvent>?` | `null` | 提交值变更时触发的原生 change 回调。 |
| `OnInput` | `Action<InputEvent>?` | `null` | 每次输入编辑时触发的原生 input 回调。 |
| `OnSubmit` | `Action<SubmitEvent>?` | `null` | 用户提交当前输入时触发的回调。 |
| `ValueChanged` | `Action<string>?` | `null` | 在每次 `OnInput` 时直接传回最新字符串 `e.Value` 的便捷回调。 |
| `Class` | `string?` | `null` | 合并到外层包装容器的附加 Tailwind/Arc 样式类。 |
| `Ref` | `Ref<Element>?` | `null` | 转发至内部 `AwAUI.UI.Input` 元素的引用对象。 |
| `Rest` | `AttributeDictionary?` | `null` | 合并到内部 `AwAUI.UI.Input` 元素的未匹配属性字典。 |

## 配套类型

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸，36 px 高度（`--arc-control-sm`）与 13 px 字体。 |
| `Medium` | `1` | 默认尺寸，44 px 高度（`--arc-control-md`）与 14 px 字体。 |
| `Large` | `2` | 醒目尺寸，50 px 高度（`--arc-control-lg`）与 15 px 字体。 |

### `FieldVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Outline` | `0` | 带边框的 `bg-surface` 输入外壳，悬停与聚焦时加深边框。 |
| `Ghost` | `1` | 透明无框外观，悬停显示柔和底色，聚焦显现边框。 |

## 相关组件

- [字段与外框 (Field & FieldFrame)](/arc/field)：带 `Top`/`Left` 标签布局与 `Prefix`/`Suffix` 插槽的底层布局组件。
- [表单字段 (FormField)](/arc/form-field)：带预留不跳动校验行、`Success` 态与实时软字数统计的单字段包装器。
- [多行文本框 (Textarea)](/arc/textarea)：支持行数设置、最大长度截断与字数统计的多行编辑器。
- [密码框 (PasswordField)](/arc/password-field)：基于 `Input` 构建、带眼睛显隐切换的密码输入框。
- [搜索框 (SearchField)](/arc/search-field)：基于 `Input` 构建、带放大镜、快捷键徽章与清空按钮的搜索输入框。

## 源码

- `src/AwA.Arc.Primitives/TextFields/Input.cs`
- NuGet 包：`AwAUI.Arc`

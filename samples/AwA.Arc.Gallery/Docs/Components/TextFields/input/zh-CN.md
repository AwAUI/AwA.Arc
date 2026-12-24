---
title: "输入框"
summary: "单行文本输入控件，支持 Outline/Ghost 外观、三种尺寸、校验提示环与前后缀插槽。"
---

<Demo name="Playground" />

## 何时使用

`Input` 用于在表单、工具栏或弹窗中采集单行文本（如名称、邮箱、域名、备注标题）。

- **结构化业务表单**：配合 `FormField` 或 `Field` 展示标签、必填标识与校验错误。
- **表头快捷筛选**：使用 `Small` 尺寸嵌入列表或卡片顶部。
- **无框行内设置**：使用 `Ghost` 外观融入现有行布局，仅在悬停/聚焦时显露边框。

## 何时不用

- **多行长文本输入**：使用 [Textarea](/arc/textarea)。
- **密码或密钥输入（需要显隐切换）**：使用 [Password field](/arc/password-field)。
- **带放大镜、快捷键徽章和清空按钮的搜索框**：使用 [Search field](/arc/search-field)。
- **数值步进输入**：使用 [Number field](/arc/number-field)。

## 用法

```bash
dotnet add package AwAUI.Arc
```

```xml
@using AwA.Arc

<Input Placeholder="you@company.com" Value="@_email.Value" ValueChanged="@(v => _email.Value = v)" />
```

## 无障碍与键盘

- 通过 `Field` / `FormField` 或 `aria-label` 提供清晰可访问标签。
- 校验失败时请通过语义化危险色环与关联错误文本明确说明原因。
- `Tab` / `Shift+Tab` 进出焦点，`Disabled` 时跳过 Tab 顺序。

## API 参考

Public properties and callbacks on `Input`:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | Disables interaction and dims opacity. |
| `Id` | `string?` | `null` | Stable identifier used by the component or host application. |
| `InputType` | `string?` | `null` | Text value controlling the component's input type content. |
| `Invalid` | `bool` | `false` | Applies danger border/focus ring and aria-invalid='true'. |
| `Placeholder` | `string?` | `null` | Muted hint text displayed when empty. |
| `ReadOnly` | `bool` | `false` | Allows focus and copying while preventing edits. |
| `Size` | `ControlSize` | `Medium` | Control height and padding: Small, Medium, or Large. |
| `Value` | `string?` | `null` | Current text value of the input. |
| `Variant` | `FieldVariant` | `Outline` | Outline bordered chrome or borderless Ghost chrome. |
| `Leading` | `Node?` | `null` | Content slot for leading. |
| `Trailing` | `Node?` | `null` | Content slot for trailing. |
| `OnChange` | `Action<InputEvent>?` | `null` | Invoked when the change event occurs; inspect the delegate signature for its event payload. |
| `OnInput` | `Action<InputEvent>?` | `null` | Invoked when the input event occurs; inspect the delegate signature for its event payload. |
| `OnSubmit` | `Action<SubmitEvent>?` | `null` | Invoked when the user submits the current value. |
| `ValueChanged` | `Action<string>?` | `null` | Invoked on every input event with the latest text. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## 配套类型

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` |  |
| `Medium` | `1` |  |
| `Large` | `2` |  |

### `FieldVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Outline` | `0` |  |
| `Ghost` | `1` |  |

## 源码

- `src/AwA.Arc.Primitives/TextFields/Input.cs`
- NuGet 包：`AwAUI.Arc`

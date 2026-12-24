---
title: "选择器"
summary: "下拉弹出式单选选择器，支持 Outline/Ghost 触发器外观、选项说明与选中勾选指示。"
---

<Demo name="Playground" />

## 何时使用

`Select` 用于从一组已知、有限的选项中选择单个值（例如角色、状态、地区、排序方式）。

- **权限与角色配置**：在下拉面板中通过 `Description` 简要解释每个角色的权限差异。
- **受控枚举切换**：避免用户手动输入造成拼写误差。
- **表单设置项**：与 `Input`、`DatePicker` 等控件保持统一的 `ControlSize` 高度节奏。

## 何时不用

- **选项很多且需要实时搜索过滤**：使用 [Combobox](/arc/combobox)。
- **需要同时选择多个值**：使用 [Multi select](/arc/multi-select) 或 [Chip group](/arc/chip-group)。
- **选项仅有 2–4 个且希望一眼全部可见**：使用 [Segmented control](/arc/segmented-control) 或 [Radio group](/arc/radio-group)。
- **存在多层父子级联结构**：使用 [Tree select](/arc/tree-select) 或 [Cascader](/arc/cascader)。

## 用法

```bash
dotnet add package AwAUI.Arc
```

```xml
@using AwA.Arc

<Select Placeholder="选择角色" Options="@_roles" Value="@_role.Value" ValueChanged="@(v => _role.Value = v)" />
```

## 无障碍与键盘

- 支持键盘打开面板、上下键切换高亮项、`Enter` / `Space` 确认、`Escape` 关闭。
- 与触发器保持正确的焦点返回与禁用态语义。

## API 参考

Public properties and callbacks on `Select`:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | Initial selected value when uncontrolled. |
| `Disabled` | `bool` | `false` | Disables opening the dropdown and dims the trigger. |
| `Placeholder` | `string?` | `"Select an option..."` | Muted trigger hint shown when no option is selected. |
| `Size` | `ControlSize` | `Medium` | Trigger height and typography scale. |
| `Value` | `string?` | `null` | Controlled selected option value. |
| `Variant` | `FieldVariant` | `Outline` | Trigger chrome: Outline or Ghost. |
| `Options` | `IReadOnlyList<SelectOption>` | `[]` | Option records with Value, Label, Description, Icon, and IsEnabled. |
| `ValueChanged` | `Action<string>?` | `null` | Callback fired when the user picks an option. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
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

### `SelectOption` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Primary value carried by the model. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## 源码

- `src/AwA.Arc.Primitives/Selects/Select.cs`
- NuGet 包：`AwAUI.Arc`

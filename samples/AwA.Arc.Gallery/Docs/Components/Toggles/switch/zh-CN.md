---
title: "开关"
summary: "Arc 42x24 / 34x20 胶囊开关，具备弹簧滑块位移动效与按压拉伸反馈。"
---

<Demo name="Playground" />

## 何时使用

`Switch` 表示立即生效的二元开/关状态（例如开启通知、启用自动同步、切换公开访问）。

- **设置页即时生效项**：无需额外点击“保存”按钮，拨动后立即应用变更。
- **功能开关与权限控制**：状态清晰直观，适合与标题和辅助说明行并列排布。

## 何时不用

- **需要配合表单底部“保存/提交”才生效的勾选项**：使用 [Checkbox](/arc/checkbox)。
- **存在半选（Indeterminate）态**：使用 [Checkbox](/arc/checkbox)。
- **在两个有文案的名称之间切换（如“月付/年付”）**：使用 [Segmented control](/arc/segmented-control) 或 [Billing toggle](/arc/billing-toggle)。

## 用法

```bash
dotnet add package AwAUI.Arc
```

```xml
@using AwA.Arc

<Switch Checked="@_enabled.Value" CheckedChanged="@(v => _enabled.Value = v)" />
```

## 动效与无障碍

- 滑块采用 `ArcSpring` 阻尼弹簧滑动，并在按压时轻微拉伸；在 `Reduced` / `Off` 动效等级下自动减弱或瞬时切换。
- 支持 `Space` / `Enter` 切换状态，请为开关配备清晰标签说明当前控制的设置项。

## API 参考

Public properties and callbacks on `Switch`:

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Checked` | `bool?` | `null` | Controlled checked state; omit for uncontrolled behavior. |
| `DefaultChecked` | `bool` | `false` | Initial state when uncontrolled. |
| `Disabled` | `bool` | `false` | Prevents toggling and dims the control. |
| `Id` | `string?` | `null` | Stable identifier used by the component or host application. |
| `Label` | `string?` | `null` | Optional interactive label placed next to the switch. |
| `CheckedChanged` | `Action<bool>?` | `null` | Callback fired whenever the switch toggles. |
| `OnCheckedChange` | `Action<bool>?` | `null` | Alias callback composed with CheckedChanged. |
| `OnClick` | `Action<PointerEvent>?` | `null` | Invoked when the user activates the control. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Ref` | `Ref<Element>?` | `null` | Element reference used to measure, focus, or otherwise access the rendered root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## 源码

- `src/AwA.Arc.Primitives/Toggles/Switch.cs`
- NuGet 包：`AwAUI.Arc`

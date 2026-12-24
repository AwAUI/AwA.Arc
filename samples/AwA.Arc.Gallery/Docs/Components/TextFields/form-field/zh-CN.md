---
title: "表单字段 (FormField)"
summary: "为任意控件包装标签、必填/可选标识、预留不跳动消息行、软上限字数统计以及自动 ARIA 属性绑定。"
---

<Demo name="Workspace name" />

## 何时使用

`FormField` 为单个输入框、多行文本框、选择器或自定义控件提供 `<label>`、柔和的 `Required` 或 `Optional` 标识、用于 `Hint` / `Success` / `Error` 切换的预留底部消息行，以及可选的 `MaxLength` 计数。由于消息行始终保留 `min-h-5` 高度，提示、成功与错误之间切换时不会推挤下方表单，折行消息也会通过 `ArcSpring.Smooth` 平滑展开。

- **需要实时反馈或格式校验的单字段**：在不引起页面垂直跳动的情况下，将中性 `Hint` 平滑切换为绿色 `Success` 确认（如 `"Name looks good."`）或红色 `Error` 警告。
- **简介、描述与工作区名称的软字数限制**：借助 `AnimatedCounter` 滚动数字（如 `42/160`），在用户超出 `MaxLength` 时将计数与边框转为 `text-danger` 并设置 `aria-invalid="true"`，同时不强行截断已输入或粘贴的文字。
- **为自定义或嵌套控件自动注入无障碍属性**：传入原生 `AwAUI.UI.Input`/`TextArea` 可自动应用 Arc 边框样式；传入 `Select` 等 Arc 控件会自动将 `aria-describedby` / `aria-invalid` / `aria-required` 同步到内部控件元素；使用 `ControlBuilder`（或 `TryUse<FormFieldControlProps>`）则可将属性精确传递至嵌套输入组。

## 何时不用

- **需要统一拦截多个字段提交与 `Enter` 行为的完整表单**：请使用[表单与表单项 (Form & FormItem)](/arc/form)。
- **需要左对齐标签列或 `Prefix`/`Suffix` 外壳插槽**：请使用[字段与外框 (Field & FieldFrame)](/arc/field)。
- **需要硬性截断 `MaxLength` 与 `Rows` 行高的多行编辑器**：请使用[多行文本框 (Textarea)](/arc/textarea)，或在需要软上限提醒时将原生 `TextArea` 放入 `FormField` 中。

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
@using UIInput = AwAUI.UI.Input

<FormField Label="工作区名称"
           Required="true"
           MaxLength="24"
           Count="@_name.Value.Length"
           Hint="请使用 3 到 24 个字符。"
           Error="@(_name.Value.Length is 1 or 2 ? "名称过短。" : null)"
           Success="@(_name.Value.Length is >= 3 and <= 24 ? "名称可用。" : null)"
           Class="w-full max-w-sm">
    <UIInput Placeholder="Northwind"
             Value="@_name.Value"
             OnInput="e => _name.Value = e.Value" />
</FormField>

@code {
    readonly State<string> _name = new("");
}
```

### C# 代码用法

```csharp
using AwA.Arc;
using AwAUI.UI;

var name = new State<string>("");

new FormField
{
    Class = "w-full max-w-sm",
    Label = "工作区名称",
    Required = true,
    MaxLength = 24,
    Count = name.Value.Length,
    Hint = "请使用 3 到 24 个字符。",
    Error = name.Value.Length is 1 or 2 ? "名称过短。" : null,
    Success = name.Value.Length is >= 3 and <= 24 ? "名称可用。" : null,
    Child = new AwAUI.UI.Input
    {
        Placeholder = "Northwind",
        Value = name.Value,
        OnInput = e => name.Value = e.Value,
    },
};
```

### 使用 `ControlBuilder` 包装嵌套控件

当可聚焦控件位于额外包装容器内（例如带前置图标或按钮的输入组）时，可使用 `ControlBuilder` 并调用 `props.ApplyTo(...)` 将 `Id`、`aria-describedby`、`aria-invalid`、`aria-required` 与 `Disabled` 直接绑定到目标元素：

```csharp
new FormField
{
    Label = "Webhook 地址",
    Hint = "必须以 https:// 开头",
    ControlBuilder = props => new Div
    {
        Class = "flex items-center gap-2",
        Children =
        [
            props.ApplyTo(new AwAUI.UI.Input
            {
                Class = "h-[var(--arc-control-md)] flex-1 rounded-control border border-border-strong bg-surface px-3.5 text-sm",
                Placeholder = "https://api.example.com/hook",
            }),
        ],
    },
};
```

## 结构与状态

### 结构组成

1. **标签行**（`data-slot="arc-form-field-label"`）：`<label for="{controlId}">` 渲染 `Label` 或 `LabelNode`。设置 `Required="true"` 时附带 `"Required"` 标识（标记为 `aria-hidden="true"`，由 `aria-required` 负责播报）；设置 `Optional="true"` 时附带可被朗读的 `"Optional"` 标识。
2. **控件插槽**（`data-slot="arc-form-field-control"`）：渲染 `ControlBuilder(controlProps)`、`Child` 或 `Children`。原生 `AwAUI.UI.Input` 与 `TextArea` 会自动套用 Arc 外观；自定义组件会在其内部控件元素上同步 ARIA 属性，并在边框宿主上更新 `--arc-danger`。
3. **预留消息行**（`data-slot="arc-form-field-message-line"`、`aria-live="polite"`、`aria-atomic="true"`）：按优先级依次渲染 `Error`/`ErrorNode`（最高优先级，带 `CircleAlert` 图标与 `text-danger`）、`Success`/`SuccessNode`（带 `CircleCheck` 图标与 `text-success`）或 `Hint`/`HintNode`（`text-secondary`）。
4. **实时字数统计**（`data-slot="arc-form-field-count"`）：当 `MaxLength > 0` 时显示在底部行右侧，使用等宽数字 `AnimatedCounter`，并附带仅屏幕阅读器可见的完整读数（如 `"42 of 160 characters"`，在最后 10% 内会播报剩余或超出字数）。

### 交互状态

- **软字数溢出**：当 `Count`（或自动观测的输入长度）超过 `MaxLength` 时，设置 `aria-invalid="true"`、`data-invalid="true"` 与 `data-over-limit="true"`，但不会截断输入内容。
- **禁用状态**（`Disabled`）：弱化标签颜色，通过 `ApplyTo` 禁用原生输入框/按钮，并为自定义控件插槽添加 `inert` 与 `pointer-events-none opacity-60`。
- **显示优先级**：`Error` / `ErrorNode` 始终覆盖 `Success` / `SuccessNode`，后者覆盖 `Hint` / `HintNode`。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`

## 动效

- `FormFieldMessageLine` 始终预留至少一行的高度（`min-h-5`），确保在提示、成功与错误间切换时不会推挤下方元素。
- 在 `ArcMotionLevel.Full` 下，新消息从下方 4 px 淡入并去模糊（`animate-arc-blur-swap`），旧消息向下 3 px 并在 120 ms 内淡出；多行换行高度由 `ArcSpring.Smooth` 展开，`AnimatedCounter` 数字通过 `ArcSpring.Snappy` 滚动。
- 在 `ArcMotionLevel.Reduced` 下退化为无位移、无模糊的交叉淡入并即时调整高度；在 `ArcMotionLevel.Off` 下立即切换。可通过 `MotionLevelOverride` 按实例覆盖全局动效等级。

## 无障碍与键盘

- 自动关联 `id`、`for`、`aria-describedby`（合并消息行与计数元素 ID）、`aria-invalid` 与 `aria-required`（刻意不添加原生 `required` 属性，避免弹出浏览器默认校验气泡）。
- `Required` 旁的视觉 `"Required"` 文本标记为 `aria-hidden="true"` 以避免与 `aria-required="true"` 重复播报；而 `Optional` 作为标签文本的一部分保留可读性。
- 点击标签会聚焦目标控件，并在目标为带 `aria-haspopup` 的触发器（如 `Select`）时派发点击以展开菜单。
- 消息容器设置了 `aria-live="polite"` 与 `aria-atomic="true"`，校验或成功反馈会在不抢占焦点的前提下被播报。

## API 参考

`FormField` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Count` | `int?` | `null` | 手动覆盖自定义控件的当前字符长度（默认自动观测输入值）。 |
| `Disabled` | `bool` | `false` | 禁用控件（对自定义子控件设置 `inert`）并弱化标签颜色。 |
| `Error` | `string?` | `null` | 校验错误文案；非空时标记 `aria-invalid="true"` 并切换为危险色边框。 |
| `Hint` | `string?` | `null` | 无错误与成功消息时显示的辅助说明文字。 |
| `Id` | `string?` | `null` | 控件 ID；若子控件自带 ID 则优先沿用，否则自动生成。 |
| `Label` | `string?` | `null` | 通过 `for` 与控件关联的可见标签文本。 |
| `MaxLength` | `int?` | `null` | 开启实时字符计数并在超出时标记无效（不截断输入）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖（默认使用 `ArcThemeManager.MotionLevel`）。 |
| `Optional` | `bool` | `false` | 在标签旁显示柔和的 `"Optional"` 标识，并作为标签的一部分被朗读。 |
| `Required` | `bool` | `false` | 为控件添加 `aria-required="true"`，并在标签旁显示 `"Required"` 标识。 |
| `Success` | `string?` | `null` | 带对勾图标的积极确认文案；存在错误时自动隐藏。 |
| `Child` | `Node?` | `null` | 与标签及消息行关联的单个子控件。 |
| `ErrorNode` | `Node?` | `null` | 自定义错误节点（设置后即视为存在错误）。 |
| `HintNode` | `Node?` | `null` | 自定义提示节点。 |
| `LabelNode` | `Node?` | `null` | 非纯文本标签时的自定义标签节点。 |
| `SuccessNode` | `Node?` | `null` | 自定义成功节点。 |
| `ControlBuilder` | `Func<FormFieldControlProps, Node>?` | `null` | 渲染回调，接收 `FormFieldControlProps` 以便手动绑定到嵌套控件。 |
| `Children` | `NodeList?` | `null` | 标记风格的 `Child` 替代方案，通常应仅包含一个控件。 |
| `Class` | `string?` | `null` | 合并到外层容器上的附加 Tailwind 类。 |
| `Style` | `string?` | `null` | 应用于外层容器的内联 CSS 样式。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至外层容器的未匹配属性字典。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 启用完整弹簧物理、消息模糊切换与滚动数字计数。 |
| `Reduced` | `1` | 减弱动效：无位移、无模糊的快速淡入淡出，高度即时切换。 |
| `Off` | `2` | 禁用所有动画，状态立即更新。 |

### `FormFieldControlProps` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 解析后的控件 ID，可直接赋予目标元素或通过 `ApplyTo<T>` 应用。 |
| `AriaDescribedBy` | `string?` | `null` | 当前激活的消息行与计数元素的空格分隔 ID 列表。 |
| `AriaInvalid` | `bool` | `false` | 当存在 `Error` / `ErrorNode` 或超出 `MaxLength` 时为 `true`。 |
| `AriaRequired` | `bool` | `false` | 当启用 `Required` 时为 `true`。 |
| `Disabled` | `bool` | `false` | 当字段被禁用时为 `true`。 |

## 相关组件

- [字段与外框 (Field & FieldFrame)](/arc/field)：提供 `Top`/`Left` 标签布局与 `Prefix`/`Suffix` 外壳插槽。
- [表单与表单项 (Form & FormItem)](/arc/form)：提供表单级提交拦截（`Form`）与表单项分组（`FormItem`）。
- [输入框 (Input)](/arc/input)：支持 `Outline`/`Ghost` 变体与 `Leading`/`Trailing` 插槽的独立单行输入框。
- [多行文本框 (Textarea)](/arc/textarea)：支持硬性 `MaxLength` 截断与 `ShowCount` 的多行编辑器。

## 源码

- `src/AwA.Arc.Primitives/Forms/FormField.cs`
- NuGet 包：`AwAUI.Arc`

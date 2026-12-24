---
title: "字段与外框 (Field & FieldFrame)"
summary: "Arc 共享字段布局与 FieldFrame 输入外壳，支持上下/左右标签排布、前后缀插槽与校验提示行。"
---

<Demo name="Playground" />

## 何时使用

`Field` 与 `FieldFrame` 是 Arc 文本输入框、特殊输入框、选择器及下拉触发器共用的底层结构。`Field` 负责组织无障碍标签、必填星号、编辑区插槽、辅助说明和错误提示行；`FieldFrame` 则提供 1 px Arc 边框外壳（`Outline` 或 `Ghost`）、尺寸预设、`Prefix`/`Suffix` 前后缀插槽，以及悬停/聚焦/无效/禁用/只读等一致的视觉状态。

- **带前后缀的自定义复合输入**：当需要在原生 `AwAUI.UI.Input` 两侧放置协议前缀（如 `https://`）、域名后缀（如 `.awaui.dev`）或货币徽章时，将 `FieldFrame` 嵌套在 `Field` 中即可获得与 `Input` 完全一致的外观。
- **紧凑检查器与横排设置表单**：将 `LabelPlacement` 设为 `FieldLabelPlacement.Left` 并指定统一的 `LabelWidth`，即可让标签对齐于左侧固定列，而说明与错误行仍紧贴编辑区下方。
- **为自定义选择器或触发器提供无障碍包装**：使用 `Field` 包裹自定义控件后，点击 `<label>` 会自动调用 `FocusFirstEditor()` 聚焦第一个可用编辑控件，非空 `ErrorMessage` 也会自动渲染 `role="alert"` 提示行。

## 何时不用

- **无需自定义外框组合的常规单行文本输入**：请直接使用[输入框 (Input)](/arc/input)，它已内置 `FieldVariant` 外观、尺寸刻度与 `Leading`/`Trailing` 插槽。
- **需要预留不跳动消息行、`Success` 成功态或实时 `MaxLength` 字符计数的单个字段**：请使用[表单字段 (FormField)](/arc/form-field)。
- **需要统一拦截 `Enter` 与提交事件的多字段表单**：请使用[表单与表单项 (Form & FormItem)](/arc/form)。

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

<Field Label="工作区标识"
       For="workspace-slug"
       Description="将用于团队的公开访问地址。"
       Required="true">
    <FieldFrame Size="ControlSize.Medium" Variant="FieldVariant.Outline">
        <Prefix>
            <span class="text-xs text-muted">https://</span>
        </Prefix>
        <UIInput Id="workspace-slug"
                 Placeholder="studio-core"
                 Class="h-full w-full border-0 bg-transparent text-sm text-foreground outline-none" />
        <Suffix>
            <span class="text-xs text-muted">.awaui.dev</span>
        </Suffix>
    </FieldFrame>
</Field>
```

### C# 代码用法

```csharp
using AwA.Arc;
using AwAUI.UI;

new Field
{
    Label = "工作区标识",
    For = "workspace-slug",
    Required = true,
    Description = "将用于团队的公开访问地址。",
    Children =
    [
        new FieldFrame
        {
            Prefix = new Span("https://") { Class = "text-xs text-muted" },
            Suffix = new Span(".awaui.dev") { Class = "text-xs text-muted" },
            Children =
            [
                new AwAUI.UI.Input
                {
                    Id = "workspace-slug",
                    Placeholder = "studio-core",
                    Class = "h-full w-full border-0 bg-transparent text-sm text-foreground outline-none",
                },
            ],
        },
    ],
};
```

### 水平标签对齐

将 `LabelPlacement` 设为 `FieldLabelPlacement.Left` 并统一设置 `LabelWidth`（像素），即可构建紧凑的参数检查器或设置行。标签以 `pt-2.5` 与编辑区首行对齐，而 `Description` 与 `ErrorMessage` 则保持在右侧编辑区列下方。

<Demo name="Horizontal label alignment" />

### FieldFrame 变体、尺寸与状态

`FieldFrame` 支持 `Outline` 与 `Ghost` 两种变体、`Small`（36 px）/ `Medium`（44 px）/ `Large`（50 px）三种最小高度，以及 `ReadOnly`、`Invalid`、`FocusActive` 和 `Disabled` 状态样式。

<Demo name="FieldFrame variants, sizes & states" />

## 结构与状态

### 结构组成

1. **标签**（`data-slot="arc-field-label"`）：`<label>` 字号随 `Size` 变化（`Small` 为 12 px、`Medium` 为 13 px、`Large` 为 15 px）。当 `LabelVisible="false"` 时应用 `sr-only`，视觉隐藏但对屏幕阅读器保持可读。点击标签会触发 `FocusFirstEditor()`，自动聚焦内部第一个未禁用的 `<input>`、`<textarea>` 或 `<button>`。
2. **必填标识**：当 `Required` 与 `LabelVisible` 均为 `true` 时，渲染带 `aria-hidden="true"` 的红色 `*` 号。
3. **编辑区列**（`data-slot="arc-field-content"`）：纵向容纳 `Field.Children`、说明行与错误行。
4. **辅助说明**（`data-slot="arc-field-description"`）：编辑区下方 `text-xs text-secondary` 提示文字。
5. **错误行**（`data-slot="arc-field-error"`、`role="alert"`）：以 `text-xs font-medium text-danger` 展示 `CircleAlert` 图标与 `ErrorMessage`；只要 `ErrorMessage` 非空，`Field` 自动进入无效态（`data-invalid="true"`）。
6. **FieldFrame 外壳**（`data-slot="arc-field-frame"`）：提供 `Outline`（`border-border-strong bg-surface`）或 `Ghost`（`border-transparent bg-transparent`）外观，内部划分 `arc-field-frame-prefix`、`arc-field-frame-content` 和 `arc-field-frame-suffix` 三个插槽。

### 最佳实践

- 为 `Field.For` 与内部输入控件的 `Id` 赋予相同值，使原生标签关联与点击回退聚焦协同工作。
- 在构建弹层触发器（如 `SearchBox` 或 `Select`）时，可在弹层开启期间将 `FieldFrame.FocusActive` 设为 `true`，保持激活态边框高亮。
- 让 `Prefix` 与 `Suffix` 保持弱化对比度（`text-secondary` 或 `text-muted`），确保用户输入的主内容视觉上最突出。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-sm`, `--arc-control-md`, `--arc-control-lg`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## 动效

- `FieldFrame` 在静止、悬停、聚焦和无效状态之间平滑过渡 `border-color`、`background-color` 与 `box-shadow`。
- `Field` 的说明行与 `role="alert"` 错误行在静态条件下直接渲染，无额外位移抖动。

## 无障碍与键盘

- 将 `LabelVisible` 设为 `false` 时，`<label>` 仍以 `sr-only` 保留在 DOM 中，屏幕阅读器可正常读取字段名称。
- 装饰性必填 `*` 标记带有 `aria-hidden="true"`；必要时请在内部输入控件上同步设置 `aria-required="true"` 或 `aria-invalid="true"`。
- 错误行带有 `role="alert"`，校验失败消息在渲染时会立即被辅助技术播报。
- 点击标签会执行 `FocusFirstEditor()`，将焦点移至字段内第一个可用的 `<input>`、`<textarea>` 或 `<button>`。

## API 参考

`Field` 公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Description` | `string?` | `null` | 显示在编辑区下方的辅助说明文字。 |
| `ErrorMessage` | `string?` | `null` | 显示在编辑区下方的错误文案；非空时隐含 `Invalid = true`。 |
| `For` | `string?` | `null` | 关联至 `<label for="...">` 的目标输入控件 `Id`。 |
| `Invalid` | `bool` | `false` | 即使 `ErrorMessage` 为空也强制将字段标记为无效态（`data-invalid="true"`、危险色标签）。 |
| `Label` | `string?` | `null` | 字段的可见标签及无障碍名称。 |
| `LabelPlacement` | `FieldLabelPlacement` | `Top` | 标签相对于编辑区的位置（`Top` 或 `Left`）。 |
| `LabelVisible` | `bool` | `true` | 为 `false` 时通过 `sr-only` 在视觉上隐藏标签，但仍保留无障碍语义。 |
| `LabelWidth` | `double?` | `null` | 当 `LabelPlacement` 为 `Left` 时，指定左侧标签列的固定宽度（像素）。 |
| `Required` | `bool` | `false` | 在可见标签旁显示装饰性 `*` 必填标识。 |
| `Size` | `ControlSize` | `Medium` | 控制标签排版尺寸（`Small` 12 px、`Medium` 13 px、`Large` 15 px）。 |
| `Children` | `NodeList?` | `null` | 字段承载的编辑控件节点列表。 |
| `Class` | `string?` | `null` | 合并到字段根容器上的附加 Tailwind 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至字段根元素的未匹配属性字典。 |

`FieldFrame` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Prefix` | `Node?` | `null` | 渲染在主编辑区之前的前缀内容（如图标、货币符号、协议头）。 |
| `Suffix` | `Node?` | `null` | 渲染在主编辑区之后的后缀内容（如单位、清空按钮、下拉箭头）。 |
| `Size` | `ControlSize` | `Medium` | 控件最小高度预设（`Small` 36 px、`Medium` 44 px、`Large` 50 px）。 |
| `Variant` | `FieldVariant` | `Outline` | 外观变体（`Outline` 描边或 `Ghost` 无框）。 |
| `Invalid` | `bool` | `false` | 将外框边框高亮为 `--arc-danger` 并标记 `data-invalid="true"`。 |
| `Disabled` | `bool` | `false` | 降低透明度（`opacity-50`）并禁用指针交互。 |
| `ReadOnly` | `bool` | `false` | 标记为只读（`data-readonly="true"`）并抑制悬停边框加深效果。 |
| `FocusActive` | `bool` | `false` | 当焦点由外部弹层管理时，显式保持激活态前景色边框。 |
| `Children` | `NodeList?` | `null` | 外框内部承载的主编辑区内容。 |
| `Ref` | `Ref<Element>?` | `null` | 转发至外框容器元素的引用对象。 |
| `OnPointerDown` | `Action<PointerEvent>?` | `null` | 外框容器的指针按下事件回调。 |
| `Class` | `string?` | `null` | 合并到外框容器上的附加 Tailwind 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至外框容器元素的未匹配属性字典。 |

## 配套类型

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸，36 px 控件高度（`--arc-control-sm`）与 12 px `Field` 标签。 |
| `Medium` | `1` | 默认尺寸，44 px 控件高度（`--arc-control-md`）与 13 px `Field` 标签。 |
| `Large` | `2` | 醒目尺寸，50 px 控件高度（`--arc-control-lg`）与 15 px `Field` 标签。 |

### `FieldLabelPlacement` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Top` | `0` | 标签位于编辑区列上方（默认值）。 |
| `Left` | `1` | 标签位于编辑区左侧一列，说明与错误提示行仍显示在编辑区下方。 |

### `FieldVariant` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Outline` | `0` | 带 1 px 边框和表面背景的标准外框，悬停与聚焦时加深边框。 |
| `Ghost` | `1` | 无边框透明外观，悬停时呈现柔和背景，聚焦时显现边框。 |

## 相关组件

- [表单字段 (FormField)](/arc/form-field)：单字段包装器，提供不跳动预留消息行、自动 `aria-describedby`、`Success` 成功态与实时字数统计。
- [表单与表单项 (Form & FormItem)](/arc/form)：统一管理表单提交（`Form`）与字段分组（`FormItem`）。
- [输入框 (Input)](/arc/input)：开箱即用的单行文本框，内置 `Leading` 与 `Trailing` 插槽。
- [搜索弹出框 (SearchBox)](/arc/search-box)：基于 `FieldFrame` 构建、带不抢占焦点弹出面板的搜索框。

## 源码

- `src/AwA.Arc.Primitives/TextFields/Field.cs`
- `src/AwA.Arc.Primitives/TextFields/FieldFrame.cs`
- NuGet 包：`AwAUI.Arc`

---
title: "原位编辑 (InlineEdit)"
summary: "点击或按键激活即可在原地切换为输入框的轻量文本组件，按 Enter 或失焦提交，按 Escape 取消。"
---

<Demo name="Rename in place" />

## 何时使用

`InlineEdit` 在静止状态下以带柔和悬停胶囊底纹的按钮展示文本，点击或通过键盘激活后直接在原地切换为获得焦点的单行输入框。它非常适用于用户经常阅读、偶尔重命名的标题、名称和简短说明，无需常驻边框或弹出模态框。

- **页面顶栏中的项目与工作区标题**：以清晰的标题排版（如 `Class="font-semibold"`）展示 `"AwA.Arc Design System"`，点击后就地重命名。
- **仪表板、报表或看板列名称**：让用户直接在当前视图中修改名称，不破坏周围布局与视觉节奏。
- **信息卡片或检查器中的单字段快速修订**：在摘要面板中直接修改副标题、环境别名或显示名称，按 `Enter` 或失焦即提交，按 `Escape` 放弃修改。

## 何时不用

- **需要一起校验并统一提交的多字段表单**：请将[输入框 (Input)](/arc/input) 或[多行文本框 (Textarea)](/arc/textarea) 放入[表单与表单项 (Form & FormItem)](/arc/form) 中，让用户在提交前检查全部内容。
- **必须始终显式呈现可编辑态的字段**：搜索框、注册输入项或必填引导字段应使用[输入框 (Input)](/arc/input)，保证边框与标签始终清晰可见。
- **多行长文本或段落描述**：`InlineEdit` 面向单行截断文本与单行输入；多行笔记请使用[多行文本框 (Textarea)](/arc/textarea)。
- **从固定选项列表中选取状态或角色**：请使用[选择器 (Select)](/arc/select) 或[组合框 (Combobox)](/arc/combobox)。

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

<div class="flex flex-col gap-2 max-w-md rounded-panel border border-border bg-surface p-4">
    <InlineEdit Value="@_title.Value"
                ValueChanged="v => _title.Value = v"
                Placeholder="未命名项目"
                Class="font-semibold" />
    <InlineEdit Value="@_subtitle.Value"
                ValueChanged="v => _subtitle.Value = v"
                Placeholder="添加简短标语..." />
</div>

@code {
    readonly State<string> _title = new("AwA.Arc Design System");
    readonly State<string> _subtitle = new("OKLCH tokens + physical springs");
}
```

### C# 代码用法

```csharp
using AwA.Arc;
using AwAUI.UI;

var title = new State<string>("AwA.Arc Design System");

new InlineEdit
{
    Value = title.Value,
    ValueChanged = v => title.Value = v,
    Placeholder = "未命名项目",
    Class = "font-semibold",
};
```

## 结构与状态

### 结构组成

1. **静止触发按钮**（`data-slot="arc-inline-edit"`）：一个 `<button type="button">`，带有 `rounded-control`、`px-2.5 py-1.5` 与 `hover:bg-surface-muted`；有值时以 `text-foreground` 显示当前文本，为空时以 `text-muted` 显示 `Placeholder`，超长内容自动 `truncate` 截断。
2. **编辑提示图标**：右侧 14 px `Pencil` 铅笔图标（`size-3.5 text-muted`），静止时隐藏（`opacity-0`），悬停（`group-hover`）或键盘聚焦（`group-focus-visible`）时渐显（`opacity-100`）。
3. **行内编辑器**（`data-slot="arc-inline-edit-input"`）：激活后切换为单行 `AwAUI.UI.Input`（高度 `var(--arc-control-sm)`、最小宽度 `120px`、`border-border-strong`、`ring-2 ring-focus-ring`），预填当前草稿文本并通过 `UseEffect` 自动聚焦。

### 交互状态

- **受控 / 非受控值**（`Value` 与 `DefaultValue`）：传入 `Value` + `ValueChanged` 由外部掌控状态，或传入 `DefaultValue` 由组件自行维护。`ValueChanged` 仅在用户按 `Enter`、提交或失焦确认时触发——输入过程中的临时字符或按 `Escape` 取消均不会触发。
- **草稿隔离**：编辑期间输入内容保存在内部 `_draft` 状态中；按下 `Escape` 会标记 `_cancelled = true` 并退出编辑态，保留原已提交值且不触发 `ValueChanged`。
- **禁用状态**（`Disabled`）：阻止进入编辑模式（若正处于编辑态也会立即退出），同时禁用按钮并降低透明度（`opacity-50`）。

### 最佳实践

- 始终设置清晰的 `Placeholder`（例如 `"添加简短标语..."`），避免空值时触发区域难以察觉或点击。
- 保持 `InlineEdit` 用于简短单行文本；若静态展示文本不足以说明字段含义，可通过外层标签或上下文补充无障碍描述。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-control-sm`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## 动效

- 静止按钮在悬停时平滑过渡背景色（`transition-colors`），铅笔图标在悬停或键盘焦点显现时平滑过渡透明度（`transition-opacity`）。
- 在展示按钮与 36 px 紧凑输入框（`--arc-control-sm`）之间切换时直接即时替换，保持文字排版与行高稳定。

## 无障碍与键盘

- 静止状态渲染为原生 `<button type="button">`，键盘用户可通过 `Tab` 聚焦并按 `Enter` 或 `Space` 开始编辑。
- 进入编辑状态后通过 `_inputRef.Current?.Focus()` 自动将焦点移入内部 `<input>`。
- 设置 `Disabled="true"` 时禁用按钮交互并阻止编辑激活。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| 静止态按 `Enter` / `Space` | 进入编辑模式并自动聚焦行内输入框，加载当前值作为草稿。 |
| 编辑态按 `Enter` | 提交草稿、退出编辑模式并触发 `ValueChanged`。 |
| 编辑态按 `Escape` | 取消编辑、丢弃草稿并恢复原已提交值（不触发 `ValueChanged`）。 |
| 编辑态按 `Tab` 或失焦 | 在焦点离开输入框时提交草稿（若未按 `Escape` 取消）。 |

## API 参考

`InlineEdit` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultValue` | `string` | `""` | 非受控模式下的初始文本值。 |
| `Disabled` | `bool` | `false` | 禁用触发按钮并阻止进入编辑模式。 |
| `Placeholder` | `string?` | `"Click to edit..."` | 值为空时显示的弱化占位文本，同时作为输入框占位提示。 |
| `Value` | `string?` | `null` | 受控模式下已提交的文本值。 |
| `ValueChanged` | `Action<string>?` | `null` | 仅在通过 `Enter`、提交或失焦确认编辑时触发的回调。 |
| `Class` | `string?` | `null` | 合并到静止触发按钮与行内输入框上的附加 Tailwind/Arc 样式类。 |

## 相关组件

- [输入框 (Input)](/arc/input)：常驻边框的单行文本输入框，适用于结构化表单。
- [多行文本框 (Textarea)](/arc/textarea)：支持行数设置、最大长度限制与字数统计的多行编辑器。
- [表单字段 (FormField)](/arc/form-field)：为控件包装标签、必填/可选标识、预留校验行与实时字数统计。
- [字段与外框 (Field & FieldFrame)](/arc/field)：带 `Prefix` / `Suffix` 插槽的共享字段布局与输入外壳。

## 源码

- `src/AwA.Arc.Primitives/TextFields/InlineEdit.cs`
- NuGet 包：`AwAUI.Arc`

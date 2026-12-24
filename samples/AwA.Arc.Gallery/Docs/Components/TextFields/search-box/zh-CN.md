---
title: "搜索弹出框 (SearchBox)"
summary: "带不抢占焦点的锚定自定义弹出面板的搜索输入框，支持分组结果、内联筛选与两段式 Escape 关闭。"
---

<Demo name="Playground" />

## 何时使用

`SearchBox` 将基于 `FieldFrame` 的搜索输入框与锚定的 `Popover` 弹层（`PopupContent`）结合在一起，在弹层打开或结果刷新期间绝不抢占输入框的键盘焦点。当搜索结果需要高度自定义的界面——例如带选项卡的结果视图、工作区分组预览、内联筛选标签或自定义空状态——且用户必须能够不间断连续输入时，请选用 `SearchBox`。

- **工作区与跨实体全局搜索**：在 `PopupContent` 中展示分类预览、最近搜索与快捷提示，同时让光标始终留在输入栏内。
- **自动展开式搜索面板**：开启 `OpenOnFocus="true"` 或 `OpenOnInput="true"`，在用户聚焦或开始键入字符时自动唤起结果面板。
- **两段式 Escape 退出体验**：默认开启 `CloseOnEscape="true"`，第一次按 `Escape` 仅收起弹层而保留当前查询词，第二次按 `Escape` 再清空输入框。

## 何时不用

- **原位过滤页面上已有表格或列表**：请使用不带浮层的[搜索框 (SearchField)](/arc/search-field)。
- **需要从顶栏圆形图标展开并内置四级排序列表**：请使用内置 `Items`、`Suggestions` 与排序逻辑的[展开式搜索 (ExpandingSearch)](/arc/expanding-search)。
- **作为表单字段选取并保存特定选项值**：请使用[组合框 (Combobox)](/arc/combobox) 或[选择器 (Select)](/arc/select)。
- **通用非搜索类的锚定浮层**：请使用[弹出气泡 (Popover)](/arc/popover)。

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

<SearchBox Value="@_query.Value"
           ValueChanged="v => _query.Value = v"
           OpenOnFocus="true"
           OpenOnInput="true"
           Placeholder="搜索文件、命令或成员..."
           ShortcutHint="⌘K"
           OnSubmit="RunSearch">
    <PopupContent>
        <div class="flex flex-col gap-2">
            <span class="text-xs font-medium text-muted">匹配结果</span>
            <span class="text-sm text-foreground">当前查询：@_query.Value</span>
        </div>
    </PopupContent>
</SearchBox>

@code {
    readonly State<string> _query = new("");
    void RunSearch(string term) => Console.WriteLine(term);
}
```

### C# 代码用法

```csharp
using AwA.Arc;
using AwAUI.UI;

var query = new State<string>("");

new SearchBox
{
    Value = query.Value,
    ValueChanged = v => query.Value = v,
    Placeholder = "搜索文件、命令或成员...",
    ShortcutHint = "⌘K",
    OpenOnFocus = true,
    OpenOnInput = true,
    PopupContent = new Div
    {
        Class = "flex flex-col gap-2",
        Children =
        [
            new Text("匹配结果") { Class = "text-xs font-medium text-muted" },
        ],
    },
};
```

### 尺寸与禁用状态

通过 `ControlSize.Small`（36 px）、`ControlSize.Medium`（44 px 默认）与 `ControlSize.Large`（50 px）匹配工具栏密度；设置 `Disabled="true"` 可禁用输入并自动关闭已展开的弹出层。

<Demo name="Sizes & disabled state" />

## 结构与状态

### 结构组成

1. **锚点 `FieldFrame`**（`data-slot="arc-search-box"`）：包含前置 16 px 搜索图标、内部 `<input type="search">`（`data-slot="arc-search-box-input"`），以及尾部插槽（非空且未禁用时显示 `Clear search` 清空按钮 `data-slot="arc-search-box-clear"`，为空且配置了 `ShortcutHint` 时显示 `Kbd` 快捷键徽章）。
2. **不抢焦 `Popover` 面板**（`data-slot="arc-search-box-popup"`）：锚定在输入框下方 `6 px`（`Side.Bottom`、`Align = Start`、最小宽度随锚点自适应、`rounded-[20px]`、`shadow-floating`），通过拦截 `OnOpenAutoFocus`、`OnCloseAutoFocus` 与锚点内指针按下事件，保证键盘焦点始终停留在输入框。

### 交互状态

- **受控 / 非受控文本**（`Value` 与 `DefaultValue`）：传入 `Value` + `ValueChanged` 或使用 `DefaultValue` 自行管理输入文本。
- **受控 / 非受控弹层**（`Open` 与 `DefaultOpen`）：传入 `Open` + `OpenChanged`，或配合 `OpenOnFocus` / `OpenOnInput` 自动管理弹层开关。
- **禁用状态**（`Disabled`）：若弹层处于打开状态会自动关闭，同时隐藏清空按钮并淡化 `FieldFrame`。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-sm`, `--arc-control-md`, `--arc-control-lg`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## 动效

- 锚定弹出层通过 `animate-arc-menu-in` 与 `animate-arc-menu-out` 围绕 `--aw-popper-transform-origin` 平滑进出。
- 弹出层动画遵循 `ArcThemeManager.MotionLevel`，同时输入框的键入与焦点保持零延迟响应。

## 无障碍与键盘

- 内部 `<input>` 设置 `role="combobox"`、`aria-expanded="true"` / `"false"` 以及 `aria-haspopup="dialog"`。
- 点击尾部 `Clear search` 按钮（`aria-label="Clear search"`）会清空查询并立即将焦点交还输入框。
- 打开与关闭弹层均阻止自动转移焦点，保证屏幕阅读器与键盘用户的打字流不被中断。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Escape`（弹层打开且 `CloseOnEscape = true`） | 关闭锚定弹层，同时保留 `Value` 文本。 |
| `Escape`（弹层已关闭或 `CloseOnEscape = false`） | 清空非空查询文本。 |
| `ArrowDown`（弹层关闭且存在 `PopupContent`） | 展开锚定弹出面板。 |
| `Enter` | 携带当前查询文本触发 `OnSubmit`。 |

## API 参考

`SearchBox` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CloseOnEscape` | `bool` | `true` | 为 `true` 时，首次按 `Escape` 仅关闭弹层不清空文本，再次按 `Escape` 清空文本。 |
| `DefaultOpen` | `bool` | `false` | 非受控模式下弹出面板的初始打开状态。 |
| `DefaultValue` | `string` | `""` | 非受控模式下的初始查询文本。 |
| `Disabled` | `bool` | `false` | 禁用输入、隐藏清空按钮并自动关闭弹层。 |
| `Open` | `bool?` | `null` | 受控模式下弹出面板的打开状态。 |
| `OpenOnFocus` | `bool` | `false` | 为 `true` 时，聚焦或点击搜索框会自动展开弹出面板。 |
| `OpenOnInput` | `bool` | `false` | 为 `true` 时，输入非空字符会自动展开弹出面板。 |
| `Placeholder` | `string?` | `"Search..."` | 输入框为空时显示的占位提示文本。 |
| `PopupClass` | `string?` | `null` | 合并到弹出面板表面的附加样式类。 |
| `ShortcutHint` | `string?` | `null` | 查询为空时显示在尾部的可选 `Kbd` 快捷键徽章（如 `"⌘K"`）。 |
| `Size` | `ControlSize` | `Medium` | 控件高度预设（`Small`、`Medium` 或 `Large`）。 |
| `Value` | `string?` | `null` | 受控模式下的查询文本。 |
| `PopupContent` | `Node?` | `null` | 渲染在锚定弹出面板内部的自定义内容节点。 |
| `OnSubmit` | `Action<string>?` | `null` | 在输入框内按下 `Enter` 时触发的回调。 |
| `OpenChanged` | `Action<bool>?` | `null` | 弹出面板展开或关闭时触发的回调。 |
| `ValueChanged` | `Action<string>?` | `null` | 查询文本更新或被清空时触发的回调。 |
| `Class` | `string?` | `null` | 合并到外层 `FieldFrame` 上的附加样式类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至外层 `FieldFrame` 元素的未匹配属性字典。 |

## 配套类型

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸，36 px 高度（`--arc-control-sm`），适合密集工具栏。 |
| `Medium` | `1` | 默认尺寸，44 px 高度（`--arc-control-md`），适合常规搜索栏。 |
| `Large` | `2` | 醒目尺寸，50 px 高度（`--arc-control-lg`），适合页面主搜索区。 |

## 相关组件

- [搜索框 (SearchField)](/arc/search-field)：不带弹出面板、适合原位过滤列表的搜索输入控件。
- [展开式搜索 (ExpandingSearch)](/arc/expanding-search)：从紧凑圆形图标展开为带内置排序与分组列表的搜索框。
- [弹出气泡 (Popover)](/arc/popover)：通用的锚定浮层原语组件。
- [组合框 (Combobox)](/arc/combobox)：用于从可搜索列表中选择并保存表单值的下拉控件。

## 源码

- `src/AwA.Arc.Primitives/TextFields/SearchBox.cs`
- NuGet 包：`AwAUI.Arc`

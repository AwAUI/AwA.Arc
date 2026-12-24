---
title: "差异编辑器"
summary: "Monaco 架构差异对比编辑器，支持并排对齐双窗格、内联删除行区域、未改动区域折叠、移动代码块连线、F7 变更导航与一键还原变更块。"
---

<Demo name="Preview" />

## 何时使用

`DiffEditor` 基于 Monaco 差异引擎将只读基准文本 `OriginalText` 与可编辑的 `ModifiedText`（当 `IsReadOnly` 为 false 时）进行对比：先逐行比对，再高亮行内字符级变化，并提供移动代码块连接带、边栏 `+` / `−` 指示器、概览标尺和单块还原箭头。

- **审阅生成的编辑、补丁或配置迁移**：以双窗格同步滚动检视 AI 修改建议、合并结果或数据库/配置迁移脚本。
- **变更前后配置审计**：精准标出 JSON、YAML、C# 或 SQL 中的变更行与字符，并可通过 `HideUnchangedRegions` 折叠大段未改动代码。
- **选择性回退变更块**：审阅者可以保留大部分改动，仅点击边栏中的回退箭头（或调用 `RevertChange()`）将指定代码块还原为 `OriginalText`。
- **窄屏或单列审阅面板**：将 `RenderSideBySide` 设为 `false`，即可在单个编辑视图中以内联视图区域插入显示被删除的原始行。

## 何时不用

- **无对比基准地编辑单份源码文件**：使用 [代码编辑器](/arc/code-editor)。
- **在文章或说明中展示只读的统一 diff 片段**：使用 [Markdown](/arc/markdown) 或 [代码块](/arc/code-block)。
- **使用拖动分割线对比两张图片的视觉差异**：使用 [图片对比](/arc/image-compare)。

## 用法

安装 `AwAUI.Arc.Editor.Controls` 并在应用启动时注册 Arc 主题令牌与编辑器控件：

```bash
dotnet add package AwAUI.Arc.Editor.Controls
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcEditorControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<div class="h-[340px] w-full">
    <DiffEditor OriginalText="@_savedSource"
                ModifiedText="@_draftSource.Value"
                LanguageId="csharp"
                RenderSideBySide="true"
                HideUnchangedRegions="false"
                IgnoreTrimWhitespace="true"
                OnModifiedTextChanged="@(next => _draftSource.Value = next)" />
</div>
```

### C# 命令式用法

```csharp
using AwA.Arc;

DiffEditor? diffRef = null;

var diff = new DiffEditor
{
    OriginalText = beforeText,
    ModifiedText = afterText,
    LanguageId = "csharp",
    RenderSideBySide = true,
    HideUnchangedRegions = false,
    OnReady = d => diffRef = d,
    OnDiffComputed = stats =>
    {
        summary = stats.IsIdentical
            ? "无改动"
            : $"{stats.ChangeCount} 处变更：+{stats.InsertedLineCount} / -{stats.RemovedLineCount}";
    },
    OnModifiedTextChanged = next => UpdateDraft(next),
};
```

### 编程式导航与变更回退

通过 `OnReady` 获取实例引用后，即可在代码中跳转变更块、还原指定行变更或展开折叠区域：

- `GoToNextDiff()` / `GoToPreviousDiff()`：跳至下一处或上一处变更块，并将其居中显示在视口内。
- `RevertChange(int? modifiedLineNumber = null)`：将包含 `modifiedLineNumber`（省略时取当前光标所在行）的变更块还原为原始文本。
- `ExpandAllUnchangedRegions()`：当开启 `HideUnchangedRegions` 时，展开所有已折叠的未改动区域。
- `ComputeDiffNow()`：同步立即重新计算并刷新差异装饰。

### 结构与视图模式

- **并排模式（`RenderSideBySide = true`）**：挂载左右两个同步滚动的 `CodeEditor` 窗格（左侧只读 `OriginalText`，右侧 `ModifiedText`），中间附带移动块连线带，右侧附带差异概览标尺。
- **内联模式（`RenderSideBySide = false`）**：以单栏展示 `ModifiedText`，并将删除的原始行以内联只读视图区域嵌入在对应位置。
- **折叠未改动区域（`HideUnchangedRegions = true`）**：将长段未变动代码折叠为可点击展开的摘要栏，同时在每处改动周围保留 `3` 行上下文。

### 设计令牌

`DiffEditor` 及其内部 `CodeEditor` 窗格引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-foreground`、`--arc-surface`

## 动效

- 按 `F7` / `Shift+F7` 或调用 `GoToNextDiff()` / `GoToPreviousDiff()` 时，左右两侧窗格会同步滚动定位至目标变更块。
- 空闲状态下不运行持续性后台动画。

## 无障碍与键盘

- **语义角色**：内部每个 `CodeEditor` 窗格均保持 `textbox` 语义（`OriginalText` 始终只读，`ModifiedText` 遵循 `IsReadOnly`）。
- 差异同时通过背景着色与边栏 `+` / `−` 符号标示，不单纯依赖颜色传递状态。
- 建议通过 `Rest` 传入描述性的 `aria-label`，说明正在比对的两个文本版本。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `F7` | 跳至下一处差异变更块并在视口内居中显示。 |
| `Shift+F7` | 跳至上一处差异变更块并在视口内居中显示。 |
| `Ctrl+F`（`Cmd+F`） | 在当前获得焦点的窗格内打开查找面板。 |
| `CodeEditor` 快捷键 | 活动窗格内支持标准光标移动、选择、撤销/重做（`Ctrl+Z`/`Ctrl+Y`）与代码折叠。 |

## API 参考

`DiffEditor` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `FontSize` | `double` | `13.5` | 应用于两侧编辑器窗格的等宽字体字号。 |
| `HideUnchangedRegions` | `bool` | `false` | 将较长的未改动代码段折叠为可展开摘要栏。 |
| `IgnoreTrimWhitespace` | `bool` | `true` | 计算差异时忽略行首与行尾空白字符的变化。 |
| `InlineStyle` | `string?` | `null` | 应用于差异编辑器容器的可选行内 CSS 样式。 |
| `IsReadOnly` | `bool` | `false` | 除 `OriginalText` 外，使右侧 `ModifiedText` 同样不可编辑。 |
| `LanguageId` | `string` | `"plaintext"` | 用于两侧语法高亮的 Monarch 语言 ID。 |
| `ModifiedText` | `string` | `""` | 修改后的文本内容（除非 `IsReadOnly` 为 true，否则可编辑）。 |
| `OriginalText` | `string` | `""` | 显示在左侧（或内联删除区域）的只读基准文本。 |
| `RenderSideBySide` | `bool` | `true` | 为 true 时并排对比显示；为 false 时以内联删除行视图显示。 |
| `OnDiffComputed` | `Action<DiffComputedEventArgs>?` | `null` | 每次差异计算完成时触发，传入变更统计结果。 |
| `OnModifiedTextChanged` | `Action<string>?` | `null` | 用户编辑 `ModifiedText` 或还原变更块后触发。 |
| `OnReady` | `Action<DiffEditor>?` | `null` | 差异编辑器挂载完成时触发，传出组件实例。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |

## 配套类型

### `DiffComputedEventArgs`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ChangeCount` | `int` | `—` | `OriginalText` 与 `ModifiedText` 之间检测到的变更块数量。 |
| `InsertedLineCount` | `int` | `—` | `ModifiedText` 中新增或修改的行数。 |
| `RemovedLineCount` | `int` | `—` | `OriginalText` 中被删除或修改的行数。 |
| `MovedBlockCount` | `int` | `—` | 在两个版本之间检测到的位置移动代码块数量。 |
| `IsIdentical` | `bool` | `—` | 两份文本逐字符完全一致时为 true。 |
| `HitTimeout` | `bool` | `—` | 差异计算达到时间上限并返回快速近似结果时为 true。 |

## 相关组件

- [代码编辑器](/arc/code-editor)：完整 Monaco 架构的单文档编辑器，支持 LSP 与多光标。
- [代码块](/arc/code-block)：带语法高亮与复制按钮的只读代码展示块。
- [Markdown](/arc/markdown)：支持渲染统一 diff 代码块的流式 Markdown 查看器。
- [图片对比](/arc/image-compare)：带交互式滑块的前后图片对比组件。

## 源码

- `src/AwA.Arc.Editor.Controls/DiffEditor/DiffEditor.cs`
- NuGet 包：`AwAUI.Arc.Editor.Controls`

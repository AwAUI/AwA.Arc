---
title: "代码块"
summary: "只读的等宽代码查看器，支持文件名与语言标题栏、语法着色、行号与复制确认。"
---

<Demo name="Default" />

## 何时使用

`CodeBlock` 在只读、可选中的面板外框中展示源文件或命令片段，提供可选的文件名与语言标题栏、等宽对齐的行号槽、基于 `CodeBlockHighlighter` 的语法着色，以及带定时确认反馈的复制按钮。适合用在文档页面、集成引导和开发者控制台中，让用户能够阅读并完整复制代码，而不必引入可编辑输入框。

- **安装与环境配置说明**：展示 `dotnet add package` 命令、Shell 脚本或 `.env` 配置片段，关闭行号后即可作为紧凑的一键复制命令条使用。
- **生成或导出的配置内容**：在管理后台或设置面板中呈现主题初始化代码、Webhook 负载或 CI 流水线配置，点击复制即可获取完整源码。
- **开发者门户与 API 参考示例**：为请求体、响应示例或 `.awaui` 组件片段标明文件名与语言徽标，方便读者区分代码所属文件。
- **故障排查与诊断视图**：呈现失败查询语句、日志片段或配置文件，并开启行号以便团队在协作讨论中精确引用具体行。

## 何时不用

- **仅复制单个短值（如 API 密钥、令牌或 URL）**：直接使用行内的 [复制按钮](/arc/copy-button)，避免为单个值增加多余的外框和标题栏。
- **需要按键展开、搜索或复制路径的 JSON 数据**：使用 [JSON 查看器](/arc/json-viewer)，支持树形折叠、关键词高亮定位与 JSONPath 复制。
- **需要原地编辑代码或编写多行文本**：交互式代码编辑请用 [代码编辑器](/arc/code-editor)，普通多行文本输入请用 [多行文本框](/arc/textarea)。
- **浏览目录和文件层级**：将 [树视图](/arc/tree-view) 放在 `CodeBlock` 旁，通过选中文件驱动右侧代码预览。
- **包含标题、列表与代码块混排的富文本文档**：使用 [Markdown](/arc/markdown) 在文档流中直接渲染围栏代码块。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与基础控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<CodeBlock FileName="TelemetryCard.awaui"
           Language="awaui"
           ShowLineNumbers="true"
           ShowCopyButton="true"
           Code="@_source"
           OnCopy="@HandleCopy" />
```

### 命令式 C# 用法

```csharp
var block = new CodeBlock
{
    FileName = "ArcSetup.cs",
    Language = "csharp",
    ShowLineNumbers = true,
    ShowCopyButton = true,
    Code = """
           ArcTheme.Register();
           ArcTheme.Apply(t => t.Dark().Accent(ArcAccentPreset.Violet));
           """,
    OnCopy = payload => CopyToClipboard(payload),
};
```

### 结构剖析

1. **标题栏**（`data-slot="arc-code-block-header"`）：只要设置了 `FileName`、`Language` 或开启了 `ShowCopyButton` 就会渲染。左侧显示 `FileCode` 图标与自动截断的 `FileName`、胶囊样式的 `Language` 徽标，右侧为复制按钮。
2. **复制操作**：默认显示 `Copy` 图标与 `"Copy"` 文案；点击后自动将 `Code` 写入 `Root?.Input.Clipboard`（可用时）并触发 `OnCopy`，随后切换为成功色调的 `Check` 图标与 `"Copied"` 文案，并在 1,800 ms 后自动恢复。
3. **行号槽**（`ShowLineNumbers`）：固定宽度（`w-10`）、右对齐且使用 `tabular-nums` 等宽数字，并设置 `select-none`，确保拖选复制代码时不会选中行号。
4. **代码正文**（`data-slot="arc-code-block-body"`）：支持横向滚动的等宽代码行（`text-[13px] leading-6`），悬停时带柔和行高亮。若已配置 `CodeBlockHighlighter.Provider`，词元将按浅/深色 OKLCH 语法角色（`CodeBlockSyntaxColors`）着色，注释以斜体显示。

### 极简命令条

对于单行 CLI 安装命令，可将 `ShowLineNumbers` 设为 `false`，同时保留语言徽标和一键复制反馈；省略 `FileName` 可使标题栏保持简洁紧凑。

<Demo name="Minimal command bar" />

```xml
@using AwA.Arc

<CodeBlock Language="bash"
           ShowLineNumbers="false"
           Code="dotnet add package AwAUI.Arc" />
```

### 换行与语法高亮细节

- `CodeBlock` 在拆分行与语法着色前会将 `\r\n` 统一规范化为 `\n`，而写入剪贴板与 `OnCopy` 始终原封不动传入你设置的 `Code` 文本。
- 当注册了 `CodeBlockHighlighter.Provider` 且 `Language` 非空时，会通过 `CodeBlockHighlighter.CreateSession(language)` 执行分词高亮；未配置高亮器或语言为空时，以清晰的前景色等宽文本渲染。

### 组合与通用属性

所有 AwA.Arc 控件均支持统一的 AwAUI 组合挂钩：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件采用标准 C# 委托回调（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 复制按钮在静息态 `"Copy"` 与持续 1,800 ms 的 `"Copied"` 确认态之间切换时使用平滑的色彩过渡（`transition-colors`）。
- 代码行在指针悬停时应用轻微背景色过渡，不引发任何布局抖动。

## 无障碍与键盘

- **ARIA 属性**：复制按钮的 `aria-label` 会在确认状态下从 `"Copy code"` 动态切换为 `"Copied code"`。
- **行号隔离**：行号列标记为 `select-none`，确保键盘或鼠标选区仅包含源码内容。
- **键盘焦点**：复制按钮位于常规 `Tab` 焦点顺序中，聚焦时显示 `focus-visible:ring-2 focus-visible:ring-focus-ring` 焦点环，可通过 `Enter` 或 `Space` 触发复制。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 将焦点移入或移出标题栏中的复制按钮。 |
| `Enter` / `Space` | 聚焦复制按钮时将 `Code` 写入剪贴板（可用时）并触发 `OnCopy`。 |
| `Ctrl+C` / `Cmd+C` | 复制在代码正文区手动选中的文本。 |

## API 参考

`CodeBlock` 的公共属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Code` | `string` | `""` | 拆分为等宽代码行展示的源代码字符串。 |
| `FileName` | `string?` | `null` | 可选文件名，在标题栏左侧搭配 FileCode 图标显示。 |
| `Language` | `string?` | `null` | 可选语言徽标及语法高亮语言标识。 |
| `ShowCopyButton` | `bool` | `true` | 是否在标题栏渲染带 1,800 ms Copied 确认状态的复制按钮。 |
| `ShowLineNumbers` | `bool` | `true` | 是否显示等宽数字行号槽。 |
| `OnCopy` | `Action<string>?` | `null` | 用户点击复制按钮时以 `Code` 内容触发的可选回调（组件同时会自动写入 `Root?.Input.Clipboard`）。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根渲染元素的未匹配属性字典。 |

## 相关组件

- [JSON 查看器](/arc/json-viewer)：交互式可折叠 JSON 树，支持语法着色、关键词搜索与路径复制。
- [代码编辑器](/arc/code-editor)：支持交互式编辑的代码编辑器组件。
- [复制按钮](/arc/copy-button)：适合复制单个令牌、密钥或 URL 的轻量内联按钮。
- [树视图](/arc/tree-view)：常与 `CodeBlock` 并排配合使用的文件目录树。
- [Markdown](/arc/markdown)：支持内嵌围栏代码块的富文本渲染器。

## 源码

- `src/AwA.Arc.Primitives/Tables/CodeBlock.cs`
- NuGet 包：`AwAUI.Arc`

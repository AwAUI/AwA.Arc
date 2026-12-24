---
title: "代码神奇移动"
summary: "在不同版本的代码片段间流畅演变的动画代码块：保留的词平滑滑向新行新列，删除的词浮起淡出，新增代码在强调色光标后逐字输入。"
---

<Demo name="CodeMagicMove" />

## 何时使用

`CodeMagicMove` 用于直观展示一段代码如何从一个版本演进到下一个版本。每一步对应一份带简短标题和可选说明的代码快照。步骤切换时，保留下来的词元会平滑滑动到新的行与列，被删掉的词元会淡出并向上浮起，而新引入的代码则在强调色光标后逐字敲入，同时代码区高度随新行数自适应伸缩。当前步骤新增的代码行会保留一条柔和的强调色底带与左侧指示竖线，页头实时统计 `+新增` 与 `−删除` 行数。整个画布基于单个保留模式 `DrawingSurface` 渲染，支持底部步骤圆点、方向键以及横向拖拽擦洗，且每一帧都不会重建任何节点。

- **API 文档与引导教程**：一步一步搭起函数调用或组件结构，让读者直观看到每一行从何而来。
- **更新日志与迁移指南**：清晰呈现配置项或服务方法在版本升级前后究竟改动了哪些片段。
- **交互式开发者落地页**：让访客可以随时暂停、点选特定步骤或左右拖拽回放重构过程。

## 何时不用

- **仅需展示并供用户复制的单段代码**：请使用自带复制功能的 [Code block](/arc/code-block)。
- **大文件代码评审或逐行对照差异**：请使用 [Diff editor](/arc/diff-editor)；`CodeMagicMove` 更适合能够单屏容纳的精炼代码片段。
- **按时间顺序输出命令与日志的命令行演示**：请使用 [Typewriter terminal](/arc/typewriter-terminal)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与特殊动效控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<CodeMagicMove FileName="client.ts"
               Language="ts"
               Label="Quick start"
               AutoPlay="true"
               Steps="@_steps" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

IReadOnlyList<CodeMagicMoveStep> steps =
[
    CodeMagicMoveStep.From(
        "Open a connection",
        """
        const db = connect();
        """),
    CodeMagicMoveStep.From(
        "Pass your settings",
        """
        const db = connect({
          url: process.env.DATABASE_URL,
        });
        """,
        "Read the address from the environment."),
];

var walkthrough = new CodeMagicMove
{
    FileName = "client.ts",
    Language = "ts",
    Label = "Quick start",
    Steps = steps,
    OnValueChanged = (index, step) => Console.WriteLine($"Step {index + 1}: {step.Title}"),
};
```

### 步骤数据与受控状态

`Steps` 接收 `IReadOnlyList<CodeMagicMoveStep>`，每一项包含 `Title`、步骤专属 `FileName`（为空时回退使用组件上的 `FileName`）、`Code` 以及可选的 `Caption`（同时提供 `Description` 属性与 `CodeMagicMoveStep.From(...)` 工厂方法）。若 `Steps` 为 `null` 或空集合，组件会自动使用内置的 3 步 C# `WeatherService.cs` 示例。制表符会自动规范化为两个空格，并移除所有行共有的前导缩进。

`Value` 用于外部受控指定当前步骤索引；保持为 `null` 时组件内部自行维护 `CurrentIndex`。每当开始向另一步切换或拖拽确认提交时都会触发 `OnValueChanged`，传出新索引与对应的 `CodeMagicMoveStep`。你也可以通过 `Next()`、`Previous()` 和 `GoTo(index)`（或借助 `ControllerRef`）在代码中主动驱动步骤切换。

### 自动播放与播放控制

当 `AutoPlay` 为 `true`（默认）时，组件会在每一步停留 `Interval`（默认 `3.2 秒`），期间当前步骤指示胶囊逐步填满，随后前进到下一步并在最后一步循环回到第一步。鼠标悬停时计时会暂时挂起；一旦用户手动切换步骤、拖拽或点击页头暂停按钮，即进入本地暂停状态（`IsPaused` / `OnPausedChanged`）。代码中可调用 `Play()`、`Pause()` 或 `TogglePlay()` 切换播放，并通过 `Speed`（默认 `1.0`）按比例缩放动画速率。

### 语法高亮与词元匹配

`Language` 决定语法词元着色规则（默认 `"csharp"`，支持 `"tsx"`、`"ts"`、`"csharp"`、`"json"` 等）。在相邻两步之间，`CodeMagicMove` 会先按最长公共子序列对齐未变词元，再把剩余同文本词元按最近距离配对，从而让整行搬迁的代码平稳滑移而不是重新键入。包含至少一个新输入词元的行会显示强调色底带与左侧竖线，页头计数则会统计非空行的新增与删除数量。

### 结构与状态

1. **页头（`arc-code-magic-move-header`）**：左侧展示文件图标与解析后的 `CurrentFileName`（为空时回退为 `Label`），右侧展示 `+AddedLines` / `−RemovedLines` 行数统计（第 `0` 步隐藏）与播放/暂停按钮。
2. **代码画布（`arc-code-magic-move-surface`）**：可聚焦的 `DrawingSurface`，负责绘制行号、变动行底带、滑移/浮出/键入的语法词元、强调色输入光标及键盘焦点环。
3. **页脚（`arc-code-magic-move-footer`）**：左侧展示当前步骤的 `Title` 与 `Caption`，右侧为上一步按钮、动画步骤圆点及下一步按钮。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## 动效

- **词元移除与滑移**：被删除的词在 `262 ms` 内淡出并向上浮起 `0.28` 行。保留的词至少滑移 `720 ms`（`600 ms + 每跨越一行 35 ms`），有词元被删除时延后 `100 ms` 启动，并按从上到下每行递增 `12 ms` 错峰；行号与画布高度按同一曲线同步插值。
- **逐字输入与底带淡入**：滑移进度到达 `60%` 时，新增词元以约 `28 字符/秒`（`35.5 ms/字符`，长改动总输入上限 `1475 ms`）逐字敲入，每个词在 `50 ms` 内淡入；强调色光标在最后一个字符后停留 `50 ms`，随后在 `300 ms` 内淡出，改动行底带则在 `220 ms` 内淡入。
- **交互式拖拽擦洗与橡皮筋回弹**：横向拖拽（越过 `6 px` 阈值）可直接擦洗动画进度；拖过 `0.6 × 宽度` 跨度的 `1/3` 或松手速度达到 `500 px/s` 时提交切换，否则以 `1.5×` 倍速倒回。动画中途退回上一步会原路反向播放，跳往其他步骤则从每个词元当前所在位置平滑重定位。在首尾两端继续拖拽会触发带 `20 px` 死区、`40 px` 上限的橡皮筋拉伸，并在松手后按临界阻尼弹簧回弹。
- **步骤圆点与 `MotionLevel`**：激活态圆点会在 `440 ms` 内由 `6 px` 弹簧展开至 `24 px`。通过 `ArcThemeManager.MotionLevel` 响应全局动效偏好：**Full** 播放全部滑移、打字、弹簧回弹与自动播放；**Reduced** 与 **Off** 禁用自动播放，步骤切换、底带及计数均立即到位。

## 无障碍与键盘

- **语义角色**：代码区 `DrawingSurface` 暴露 `role="group"`、`TabIndex="0"` 以及动态 `aria-label`（格式为 `"{Label}, step {n} of {total}"`）。
- **按钮标签**：页头播放/暂停按钮（`"Pause walkthrough"` / `"Play walkthrough"`）、上一步（`"Previous step"`）、下一步（`"Next step"`）以及每个步骤圆点（`"Step {n}: {Title}"`）均为原生 `<button>`，具备清晰的 `aria-label`。
- **非纯色区分**：代码变动同时通过页头的 `+`/`−` 行数、步骤标题/说明文字以及变动行左侧 `2 px` 竖线来表达，不依赖单一颜色。

### 键盘操作

| 按键 | 操作 |
| --- | --- |
| `Tab` | 在代码画布、页脚切换按钮、步骤圆点与页头播放/暂停按钮间移动焦点。 |
| `ArrowLeft` / `ArrowUp` | 切换到上一步并暂停自动播放。 |
| `ArrowRight` / `ArrowDown` | 切换到下一步并暂停自动播放。 |
| `Home` | 跳转到第一步并暂停自动播放。 |
| `End` | 跳转到最后一步并暂停自动播放。 |

## 响应式与性能说明

- **自适应字号与紧凑页脚**：字号会在 `13 px` 至 `10.5 px` 之间自动缩放以容纳最宽的一步，确保代码永不换行或碰撞。当画布宽度小于 `520 px` 时，页脚切换为上下堆叠的紧凑布局，步骤说明独立成行，步骤圆点触控热区高度增至 `44 px`。
- **零节点重建渲染**：词元坐标、语法着色、行高插值与圆点进度填充均在 `UIClock` 驱动下通过 `DrawingSurface` + `InvalidatePaint` 完成，播放与拖拽期间零 DOM 节点重建。

## API 参考

`CodeMagicMove` 的公开属性、回调与方法（继承自 `AwAUI.UI.Component`）：

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AccentColor` | `Color?` | `null` | 可选的强调色覆盖，作用于输入光标、变动行底带与当前圆点填充。 |
| `AutoPlay` | `bool` | `true` | 是否自动按顺序步进并在末尾循环回第一步。 |
| `FileName` | `string?` | `null` | 当某一步自身 `FileName` 为空时，页头默认展示的文件名。 |
| `Interval` | `TimeSpan` | `3.2 s` | 自动播放时每一步的停留时长；停留期间当前圆点逐步填满。 |
| `IsPaused` | `bool?` | `null` | 可选的受控暂停标志。手动切换步骤、拖拽或点击暂停会设置本地暂停。 |
| `Label` | `string` | `"Code Magic Move"` | 演练组件的无障碍名称（在 `FileName` 为空时也用作页头回退标题）。 |
| `Language` | `string` | `"csharp"` | 代码语法词元高亮语言（如 `csharp`、`tsx`、`ts`、`json`）。 |
| `Speed` | `double` | `1.0` | 每次步骤过渡动画的倍速系数（需为有限正数）。 |
| `Value` | `int?` | `null` | 可选的受控步骤索引；为 `null` 时由组件内部自行管理。 |
| `Steps` | `IReadOnlyList<CodeMagicMoveStep>?` | `null` | 按顺序播放的代码快照列表（为 `null` 时回退到内置 3 步 `WeatherService.cs` 示例）。 |
| `ControllerRef` | `Action<CodeMagicMove>?` | `null` | 挂载完成后回传组件实例，用于命令式调用控制方法。 |
| `OnPausedChanged` | `Action<bool>?` | `null` | 暂停状态变化时触发。 |
| `OnValueChanged` | `Action<int, CodeMagicMoveStep>?` | `null` | 向另一步发起移动或拖拽提交切换时触发，参数为新索引与对应步骤。 |
| `Class` | `string?` | `null` | 附加到外层卡片容器的自定义 CSS 类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性字典。 |
| `AddedLines` | `int` | `0`（第 0 步） | 只读：当前步骤相较上一步新增的非空行数。 |
| `CurrentFileName` | `string` | `""` | 只读：当前步骤在页头实际解析显示的文件名。 |
| `CurrentIndex` | `int` | `0` | 只读：当前激活步骤的钳制后索引。 |
| `CurrentStep` | `CodeMagicMoveStep?` | `—` | 只读：当前显示的 `CodeMagicMoveStep`，无步骤时为 `null`。 |
| `IsMoving` | `bool` | `false` | 只读：是否正在执行步骤过渡动画或处于拖拽擦洗中。 |
| `IsPlaying` | `bool` | `true` | 只读：在 `ArcMotionLevel.Full` 下自动播放是否正在运行。 |
| `RemovedLines` | `int` | `0`（第 0 步） | 只读：当前步骤相较上一步删除的非空行数。 |
| `Next()` | `void` | `—` | 前进到下一步（已在最后一步时无操作）。 |
| `Previous()` | `void` | `—` | 返回到上一步（已在第一步时无操作）。 |
| `GoTo(int index)` | `void` | `—` | 命令式跳转到指定步骤索引（自动钳制到有效范围）。 |
| `Play()` | `void` | `—` | 清除暂停状态并恢复自动播放，若空闲则立即进入下一步。 |
| `Pause()` | `void` | `—` | 在当前步骤暂停自动播放。 |
| `TogglePlay()` | `void` | `—` | 在播放与暂停状态之间切换。 |

## 配套类型

### `CodeMagicMoveStep`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 显示在页脚说明区及步骤圆点 `aria-label` 中的简短步骤标题。 |
| `FileName` | `string` | `—` | 步骤专属文件名；非空时覆盖 `CodeMagicMove.FileName`。 |
| `Code` | `string` | `—` | 该步骤的完整代码快照（Tab 自动转为两空格，并剥离公共缩进）。 |
| `Caption` | `string?` | `null` | 显示在页脚标题下方的可选解释说明。 |
| `Description` | `string?` | `null` | 只读别名，直接返回 `Caption`。 |
| `From(title, code, description, fileName)` | `static CodeMagicMoveStep` | `—` | 便捷工厂方法，省略 `fileName` 时继承组件级 `FileName`。 |

## 相关组件

- [Code block](/arc/code-block)：支持一键复制的静态语法高亮代码块。
- [Diff editor](/arc/diff-editor)：适合大型文件代码评审的分栏或统一差异视图。
- [Keycap keyboard](/arc/keycap-keyboard)：会随真实按键和点击陷下发光的 3D 机械键帽键盘。
- [Sand text](/arc/sand-text)：支持指针挖掘散落与自动愈合的动态沙粒文字画布。
- [Typewriter terminal](/arc/typewriter-terminal)：按真人节奏逐字播放命令与输出脚本的终端窗口。

## 源码

- `src/AwA.Arc.Special.Motion/Type/CodeMagicMove.cs`
- NuGet 包：`AwAUI.Arc.Special`

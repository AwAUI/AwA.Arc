---
title: "确认变形"
summary: "原地展开确认的破坏性操作胶囊，支持点击、长按与倒计时三种确认模式，并内置加载态、带撤销结果态与重试错误处理。"
---

<Demo name="Press, Hold & Countdown" />

## 何时使用

`ConfirmMorph` 是用于破坏性或重要操作的原地确认胶囊，适合一句简短提问就能讲清后果的场景。点击静止态胶囊后，控件会在原位平滑展开为“提示语 + 取消 + 确认”（支持 `Press`、`Hold` 与 `Countdown` 三种模式）；提交后进入带 `ArcSpinner` 的等待态，完成后绘制 `ArcStrokeDraw` 对勾并提供可选的“撤销”按钮（`UndoAction` / `OnUndo`），若执行失败则切换为带“重试”的错误态。

- **删除列表中选中的文件或条目**：在工具栏或卡片头部原地询问“删除 3 个文件？”，无需弹窗打断当前上下文。
- **移除团队成员或吊销密钥**：将 `ConfirmMorphMode.Hold`（默认 `1000` ms）搭配 `ConfirmMorphTone.Danger`，防止误点一下就造成权限失效。
- **放弃未保存草稿或关闭事故单**：使用 `ConfirmMorphMode.Countdown`（默认 `3` 秒），给用户留出直观倒数与点击取消/`Escape` 反悔的缓冲窗口。
- **带宽限期的可逆操作**：对归档项目等可恢复操作使用 `Tone="ConfirmMorphTone.Neutral"` 并传入 `UndoAction`，完成后显示“已归档”及可在 `ResultTimeoutMs`（默认 `5000` ms）内点击的“撤销”按钮。

## 何时不用

- **后果需要多行说明或输入名称确认（如注销账号、删除生产库）**：请使用 [对话框](/arc/dialog)。
- **无需二次确认的安全异步提交**：请使用 [操作按钮](/arc/action-button)，直接进入加载与完成反馈。
- **只需单纯按住、不需要展开双按钮提问的防误触操作**：请使用 [长按确认](/arc/hold-to-confirm)。
- **“删除”只是多个并列行内命令之一**：请使用 [下拉菜单](/arc/dropdown-menu)。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册 Arc 主题令牌与控件：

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

<ConfirmMorph Label="删除项目"
              Prompt="确定删除此项目？"
              ConfirmLabel="删除"
              CancelLabel="取消"
              PendingLabel="正在删除"
              DoneLabel="已删除"
              UndoLabel="撤销"
              ConfirmMode="ConfirmMorphMode.Press"
              Tone="ConfirmMorphTone.Danger"
              ConfirmAction="() => DeleteProjectAsync()"
              UndoAction="() => RestoreProjectAsync()" />
```

### 命令式 C# 用法

```csharp
var confirm = new ConfirmMorph
{
    Label = "移除成员",
    Prompt = "确定移除该成员？",
    ConfirmLabel = "移除",
    ConfirmMode = ConfirmMorphMode.Hold,
    HoldDurationMs = 1000,
    Tone = ConfirmMorphTone.Danger,
    ConfirmAction = () => teamService.RemoveMemberAsync(memberId),
    StateChanged = state => log = $"ConfirmMorph state: {state}",
};
```

## 结构与状态

### 结构组成

1. **胶囊外壳（`ArcSpringWidth`）**：展开时使用 `ArcSpring.Morph`、收起时使用 `ArcSpring.Smooth`，随当前状态面平滑过渡宽度。
2. **空闲触发器（`data-slot="arc-confirm-trigger"`）**：显示 `Icon`（`Danger` 色调下默认显示 `ArcIcons.Trash2`）与 `Label`。
3. **确认界面**：显示 `Prompt`（默认 `Label + "?"`）、`CancelLabel` 与确认按钮；在 `Hold` 模式下确认按钮内部含由 `MotionValue` 驱动的复合裁剪填充层（`_holdFillRef`），从左向右扫满。
4. **倒计时界面**：显示 `"{ConfirmLabel} in"`、带 `ArcRollingDigits` 的倒数徽章以及 `CancelLabel`。
5. **等待界面**：显示 `ArcSpinner` 与 `PendingLabel`（执行 `UndoAction` 时显示 `UndoingLabel`）。
6. **完成与错误界面**：`Done` 展示自绘 `ArcStrokeDraw` 对勾、`DoneLabel` 及可选撤销按钮；`Error` 展示 `CircleAlert`、`ErrorLabel`、`RetryLabel` 与 `CancelLabel` 并伴随轻微水平抖动。

### 确认模式

| 模式 | 交互方式 | 适用场景 |
| --- | --- | --- |
| `Press`（默认） | 单击确认按钮即可执行（展开后带 `280` ms 武装防误触延迟）。 | 意图明确且重复成本低或支持 `UndoAction` 撤销的操作。 |
| `Hold` | 按住确认按钮直至填充扫满（默认 `1000` ms）；提前松开则弹性回退至 `0`。 | 必须防止单次误点的敏感操作（移除成员、吊销令牌）。 |
| `Countdown` | 点击确认后开始 `CountdownSeconds`（默认 `3` 秒）倒计时，归零或按 `Enter` 执行，点击取消或按 `Escape` 中止。 | 需要在执行前提供几秒反悔缓冲的操作。 |

### 防误触延迟、悬停暂停与编程控制

- **280 ms 武装保护**：打开 `Confirming` 界面后的前 `280` ms 内忽略确认点击，防止快速双击在用户看清问题前误确认。
- **悬停暂停超时**：`ConfirmTimeoutMs`（默认 `6000` ms）在未作答时自动收回 `Idle`，`ResultTimeoutMs`（默认 `5000` ms）在完成后自动复位；指针悬停期间两个计时器都会暂停并在移出后继续（设为 `<= 0` 可关闭自动超时）。
- **受控与非受控**：传入 `State` + `StateChanged` 可由外部掌控状态，或通过 `Ask()` 与 `Cancel()` 方法编程触发打开/取消。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-md`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **非对称宽度弹簧**：`ArcSpringWidth` 在展开提问时采用 `ArcSpring.Morph`，收缩回静止态时采用 `ArcSpring.Smooth`。
- **错峰模糊切入**：`Confirming` 界面的提示语（`0ms`）、取消按钮（`35ms`）与确认按钮（`70ms`）按阅读顺序错峰通过 `animate-arc-blur-swap` 出现。
- **零重排长按填充**：`Hold` 模式下 `_holdFillRef` 仅更新合成层 `ClipRect` 与 `Opacity`，全程不触发重建或重排；提前松手按 `ArcSpring.Smooth` 回弹归零。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放完整弹簧与描边动效，**Reduced** 退化为短时交叉淡化并关闭位移，**Off** 立即跳转至目标状态。

## 无障碍与键盘

- 当 `State` 为 `Confirming` 时，外层胶囊设置 `role="group"` 并以 `Prompt`（或 `Label + "?"`）作为 `aria-label`。
- 在 `ConfirmMorphMode.Hold` 模式下，确认按钮设置 `aria-description="Press and hold"` 提示需长按。
- **键盘交互**：
  - `Tab` / `Shift+Tab` 在当前可见面板的按钮（取消、确认、撤销、重试）间移动。
  - `Enter` / `Space` 激活当前聚焦按钮；倒计时期间按 `Enter` 可立即提交执行。
  - `Escape` 取消确认（含倒计时）或关闭结果/错误界面回到 `Idle`，并触发 `OnCancel`。

## API 参考

`ConfirmMorph` 的公开属性、方法与回调：

| 属性 / 方法 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CancelLabel` | `string` | `"Cancel"` | 确认、倒计时与错误界面上取消按钮的文案。 |
| `ConfirmLabel` | `string` | `"Delete"` | 确认按钮文案（同时用于倒计时前缀 `"<ConfirmLabel> in"`）。 |
| `ConfirmMode` | `ConfirmMorphMode` | `ConfirmMorphMode.Press` | 确认交互模式（`Press`、`Hold` 或 `Countdown`）。 |
| `ConfirmTimeoutMs` | `int` | `6000` | 未作答时 `Confirming` 自动收回 `Idle` 的毫秒数（悬停时暂停，`<= 0` 关闭）。 |
| `CountdownSeconds` | `int` | `3` | `ConfirmMorphMode.Countdown` 模式的倒计时秒数。 |
| `DefaultState` | `ConfirmMorphState` | `ConfirmMorphState.Idle` | 非受控模式下使用的初始状态。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘交互并降低视觉对比度。 |
| `DoneLabel` | `string` | `"Deleted"` | `Done` 状态中与完成对勾一同显示的文案。 |
| `ErrorLabel` | `string` | `"Couldn't finish"` | 确认或撤销失败时与警告图标一同显示的文案。 |
| `HoldDurationMs` | `int` | `1000` | `ConfirmMorphMode.Hold` 模式下需按住填满的毫秒数（最小 `150` ms）。 |
| `Icon` | `SvgDocument?` | `null` | 可选空闲图标；`Danger` 色调下默认使用 `ArcIcons.Trash2`，`Neutral` 下默认无图标。 |
| `Label` | `string` | `"Delete project"` | 静止态胶囊按钮文案。 |
| `PendingLabel` | `string` | `"Deleting"` | `ConfirmAction` 运行期间与 `ArcSpinner` 一同显示的文案。 |
| `Prompt` | `string?` | `null` | `Confirming` 态显示的询问文案（默认 `Label + "?"`）。 |
| `ResultTimeoutMs` | `int` | `5000` | `Done` 结果态自动恢复 `Idle` 的毫秒数（悬停时暂停，`<= 0` 关闭）。 |
| `RetryLabel` | `string` | `"Retry"` | `Error` 状态下重试按钮的文案。 |
| `State` | `ConfirmMorphState?` | `null` | 受控状态值，需配合 `StateChanged` 使用。 |
| `Tone` | `ConfirmMorphTone` | `ConfirmMorphTone.Danger` | 语义色调（`Danger` 危险红或 `Neutral` 中性色）。 |
| `UndoLabel` | `string` | `"Undo"` | 提供 `UndoAction` 或 `OnUndo` 时在 `Done` 态显示的撤销按钮文案。 |
| `UndoingLabel` | `string` | `"Restoring"` | `UndoAction` 执行期间与 `ArcSpinner` 一同显示的文案。 |
| `ConfirmAction` | `Func<Task>?` | `null` | 异步确认任务，驱动 `Confirming` → `Pending` → `Done` / `Error` 流转。 |
| `OnCancel` | `Action?` | `null` | 点击取消或按 `Escape` 触发 `Cancel()` 时的回调。 |
| `OnConfirm` | `Action?` | `null` | 未设置 `ConfirmAction` 时使用的同步确认回调。 |
| `OnUndo` | `Action?` | `null` | 未设置 `UndoAction` 时使用的同步撤销回调。 |
| `StateChanged` | `Action<ConfirmMorphState>?` | `null` | 状态变化时触发的回调。 |
| `UndoAction` | `Func<Task>?` | `null` | 可选异步撤销任务；设置后在 `Done` 态展示撤销按钮。 |
| `Ask()` | `void` | `—` | 处于 `Idle` 且未禁用时编程打开 `Confirming` 提问界面。 |
| `Cancel()` | `void` | `—` | 编程取消确认、倒计时或结果状态并回到 `Idle`。 |
| `Class` | `string?` | `null` | 合并到胶囊根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 配套类型

### `ConfirmMorphMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Press` | `0` | 单击确认按钮即提交（带 `280` ms 展开武装防误触延迟）。 |
| `Hold` | `1` | 按住确认按钮直至填充条扫满 `100%` 后提交。 |
| `Countdown` | `2` | 点击确认后进入可随时取消的逐秒倒计时，归零后自动执行。 |

### `ConfirmMorphState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 静止态触发胶囊，显示 `Label` 与可选 `Icon`。 |
| `Confirming` | `1` | 展开后的提问界面（或倒计时界面），等待用户确认或取消。 |
| `Pending` | `2` | 异步 `ConfirmAction` 或 `UndoAction` 执行中，显示 `ArcSpinner`。 |
| `Done` | `3` | 完成态，显示自绘 `ArcStrokeDraw` 对勾与可选撤销按钮。 |
| `Error` | `4` | 失败态，显示 `ErrorLabel`、重试按钮与取消按钮。 |

### `ConfirmMorphTone`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Danger` | `0` | 破坏性危险红配色，默认带 `Trash2` 图标。 |
| `Neutral` | `1` | 中性前景色配色，适合归档等可逆重要操作。 |

## 相关组件

- [对话框](/arc/dialog)：需要多行说明或输入名称二次确认的模态弹窗。
- [长按确认](/arc/hold-to-confirm)：无需双按钮提问环节的专用长按确认手势控件。
- [操作按钮](/arc/action-button)：跳过确认提问、直接进入加载与成功提示的安全异步提交按钮。
- [状态切换按钮](/arc/action-swap)：适合关注/已关注等持久状态循环切换的变形胶囊。
- [下拉菜单](/arc/dropdown-menu)：当删除操作与其他行内命令并列时的溢出菜单容器。

## 源码

- `src/AwA.Arc.Primitives/Buttons/ConfirmMorph.cs`
- NuGet 包：`AwAUI.Arc`

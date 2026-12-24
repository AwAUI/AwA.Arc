---
title: "新手引导清单"
summary: "可折叠的新手引导进度卡片，集成保留式 DrawingSurface 环形进度、交互式步骤操作与自动收纳完成态。"
---

<Demo name="Interactive workspace setup guide" />

## 何时使用

`OnboardingChecklist` 在一张可折叠卡片中引导用户完成一次性的有限初始化清单（通常为 3 到 8 个步骤）。随着用户勾选或通过异步操作完成步骤，标题栏内的 `DrawingSurface` 环形进度平滑扫掠、数字滚动递增、已完成步骤出现删除线并在 `720 ms` 停留后自动收进可折叠的 `N completed` 分组中，同时自动展开下一个待办步骤。

- **新工作区或账号初始化**：引导新管理员完成主题配色、域名绑定、成员邀请与发布上线，步骤可按任意顺序完成。
- **可自动执行的操作步骤**：为 `OnboardingStep` 设置 `ActionLabel` 与 `AsyncAction` 后，点击步骤按钮会展示异步加载状态，成功后自动勾选该步骤，失败则就地显示错误信息并支持一键重试。
- **需人工确认的步骤**：不设置 `ActionLabel` 时，用户可通过左侧圆形复选框手动确认完成，后续也可从“已完成”分组中重新打开。
- **常驻工作台的渐进式引导**：通过 `IsHidden` / `DefaultCollapsed` 将主体折叠为紧凑标题栏，或设置 `Dismissible="true"` 允许用户彻底关闭引导卡片。

## 何时不用

- **有严格顺序与前后置校验的流程**：当前一步未通过校验时禁止进入下一步的场景，请使用 [Wizard](/arc/wizard) 或 [Stepper](/arc/stepper)。
- **单一可度量后台任务的进度**：上传字节数或导入行数等单一连续进度，请使用 [Progress](/arc/progress) 或 [Progress ring](/arc/progress-ring)。
- **不断增长的日常待办列表**：工单列表或任务看板请使用 [Table](/arc/table)；引导清单适用于有明确终点的初始化流程。
- **无完成状态的折叠阅读面板**：FAQ 或分组说明请使用 [Accordion](/arc/accordion)。
- **单个独立的布尔选项**：请直接使用 [Checkbox](/arc/checkbox)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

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

<OnboardingChecklist Title="初始化你的工作区"
                     DoneTitle="全部准备就绪"
                     GroupCompleted="true"
                     Dismissible="true"
                     Steps="@_steps"
                     CompletedChanged="OnCompletedChanged"
                     Class="w-full max-w-[520px]" />
```

### 命令式 C# 用法

```csharp
using System.Collections.Generic;
using AwA.Arc;

var checklist = new OnboardingChecklist
{
    Title = "启动你的 Arc 工作区",
    DoneTitle = "工作区已可发布",
    GroupCompleted = true,
    Steps =
    [
        new("theme", "配置 OKLCH 主题", "选择品牌强调色与表面对比度。", Completed: true, EstimatedTime: "1 分钟"),
        new("domain", "绑定自定义域名", "验证 DNS TXT 记录解析状态。", ActionLabel: "验证 DNS", EstimatedTime: "2 分钟")
        {
            AsyncAction = () => VerifyDomainAsync(),
        },
        new("invite", "邀请团队成员", "分配维护者或审阅者角色。", ActionLabel: "发送邀请", EstimatedTime: "1 分钟"),
    ],
    CompletedChanged = doneIds => SaveChecklistProgress(doneIds),
};
```

### 异步步骤操作与内联错误恢复

当 `OnboardingStep` 配置了 `AsyncAction`（`Func<Task>?`）时，点击步骤行动按钮会进入忙碌状态并防止重复点击；异步任务成功返回后自动标记完成；若抛出异常，步骤保持展开并在内联区域显示异常消息（异常消息为空时回退至 `Strings.ActionFailed`），允许用户直接重试。

<Demo name="Async step actions & inline error recovery" />

### 可关闭与紧凑标题栏

用户可将主体折叠为仅包含环形进度、标题、滚动计数与切换按钮的紧凑标题栏，或在 `Dismissible="true"` 时直接关闭卡片。通过绑定 `IsHidden` 与 `HiddenChanged` 可跨会话持久化折叠状态，或使用 `DefaultCollapsed="true"` 让非受控实例默认收起。

<Demo name="Dismissible & compact bar" />

### 结构、本地化与命令式 API

1. **标题栏（`arc-onboarding-header`）**：包含 40 px 保留式 `DrawingSurface` 环形进度（`arc-onboarding-ring`）、标题（全部完成且 `UseDoneTitle="true"` 时自动切换为 `DoneTitle`）、可选 `Subtitle` 或滚动计数 `N of M done`（`arc-onboarding-count`）、折叠按钮（`arc-onboarding-toggle`）及可选关闭按钮（`arc-onboarding-dismiss`）。
2. **未完成步骤列表（`arc-onboarding-open-list`）**：仅在展开时惰性挂载；每行包含圆形勾选框、步骤标题、可选 `EstimatedTime` 时长标签、可展开的说明文字与内联行动按钮。
3. **已完成收纳分组（`arc-onboarding-completed-toggle`）**：当 `GroupCompleted="true"` 时，勾选的步骤在经过 `SettleDelayMs`（默认 `720 ms`）的停留期后自动折入该分组，且子列表仅在展开分组时惰性挂载。
4. **多语言本地化（`Strings`）**：传入自定义的 `OnboardingChecklistStrings` 实例即可替换界面文案（`Show`、`Hide`、`CountFormat`、`Completed`、`ActionFailed`）与屏幕阅读器播报格式（`StepDoneFormat`、`StepUndoneFormat`、`AllDoneFormat`、`ProgressFormat`）。
5. **命令式方法**：支持从代码中直接调用 `CompleteStep(id)`、`ReopenStep(id)`、`ExpandStep(id)`、`ToggleCompletedGroup()` 与 `SettlePendingSteps()`，并可通过 `OnReady` 生命周期回调获取组件实例。

### 设计令牌与插槽属性

`OnboardingChecklist` 支持通过 `Class` 与 `Rest`（`[CaptureUnmatchedAttributes]`）向根卡片传递样式与额外属性，内部引用 `--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-foreground`、`--arc-surface`、`--arc-surface-muted`、`--arc-success` 与 `--arc-focus-ring`。

## 动效

- **保留式圆环与滚动数字**：40 px 的 `DrawingSurface` 圆环由临界阻尼平滑弹簧（`omega = 14`, `zeta = 0.92`）驱动并在 100% 时绘制完成对勾，顶部完成计数由快速弹簧（`omega = 22`, `zeta = 0.90`）纵向滚动，整个动画过程零逐帧 DOM 重建。
- **720 ms 完成停留窗口**：刚勾选的步骤会先播放 240 ms 的水平删除线并保持显示 `SettleDelayMs`（默认 `720 ms`），再折入已完成分组；设为 `0` 可立即收纳。
- **动效等级响应**：遵循 `MotionLevel` 或全局 `ArcThemeManager.MotionLevel`。在 `Reduced` 与 `Off` 模式下直接跳过弹簧过冲并立即同步数值，同时在配置了延迟时仍保留便于识别的停留窗口。

## 无障碍与键盘

- **ARIA 语义**：标题栏圆环具有 `role="progressbar"` 及完整的 `aria-label`、`aria-valuemin`、`aria-valuemax`、`aria-valuenow` 和 `aria-valuetext`；步骤列表使用 `role="list"`；折叠按钮暴露 `aria-expanded`；状态变化会更新礼貌播报文本 `StatusMessage`。
- **惰性挂载焦点安全**：折叠后的主体与未展开的已完成分组不会挂载到 DOM 中，防止键盘焦点落入不可见元素。
- **窄屏自适应标题栏**：当组件宽度不超过 `380 px` 时，折叠按钮自动隐藏文字仅保留下拉箭头，同时完整保留 `aria-label`（`Strings.ShowChecklist` / `Strings.HideChecklist`）。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在复选框、步骤标题按钮、行动按钮、标题栏折叠/关闭按钮以及已完成分组切换按钮之间移动焦点。 |
| `Enter` / `Space` | 激活当前聚焦的复选框、步骤标题、行动按钮或分组折叠开关。 |
| `ArrowDown` | 将焦点移至下一个未完成步骤标题（到达末尾后循环至首项）。 |
| `ArrowUp` | 将焦点移至上一个未完成步骤标题（到达首项后循环至末项）。 |
| `Home` | 跳转至第一个未完成步骤标题。 |
| `End` | 跳转至最后一个未完成步骤标题。 |

## API 参考

`OnboardingChecklist` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Get started"` | 存在未完成步骤时显示的卡片标题。 |
| `DoneTitle` | `string` | `"You’re all set"` | 全部步骤完成且开启 `UseDoneTitle` 时显示的标题。 |
| `UseDoneTitle` | `bool` | `true` | 全部完成后是否自动将标题切换为 `DoneTitle`。 |
| `Subtitle` | `string?` | `null` | 标题下方的静态副标题；为 `null` 时显示动态滚动计数。 |
| `Steps` | `IReadOnlyList<OnboardingStep>` | `[]` | 有序引导步骤集合。 |
| `CompletedIds` | `IReadOnlyCollection<string>?` | `null` | 受控的已完成步骤 ID 集合；为 `null` 时由组件内部管理完成状态。 |
| `GroupCompleted` | `bool` | `true` | 是否在停留期结束后将已完成步骤收纳进可折叠的 `N completed` 分组。 |
| `SettleDelayMs` | `int` | `720` | 勾选步骤显示删除线并停留的毫秒数；设为 `0` 可立即收纳。 |
| `DefaultCollapsed` | `bool` | `false` | `IsHidden` 为 `null` 时是否默认折叠主体。 |
| `IsHidden` | `bool?` | `null` | 受控折叠状态；非空时覆盖内部折叠状态。 |
| `Dismissible` | `bool` | `false` | 是否在标题栏右侧显示关闭（`X`）按钮。 |
| `CompletedMessage` | `string` | `"All set! You completed every onboarding step."` | 所有步骤完成后显示的完成横幅文案。 |
| `Strings` | `OnboardingChecklistStrings` | `Default` | 用于本地化的界面文案与屏幕阅读器播报模板。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选实例级动效等级覆盖；默认跟随 `ArcThemeManager`。 |
| `StepToggled` | `Action<string, bool>?` | `null` | 任意步骤完成状态变更时触发，参数为 `(stepId, isCompleted)`。 |
| `CompletedChanged` | `Action<IReadOnlyList<string>>?` | `null` | 完成状态变更后按步骤顺序回传已完成 ID 列表。 |
| `StepAction` | `Action<OnboardingStep>?` | `null` | 点击步骤内联行动按钮（或 `AsyncAction` 执行成功后）触发。 |
| `HiddenChanged` | `Action<bool>?` | `null` | 用户切换主体折叠状态时触发。 |
| `OnDismiss` | `Action?` | `null` | 用户点击标题栏关闭按钮时触发。 |
| `OnReady` | `Action<OnboardingChecklist>?` | `null` | 组件首次挂载完成时触发的生命周期回调。 |
| `Class` | `string?` | `null` | 合并到根卡片的附加 Tailwind/Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根节点的未匹配属性字典。 |
| `IsComplete` | `bool` | `false` | 只读属性，表示所有步骤是否均已完成。 |
| `CompletedStepIds` | `IReadOnlyList<string>` | `[]` | 只读属性，按步骤顺序返回当前已完成的步骤 ID 列表。 |
| `ExpandedStepId` | `string?` | `null` | 只读属性，当前展开引导内容的步骤 ID。 |
| `IsCompletedGroupOpen` | `bool` | `false` | 只读属性，已完成步骤分组当前是否处于展开状态。 |
| `StatusMessage` | `string` | `""` | 只读属性，最近一次生成的状态播报文本。 |

## 配套类型

### `OnboardingStep`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于追踪完成状态、收纳计时与焦点恢复的稳定唯一标识。 |
| `Title` | `string` | `—` | 步骤可见标题。 |
| `Description` | `string?` | `null` | 步骤展开时显示的引导说明。 |
| `Completed` | `bool` | `false` | 非受控模式下的初始完成标记。 |
| `ActionLabel` | `string?` | `null` | 可选内联行动按钮文案。 |
| `OnAction` | `Action?` | `null` | 点击内联行动按钮时触发的同步回调。 |
| `EstimatedTime` | `string?` | `null` | 可选预计耗时标签（例如 `"2 min"`）。 |
| `AsyncAction` | `Func<Task>?` | `null` | 异步行动委托：运行期间展示加载指示，成功后自动勾选步骤，异常时就地显示错误并支持重试。 |

### `OnboardingChecklistStrings`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Show` | `string` | `"Show"` | 折叠状态下展开按钮的可见文本。 |
| `Hide` | `string` | `"Hide"` | 展开状态下折叠按钮的可见文本。 |
| `ShowChecklist` | `string` | `"Show checklist"` | 展开按钮的 `aria-label` 无障碍名称。 |
| `HideChecklist` | `string` | `"Hide checklist"` | 折叠按钮的 `aria-label` 无障碍名称。 |
| `CountFormat` | `string` | `"of {0} done"` | 标题下方滚动计数后的后缀模板（`{0}` 为总步骤数）。 |
| `Completed` | `string` | `"completed"` | 已完成分组标题行数字后的文本。 |
| `Progress` | `string` | `"Setup progress"` | 标题栏环形进度的 `aria-label`。 |
| `ProgressFormat` | `string` | `"{0} of {1} steps done"` | 环形进度的 `aria-valuetext` 朗读格式。 |
| `OpenSteps` | `string` | `"Steps to do"` | 未完成步骤列表的无障碍标签。 |
| `CompletedSteps` | `string` | `"Completed steps"` | 已完成步骤列表的无障碍标签。 |
| `StepDoneFormat` | `string` | `"{0} done. {1} of {2} complete."` | 勾选步骤时的播报模板（`{0}` 标题，`{1}` 已完成数，`{2}` 总数）。 |
| `StepUndoneFormat` | `string` | `"{0} marked as not done. {1} of {2} complete."` | 取消勾选步骤时的播报模板。 |
| `AllDoneFormat` | `string` | `"All {0} steps done."` | 全部步骤完成时的播报模板。 |
| `ActionFailed` | `string` | `"That didn’t work. Try again."` | 当 `AsyncAction` 抛出无消息异常时的默认提示文案。 |

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果、笔画绘制与平滑过渡。 |
| `Reduced` | `1` | 减弱动效：避免空间位移并直接收束弹簧状态。 |
| `Off` | `2` | 关闭动效：所有状态切换立即生效，不播放动画。 |

## 相关组件

- [Wizard](/arc/wizard)：支持同步/异步校验、步骤锁定与异步提交流程的多步向导编排器。
- [Stepper](/arc/stepper)：适用于严格顺序流程的横向或纵向步骤指示器。
- [Progress ring](/arc/progress-ring)：用于标题栏与紧凑状态位的独立环形进度指示器。
- [Progress](/arc/progress)：支持确定与不确定模式的线性进度条。
- [Accordion](/arc/accordion)：无完成度追踪的内容折叠面板。

## 源码

- `src/AwA.Arc.Primitives/Progress/OnboardingChecklist.cs`
- NuGet 包：`AwAUI.Arc`

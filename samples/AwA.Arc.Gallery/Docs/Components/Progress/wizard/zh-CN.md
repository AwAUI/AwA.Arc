---
title: "向导"
summary: "多步骤流程编排器，封装 Stepper 并提供同步/异步校验、可取消提交、步骤跳过与锁定，以及人民币大写格式化工具 ChineseCurrencyFormatter。"
---

<Demo name="Multi-step workflow wizard" />

## 何时使用

`Wizard` 在 [Stepper](/arc/stepper) 之上封装了完整的向导编排能力，统一管理步骤内容渲染、同步与可取消异步校验、步骤锁定与跳过、底部 `Back` / `Skip` / `Next` / `Finish` / `Cancel` 操作栏，以及异步提交生命周期（`WizardState`：`Idle`、`Validating`、`Submitting`、`Error`、`Completed`）。

- **工作区或租户开通流程**：引导管理员依次填写基础资料、跳过可选配置（`CanSkip = true`）并在最后一步通过 `OnFinishAsync` 执行异步开通。
- **需要服务端校验的表单流**：配置 `ValidateAsync`（`Func<CancellationToken, Task<string?>>`）在翻页前验证域名或税号；用户点击“返回”或“取消操作”时会自动取消正在运行的 `CancellationTokenSource`。
- **强顺序合规审批流程**：为前置未完成时的后续步骤设置 `IsLocked = true` 并保持 `Linear = true`，防止用户越级跳转。
- **受控或命令式导航**：通过 `ActiveIndex` 与 `ActiveIndexChanged` 同步外部状态，或从代码中直接调用 `NextAsync()`、`Back()`、`Skip()`、`GoToAsync(index)`、`FinishAsync()` 与 `CancelPendingOperation()`。

## 何时不用

- **仅需展示步骤进度而不接管按钮栏**：页面已自带表单容器和翻页按钮时，请直接使用 [Stepper](/arc/stepper)。
- **不限先后顺序的引导任务**：允许用户自由勾选或折叠收起的初始化清单，请使用 [Onboarding checklist](/arc/onboarding-checklist)。
- **可自由切换的平级表单分区**：无需步骤校验门控的多区块表单，请使用 [Form](/arc/form)、[Multi-step form](/arc/multi-step-form) 或 [Tabs](/arc/tabs)。
- **数据文件导入映射向导**：专用的文件上传、列映射与行校验流程，请使用 [Import wizard](/arc/import-wizard)。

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

<Wizard Steps="@_steps"
        Vertical="false"
        Linear="true"
        OnFinishAsync="SubmitWorkspaceAsync"
        CompletedContent="@_doneView"
        Class="w-full max-w-2xl" />
```

### 命令式 C# 用法

```csharp
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwAUI.UI;

var wizard = new Wizard
{
    Class = "w-full max-w-2xl",
    Steps =
    [
        new("account", "账号信息", () => new Text("输入组织名称"))
        {
            Description = "基础资料",
            Validate = () => string.IsNullOrWhiteSpace(orgName) ? "组织名称不能为空。" : null,
        },
        new("options", "可选配置", () => new Text("配置通知偏好"))
        {
            Description = "可跳过",
            CanSkip = true,
        },
        new("review", "确认提交", () => new Text("核对配置并完成创建"))
        {
            Description = "最终确认",
        },
    ],
    OnFinishAsync = async ct =>
    {
        await ProvisionWorkspaceAsync(ct);
        return new WizardSubmitResult(true);
    },
    CompletedContent = new Text("所有步骤已成功完成。"),
};
```

### ChineseCurrencyFormatter 人民币大写工具

`AwA.Arc` 同包附带零反射的人民币大写金额格式化工具 `ChineseCurrencyFormatter`（支持 `零壹贰叁肆伍陆柒捌玖`、`拾佰仟万亿`、`元角分整`、`负`），可与财务表单中的 [Money input](/arc/money-input) 和 [Record editor](/arc/record-editor) 配合使用。四舍五入后为零的金额始终返回 `"零元整"`（不会出现 `"负零元整"`）。

<Demo name="ChineseCurrencyFormatter helper" />

```csharp
using AwA.Arc;

string standard = ChineseCurrencyFormatter.Format(1234.56m);
// -> "壹仟贰佰叁拾肆元伍角陆分"

string prefixed = ChineseCurrencyFormatter.Format(-123.45m, includeCurrencyPrefix: true);
// -> "人民币负壹佰贰拾叁元肆角伍分"
```

### 结构与生命周期状态

1. **可选头部（`arc-wizard-header`）**：设置 `Header` 时渲染在步骤条上方。
2. **步骤条与内容面板（`arc-wizard-body`）**：默认纵向排列顶部 `Stepper` 与活动步骤面板（`arc-wizard-panel`）；设置 `Vertical="true"` 时在中等及以上视口切换为左右分栏（`md:flex-row`）。
3. **内联错误提示（`arc-wizard-error`）**：当 `Validate`、`ValidateAsync` 或 `OnFinishAsync` 返回错误消息或抛出异常时，在面板内显示 `role="alert"` 危险提示条。
4. **异步忙碌状态（`arc-wizard-busy`）**：执行异步校验或提交期间，显示 `ArcSpinner` 与 `ValidatingLabel`（`"Validating..."`）或 `SubmittingLabel`（`"Submitting..."`），并设置 `aria-live="polite"` 与 `aria-busy="true"`。
5. **底部操作栏（`arc-wizard-footer`）**：左侧包含可选 `FooterExtra` 与 `Cancel`/`Cancel operation`（Ghost 按钮）；右侧包含 `Back`（Secondary）、条件显示的 `Skip`（`ShowSkipButton && currentStep.CanSkip`）及 `Next`/`Finish`（Primary）。
6. **完成视图（`arc-wizard-completed`）**：`OnFinishAsync` 成功返回（或未设 `OnFinishAsync` 时执行 `OnFinish`）后，状态切换为 `WizardState.Completed`，展示 `CompletedContent` 并隐藏底部操作栏。

### 组合与设计令牌

`Wizard` 支持通过 `Class` 与 `Rest`（`[CaptureUnmatchedAttributes]`）向 `role="region"` 根卡片传递样式与属性，内部使用 `--arc-control-md`、`--arc-foreground`、`--arc-background`、`--arc-surface`、`--arc-surface-muted`、`--arc-border`、`--arc-border-subtle`、`--arc-danger`、`--arc-danger-subtle`、`--arc-secondary` 与 `--arc-focus-ring`。

### 最佳实践

- **在 `ValidateAsync` 与 `OnFinishAsync` 中传入并尊重 `CancellationToken`**：点击 `Back`、`Skip`、`Cancel` 或组件卸载时会立即取消当前 `CancellationTokenSource`，确保过期请求不会影响新步骤。
- **为每个 `WizardStep` 指定稳定的 `Id`**：步骤访问记录、锁定/跳过状态以及面板键值（`wizard-step-{Id}`）均依赖 `WizardStep.Id`。
- **借助 `OnEnter` 与 `OnLeave` 同步草稿**：在切入和离开步骤时保存或清理临时表单状态，保持校验回调纯洁。

## 动效

- **内嵌 Stepper 动效**：步骤序号与图标切换（`ArcBlurSwap`）、完成对勾笔画（`ArcStrokeDraw`）以及步骤连接线填充均遵循 `ArcThemeManager.MotionLevel`。
- **忙碌旋转与禁用反馈**：在 `Validating` 与 `Submitting` 状态期间，`ArcSpinner` 指示异步进行中，且主操作按钮自动进入禁用忙碌状态防止重复提交。

## 无障碍与键盘

- **区域与忙碌语义**：根容器使用 `role="region"`、`aria-label`（取自 `AriaLabel`，默认 `"Wizard"`）、`data-state`、`data-orientation`，异步期间附加 `aria-busy="true"`。
- **错误与礼貌播报**：校验与提交错误通过 `role="alert"` 展示；步骤切换、跳过、取消和异步状态会更新隐藏的 `role="status"` `aria-live="polite"` 区域（`arc-wizard-live`）。
- **键盘操作**：当 `AllowStepClick="true"` 且目标步骤未锁定时，步骤指示器及底部所有操作按钮（`Cancel`、`Back`、`Skip`、`Next`/`Finish`）均为标准 `<button type="button">`，支持 `Tab`/`Shift+Tab` 聚焦与 `Enter`/`Space` 触发。

## API 参考

`Wizard` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<WizardStep>` | `[]` | 有序步骤定义列表，含内容工厂、校验器与跳过/锁定配置。 |
| `ActiveIndex` | `int?` | `null` | 受控的当前激活步骤索引（从零开始）。 |
| `DefaultActiveIndex` | `int` | `0` | 非受控模式下的初始步骤索引。 |
| `Vertical` | `bool` | `false` | 为 `true` 时在中等及以上视口将步骤条与内容面板左右并排展示。 |
| `AllowStepClick` | `bool` | `true` | 是否允许直接点击步骤条中的可达步骤进行跳转。 |
| `Linear` | `bool` | `true` | 为 `true` 时禁止点击跳转到尚未通过前置步骤验证的后续步骤。 |
| `ShowCancelButton` | `bool` | `true` | 是否在操作栏左侧显示 `Cancel`（忙碌时为 `Cancel operation`）按钮。 |
| `ShowSkipButton` | `bool` | `true` | 当当前步骤 `CanSkip = true` 时是否显示 `Skip` 按钮。 |
| `Header` | `Node?` | `null` | 渲染在步骤条上方的可选头部节点。 |
| `FooterExtra` | `Node?` | `null` | 渲染在底部操作栏左侧的可选附加节点。 |
| `CompletedContent` | `Node?` | `null` | 最终提交成功后（`WizardState.Completed`）显示的可选完成视图。 |
| `AriaLabel` | `string` | `"Wizard"` | 向导 `region` 根容器的无障碍标签。 |
| `BackLabel` | `string` | `"Back"` | 上一步按钮文案。 |
| `NextLabel` | `string` | `"Next"` | 下一步按钮文案。 |
| `SkipLabel` | `string` | `"Skip"` | 跳过按钮文案。 |
| `FinishLabel` | `string` | `"Finish"` | 最后一个未锁定步骤上的完成按钮文案。 |
| `CancelLabel` | `string` | `"Cancel"` | 空闲状态下取消按钮文案。 |
| `CancelOperationLabel` | `string` | `"Cancel operation"` | 异步校验或提交期间取消操作按钮文案。 |
| `ValidatingLabel` | `string` | `"Validating..."` | 异步校验进行中显示的状态文案。 |
| `SubmittingLabel` | `string` | `"Submitting..."` | 异步提交进行中显示的状态文案。 |
| `ActiveIndexChanged` | `Action<int>?` | `null` | 当前激活步骤索引变更时触发的回调。 |
| `OnFinishAsync` | `Func<CancellationToken, Task<WizardSubmitResult>>?` | `null` | 最后一步校验通过后执行的最终异步提交委托。 |
| `OnFinish` | `Action?` | `null` | 流程成功完成时触发的同步回调。 |
| `OnCancel` | `Action?` | `null` | 空闲状态下点击取消按钮时触发的回调。 |
| `OnStepChanged` | `Action<int, int>?` | `null` | 步骤切换时触发的回调，参数为 `(previousIndex, nextIndex)`。 |
| `OnStepSkipped` | `Action<int>?` | `null` | 用户跳过可选步骤时触发，参数为被跳过的步骤索引。 |
| `OnReady` | `Action<Wizard>?` | `null` | 组件挂载就绪后触发的生命周期回调。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加 Tailwind/Arc 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根节点的未匹配属性字典。 |
| `CurrentState` | `WizardState` | `Idle` | 只读生命周期状态：`Idle`、`Validating`、`Submitting`、`Error` 或 `Completed`。 |
| `CurrentIndex` | `int` | `0` | 只读当前步索引（已钳位）。 |
| `CurrentError` | `string?` | `null` | 只读当前校验或提交错误信息。 |

## 配套类型

### `WizardState`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 空闲等待用户输入或导航，无运行中的异步操作。 |
| `Validating` | `1` | 正在执行 `WizardStep.ValidateAsync` 异步校验。 |
| `Submitting` | `2` | 正在执行 `Wizard.OnFinishAsync` 最终异步提交。 |
| `Error` | `3` | 步骤校验或最终提交返回错误消息或抛出异常。 |
| `Completed` | `4` | 最终提交成功，已进入完成视图（若配置了 `CompletedContent`）。 |

### `WizardStep`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 必填的非空白步骤唯一标识，用于追踪访问、状态与面板键值。 |
| `Title` | `string` | `—` | 显示在内置 `Stepper` 中的步骤标题。 |
| `Description` | `string?` | `null` | 可选步骤副标题，显示在 `Stepper` 标题下方。 |
| `Icon` | `Node?` | `null` | 透传给 `StepItem.Icon` 的可选自定义图标节点。 |
| `HasWarning` | `bool` | `false` | 为 `true` 时在步骤上显示警告状态指示，直到解除或被覆盖。 |
| `CanSkip` | `bool` | `false` | 允许用户点击 `Skip` 按钮跳过当前步骤而不触发校验。 |
| `IsLocked` | `bool` | `false` | 锁定该步骤，在解锁前禁止进入或点击跳转。 |
| `Content` | `Func<Node>` | `—` | 渲染当前步骤主体内容的工厂委托。 |
| `Validate` | `Func<string?>?` | `null` | 可选同步校验函数，通过返回 `null`，失败返回错误消息。 |
| `ValidateAsync` | `Func<CancellationToken, Task<string?>>?` | `null` | 可选异步校验函数，通过返回 `null`，失败返回错误消息。 |
| `OnEnter` | `Action?` | `null` | 进入该步骤时触发的回调。 |
| `OnLeave` | `Action?` | `null` | 离开该步骤时触发的回调。 |

### `WizardSubmitResult`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Success` | `bool` | `false` | 指示最终提交是否成功（`true` 成功，`false` 失败）。 |
| `ErrorMessage` | `string?` | `null` | 当 `Success` 为 `false` 时在步骤内联警告条中显示的错误消息。 |

## 相关组件

- [Stepper](/arc/stepper)：`Wizard` 内部封装的横向或纵向步骤指示器。
- [Onboarding checklist](/arc/onboarding-checklist)：适合非严格顺序引导任务的可折叠清单卡片。
- [Multi-step form](/arc/multi-step-form)：预组合的多步骤表单区块。
- [Import wizard](/arc/import-wizard)：面向文件上传与列映射的专用导入向导区块。
- [Money input](/arc/money-input)：与 `ChineseCurrencyFormatter` 配套使用的货币金额输入框。

## 源码

- `src/AwA.Arc.Primitives/Progress/Wizard.cs`
- `src/AwA.Arc.Primitives/SpecialInputs/ChineseCurrencyFormatter.cs`
- NuGet 包：`AwAUI.Arc`

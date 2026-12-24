---
title: "步骤条"
summary: "支持横向与纵向布局的多步骤流程指示器，配备平滑连接线、自定义图标与单步状态覆盖。"
---

<Demo name="Checkout" />

## 何时使用

`Stepper` 用于呈现固定步骤序列中的当前位置以及已完成、警告、跳过或失败状态。适合放置在多步结账页顶部、发布流水线面板或抽屉侧栏中，由页面或 [Wizard](/arc/wizard) 编排器负责具体表单内容与流转校验。

- **电商与订阅结账**：展示 `Account`、`Tokens`/`Shipping`、`Review` 与 `Launch` 等阶段，传入 `OnStepClick` 后支持点击返回已完成的步骤。
- **发布流水线与运维检查清单**：在窄侧栏中开启 `Vertical="true"` 切换为纵向布局，并通过 `StepStatus.Error` 或 `StepStatus.Warning` 在失败步骤上精准标红或提示。
- **实名认证与合规审批**：以 `ArcStrokeDraw` 对勾动效和 `aria-current="step"` 清晰传达严格的先后顺序。
- **自定义步骤图标**：需要领域图标辅助理解步骤语义时，可通过 `StepItem.Icon` 替换默认的序号与状态图标。

## 何时不用

- **需要完整表单校验与异步提交编排**：请使用 [Wizard](/arc/wizard)，它内置了 `Stepper` 并自动管理 `Back`/`Next`/`Skip`/`Finish`、异步校验取消与错误提示横幅。
- **允许按任意顺序完成的初始化清单**：请使用 [Onboarding checklist](/arc/onboarding-checklist)。
- **无先后顺序约束的平级内容切换**：请使用 [Tabs](/arc/tabs)。
- **连续百分比进度展示**：文件上传或数据导入等单一比例进度，请使用 [Progress](/arc/progress)。
- **按时间记录的历史动态流**：审计日志或工单回复记录请使用 [Timeline](/arc/timeline)。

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

<Stepper ActiveIndex="@_step.Value"
         OnStepClick="idx => _step.Value = idx"
         Steps="@_steps" />

@code {
    readonly State<int> _step = new(1);
    IReadOnlyList<StepItem> _steps =>
    [
        new StepItem("账号", "工作区基础信息"),
        new StepItem("令牌", "强调色与密度"),
        new StepItem("核对", "确认配置项"),
        new StepItem("发布", "正式上线"),
    ];
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var pipeline = new Stepper
{
    Vertical = true,
    ActiveIndex = 2,
    Class = "max-w-sm",
    Steps =
    [
        new StepItem("编译产物", "耗时 4.2s 完成"),
        new StepItem("单元测试", "184 通过，0 失败"),
        new StepItem("签名发布包", "证书已过期，需先续期", StepStatus.Error),
        new StepItem("推送制品", "等待签名完成") { IsDisabled = true },
    ],
};
```

### 纵向布局与错误状态

设置 `Vertical="true"` 可从横向顶部轨道（`data-orientation="horizontal"`）切换为纵向时间线轨道（`data-orientation="vertical"`）。任意步骤均可通过 `StepItem.Status` 显式指定 `StepStatus.Error` 或 `StepStatus.Warning` 来覆盖基于 `ActiveIndex` 的自动推导。

<Demo name="Vertical with Error" />

### 结构与状态推导

1. **步骤指示圆环（`arc-step-indicator`）**：`32 px`（`size-8`）圆形徽标内部嵌套 `ArcBlurSwap`（`ArcSwapMode.Pop`）；当提供 `StepItem.Icon` 时渲染自定义图标，否则按状态渲染 `ArcStrokeDraw` 对勾（`Completed`）、告警三角（`Warning`）、跳过箭头（`Skipped`）、错误叉号（`Error`）或等宽数字序号（`Pending`/`Active`）。
2. **连接线轨道（`arc-stepper-connector`）**：相邻步骤间的 `2 px` 横向（`h-0.5 flex-1`）或纵向（`w-0.5 flex-1`）连接轨，当前一步处于 `Completed` 时内部 `arc-stepper-connector-fill` 会通过 `scaleX(1)` / `scaleY(1)` 填充强调色。
3. **标题与说明**：`StepItem.Title` 根据 `StepStatus` 自动切换字重与语义颜色（`Skipped` 带删除线，`Error` 为危险色），下方附带弱化的 `Description` 说明文案。
4. **自动与显式状态规则**：当 `StepItem.Status` 为 `null` 时，索引小于 `ActiveIndex` 的步骤自动解析为 `Completed`，等于的解析为 `Active`，大于的解析为 `Pending`。

### 组合与设计令牌

`Stepper` 支持通过 `Class` 向 `role="list"` 根容器追加样式，内部引用 `--arc-accent`、`--arc-accent-foreground`、`--arc-accent-subtle`、`--arc-warning`、`--arc-warning-subtle`、`--arc-danger`、`--arc-border`、`--arc-border-strong`、`--arc-surface`、`--arc-surface-muted`、`--arc-foreground`、`--arc-secondary`、`--arc-muted` 与 `--arc-focus-ring`。

### 最佳实践

- **保持步骤标题简短**：标题使用 1 到 2 个短词（如 `"Account"`、`"Review"`），把详细说明放到 `StepItem.Description` 中，避免横向排版错位。
- **锁定不可跳转的步骤**：开启 `OnStepClick` 时，对尚未开放跳转的步骤设置 `IsDisabled = true`。
- **在出错步骤原地提示原因**：为失败步骤设置 `StepStatus.Error` 并将具体修复指引写入 `Description`。

## 动效

- **连接线平滑填充**：当上一步变为 `Completed` 时，连接线 `transform`（横向 `scaleX`、纵向 `scaleY`）使用 `--ease-arc-smooth` 在 `717 ms` 内完成填充。
- **指示器弹入与对勾绘制**：圆环颜色与边框在 `467 ms` `--ease-arc-snappy` 下过渡，`ArcBlurSwap`（`ArcSwapMode.Pop`）切换图标，`Completed` 状态通过 `ArcStrokeDraw`（`ArcSpring.Snappy`）绘制对勾笔画。
- **按压反馈**：提供 `OnStepClick` 时，可点击步骤按钮应用 `arc-press-97` 按压缩放，并整体遵循 `ArcThemeManager.MotionLevel`。

## 无障碍与键盘

- **列表与当前步骤语义**：根容器使用 `role="list"`（`data-slot="arc-stepper"`），每个步骤项使用 `role="listitem"` 与 `data-status`；当前步骤标记 `aria-current="step"`，禁用步骤标记 `aria-disabled="true"`。
- **装饰性连接线隐藏**：步骤间的连接线带有 `aria-hidden="true"`，避免读屏器播报冗余元素。
- **键盘交互**：当设置了 `OnStepClick` 且步骤未禁用时，步骤渲染为 `<button type="button">`，支持 `Tab` / `Shift+Tab` 聚焦与 `Enter`/`Space` 触发，聚焦时显示 `focus-visible:ring-2 focus-visible:ring-focus-ring`；未设置 `OnStepClick` 时为只读非聚焦列表。

## API 参考

`Stepper` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<StepItem>?` | `null` | 有序步骤项集合。 |
| `ActiveIndex` | `int` | `0` | 当前激活步骤的从零开始索引（当 `StepItem.Status` 为 `null` 时用于状态推导）。 |
| `OnStepClick` | `Action<int>?` | `null` | 点击步骤时触发并回传索引的回调；设置后启用的步骤变为可交互按钮。 |
| `Vertical` | `bool` | `false` | 为 `true` 时从横向顶部轨道切换为纵向时间线轨道。 |
| `Class` | `string?` | `null` | 合并到根容器上的附加 Tailwind/Arc 类名。 |

## 配套类型

### `StepItem`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 步骤指示器旁显示的主标题。 |
| `Description` | `string?` | `null` | 可选的辅助说明或错误提示文本。 |
| `Status` | `StepStatus?` | `null` | 显式覆盖该步骤的状态；为 `null` 时由 `ActiveIndex` 自动推导。 |
| `Icon` | `Node?` | `null` | 渲染在指示圆环内的可选自定义图标节点。 |
| `IsDisabled` | `bool` | `false` | 即使设置了 `OnStepClick`，也禁止点击该步骤并降低透明度。 |

### `StepStatus`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pending` | `0` | 尚未开始的后续步骤，以弱化底色显示序号。 |
| `Active` | `1` | 当前进行中的步骤，显示强调色边框、光环与 `aria-current="step"`。 |
| `Completed` | `2` | 已完成步骤，显示强调色填充、绘制对勾并点亮后续连接线。 |
| `Warning` | `3` | 需要注意的步骤，显示警告底色与三角告警图标。 |
| `Skipped` | `4` | 已跳过的可选步骤，显示虚线边框、跳过图标与删除线标题。 |
| `Error` | `5` | 发生错误的步骤，显示危险色填充、叉号图标与红色标题。 |

## 相关组件

- [Wizard](/arc/wizard)：基于 `Stepper` 封装的多步向导编排器，支持同步/异步校验与异步提交。
- [Onboarding checklist](/arc/onboarding-checklist)：适用于非严格顺序的折叠引导清单。
- [Progress](/arc/progress)：用于连续百分比进度的线性进度条。
- [Timeline](/arc/timeline)：按时间顺序记录历史事件的时间线。
- [Tabs](/arc/tabs)：用于平级视图自由切换的选项卡。

## 源码

- `src/AwA.Arc.Primitives/Progress/Stepper.cs`
- NuGet 包：`AwAUI.Arc`

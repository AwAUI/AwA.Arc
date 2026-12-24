---
title: "交互式引导导览"
summary: "带弹簧进度圆环的角落清单，可飞向应用中的真实控件并形变为锚定导览气泡与虹膜聚光灯，支持跳过后继续。"
---

<Demo name="Onboarding tour" />

## 何时使用

`OnboardingTour` 提供完整的自包含首次运行导览体验：右下角悬浮清单（`Get started`）内置弹簧进度圆环与手绘对勾动画，点击开始后外壳会物理飞向目标 `data-tour` 控件并形变为锚定提示气泡，同时 `DrawingSurface` 虹膜聚光灯平滑收缩聚焦到真实工作区按钮上。用户直接点击被高亮的工作区按钮（`New project`、`Invite`、`Connect repo` 或 `Status` 筛选器）即可完成对应步骤、显示短暂的 `Done` 反馈并自动推进；点击跳过或按 `Escape` 则回到角落清单并切换为 `Resume`。

- **手把手产品导览**：通过不拦截鼠标事件的聚光灯遮罩（`pointer-events-none`），让用户直接操作真实控件而非观看静态幻灯片。
- **可最小化与断点续导的角落清单**：支持将清单折叠为 `44px` 高的迷你进度胶囊、点击 `"Show me"` 跳转指定步骤，或在跳过后从上次位置继续。
- **支持自定义步骤与进度上报**：通过 `Steps`（`TourStep`）和 `DefaultCompleted` 配置步骤序列，并通过 `OnProgress`、`OnSkip` 持久化引导状态。

## 何时不用

- **仅需四段静态插画概念介绍**：若界面上没有需要聚光灯高亮的实时控件，请使用 [Onboarding illustration](/arc/onboarding-illustration)。
- **不需要工作区背景与聚光灯的纯任务清单**：请使用 [Onboarding checklist](/arc/onboarding-checklist)。
- **分步收集结构化表单输入**：请使用 [Multi-step form](/arc/multi-step-form)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<OnboardingTour DefaultCompleted='@(["create"])'
                OnProgress="@HandleProgress"
                OnSkip="@HandleSkip" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var tour = new OnboardingTour
{
    Steps =
    [
        new("create", "Create your first project", "Spin up a workspace for specs and previews.", "create"),
        new("invite", "Invite your teammates", "Bring collaborators in to review diffs together.", "invite"),
        new("connect", "Connect a repository", "Link Git so pull requests publish live previews.", "connect"),
        new("filter", "Filter active work", "Narrow the project list by release stage.", "filter"),
    ],
    DefaultCompleted = ["create"],
    OnProgress = completedIds => telemetry.SaveCompletedSteps(completedIds),
    OnSkip = stepId => telemetry.TrackTourSkipped(stepId),
};
```

### 结构与形态切换

`OnboardingTour` 在示例工作区与聚光灯 `DrawingSurface` 之上，通过同一个形变外壳（`arc-onboarding-tour-shell`）呈现三种形态：

1. **清单卡片（`Card` 模式）**：包含 `34px` `DrawingSurface` 进度圆环、`"Get started"`（全部完成后为 `"You're all set"`）、使用 `AnimatedCounter` 的完成计数、最小化按钮、带 `18x18` 绘制对勾与 `"Show me"` 入口的步骤列表，以及 `"Start tour"` / `"Resume"` / `"Restart tour"` 底部按钮。
2. **最小化胶囊（`Minimized` 模式）**：收缩为 `44px` 高的角落胶囊，展示 `24px` 进度圆环、`"X of N"`（或 `"All set"`）与展开箭头。
3. **锚定导览气泡（`Tour` 模式）**：实时测量 `[data-tour="<Target>"]` 元素坐标，自动放置在目标上方或下方，将虹膜聚光灯以 `6px` 边距收拢至目标，并展示 `"Step X of N"`、标题与正文、操作提示（完成后显示 `"Done! Moving to the next step..."`）、`"Skip"` 及 `"Mark done"` / `"Next"` / `"Finish"`。

### 响应式断点

- **宽度小于 `700px`**：自动隐藏左侧示例工作区侧边栏（`_hideSidebar`），确保主工作区中的所有 `data-tour` 目标始终可见。
- **宽度小于 `520px`**：页头与工具栏按钮（`Invite`、`New project`、`Connect repo`、`Status`）及 KPI 网格切换为紧凑图标/精简布局（`_compactHeader`），边缘留白由 `16px` 收紧为 `12px`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **零重建 60 Hz `UIClock` 驱动**：`OnboardingTourMotionEngine` 使用阻尼弹簧（`ArcMotionPresets.Morph` / `ArcMotionPresets.Smooth`）直接更新外壳坐标与圆角（`X`、`Y`、`Width`、`Height`、`BorderRadius`）、虹膜遮罩区域、进度圆环弧度以及每行 `18x18` 对勾笔画，动画期间零 DOM 重建。
- **动效等级响应**：遵循 `ArcThemeManager.MotionLevel`——**Full** 启用物理弹簧形变与 `0.56s` 完成停顿后自动推进；**Reduced** 使用 `0.35 -> 1.0` 透明度交叉淡入（`0.16s` 停顿）而不发生空间位移；**Off** 立即切换所有几何与状态。

## 无障碍与键盘

- **语义角色**：外壳在 `role="region"`（`"Onboarding checklist"` / `"Onboarding checklist (minimized)"`）与 `role="dialog"`（`aria-modal="false"`、`aria-label="Onboarding tour: {Title}"`）之间切换；进度圆环具备 `role="progressbar"` 及 `aria-valuemin`、`aria-valuemax`、`aria-valuenow`、`aria-valuetext`。
- **步骤列表与状态播报**：步骤列表采用 `role="list"` / `role="listitem"` 并标注完成状态；内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）播报步骤开启、完成、折叠/展开以及跳过/继续提示。
- **焦点与键盘操作**：进入导览步骤时焦点自动移至气泡主按钮（`_tooltipPrimaryBtnRef`），同时聚光灯层保持 `pointer-events-none`，确保底层工作区按钮仍可被键盘和指针正常触发。

| 按键 | 操作 |
| --- | --- |
| `Escape` | 在 `Tour` 模式下跳过当前步骤、收回到角落清单卡片，并触发 `OnSkip`。 |
| `Tab` / `Shift+Tab` | 在工作区控件（含 `data-tour` 目标）与外壳内的交互按钮之间移动。 |
| `Enter` / `Space` | 激活当前获得焦点的清单、气泡或工作区按钮。 |

## API 参考

`OnboardingTour` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultCompleted` | `IReadOnlyList<string>?` | `null` | 导览加载前即已完成的步骤 ID 列表（会与 `Done = true` 的步骤合并）。 |
| `Steps` | `IReadOnlyList<TourStep>?` | `null` | 按顺序排列的导览步骤集合，用于匹配 `data-tour` 目标；默认使用内置四步工作区导览（`create`、`invite`、`connect`、`filter`）。 |
| `OnProgress` | `Action<IReadOnlyList<string>>?` | `null` | 任一步骤完成时触发，传入按顺序排列的已完成步骤 ID 列表。 |
| `OnSkip` | `Action<string>?` | `null` | 在导览模式下点击跳过或按 `Escape` 时触发，传入当前停留的步骤 ID。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `TourStep` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 步骤唯一标识，用于 `DefaultCompleted`、`OnProgress` 与 `OnSkip`。 |
| `Title` | `string` | `—` | 同时展示在清单行和锚定导览气泡中的简短标题。 |
| `Body` | `string` | `—` | 导览气泡中解释该操作价值的说明文字。 |
| `Target` | `string` | `—` | 对应工作区控件上的 `data-tour` 属性值（如 `"create"`、`"invite"`、`"connect"`、`"filter"`）。 |
| `Done` | `bool` | `false` | 可选初始完成标记，初始化时会与 `DefaultCompleted` 合并。 |

## 相关组件

- [Onboarding illustration](/arc/onboarding-illustration)：带渐进式视觉阶段与上一步/下一步导航的四阶段引导卡片。
- [Onboarding checklist](/arc/onboarding-checklist)：不含工作区背景与聚光灯的独立入门任务清单。
- [Multi-step form](/arc/multi-step-form)：带字段校验与汇总确认的四步配置表单。
- [Popover](/arc/popover)：用于轻量级上下文提示的锚定浮层原语。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/OnboardingTour.cs`
- `src/AwA.Arc.Blocks.App/Blocks/Auth/OnboardingTour/OnboardingTourMotion.cs`
- `src/AwA.Arc.Blocks.App/Blocks/Auth/OnboardingTour/OnboardingTourTypes.cs`
- `src/AwA.Arc.Blocks.App/Blocks/Auth/OnboardingTour/OnboardingTourVisuals.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

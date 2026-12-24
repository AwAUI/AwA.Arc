---
title: "新手问卷"
summary: "一次只问一个问题的首次使用引导问卷，支持单选、多选胶囊、自由文本输入、进度条、跳过及总结页。"
---

<Demo name="Onboarding survey" />

## 何时使用

`OnboardingSurvey` 在 `max-w-lg` 的 `BlockParts.Shell` 卡片（`arc-block-onboarding-survey`）中提供轻量的三步新手调研。它避免在用户刚完成注册时抛出冗长表单，而是每次只呈现一个聚焦问题——单选角色、多选目标胶囊与可选自由文本备注——并配备 `Progress` 进度条、`"Skip survey"` 跳过按钮、上下步导航及个性化完成摘要页。

- **注册后的工作区个性化配置**：快速了解新用户的岗位角色（`Engineering & Platform`、`Product Design`、`Product Management`、`Operations & Security`）与首批建设目标，以便推荐合适的模板与默认视图。
- **试用期或新功能开启后的轻量调研**：通过第 2 步的可选 `Textarea` 收集迁移时间表或技术栈说明，同时保持界面轻盈。
- **始终可跳过的偏好采集**：在 0–2 步顶部栏持续保留 `"Skip survey"` 按钮，急于进入主界面的用户可随时一键直达完成态。

## 何时不用

- **需要表单字段校验与错误提示的账号或资料录入**：请使用 [Multi-step form](/arc/multi-step-form) 或 [Signup form](/arc/signup-form)。
- **图文并茂的产品导览或功能高亮引导**：请使用 [Onboarding illustration](/arc/onboarding-illustration) 或 [Onboarding tour](/arc/onboarding-tour)。
- **跨会话持续追踪的新手任务清单**：请使用 [Onboarding checklist](/arc/onboarding-checklist)。
- **带挽留方案的退订原因收集**：请使用 [Cancel flow](/arc/cancel-flow)。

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

<OnboardingSurvey Class="mx-auto" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var survey = new OnboardingSurvey
{
    Class = "mx-auto",
};
```

### 结构与步骤流程

1. **顶部标题栏（`BlockParts.HeaderBar`）**：展示 `ArcIcons.Sparkles` 图标、`"Tailor your workspace"` 标题、计数副标题 `"Question {n} of 3"`（完成后变为 `"Preferences saved"`），以及未完成时的 `"Skip survey"` 幽灵按钮或完成后的 `BadgeVariant.Success` `"Complete"` 圆点徽章。
2. **进度条（`AwA.Arc.Progress`）**：以 `Max = 3` 展示当前步数进度，进行中使用 `ProgressTone.Accent`，完成后切换为 `ProgressTone.Success`。
3. **第 0 步 — 单选（`RadioGroup`）**：提问 `"Which team best describes your role?"`，包含四个 `RadioGroupItem` 选项（`Engineering`、`Design`、`Product`、`Operations`）。
4. **第 1 步 — 多选胶囊（`BlockParts.PillButton`）**：提问 `"What are you building first? (Select all that apply)"`，提供流式排布的多选胶囊（`"Design systems"`、`"Developer tools"`、`"Analytics dashboards"`、`"Team collaboration"`、`"Customer portals"`）。
5. **第 2 步 — 可选文本（`Textarea`）**：提问 `"Anything else we should know? (Optional)"`，提供 3 行 `Textarea`（占位 `"Share a stack, migration timeline, or goal..."`）。
6. **页脚导航与结果页**：页脚包含 `"Back"`（第 0 步禁用）与 `"Next"`（第 2 步变为带对勾图标的 `"Finish"`）。完成或跳过后切换为居中的 `"Thanks for sharing!"` 摘要卡片，展示所选角色与目标汇总；若在第 2 步填写了非空备注，还会额外显示 `"Your note"` 备注卡片。点击 `"Retake survey"` 会回到第 0 步并将角色（`"Engineering"`）、目标（`"Design systems"`、`"Developer tools"`）与备注（`""`）重置为初始默认值。

### 组合与外壳属性

`OnboardingSurvey` 继承自 `AwAUI.UI.Component`，根容器由 `BlockParts.Shell` 渲染（`data-slot="arc-block-onboarding-survey"`，`max-w-lg w-full`）。可通过 `Class` 调整对齐与边距，通过 `Rest` 透传额外特性。

### 设计令牌

本区块及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-text-secondary`

## 动效

- `OnboardingSurvey` 继承 `Progress`、`RadioGroup`、`BlockParts.PillButton`（`arc-block-pill`）及 `Button` 对 `ArcThemeManager.MotionLevel` 的响应：**Full** 播放进度条宽度平滑过渡与按钮状态变化；**Reduced** 简化为快速淡变；**Off** 立即完成所有切换。

## 无障碍与键盘

- **完成播报**：进入感谢摘要页时，内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）播报 `"Onboarding survey completed"`。
- **多选胶囊按压状态**：`BlockParts.PillButton` 自动输出 `type="button"` 与 `aria-pressed="true" | "false"`，屏幕阅读器可准确播报已选目标。
- **键盘导航**：`Tab` / `Shift+Tab` 依次流经 `"Skip survey"`、当前题目的作答控件（`RadioGroup`、目标胶囊或 `Textarea`）、`"Back"` 与 `"Next"` / `"Finish"`；`ArrowUp` / `ArrowDown` 可在单选组中切换选项，`Space` / `Enter` 可切换多选胶囊。

## API 参考

`OnboardingSurvey` 的公开属性（继承 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根容器外壳上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根渲染元素的未匹配特性集合。 |

## 相关组件

- [Multi-step form](/arc/multi-step-form)：带 `Stepper` 与输入校验的四步表单向导。
- [Onboarding illustration](/arc/onboarding-illustration)：带插画的多页产品介绍区块。
- [Onboarding tour](/arc/onboarding-tour)：支持角落清单与页面引导锚点的新手导览。
- [Cancel flow](/arc/cancel-flow)：带原因采集与定制挽留方案的四步退订流程。
- [Settings page](/arc/settings-page)：带导航栏与保存条的多分区工作区设置页。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Settings/OnboardingSurvey.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

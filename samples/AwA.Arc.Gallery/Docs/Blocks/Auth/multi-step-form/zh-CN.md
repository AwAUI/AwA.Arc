---
title: "多步表单"
summary: "卡片内的四步工作区配置向导，包含顶部进度步进条、上一步/继续导航、分步表单校验与完成汇总视图。"
---

<Demo name="Multi-step form" />

## 何时使用

`MultiStepForm` 将配置流程拆分为四个清晰阶段放入 `max-w-xl` 的 `BlockParts.Shell` 卡片中：**Workspace**（工作区）、**Team**（团队）、**Security**（安全）和 **Review**（核对）。顶部标题栏实时展示完成百分比（`25%`–`100%` / `Ready`），`Stepper` 条标记已完成与当前步骤，切换下一步前会校验必填字段，最后一步提交后展示完成摘要与 `"Edit setup"` 回改按钮。

- **工作区与租户初始化向导**：引导管理员依次填写工作区名称、URL 标识、团队规模与核心流程，并在启动前确认安全策略。
- **信息收集与入门问卷**：将原本冗长的表单拆解为逻辑独立的短步骤，降低首屏填写负担。
- **提交前核对确认流程**：用户在核对页可以点击 `"Back"` 返回修改任意字段而不丢失已填内容。

## 何时不用

- **仅需要步骤进度条**：若由页面自行管理外框与表单逻辑，请直接使用 [Stepper](/arc/stepper)。
- **单屏登录或账户注册表单**：字段较少时请使用 [Sign in](/arc/sign-in) 或 [Sign up form](/arc/signup-form)。
- **纯概念介绍或界面操作导览**：不需要收集输入数据时，请使用 [Onboarding illustration](/arc/onboarding-illustration) 或 [Onboarding tour](/arc/onboarding-tour)。
- **可随时独立修改的配置后台**：请使用 [Settings page](/arc/settings-page)。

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

<MultiStepForm Class="mx-auto" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var wizard = new MultiStepForm
{
    Class = "mx-auto",
};
```

### 结构与步骤

1. **顶部标题栏**：显示图层图标、`"Workspace setup"` 标题、`"Step {n} of 4"`（完成后为 `"Configuration complete"`）副标题，以及进度徽章（`25%`–`100%`，完成后变为 `BadgeVariant.Success` 的 `"Ready"`）。
2. **步进条**：通过 `Stepper` 渲染四个 `StepItem`（`Workspace`、`Team`、`Security`、`Review`），自动切换 `Completed`、`Active` 与 `Pending` 状态。
3. **第 0 步 — Workspace**：`"Workspace name"`（默认 `"Acme Studio"`）与 `"Workspace URL slug"`（默认 `"acme-studio"`）输入框，下方实时预览 `"Used in https://app.arc.dev/{slug}"`。两项均非空方可进入下一步。
4. **第 1 步 — Team**：`"Team size"` 下拉选择器（`1–10`、`11–50`、`51–200`、`200+`）与 `"Primary workflow"` 输入框（默认 `"Product shipping"`），后者非空方可前进。
5. **第 2 步 — Security**：`"Require SSO / 2FA"` `Switch` 开关卡片，搭配 `"Audit logs enabled"` 信息提示横幅。
6. **第 3 步 — Review 与完成态**：列出 `Workspace`、`Slug`、`Team size`、`Focus`、`SSO / 2FA` 汇总项。点击 `"Launch workspace"` 进入完成视图，展示已就绪的工作区地址及保留既有输入数据的 `"Edit setup"` 按钮。
7. **底部导航栏**：`"Back"` 次级按钮（第 0 步禁用）与 `"Continue"` 主按钮（第 3 步显示 `"Launch workspace"`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 步骤切换、错误提示横幅与完成状态通过 AwAUI 响应式重建更新，并继承 `Stepper`、`Select`、`Switch`、`Button` 与 `Alert` 对 `ArcThemeManager.MotionLevel` 的响应策略。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）在校验未通过或完成配置时播报提示（如 `"Enter both a workspace name and URL slug."` 与 `"Workspace setup complete"`）。
- **按钮可用状态**：第 0 步时 `"Back"` 按钮设置 `Disabled = true`，键盘焦点流会自动跳过不可用操作。
- **键盘导航**：`Tab` / `Shift+Tab` 依次流经当前步骤中的 `Input`、`Select` 或 `Switch` 控件以及底部的 `"Back"` 和 `"Continue"` / `"Launch workspace"` 按钮。

## API 参考

`MultiStepForm` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [Stepper](/arc/stepper)：`MultiStepForm` 顶部使用的水平/垂直步骤进度组件。
- [Two-factor setup](/arc/two-factor-setup)：包含二维码扫描、六位验证码确认与恢复码保存的三步安全配置向导。
- [Onboarding illustration](/arc/onboarding-illustration)：带有渐进式视觉阶段与上一步/下一步导航的四阶段引导卡片。
- [Onboarding tour](/arc/onboarding-tour)：带悬浮清单、进度圆环与聚光灯引导的交互式工作区导览。
- [Sign up form](/arc/signup-form)：带密码强度指示条的单屏账户注册表单。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/MultiStepForm.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

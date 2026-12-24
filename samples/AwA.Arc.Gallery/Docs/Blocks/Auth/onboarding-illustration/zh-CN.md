---
title: "引导插画卡片"
summary: "紧凑的首次运行引导卡片，通过渐进式视觉舞台与进度条依次展示 Workspace、Files、Team 与 Ready 四个里程碑。"
---

<Demo name="Onboarding illustration" />

## 何时使用

`OnboardingIllustration` 是一张 `max-w-md` 宽度的首次运行引导卡片，分 **Workspace**、**Files**、**Team** 与 **Ready** 四个阶段介绍工作区产品。随着步骤推进，中央视觉舞台会渐进叠加文档徽章、协作者头像组与已验证徽章，并配合顶部阶段胶囊、进度条以及上一步/下一步按钮完成浏览。

- **首次注册后的欢迎弹窗**：在用户进入空工作区之前，用四步清晰说明产品核心工作流。
- **简明产品概念导览**：向新成员介绍项目空间、文件同步、团队协作与自动化检查能力。
- **帮助菜单中的“重新查看介绍”入口**：支持随时点击顶部胶囊跳转到任意阶段或从头重播。

## 何时不用

- **需要锚定真实界面控件并加盖聚光灯遮罩**：请使用 [Onboarding tour](/arc/onboarding-tour)。
- **需要在步骤中采集输入、下拉选择并做校验**：请使用 [Multi-step form](/arc/multi-step-form)。
- **跨会话持久跟踪的待办任务清单**：请使用 [Onboarding checklist](/arc/onboarding-checklist)。
- **列表或搜索结果的空白占位画面**：请使用 [Empty states](/arc/empty-states) 或 [Empty state](/arc/empty-state)。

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

<OnboardingIllustration Class="mx-auto" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var onboarding = new OnboardingIllustration
{
    Class = "mx-auto",
};
```

### 结构与里程碑

`OnboardingIllustration` 在 `max-w-md w-full` 的 `BlockParts.Shell`（`arc-block-onboarding-illustration`）内分为三部分：

1. **顶部阶段胶囊栏**：四个 `BlockParts.PillButton`（`Workspace`、`Files`、`Team`、`Ready`），支持直接跳转任意步骤。
2. **视觉舞台与文案**：
   - **视觉舞台（`min-h-[160px]`）**：展示随里程碑 `BlockStatusTone` 变色的 `size-16` 图标徽章，并逐步叠加关联元素：
     - 第 0 步（`Workspace`）：`ArcIcons.Box`（`Neutral`），提示 `"Empty canvas ready for setup"`。
     - 第 1 步（`Files`）：`ArcIcons.FolderOpen`（`Accent`）+ `docs.md` 文档徽章。
     - 第 2 步（`Team`）：`ArcIcons.Users`（`Warning`）+ `docs.md` 徽章 + `AvatarGroup`（`Maya Lin`、`Devon Brooks`、`Priya Nair`）。
     - 第 3 步（`Ready`）：`ArcIcons.Trophy`（`Success`）+ `docs.md` 徽章 + `AvatarGroup` + `"Verified"` 成功圆点徽章。
   - **标题、说明与进度条**：居中展示当前里程碑标题、描述文案及 `BlockParts.ProgressBar((index + 1) / 4.0)`。
3. **底部导航栏**：`"Back"` 幽灵按钮（第 0 步禁用）、等宽数字进度 `"1 / 4"`，以及 `"Next"` 主按钮（第 3 步切换为 `"Restart"`，点击回到第 0 步）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 里程碑切换时，视觉舞台元素、进度条填充比例与底部按钮状态通过 AwAUI 响应式重建更新，并继承 `Button` 与 `Badge` 对 `ArcThemeManager.MotionLevel` 的响应策略。

## 无障碍与键盘

- **阶段切换播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）在每次切换步骤时播报当前里程碑名称（`"Onboarding step: Workspace"` 等）。
- **边界禁用语义**：在第一步时 `"Back"` 按钮设置 `Disabled = true`，键盘焦点流会自动跳过不可用操作。
- **键盘导航**：`Tab` / `Shift+Tab` 可在顶部阶段胶囊按钮以及底部的 `"Back"` 和 `"Next"` / `"Restart"` 按钮间移动，按 `Enter` 或 `Space` 激活当前按钮。

## API 参考

`OnboardingIllustration` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [Onboarding tour](/arc/onboarding-tour)：可飞向目标控件并形变为带聚光灯遮罩导览气泡的交互式角落清单。
- [Onboarding checklist](/arc/onboarding-checklist)：支持完成状态跟踪的入门任务清单。
- [Multi-step form](/arc/multi-step-form)：带字段校验与汇总确认的四步配置向导。
- [Empty states](/arc/empty-states)：面向无数据界面的插画空状态卡片。
- [Dialog](/arc/dialog)：适合在首次启动时承载 `OnboardingIllustration` 的模态对话框。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Auth/OnboardingIllustration.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

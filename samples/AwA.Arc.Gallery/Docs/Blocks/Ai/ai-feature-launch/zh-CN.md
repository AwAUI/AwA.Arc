---
title: "AI 功能发布"
summary: "产品内新 AI 功能发布卡片：内置可暂停或分步切换的交互式预览演示、核心亮点网格、立即试用按钮，以及会记录关闭原因的隐藏流程。"
---

<Demo name="AI feature launch" />

## 何时使用

`AiFeatureLaunch` 用于在用户日常工作的页面中直接宣布一项新的 AI 功能。它由 `"New"` 徽标、功能标题、三步可交互预览舞台（支持暂停/继续、步进点与 **Next frame** 切换）、三列亮点卡片、**Try now** 行动按钮，以及可收集关闭原因并支持恢复预览的 **Dismiss** 流程组成。

- **功能上线引导**：在编辑器或工作台旁边展示诸如“行内 AI 改写”的新能力，提供直观的输入与改写对比预览。
- **唤醒低曝光功能**：用直观的交互示例替代没人阅读的长更新列表，提升隐藏功能的使用率。
- **采集拒绝原因**：在用户选择隐藏通知时记录原因（不适用于工作流、下周提醒或已使用外部工具），为后续推送频率提供依据。

## 何时不用

- **系统告警、故障或计费提示**：请使用 [警告框](/arc/alert) 或 [公告栏](/arc/announcement-bar)，该卡片面向功能邀请而非系统通知。
- **完整的工作区初始化向导**：涉及服务商、密钥与隐私规则的多步配置请使用 [AI 设置向导](/arc/ai-setup-wizard) 或 [分步表单](/arc/multi-step-form)。
- **多版本汇总更新日志**：请使用 [更新日志流](/arc/changelog-feed) 集中展示多个历史版本变更。

## 用法

安装 `AwAUI.Arc.Blocks.Ai`，并在应用启动时注册 Arc 主题令牌与 AI 区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<div class="mx-auto max-w-2xl">
    <AiFeatureLaunch Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var launch = new AiFeatureLaunch
{
    Class = "max-w-2xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("AiFeatureLaunch");
```

## 结构与状态

### 内置交互流程与状态

- **顶部栏**：显示星标图标、`"Introducing Inline AI Rewrite"` 标题、副标题以及 `"New"` 强调色 `Badge`。
- **交互预览舞台**：内置三帧演示阶段（`"1 · Select passage"`、`"2 · Describe edit"`、`"3 · Review inline diff"`，初始停留在第 3 帧），配备 **Pause** / **Resume**、**Next frame** 与 `Step 1`–`Step 3` 切换胶囊。在未暂停且未关闭时，**Full** 动效模式下每 `1800ms` 自动轮播下一帧。
- **亮点卡片网格**：以 `grid-cols-1 sm:grid-cols-3` 展示 `Word-level diffs`、`Workspace grounded` 与 `Zero data retention` 三项能力说明。
- **底部操作与关闭反馈**：**Try now** 点击后变为带对勾的 **Enabled in editor**；点击 **Dismiss** 展开三个反馈原因胶囊，选择后卡片收起为带 **Restore preview** 按钮的已关闭摘要态。

### 组合与外壳属性

`AiFeatureLaunch` 使用 `BlockParts.Shell("arc-block-ai-feature-launch", Class, Rest, ...)` 包裹：`Class` 合并工具类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## 动效

- 步骤切换胶囊与关闭原因胶囊应用 `.arc-block-pill` 的 `150ms` 过渡；外层卡片遵循 `.arc-block-card` 过渡令牌，**Full** 动效模式下预览舞台每 `1800ms` 自动切换帧。
- 响应 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡与自动轮播，**Reduced** 退化为 `120ms` 淡入淡出并取消位移动画，**Off** 立即更新无动画；在 **Reduced** 与 **Off** 模式下不启用后台定时器，点击 **Resume** 时直接向前切换一帧。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），播报预览暂停/恢复、功能开启及关闭原因保存状态。
- **按压态与图标语义**：步骤与原因按钮设置 `type="button"` 与 `aria-pressed="true|false"` 并具备焦点环；装饰性图标均标记 `aria-hidden="true"`。
- **键盘导航**：`Tab` 按阅读顺序流经 **Pause**/**Resume**、**Next frame**、步骤胶囊、**Try now**、**Dismiss**、原因选项及 **Restore preview**。

## 响应式

- 三列亮点卡片在低于 `640px` 时堆叠为单列，在 `sm` 及以上宽度恢复为三列（`grid-cols-1 sm:grid-cols-3`）。
- 预览顶部控制栏与底部操作区均使用 `flex-wrap`，在窄宽度下自动折行。

## API 参考

`AiFeatureLaunch` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [AI 内联编辑](/arc/ai-inline-edit)：本发布卡片所预览的逐词级内联改写工作区。
- [AI 设置向导](/arc/ai-setup-wizard)：面向管理员的五步工作区 AI 启用配置向导。
- [公告栏](/arc/announcement-bar)：页面顶部用于版本通知或维护公告的横幅条。
- [更新日志流](/arc/changelog-feed)：适合集中展示多个版本历史更新的时间线。
- [卡片](/arc/card)：构建自定义推广或说明容器的基础表面原语。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiFeatureLaunch.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`

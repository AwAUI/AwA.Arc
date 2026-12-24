---
title: "公告栏"
summary: "带有强调胶囊徽标、行动链接与关闭按钮的顶部全局公告条。"
---

<Demo name="Remembered Dismissal" />

## 何时使用

公告栏是固定在应用外壳或营销页面顶部的纤细通栏横幅，用于在不妨碍下方主工作区的前提下，向所有访问者传达版本发布亮点、计划维护通知或当前环境标识。

- **版本发布与更新日志播报**：搭配简短的 `Badge`（如 `"New"`）、一句话摘要和“查看更新日志”按钮引导阅读。
- **预发布或测试环境提醒**：设置 `Dismissible="false"` 并标明 `"Staging"` 徽标，让操作人员时刻清楚当前所处环境。
- **计划维护窗口通告**：在各页面顶部统一展示即将进行的停机维护或重置时间。
- **记住用户关闭状态**：在 `OnDismiss` 回调中写入本地偏好或配置存储，避免同一条发布公告在下次打开时重复打扰。

## 何时不用

- **仅针对页面某个区块或表单的错误与警示**：请使用嵌入内容流中的 [警告提示](/arc/alert)。
- **针对用户刚刚执行操作的短暂反馈**：请使用 [轻提示堆叠](/arc/toast) 或 [轻提示](/arc/toast-card)。
- **征求 Cookie 或隐私追踪偏好选择**：请使用具备分类开关的 [Cookie 同意](/arc/cookie-consent)。
- **必须阻断操作并等待用户作答的决策**：请使用 [对话框](/arc/dialog)。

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

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<AnnouncementBar Badge="New"
                 Message="AwA.Arc 0.1 已发布，包含 67 个 OKLCH 主题控件与弹簧动效。"
                 ActionLabel="查看更新日志"
                 OnAction="OpenChangelog"
                 Dismissible="true"
                 OnDismiss="RememberDismissal" />
```

### C# 组合用法

```csharp
new AnnouncementBar
{
    Badge = "New",
    Message = "AwA.Arc 0.1 已发布，包含 67 个 OKLCH 主题控件与弹簧动效。",
    ActionLabel = "查看更新日志",
    OnAction = () => OpenChangelog(),
    Dismissible = true,
    OnDismiss = () => SaveDismissalFlag("arc-0.1-release"),
};
```

## 示例

### 持续保留的公告

对于需要在整个会话期间保持可见的维护通知或环境标识，可将 `Dismissible` 设为 `false` 隐藏关闭按钮。

<Demo name="Persistent Notice" />

```xml
@using AwA.Arc

<AnnouncementBar Badge="Staging"
                 Message="今晚计划维护 — 预发布环境将于 00:00 UTC 重置。"
                 ActionLabel="切换到生产环境"
                 OnAction="SwitchToProd"
                 Dismissible="false" />
```

## 结构与状态

1. **横幅容器**（`data-slot="arc-announcement-bar"`）：全宽 `bg-surface-muted` 浅底横条，底部带 `1px` `border-border` 分隔线（`px-4 py-2`），语义角色为 `Role.Status`。
2. **强调徽标**（`Badge`）：位于居中内容行前端的可选 `rounded-pill bg-accent text-accent-foreground` 胶囊标签。
3. **公告正文**（`Message`）：单句公告文案（`text-sm font-medium text-foreground`），窄屏下自动换行。
4. **行内行动按钮**（`ActionLabel` / `OnAction`）：位于正文后的可选强调色链接按钮，右侧附带 `14px` `ArrowRight` 图标。
5. **关闭按钮**（`Dismissible` / `OnDismiss`）：默认为 `true`，在末端渲染 `28px`（`size-7`）关闭按钮（`aria-label="Dismiss announcement"`），点击后隐藏横幅并触发 `OnDismiss`。

### 文案规范与最佳实践

- 将 `Message` 控制在**一句话**（约 70 个字符以内），保证桌面端和窄窗口下都能保持单行或紧凑排布。
- `Badge` 使用 1–2 个简短词语（如 `"New"`、`"Beta"`、`"Staging"`），`ActionLabel` 以动词开头（如“查看更新日志”“切换到生产环境”）。
- 同一页面顶部避免同时堆叠多条 `AnnouncementBar`，以免分散注意力并挤压首屏高度。
- 面向促销或版本发布公告时，建议在 `OnDismiss` 中持久化记录关闭状态。

### 组合属性与设计令牌

`Class` 可将额外的 Tailwind/Arc 工具类合并到横幅根节点上。

本组件引用的令牌：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-subtle`、`--arc-border`、`--arc-focus-ring`、`--arc-foreground`、`--arc-surface-muted`。

## 动效

- 遵循 `ArcThemeManager.MotionLevel`：行内行动按钮在悬停时通过 `transition-colors` 平滑切换背景填充，点击关闭按钮后横幅干净移除，不留空白占位高度。

## 无障碍与键盘

- **ARIA 角色**：以 `Role.Status`（`role="status"`）渲染，辅助技术以礼貌方式播报，不会打断当前语音朗读。
- **键盘导航**：`Tab` 依次聚焦到 `ActionLabel` 行动按钮（如存在）和关闭按钮（`aria-label="Dismiss announcement"`），两者均可通过 `Enter` 或 `Space` 触发。

## API 参考

`AnnouncementBar` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Badge` | `string?` | `null` | 渲染在 `Message` 前方的可选强调胶囊标签。 |
| `Message` | `string?` | `null` | 展示在居中弹性行中的核心公告文案。 |
| `ActionLabel` | `string?` | `null` | 附带右箭头图标的可选行内行动按钮文本。 |
| `OnAction` | `Action?` | `null` | 点击行内行动按钮时触发的回调。 |
| `Dismissible` | `bool` | `true` | 为 `true` 时显示右侧关闭按钮，点击后隐藏公告栏。 |
| `OnDismiss` | `Action?` | `null` | 用户关闭公告栏后触发的回调。 |
| `Class` | `string?` | `null` | 合并到公告栏根元素的额外 Tailwind/Arc 工具类。 |

## 相关组件

- [警告提示](/arc/alert)：适用于页面局部或表单区块内的持久状态提示。
- [轻提示堆叠](/arc/toast)：支持自动关闭计时器与行内操作按钮的 FIFO 响应式通知队列。
- [轻提示](/arc/toast-card)：可独立布局与关闭的展示型 Arc 轻提示卡片。
- [Cookie 同意](/arc/cookie-consent)：支持全部接受、拒绝可选项及分类开关的隐私同意横幅。

## 源码

- `src/AwA.Arc.Primitives/Messages/AnnouncementBar.cs`
- NuGet 包：`AwAUI.Arc`

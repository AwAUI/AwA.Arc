---
title: "动态信息流"
summary: "按天分组展示工作区实时动态：每类事件配有语义图标、分类筛选胶囊与成员下拉选择器，支持暂停实时流并将新动态暂存至提示条后。"
---

<Demo name="Activity feed" />

## 何时使用

`ActivityFeed` 以按天分组（`Today`、`Yesterday`）的时间流形式记录工作区事件：每行显示执行人、动作、目标资源、相对时间、按 `BlockStatusTone` 着色的 `SvgDocument` 图标以及分类 `Badge`。顶部筛选栏提供分类胶囊（`All`、`Code`、`Security`、`Projects`、`Design`）与成员 `Select` 下拉选择器；用户可随时点击 `"Pause live"` 暂停实时插入，使新事件安全排队在 `"N new update(s) — Show now"` 横幅之后，避免阅读中途列表发生跳动。

- **项目与工作区首页**：在核心工作区旁呈现代码合并、密钥轮换、里程碑更新与设计令牌发布动态。
- **按成员或领域筛选的审计视图**：通过内建筛选栏快速收敛至某位成员或单一分类（`Security`、`Code`、`Design`）。
- **实时运维事件流**：在排查某条记录时暂缓新动态上屏，确认后再点击 `"Show now"` 或 `"Resume live"` 合并队列。

## 何时不用

- **带未读标记且需逐条处理的个人通知收件箱**：请使用 [Notification center](/arc/notification-center) 或 [Inbox triage](/arc/inbox-triage)。
- **双向即时聊天对话**：请使用 [Chat thread](/arc/chat-thread)。
- **无需暂停队列与顶部筛选栏的独立时间线**：请使用 [Timeline](/arc/timeline)。
- **需要分页与服务端检索的海量历史日志**：请使用 [Data grid](/arc/data-grid) 或 [Table](/arc/table)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块控件：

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

<ActivityFeed Class="max-w-3xl" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var feed = new ActivityFeed
{
    Class = "max-w-3xl",
};
```

### 结构与状态

1. **顶部标题栏**：显示 `"Activity feed"`、随暂停状态切换的副标题（`"Live workspace stream"` / `"Stream paused · Incoming events queue safely"`）、`"Simulate event"` 按钮以及 `"Pause live"` / `"Resume live"` 切换按钮。
2. **筛选工具栏**：左侧为分类筛选胶囊（`All`、`Code`、`Security`、`Projects`、`Design`），右侧为按操作人筛选的 `Select` 下拉框（包含 `"All people"` 与所有不重复的 `Actor`）。
3. **待合并提示条**：暂停状态下有新事件到达时，在筛选栏下方出现强调色横幅，显示 `"N new update(s) — Show now"`，点击即可将 `_queued` 队列合并入列表顶部。
4. **按天分组事件列表**：在 `Today` / `Yesterday` 分组标题下渲染 `ActivityEntry` 行（含图标方块、`Actor Action Target`、分类与时间副行、右侧分类 `Badge`）；当筛选结果为空时展示 `EmptyState`（`"No activity matching filters"`）。
5. **状态播报器**：通过 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）播报暂停期间排队的新事件数量。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-warning`

## 动效

- 筛选胶囊、标题栏按钮与 `Select` 控件遵循全局 `ArcThemeManager.MotionLevel`（**Full**、**Reduced** 或 **Off**）。
- 暂停模式可将新到达的事件拦截在独立队列中，避免列表在用户阅读或点击时发生意外位移。

## 无障碍与键盘

- **礼貌式队列播报**：暂停期间新到达的更新会写入 `BlockAnnouncer`（`"N new updates queued"`），让辅助技术用户及时知晓有待查看的新动态而不会打断当前阅读。
- **非纯色状态传达**：每条记录均通过文本形式呈现 `Category` 徽章、`Action` 动词与 `Target` 对象，不依赖图标颜色单独传达含义。
- **键盘导航**：使用 `Tab` 可依次聚焦 `"Simulate event"`、`"Pause live"` / `"Resume live"`、分类筛选胶囊、成员 `Select` 下拉框以及可见时的 `"Show now"` 按钮，按 `Enter` 或 `Space` 激活或展开选择。

## 响应式

- 标题栏按钮、筛选栏与每条动态行均采用 `flex-wrap` 自动折行布局，能够在窄侧栏或宽屏页面中自然适配而不产生横向溢出。

## API 参考

`ActivityFeed` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `ActivityFeed.ActivityEntry`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 动态条目的唯一标识符。 |
| `Actor` | `string` | `—` | 触发事件的人员显示名称（同时用于生成成员 `Select` 筛选项）。 |
| `Action` | `string` | `—` | 描述动作的动词短语（例如 `"merged pull request"`）。 |
| `Target` | `string` | `—` | 受该动作影响的目标资源或标题。 |
| `Category` | `string` | `—` | 事件分类（`"Code"`、`"Security"`、`"Projects"` 或 `"Design"`），用于筛选与徽章展示。 |
| `DayGroup` | `string` | `—` | 用于按天分组的区段标题（例如 `"Today"`、`"Yesterday"`）。 |
| `TimeAgo` | `string` | `—` | 显示在事件说明下方的相对时间文本。 |
| `Icon` | `SvgDocument` | `—` | 渲染在行首方形容器中的矢量图标。 |
| `Tone` | `BlockStatusTone` | `—` | 控制行首图标与行尾分类 `Badge` 的语义色调。 |

## 相关组件

- [Timeline](/arc/timeline)：适合独立按天展示事件的纵向时间线组件。
- [Notification center](/arc/notification-center)：带已读/未读状态与批量操作按钮的个人通知中心。
- [Inbox triage](/arc/inbox-triage)：面向需要人工分拣决策事项的收件箱流。
- [Feature voting](/arc/feature-voting)：带实时滚动票数与占比条的轻量功能投票卡片。
- [Support widget](/arc/support-widget)：集成了帮助文档搜索、实时对话与历史工单的悬浮客服窗口。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Support/ActivityFeed.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

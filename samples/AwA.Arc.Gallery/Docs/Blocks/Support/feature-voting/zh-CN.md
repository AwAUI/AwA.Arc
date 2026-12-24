---
title: "功能投票卡片"
summary: "用于收集候选功能优先级的紧凑型单选投票卡片：选中任意提案即刻滚动累加票数并更新占比条，提交后切换为感谢确认态并保留修改投票入口。"
---

<Demo name="Feature voting" />

## 何时使用

`FeatureVoting` 是一张紧凑的单选投票卡片（`max-w-lg`），适合对 3 到 6 个候选功能收集用户的优先级倾向。点击任意 `ProposalOption` 会立即为该选项的 `AnimatedCounter` 票数加 `+1`、实时重算各选项百分比并高亮其占比条；点击 `"Submit vote"` 后，头部与底部转为已提交确认态（`"Thanks for voting!"` / `"Your vote has been recorded."`），同时保留实时票数分布并提供 `"Change vote"` 按钮以便重新修改选择。

- **更新日志与版本公告末尾**：向已登录用户征集下一阶段最期待交付的特性。
- **应用内路线图调研**：在设置页、侧边栏或新手清单中嵌入轻量级 3–5 项投票，无需跳转完整反馈门户。
- **社区偏好快速摸底**：通过即时的百分比条反馈提升访客参与率。

## 何时不用

- **带状态流转、评论与自由提交的完整需求池**：需要用户自主提报新需求或按状态筛选时，请使用 [Feedback board](/arc/feedback-board)。
- **满意度或星级评分**：收集数值评价请使用 [Rating](/arc/rating) 或 [Slider](/arc/slider)。
- **需要防刷票与服务端校验的公开投票**：本卡片负责前端交互与占比展示，去重与持久化计票需由服务端完成。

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

<FeatureVoting PollTitle="What should we ship next?"
               PollSubtitle="Cast your vote to help prioritize Q3 engineering work." />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var voting = new FeatureVoting
{
    PollTitle = "Q4 developer tooling poll",
    PollSubtitle = "Pick one workflow improvement to prioritize next.",
    Options =
    [
        new("offline", "Offline sync & conflict resolver", "Keep editing while disconnected with automatic CRDT merges", 148),
        new("debugger", "Visual workflow debugger", "Step through webhook and agent runs frame by frame", 112),
        new("rbac", "Custom role templates", "Save and share RBAC presets across workspaces", 74),
    ],
};
```

### 结构与状态

1. **顶部标题栏**：左侧展示 `ArcIcons.ThumbsUp` 图标、`PollTitle`（提交后变为 `"Thanks for voting!"`）与 `PollSubtitle`（提交后变为 `"Live community tally (N votes)"`），右侧总票数 `Badge` 从 `BadgeVariant.Secondary` 切换为 `BadgeVariant.Success`。
2. **候选功能行**：每个 `ProposalOption` 渲染为通栏 `<button type="button">`（带 `aria-pressed="true"|"false"`），展示 `Title`、`Subtitle`、`AnimatedCounter` 票数（`BaseVotes` 加上当前选中态的 `+1`）、百分比 `(pct%)` 以及横向占比进度条（选中项呈 `bg-accent`，其余为 `bg-foreground/30`）；提交后选项锁定，直至点击 `"Change vote"`。
3. **底部操作栏**：提交前显示 `"Select an option above"` 与 `"Submit vote"` 主按钮（未选任何项时自动禁用）；提交后变为绿色提示 `"Your vote has been recorded."` 与 `"Change vote"` 幽灵按钮。
4. **状态播报器**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`），提交时播报 `"Vote submitted"`。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## 动效

- 切换选项时，`AnimatedCounter` 以等宽数字（`tabular-nums`）滚动更新票数，同时 `BlockParts.ProgressBar` 同步更新所有行的占比条长度。
- 选项边框与按钮状态过渡遵循 `ArcThemeManager.MotionLevel`（**Full**、**Reduced** 或 **Off**）。

## 无障碍与键盘

- **选中状态暴露（`aria-pressed`）**：每个提案按钮均设置 `type="button"` 与 `aria-pressed`（`"true"` 或 `"false"`），屏幕阅读器可直接读取当前投票项。
- **提交确认反馈**：点击提交后向 `BlockAnnouncer` 写入 `"Vote submitted"`，同时头部文案与 `BadgeVariant.Success` 徽章在视觉上给出明确文本确认，不依赖单一颜色。
- **键盘导航**：使用 `Tab` / `Shift+Tab` 可在各候选功能按钮与底部操作按钮（`"Submit vote"` 或 `"Change vote"`）间移动，按 `Enter` 或 `Space` 选中或提交。

## 响应式

- 容器限制为 `max-w-lg w-full`（最大宽度 `512px`），适合直接嵌入卡片、弹窗、更新日志或窄栏；选项标题与副标题在窄宽下自动折行，右侧票数区保持 `shrink-0` 不被挤压。

## API 参考

`FeatureVoting` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PollTitle` | `string` | `"What should we ship next?"` | 提交前显示在卡片顶部的主投票问题标题。 |
| `PollSubtitle` | `string` | `"Cast your vote to help prioritize Q3 engineering work."` | 显示在 `PollTitle` 下方的说明副标题。 |
| `Options` | `IReadOnlyList<ProposalOption>` | `DefaultOptions (4)` | 卡片中展示的可选功能提案列表。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 配套类型

### `FeatureVoting.ProposalOption`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 提案唯一标识符，用于记录当前选中的投票项。 |
| `Title` | `string` | `—` | 显示在选项行左上角的功能名称。 |
| `Subtitle` | `string` | `—` | 一行简短描述该候选功能价值或细节的副标题。 |
| `BaseVotes` | `int` | `—` | 不含当前用户投票的基准票数（选中时界面显示 `BaseVotes + 1`）。 |

## 相关组件

- [Feedback board](/arc/feedback-board)：带状态流转、排序与新建提案流程的完整反馈看板。
- [Reactions](/arc/reactions)：适合放在文章或动态下方的轻量表情回应栏。
- [Activity feed](/arc/activity-feed)：按天分组并支持暂停队列的工作区动态流。
- [Support widget](/arc/support-widget)：集成了文章搜索、客服对话与历史工单的悬浮帮助窗口。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Support/FeatureVoting.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

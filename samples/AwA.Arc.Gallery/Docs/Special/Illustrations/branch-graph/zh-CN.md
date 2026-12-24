---
title: "Branch graph"
summary: "交互式 Git 提交分支图，预览拉取请求在不同合入策略下的落盘效果：分支以彩色泳道绘出，变基抬起并重放提交，压缩折叠为单次提交，悬停即可查看提交详情。"
---

<Demo name="BranchGraph" />

## 何时使用

`BranchGraph` 以常见 Git 客户端的视图方式展示一段聚焦的提交历史（最新提交位于顶部）：每个分支拥有独立彩色泳道，分支分叉与汇合处绘制三次贝塞尔 S 形曲线，合并提交以带合并图标的圆环标识，各分支最新提交旁附有分支标签胶囊。标题栏中的策略分段控件用于实时预览拉取请求合入目标分支后的效果：

- **Before**：保持当前未合并的历史，并汇总源分支领先与落后的提交数。
- **Merge**：在顶部留出空间插入合并提交，将两条分支线汇入其中。
- **Rebase**：将拉取请求的提交像卡片一样抬起，沿弧线依次落入目标分支泳道并泛起落地波纹，同时以 OKLab 强调色闪烁重写后的新哈希。
- **Squash**：将所有拉取请求提交飞向同一点，折叠为一个以拉取请求命名的单次提交。

鼠标悬停或通过方向键移动至任意提交时，其余分支会变暗，并弹出浮动详情卡片展示完整消息、正文、作者、增删行统计与改动文件数。

- **代码评审与拉取请求页面**：在合并策略选择器旁直观预览目标分支历史将如何演变。
- **开发者工具与 Git 客户端**：提供支持键盘浏览和悬停/固定详情检查的紧凑型提交图。
- **版本控制与 CI 文档**：用可交互图解清晰对比 Merge、Rebase 与 Squash 三种策略的差异。

## 何时不用

- **超长提交日志**：每次提交均渲染为独立行且未启用虚拟化，适合约 5–15 条提交的聚焦片段；完整仓库日志请使用 [Table](/arc/table) 或 [Data grid](/arc/data-grid)。
- **发布说明与按时间排列的动态**：当读者关注按时间顺序的产品变更而非分支拓扑时，请使用 [Timeline](/arc/timeline)。
- **展示线上仓库的真实合并状态**：图中的 Merge、Rebase 与 Squash 均基于 `Commits` 在客户端计算预览，需在周围文案中说明其并非真实执行后的仓库状态。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题与 Special 视觉组件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

未传入 `Commits` 时，`BranchGraph` 默认渲染内置的 `#317 Search filters` 示例拉取请求（包含三条分支及 `fix/currency` 合并后的泳道复用），并每 `2.6s` 自动轮播 `Before → Rebase → Merge → Squash`，直至用户交互。

```xml
@using AwA.Arc.Special

<BranchGraph PullRequestTitle="Article search"
             PullRequestNumber="1024"
             SourceBranch="feat/search"
             TargetBranch="main"
             AutoPlay="false" />
```

传入 `Commits` 时请按**从旧到新**的顺序排列（图中最新的提交显示在最上方）。可通过 `Parents` 指定多父提交以生成合并节点，通过 `Body` 与 `Files` 丰富浮动详情卡片内容，并在 C# 中绑定 `OnStrategyChanged` 或 `OnSelectedCommitChanged`：

```csharp
using AwA.Arc.Special;

var graph = new BranchGraph
{
    PullRequestTitle = "Article search",
    PullRequestNumber = 1024,
    SourceBranch = "feat/search",
    AutoPlay = false,
    Commits =
    [
        new("a41c0e7", "main", "Publish the help center", "Ines Duarte", "a41c0e7", "2 days ago", Additions: 512, Deletions: 0)
        {
            Files = 27,
        },
        new("6d2e9b1", "feat/search", "Index articles on save", "Ines Duarte", "6d2e9b1", "Yesterday", Additions: 186, Deletions: 11)
        {
            Body = "Each saved article is added to the search index right away.",
            Files = 6,
        },
        new("f03b58c", "main", "Upgrade to .NET 10", "Ines Duarte", "f03b58c", "3 hours ago", Additions: 9, Deletions: 9)
        {
            Parents = "a41c0e7",
            Files = 2,
        },
        new("b7a4e20", "feat/search", "Rank results by freshness", "Ines Duarte", "b7a4e20", "1 hour ago", Additions: 58, Deletions: 7)
        {
            Body = "Newer articles come first when two match equally well.",
            Files = 3,
        },
    ],
    OnStrategyChanged = strategy => Console.WriteLine($"Previewing: {strategy}"),
    OnSelectedCommitChanged = commit => Console.WriteLine($"Inspected: {commit?.Id ?? "none"}"),
};
```

### 策略控制、播放与选中

- **策略切换**：使用 `DefaultStrategy` 设置非受控初始策略，或通过 `Strategy` 进行受控绑定；也可经由 `OnReady` 调用 `SelectStrategy(BranchGraphStrategy, bool)`。
- **播放生命周期**：`AutoPlay` 会在首次出现时从最旧提交向上绘制连线，并每隔 `DwellSeconds`（`2.6s`）切换一次策略。指针停留在提交上时暂停轮播（离开 `ResumeAfterHoverSeconds` = `1.2s` 后恢复），首次点击、轻触或按键则会永久停止自动轮播。支持通过 `Play()`、`Pause()`、`TogglePlay()`、`StepForward()`、`Restart()` 命令式控制，或设置 `StartsFinished = true` 直接打开为已完成绘制的静态视图。
- **内置示例数据**：调用 `BranchGraphSamples.CreateCommits()` 可获取内置三分支历史的一份新副本。

### 组合属性与设计令牌

所有 AwA.Arc 控件均支持标准 AwAUI 组合挂钩：`Class` 合并工具类，`Style` 追加内联样式，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

组件引用的设计令牌包括：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`。

## 响应式行为

- 最多三条活跃泳道时保留 `80px` 泳道边栏，每行高度 `44px`，过长的提交消息以省略号截断。
- 宽度低于 `720px`（`DateFrom`）时隐藏日期列，低于 `560px`（`AuthorFrom`）时隐藏作者列，低于 `400px` 时隐藏哈希列；所有信息仍完整保留在浮动详情卡片和无障碍标签中。
- 宽度低于 `600px`（`NarrowWidth`）时，策略分段控件在标题下方独占一行全宽排布。
- 触屏设备上轻触某条提交可固定显示其详情卡片，再次轻触或点击列表外区域即可关闭。

## 动效

- **首次绘入扫线**：各分支泳道从最旧提交起以 `520 px/s` 向上生长，线条到达时落下节点并触发 `OnCommitDrawn`。
- **Rebase 与 Squash**：提交抬起为飞行卡片，间隔 `0.15s` 沿弧线落入目标泳道并带出落地圆环，新哈希以 OKLab 强调色高亮闪烁后渐变为次要色。
- **Merge**：顶部平滑让出空间，合并节点落定且两条分支线同时绘入。
- **减弱动效**：遵循 `ArcThemeManager.MotionLevel` 与 `MotionLevelOverride`。在 `Reduced` 或 `Off` 模式下，所有提交立即呈现，关闭首次扫线与自动轮播，策略切换与提交检视即时生效。

## 无障碍与键盘

- 标题栏策略选择器采用 `role="radiogroup"`，各策略项带有 `aria-checked` 状态。
- 提交列表作为单个 Tab 停靠点，焦点进入时默认聚焦最新提交，并在无障碍描述中朗读哈希、分支、作者、日期、差异统计和分支指针。
- 读者手动切换策略时，礼貌型实时区域会播报对应策略摘要；后台自动轮播不触发播报。
- 分支名称胶囊、合并圆环图标与 `+` / `−` 差异符号确保信息传达不依赖单一颜色。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在策略 `radiogroup`、播放按钮（若显示）与提交列表之间移动焦点 |
| `ArrowLeft` / `ArrowRight`（位于策略组） | 立即切换 `Before`、`Merge`、`Rebase` 或 `Squash` |
| `ArrowUp` / `ArrowDown`（位于提交列表） | 在提交间上下移动并展示对应详情卡片 |
| `Home` / `End` | 跳至最新或最旧提交（在策略组中跳至首项或末项策略） |
| `Enter` / `Space` | 固定或取消固定当前聚焦提交的详情卡片 |
| `Escape` | 关闭已固定的提交详情卡片 |

## API 参考

`BranchGraph` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | 是否显示标题栏中的策略分段控件。 |
| `AutoPlay` | `bool` | `true` | 是否在首次可见时播放绘入动画并自动轮播策略直至用户交互。 |
| `DefaultStrategy` | `BranchGraphStrategy` | `BranchGraphStrategy.Before` | `Strategy` 未受控时的默认初始策略。 |
| `Labels` | `BranchGraphLabels` | `BranchGraphLabels` | 策略按钮、摘要与统计文案的本地化文本集合。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 按组件覆盖全局动效等级设置。 |
| `PullRequestNumber` | `int` | `0` | 用于生成合并提交与压缩提交标题的拉取请求编号。 |
| `PullRequestTitle` | `string?` | `null` | 用于卡片标题及压缩提交消息的拉取请求标题。 |
| `SelectedCommit` | `BranchGraphCommit?` | `null` | 受控固定的选中提交，控制详情卡片保持打开。 |
| `ShowPlaybackControls` | `bool` | `true` | 控件可见时是否显示可选的播放控制按钮。 |
| `SourceBranch` | `string?` | `null` | 拉取请求的源分支名称；省略时自动从提交历史推断。 |
| `Speed` | `double` | `1` | 动画速度倍率（设为 `0` 时过渡立即完成）。 |
| `StartsFinished` | `bool` | `false` | 是否直接以全部提交绘制完成的状态打开且不自动轮播。 |
| `Strategy` | `BranchGraphStrategy?` | `null` | 受控策略值（`Before`、`Merge`、`Rebase` 或 `Squash`）。 |
| `TargetBranch` | `string?` | `null` | 目标分支名称；省略时自动推断基准分支。 |
| `Title` | `string?` | `null` | 卡片标题栏主标题文本。 |
| `Commits` | `IReadOnlyList<BranchGraphCommit>?` | `null` | 按从旧到新排列的提交列表；为 `null` 时使用内置三分支示例。 |
| `OnCommitDrawn` | `Action<BranchGraphCommit, int, BranchGraphCommitKind>?` | `null` | 首次绘入扫线过程中每个提交节点落定时触发。 |
| `OnReady` | `Action<BranchGraph>?` | `null` | 挂载完成时触发并传入当前 `BranchGraph` 实例。 |
| `OnSelectCommit` | `Action<BranchGraphCommit>?` | `null` | 点击或通过键盘选中提交时触发。 |
| `OnSelectedCommitChanged` | `Action<BranchGraphCommit?>?` | `null` | 固定选中的提交发生变化时触发（取消固定时为 `null`）。 |
| `OnStrategyChanged` | `Action<BranchGraphStrategy>?` | `null` | 当前预览合入策略发生变化时触发。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |
| `Style` | `string?` | `null` | 附加到组件根节点的额外内联样式声明。 |
| `CurrentStrategy` | `BranchGraphStrategy` | `—` | 只读属性，当前生效的预览策略。 |
| `HeadingText` | `string` | `—` | 只读属性，解析后的标题文本。 |
| `IsCycling` | `bool` | `—` | 只读属性，当前是否处于策略自动轮播状态。 |
| `IsPlaying` | `bool` | `—` | 只读属性，当前是否正在播放。 |
| `RevealedCount` | `int` | `—` | 只读属性，首次绘入扫线已显现的提交数量。 |
| `SummaryText` | `string` | `—` | 只读属性，对应 `CurrentStrategy` 的说明摘要。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整动效：包含弹簧物理、飞行卡片弧线与 OKLab 哈希闪烁。 |
| `Reduced` | `1` | 减弱动效：打开即完成绘制，策略切换立即生效。 |
| `Off` | `2` | 关闭动效：所有状态与布局变化瞬时完成。 |

### `BranchGraphCommit` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 供 `Parents` 引用的稳定提交标识符。 |
| `Branch` | `string` | `—` | 决定泳道归属与分支标签的分支名。 |
| `Message` | `string` | `—` | 显示在列表行与详情卡中的单行提交说明。 |
| `Author` | `string` | `""` | 提交作者名称，在宽行与详情卡中显示。 |
| `Hash` | `string?` | `null` | 提交短哈希值，在变基预览中会展示重写闪烁效果。 |
| `Date` | `string` | `""` | 相对或格式化的提交时间文本。 |
| `Kind` | `BranchGraphCommitKind` | `Commit` | 节点视觉角色（`Commit`、`Branch` 或 `Merge`）。 |
| `Tag` | `string?` | `null` | 显示在分支标签旁的可选版本标签。 |
| `Additions` | `int?` | `null` | 可选的新增行数，在详情卡中以 `+N` 展示。 |
| `Deletions` | `int?` | `null` | 可选的删除行数，在详情卡中以 `−N` 展示。 |
| `Parents` | `string?` | `null` | 以逗号、空格或分号分隔的父提交 ID（首个父提交保留在当前分支）。 |
| `Body` | `string?` | `null` | 可选的提交正文扩展说明，在详情卡中最多展示两行。 |
| `Files` | `int?` | `null` | 可选的改动文件数量，显示在详情卡页脚。 |
| `AuthorColor` | `Color?` | `null` | 未提供 `AuthorAvatar` 时使用的作者头像色相覆盖值。 |
| `AuthorAvatar` | `Bitmap?` | `null` | 可选的作者头像位图，显示在详情卡中。 |

### `BranchGraphCommitKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Commit` | `0` | 普通单父提交，绘制为实心泳道圆点。 |
| `Branch` | `1` | 标记从基准泳道分叉出新分支的提交节点。 |
| `Merge` | `2` | 多父合并提交，绘制为带合并图标的圆环节点。 |

### `BranchGraphLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Describe` | `Func<string, string, string, string, string>` | `—` | 无障碍提交描述格式化函数 `(message, id, branch, author)`。 |
| `Before` | `string` | `"Before"` | 原始未合入历史策略按钮文本。 |
| `Merge` | `string` | `"Merge"` | Merge 策略按钮文本。 |
| `Rebase` | `string` | `"Rebase"` | Rebase 策略按钮文本。 |
| `Squash` | `string` | `"Squash"` | Squash 策略按钮文本。 |
| `StrategyGroup` | `string` | `—` | 策略 `radiogroup` 的无障碍名称。 |
| `JustNow` | `string` | `"Just now"` | 新生成的合并或压缩提交使用的时间文本。 |
| `CommitList` | `string` | `—` | 提交列表区域的无障碍名称。 |
| `GraphName` | `Func<string, string, string, string>` | `—` | 图表整体无障碍名称格式化函数 `(title, source, target)`。 |
| `BeforeSummary` | `Func<string, string, int, int, string>` | `—` | `Before` 策略摘要格式化函数 `(source, target, ahead, behind)`。 |
| `HistorySummary` | `Func<int, int, string>` | `—` | 无明确 PR 目标时的通用历史摘要函数 `(commits, branches)`。 |
| `MergeSummary` | `Func<int, string, string>` | `—` | `Merge` 策略摘要格式化函数 `(count, target)`。 |
| `RebaseSummary` | `Func<int, string, string>` | `—` | `Rebase` 策略摘要格式化函数 `(count, target)`。 |
| `SquashSummary` | `Func<int, string, string>` | `—` | `Squash` 策略摘要格式化函数 `(count, target)`。 |
| `MergeMessage` | `Func<int, string, string>` | `—` | 生成合并提交标题的格式化函数 `(prNumber, source)`。 |
| `SquashMessage` | `Func<string, int, string>` | `—` | 生成压缩提交标题的格式化函数 `(prTitle, prNumber)`。 |
| `Stats` | `Func<int, int, int, string>` | `—` | 差异统计无障碍播报函数 `(added, removed, files)`。 |
| `Files` | `Func<int, string>` | `—` | 详情卡页脚文件计数格式化函数。 |
| `Heads` | `Func<string, string>` | `—` | 分支头指针标签的无障碍格式化函数。 |

### `BranchGraphStrategy` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Before` | `0` | 展示原始未合并分支历史以及领先/落后提交统计。 |
| `Merge` | `1` | 预览生成双父合并提交、保留双方分支线的合入结果。 |
| `Rebase` | `2` | 将拉取请求提交抬起并重放至目标分支顶端，展示哈希重写。 |
| `Squash` | `3` | 将拉取请求全部提交折叠为目标分支上的单次提交。 |

## 相关组件

- [Timeline](/arc/timeline)：不含分支泳道的线性时间顺序动态流。
- [Reasoning tree](/arc/reasoning-tree)：对候选分支打分与剪枝的思维树搜索图解。
- [Agent timeline](/arc/agent-timeline)：展示多智能体随时间并行协作的时间线组件。
- [Table](/arc/table)：适合承载长篇完整仓库提交日志的数据表格组件。

## 源码

- `src/AwA.Arc.Special.Visuals/Illustrations/BranchGraph.cs`
- NuGet 包：`AwAUI.Arc.Special`

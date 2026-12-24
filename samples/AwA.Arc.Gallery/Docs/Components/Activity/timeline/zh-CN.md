---
title: "时间线"
summary: "纵向按时间顺序排列的活动流，支持语义色里程碑节点、连接导轨、日期分组、分类筛选与可折叠详情。"
---

<Demo name="Activity stream with live pulse & collapsible details" />

## 何时使用

`Timeline` 用于展示事件顺序与新近程度优先于横向数值对比的活动流。它自动按最新优先排序、按日历日分组（`Today`、`Yesterday` 或格式化日期），并通过保留式 `DrawingSurface` 绘制连接导轨与里程碑节点，同时支持按需折叠详情与分类筛选。

- **部署与 CI/CD 流水线动态**：用脉冲实时信标突出正在进行的灰度发布，配合成功合并与失败冒烟测试及可展开检查摘要，一目了然展示发布轨迹。
- **版本发布与项目里程碑**：用执行人头像或 Lucide 图标标注合并、打标与签核节点，并在副标题中附带 PR 或构建号上下文。
- **管理后台审计日志**：配合 `TimelineDensity.Compact` 与按需展开的变更前后详情，记录套餐变更、密钥轮换或权限修改，保持列表紧凑易扫读。
- **故障响应进展流**：按时间记录值班人员介入、自动扩缩容与恢复验证，将完整排查细节收纳在可折叠行中。

## 何时不用

- **需要按列排序、筛选或横向对比的记录**，例如按金额排序的账单或按登录时间排序的用户：请使用 [表格（Table）](/arc/table) 或 [数据网格（Data grid）](/arc/data-grid)。
- **具有固定顺序与当前激活步骤的流程**，例如结账或引导步骤：请使用 [步骤条（Stepper）](/arc/stepper)。
- **围绕单个对象展开的嵌套回复讨论**：请使用 [评论线程（Comment thread）](/arc/comment-thread) 或 [对话线程（Chat thread）](/arc/chat-thread)。
- **单条记录的当前状态提示**，例如发票上的“付款失败”：请在条目旁使用 [警告提示（Alert）](/arc/alert)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<Timeline Label="部署与评审动态"
          Events="@_events"
          Now="@_now"
          Density="TimelineDensity.Default"
          TimestampFormat="TimelineTimestampFormat.Relative"
          ShowDayHeaders="true"
          ShowCategoryFilter="true"
          OnExpandedChanged="@HandleExpandedChanged"
          OnCategoryChanged="@HandleCategoryChanged" />
```

### 命令式 C# 用法

```csharp
var timeline = new Timeline
{
    Label = "部署与评审动态",
    Now = DateTimeOffset.UtcNow,
    ShowDayHeaders = true,
    ShowCategoryFilter = true,
    DefaultExpandedIds = ["ev-live"],
    Events =
    [
        new TimelineEvent("ev-live", now.AddSeconds(-30), "rolling out edge-v2.18.4", "Deploy Bot")
        {
            Meta = "Canary 42% · p95 18ms",
            Category = "Deploy",
            Tone = TimelineTone.Accent,
            IsLive = true,
            RailStyle = TimelineRailStyle.Solid,
            Detail = "正在监控 12 个边缘节点的灰度指标，稳定 5 分钟后自动全量。",
        },
        new TimelineEvent("ev-merge", now.AddMinutes(-14), "merged Checkout redesign into main", "Ana Ruiz")
        {
            Meta = "PR #212 · 6 项检查通过",
            Category = "Review",
            Tone = TimelineTone.Success,
            Icon = ArcIcons.CircleCheck,
            RailStyle = TimelineRailStyle.Solid,
        },
    ],
};
```

## 示例

### 导轨样式与里程碑标记变体

混合使用 `TimelineRailStyle`（`Solid`、`Dashed`、`Pending`）与 `TimelineMarkerKind`（`Auto`、`Pulse`、`Icon`、`Ring`、`Dot`），区分实时任务、已完成步骤、试探性分支与待办计划。

<Demo name="Rail styles & milestone marker variants" />

### 紧凑密度与旧版 TimelineItem 兼容

切换为 `TimelineDensity.Compact` 可用于高密度审计日志（22 px 节点、更紧凑的垂直节奏），也可直接通过 `Items` 传入旧版 `TimelineItem` 记录实现零迁移兼容。

<Demo name="Compact density & legacy TimelineItem compatibility" />

## 结构与状态

### 结构

1. **分类筛选栏**：当 `ShowCategoryFilter` 为 `true` 且事件定义了 `Category` 时自动生成分类胶囊，并附带 `"All"` 全部选项（`SelectedCategory` / `OnCategoryChanged`）。
2. **日期分组标题**：当 `ShowDayHeaders` 为 `true`（`Events` 模式默认开启，旧版 `Items` 模式默认关闭）时，按 `HeadingLevel`（2–6 级）显示 `"Today"`、`"Yesterday"` 或本地化星期/日期及当日条数。
3. **保留式 `DrawingSurface` 节点与导轨**：每行绘制 28 px（`Default`）或 22 px（`Compact`）里程碑节点——按顺序优先选用 `Avatar`、`Icon`、实时脉冲信标、空心圆环 `Ring` 或实心圆点 `Dot`——并沿 `Solid`、`Dashed` 或 `Pending` 导轨连接至组内下一行。
4. **触发行与时间戳**：依次展示 `Actor`（如有）、`Title`、`Meta` 及依据 `Now`、`TimeZone` 与 `Culture` 格式化的时间（`Relative`、`Absolute` 或 `Both`）。带有非空 `Detail` 的行会显示展开箭头并可原位展开。
5. **按需懒加载详情子树**：折叠中的 `Detail` 在展开前完全不会挂载到视觉树（支持受控 `ExpandedIds`、`DefaultExpandedIds` 以及命令式 `Expand` / `Toggle`）。

### 命令式控制与诊断

- 通过 `OnReady` 获取 `Timeline` 实例，可直接调用 `IsExpanded(id)`、`Expand(id)`、`Collapse(id)`、`Toggle(id)` 或 `SetCategory(category)`。
- 只读属性 `SubtreeStats`、`BuildCount`、`HasActivePulseTimer`、`HasActiveAnimationTimer` 与 `ActiveCategory` 可用于性能与状态校验。

### 组合与外壳属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根容器，`Rest` 转发未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。所有事件均为标准 C# 委托回调（`Action`、`Action<T>`）。

### 设计令牌

该组件及其包样式表引用的令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

### 最佳实践

- 即便设置了 `Tone = TimelineTone.Danger` 或 `Success`，也务必在 `Title` 中写明结果（例如 `"Deploy failed: health check timed out"`），避免仅靠颜色传达状态。
- 为每个 `TimelineEvent` 分配稳定的 `Id`，确保新事件插入时已展开行的状态与展开动效保持准确。
- 在展示实时相对时间时，配合外部定时器定期更新 `Now` 并在视图卸载时停止计时；跨时区团队可显式指定 `TimeZone`。
- 仅在任务确处于运行中时启用 `IsLive = true`（或 `TimelineMarkerKind.Pulse`）；当屏幕中不再有实时节点时，共享脉冲调度器会自动停止。

## 动效

- **实时脉冲信标**：所有 `IsLive` / `Pulse` 节点共享同一个 `UIClock` 定时器，仅通过重绘保留式 `DrawingSurface` 更新扩散光环，每帧零 `Build()` 重建。
- **详情展开微动效**：展开某行时对详情容器执行命令式三次缓出透明度与纵向展开（`Full` 下 220 ms，`Reduced` 下 150 ms 仅淡入，`Off` 立即到位）。
- 遵循 `ArcThemeManager.MotionLevel` 与实例级 `MotionLevel`：**Reduced** 会停用实时脉冲定时器与位移动画；**Off** 立即切换。

## 无障碍与键盘

- **语义角色**：根容器使用 `role="region"` 并以 `Label` 作为 `aria-label`；事件流使用 `role="list"`；日期分组标题使用对应层级的语义标题（`HeadingLevel` 2–6）。
- **ARIA 属性**：可展开行暴露 `aria-expanded` 与 `aria-label`；分类筛选胶囊暴露 `aria-pressed`；装饰性导轨与节点对辅助技术隐藏。
- **漫游焦点导航**：上下方向键会自动跳过不可展开的纯文本行，仅在可交互行之间移动焦点。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowDown` | 将焦点移至下一条可展开的时间线行。 |
| `ArrowUp` | 将焦点移至上一条可展开的时间线行。 |
| `Home` | 跳转到第一条可展开的时间线行。 |
| `End` | 跳转到最后一条可展开的时间线行。 |
| `Enter` 或 `Space` | 展开或收起当前聚焦行的详情，或激活聚焦的分类筛选胶囊。 |

## API 参考

`Timeline` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `en-US` | 用于日期标题和时钟时间格式化的区域文化。 |
| `Density` | `TimelineDensity` | `Default` | 布局密度：`Default`（28 px 节点）或 `Compact`（22 px 节点）。 |
| `EmptyText` | `string` | `"No activity yet."` | 无匹配事件时展示的空状态提示文本。 |
| `HeadingLevel` | `int` | `3` | 日期分组标题的语义级别（限制在 `2..6`）。 |
| `IsNarrow` | `bool` | `false` | 为窄容器（<420 px）收紧水平内边距与间距。 |
| `Label` | `string` | `"Activity"` | 时间线区域的无障碍名称（`aria-label`）。 |
| `MotionLevel` | `ArcMotionLevel?` | `Theme default` | 实例级动效级别覆盖：`Full`、`Reduced` 或 `Off`。 |
| `Now` | `DateTimeOffset` | `UtcNow` | 用于计算相对时间（`"Now"`、`"9m"`、`"2h"`）和日期标题（`"Today"`、`"Yesterday"`）的参考时钟。 |
| `SelectedCategory` | `string?` | `null` | 受控的当前激活分类筛选值（`null` 表示全部）。 |
| `ShowCategoryFilter` | `bool` | `false` | 当事件包含 `Category` 时显示交互式分类筛选胶囊栏。 |
| `ShowDayHeaders` | `bool?` | `Auto` | 是否显示带数量统计的日期分组分割线（`Events` 模式默认 `true`，旧版 `Items` 默认 `false`）。 |
| `TimeZone` | `TimeZoneInfo` | `UTC` | 用于按日分组和时钟时间展示的时区。 |
| `TimestampFormat` | `TimelineTimestampFormat` | `Relative` | 时间展示格式：`Relative`、`Absolute` 或 `Both`。 |
| `DefaultExpandedIds` | `IReadOnlyList<string>?` | `null` | 首次渲染时默认展开的事件 ID 列表。 |
| `Events` | `IReadOnlyList<TimelineEvent>?` | `null` | 富事件列表，按最新优先排序并支持日期分组、执行人、图标/头像、实时脉冲、导轨样式、分类与折叠详情。 |
| `ExpandedIds` | `IReadOnlyList<string>?` | `null` | 受控的已展开事件 ID 列表。 |
| `Items` | `IReadOnlyList<TimelineItem>` | `Empty` | 向后兼容的旧版条目列表，包含 `Title`、`Description`、`Timestamp`、`Tone` 与可选 `Icon`。 |
| `OnCategoryChanged` | `Action<string?>?` | `null` | 所选分类筛选变更时触发。 |
| `OnExpandedChanged` | `Action<TimelineExpandedChangedEventArgs>?` | `null` | 某条可展开行打开或收起时触发。 |
| `OnReady` | `Action<Timeline>?` | `null` | 组件挂载时调用一次并传入实例，便于命令式控制或测试。 |
| `Class` | `string?` | `null` | 合并到时间线根容器的额外 Tailwind 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 合并到时间线根元素的额外 HTML/ARIA 属性。 |
| `ActiveCategory` | `string?` | `null` | 当前生效的只读分类筛选值。 |
| `BuildCount` | `int` | `0` | 用于诊断的只读 `Build()` 执行次数。 |
| `HasActiveAnimationTimer` | `bool` | `false` | 只读标志，指示详情展开微动效定时器是否正在运行。 |
| `HasActivePulseTimer` | `bool` | `false` | 只读标志，指示共享的实时节点脉冲定时器是否正在运行。 |
| `SubtreeStats` | `TimelineSubtreeStats` | `default` | 最近一次构建中已挂载与懒折叠子树的只读统计快照。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果、详情滑入与实时脉冲动画。 |
| `Reduced` | `1` | 减弱动效：使用快速淡入，无位移动画与脉冲定时器。 |
| `Off` | `2` | 关闭所有动效，状态立即切换。 |

### `TimelineDensity` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Default` | `0` | 标准垂直间距，配备 28 px 里程碑节点。 |
| `Compact` | `1` | 更紧凑的垂直节奏（22 px 节点、6 px 触发行垂直内边距、8 px 日期间距）。 |

### `TimelineEvent` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定唯一标识，展开状态与列表复用均以它为键。 |
| `At` | `DateTimeOffset` | `—` | 事件发生时间；`Events` 列表会按最新优先自动排序。 |
| `Actor` | `string?` | `null` | 执行该操作的人员或服务名称，以前景色中等字重排在行首。 |
| `Title` | `string` | `—` | 事件描述标题，与 `Actor` 衔接（如 `"merged Checkout redesign into main"`）。 |
| `Meta` | `string?` | `null` | 显示在标题下方的简短上下文，如 PR 编号、提交哈希或构建号。 |
| `Detail` | `object?` | `null` | 展开行时原位展示的详情内容：纯文本或任意 AwAUI `Node`。 |
| `Avatar` | `string?` | `null` | 人员事件的头像图片 URL。 |
| `Icon` | `SvgDocument?` | `null` | 系统事件使用的 Lucide `SvgDocument` 图标（无头像时使用）。 |
| `Tone` | `TimelineTone` | `Default` | 事件节点的语义色调；使用 `Success`/`Danger` 时也应在 `Title` 中写明结果。 |
| `Category` | `string?` | `null` | 供分类筛选栏使用的可选分类标签（如 `"Deploy"`、`"Security"`）。 |
| `MarkerKind` | `TimelineMarkerKind` | `Auto` | 显式节点样式覆盖；`Auto` 按 `Avatar > Icon > Pulse > Dot` 顺序选择。 |
| `RailStyle` | `TimelineRailStyle` | `Solid` | 绘制在该行下方的连接导轨样式（每组最后一行不绘制）。 |
| `IsLive` | `bool` | `false` | 为 `true` 时在保留式 `DrawingSurface` 上渲染脉冲实时信标。 |
| `Timestamp` | `string?` | `null` | 可选预格式化时间文本覆盖（供旧版 `TimelineItem` 适配使用）。 |
| `HasDetail` | `bool` | `false` | 计算属性，指示 `Detail` 是否包含可展开内容。 |

### `TimelineExpandedChangedEventArgs` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Item` | `TimelineEvent` | `—` | 展开状态发生变化的时间线事件行。 |
| `IsExpanded` | `bool` | `false` | 展开时为 `true`，收起时为 `false`。 |

### `TimelineItem` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 显示在行内的事件主标题。 |
| `Description` | `string?` | `null` | 可选的次要描述文本。 |
| `Timestamp` | `string?` | `null` | 预格式化的时间标签文本（如 `"10:02"`）。 |
| `Tone` | `TimelineTone` | `Default` | 里程碑节点的语义色调。 |
| `Icon` | `SvgDocument?` | `null` | 显示在节点圆圈内的可选 Lucide `SvgDocument` 图标。 |

### `TimelineMarkerKind` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 自动按 `Avatar > Icon > Pulse > Dot` 优先级选择节点样式。 |
| `Dot` | `1` | 居中于导轨的实心圆点，带表面色光环。 |
| `Ring` | `2` | 居中于导轨的空心圆环。 |
| `Icon` | `3` | 居中显示在语义着色圆圈内的 Lucide `SvgDocument` 图标。 |
| `Pulse` | `4` | 在保留式 `DrawingSurface` 上绘制的脉冲实时信标，零 DOM 重建。 |

### `TimelineRailStyle` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Solid` | `0` | 1 px 实线垂直连接导轨（默认）。 |
| `Dashed` | `1` | 1 px 虚线垂直连接导轨，适合试探性或分支里程碑。 |
| `Pending` | `2` | 半透明点状导轨，适合即将到来或待处理的步骤。 |

### `TimelineSubtreeStats` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `MountedRows` | `int` | `0` | 当前构建中渲染的事件行总数。 |
| `MountedDayHeaders` | `int` | `0` | 当前构建中渲染的日期分组标题数。 |
| `MountedDetails` | `int` | `0` | 当前已挂载的已展开详情子树数。 |
| `CollapsedDetails` | `int` | `0` | 当前未挂载的可展开行详情子树数。 |
| `LiveMarkers` | `int` | `0` | 注册到共享脉冲调度器的实时节点数。 |
| `MountedRails` | `int` | `0` | 行间渲染的保留式 `DrawingSurface` 连接导轨数。 |
| `TotalFilteredEvents` | `int` | `0` | 应用 `ActiveCategory` 筛选后的事件数。 |
| `TotalEvents` | `int` | `0` | 筛选前的源事件总数。 |

### `TimelineTimestampFormat` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Relative` | `0` | 今天 12 小时内显示相对时间（`"Now"`、`"9m"`、`"2h"`），其余显示时钟时间（`"9:41 AM"`）。 |
| `Absolute` | `1` | 始终显示绝对时钟时间（更早日期显示星期与完整日期）。 |
| `Both` | `2` | 同时展示紧凑相对时间标签与时钟时间。 |

### `TimelineTone` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Default` | `0` | 安静的中性表面色节点（默认）。 |
| `Neutral` | `0` | `Default` 的官方 AwA.Arc 别名。 |
| `Accent` | `1` | 强调色 / 品牌高亮色调。 |
| `Success` | `2` | 正向 / 已完成结果色调；请同时在 `Title` 中写明结果。 |
| `Warning` | `3` | 警示 / 降级状态色调。 |
| `Danger` | `4` | 错误 / 失败结果色调；请同时在 `Title` 中写明结果。 |

## 相关组件

- [评论线程（Comment thread）](/arc/comment-thread)：支持头像、时间戳与行内回复框的嵌套讨论串。
- [通知中心（Notification center）](/arc/activity-notification-center)：支持分类标签页、未读角标、铃铛弹出层与批量已读的持久化收件箱。
- [步骤条（Stepper）](/arc/stepper)：具有明确当前激活步骤的固定多步流程指示器。
- [表格（Table）](/arc/table)：用于按列排序和横向比较记录的结构化表格。

## 源码

- `src/AwA.Arc.Extras/Activity/Timeline.cs`
- NuGet 包：`AwAUI.Arc`

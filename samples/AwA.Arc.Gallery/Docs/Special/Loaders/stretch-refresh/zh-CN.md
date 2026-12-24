---
title: "拉伸刷新"
summary: "带弹性下拉阻力的动态流刷新卡片：下拉时列表行逐层拉开，中心指示线拉伸至阈值后激活刷新，松手即可同步新条目并伴随行位重排动画。"
---

<Demo name="StretchRefresh" />

## 何时使用

`StretchRefresh` 是一张支持下拉越过顶部阈值触发刷新的活动动态流卡片。顶部页眉包含 `Title`、向上浮现切换的 `Subtitle` 以及 36 px 圆形刷新按钮，下方是由可滚动列表层覆盖的柔和底槽。当位于动态流顶部向下拉动时（支持鼠标拖拽、触摸、触控笔以及滚轮/触控板向上过滚），列表层沿 `280·d / (d + 400)` 橡皮筋阻力曲线下移，顶部圆角渐变为 26 px，列表行按 `index · tension · 0.05` 拉开间距，同时 72 × 3 胶囊指示线从中心向外生长并在到达 `Threshold` 时恰好铺满全长。松手后列表层停留在 60 px 处运行 `RefreshHandler`；完成后通过自绘对勾（或异常叉号）播报结果，新条目自顶部错开落入，既有行则通过 FLIP 动画平滑滑向新位置。

- **动态信息流、收件箱与部署队列**：新条目从顶部不断涌入，用户需要按需下拉检查更新。
- **全输入方式一致的刷新面板**：鼠标拖拽、触摸、触控笔、顶部滚轮/触控板上滑与页眉按钮均触发同一套刷新编排。
- **需要明确传达刷新结果的动态流**：指示器在视觉与屏幕阅读器上同步告知结果（如 `"3 new updates"`）。

## 何时不用

- **从不刷新的静态内容**：请使用普通列表或 [表格](/arc/table)。
- **翻页查看更早的历史记录**：请使用 [分页](/arc/pagination)。
- **带日期节点的固定事件时间轴**：请使用 [时间线](/arc/timeline)。
- **持续自动推送的实时日志或聊天流**：实时推入更新即可，下拉手势会暗示内容已陈旧。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与特殊动效控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

配置 `Title`、`ItemsSource` 与 `RefreshHandler`（`Func<CancellationToken, Task<string?>>?`），并给出明确 `Height`（或定高父容器）以便列表在卡片内部滚动。在 `RefreshHandler` 返回简短结果文案**之前**把新条目插入集合（返回 `null` 或空串时显示 `Labels.Done`，抛出异常则进入 `Failed` 并显示 `Labels.Error`）。对于自定义数据类型，配合 `ItemKeySelector` 与 `ItemTemplate` 让保留行获得平滑的 FLIP 位移过渡。

### 声明式 `.awaui`

```xml
@using AwA.Arc.Special

<StretchRefresh Title="Northbeam activity"
                Subtitle="@_subtitle"
                ItemsSource="@_items"
                RefreshHandler="@HandleRefreshAsync"
                MaxWidth="376"
                Height="368" />
```

### 编程式 C#

```csharp
using System.Collections.ObjectModel;
using AwA.Arc.Special;
using AwAUI.UI;

var builds = new ObservableCollection<BuildItem>(initialBuilds);

var feed = new StretchRefresh
{
    Title = "Deploy queue",
    Subtitle = $"{builds.Count} builds waiting",
    ItemsSource = builds,
    ItemKeySelector = item => ((BuildItem)item).Id,
    ItemTemplate = item => new Text(((BuildItem)item).Name),
    Width = 340f,
    Height = 340f,
    RefreshHandler = async ct =>
    {
        var fresh = await api.FetchNewAsync(ct);
        foreach (var entry in fresh.Reverse())
        {
            builds.Insert(0, entry);
        }
        return fresh.Count == 1 ? "1 new build" : $"{fresh.Count} new builds";
    },
    OnRefreshCompletedDetail = e =>
    {
        if (e.IsFailed && e.Error is not null) log.Warn(e.Error);
    },
};
```

### 结构与状态

1. **页眉**：`Title`、带上升切换动画的 `Subtitle` 以及 36 px 圆形刷新按钮（刷新中图标旋转，结束时切换为对勾或叉号）。
2. **底槽**：位于列表层后方的柔和揭示区，内置 72 × 3 指示线与状态提示行（`Labels.PullHint`、`Labels.ReleaseHint`、`Labels.Refreshing` 及结果）。
3. **列表层**：承载滚动行列表的表面层，随下拉张力增大将顶部圆角剥离至 26 px。
4. **行**：由 `ItemTemplate` 渲染（`StretchRefreshActivity` 条目默认使用 `StretchRefreshActivityRow`）。

| 状态 | 屏幕呈现 |
| --- | --- |
| `Idle` | 列表层覆盖底槽，指示器隐藏 |
| `Pulling` | 出现间隙，次要色指示线从中心向外生长，显示 `"Pull to refresh"` |
| `Armed` | 下拉越过 `Threshold`：指示线拉满并微幅过伸，切换为前景色，显示 `"Release to refresh"` |
| `Refreshing` | 列表层停靠在向下 60 px 处，40% 亮段往返奔跑，页眉图标旋转，显示 `"Refreshing"` |
| `Done` | 指示线收缩淡出，自绘对勾并展示结果，新行落入，随后列表层弹回 |
| `Failed` | 指示线收缩淡出，显示危险色叉号与 `Labels.Error` 直至列表层回弹静止 |

### 最佳实践

- 务必在 `RefreshHandler` 返回**前**将新数据插入 `ItemsSource`，确保对勾显现、结果播报与新行入场动画同步编排。
- 提供稳定的 `ItemKeySelector`（或 `StretchRefreshActivity.Id`），避免既有行在刷新后被误判为全新行重新入场。
- 将动态流控制在约一两屏之内——行列表刻意不做虚拟化，以便每一行都能随下拉张力同步拉开间距。

## 动效

- 下拉通过 `280·d / (d + 400)` 阻力曲线 1:1 映射位移，各行按 `index · tension · 0.05` 向下展开间距，顶部圆角随张力圆润剥离至 `26 px`。
- 越过 `Threshold` 时，指示线轨道弹簧弹至 `1.12` 并在 `160 ms` 内过渡为前景色。
- 松手后列表层以临界阻尼弹簧（约 `0.4 s`）停靠在 `60 px` 处，40% 短段以 `700 ms` 单程往返运行，页眉图标每 `0.85 s` 旋转一圈。
- 任务完成后指示线缩至 `0.4`（`180 ms`），对勾在 `320 ms` 内沿笔画绘出，保留行在平滑弹簧上 FLIP 滑动归位，新行延迟 `100 ms` 后每行间隔 `60 ms` 从模糊中下落 `16 px` 入场，列表层在 `1.21 s` 后弹回。
- 遵循 `ArcThemeManager.MotionLevel`（或 `MotionLevelOverride`）：**Full** 播放完整橡皮筋下拉、行间距展开、过伸弹簧、FLIP 滑动与模糊落入；**Reduced** 保留下拉跟随与行间距展开，取消过伸并让静止段与图标以 `1.8 s` 呼吸透明度，新行仅淡入；**Off** 保持下拉追踪并立即切换文案与行。

## 无障碍与键盘

- 页眉按钮提供完整的键盘与开关访问入口（`aria-label` 取 `Labels.RefreshButton`），刷新忙时忽略点击而不丢失焦点。
- 动态流区域以 `Title` 命名，支持原生方向键、`PageUp`、`PageDown`、`Home` 与 `End` 滚动浏览。
- 礼貌型实时区域会播报 `"Refreshing"` 与最终 `ResultText`，活动行则同步未读标记与完整语义句子。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在页眉刷新按钮与可滚动动态流区域之间切换焦点。 |
| 按钮上的 `Enter` / `Space` | 以按钮方式启动刷新（`StretchRefreshTrigger.Button`）。 |
| `ArrowUp` / `ArrowDown` / `PageUp` / `PageDown` / `Home` / `End` | 在动态流视口内滚动列表内容。 |

## 响应式与性能说明

- 未指定 `Width` 时自动填充容器宽度直至 `MaxWidth`（默认 `376 px`），并在 `Height`（默认 `368 px`）内滚动。
- 当 `Narrow` 为 `true` 或视口宽度 `<= 475 px` 时，卡片自动移除外边框、圆角与背景以适配移动端贴边布局。
- 所有连续动效均通过 `DrawingSurfaceElement.InvalidatePaint()` 与命令式 `SetStyleOverride` 驱动，零每帧 DOM 重建。

## API 参考

`StretchRefresh` 的公开属性、回调、事件、方法与只读状态：

| 属性 / 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Northbeam activity"` | 动态流标题及无障碍区域名称。 |
| `Subtitle` | `string?` | `"Updated 12 min ago"` | 标题下方的简短状态，更新时带上升切换动画。 |
| `ItemsSource` | `IEnumerable?` | `null` | 动态条目数据源（最新在前），自动响应 `INotifyCollectionChanged`。 |
| `Items` | `IReadOnlyList<StretchRefreshActivity>?` | `null` | 历史兼容列表属性；可观测集合请优先使用 `ItemsSource`。 |
| `ItemKeySelector` | `Func<object, object>?` | `null` | 用于 FLIP 追踪的稳定键选择器；默认使用 `StretchRefreshActivity.Id` 或对象引用。 |
| `ItemTemplate` | `Func<object, Node>?` | `null` | 自定义行构建器；为 `null` 时使用 `StretchRefreshActivityRow` 或纯文本。 |
| `Threshold` | `float` | `72` | 经阻力换算后激活刷新所需的下拉像素阈值。 |
| `RefreshHandler` | `Func<CancellationToken, Task<string?>>?` | `null` | 异步刷新处理程序，返回结果文本（为空使用 `Labels.Done`）；抛异常进入 `Failed`。 |
| `OnRefresh` | `Func<IReadOnlyList<StretchRefreshActivity>?>?` | `null` | 兼容同步刷新回调，返回新增置顶条目。 |
| `OnRefreshCompleted` | `Action<int>?` | `null` | 兼容完成回调，传入新增置顶条目数。 |
| `OnRefreshStarted` | `Action<StretchRefreshStartedEventArgs>?` | `null` | 刷新开始前触发的回调（同时提供 `RefreshStarted` 事件）。 |
| `OnRefreshCompletedDetail` | `Action<StretchRefreshCompletedEventArgs>?` | `null` | 刷新完成或失败时触发的回调（同时提供 `RefreshCompleted` 事件）。 |
| `Labels` | `StretchRefreshLabels` | `StretchRefreshLabels` | 本地化提示语、状态文本与刷新按钮名称集合。 |
| `SimulatedLatency` | `TimeSpan` | `1150 ms` | 未提供自定义处理程序时，内置示例动态流的模拟耗时。 |
| `Width` | `float?` | `null` | 可选固定宽度（逻辑像素）。 |
| `MaxWidth` | `float?` | `null` | 可选最大宽度（`Width` 未设置时默认 `376 px`）。 |
| `Height` | `float?` | `null` | 可选高度（默认 `368 px`）。 |
| `Narrow` | `bool?` | `null` | 强制无边框窄屏模式（`null` 时在视口宽度 `<= 475 px` 自动启用）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的实例级动效等级覆盖。 |
| `OnReady` | `Action<StretchRefresh>?` | `null` | 组件挂载时触发，便于调用 `RefreshAsync()` 或 `Reset()`。 |
| `Class` | `string?` | `null` | 合并到根节点上的 Tailwind/Arc 工具类。 |
| `Style` | `string?` | `null` | 应用于根节点的内联 CSS 样式。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `State` | `StretchRefreshState` | `Idle` | 只读当前下拉与刷新状态。 |
| `IsRefreshing` | `bool` | `false` | 只读标记：`RefreshHandler` 执行期间为 `true`。 |
| `IsBusy` | `bool` | `false` | 只读标记：从刷新开始直到列表层回弹至 `Idle` 期间为 `true`。 |
| `PullOffset` | `double` | `0` | 只读当前列表层下拉位移（逻辑像素，静止 `0`，刷新停靠 `60`）。 |
| `Tension` | `double` | `0` | 只读当前行间距张力系数。 |
| `TrackScale` | `double` | `1` | 只读指示线缩放值（常规 `1`、待触发 `1.12`、收起 `0.4`）。 |
| `RunPosition` | `double` | `0` | 只读刷新运行亮段当前位置（`0..1.5`）。 |
| `RunPulse` | `double` | `1` | 只读减弱动效下运行亮段的呼吸透明度。 |
| `SpinAngle` | `double` | `0` | 只读页眉刷新图标当前旋转角度（度）。 |
| `HasBuiltinChanges` | `bool` | `false` | 只读标记：内置示例动态流是否已被刷新更新。 |

公开方法：`Task<bool> RefreshAsync()` 与 `void Reset()`。

## 配套类型

### `StretchRefreshState`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Idle` | `0` | 静止状态，列表层覆盖底槽。 |
| `Pulling` | `1` | 列表层被向下拉动，但尚未达到 `Threshold`。 |
| `Armed` | `2` | 下拉已越过 `Threshold`；松手即触发刷新。 |
| `Refreshing` | `3` | 刷新执行中；列表层停靠在 60 px 处且指示线运行。 |
| `Done` | `4` | 刷新成功；展示对勾与结果文本，同时新行落入。 |
| `Failed` | `5` | 刷新失败；展示危险色叉号与 `Labels.Error` 直至归位。 |

### `StretchRefreshTrigger`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pull` | `0` | 鼠标、手写笔或触摸拖拽越过 `Threshold` 后松手触发。 |
| `Wheel` | `1` | 滚轮或触控板在顶部过滚越过 `Threshold` 后停止滑动触发。 |
| `Button` | `2` | 通过指针、`Enter` 或 `Space` 点击页眉刷新按钮触发。 |
| `Code` | `3` | 通过代码调用 `RefreshAsync()` 触发。 |

### `StretchRefreshActivityTone`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Neutral` | `0` | 中性收据图标（如账单或付款事件）。 |
| `Success` | `1` | 绿色圆圈对勾图标（如构建通过或任务完成）。 |
| `Danger` | `2` | 红色圆圈叉号图标（如构建失败或拒绝操作）。 |
| `Person` | `3` | 为 `Actor` 生成的圆形 OKLCH 渐变头像。 |

### `StretchRefreshLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PullHint` | `string` | `"Pull to refresh"` | `Pulling` 期间指示线下方提示语。 |
| `ReleaseHint` | `string` | `"Release to refresh"` | 进入 `Armed` 后指示线下方提示语。 |
| `Refreshing` | `string` | `"Refreshing"` | `Refreshing` 期间显示并播报的状态文本。 |
| `Done` | `string` | `"Up to date"` | `RefreshHandler` 返回 `null` 或空串时的默认完成文案。 |
| `Error` | `string` | `"Couldn't refresh"` | `RefreshHandler` 抛出异常时显示并播报的错误文案。 |
| `RefreshButton` | `string` | `"Refresh"` | 页眉刷新按钮的无障碍 `aria-label`。 |

### `StretchRefreshStartedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Trigger` | `StretchRefreshTrigger` | `—` | 启动本次刷新周期的输入来源。 |

### `StretchRefreshCompletedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Trigger` | `StretchRefreshTrigger` | `—` | 启动本次刷新周期的输入来源。 |
| `ResultText` | `string` | `—` | 最终展示与播报的结果或错误文本。 |
| `Error` | `Exception?` | `—` | `RefreshHandler` 抛出的异常，成功时为 `null`。 |
| `IsFailed` | `bool` | `—` | 刷新周期是否以 `Failed` 结束。 |

### `StretchRefreshActivity`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于刷新前后 FLIP 追踪的稳定唯一键。 |
| `Actor` | `string` | `—` | 发起该活动的成员或系统名称。 |
| `Action` | `string` | `—` | 描述动作的动词短语。 |
| `Target` | `string?` | `null` | 可选的受影响对象或资源名称。 |
| `Meta` | `string?` | `null` | 次要时间戳或上下文元信息行。 |
| `Quote` | `string?` | `null` | 可选的引用评论或摘要块。 |
| `Tone` | `StretchRefreshActivityTone` | `Person` | 头像或状态图标视觉类型。 |
| `IsUnread` | `bool` | `false` | 为 `true` 时在行旁显示强调色未读圆点。 |
| `AvatarSeed` | `int` | `0` | 用于生成确定性 OKLCH 渐变头像的种子值。 |
| `PhotoSeed` | `int?` | `null` | 可选内联 4:3 图片附件生成种子。 |
| `Sentence` | `string` | `—` | 组合 `Actor`、`Action` 与 `Target` 的可读完整句子。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整拉伸阻力、行间距展开、过伸弹簧、FLIP 滑动与模糊入场。 |
| `Reduced` | `1` | 减弱动效：保留下拉与行展开，列表层直接跳转，刷新中呼吸透明度。 |
| `Off` | `2` | 关闭动效：保留下拉追踪，文案与行变更立即生效。 |

## 相关组件

- [时间线](/arc/timeline)：带里程碑节点的固定事件历史展示。
- [分页](/arc/pagination)：用于翻阅历史记录页码的分页器。
- [骨架屏](/arc/skeleton)：初次加载动态流内容时的占位条。
- [黑洞吞噬](/arc/black-hole)：将选中列表行吸入奇点的引力删除过渡。

## 源码

- `src/AwA.Arc.Special.Motion/Loaders/StretchRefresh.cs`
- NuGet 包：`AwAUI.Arc.Special`

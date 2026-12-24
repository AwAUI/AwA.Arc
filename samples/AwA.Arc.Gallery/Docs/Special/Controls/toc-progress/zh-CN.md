---
title: "ToC progress"
summary: "与滚动位置联动的文章目录导轨：随标题层级呈 S 形弯折缩进，伴随阅读进度填充高亮当前章节，并在标题旁滚动显示剩余分钟数。"
---

<Demo name="TocProgress" />

## 何时使用

`TocProgress` 放置在长文章、技术指南或政策条款旁，实时追踪读者的阅读位置。一条 1.5 px 导轨沿标题列表向下延伸，在 1–3 级标题层级变化处以 14 px 三次贝塞尔 S 形弯折跨入对应缩进通道；已读部分由 2 px 强调色线条填充并由带 2 px 净空隙的 7 px 指示标记领跑——抵达某节时该标题高亮为当前章节，上方已读条目转为次要文本色，下方未读条目保持柔和色。标题旁滚动显示预计剩余分钟数（读完后变为带绿色对勾的 `"Finished"`）或百分比；点击任意标题即可平滑滚动正文并沿导轨描过中间各节。

- **开发者文档、指南与更新日志**：读者在章节间快速跳转，同时一眼了解当前所在深度。
- **技术长文与深度专栏**：展示剩余阅读分钟数，帮助读者预估阅读投入。
- **独立滚动容器内的阅读视图**：帮助抽屉、阅读器弹窗或分栏文档页面。

## 何时不用

- **不足四个标题的短页面**：普通锚点链接列表更加轻便直观。
- **彼此互斥的平行视图**而非同一篇文章的章节：请使用[选项卡 (Tabs)](/arc/tabs)。
- **需要按顺序逐一完成的操作步骤**：请使用[步骤条 (Stepper)](/arc/stepper)。
- **仅需展示整体进度而不需要章节跳转**：请使用[进度条 (Progress)](/arc/progress)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Surfaces 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

将 `Target` 绑定到正文的 `ScrollController`，并用 `data-arc-toc-heading`（及可选 `data-arc-toc-level="2"` 或 `"3"`）标记正文标题，或直接传入 `Entries`。

```xml
@using AwA.Arc.Special

<div class="grid gap-4" style="grid-template-columns: 1fr 224px; height: 400px;">
    <div ScrollController="@articleScroll" class="overflow-y-auto">
        <div class="flex flex-col gap-3">
            <text data-arc-toc-heading="安装" class="text-lg font-semibold">安装</text>
            <text class="text-secondary">在项目中安装 AwAUI.Arc.Special 包。</text>
            <text data-arc-toc-heading="配置选项" data-arc-toc-level="2" class="text-base font-medium">配置选项</text>
            <text class="text-secondary">所有选项均具备开箱即用的合理默认值。</text>
        </div>
    </div>
    <TocProgress Target="@articleScroll"
                 ReadingOffset="28"
                 ReadingTime="5" />
</div>
```

### C# 代码用法

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var articleScroll = new ScrollController();

var article = new Div
{
    ScrollController = articleScroll,
    Class = "flex-1 overflow-y-auto",
    Children =
    [
        TocProgress.Heading(new Text("安装") { Class = "text-lg font-semibold" }, "安装", level: 1),
        new Text("在项目中引入依赖包。"),
        TocProgress.Heading(new Text("配置选项") { Class = "text-base font-medium" }, "配置选项", level: 2),
        new Text("所有选项均有默认值。"),
    ],
};

var toc = new TocProgress
{
    Target = articleScroll,
    ReadingOffset = 28,
    ReadingTime = 5,
    OnActiveIndexChanged = e => logger.Info($"当前章节: {e.Entry?.Title}"),
};
```

### 阅读基线、末尾吸附与紧凑模式

当某个标题越过“阅读基线”时即判定为到达该节。若正文上方存在吸顶页头，可将 `ReadingOffset` 设为页头高度加留白（16–32 px），点击目录后标题将精确停靠在该位置；若保持 `double.NaN`，阅读基线默认位于视口顶部向下 `ActivationRatio`（25%）处，跳转时标题停在顶部下方 `ScrollMargin`（16 px）。接近文章末尾时，阅读基线会平滑下移至视口底部，确保较短的末尾章节在滚动到底时仍可激活。

当 `ReadingTime` 为 `double.NaN` 时，组件会按每分钟 230 词自动统计 `Target.Element` 中的总词数（独立模式下默认 5 分钟）。将 `ShowsTimeLeft` 设为 `false` 可改用 `ShowsPercent` 显示阅读百分比；当目录标题需要与正文标题不同时，可直接传入 `Entries`。

`DisplayMode="TocProgressDisplayMode.Auto"`（默认）在宽屏下显示完整 S 形导轨列表，在视口宽度低于 640 px 时自动收拢为带 20 px 进度环和当前章节名的 40 px 紧凑胶囊按钮（点击在弹出层中展开完整目录）；也可设为 `Compact` 或 `List` 强制固定形态。

## 结构与状态

1. **标题栏**：13 px 中等字重 `Title`（`"On this page"`），右侧为 12 px 等宽数字显示的剩余分钟数（`"4 min left"`，读完变为带绿色对勾的 `"Finished"`）或阅读百分比。
2. **阶梯 S 形导轨**：1.5 px 轨道为每个层级分配间距 12 px 的独立通道，层级变化处以 14 px 三次曲线 S 形弯折衔接；已读部分以 2 px 强调色线填充，末端带有留白 2 px 的 7 px 指示点。
3. **章节行**：13 px 标题（4 px 内边距），一级缩进 22 px，每深一级增加 12 px；未读保持柔和色、已读转为次要色、当前章节为完整前景色。

### 内容准则

建议大多数长文控制在 2 个层级（最多 3 级），避免逐行频繁切换层级造成导轨剧烈锯齿；标题保持精炼，避免多行折行过多；若正文包含大量代码块，建议显式传入准确的 `ReadingTime`。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **阅读进度弹簧**：连续阅读位置（章节序号 + 节内进度）由临界阻尼弹簧平滑追踪（约 100 ms 过半、约 0.4 s 停稳），滚轮逐格滚动时指示点滑行顺畅且不会越过当前章节。
- **点击平滑滚动**：点击目录行时使用 `ArcMotionPresets.Smooth` 弹簧滚动 `Target`，导轨同步沿途描过中间每一节；一旦用户接管滚轮或拖动滚动条立即停止自动滑行。
- **行状态与读数过渡**：行文字颜色在 240 ms 内过渡，剩余分钟数伴随 8 px 纵向滑动与轻微模糊滚动至新数字或 `"Finished"`。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用弹簧追踪、平滑滚动与数字滚动；**Reduced** 直接跟随滚动、跳转不带滑行、读数交叉淡化；**Off** 所有变化立即生效。

## 无障碍与键盘

- 渲染为由 `Title` 命名的导航地标（`"On this page"`），当前章节行标记 `aria-current`，并在文字对比度之外同时提供“已读 / 当前章节”状态语义。
- 装饰性导轨线条、指示点与进度环对辅助技术隐藏；剩余时间采用静态文本，不会在每次滚动时频繁触发实时区域播报。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在目录章节链接（或紧凑胶囊按钮）之间移动焦点 |
| `ArrowUp` / `ArrowDown` | 将焦点移至上一行或下一行章节 |
| `Home` / `End` | 跳到第一行或最后一行章节 |
| `Enter` / `Space` | 将目标文章滚动到聚焦章节（或在紧凑模式下开关弹出目录） |
| `Escape` | 关闭紧凑模式弹出层并将焦点归还胶囊按钮 |

## API 参考

`TocProgress` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActivationRatio` | `double` | `0.25` | 阅读基线距视口顶部的比例（`0..1`），在 `ReadingOffset` 为 `NaN` 时生效。 |
| `ActiveIndex` | `int?` | `null` | 可选受控当前章节索引（未设置 `Target` 的独立模式下使用）。 |
| `DisplayMode` | `TocProgressDisplayMode` | `TocProgressDisplayMode.Auto` | 展示模式：`Auto`（640 px 断点）、`List` / `Sidebar` 或 `Compact`。 |
| `Labels` | `TocProgressLabels` | `TocProgressLabels` | 本地化文本与无障碍名称配置。 |
| `Progress` | `double?` | `null` | 可选受控整体阅读进度（`0..1`，独立模式下使用）。 |
| `ReadingOffset` | `double` | `NaN` | 阅读基线距视口顶部的像素偏移（`NaN` 时采用 `ActivationRatio`）。 |
| `ReadingTime` | `double` | `NaN` | 文章总阅读时长（分钟）；`NaN` 时按 230 词/分钟自动估算（独立模式默认 5 分钟）。 |
| `ScrollMargin` | `double` | `16` | `ReadingOffset` 为 `NaN` 时点击跳转标题顶部预留的像素边距。 |
| `ShowsPercent` | `bool` | `true` | 当 `ShowsTimeLeft` 为 `false` 时是否在标题旁显示阅读百分比。 |
| `ShowsTimeLeft` | `bool` | `true` | 是否在标题旁滚动显示剩余阅读分钟数（读完显示 `"Finished"`）。 |
| `Target` | `ScrollController?` | `null` | 所追踪并驱动滚动的文章 `ScrollController`。 |
| `Title` | `string` | `"On this page"` | 目录顶部标题以及导航地标的无障碍名称。 |
| `Entries` | `IReadOnlyList<TocProgressEntry>?` | `null` | 显式有序章节列表；为 `null` 时自动收集 `Target` 内带 `TocProgress.Heading(...)` 的标题。 |
| `OnActiveChanged` | `Action<int, TocProgressEntry>?` | `null` | 当前激活章节变化时触发（返回索引与条目）。 |
| `OnActiveIndexChanged` | `Action<TocProgressActiveChangedArgs>?` | `null` | 包含旧索引、新索引与可空条目的完整章节变更回调。 |
| `OnReady` | `Action<TocProgress>?` | `null` | 挂载后触发，便于调用 `ScrollTo(index)`、`Refresh()`、`ToggleCompactPopup()` 或 `CloseCompactPopup()`。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 CSS 类名。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `CurrentActiveIndex` | `int` | `只读` | 当前激活章节索引（到达首个标题前为 `-1`）。 |
| `CurrentProgress` | `double` | `只读` | 整体滚动/阅读进度（`0..1`）。 |
| `CurrentReading` | `double` | `只读` | 沿阶梯导轨的连续阅读位置（章节索引 + 小数进度）。 |
| `DisplayedHeaderText` | `string` | `只读` | 当前标题栏右侧显示文本（如 `"4 min left"`、`"Finished"`、`"42%"`）。 |
| `IsCompact` | `bool` | `只读` | 当前是否处于紧凑胶囊按钮形态。 |
| `IsFinished` | `bool` | `只读` | 是否已进入读完完成状态。 |
| `IsPopupOpen` | `bool` | `只读` | 紧凑模式下弹出目录是否处于打开状态。 |
| `LineLength` | `double` | `只读` | 阶梯导轨展平后的总弧长（逻辑像素）。 |
| `MarkerDistance` | `double` | `只读` | 当前指示标记沿导轨的弧长距离。 |
| `MarkerPoint` | `Point` | `只读` | 当前指示标记在列表坐标系中的二维坐标。 |
| `Sections` | `IReadOnlyList<TocProgressEntry>` | `只读` | 当前生效的章节条目列表。 |
| `TotalMinutes` | `double` | `只读` | 生效的总阅读时长（分钟，`ReadingTime` 或词数估算值）。 |

## 配套类型

### `TocProgressActiveChangedArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `OldIndex` | `int` | `—` | 变更前的章节索引（无则为 `-1`）。 |
| `NewIndex` | `int` | `—` | 变更后的当前章节索引（位于首个标题之前为 `-1`）。 |
| `Entry` | `TocProgressEntry?` | `null` | 当前激活的 `TocProgressEntry`；`NewIndex < 0` 时为 `null`。 |

### `TocProgressDisplayMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Auto` | `0` | 宽屏显示完整阶梯列表，视口窄于 640 px 时自动收拢为紧凑胶囊按钮。 |
| `List` | `1` | 始终显示带 S 形弯折导轨的完整行内列表。 |
| `Compact` | `2` | 始终显示带 20 px 进度环的紧凑胶囊按钮，点击后在弹出层中展示目录。 |
| `Sidebar` | `1` | 与 `List` 等价的兼容别名。 |

### `TocProgressEntry` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 章节条目的稳定唯一标识。 |
| `Title` | `string` | `—` | 显示在目录中的章节标题。 |
| `Level` | `int` | `1` | 标题层级（`1`–`3`），决定导轨横向缩进通道。 |
| `Position` | `double` | `0.0` | 未绑定 `Target` 的独立模式下使用的归一化进度位置（`0..1`）。 |
| `Target` | `Ref<Element>?` | `null` | 可选指向 `Target` 内标题元素的 `Ref<Element>`。 |
| `TargetId` | `string?` | `null` | 可选 `Target` 内标题元素的 DOM `id`。 |
| `ClampedLevel` | `int` | `计算属性` | 限制在 `1..3` 范围内的有效层级。 |

### `TocProgressLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"On this page"` | 默认列表标题及导航地标无障碍名称。 |
| `Percent` | `Func<int, string>` | `"{0}%"` | `ShowsTimeLeft` 为 `false` 时的阅读百分比格式化委托。 |
| `Current` | `string` | `"current section"` | 当前激活章节行的无障碍状态说明。 |
| `Read` | `string` | `"read"` | 已读章节行的无障碍状态说明。 |
| `CompactName` | `Func<string?, int, string>` | `"Contents, {0}, {1}% read"` | 紧凑胶囊按钮无障碍名称格式化委托。 |
| `CompactIdle` | `string` | `"Contents"` | 尚未到达首个章节时紧凑按钮的标签。 |
| `TimeLeft` | `Func<int, string>` | `"{0} min left"` | 剩余分钟数格式化委托。 |
| `Finished` | `string` | `"Finished"` | 整篇文章阅读完成后绿色对勾旁显示的文案。 |

## 相关组件

- [进度条 (Progress)](/arc/progress)：不带章节导航的纯线性进度条。
- [步骤条 (Stepper)](/arc/stepper)：按顺序推进的多步骤流程指示器。
- [滚动区域 (Scroll area)](/arc/scroll-area)：适合承载长篇文章的定制滚动容器。
- [选项卡 (Tabs)](/arc/tabs)：用于同级视图切换而非文内滚动定位。

## 源码

- `src/AwA.Arc.Special.Surfaces/Navigation/TocProgress.cs`
- NuGet 包：`AwAUI.Arc.Special`

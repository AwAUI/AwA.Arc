---
title: "拟真翻页书册"
summary: "从封面打开的小型翻页书册：拖动书角沿实时垂直平分线折起页面，呈现未镜像背面、柱面卷曲高光与投射阴影。"
---

<Demo name="PageCurl" />

## 何时使用

`PageCurl` 将一组有序页面呈现在一本具有实体触感的小书或杂志中。书本默认在右侧以封面状态开启：轻点右页向后翻页、轻点左页向前翻回，或抓取任意书角拖动，书页便沿着角点与指针间的垂直平分线自然折起。借助 `CaptureSubtreeSnapshot` 实时画面捕获，翻起的书角展示未镜像的真实背面、折痕处的柱面高光卷边、下层书页的折缝阴影以及七层柔和下投阴影，并在底部提供页码读数与翻页按钮。

- **线上画册、期刊与手册**：把印刷品搬到界面中，让访客按跨页顺序逐页翻阅。
- **短篇图文故事与菜单**：适合 8 至 20 页的季节菜单、短篇作品集或发布会节目单。
- **轻量引导与封面展示**：借助首次挂载时的书角轻翘逗引（Tease），直观提示可拖拽交互。

## 何时不用

- **较长的可搜索文档或说明书**：一页一页翻阅数十页效率较低；请改用可滚动长页或 [Carousel](/arc/carousel)。
- **需要缩放或划词复制的密集文本**：书页按固定槽位尺寸渲染且整页为拖拽热区，不支持文本选择与放大。
- **无固定顺序的卡片叠**：如果条目更像可以甩走的一叠卡片而非连续页码，请使用 [Card stack](/arc/card-stack)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Motion 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special
@using AwAUI.UI

<PageCurl Label="Field notes" MaxWidth="520" PageAspect="0.72">
    <Div Class="flex h-full w-full items-end bg-[#2B2622] p-5 text-white">
        <Text>No. 07 · Slow mornings</Text>
    </Div>
    <Div Class="flex h-full w-full flex-col justify-center p-5">
        <Text>Page two</Text>
    </Div>
    <Div Class="flex h-full w-full flex-col justify-center p-5">
        <Text>Page three</Text>
    </Div>
</PageCurl>
```

### C# 示例

```csharp
using AwA.Arc.Special;
using AwAUI.UI;

var book = new PageCurl
{
    Label = "Field guide",
    Width = 480f,
    PageAspect = 0.72,
    Items = ["Cover", "Ferns", "Lavender", "Mint", "Thyme"],
    PageTemplate = item => new Div
    {
        Class = "flex h-full w-full items-center p-5",
        Children = [new Text(item.ToString() ?? "") { Class = "text-lg font-semibold" }],
    },
    OnSpreadChanged = spread => currentSpread.Value = spread,
};
```

### 页面来源与跨页排版

书页按阅读顺序通过 `Children`、`PageNodes`、`Front`/`Back`、`Items` + `PageTemplate` 或结构化的 `Pages`（`IReadOnlyList<PageCurlPage>`）传入。第 1 页为封面，单独停靠在右侧（`Spread = 0`）；第 `n` 个跨页同时显示第 `2n` 与 `2n + 1` 页。总页数为偶数时，最后一页作为封底单独位于左侧；合上封面或封底时书本自动居中对齐。

- **尺寸控制**：`Width`（或未设置时默认 `520px` 的 `MaxWidth`）容纳并排两页，单页高度由 `PageAspect`（默认 `0.72`）推算。书页内部请保持纯展示且尺寸自洽，避免放入需要点击的小控件。
- **逗引与角标提示**：开启 `Tease` 后，首次挂载时封面右下角会轻翘 25% 幅度并回落（首次翻页前鼠标悬停也会以半幅度触发，至少间隔 2.5 秒），旁侧显示 `"Drag the corner"`（`Hint`）。将 `Hint` 设为 `null` 可隐藏并收起提示区；一旦发生拖动、点按、按键或按钮翻页，提示会永久淡出。
- **受控与命令式翻页**：通过 `Spread` 与 `OnSpreadChanged` 受控同步当前跨页，或借助 `OnReady` 获取实例后调用 `NextSpread()`、`PreviousSpread()` 与 `PlayTease()`。设置 `ShowControls = false` 可隐藏底部控制栏。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **垂直平分线折页**：拖动书角或书边时实时计算角点与指针的中垂线作为折痕（限制在距书脊一页宽范围内）。松手越过中线或甩动速度超过 `450 px/s` 时，沿释放速度在临界阻尼弹簧上完成翻页；否则平顺落回原页。
- **弧线抬起与多层次阴影**：点击页面、方向键与底部按钮会沿正弦抬升弧线翻页，并同步绘制 7 层下投阴影与折缝明暗渐变。
- **动效等级**：由 `UIClock` 驱动在 `DrawingSurface` 上渲染，翻页过程无逐帧布局重建；在 **Reduced** 或 **Off** 模式下跳过逗引与悬停抬角，跨页直接切换。

## 无障碍与键盘

- 书本舞台设置 `role="group"` 与 `aria-label`（取自 `Label`），配合 `aria-live="polite"` 隐藏状态区实时播报当前页码（如 `"Page 2 and 3 of 8"`）。
- 正在翻动或离屏预备的页面标为 `aria-hidden="true"`；底部上一页/下一页按钮具有明确的无障碍标签，并在封面/封底处自动禁用。

| 按键 | 操作 |
| --- | --- |
| `ArrowRight` / `PageDown` | 翻到下一个跨页。 |
| `ArrowLeft` / `PageUp` | 翻回上一个跨页。 |
| `Enter` / `Space` | 在聚焦底部上一页/下一页按钮时触发翻页。 |
| `Tab` / `Shift+Tab` | 在书本容器与底部翻页按钮之间移动焦点。 |

## API 参考

`PageCurl` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Hint` | `string?` | `"Drag the corner"` | 首次交互前显示在右下角外的提示文字；设为 `null` 则隐藏并折叠高度。 |
| `Label` | `string` | `"Book"` | 书本容器的无障碍名称。 |
| `MaxWidth` | `float?` | `null` | 未设置 `Width` 时的最大书本宽度（默认 `520` 逻辑像素）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例动效等级覆盖（默认读取 `ArcThemeManager.MotionLevel`）。 |
| `PageAspect` | `double` | `0.72` | 单页宽高比（宽度除以高度）。 |
| `ShowControls` | `bool` | `true` | 是否在书本下方显示页码读数及上/下一页按钮。 |
| `Spread` | `int?` | `null` | 受控跨页索引（`0` 为合上的封面；第 `n` 跨页显示第 `2n` 与 `2n + 1` 页）。 |
| `Tease` | `bool` | `true` | 首次挂载及首次翻页前悬停时是否轻翘封面书角提示。 |
| `Width` | `float?` | `null` | 显式指定书本总宽度（逻辑像素，并排容纳两页）。 |
| `Items` | `IReadOnlyList<object>?` | `null` | 通过 `PageTemplate` 渲染为书页的数据条目集合。 |
| `Pages` | `IReadOnlyList<PageCurlPage>?` | `null` | 未提供子节点或 `Items` 时使用的结构化书页数据。 |
| `Back` | `Node?` | `null` | 单张折页模式下可选的背面节点。 |
| `Front` | `Node?` | `null` | 单张折页模式下可选的正面节点。 |
| `HintNode` | `Node?` | `null` | 替换默认文字与箭头提示的自定义节点。 |
| `PageNodes` | `IReadOnlyList<Node>?` | `null` | 按阅读顺序传入的 AwAUI 页面节点列表。 |
| `OnReady` | `Action<PageCurl>?` | `null` | 挂载完成后回传组件实例，便于调用 `NextSpread`、`PreviousSpread`、`PlayTease`。 |
| `OnSpreadChanged` | `Action<int>?` | `null` | 翻页落定至新跨页时触发。 |
| `PageTemplate` | `Func<object, Node>?` | `null` | 为 `Items` 中每条数据生成页面 `Node` 的模板函数。 |
| `Children` | `NodeList?` | `null` | 按阅读顺序传入的 AwAUI 子节点集合（第 1 项为封面）。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |
| `Chevron` | `(double Opacity, int Direction)` | `(0, 0)` | 只读悬停翻页箭头的不透明度与方向（`+1` 右、`-1` 左、`0` 无）。 |
| `CurrentSpread` | `int` | `0` | 只读逻辑跨页索引（触发翻页时立即更新）。 |
| `IsDragging` | `bool` | `false` | 只读属性，指示当前是否处于指针拖拽折页中。 |
| `IsHintDismissed` | `bool` | `false` | 只读属性，指示用户是否已完成首次交互并收起提示。 |
| `IsTurning` | `bool` | `false` | 只读属性，指示当前是否正在拖拽、回弹或沿弧线翻页。 |
| `PageCount` | `int` | `6` | 只读属性，当前解析得到的总页数。 |
| `PageSize` | `Size` | `—` | 只读属性，单页的逻辑像素尺寸。 |
| `PeekAmount` | `double` | `0` | 只读属性，当前书角轻翘占单页宽度的比例。 |
| `PeekDirection` | `int` | `0` | 只读属性，当前轻翘方向（`+1` 向前、`-1` 向后、`0` 无）。 |
| `ShownSpread` | `int` | `0` | 只读属性，书本表面当前静止显示的跨页索引。 |
| `SpreadCount` | `int` | `4` | 只读属性，跨页总数（封面加上成对内页跨页）。 |
| `TeaseCount` | `int` | `0` | 只读属性，挂载以来触发逗引动画的次数。 |
| `TurnProgress` | `double` | `0` | 只读属性，当前翻折进度（`0` 平放至 `1` 翻过书脊）。 |

公开方法：`NextSpread()`、`PreviousSpread()`、`PlayTease(double amount = 0.25)`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整运行卷折物理、弹簧回弹、悬停抬角与挂载逗引。 |
| `Reduced` | `1` | 减弱动效：跳过逗引与悬停抬角，直接切换跨页。 |
| `Off` | `2` | 关闭全部动效，所有跨页切换立即到位。 |

### `PageCurlPage`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 内置排版页顶部的章节号或小标题。 |
| `Subtitle` | `string` | `—` | 封面或内页的主标题文本。 |
| `Body` | `string` | `—` | 书页正文段落文本。 |
| `Folio` | `string` | `—` | 角落页边印制的页码或期号。 |

## 相关组件

- [Orbit logos](/arc/orbit-logos)：双层反向旋转的品牌徽章轨道与详情卡片。
- [Card stack](/arc/card-stack)：无固定页序时可左右拨动切换的卡片叠。
- [Carousel](/arc/carousel)：适合更多媒体幻灯片的横向轮播视图。
- [Ticket tear](/arc/ticket-tear)：沿齿孔撕开票根并自由飘落的拟物门票。
- [Sticker peel](/arc/sticker-peel)：支持卷边揭起并露出纸质背面的模切贴纸。

## 源码

- `src/AwA.Arc.Special.Motion/Playful/PageCurl.cs`
- NuGet 包：`AwAUI.Arc.Special`

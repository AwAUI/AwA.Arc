---
title: "视口内标题"
summary: "随区域进入视口而逐词清晰化并错落显现的动态展示标题。"
---

<Demo name="Kinetic display title reveal" />

## 何时使用

`InViewTitle` 是为长篇页面、产品导览与结构化概览设计的展示标题组件。当 `InView` 为 `false` 时它保持待命隐藏；当 `InView` 变为 `true`（对应 `Threshold = 0.45` 的可见性阈值）时，通过五种编排样式之一入场。不透明度先行、模糊随后清除、位移动作最后稳定，让标题在完全到位前即可清晰阅读。

- **账单或产品长篇概览**：在功能页中为“发票与付款条款”“税务与增值税”“付款失败重试”等章节提供统一节奏的入场，无需为每个标题单独编排动画时间线。
- **季度回顾与专题报告**：使用默认的 `Blur` 变体（8px 高斯聚焦拉近与 0.2em 轻抬升）开启重要章节，呈现克制而稳定的编辑质感。
- **多步骤引导与帮助中心**：在关键锚点标题上开启 `IsReplayEnabled`，当用户回滚查看前面步骤时，标题会以 180ms 淡出隐藏并在再次进入时重新显现。
- **需要固定断行的对比标题**：将 `Line` 变体与显式 `Lines` 配合使用（例如 `"Pay for the seats you use."` 与 `"Add more when your team grows."`），在任何屏幕宽度下保持刻意设计的断行。

## 何时不用

- **首屏打开即播放的顶部主标题**：请使用 [文字呈现](/arc/text-reveal)，它针对首屏一次性入场做了羽化裁剪升起与 `MaxWidthInChars` 行宽平衡优化。
- **持续运行的后台状态提示**：需要表达正在进行的工作（如 `"Reading 14 files..."`）时，请使用 [文字闪光](/arc/text-shimmer) 循环扫光。
- **就地变化的状态词或标签**：文案会在不同状态间动态切换（如 `"Draft"` 变为 `"Sent"`）时，请使用 [文字变形](/arc/text-morph) 让共有字词平滑过渡。
- **需要立即阅读的警告或校验信息**：关键提示不能等待入场动画完成，请使用 [警告提示](/arc/alert) 或普通 `Text`。
- **可点击展开或收起内容的分节标题**：需要标题自身承担折叠开关交互时，请使用 [手风琴](/arc/accordion)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="flex flex-col items-start gap-4">
    <InViewTitle Text="Crafted for physical motion"
                 Variant="InViewTitleVariant.Blur"
                 Level="1"
                 IsReplayEnabled="true"
                 InView="@_inView.Value"
                 ReplayKey="@_replay.Value" />
    <div class="flex gap-2">
        <Button Variant="ButtonVariant.Primary"
                Size="ControlSize.Small"
                OnClick="@(_ => _replay.Update(v => v + 1))">
            重播
        </Button>
        <Button Variant="ButtonVariant.Secondary"
                Size="ControlSize.Small"
                OnClick="@(_ => _inView.Update(v => !v))">
            切换 InView
        </Button>
    </div>
</div>

@code {
    readonly State<bool> _inView = new(true);
    readonly State<int> _replay = new(0);
}
```

### 命令式 C# 用法

```csharp
using AwA.Arc;

var heading = new InViewTitle
{
    Text = "发票与付款条款",
    Variant = InViewTitleVariant.Blur,
    Level = 2,
    Balance = true,
    IsReplayEnabled = true,
    InView = true,
};

// 零 DOM 重建地以代码控制隐藏、显现或重播：
heading.Conceal(animated: true);
heading.Reveal();
heading.Replay();
```

### 结构

1. **无障碍文本桥接**（`data-part="sr-text"`）：位于根 `Div` 内的 `sr-only` 文本节点，配合 `role="heading"`、`aria-level` 与 `aria-label`，确保屏幕阅读器不受逐词绘制拆分的影响。
2. **保留绘制表面**（`data-part="title-surface"`）：单个标记了 `aria-hidden="true"` 的 `DrawingSurface`，缓存每个词的 `TextLayout` 与量化模糊滤镜，动画帧全程零 DOM 重建。
3. **标题级别**（`Level`）：限制在 `1`–`4`（`1` = H1 `text-4xl`，`2` = H2 `text-3xl` 默认，`3` = H3 `text-xl`，`4` = 正文/紧凑 `text-base`）。
4. **行高与字距**（`Leading`、`Tracking`）：默认 `Leading = 1.1`、`Tracking = -0.025em`，贴合展示型大标题排版。
5. **模糊半径**（`BlurRadius`、`SoftBlurRadius`）：起始高斯模糊半径（`Blur` 变体默认 `8.0` px，`Tracking` 变体默认 `4.0` px）。

### 选择变体

| 变体 | 动效编排 | 单元错落间隔 | 稳定耗时 | 适用场景 |
| --- | --- | --- | --- | --- |
| `Blur`（默认） | 每个词从 `BlurRadius`（`8px`）清晰化并抬升 `0.2em` | `60ms`（总错落上限 `400ms`） | `0.8s` | 绝大多数文章与产品分节标题 |
| `Word` | 每个词从自身裁剪框内上升 `0.9em` | `60ms`（总错落上限 `400ms`） | `0.8s` | 不带模糊的利落裁剪升起效果 |
| `Line` | 显式 `Lines` 逐行从裁剪框内升起 | 每行 `80ms` | `0.86s` | 需要保留固定断行的多行标题 |
| `Tracking` | 紧凑字距向两侧舒展，同时清除 `SoftBlurRadius`（`4px`） | 每单元 `32ms` | `0.9s` | 简短醒目的单行首屏开场 |
| `Wipe` | 柔边 90° 渐变遮罩从左向右揭开标题 | 单一整体单元 | `0.9s` | 少量用于分隔区块的短语 |

### 显式分行与平衡换行

使用 `InViewTitleVariant.Line` 时通过 `Lines` 传入固定行数组，组件不会自动折行。使用普通 `Text` 自动折行时，开启 `Balance="true"` 可在多行之间均衡行宽（包含针对中日韩文字与标点的分词规则）。

```xml
@using AwA.Arc

<InViewTitle Variant="InViewTitleVariant.Line"
             Level="2"
             Lines="@(new[] { "按实际席位计费，", "团队扩张时随时增购。" })" />
```

### 组合属性与设计令牌

`InViewTitle` 支持 AwAUI 通用组合属性：`Class` 将样式类合并到根标题容器，`Rest` 透传未匹配属性，`InView` 与 `ReplayKey` 控制可见状态与重播时机。

组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### 最佳实践

- 同一页面尽量统一使用一种主 `Variant`（推荐默认的 `Blur`），保持各章节视觉节奏一致。
- 根据文档大纲结构选择 `Level`（`1`–`4`），不要仅为了字号大小随意跳级；需要微调字号时可通过 `Class` 覆盖。
- 常规标题保持 `IsReplayEnabled` 关闭，避免用户回看内容时标题反复淡出重播。
- 使用 `Line` 变体时务必在约 360px 窄屏宽度下验证 `Lines` 中最长一行的显示效果。

## 示例

### 五种显现变体对比

同步对比 `Blur`（8px 聚焦拉近）、`Word`（0.9em 基线裁剪升起）、`Line`（间隔 80ms 的逐行显现）、`Tracking`（中心向外字距展开）与 `Wipe`（柔边 90° 渐变擦除）。

<Demo name="All five reveal variants" />

### 编辑层级与中日韩平衡换行

H1 至 H4 标题级别共用统一的错落节奏，支持自动中日韩分词与可选的 `Balance="true"` 行宽均衡排版。

<Demo name="Editorial hierarchy & CJK balanced wrapping" />

## 动效

- 基于 `InViewTitleEngine` 与 `UIClock` 驱动，在单个保留式 `DrawingSurface` 上同步计算不透明度、模糊半径与位移轨迹。
- 当 `Text`、`Variant`、`Lines`、`StaggerMs` 变更、递增 `ReplayKey` 或将 `InView` 从 `false` 切换为 `true` 时会重新播放显现动画；调用 `Reveal()`、`Conceal()` 或 `Replay()` 也可零 DOM 重建触发。
- 开启 `IsReplayEnabled` 后，将 `InView` 设为 `false` 会先播放 180ms 淡出隐藏，再回到待命状态等待下次进入。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 模式运行完整错落动效；**Reduced** 与 **Off** 模式下会立即直接显示最终文本（`ShowInstantly()`），无模糊、无位移、无遮罩并立即停止时钟。

## 无障碍与键盘

- **ARIA 属性**：根节点设置 `role="heading"`、`aria-level`（`1`–`4`）及 `aria-label`（取自 `Text` 或拼接后的 `Lines`）；`DrawingSurface` 标记为 `aria-hidden="true"`，完整文本保存在 `sr-only` 节点中供读屏器读取。
- **状态属性**：根节点提供 `data-in-view`、`data-revealed`、`data-revealed-count` 与 `data-variant` 属性，便于状态样式与自动化测试断言。
- **键盘交互**：纯展示型标题，不参与焦点序列且无 Tab 停靠点，键盘导航会自然流向周边交互控件。

## 响应式与性能

- **响应式换行**：`Blur`、`Word` 与 `Tracking` 均会依据 `AvailableWidth` 自动换行，并支持中日韩分词与 `Balance="true"` 行宽平衡；`Line` 严格按传入的 `Lines` 断行。
- **零重建渲染**：每个词单元的 `TextLayout` 与量化高斯模糊滤镜在 `DrawingSurface` 内缓存，动画期间 `BuildCount` 保持恒定，动画稳定或组件卸载时立即停止 `UIClock`。

## API 参考

`InViewTitle` 的公开属性、方法与诊断指标：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Balance` | `bool` | `false` | 为 `true` 时均衡多行换行后的各行宽度。 |
| `BlurRadius` | `double` | `8.0` | `Blur` 变体的起始模糊半径（px）。 |
| `InView` | `bool` | `true` | 可见性触发开关；设为 `false` 进入隐藏待命，设为 `true` 触发显现。 |
| `IsReplayEnabled` | `bool` | `false` | 离开视口时播放 180ms 隐藏淡出，再次进入时重新播放显现动画。 |
| `Level` | `int` | `2` | 标题排版层级（`1` = H1，`2` = H2，`3` = H3，`4` = 正文/紧凑）。 |
| `ReplayKey` | `int` | `0` | 递增或改变该值即可干净地重启显现序列。 |
| `SoftBlurRadius` | `double` | `4.0` | `Tracking` 变体的起始柔焦模糊半径（px）。 |
| `StaggerMs` | `int` | `60` | 词单元之间的基础错落延迟（ms，总错落时长上限为 400ms）。 |
| `Text` | `string` | `""` | 需要显现的标题文本（同时作为 `aria-label` 与 `sr-only` 内容）。 |
| `Tracking` | `double` | `-0.025` | 展示标题字间距（单位 `em`）。 |
| `Variant` | `InViewTitleVariant` | `Blur` | 显现编排风格：`Blur`、`Word`、`Line`、`Tracking` 或 `Wipe`。 |
| `Lines` | `IReadOnlyList<string>?` | `null` | `Line` 变体使用的显式行列表，不进行自动折行。 |
| `Leading` | `double` | `1.1` | 行高倍数（`InViewTitleToken.TitleLeading`）。 |
| `Class` | `string?` | `null` | 合并到标题根容器上的附加样式类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的其余未匹配属性。 |
| `BuildCount` | `int` | `0`（只读） | `Build` 执行次数（动画全过程中严格保持不变）。 |
| `CurrentProgress` | `double` | `0.0`（只读） | `[0, 1]` 区间内的归一化显现进度。 |
| `IsAnimating` | `bool` | `false`（只读） | `UIClock` 动画循环是否正在运行。 |
| `IsRevealed` | `bool` | `false`（只读） | 标题是否已显现或正在显现中。 |
| `LineCount` | `int` | `0`（只读） | 当前布局中的折行行数。 |
| `MeasureCount` | `int` | `0`（只读） | 保留式 `DrawingSurface` 测量固有尺寸的次数。 |
| `PaintCount` | `int` | `0`（只读） | 保留式 `DrawingSurface` 绘制的次数。 |
| `RevealedCount` | `int` | `0`（只读） | 当前已开始显现的词、行或整块单元数量。 |
| `UnitCount` | `int` | `0`（只读） | 总显现单元数（词数、显式行数，或 `Wipe` 模式下的 `1`）。 |

命令式方法：`Reveal()`、`Conceal(bool animated = true)`、`Replay()`，以及静态辅助方法 `SettleFor(InViewTitleVariant)`、`WordStep(int)` 与 `DelayFor(InViewTitleVariant, int, int)`。

## 配套类型

### `InViewTitleVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Word` | `0` | 每个词从各自的裁剪框中上升 `0.9em`。 |
| `Line` | `1` | 每一行（来自 `Lines`）从裁剪框中升起，间隔 `80ms`。 |
| `Blur` | `2` | 词从 `8px` 模糊中逐渐清晰并轻抬 `0.2em`（默认；适合多数标题）。 |
| `Tracking` | `3` | 紧凑的字间距逐步打开，同时每个词清除柔和模糊。 |
| `Wipe` | `4` | 柔边渐变遮罩从左向右揭开整段标题。 |

## 相关组件

- [文字呈现](/arc/text-reveal)：适合页面首屏顶部的一次性羽化模糊升起标题。
- [文字闪光](/arc/text-shimmer)：在简短状态行上循环扫过的斜向高光。
- [文字变形](/arc/text-morph)：状态文案更新时让共有字母或词平滑滑动过渡。
- [老虎机文字](/arc/slot-text)：机械式滚轮与里程表数字翻滚读数。
- [波浪文字](/arc/wave-text)：支持悬停涟漪与多种物理模型的可交互波浪排版。
- [手风琴](/arc/accordion)：可交互折叠并展开下方内容的分节标题。

## 源码

- `src/AwA.Arc.Primitives/TextEffects/InViewTitle.cs`
- NuGet 包：`AwAUI.Arc`

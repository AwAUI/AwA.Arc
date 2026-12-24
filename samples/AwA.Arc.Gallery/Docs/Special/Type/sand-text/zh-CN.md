---
title: "流沙文字"
summary: "由细小方形沙粒堆砌而成的大号展示文字：沙粒自上而下倒入字形，指针滑过可挖开并堆成沙丘，停手后自动重新填满。"
---

<Demo name="SandText" />

## 何时使用

`SandText` 对真实的 OpenType / TrueType 字形轮廓进行 `4×4` 超采样，并将其离散化为由方形沙粒构成的网格。挂载时，沙粒从上方倾泻而下，自底向上填满每个字母。使用鼠标、手写笔或手指划过文字会挖出一道沟槽并沿指针速度方向抛洒沙粒；飞出的沙粒在重力下翻滚滑落，在基线下方堆出 `45°` 沙丘。停止挖掘约 `0.68 秒` 后，字形会自动重新倒入沙粒愈合，散落到字外的沙粒则逐粒淡出消失。修改 `Text` 时，旧字形会整块坍落为沙丘，同时新词从上方倒入。

- **主视觉标题与专题页大字**：邀请访客用指针拨弄文字，赋予页面鲜活的物理触感。
- **随相邻选择器切换的短词标题**：例如产品名称、方案等级或主题名称随用户点选实时重新倾倒成形。
- **由代码触发的散落与汇聚转场**：通过 `Dissolve()`、`Gather()`、`Toggle()` 呈现删除反馈或开场聚沙效果。

## 何时不用

- **多行长标题或正文内容**：请把 `Text` 控制在单行短词；只需入场动效并保持静态可读的标题请使用 [Text reveal](/arc/text-reveal)。
- **在原位平滑替换且不希望被打散的短标签**：请使用 [Text morph](/arc/text-morph)。
- **表单标签、按钮或重要状态数值**：指针经过会暂时冲散字形，因此切勿用于承载关键业务读数。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与特殊动效控件：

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

<SandText Text="Mirage"
          FontSize="72"
          DigRadius="14" />
```

### C# 示例

```csharp
using AwA.Arc.Special;
using AwAUI.Graphics;

SandText? sand = null;

var headline = new SandText
{
    Text = "Mirage",
    FontSizeRatio = 0.18,
    GrainSize = 2.0,
    Palette =
    [
        Color.Parse("#E8B04B"),
        Color.Parse("#D9893A"),
        Color.Parse("#F2D49B"),
    ],
    OnReady = instance => sand = instance,
    OnDissolved = () => Console.WriteLine("Sand cleared"),
    OnGathered = () => Console.WriteLine("Letters formed"),
};

// 通过 OnReady 持有的实例进行命令式控制：
sand?.Dissolve();
sand?.Gather();
sand?.Toggle();
```

### 字号比例、沙粒粒度与调色盘

`SandText` 默认占满可用宽度，并将高度设为 `1.55 em`（基线位于底部以上 `0.515 em`），为下方堆积的沙丘留出空间。当文字宽于可用宽度的 `94%` 时会自动缩小字号以适配窄屏。

- **固定字号与流式字号**：设置 `FontSize`（默认 `52 px`）可固定字体大小，或设置 `FontSizeRatio`（如 `0.18`）让字母随容器宽度等比缩放。
- **沙粒粒度与挖掘半径**：`GrainSize` 决定单颗沙粒边长（默认 `2 px`；建议字母高度不低于 `40 px` 以保留丰富颗粒细节）。`DigRadius`（默认 `14 px`）控制指针拨沙范围，设为 `IsDigEnabled="false"` 可关闭交互挖掘。
- **色阶变化**：未配置 `Palette` 时使用 `Foreground`（缺省取当前 Arc 主题 `Accent` 色）；提供 `Palette`（最多 `51` 种颜色）时，每颗沙粒会从中随机选色并叠加五档明暗变化（`±18`、`±36`）。

### 受控与命令式消散

通过 `IsDissolved` 可受控切换状态（`true` 让所有沙粒散落消失，`false` 重新倒入）；保持为 `null` 则可通过 `Dissolve()`、`Gather()` 与 `Toggle()` 自由控制。程序切换状态时触发 `OnDissolvedChanged`，最后一粒沙彻底清空时触发 `OnDissolved` / `Dissolved`，重新倒入完成时触发 `OnGathered` / `Gathered`。只读属性 `Progress` 以 `0`（完整）到 `1`（消散）反映当前缺失比例。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **首次倾倒与文字切换**：首次显示在 `54` 帧（`60 Hz` 下约 `0.9 秒`）内从底部行优先倒入字形；更换 `Text` 时旧字形坍落为 `45°` 沙丘，同时新词在 `45` 帧（约 `0.75 秒`）内倒入，位于新旧重叠区域的沙粒原地保留。
- **指针挖掘与自动愈合**：鼠标、手写笔或触摸拖动会按指针速度的 `20%` 抛飞沙粒并在重力下滚动堆积。停手 `41` 帧（约 `0.68 秒`）后，字形空缺自动重新倾倒补齐，字外散落的余沙则在 `0.3–1.9 秒` 内随机淡出。
- **`MotionLevel` 适配**：支持 `MotionLevelOverride` 或 `ArcThemeManager.MotionLevel`：**Full** 运行完整 `60 Hz` 沙粒物理与交互挖掘；**Reduced** 与 **Off** 禁用指针挖掘、直接显示完整字形，并瞬间完成 `Text` 与 `IsDissolved` 切换。

## 无障碍与键盘

- **标题与文本语义**：根节点设置 `aria-label="{Text}"`，并根据 `HeadingLevel`（默认 `2`）暴露 `role="heading"` 与 `aria-level`；若设为 `0` 则改为 `role="text"`。无论沙粒如何散落，屏幕阅读器始终读出完整文本。
- **纯装饰粒子与焦点**：沙粒仅作视觉表现，不影响无障碍文本；组件本身不可聚焦，也不占用键盘操作。

## 响应式与性能说明

- **宽度适配与缩放重建**：容器尺寸变化时，网格会按新像素尺寸重建并立即呈现完整字形（不重播首次倾倒动画）。触屏仅在手指拖动时挖沙，轻点不触发额外行为。
- **单张位图 `60 Hz` 零分配绘制**：所有网格状态数组在构建或扩容时预先分配，每帧直接写入复用的一张 `Rgba8888` `Bitmap` 并通过 `DrawingSurface`（`ImageSampling.Nearest`）光栅输出，零 GC 分配、零 DOM 节点重建。

## API 参考

`SandText` 的公开属性、回调、事件与方法（继承自 `AwAUI.UI.Component`）：

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DigRadius` | `double` | `14` | 指针滑过时挖掘沙粒的半径（逻辑 px）。 |
| `Distance` | `double` | `110` | 为保持向后兼容保留的属性；飞出沙粒现直接跟随指针速度运动。 |
| `Drift` | `SandTextDrift` | `SandTextDrift.Right` | 为保持向后兼容保留的属性；沙粒现统一在重力下坠落堆积。 |
| `Duration` | `TimeSpan` | `1.6 s` | 为保持向后兼容保留的属性；倾倒与下落由固定 `60 Hz` 物理步长驱动。 |
| `FontFamily` | `string?` | `null` | 用于字形采样的逗号分隔字体族列表（为 `null` 时使用文本引擎默认字体）。 |
| `FontSize` | `double` | `52` | 当 `FontSizeRatio` 为 `0` 时使用的基准字号（逻辑 px）。 |
| `FontSizeRatio` | `double` | `0` | 字体大小占控件宽度的比例（如 `0.18`）；为 `0` 时回退使用 `FontSize`。 |
| `FontStyle` | `FontStyle` | `FontStyle.Normal` | 字形采样使用的字体样式。 |
| `FontWeight` | `FontWeight` | `FontWeight.Medium` | 字形采样使用的字重。 |
| `Foreground` | `Color?` | `null` | 未配置 `Palette` 时使用的单色基色（缺省为 Arc 主题 `Accent`）。 |
| `GrainSize` | `double` | `2` | 单颗方形沙粒的边长（逻辑 px）。 |
| `HeadingLevel` | `int` | `2` | 暴露给辅助技术的标题级别（`1`–`9`）；设为 `0` 时暴露为 `role="text"`。 |
| `IsDigEnabled` | `bool` | `true` | 是否允许指针（鼠标、手写笔或手指拖动）在字形中挖沙。 |
| `IsDissolved` | `bool?` | `null` | 受控消散状态（`true` 让全部沙粒掉落清空，`false` 重新倒入）；保持 `null` 为非受控模式。 |
| `MaxGrains` | `int` | `4000` | 为保持向后兼容保留的属性；实际每个 `GrainSize` 网格单元对应一颗沙粒。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的单实例动效级别覆盖（默认遵循主题 `MotionLevel`）。 |
| `Text` | `string` | `"Mirage"` | 沙粒汇聚而成的单行展示文本。 |
| `Trigger` | `SandTextTrigger?` | `null` | 为保持向后兼容保留的属性；设为 `SandTextTrigger.None` 会禁用指针挖掘。 |
| `Palette` | `IReadOnlyList<Color>?` | `null` | 最多支持 `51` 个基色的调色盘；每粒沙随机选色并产生 5 档明暗变体（`±18, ±36`）。 |
| `OnDissolved` | `Action?` | `null` | 当进入消散状态且最后一粒沙消失时触发的回调。 |
| `OnDissolvedChanged` | `Action<bool>?` | `null` | 通过 `Dissolve()`、`Gather()` 或 `Toggle()` 改变消散状态时触发。 |
| `OnGathered` | `Action?` | `null` | 当重新倾倒的最后一粒沙落入目标字形单元时触发的回调。 |
| `OnReady` | `Action<SandText>?` | `null` | 组件挂载后触发并传入自身实例，便于持有并调用控制方法。 |
| `Dissolved` | `event EventHandler?` | `—` | 最后一粒沙完全消散时触发的 CLR 事件。 |
| `Gathered` | `event EventHandler?` | `—` | 倾倒汇聚完成时触发的 CLR 事件。 |
| `Class` | `string?` | `null` | 合并到根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性字典。 |
| `EffectiveIsDissolved` | `bool` | `false` | 只读：当前实际生效的消散状态。 |
| `Progress` | `double` | `0` | 只读：当前字形缺失比例，范围为 `0`（完整）至 `1`（消散）。 |
| `Dissolve()` | `void` | `—` | 让所有字母沙粒松动落下直至画布清空。 |
| `Gather()` | `void` | `—` | 重新自上方倒入沙粒并填满目标文字。 |
| `Toggle()` | `void` | `—` | 在消散与汇聚状态之间切换。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 `60 Hz` 沙粒物理、指针挖掘与自动愈合。 |
| `Reduced` | `1` | 禁用指针挖掘，文字切换与消散立即成形。 |
| `Off` | `2` | 关闭动效，所有状态切换立即完成。 |

### `SandTextDrift`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Right` | `0` | 历史版本中的向右吹散方向（仅作兼容保留）。 |
| `Left` | `1` | 历史版本中的向左吹散方向（仅作兼容保留）。 |
| `Up` | `2` | 历史版本中的向上飘散方向（仅作兼容保留）。 |
| `Radial` | `3` | 历史版本中的径向散开方向（仅作兼容保留）。 |

### `SandTextTrigger`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 禁用指针交互，仅通过代码控制沙粒状态。 |
| `Click` | `1` | 历史点击模式，现等价于启用指针挖掘。 |
| `Hover` | `2` | 历史悬停模式，现等价于启用指针挖掘。 |

## 相关组件

- [Text reveal](/arc/text-reveal)：随滚动或挂载平滑显现、不散落的常规大标题动效。
- [Text morph](/arc/text-morph)：适合计数器与状态文本的原位平滑变形组件。
- [Code magic move](/arc/code-magic-move)：在不同代码版本间平滑移动词元的演示代码块。
- [Keycap keyboard](/arc/keycap-keyboard)：会随真实按键和点击陷下发光的 3D 机械键帽键盘。
- [Typewriter terminal](/arc/typewriter-terminal)：按脚本逐字输出命令与结果的终端播放窗口。

## 源码

- `src/AwA.Arc.Special.Motion/Type/SandText.cs`
- NuGet 包：`AwAUI.Arc.Special`

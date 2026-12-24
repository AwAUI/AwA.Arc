---
title: "可展开内容 (ExpandableContent)"
summary: "支持任意富UI子树行数截断（基于 ExpandableClamp）、底部渐隐遮罩与展开/收起切换的容器。"
---

<Demo name="Release changelog disclosure with soft fade" />

## 何时使用

`ExpandableContent` 基于 `ExpandableClamp` 构建，可将任意 UI 子树（包含条目列表、高亮提示、可选中文本或等宽日志块）限制为 `Lines × LineHeight`（或显式 `CollapsedHeight`）的紧凑预览高度，并配合可选底部渐隐遮罩与“Read more / Show less”按钮按需展开全文。

- **版本更新日志与发布说明**：在卡片中仅展示标题与前两条要点，让读者按需在原位展开完整更新条目。
- **可选中消息或格式化富文本**：需要保留文本选中能力、混合内联徽章或多段布局时，比纯文本的 `ExpandableText` 更灵活。
- **技术诊断与构建日志**：通过 `IsFadeEnabled="false"` 关闭底部渐隐，并搭配 `"Show full specification"` 等语义明确的按钮文案实现干脆利落的硬裁切预览。
- **多卡片统一预览高度**：在网格或列表中把包含标题、列表与标签的混合富内容统一限制在相同初始高度内。

## 何时不用

- **仅需展示单段纯字符串并截断**：请直接使用[可展开文本](/arc/expandable-text)，直接传入 `Text` 即可，无需额外包裹结构。
- **多个带独立标题栏的折叠问答或分节**：请使用[手风琴 (Accordion)](/arc/accordion)。
- **需要卡片边框、主标题、描述与状态徽章的容器**：请使用[可展开卡片](/arc/expandable-card)。
- **需要固定容器高度并在内部滚动的内容**（而非展开撑高页面）：请使用[滚动区域](/arc/scroll-area)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与基础控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<ExpandableContent Lines="3"
                   MoreLabel="阅读更多"
                   LessLabel="收起"
                   class="w-full max-w-xl">
    <div class="flex flex-col gap-2 text-sm text-secondary">
        <text class="font-medium text-foreground">AwA.Arc v2.4 发布说明</text>
        <text>• 统一的 OKLCH 设计令牌，内置浅色、深色与 Pixel 预设主题。</text>
        <text>• 全选择器、树表与属性网格实现零反射 NativeAOT 编译。</text>
        <text>• 弹簧物理动效曲线预烘焙为 CSS 令牌，零布局抖动。</text>
    </div>
</ExpandableContent>
```

### C# 代码用法

```csharp
using AwA.Arc;

var expanded = new State<bool>(false);

new ExpandableContent
{
    Lines = 3,
    LineHeight = 24,
    Expanded = expanded.Value,
    ExpandedChanged = next => expanded.Value = next,
    Content = new Div
    {
        Class = "flex flex-col gap-2 text-sm text-secondary",
        Children =
        [
            new Text("AwA.Arc v2.4 发布说明") { Class = "font-medium text-foreground" },
            new Text("• 统一的 OKLCH 设计令牌，内置浅色、深色与 Pixel 预设主题。"),
            new Text("• 全选择器、树表与属性网格实现零反射 NativeAOT 编译。"),
            new Text("• 弹簧物理动效曲线预烘焙为 CSS 令牌，零布局抖动。"),
        ],
    },
};
```

## 示例

### 自定义标签与关闭渐隐

自定义 `MoreLabel` 与 `LessLabel` 以准确说明即将展开的内容类型，或设置 `IsFadeEnabled="false"` 让技术日志与等宽输出呈现清晰裁切边界。

<Demo name="Custom labels & fade disabled" />

## 结构与状态

### 结构组成

1. **视口容器**（`data-slot="arc-expandable-content-viewport"`）：带 `overflow-hidden` 的相对定位容器，收起时设置 `max-height: {collapsedH}px`（优先取 `CollapsedHeight`，否则为 `Math.Max(1, Lines) × Math.Max(12, LineHeight)`）。
2. **富内容主体**：优先渲染 `Content`，未设置时回退到 `Children`（默认样式 `w-full text-sm leading-relaxed text-foreground`）。布局完成后，`ExpandableClamp` 会测量内容实际高度以判断是否溢出。
3. **底部渐隐遮罩**（`data-slot="arc-expandable-content-fade"`）：高度 `h-8`（`32 px`）的纵向渐变遮罩（从透明过渡到 `var(--arc-surface)`），当 `IsFadeEnabled` 为 `true` 且处于收起状态时显示，展开时在 `240 ms` 内淡出。
4. **切换按钮**（`data-slot="arc-expandable-content-toggle"`）：视口下方的强调色 `<button type="button">`，内部结合 `ArcBlurSwap` 文案切换（`MoreLabel` / `LessLabel`）与 14 px `ChevronDown` 旋转箭头。

### 受控、非受控与溢出检测

- 传入 `Expanded` + `ExpandedChanged` 进行受控状态管理；若无需外部同步，可通过 `DefaultExpanded="true"` 设为初始展开。
- `AlwaysShowToggle` 默认为 `true`，因此在测量完成前也会立即显示切换按钮；若希望内容未超出 `collapsedH + 2 px` 时自动隐藏按钮，可将其设为 `false`。
- 同时指定 `Content` 与 `Children` 时，优先使用 `Content`。

### 最佳实践

- 根据内部富内容的行高与垂直间距调整 `LineHeight`（默认 `24`）或 `CollapsedHeight`，使截断边缘落在行间而非从文字中间腰斩。
- 当 `IsFadeEnabled="true"` 时，建议将 `ExpandableContent` 放置在 `--arc-surface` 背景表面（如卡片或面板）上，使底部渐变自然融入背景色。
- 不要把必填警告、法律声明或主要提交按钮放进默认折叠的裁剪区中。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 在 `ArcMotionLevel.Full` 下切换状态时，`ExpandableClamp` 会测量完整正文高度，并通过 `MotionValue` 驱动 `ArcSpring.Smooth` 对视口高度做命令式弹簧动画（中途反向点击可平滑折返，且不重建子 DOM）。
- 底部渐隐遮罩以 `240 ms` 透明度过渡显隐，按钮文本通过 `ArcBlurSwap`（`ArcSwapMode.BlurSwap`）切换，14 px 箭头旋转 180°。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放弹簧高度过渡与模糊切换动画；**Reduced** 回退为无空间位移的短时淡入淡出；**Off** 立即完成切换。

## 无障碍与键盘

- 切换按钮渲染为原生 `<button type="button">`，维护 `aria-expanded`（`"true"` / `"false"`）；装饰性渐隐遮罩标记 `aria-hidden="true"`。
- 收起时完整富内容仍保留在 DOM 中，辅助技术可以完整读取；请避免在未展开的折叠区内放置需要用户点击的交互按钮。
- 建议通过明确的 `MoreLabel`（如 `"查看完整规格"`）或 `Rest` 中的 `aria-label` 让屏幕阅读器用户清楚将要展开的内容。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 将焦点移至“阅读更多 / 收起”切换按钮 |
| `Enter` / `Space` | 展开或收起富内容视口 |

## API 参考

`ExpandableContent`（继承自 `ExpandableClamp`）公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AlwaysShowToggle` | `bool` | `true` | 即使尚未完成高度测量或内容未溢出，也始终显示切换按钮。 |
| `CollapsedHeight` | `double?` | `null` | 可选的显式收起高度（逻辑像素），设置后优先于 `Lines × LineHeight`。 |
| `DefaultExpanded` | `bool` | `false` | 非受控模式下的初始展开状态。 |
| `Expanded` | `bool?` | `null` | 受控展开状态，需与 `ExpandedChanged` 配合使用。 |
| `IsFadeEnabled` | `bool` | `true` | 收起时是否在底部叠加柔和的 `--arc-surface` 渐隐遮罩。 |
| `LessLabel` | `string` | `"Show less"` | 展开状态下切换按钮显示的文案。 |
| `LineHeight` | `double` | `24` | 单行高度（逻辑像素，最小限制为 `12`）。 |
| `Lines` | `int` | `3` | 收起时保留的可见行数（最小限制为 `1`）。 |
| `MoreLabel` | `string` | `"Read more"` | 收起状态下切换按钮显示的文案。 |
| `Content` | `Node?` | `null` | 要裁剪的单个富内容节点（设置后优先于 `Children`）。 |
| `ExpandedChanged` | `Action<bool>?` | `null` | 展开状态切换时触发的回调。 |
| `Children` | `NodeList?` | `null` | 未设置 `Content` 时用于裁剪的任意子节点集合。 |
| `Class` | `string?` | `null` | 合并到外层容器的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |

## 相关组件

- [可展开文本](/arc/expandable-text)：支持内联“Show more / Show less”切换的长文本预览。
- [可展开卡片](/arc/expandable-card)：点击标题栏即可平滑展开或收起正文的 Arc 卡片容器。
- [手风琴](/arc/accordion)：支持单项或多项展开的折叠区块列表，配有旋转指示箭头与简洁分隔线。
- [滚动区域](/arc/scroll-area)：支持纵向、横向或双向滚动的受限溢出视口。
- [可调整面板](/arc/resizable-panels)：带键盘无障碍抓手的双窗格可拖拽分栏布局。

## 源码

- `src/AwA.Arc.Primitives/Expand/ExpandableClamp.cs`
- NuGet 包：`AwAUI.Arc`

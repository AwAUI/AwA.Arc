---
title: "可展开文本 (ExpandableText)"
summary: "带柔和底部渐隐与内联“展开/收起”切换的长文本预览组件。"
---

<Demo name="Default" />

## 何时使用

`ExpandableText` 将较长的纯文本段落限制在指定的可见行数内，并允许读者在原位展开全文。即使列表中各条文案长短悬殊，也能维持卡片网格与列表行的整齐排版；仅在文本确实溢出时才显示切换按钮。

- **用户评价与评论列表**：在商品页或客服工单队列中统一展示前两到三行评价，读者可按需展开关注的长评。
- **团队成员与个人简介**：在人员目录中保持卡片高度整齐，按需展开完整履历。
- **商品目录描述**：将标题下方的详细说明折叠，使价格和主要购买按钮始终处于首屏可见范围。
- **动态信息流中的发布摘要**：先呈现首段关键说明，将多段细节收在切换按钮之后。

## 何时不用

- **必须让用户阅读的文本**（如法律条款、退款政策或关键错误处理步骤）：切勿折叠隐藏，应完整展示。
- **需要包含富 UI 子树、列表或可选中块的内容**：请使用[可展开内容](/arc/expandable-content)，它支持包裹任意 `Content` 或 `Children`。
- **带独立标题栏的多个折叠分节**：请使用[手风琴 (Accordion)](/arc/accordion)。
- **带有头部标题、描述和状态徽章的卡片**：请使用[可展开卡片](/arc/expandable-card)。
- **需保持固定高度并在内部滚动的日志或长文**：请使用[滚动区域](/arc/scroll-area)。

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

<ExpandableText Lines="3"
                PreviewLength="150"
                MoreLabel="展开全文"
                LessLabel="收起"
                Text="AwA.Arc 将感知均匀的 OKLCH 色彩阶梯、阻尼谐波弹簧物理动效与无障碍基础组件整合为统一的跨平台 UI 工具包。"
                class="max-w-lg" />
```

### C# 代码用法

```csharp
using AwA.Arc;

var bioOpen = new State<bool>(false);

new ExpandableText
{
    Lines = 2,
    PreviewLength = 120,
    MoreLabel = "查看完整简介",
    LessLabel = "收起",
    Expanded = bioOpen.Value,
    ExpandedChanged = next => bioOpen.Value = next,
    Text = "我们在一个下午内就将整个设计工程团队迁移到了统一的 AwAUI 工作区，完整保留了所有设计令牌预设与键盘快捷键。",
    Class = "max-w-lg",
};
```

## 示例

### 自定义切换标签

自定义 `MoreLabel` 与 `LessLabel` 以准确说明即将展开的内容（如 `"查看完整简介"` 或 `"阅读完整更新"`），并可调整 `Lines` 或 `PreviewLength` 以适配更紧凑的卡片。

<Demo name="Custom Toggle Labels" />

## 结构与状态

### 结构组成

1. **文本视口**（`data-slot="arc-expandable-text-viewport"`）：带 `overflow-hidden` 的容器，内部渲染自动换行的文本节点（`text-sm leading-relaxed text-foreground`，每行 `22.75 px`）。收起时通过 `max-height` 限制为 `Math.Max(1, Lines) × 22.75 px`。
2. **底部渐隐遮罩**（`data-slot="arc-expandable-text-fade"`）：高度 `h-8`（`32 px`）的渐变层，从透明平滑过渡到 `var(--arc-surface)`；仅在溢出、收起且 `IsFadeEnabled` 为 `true` 时可见。
3. **切换按钮**（`data-slot="arc-expandable-text-toggle"`）：仅在判定溢出（`canExpand`）时渲染的强调色 `<button type="button">`，内部结合 `ArcBlurSwap` 文本与 14 px 旋转箭头。

### 溢出检测与状态

- **双重溢出检测**：挂载后比较实测文本总高度与 `Lines × 22.75 + 2 px`；在首帧布局测量完成前，以 `PreviewLength`（`Text.Length > PreviewLength`）作为阈值回退。未溢出的短文本不会显示遮罩和按钮。
- **受控与非受控**：传入 `Expanded` + `ExpandedChanged` 进行外部受控，或设置 `DefaultExpanded` 使用组件内部状态。

### 最佳实践

- 将核心结论写在第一句，确保文本在被截断时依然具有完整可读性。
- 同一列表中的条目保持相同的 `Lines`，让未显示按钮的短文本行也能整齐对齐。
- 开启 `IsFadeEnabled="true"` 时，请将控件放置在 `--arc-surface` 背景表面上，使渐隐自然衔接背景色。

### 组合与通用属性

所有 AwA.Arc 控件共享 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 暴露挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 在 `ArcMotionLevel.Full` 下切换状态时，`ExpandableText` 会测量完整高度，并通过 `MotionValue` 驱动 `ArcSpring.Smooth` 对视口高度执行命令式弹簧动画（动画途中再次点击可平滑反向折返，且不重建 DOM）。
- 底部渐隐在 `240 ms` 内平滑过渡透明度，按钮文字通过 `ArcBlurSwap`（`ArcSwapMode.BlurSwap`）切换，箭头旋转 180°。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放弹簧高度过渡与模糊切换；**Reduced** 回退为无空间位移的短时淡入淡出；**Off** 立即到达终态。

## 无障碍与键盘

- 完整 `Text` 字符串始终保留在 DOM 中，屏幕阅读器无需点击展开即可读取全文，行数限制仅作用于视觉呈现。
- 切换按钮渲染为 `<button type="button">`，维护 `aria-expanded`（`"true"` / `"false"`），渐隐遮罩标记 `aria-hidden="true"`。
- 请编写语义清晰的 `MoreLabel` 与 `LessLabel` 动词短语（或通过 `Rest` 提供 `aria-label`），让辅助技术准确播报操作意图。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 当文本溢出显示切换按钮时，将焦点移至切换按钮 |
| `Enter` / `Space` | 展开或收起被截断的段落文本 |

## API 参考

`ExpandableText` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `DefaultExpanded` | `bool` | `false` | 非受控模式下的初始展开状态。 |
| `Expanded` | `bool?` | `null` | 受控展开状态，需与 `ExpandedChanged` 配合使用。 |
| `IsFadeEnabled` | `bool` | `true` | 收起时是否在底部叠加柔和的 `--arc-surface` 渐隐遮罩。 |
| `LessLabel` | `string` | `"Show less"` | 展开状态下切换按钮显示的文案。 |
| `Lines` | `int` | `3` | 收起时保留的可见行数（最小限制为 `1`）。 |
| `MoreLabel` | `string` | `"Show more"` | 收起状态下切换按钮显示的文案。 |
| `PreviewLength` | `int` | `160` | 布局测量完成前用于判断是否溢出的字符数阈值。 |
| `Text` | `string` | `""` | 需要展示和按行截断的完整纯文本内容。 |
| `ExpandedChanged` | `Action<bool>?` | `null` | 展开状态变更时触发的回调，参数为最新布尔状态。 |
| `Class` | `string?` | `null` | 合并到根容器的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至根元素的未匹配属性字典。 |

## 相关组件

- [可展开内容](/arc/expandable-content)：支持任意富UI子树行数截断的容器（`ExpandableClamp`）。
- [可展开卡片](/arc/expandable-card)：点击标题栏即可平滑展开或收起正文的 Arc 卡片容器。
- [手风琴](/arc/accordion)：支持单项或多项展开的折叠区块列表，配有旋转指示箭头与简洁分隔线。
- [滚动区域](/arc/scroll-area)：支持纵向、横向或双向滚动的受限溢出视口。
- [可调整面板](/arc/resizable-panels)：带键盘无障碍抓手的双窗格可拖拽分栏布局。

## 源码

- `src/AwA.Arc.Primitives/Expand/ExpandableText.cs`
- NuGet 包：`AwAUI.Arc`

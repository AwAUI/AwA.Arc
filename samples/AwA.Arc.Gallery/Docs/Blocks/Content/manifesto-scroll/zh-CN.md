---
title: "宣言滚动"
summary: "大号排版的品牌宣言展示区块：随阅读进度滑块逐句点亮并锁定文字，最终在画布上逐笔绘出连笔签名。"
---

<Demo name="Manifesto scroll" />

## 何时使用

`ManifestoScroll` 将产品理念、创始人寄语或品牌宣言呈现在一张节奏感鲜明的展示型卡片中。正文以大号字体（`text-xl sm:text-2xl`）渲染，随进度依次经历暗淡待读（`text-muted/35`）、高亮激活（`text-accent`）与清晰锁定（`text-foreground`）三种状态；访客既可点击任意句子直接跳转，也可拖动底部的 `Slider` 或点击 `"Reveal all"` / `"Replay"` 控制阅读进度，并在结尾触发 `DrawingSurface` 逐笔绘出签名。

- **关于我们或产品理念区块**：用三到五句精炼的原则呈现团队核心主张。
- **发布会宣言或创始人来信**：以动态绘制的手写签名和落款收束全文。
- **可交互的编辑宣言卡片**：无需依赖整页长滚动即可流畅预览逐句解锁和签名绘制效果。

## 何时不用

- **包含多级标题、表格与代码块的长篇文档**：请使用 [Markdown](/arc/markdown)。
- **需要配合产品界面截图分步讲解功能**：请使用 [Scroll story](/arc/scroll-story) 或 [Zoom into UI](/arc/zoom-into-ui)。
- **展示简短客户证言或团队访谈引语**：请使用 [Studio perspectives](/arc/studio-perspectives)。

## 用法

安装 `AwAUI.Arc.Blocks.Marketing`，并在应用启动时注册 Arc 主题令牌与营销区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<ManifestoScroll Eyebrow="PRODUCT PHILOSOPHY · 2026"
                 Signatory="Elena Vance, Founder" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var manifesto = new ManifestoScroll
{
    Eyebrow = "CRAFT PRINCIPLES · 2026",
    Signatory = "Northstar Design Team",
    Sentences =
    [
        "Software should feel considered, never merely assembled.",
        "Every millisecond of hesitation is a quiet tax on attention.",
        "Less noise, clearer defaults, and nothing in the way.",
    ],
};
```

### 结构与进度机制

1. **顶部标题栏**：展示钢笔线条图标、`"Manifesto scroll"` 标题及副标题。
2. **眉题与宣言句列**：在宣言句上方显示全大写宽字距的 `Eyebrow`；每条句子按在 `0..100` 区间内的局部进度呈现待读、激活与锁定颜色，点击任意句子会直接把阅读进度跳转到该句完成的位置。
3. **自绘签名页脚**：当归一化进度超过 `0.82` 时，`DrawingSurface` 在基线上方按 13 个关键点以 `--arc-accent` 逐段绘制连笔签名，并搭配 `Signatory` 与状态徽章（显示 `"{unlockedCount} / {count} sentences"` 或 `"Signed & locked"`）。
4. **底部阅读进度控制栏**：包含 `"Reading progress"` 百分比徽章、步长为 `2` 的 `Slider`（初始值 `68%`）以及 `"Reveal all"` / `"Replay"` 快捷切换按钮（分别在 `100%` 与 `20%` 间切换）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`

## 动效

- 句子文本颜色通过 `transition-colors` 平滑过渡；当滑块推进超过 `82%` 时，底部 `DrawingSurface` 签名画布按比例逐段绘制路径。
- `Slider`、`Button` 与 `Badge` 响应全局 `ArcThemeManager.MotionLevel`（**Full**、**Reduced**、**Off**）设置。

## 无障碍与键盘

- **键盘可达的进度控制**：无需依赖滚轮手势，用户可直接通过 `Slider`（`Min = 0`、`Max = 100`、`Step = 2`）与 `"Reveal all"` / `"Replay"` 按钮完整浏览每句话与签名效果。
- **完整文本始终可读**：所有宣言句节点在任意进度下都保留在视图树中，屏幕阅读器无需拖动滑块即可完整朗读全部宣言内容。
- **键盘导航**：`Tab` / `Shift+Tab` 可聚焦进度 `Slider` 与 `"Reveal all"` / `"Replay"` 按钮；在滑块上使用 `ArrowLeft` / `ArrowRight`（或 `ArrowUp` / `ArrowDown`）以 `2%` 步长调整进度，按 `Home` / `End` 分别跳至 `0%` 或 `100%`。

## API 参考

`ManifestoScroll` 的公开属性（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Eyebrow` | `string` | `"DESIGN MANIFESTO · 2026"` | 显示在宣言句上方的大写眉题标签。 |
| `Signatory` | `string` | `"The Arc Design Systems Team"` | 显示在手写签名画布下方的署名与团队落款。 |
| `Sentences` | `IReadOnlyList<string>?` | `null` | 按顺序排列的宣言句子列表；为 `null` 或空时使用内置 5 句设计原则。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

## 相关组件

- [Scroll story](/arc/scroll-story)：搭配视觉舞台分步推进叙事章节的滚动故事区块。
- [Zoom into UI](/arc/zoom-into-ui)：聚焦产品界面局部细节的镜头推拉导览区块。
- [Markdown](/arc/markdown)：适合长篇技术文章与结构化文档的完整 Markdown 渲染器。
- [Studio perspectives](/arc/studio-perspectives)：用于展示客户评价与团队视角的引语卡片组。
- [Slider](/arc/slider)：组件底部用于控制阅读进度的独立滑块原语。

## 源码

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/ManifestoScroll.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Marketing`

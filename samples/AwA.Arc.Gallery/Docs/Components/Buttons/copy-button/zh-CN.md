---
title: "复制按钮"
summary: "点击将文本写入剪贴板，并在原地将图标与可选标签变形为对勾确认，全程不引起周围布局位移。"
---

<Demo name="Outline" />

## 何时使用

`CopyButton` 将 `Text` 直接写入系统剪贴板并就地给出确认：复制图标（`ArcIcons.Copy`）切换为自绘 `ArcStrokeDraw` 对勾，`Label` 在预留最大宽度的网格单元中变形为 `CopiedLabel` 而不推挤相邻控件，并在 `ResetDelayMs`（默认 `1900` ms）后恢复空闲状态。它基于 Arc [按钮](/arc/button) 构建，原生支持键盘激活、`Variant`、`Size` 以及纯图标方形模式。

- **API 密钥、Webhook 签名密钥与令牌**：在掩码或等宽凭证旁放置带边框的 `Secondary` 复制按钮，免去手动框选字符的麻烦。
- **安装命令与引导代码行**：在 `dotnet add package AwAUI.Arc` 等命令行旁使用 `Variant="ButtonVariant.Ghost"`，保持界面清爽不抢眼。
- **可分享链接、订单号与发票编号**：在密集表格单元格或账单摘要中省略 `Label` 和 `CopiedLabel` 使用纯图标方形模式，不会撑宽列宽。
- **必须精确的标识与连接字符串**：避免手动选中 SKU、UUID 或十六进制色值时漏掉首尾字符。

## 何时不用

- **需要以多种格式复制**（如复制链接、以 Markdown 复制、复制嵌入代码）：请使用 [分割按钮](/arc/split-button)，让默认复制保持一键直达，其他格式收进菜单。
- **完整的多行代码块**：请使用自带头部复制控件的 [代码块](/arc/code-block)。
- **需要用户核对或局部选中的只读字段**：请使用只读 [输入框](/arc/input) 并在一旁搭配 `CopyButton`。
- **会触发网络发送或状态变更的操作**：请使用 [按钮](/arc/button) 或 [操作按钮](/arc/action-button)。

## 用法

安装 `AwAUI.Arc` 并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="flex flex-wrap items-center gap-3">
    <CopyButton Text="dotnet add package AwAUI.Arc"
                Label="复制"
                CopiedLabel="已复制"
                Variant="ButtonVariant.Secondary"
                Size="ControlSize.Small" />

    <CopyButton Text="https://arc.awaui.dev"
                Variant="ButtonVariant.Ghost"
                Size="ControlSize.Small"
                aria-label="复制文档链接" />
</div>
```

### 命令式 C# 用法

```csharp
var copyKey = new CopyButton
{
    Text = apiKey,
    Label = "复制密钥",
    CopiedLabel = "密钥已复制",
    Variant = ButtonVariant.Secondary,
    Size = ControlSize.Small,
    ResetDelayMs = 1900,
    OnCopy = value => statusText = $"已复制 {value.Length} 个字符",
};
```

## 示例

### 简约样式

在行内色值令牌、单行命令与密集表格单元格中使用 `ButtonVariant.Ghost`（可搭配文字或纯图标）。

<Demo name="Plain" />

## 结构与状态

### 结构组成

1. **按钮外壳**：底层使用 Arc [按钮](/arc/button)，默认 `Variant` 为 `ButtonVariant.Secondary`（带 `hover:border-border-strong`）、`Size` 为 `ControlSize.Small`，并保留焦点环与 CSS 按压弹簧（`data-press-spring="css"`）。
2. **图标槽（`ArcBlurSwap`）**：复制瞬间将 `ArcIcons.Copy` 切换为自绘 `ArcStrokeDraw` 对勾（`Small` / `Medium` 下 `15px`，`Large` 下 `18px`），在 `Primary` 变体下使用背景色绘制，其余变体使用 `tokens.Success`。
3. **零位移标签格（`data-slot="arc-copy-label"`）**：在同一个 `inline-grid` 单元格内叠放 `Label` 与 `CopiedLabel` 两个隐藏占位 `Span`（标记 `aria-hidden="true"`），让 `TextMorph` 平滑变形而按钮总宽度始终不变。

### 纯图标模式与自动复位

- **纯图标方形尺寸**：当 `Label` 与 `CopiedLabel` 均为空时，`CopyButton` 自动收缩为对应 `Size` 高度的等宽正方形（`--arc-control-sm` / `--arc-control-md` / `--arc-control-lg` 且 `px-0`）。此时请务必通过 `Rest` 提供具体的 `aria-label`（例如 `aria-label="复制订单号"`）。
- **剪贴板写入与回调**：点击后通过 `Root?.Input.Clipboard.SetTextAsync(value)` 写入 `Text ?? ""`，触发 `OnCopy?.Invoke(value)`，设置 `data-copied="true"`，并在 `Math.Max(100, ResetDelayMs)` 毫秒（默认 `1900` ms）后恢复空闲状态。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-lg`、`--arc-control-md`、`--arc-control-sm`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **图标切换与描边对勾**：`ArcBlurSwap`（`ArcSwapMode.Pop`）在点击时切入 `ArcStrokeDraw`（`ArcSpring.Snappy`），到达 `ResetDelayMs` 后平滑切回 `ArcIcons.Copy`。
- **字符级文字变形**：`TextMorph`（`TextMorphMatching.PrefixSuffix`）在预留宽度的网格内滑移相同前缀字母（如 `"Copy"` → `"Copied"`）并淡化变化部分。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放完整弹簧与描边动画，**Reduced** 退化为短时交叉淡化，**Off** 立即切换至目标状态。

## 无障碍与键盘

- 基于 Arc [按钮](/arc/button) 渲染为可聚焦的 `<button type="button">`，支持 `Enter` / `Space` 激活并响应 `Disabled`。
- 未显式传入 `aria-label` 时，空闲态默认为 `"Copy"`、确认态默认为 `"Copied"`；在纯图标或表格多行场景建议通过 `Rest` 传入更具体的 `aria-label`。
- 用于预留宽度的不可见占位元素带有 `aria-hidden="true"`，屏幕阅读器不会重复朗读文本。

## API 参考

`CopyButton` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CopiedLabel` | `string?` | `null` | 复制成功确认窗口期内显示的文案；与 `Label` 同时省略时呈现纯图标方形按钮。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘激活并应用禁用态视觉样式。 |
| `Label` | `string?` | `null` | 空闲态显示文案；与 `CopiedLabel` 同时省略时呈现纯图标方形按钮。 |
| `ResetDelayMs` | `int` | `1900` | 确认对勾恢复回复制图标前的保持毫秒数（最小限制 `100` ms）。 |
| `Size` | `ControlSize` | `ControlSize.Small` | 控件高度与图标尺寸预设（`Small`、`Medium`、`Large`）。 |
| `Text` | `string` | `""` | 点击时写入系统剪贴板的字符串内容。 |
| `Variant` | `ButtonVariant` | `ButtonVariant.Secondary` | 底层 Arc [按钮](/arc/button) 的视觉变体。 |
| `OnCopy` | `Action<string>?` | `null` | 点击复制时触发的回调，传入已复制的字符串。 |
| `Class` | `string?` | `null` | 合并到按钮根元素的额外 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 获取底层已挂载根元素的引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 配套类型

### `ButtonVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Primary` | `0` | 高对比前景色填充样式；确认对勾使用背景色绘制。 |
| `Secondary` | `1` | 默认带边框表面样式，悬停加深边框并以成功色绘制对勾。 |
| `Ghost` | `2` | 无边框透明按钮，适合行内代码行与密集表格。 |
| `Danger` | `3` | 带危险色文字与悬停边框的表面样式。 |
| `Text` | `4` | 无边框无内边距的行内纯内容触发器。 |

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 默认 `36px` 高度（纯图标时为 `36×36` 正方形）与 `15px` 对勾图标。 |
| `Medium` | `1` | 标准 `44px` 高度与 `15px` 对勾图标。 |
| `Large` | `2` | 醒目 `50px` 高度与 `18px` 对勾图标。 |

## 相关组件

- [按钮](/arc/button)：通用的主/次/幽灵/危险/文本操作按钮。
- [操作按钮](/arc/action-button)：带加载指示与完成对勾的状态化异步提交按钮。
- [分割按钮](/arc/split-button)：主复制操作搭配菜单提供多种导出或复制格式。
- [代码块](/arc/code-block)：自带顶部一键复制按钮的代码高亮容器。
- [输入框](/arc/input)：支持只读值展示并可搭配外部复制按钮的表单输入控件。

## 源码

- `src/AwA.Arc.Primitives/Buttons/CopyButton.cs`
- NuGet 包：`AwAUI.Arc`

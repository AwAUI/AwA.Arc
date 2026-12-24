---
title: "设计 Token"
summary: "语义化 OKLCH 色阶、8 套强调色预设、层级阴影、圆角与密度尺寸。"
---

<Demo name="Preview" />

## Token 工作原理

所有 `AwA.Arc` 组件都读取由 `ArcTheme.Attach(root)` 注入到 `UIRoot` 的语义化 CSS 变量。请避免硬编码十六进制色值或固定像素高度，改用 Tailwind 语义工具类（`bg-surface`、`text-foreground`、`border-border-subtle`、`rounded-control`）或 CSS 变量（`var(--arc-accent)`、`var(--arc-radius-control)`）。

## 表面与前景层级

| Token | 工具类 | 用途 |
| --- | --- | --- |
| `--arc-background` | `bg-background` | 页面最底层画布，位于卡片与侧边栏之下 |
| `--arc-surface` | `bg-surface` | 卡片、弹层、对话框、输入框与次要按钮表面 |
| `--arc-surface-muted` | `bg-surface-muted` | 悬停底色、表头、低强调徽章与行内代码标签 |
| `--arc-foreground` | `text-foreground` | 主标题、标签与当前激活的导航项 |
| `--arc-text-secondary` | `text-secondary` | 正文说明、副标题与未激活链接 |
| `--arc-text-muted` | `text-muted` | 提示语、占位文字、时间戳与辅助元信息 |
| `--arc-border-subtle` | `border-border-subtle` | 细分隔线与低调卡片边框 |
| `--arc-border` | `border-border` | 可交互控件边框与浮层面板描边 |
| `--arc-border-strong` | `border-border-strong` | 悬停/聚焦强调边框与强分隔线 |

## 强调色预设

`ArcAccentPreset` 内置 8 套感知均匀的 OKLCH 色板，并自动为浅色与深色模式计算对比度：

```csharp
ArcTheme.Apply(t => t.Accent(ArcAccentPreset.Blue));
// 也可传入自定义 OKLCH 种子色：
ArcTheme.Apply(t => t.AccentSeed(0.62, 0.19, 260));
```

## 密度与控件高度

切换 `ArcDensity` 可在不修改任何组件标记的情况下全局缩放控件高度：

| 尺寸 Token | 默认密度 | 紧凑密度 |
| --- | --- | --- |
| `--arc-control-sm`（`ControlSize.Small`） | `36px` | `28px` |
| `--arc-control-md`（`ControlSize.Medium`） | `44px` | `34px` |
| `--arc-control-lg`（`ControlSize.Large`） | `50px` | `40px` |

## 最佳实践

- 优先使用语义 Token（`bg-surface`、`text-danger`、`border-border-subtle`），确保深色模式和任意强调色预设下都具备足够对比度。
- 自定义 `DrawingSurface` 画布需要与主题同步的精确颜色时，使用 `ArcPalette.Resolve(preset, isDark)` 获取当前外观的色彩值。

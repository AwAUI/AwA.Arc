---
title: "主题切换"
summary: "绑定 ArcThemeManager 的明暗外观切换按钮，带有太阳/月亮旋转图标与四种全屏快照揭示过渡效果。"
---

<Demo name="Variants" />

## 何时使用

`ThemeSwitcher` 是位于应用页头、工具栏或设置栏中的全局外观切换控件，按下后即可通过 `ArcThemeManager.Apply(t => t.Dark(nextDark))` 将整个应用在浅色与深色外观之间切换。它会自动响应 `ArcThemeManager.Appearance` 的变化，在 `ArcIcons.Sun` 与 `ArcIcons.Moon` 之间旋转切换，为辅助技术更新 `aria-label` 与 `aria-pressed`，并播放四种全屏快照揭示过渡之一（`Reveal`、`Eclipse`、`Split` 或 `Rise`）。

- **控制台与工作区页头**：在右上角导航或用户菜单旁放置纯图标模式的 `ThemeSwitcher`（`IsIconOnly="true"`、`Transition="ThemeSwitcherVariant.Rise"`），保持页头安静克制。
- **产品展示与发布页**：使用从触发按钮中心扩散的 `ThemeSwitcherVariant.Reveal` 或圆盘扫过的 `ThemeSwitcherVariant.Eclipse`，让主题切换本身成为清晰的视觉焦点。
- **居中顶栏布局**：选择 `ThemeSwitcherVariant.Split`，无论按钮位于顶栏何处，都从中线对称展开新主题。
- **持久化用户外观偏好**：通过 `OnToggle`（`Action<bool>`）监听切换后的深色模式布尔值，将其同步到本地配置或用户账户设置。

## 何时不用

- **在账户菜单中提供“浅色 / 深色 / 跟随系统”三选一**：请使用 [用户菜单](/arc/user-menu)。
- **设置页面中需要常驻展示全部外观选项**：请使用 [分段控制器](/arc/segmented-control) 或 [单选卡片](/arc/radio-cards)，让各个选项同时可见。
- **只控制局部面板或单一布尔开关**（如“紧凑侧边栏”）：请使用 [开关](/arc/switch)。
- **与主题无关的双态图标切换**（如播放/暂停、菜单/关闭）：请使用 [图标变形](/arc/icon-morph)。
- **不改变全局主题的普通操作**：请使用 [按钮](/arc/button)。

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
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Reveal" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Eclipse" IsIconOnly="true" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Split" Text="" />
    <ThemeSwitcher Transition="ThemeSwitcherVariant.Rise" IsIconOnly="true" Size="ControlSize.Small" />
</div>
```

### 命令式 C# 用法

```csharp
var switcher = new ThemeSwitcher
{
    Transition = ThemeSwitcherVariant.Rise,
    Variant = ButtonVariant.Secondary,
    Size = ControlSize.Medium,
    IsIconOnly = true,
    OnToggle = isDark => SaveAppearancePreference(isDark),
};
```

## 示例

### 处理切换事件

监听 `OnToggle`（切换至深色模式时传入 `true`，浅色模式传入 `false`）以持久化用户偏好或同步外部状态。

<Demo name="Handling the toggle" />

## 结构与状态

### 结构组成

1. **按钮外壳**：基于 Arc [按钮](/arc/button) 构建（默认 `ButtonVariant.Secondary` 与 `ControlSize.Medium`）；当 `IsIconOnly` 为 `true` 且 `ShowLabel` 为 `false` 时渲染为紧凑正方形（`Medium` 为 `38×38px`，`Small` 为 `--arc-control-sm`，`Large` 为 `--arc-control-lg`）并移除悬停阴影。
2. **图标切换槽（`data-slot="arc-theme-icon-wrap"`）**：在浅色模式下显示 `ArcIcons.Sun`、深色模式下显示 `ArcIcons.Moon`，通过 `ArcBlurSwap` 分别以顺时针（`ThemeCw`）切入深色、逆时针（`ThemeCcw`）切回浅色。
3. **文本标签（`Text`）**：默认显示 `"Switch theme"`；将 `Text` 设为空字符串 `""` 时动态显示 `"Light"` / `"Dark"`。设置 `ShowLabel="true"` 可在启用 `IsIconOnly` 时仍保留可见文本。
4. **全屏过渡浮层（`data-slot="arc-theme-transition"`）**：在 `ArcMotionLevel.Full` 下捕获一帧视口快照（`Root.CaptureSnapshot()`），立即在底层切换主题，并通过 `DrawingSurface` Portal 按所选过渡曲线裁剪揭示新界面。

### 页面过渡变体

| 变体 | 揭示几何效果 | 适用场景 |
| --- | --- | --- |
| `Reveal`（默认） | 从按钮中心（`GetBoundingClientRect().Center`）以圆形向视口最远角落径向扩散。 | 按钮位于页面角落，希望从点击位置向外展开新主题。 |
| `Eclipse` | 直径覆盖视口对角线的圆盘向触发按钮方向掠过全屏。 | 营销页、展示页或发布页，需要突出主题切换仪式感。 |
| `Split` | 从视口水平中心线向左右两侧对称拉开。 | 居中布局的顶部导航栏，不依赖按钮左右位置。 |
| `Rise` | 从视口底边平稳向上升起覆盖至顶部。 | 信息密集的控制台与图表工作台，视觉干扰最低。 |

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-lg`、`--arc-control-on`、`--arc-control-sm`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **太阳/月亮旋转切入**：`ArcBlurSwap` 使用 `ArcSwapMode.ThemeCw`（切至深色）与 `ArcSwapMode.ThemeCcw`（切至浅色）完成图标旋转过渡。
- **快照揭示时长**：通过 `UIClock.ScheduleFrame` 按 `ArcMotionPresets.Considered` 与 `CubicBezierInOut`（`cubic-bezier(0.65, 0, 0.35, 1)`）逐帧裁剪绘制，并在截取新快照前先行释放旧位图以控制内存峰值。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放图标旋转与全屏快照过渡；**Reduced** 与 **Off** 跳过快照截取并立即调用 `ArcThemeManager.Apply(...)` 完成切换。

## 无障碍与键盘

- 基于 Arc [按钮](/arc/button) 渲染为切换按钮（`<button type="button">`），自动维护 `aria-pressed`（深色 `"true"` / 浅色 `"false"`）与 `data-theme`（`dark` / `light`）。
- 未通过 `Rest` 覆写时，自动将 `aria-label` 设为 `"Switch to light mode"`（深色下）或 `"Switch to dark mode"`（浅色下）。
- 装饰性的 `arc-theme-icon-wrap` 与 `arc-theme-transition` 浮层均标记 `aria-hidden="true"`。
- 支持 `Tab` 键聚焦、`focus-visible` 焦点环以及 `Enter` / `Space` 激活切换。

## API 参考

`ThemeSwitcher` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsIconOnly` | `bool` | `false` | 为 `true` 且 `ShowLabel` 为 `false` 时渲染为紧凑的正方形纯图标按钮。 |
| `ShowLabel` | `bool` | `false` | 即使设置了 `IsIconOnly` 也强制显示文字标签。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 控件尺寸与图标大小规格（`Small`、`Medium`、`Large`）。 |
| `Text` | `string` | `"Switch theme"` | 按钮显示的文字；设为 `""` 时动态显示 `"Light"` / `"Dark"`。 |
| `Transition` | `ThemeSwitcherVariant` | `ThemeSwitcherVariant.Reveal` | 全屏快照揭示过渡样式（`Reveal`、`Eclipse`、`Split`、`Rise`）。 |
| `Variant` | `ButtonVariant` | `ButtonVariant.Secondary` | 底层 Arc [按钮](/arc/button) 使用的视觉变体。 |
| `OnToggle` | `Action<bool>?` | `null` | 主题切换后触发的回调，切至深色模式传入 `true`，浅色传入 `false`。 |
| `Class` | `string?` | `null` | 合并到按钮根元素的额外 Tailwind/Arc 工具类。 |
| `Ref` | `Ref<Element>?` | `null` | 获取底层已挂载按钮元素的引用。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层按钮元素的未匹配属性字典。 |

## 配套类型

### `ThemeSwitcherVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Reveal` | `0` | 从按钮中心向视口最远角落展开的圆形径向揭示效果。 |
| `Eclipse` | `1` | 覆盖视口对角线尺度的圆盘朝触发器方向掠过的日食效果。 |
| `Split` | `2` | 从视口水平中线向两侧对称拉开的帷幕效果。 |
| `Rise` | `3` | 从视口底部平稳向上推进至顶部的静谧擦除效果。 |

### `ButtonVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Primary` | `0` | 高对比度前景色填充，适合页面醒目的主题切换入口。 |
| `Secondary` | `1` | 默认带边框表面样式，悬停时加深边框。 |
| `Ghost` | `2` | 无边框透明样式，适合极简风格的应用页头。 |
| `Danger` | `3` | 带危险色文字与悬停边框的表面样式。 |
| `Text` | `4` | 无边框无内边距的行内触发样式。 |

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | `36px` 方形按钮（`--arc-control-sm`）与 `16px` 图标。 |
| `Medium` | `1` | 纯图标时为 `38px` 方形（带文字时高 `44px`）与 `18px` 图标。 |
| `Large` | `2` | `50px` 方形按钮（`--arc-control-lg`）与 `20px` 图标。 |

## 相关组件

- [按钮](/arc/button)：`ThemeSwitcher` 底层复用的通用交互按钮外壳。
- [图标变形](/arc/icon-morph)：用于播放/暂停、菜单/关闭等非主题类双态图标的路径变形开关。
- [用户菜单](/arc/user-menu)：在个人账户菜单中收纳浅色/深色/跟随系统三态切换。
- [分段控制器](/arc/segmented-control)：在设置页中并排展示浅色、深色与跟随系统的单选控件。
- [开关](/arc/switch)：用于控制局部开关而非全局窗口外观的布尔开关。

## 源码

- `src/AwA.Arc.Primitives/Buttons/ThemeSwitcher.cs`
- NuGet 包：`AwAUI.Arc`

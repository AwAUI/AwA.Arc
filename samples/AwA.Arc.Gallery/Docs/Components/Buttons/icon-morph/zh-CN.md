---
title: "图标变形"
summary: "在两个 Lucide 矢量图标之间通过 Morph 弹簧平滑插值轮廓（如菜单变关闭、播放变暂停），支持独立图标或自带方形按钮交互。"
---

<Demo name="Eight pairs" />

## 何时使用

`IconMorph` 在 `IsToggled` 变化时，通过 `ArcPathMorph` 对齐轮廓路径并在 `ArcSpring.Morph` 弹簧上完成 `Icon` 与 `SecondaryIcon` 之间的矢量变形（如菜单 ↔ 关闭、播放 ↔ 暂停、加号 ↔ 对勾、箭头方向切换），动画全程无需重建 DOM。提供 `OnClick` 时，组件自动将变形画布包裹在正方形无障碍按钮中（带 `arc-press-96` 按压缩放与 `aria-pressed`）；省略 `OnClick` 时渲染为纯图标容器，可自由嵌入自定义 [按钮](/arc/button) 或列表行。

- **实时数据流播放/暂停开关**：在监控仪表板页头或播放器中切换 `ArcIcons.Play` 与 `ArcIcons.Pause`，以连续的形变反馈流是否已冻结。
- **导航抽屉触发按钮**：在紧凑顶栏中打开或收起侧边栏时，将 `ArcIcons.Menu` 平滑过渡为 `ArcIcons.X`。
- **展开/折叠指示器**：在可折叠分组或树节点中平滑切换箭头或加减图标，不改变行高与占位。
- **静音、收藏或筛选切换**：为纯图标工具栏操作提供 `Small`（`16px`）、`Medium`（`20px`）与 `Large`（`24px`）三种尺寸的几何级连续反馈。

## 何时不用

- **带成功对勾与自动复位的复制操作**：请使用 [复制按钮](/arc/copy-button)，它内置剪贴板写入与结果提示。
- **应用浅色/深色外观切换**：请使用 [主题切换](/arc/theme-switcher)，它直接绑定 `ArcThemeManager` 并带全屏过渡效果。
- **状态永不变化的静态图标**：直接在 [按钮](/arc/button) 内使用 `ArcParts.Glyph` 或 `Svg` 即可，无需路径插值开销。
- **单个图标背后展开多条命令菜单**：请使用 [下拉菜单](/arc/dropdown-menu)。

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

<IconMorph Icon="ArcIcons.Play"
           SecondaryIcon="ArcIcons.Pause"
           IsToggled="@_playing.Value"
           Size="ControlSize.Medium"
           AriaLabel="@(_playing.Value ? "暂停实时更新" : "开始实时更新")"
           OnClick="_ => _playing.Value = !_playing.Peek()" />

@code {
    readonly State<bool> _playing = new(false);
}
```

### 命令式 C# 用法

```csharp
var menuToggle = new IconMorph
{
    Icon = ArcIcons.Menu,
    SecondaryIcon = ArcIcons.X,
    IsToggled = isDrawerOpen,
    Size = ControlSize.Medium,
    AriaLabel = isDrawerOpen ? "关闭导航" : "打开导航",
    OnClick = _ => ToggleDrawer(),
};
```

## 示例

### 尺寸规格

支持 `Small`（`16px` 图标配 `36px` 按钮）、`Medium`（`20px` 图标配 `44px` 按钮）与 `Large`（`24px` 图标配 `50px` 按钮）。

<Demo name="Sizes" />

## 结构与状态

### 结构组成

1. **路径变形绘制表面（`DrawingSurface`）**：当 `Icon` 与 `SecondaryIcon` 均为可提取原始路径的内置 `ArcIcons`（`ArcIcons.GetPathData`）时，`IconMorph` 预先解析、重采样并对齐两端轮廓，然后在保留绘制表面上直接描边插值后的 `VectorPath`（线宽按 `1.75f * Size / 24f` 等比缩放），并缓存首尾帧 `DisplayList`。
2. **模糊旋转兜底方案**：当传入无法提取原始路径的自定义 `SvgDocument` 时，自动退化为两层图形之间带 `2px` 模糊与 ±45° 旋转的平滑交叉淡化。
3. **可选交互按钮外壳**：传入 `OnClick` 时外层渲染为正方形 `<button type="button">`（`--arc-control-sm` / `--arc-control-md` / `--arc-control-lg`），具备悬停浅底色、`arc-press-96`、`aria-pressed` 与焦点环；省略 `OnClick` 时渲染为紧贴图标盒尺寸的 `div`。

### 尺寸与禁用态

- **`ControlSize`**：`Small`（`16px` 图标 / `--arc-control-sm` 按钮）、`Medium`（`20px` 图标 / `--arc-control-md` 按钮）、`Large`（`24px` 图标 / `--arc-control-lg` 按钮）。
- **禁用（`Disabled`）**：在作为按钮渲染时应用原生禁用语义并将不透明度降至 `45%`。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-lg`、`--arc-control-md`、`--arc-control-sm`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **可中断轮廓弹簧**：在变形中途再次切换 `IsToggled` 时，会保留 `SpringSolver`（`ArcMotionPresets.Morph`）当前实时位置与速度，从当前中间形状无缝反向过渡，不跳变重置。
- **零重建逐帧重绘**：弹簧推进仅通过 `UIClock.ScheduleFrame` 刷新 `DrawingSurface` 的 `PaintVersion`（`InvalidateSurfacePaint`），全程不触发 `Build()`。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 逐帧插值矢量轮廓；**Reduced** 与 **Off** 直接跳转至 `0` 或 `1` 终点态。

## 无障碍与键盘

- 请随 `IsToggled` 同步更新 `AriaLabel`，明确说明下一次点击将执行的操作（例如切换后改为 `"暂停实时更新"`，空闲时为 `"开始实时更新"`）。
- 提供 `OnClick` 时渲染为可聚焦的 `<button type="button">`，自动维护 `aria-pressed`（`"true"` / `"false"`）与 `data-toggled`，支持 `Tab` 聚焦和 `Enter` / `Space` 激活。
- 内部的 `DrawingSurface` 与图标节点均标记 `aria-hidden="true"`，屏幕阅读器只朗读按钮的 `aria-label`。

## API 参考

`IconMorph` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | 分配给 `aria-label` 的无障碍名称（建议随 `IsToggled` 同步更新）。 |
| `Disabled` | `bool` | `false` | 当作为按钮渲染时禁用指针与键盘交互并降低对比度。 |
| `Icon` | `SvgDocument?` | `null` | `IsToggled` 为 `false` 时显示的主矢量图标。 |
| `IsToggled` | `bool` | `false` | 控制当前激活态（`false` 显示 `Icon`，`true` 显示 `SecondaryIcon`）并驱动路径变形。 |
| `SecondaryIcon` | `SvgDocument?` | `null` | `IsToggled` 为 `true` 时显示的目标矢量图标。 |
| `Size` | `ControlSize` | `ControlSize.Medium` | 图标尺寸（`16px` / `20px` / `24px`）与外层按钮盒子规格（`Small`、`Medium`、`Large`）。 |
| `OnClick` | `Action<PointerEvent>?` | `null` | 可选点击回调；传入非空值时将变形图标包裹在正方形无障碍按钮中。 |
| `Class` | `string?` | `null` | 合并到根按钮或根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到底层根元素的未匹配属性字典。 |

## 配套类型

### `ControlSize`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | `16px` 变形图标；交互模式下对应 `36px`（`--arc-control-sm`）方形按钮。 |
| `Medium` | `1` | `20px` 变形图标；交互模式下对应 `44px`（`--arc-control-md`）方形按钮。 |
| `Large` | `2` | `24px` 变形图标；交互模式下对应 `50px`（`--arc-control-lg`）方形按钮。 |

## 相关组件

- [按钮](/arc/button)：适合托管静态图标或带文字操作的通用按钮。
- [复制按钮](/arc/copy-button)：将文本复制到剪贴板并在原地变形为对勾确认。
- [主题切换](/arc/theme-switcher)：专用于浅色/深色主题切换的太阳/月亮动画与视口过渡按钮。
- [展开式按钮组](/arc/expanding-button-group)：悬停或聚焦时在原位展开文字标签的紧凑图标胶囊。
- [下拉菜单](/arc/dropdown-menu)：点击后弹出多项命令菜单的触发器容器。

## 源码

- `src/AwA.Arc.Primitives/Buttons/IconMorph.cs`
- NuGet 包：`AwAUI.Arc`

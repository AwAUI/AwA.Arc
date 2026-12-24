---
title: "放大程序坞"
summary: "仿 macOS 风格的磨砂玻璃桌面程序坞：指针或键盘焦点划过时图标按升余弦钟形波浪平滑放大并推开邻居、上方浮现名称胶囊，启动时触发三段弹簧弹跳并点亮运行指示点。"
---

<Demo name="MagnifyDock" />

## 何时使用

`MagnifyDock` 将应用或工具图标排布在一条半透明磨砂玻璃搁板（`DrawingContext.DrawBackdrop` 配合 1 px 高光边缘）上。当鼠标指针或键盘焦点沿横排移动时，附近的图标沿阻尼升余弦钟形波浪在 `Reach`（默认 `150 px`）范围内按 `Magnification`（默认 `1.8` 倍）平滑放大，搁板同步对称加宽以保证间距恒定不重叠，并在焦点图标上方浮现名称胶囊。点击、轻触或按 `Enter` / `Space` 启动图标时，图标会完成三段跳弹跳动画并在底部点亮运行指示点（`MarksLaunched`）。

- **桌面风应用启动栏**：网页桌面系统、多工作区切换器、展台终端或交互式 OS 演示环境。
- **作品集与产品矩阵展示**：以富有触感的图标搁板陈列一组工具或子产品入口。
- **趣味快捷启动条**：收放少数高频应用或收藏操作，利用悬停放大强化空间焦点反馈。

## 何时不用

- **高频密集编辑工具栏**：图标在指针下方动态放大和位移会降低连续点击效率，此类场景请使用 [Tool dock](/arc/tool-dock) 或常规工具栏。
- **可拖拽停靠的多窗格应用布局**：请使用支持分栏和大小调节的 [Dock layout](/arc/dock-layout)。
- **超长应用图标列表**：建议控制在十几个图标以内，过多图标在窄屏上无法完整容纳。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Surfaces 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialSurfacesControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<MagnifyDock Label="常用应用"
             ItemSize="48"
             Magnification="1.8"
             Reach="150"
             Items="@(new MagnifyDockItem[]
             {
                 new() { Id = "files", Label = "文件", Glyph = ArcIcons.Folder, IsRunning = true },
                 new() { Id = "mail", Label = "邮件", Glyph = ArcIcons.Mail },
                 MagnifyDockItem.Separator("sep-1"),
                 new() { Id = "terminal", Label = "终端", Glyph = ArcIcons.Terminal, IsRunning = true },
                 new() { Id = "settings", Label = "设置", Glyph = ArcIcons.Settings }
             })" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var dock = new MagnifyDock
{
    Label = "常用应用",
    ItemSize = 48f,
    Gap = 8f,
    Magnification = 1.8,
    MarksLaunched = true,
    OnItemLaunched = (item, index) => Console.WriteLine($"已启动：{item.Label}（第 {index} 项）"),
};
```

### 尺寸参数、分组分隔线与玻璃材质

- **图标尺寸与透镜波浪**：`ItemSize`（默认 `48 px`，限制 `[24, 96]`）设置静止态方形磁贴尺寸，`Gap`（默认 `8 px`）控制图标间距，`Magnification`（默认 `1.8`，限制 `[1, 2.5]`）设定透镜正下方最大放大倍数，`Reach`（默认 `150 px`）控制邻近图标受影响的波浪半径。
- **分组分隔线**：使用 `MagnifyDockItem.Separator()`（或设置 `IsSeparator = true`）即可在图标组之间绘制竖向分隔线。
- **背景模糊与降透明**：`NoBackdrop="true"` 可关闭合成器背景模糊而保留半透明搁板；`ReduceTransparency="true"` 则切换为不透明实体搁板并隐藏高光扫光。
- **自定义图标与颜色**：通过 `AccentColor` / `ForegroundColor` 自定义渐变磁贴配色，或通过 `MagnifyDockItem.Content` 传入任意 AwAUI `Node`；代码中可调用 `Launch(index)` 触发启动。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 每个图标各自在偏硬且略欠阻尼的弹簧上追踪升余弦钟形放大曲线，搁板围绕放大后的图标列对称展开；全部磁贴变换（`transform`）与浮动标签（`transform`、`opacity`）均通过 `SetStyleOverride` 与 `DrawingSurface` 命令式刷新，每帧零 DOM 重建。
- 启动图标时会触发三段衰减弹跳，上方名称胶囊以 `120 ms` 淡入并同步跟随上升。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用升余弦放大、搁板光泽扫光与三段启动弹跳；**Reduced** 保持图标静止尺寸（`1.0`），标签仍以 `120 ms` 淡入并更新运行点；**Off** 立即到位，无放大、弹跳或淡入过渡。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 指针划过横排 | 图标按升余弦钟形波浪平滑放大 | 图标保持静止大小 | 图标保持静止大小 |
| 名称提示胶囊 | `120 ms` 淡入并跟随弹跳高度 | `120 ms` 淡入 | 立即显示 |
| 启动图标 | 三段弹簧弹跳并点亮运行圆点 | 仅更新运行圆点 | 仅更新运行圆点 |

## 无障碍与键盘

- 根容器暴露 `role="toolbar"` 与来自 `Label` 的 `aria-label`（默认 `"Dock"`）；每个非分隔线图标均为 `<button type="button">`，以 `item.Label` 命名并附带 `data-running` 状态。
- 采用漫游式 `tabindex`（当前停靠点为 `"0"`，其余为 `"-1"`）；通过键盘聚焦图标时，放大透镜与浮动名称胶囊同样会锁定在该图标上，并围绕磁贴绘制同步缩放的 `2 px` 焦点环。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| `Tab` / `Shift+Tab` | 移入或移出程序坞，聚焦到上一次停留的图标位置。 |
| `ArrowLeft` / `ArrowRight` | 移至上一个或下一个图标（自动跳过分隔线并首尾循环）。 |
| `Home` / `End` | 跳到第一个或最后一个图标。 |
| `Enter` / `Space` | 启动当前获得焦点的图标。 |

## 响应式表现

- 布局阶段即预留好最大放大状态下的宽度与上方 `44 px` 标签空间（`LabelSpace`），因此图标膨胀或弹跳时绝不会挤动周围页面排版。
- 触控屏幕不触发悬停放大，轻触图标即可直接启动；由于图标列不折行，在移动端建议精简图标数量或适当减小 `ItemSize`（如 `40 px`）。

## API 参考

`MagnifyDock` 的公开属性、回调与方法：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Items` | `IReadOnlyList<MagnifyDockItem>?` | `null` | 程序坞条目列表（支持图标与分隔线）；为 null 或空时默认渲染 8 个应用示例。 |
| `ItemSize` | `float` | `48` | 静止状态下图标磁贴边长逻辑像素（限制 `[24, 96]`）。 |
| `Gap` | `float` | `8` | 静止状态下图标之间的水平间距逻辑像素（限制 `[0, 32]`）。 |
| `ShelfPadding` | `float` | `8` | 磨砂搁板边缘与图标之间的内边距逻辑像素（限制 `[2, 24]`）。 |
| `Magnification` | `double` | `1.8` | 透镜正下方图标的最大缩放倍数（`1.0` 表示关闭放大，限制 `[1, 2.5]`）。 |
| `Reach` | `double` | `150` | 围绕透镜中心触发邻近图标放大的影响半径逻辑像素。 |
| `MarksLaunched` | `bool` | `true` | 启动图标后是否自动在其下方点亮运行中指示点。 |
| `NoBackdrop` | `bool` | `false` | 禁用合成器背景模糊，改用半透明纯色回退搁板。 |
| `ReduceTransparency` | `bool` | `false` | 渲染带实线边框且无高光扫光的不透明搁板。 |
| `Label` | `string` | `"Dock"` | 程序坞 `toolbar` 容器的无障碍名称。 |
| `OnItemLaunched` | `Action<MagnifyDockItem, int>?` | `null` | 通过点击、轻触、键盘或 `Launch(int)` 启动图标时触发。 |
| `Class` | `string?` | `null` | 合并到根容器上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `MagnifyDockItem`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 用于跨重绘追踪已启动和运行状态的应用唯一标识。 |
| `Label` | `string` | `""` | 图标上方提示胶囊文本及按钮的无障碍名称。 |
| `Glyph` | `SvgDocument?` | `null` | 当 `Content` 为空时绘制在磁贴中央的矢量图标。 |
| `AccentColor` | `Color?` | `null` | 可选渐变磁贴强调背景色；自定义项留空时使用柔和表面色。 |
| `ForegroundColor` | `Color?` | `null` | 可选图标前景描边色；留空时根据 `AccentColor` 自动计算高对比度墨色。 |
| `IsRunning` | `bool` | `false` | 为 true 时在磁贴底部显示运行指示圆点。 |
| `IsSeparator` | `bool` | `false` | 为 true 时在搁板上绘制竖向分组分隔线而非可点击按钮。 |
| `Content` | `Node?` | `null` | 可选的自定义 AwAUI 子节点，替代默认 `Glyph` 渲染。 |

## 相关组件

- [Tool dock](/arc/tool-dock)：无悬停位移的画布编辑器持久化工具栏。
- [Dock layout](/arc/dock-layout)：支持拖拽分栏与停靠的工作区面板布局容器。
- [Liquid tab bar](/arc/liquid-tab-bar)：带滑动胶囊透镜的一级分区导航栏。
- [Segmented control](/arc/segmented-control)：紧凑的行内视图分段切换器。

## 源码

- `src/AwA.Arc.Special.Surfaces/DocksTabs/MagnifyDock.cs`
- NuGet 包：`AwAUI.Arc.Special`

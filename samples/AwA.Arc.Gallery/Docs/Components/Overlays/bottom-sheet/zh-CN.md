---
title: "底部面板"
summary: "停靠在视口底部的模态面板，支持多档高度停靠、橡皮筋超拉、惯性轻扫关闭与遮罩随动淡出。"
---

<Demo name="Preview" />

## 何时使用

`BottomSheet` 是从视口底边升起的模态面板，可停靠在内容自适应高度或一组预设视口高度比例（detent）上。它非常适合移动端优先的任务或次要工作流：用户先看到核心预览，再按需向上展开查看更多详情。

- **结账时的配送与取货选择**：在较矮的预览档位展示默认配送时段，用户需要查看全部承运商与时间列表时再向上展开。
- **列表或目录筛选**：在商品网格或订单列表上方打开轻量筛选面板，调整条件而不离开当前页面。
- **分享与导出菜单**：在一个短面板中提供“复制链接”“邀请成员”等快捷操作，用户向下轻扫即可关闭。
- **地图与媒体详情**：在后方保留配送地图或播放画面可见的同时，拖动页头查看站点列表或扩展信息。

## 何时不用

- **居中阻断式决策与破坏性确认**：请使用 [Dialog](/arc/dialog)，将后果说明与主/取消操作按钮同时居中展示。
- **宽屏桌面端的侧边详情或筛选面板**：请使用 [Drawer](/arc/drawer)（`DrawerSide.Right` 或 `DrawerSide.Left`），让主体列表在旁侧保持可见。
- **锚定在单个控件旁的轻量非模态内容**：请使用 [Popover](/arc/popover)，无需压暗整页背景。
- **图标按钮的单行说明提示**：请使用 [Tooltip](/arc/tooltip)。
- **需要方向键导航的命令列表**：请使用 [Dropdown menu](/arc/dropdown-menu) 或 [Context menu](/arc/context-menu)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册一次 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时执行：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<BottomSheet Title="周末里斯本之旅"
             Description="向下拖动顶部把手或点击遮罩关闭面板。"
             Detents="@(new[] { 0.45, 0.92 })"
             ShowCloseButton="true"
             Trigger="@openTrigger">
    <Button Variant="@ButtonVariant.Ghost">复制分享链接</Button>
    <Button Variant="@ButtonVariant.Ghost">邀请团队成员</Button>
</BottomSheet>

@code {
    Node openTrigger => new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["打开底部面板"],
    };
}
```

### C# 代码用法

```csharp
using AwA.Arc;

var sheet = new BottomSheet
{
    Title = "配送选项",
    Description = "订单 4417 将从柏林仓库发出。",
    Detents = [0.45, 0.92],
    DefaultDetentIndex = 0,
    ShowCloseButton = true,
    Trigger = new Button
    {
        Variant = ButtonVariant.Secondary,
        Children = ["更改配送时段"],
    },
    Children =
    [
        new Button { Variant = ButtonVariant.Ghost, Children = ["明天 08:00 – 12:00（免运费）"] },
        new Button { Variant = ButtonVariant.Ghost, Children = ["明天 17:00 – 20:00（4.90 EUR）"] },
    ],
};
```

### 结构与停靠档位

1. **拖动手柄（Grabber）**：`56 × 20 px` 的点击热区（`data-slot="arc-bottom-sheet-handle"`），内含 `36 × 5 px` 圆角胶囊条（`bg-border-strong`），支持指针拖动与键盘步进。
2. **页头（`Title`、`Description`）**：位于手柄下方的标题与说明文字（`data-slot="arc-bottom-sheet-header"`）。
3. **关闭按钮（`ShowCloseButton`）**：可选的 `32 px` 圆形关闭按钮，对齐页头右上角（`aria-label="Close sheet"`）。
4. **正文区域（`Children`）**：支持纵向滚动的弹性容器（`overflow-y-auto`），承载按钮或表单控件。
5. **表面与底部延伸裙边**：最大宽度 `576 px`、最大高度 `92vh` 的凸起表面（`rounded-t-surface`），底部附带 `160 px` 延伸裙边，确保向上橡皮筋拉伸时底部不会露出缝隙。
6. **背景遮罩**：全视口压暗层（`data-slot="arc-bottom-sheet-backdrop"`），其不透明度随向下拖动距离连续变化。

省略 `Detents` 时，面板按内容固有高度自适应。传入 `Detents`（例如 `[0.45, 0.92]`）时，各比例会被限制在视口高度的 `0.15` 到 `0.95`（`15vh`–`95vh`）之间，可通过 `ActiveDetentIndex` / `DefaultDetentIndex` 控制当前停靠档位。

### 受控与非受控状态

可通过 `Open` 与 `OpenChanged` 实现受控显隐，或使用 `DefaultOpen` 开启非受控模式；同理，搭配 `ActiveDetentIndex` 与 `ActiveDetentIndexChanged` 可同步拖动或键盘切换后的档位索引。

### 拖动物理与关闭规则

- **向上橡皮筋超拉**：在最高档位（或无多档位时）继续向上拖动，会通过 `RubberBand.Apply` 提供最高 `120 px` 的阻尼拉伸。
- **速度投射吸附**：松手时通过 `MomentumProjector` 按 `200 ms` 时间窗口投射速度，并吸附至目标档位（轻扫速度阈值为 `320 px/s`）。
- **关闭判定**：单档位下拖动超过自身高度 `32%` 或向下轻扫速度超过 `320 px/s`、多档位下投影高度低于最低档位的 `55%` 或在最低档向下轻扫、点击遮罩、点击关闭按钮或按下 `Escape` 均会关闭面板。

### 最佳实践

- **把核心选项放在首屏可见区**：让用户无需展开即可理解面板用途并完成高频选择。
- **始终提供 `Title`**：屏幕阅读器会依据标题播报模态上下文。
- **保留显式关闭入口**：在拖动手柄之外，配合 `ShowCloseButton="true"` 或明确的操作按钮，方便键盘与触控板用户退出。
- **避免多层底部面板叠加**：同一时间只打开一个模态层，确保焦点管理与 `Escape` 返回路径清晰可预期。

### 设计令牌

组件及样式表引用的主题令牌包括：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## 动效

- 遵循 `ArcThemeManager.MotionLevel`：**Full** 使用 `ArcSpring.Smooth` 物理弹簧回弹位移与 `--ease-arc-settle` 档位过渡；**Reduced** 退化为无空间位移动作的短淡入淡出；**Off** 立即切换状态。
- 向下拖动期间，遮罩不透明度会按 `1.0 - dragY / sheetHeight` 实时线性淡出，并在取消拖动或回弹时平滑恢复。

## 无障碍与键盘

- 面板打开时将焦点移入并锁定在模态焦点作用域内，关闭后自动把焦点归还给 `Trigger` 元素。
- **ARIA 属性**：拖动手柄带有 `aria-label`（多档位时为 `"Resize or dismiss sheet"`，单档位时为 `"Dismiss sheet"`），可选关闭按钮带有 `aria-label="Close sheet"`，装饰性胶囊条与延伸裙边标记为 `aria-hidden="true"`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在面板内部的可交互控件间循环移动焦点。 |
| `ArrowUp` | 焦点位于手柄时，向上切换到更高的停靠档位（多档位模式）。 |
| `ArrowDown` | 焦点位于手柄时，向下切换到更低的停靠档位；若已在最低档位则关闭面板。 |
| `Home` | 焦点位于手柄时，直接跳转到最低档位（索引 `0`）。 |
| `End` | 焦点位于手柄时，直接跳转到最高档位。 |
| `Enter` / `Space` | 焦点位于手柄时，循环切换停靠档位；单档位模式下直接关闭面板。 |
| `Escape` | 关闭面板并将焦点归还给触发器。 |

## API 参考

`BottomSheet` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ActiveDetentIndex` | `int?` | `null` | 受控的当前停靠档位索引（对应 `Detents`）。 |
| `DefaultDetentIndex` | `int` | `0` | 非受控模式下的初始停靠档位索引。 |
| `DefaultOpen` | `bool` | `false` | 非受控模式下的初始打开状态。 |
| `Description` | `string?` | `null` | 渲染在标题下方的补充说明文案。 |
| `Detents` | `double[]?` | `null` | 可选的递增视口高度比例数组（如 `[0.45, 0.92]`）；省略时按内容高度自适应。 |
| `Open` | `bool?` | `null` | 受控的打开状态；搭配 `OpenChanged` 保持同步。 |
| `ShowCloseButton` | `bool` | `false` | 是否在页头右上角显示 `32 px` 圆形关闭按钮。 |
| `Title` | `string?` | `null` | 渲染在拖动手柄下方的无障碍标题。 |
| `Trigger` | `Node?` | `null` | 点击后打开底部面板的触发节点。 |
| `ActiveDetentIndexChanged` | `Action<int>?` | `null` | 通过拖动或键盘切换停靠档位时触发的回调。 |
| `OpenChanged` | `Action<bool>?` | `null` | 面板打开或关闭状态变化时触发的回调。 |
| `Children` | `NodeList?` | `null` | 可滚动的面板正文子节点。 |
| `Class` | `string?` | `null` | 合并到面板表面上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至内容根元素的其余未匹配属性。 |

## 相关组件

- [Dialog](/arc/dialog)：居中模态对话框，带遮罩背板、Arc 表面圆角与弹簧入场。
- [Drawer](/arc/drawer)：边缘停靠滑动抽屉，支持 Left、Right、Top 与 Bottom 四个方向。
- [Popover](/arc/popover)：锚定在触发元素旁的轻量浮层，支持碰撞翻转与方向性弹出动画。
- [Hover card](/arc/hover-card)：支持可配置打开/关闭延迟的悬停与聚焦预览卡片。
- [Hover card profile](/arc/hover-card-profile)：包含头像、角色徽章、简介、统计数据与关注按钮的用户资料卡。

## 源码

- `src/AwA.Arc.Primitives/Overlays/BottomSheet.cs`
- NuGet 包：`AwAUI.Arc`

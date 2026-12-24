---
title: "轨道菜单"
summary: "围绕圆形触发按钮沿圆弧扇形展开三到六个快捷操作的径向菜单。单手势按住、朝目标方向拖动并松手即可触发，轻点一下则可让圆弧保持展开供悬停点击。"
---

<Demo name="OrbitMenu" />

## 何时使用

`OrbitMenu` 将单个对象的三到六个一步式操作收纳在一枚 `56 px` 圆形触发按钮之后。按下按钮时，卫星操作图标沿弯曲圆弧（默认半径 `Radius = 104 px`、跨度 `SpreadDegrees = 150°`、朝向正上方 `DirectionDegrees = -90°`）旋出展开：拖动指针离开中心超过 `34 px` 后即可按角度对准最近扇区内的操作并在松手时直接触发；短按轻点则会让圆弧保持展开，方便像常规菜单一样浏览点击。触发按钮与圆弧之间的磨砂胶囊实时播报当前瞄准的操作名称（拖离所有操作时显示 `CancelText`），触发后按钮三线图标变形为确认对勾并在胶囊内显示 `DoneText`。

- **单对象高频快捷动词**：为照片、便签、卡片或消息提供收藏、分享、复制链接、编辑、删除等操作。
- **触屏与单手势交互**：一次按住-拖动-松手即可直接完成，比先点开菜单再二次点击更迅速。
- **画布与悬浮操作入口**：周围留有空白空间的圆形操作触发按钮。

## 何时不用

- **操作数量多或名称需要提前阅读**：需要同时展示完整文字列表时，请使用 [Dropdown menu](/arc/dropdown-menu) 或 [Context menu](/arc/context-menu)。
- **需要持续保持激活态的工具或模式**：请使用 [Tool dock](/arc/tool-dock)。
- **需要输入文本或选择多个参数**：请使用可变形出内嵌表单的 [Action morph](/arc/action-morph)。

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

<OrbitMenu Label="笔记操作"
           DirectionDegrees="-90"
           SpreadDegrees="150"
           Radius="104"
           Actions="@(new OrbitMenuAction[]
           {
               new() { Id = "pin", Label = "置顶", DoneText = "已置顶", Glyph = ArcIcons.Pin },
               new() { Id = "send", Label = "发送", DoneText = "已发送", Glyph = ArcIcons.Send },
               new() { Id = "delete", Label = "删除", DoneText = "已删除", Glyph = ArcIcons.Trash2, Tone = OrbitMenuActionTone.Danger }
           })" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var orbit = new OrbitMenu
{
    Label = "照片操作",
    DirectionDegrees = -90.0,
    SpreadDegrees = 180.0,
    Radius = 104f,
    OnActionInvoked = (action, index) => Console.WriteLine($"已触发：{action.Label}（第 {index} 项）"),
    OnOpenChange = open => Console.WriteLine($"圆弧展开状态：{open}"),
};
```

### 方向角度瞄准、布局朝向与语义色调

- **方向瞄准与轻点**：指针拖动离开触发中心超过 `34 px` 后，即使尚未触及圆弧半径，也会锁定角度最接近的可用操作，将选择透镜滑至其下方并用四次方磁力牵引附近卫星向指针微倾；松手即触发该操作，而在中心附近、远超圆弧外或空隙处松手则会安全取消。快速轻点则保留圆弧展开状态。
- **圆弧角度与半径**：`DirectionDegrees` 从右侧顺时针计量圆弧朝向（`-90` 朝上、`0` 朝右、`90` 朝下、`180` 朝左）；`SpreadDegrees` 控制张角跨度（默认 `150`，设为 `360` 则均匀铺满整圈）；`Radius` 控制轨道半径（默认 `104 px`，限制 `[48, 220]`）。
- **危险色调与命令绑定**：将破坏性操作设为 `Tone = OrbitMenuActionTone.Danger` 可渲染危险色与危险色透镜，并支持 `Command` / `CommandParameter` 或 `OnActionInvoked` 回调，以及 `Open()`、`Close()`、`Toggle()` 与 `ExpireDone()` 命令式方法。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 展开时卫星操作按 `35 ms` 错峰沿弧线旋出，从 40% 缩放并清除发射模糊；收起时逆序快速收回，后方细弧轨道从中央向两端展开或回收。
- 选择透镜沿弧线在目标之间以弹簧滑动，邻近操作对鼠标/手写笔指针产生磁吸偏移，触发器三线图标在“省略号 ↔ 关闭（×）↔ 确认对勾（✓）”之间平滑变形，磨砂标签胶囊通过宽度弹簧与模糊切换更新文字——全部渲染在 `DrawingSurface` 上，每帧零 DOM 重建。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用旋转弹簧展开、磁吸牵引、透镜滑动、图标形变与胶囊模糊切换；**Reduced** 原地淡入淡出，禁用旋转与磁吸偏移；**Off** 立即显示或隐藏。

| 变化 | Full | Reduced | Off |
| --- | --- | --- | --- |
| 操作展开与收起 | 错峰弧线旋出、缩放与发射模糊弹簧 | 原地透明度淡入淡出 | 立即显示 / 隐藏 |
| 选择透镜 | 沿圆弧弹簧滑行 | 跳至目标并淡入 | 立即到位 |
| 邻近卫星操作 | 磁吸牵引偏移并放大（鼠标/手写笔） | 仅放大 | 仅放大 |
| 触发器图标 | 三线弹簧形变（`…` ↔ `×` ↔ `✓`） | 立即切换 | 立即切换 |
| 标签胶囊 | 宽度弹簧伸缩配合模糊切字 | 原地交叉淡化 | 立即显示 |

## 无障碍与键盘

- 触发按钮暴露来自 `Label` 的 `aria-label`、`aria-haspopup="menu"` 与 `aria-expanded`；展开的操作项渲染为以 `action.Label` 命名的 `role="menuitem"` 按钮，收起时从树中移除。
- 键盘聚焦任意操作项时，选择透镜与磨砂标签胶囊会同步锁定并播报该项名称。
- 当 `Announces="true"`（默认）时，触发操作后会将 `DoneText`（或 `Label`）写入礼貌型实时区域（`aria-live="polite"`）。

### 键盘交互

| 按键 | 作用 |
| --- | --- |
| 触发按钮上的 `Enter` / `Space` | 展开或收起圆弧；展开时焦点落在第一个可用操作上。 |
| 折叠状态下按方向键 | 展开圆弧并聚焦第一个操作（按 `ArrowUp` 时聚焦最后一个）。 |
| `ArrowRight` / `ArrowDown` | 移至下一个可用操作，到末尾时循环回第一项。 |
| `ArrowLeft` / `ArrowUp` | 移至上一个可用操作，到开头时循环回最后一项。 |
| `Home` / `End` | 跳到第一个或最后一个可用操作。 |
| 操作项上的 `Enter` / `Space` | 触发当前聚焦操作，显示确认并将焦点返回触发按钮。 |
| `Escape` | 收起圆弧并将焦点返回触发按钮。 |
| `Tab` / `Shift+Tab` | 收起圆弧并将焦点移至下一个或上一个控件。 |

## 响应式表现

- `56 px` 触发按钮与 `46 px` 卫星操作按钮在桌面端和触屏设备上均保持舒适的触控热区。
- 触屏支持完整的按住-拖动-松手方向触发，仅省略鼠标/手写笔专属的磁吸微倾效果。由于圆弧绘制在 `56 × 56 px` 布局框外部且不会自动裁剪回视口，请将 `DirectionDegrees` 朝向屏幕内侧并预留至少 `Radius + 30 px` 的空间。

## API 参考

`OrbitMenu` 的公开属性、回调与方法：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Actions` | `IReadOnlyList<OrbitMenuAction>?` | `null` | 沿圆弧排列的卫星操作项；为 null 或空时渲染内置 5 项示例操作。 |
| `IsOpen` | `bool?` | `null` | 受控展开状态；留空 `null` 表示非受控模式。 |
| `DefaultOpen` | `bool` | `false` | 非受控模式下初始是否展开。 |
| `Radius` | `float` | `104` | 触发器中心到各操作静止中心点的轨道半径逻辑像素（限制 `[48, 220]`）。 |
| `SpreadDegrees` | `double` | `150` | 圆弧张角跨度（度）；设为 `360` 时均匀分布在整圆周上。 |
| `DirectionDegrees` | `double` | `-90` | 圆弧朝向角度，从右侧顺时针计量（`-90` 为正上方）。 |
| `Label` | `string` | `"Actions"` | 触发按钮与菜单的无障碍名称；展开且无瞄准目标时也显示在胶囊中。 |
| `CancelText` | `string` | `"Release to cancel"` | 拖动脱离所有操作扇区时胶囊中显示的取消提示文本。 |
| `IsDisabled` | `bool` | `false` | 禁用触发器（透明度降至 `0.45`）并关闭任何已展开的圆弧。 |
| `Announces` | `bool` | `true` | 是否通过礼貌型实时区域播报操作完成确认。 |
| `CloseOnOutsideClick` | `bool` | `true` | 点击圆弧外部时是否自动收起菜单。 |
| `OnActionInvoked` | `Action<OrbitMenuAction, int>?` | `null` | 通过拖拽松手、点击或键盘触发操作时调用。 |
| `OnOpenChange` | `Action<bool>?` | `null` | 圆弧展开或收起时调用。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到渲染根元素的未匹配特性集合。 |

## 配套类型

### `OrbitMenuAction`（class）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `""` | 操作项的稳定应用标识符。 |
| `Label` | `string` | `""` | 瞄准时显示在磨砂胶囊中的名称及无障碍 `aria-label`。 |
| `DoneText` | `string?` | `null` | 触发后在胶囊与无障碍播报中显示的完成文案（为空时回退至 `Label`）。 |
| `Glyph` | `SvgDocument?` | `null` | 绘制在 46 px 卫星圆形按钮内的矢量图标。 |
| `Tone` | `OrbitMenuActionTone` | `OrbitMenuActionTone.Neutral` | 语义色调（`Neutral` 常规中性或 `Danger` 危险操作）。 |
| `IsEnabled` | `bool` | `true` | 控制该操作是否允许被瞄准和触发。 |
| `IsVisible` | `bool` | `true` | 控制该操作是否在圆弧中显示。 |
| `Command` | `ICommand?` | `null` | 操作触发时可选执行的 `ICommand`。 |
| `CommandParameter` | `object?` | `null` | 传递给 `Command.CanExecute` 与 `Command.Execute` 的参数。 |
| `Tag` | `object?` | `null` | 附加在操作项上的自定义业务载荷。 |

### `OrbitMenuActionTone`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Neutral` | `0` | 前景中性墨色与反色选择透镜。 |
| `Danger` | `1` | 用于删除等破坏性操作的危险语义填充与危险色透镜。 |

## 相关组件

- [Gooey menu](/arc/gooey-menu)：沿直线从触发按钮萌发液态元球气泡的菜单。
- [Action morph](/arc/action-morph)：可变形为菜单与内嵌输入表单的角落触发器。
- [Dropdown menu](/arc/dropdown-menu)：适合较多操作或需要直接阅读全称的下拉菜单。
- [Context menu](/arc/context-menu)：挂载在对象上的右键或长按上下文菜单。

## 源码

- `src/AwA.Arc.Special.Surfaces/DocksTabs/OrbitMenu.cs`
- NuGet 包：`AwAUI.Arc.Special`

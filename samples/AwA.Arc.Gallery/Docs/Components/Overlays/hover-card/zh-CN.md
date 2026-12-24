---
title: "悬停卡片"
summary: "由指针悬停或键盘聚焦触发的浮动预览卡片，支持可配置的打开与关闭延迟。"
---

<Demo name="Mention" />

## 何时使用

`HoverCard` 在指针悬停或键盘聚焦到行内提及、负责人徽章或记录链接时，于触发元素旁展示轻量级预览卡片，让用户在当前讨论串、表格或列表中直接查看上下文详情而无需跳转页面。

- **评论或事故复盘中的成员提及**：悬停 `@maya` 时立即预览她的角色、简介与所在时区，无需切换离开当前页面。
- **数据表格中的负责人预览**：在部署记录或工单列表的负责人单元格上展示工程师团队与在线状态。
- **链接与记录摘要**：鼠标悬停在拉取请求、订单或文档链接上时预览标题与摘要，点击仍用于正常跳转。
- **团队名录与评审人列表**：配合 [Hover card profile](/arc/hover-card-profile) 统一展示头像、角色徽章、简介与关键指标。

## 何时不用

- **图标按钮或截断文本的单行提示**：请使用 [Tooltip](/arc/tooltip)，以更轻量的高对比度气泡展示短文案。
- **需要点击触发并包含输入框或按钮的浮层**：请使用 [Popover](/arc/popover)，提供完整的点击交互与焦点管理。
- **当前登录用户的个人账户菜单**：请使用 [User menu](/arc/user-menu)。
- **需要用户明确确认的阻断式决策**：请使用 [Dialog](/arc/dialog)，因为悬停卡片会在指针离开或点击外部时自动关闭。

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

<HoverCard OpenDelayMs="200" CloseDelayMs="150">
    <HoverCardTrigger AsChild="true">
        <Button Variant="@ButtonVariant.Ghost">@@maya</Button>
    </HoverCardTrigger>
    <HoverCardContent class="w-80">
        <div class="flex items-start gap-3">
            <Avatar Name="Maya Chen" Status="@PresenceStatus.Online" />
            <div class="flex flex-col gap-1">
                <text class="text-sm font-semibold">Maya Chen</text>
                <text class="text-xs text-secondary">Product designer, Payments.</text>
            </div>
        </div>
    </HoverCardContent>
</HoverCard>
```

### C# 代码用法

```csharp
using AwA.Arc;

var card = new HoverCard
{
    OpenDelayMs = 200,
    CloseDelayMs = 150,
    Children =
    [
        new HoverCardTrigger
        {
            AsChild = true,
            Children = [new Button { Variant = ButtonVariant.Ghost, Children = ["@maya"] }],
        },
        new HoverCardContent
        {
            Side = Side.Bottom,
            Align = PopperAlign.Center,
            Class = "w-80",
            Children =
            [
                new HoverCardProfile
                {
                    Name = "Maya Chen",
                    Handle = "@maya",
                    RoleBadge = "Payments",
                    Presence = PresenceStatus.Online,
                    Bio = "负责结账与账单流程设计。",
                    Meta = "里斯本 · 当地时间 14:20",
                },
            ],
        },
    ],
};
```

### 结构与时序机制

1. **`HoverCard`**：根协调容器，配置 `OpenDelayMs`（默认 `250 ms`）、`CloseDelayMs`（默认 `150 ms`）以及 `Open` / `DefaultOpen` 状态。
2. **`HoverCardTrigger`**：触发锚点（设置 `aria-haspopup="dialog"`、`aria-expanded` 与 `aria-controls`）。非触屏指针悬停会在 `OpenDelayMs` 后打开卡片；来自键盘的聚焦（`FocusOrigin != Pointer`）则会立即打开。
3. **`HoverCardContent`**：浮动定位表面（默认 `w-72`、`rounded-panel`、`p-4`、`shadow-floating`），默认开启视口边缘碰撞翻转（`AvoidCollisions = true`）。指针离开触发器后在 `CloseDelayMs` 宽限期内移入卡片表面，会取消关闭计时器使卡片保持打开。

### 最佳实践

- **保持预览内容轻量只读**：若需要在浮层内填写表单或提交多项操作，请改用 [Popover](/arc/popover)。
- **使用可聚焦的触发控件**：通过 `AsChild="true"` 包装 `Button` 或链接元素，确保键盘用户能够通过 `Tab` 到达。
- **合理设置 `OpenDelayMs`（推荐 200–300 ms）**：防止指针快速划过密集文本或表格时频繁闪烁弹出。
- **搭配 `HoverCardProfile`**：人员预览场景推荐直接嵌入 [Hover card profile](/arc/hover-card-profile) 以保持视觉一致。

### 设计令牌

组件及样式表引用的主题令牌包括：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 通过 AwAUI 的 `UIClock` 驱动悬停打开与关闭延迟，确保在桌面端、浏览器及无头测试中计时完全确定。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 播放 `animate-arc-popup-in` 与 `animate-arc-popup-out` 进出场动画；**Reduced** 退化为短时透明度淡入淡出；**Off** 立即完成切换。

## 无障碍与键盘

- `HoverCardTrigger` 自动维护 `aria-haspopup="dialog"`、`aria-expanded`、`aria-controls` 与 `data-state`；`HoverCardContent` 在关闭状态下标记 `aria-hidden="true"`。
- 通过 `Tab` 键盘聚焦触发器时会立即打开卡片，而鼠标点击引起的聚焦不会绕过悬停延迟逻辑。
- 当触发器仅包含图标或头像而无可见文本时，请通过 `Rest` 提供清晰的 `aria-label`。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` 移入触发器 | 通过键盘导航获得焦点时立即打开悬停卡片。 |
| `Tab` 移出触发器与卡片 | 当触发器和卡片均不再处于悬停或聚焦状态时关闭卡片。 |
| `Escape` | 通过 `DismissableLayer` 立即关闭当前打开的卡片。 |

## API 参考

### `HoverCard`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CloseDelayMs` | `int` | `150` | 指针离开后关闭前的宽限延迟（毫秒）。 |
| `DefaultOpen` | `bool` | `false` | 非受控模式下的初始打开状态。 |
| `Open` | `bool?` | `null` | 受控打开状态；搭配 `OpenChanged` 保持同步。 |
| `OpenDelayMs` | `int` | `250` | 指针悬停后打开前的等待延迟（毫秒）。 |
| `OnOpenChange` | `Action<bool>?` | `null` | 打开状态变化时触发的回调。 |
| `OpenChanged` | `Action<bool>?` | `null` | 打开状态变化时触发的回调。 |
| `Children` | `NodeList?` | `null` | 子组件（`HoverCardTrigger`、`HoverCardContent`）。 |

### `HoverCardTrigger`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AsChild` | `bool` | `false` | 将触发属性与悬停/聚焦事件处理器直接合并到单个子元素上。 |
| `Class` | `string?` | `null` | 合并到触发元素上的额外 Tailwind/Arc 工具类。 |
| `Children` | `NodeList?` | `null` | 触发文本或被包装的子元素。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至触发元素的其余未匹配属性。 |

### `HoverCardContent`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Side` | `Side` | `Side.Bottom` | 相对触发器的首选弹出方向（`Top`、`Right`、`Bottom`、`Left`）。 |
| `SideOffset` | `float` | `6f` | 触发器与卡片表面之间的像素间距。 |
| `Align` | `PopperAlign` | `PopperAlign.Center` | 交叉轴对齐方式（`Start`、`Center`、`End`）。 |
| `AlignOffset` | `float` | `0f` | 沿触发器边缘的交叉轴像素偏移量。 |
| `AvoidCollisions` | `bool` | `true` | 接近视口边界时自动翻转或平移以避免裁切。 |
| `CollisionPadding` | `float` | `8f` | 碰撞检测时与视口边缘保持的最小安全边距（像素）。 |
| `Sticky` | `PopperSticky` | `PopperSticky.Partial` | 滚动时浮动卡片跟随触发器保持可见的策略。 |
| `HideWhenDetached` | `bool` | `false` | 锚点完全滚出可视区域时是否隐藏卡片。 |
| `ZOrder` | `int` | `0` | Portal 层级顺序覆盖值。 |
| `Class` | `string?` | `null` | 合并到卡片表面的额外 Tailwind/Arc 工具类（默认 `w-72`）。 |
| `Children` | `NodeList?` | `null` | 渲染在浮动卡片表面内的预览内容。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至卡片表面元素的其余未匹配属性。 |

## 相关组件

- [Hover card profile](/arc/hover-card-profile)：包含头像、角色徽章、简介、统计指标与关注切换按钮的用户资料卡片。
- [Popover](/arc/popover)：锚定在触发元素旁的轻量交互浮层，适合点击触发的小型表单。
- [Tooltip](/arc/tooltip)：用于图标或短文本的高对比度气泡提示。
- [Avatar](/arc/avatar)：带首字母回退与在线状态指示的头像控件。
- [User menu](/arc/user-menu)：当前登录用户的账户与会话操作菜单。

## 源码

- `src/AwA.Arc.Primitives/Overlays/HoverCard.cs`
- NuGet 包：`AwAUI.Arc`

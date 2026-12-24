---
title: "飞入购物车"
summary: "将商品图片快照沿抛物线飞入带弹性接住物理反馈的购物袋徽章，同时即时提交真实数量与无障碍播报。"
---

<Demo name="Shop grid" />

## 何时使用

`CartFly` 是一套协同工作的组件家族，由 `CartFly` 作用域根节点、`CartFlyCart` 购物袋目标和 `CartFlyButton` 加购触发器组成，为商品列表与商店网格提供直观的空间加购反馈。点击 `CartFlyButton` 时，真实购物车数量与 `CountChanged` 会立即更新；同时 `CartFly` 截取商品视觉区域快照，在单个不拦截指针的视口 `DrawingSurface` 浮层上沿三次贝塞尔曲线抛物入袋，并在飞行进度达到 `93%` 时触发购物袋的叠加弹簧接住动画与 `ArcRollingDigits` 滚动数字徽章。

- **电商商品网格与精选商店**：让用户在快速连点加购多件商品时看到缩略图飞入顶部固定购物袋，同时不阻塞后续点击或引起卡片抖动。
- **组合套装与多件加购行**：在 `CartFlyButton` 上设置 `Quantity="2"`（或更大数值），单次点击即可按整组数量累加，并在落地时同步滚动更新徽章计数。
- **可点击展开购物车抽屉的顶部入口**：为 `CartFlyCart` 传入 `OnClick`，即可将其渲染为可聚焦按钮，用于打开 [购物车抽屉](/arc/cart-drawer) 或行内购物袋摘要。
- **密集列表中的纯展示角标**：省略 `CartFlyCart.OnClick` 时渲染为 `role="img"` 容器，仍自动维护 `"Cart, {countLabel}"` 可访问名称与实时数字徽章。

## 何时不用

- **购物场景之外的普通异步提交**：请使用 [操作按钮](/arc/action-button)，它提供原地加载、完成对勾与错误反馈，无需空间飞入动画。
- **不需要购物袋目标的纯庆祝反馈**：请使用 [庆祝按钮](/arc/celebrate-button)。
- **收藏/取消收藏等可逆持久状态切换**：请使用 [状态切换按钮](/arc/action-swap)。
- **目标购物袋不可见或无需空间轨迹的简单加购**：虽然 `CartFly` 在源或目标离屏时会自动退化为即时更新，但在无购物袋 UI 的页面中直接使用 [按钮](/arc/button) 或 [操作按钮](/arc/action-button) 更简洁。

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

在每个商品卡片根节点标记 `data-cart-fly-item="true"`，并在图片容器上标记 `data-cart-fly-source="true"`，`CartFlyButton` 即可自动定位飞入快照源：

```xml
@using AwA.Arc

<CartFly Count="@_count.Value" CountChanged="c => _count.Value = c">
    <header class="flex items-center justify-between">
        <span>商店</span>
        <CartFlyCart LabelText="购物袋" OnClick="_ => OpenCartDrawer()" />
    </header>

    <div data-cart-fly-item="true" class="flex flex-col gap-3 rounded-panel border border-border p-3">
        <div data-cart-fly-source="true" class="aspect-[4/3] overflow-hidden rounded-[14px]">
            <img src="/images/linen-throw.jpg" alt="亚麻盖毯" />
        </div>
        <CartFlyButton Name="亚麻盖毯"
                       Label="加入购物袋"
                       AddedLabel="已加入"
                       Variant="CartFlyButtonVariant.Primary" />
    </div>
</CartFly>

@code {
    readonly State<int> _count = new(0);
    void OpenCartDrawer() { }
}
```

### 命令式 C# 用法

```csharp
var sourceRef = new Ref<Element>();

var cartFly = new CartFly
{
    DefaultCount = 0,
    CountChanged = total => SaveCartTotal(total),
    OnAdd = opts => AddOrderLine(opts.Name, opts.Quantity),
    Children =
    [
        new CartFlyCart { LabelText = "购物袋", OnClick = _ => OpenBag() },
        new Div
        {
            Attributes = { ["data-cart-fly-item"] = "true" },
            Children =
            [
                new Div { Ref = sourceRef, Attributes = { ["data-cart-fly-source"] = "true" } },
                new CartFlyButton
                {
                    Name = "粗陶醒酒器",
                    SourceRef = sourceRef,
                    Variant = CartFlyButtonVariant.Secondary,
                    Quantity = 1,
                },
            ],
        },
    ],
};
```

## 示例

### 密集网格与连续快速接住

紧凑列表中使用低干扰的 `CartFlyButtonVariant.Secondary` 按钮搭配纯图标购物袋（`role="img"`）。快速连点时连续的接住冲量会自然叠加而不会打断重置；当总数从 `9 → 10` 进位时，徽章通过 `ArcSpringWidth` 平滑拓宽以容纳 `ArcRollingDigits` 新增的十位数字。

<Demo name="Dense grid & rapid catch" />

### 减弱动效

当 `MotionLevelOverride`（或全局 `ArcThemeManager.MotionLevel`）设为 `ArcMotionLevel.Reduced` 时，不再发射飞行快照：计数立即更新，徽章淡入变化，购物袋保持静止，按钮通过柔和淡入切换确认文字。

<Demo name="Reduced motion" />

## 结构与状态

### 组件家族职责

1. **`CartFly`（上下文根与视口浮层）**：管理受控/非受控总数量（`Count` / `DefaultCount`），追踪在途数量以确保可见徽章与落地进度同步；点击瞬间立即更新隐藏的 `aria-live="polite"` 播报区，仅在存在飞行副本时挂载固定视口 `DrawingSurface` Portal。
2. **`CartFlyCart`（购物袋目标）**：渲染购物袋图标（默认 `ArcIcons.ShoppingBag`）、可选 `Label` / `LabelText` 与滚轮数字徽章（`ArcSpringWidth` 包裹 `ArcRollingDigits`）。提供 `OnClick` 时渲染为可交互 `<button type="button">`，否则渲染为 `role="img"` 容器。
3. **`CartFlyButton`（加购触发按钮）**：按 `SourceRef` → 最近 `[data-cart-fly-item]` 内的 `[data-cart-fly-source]` → 全局 `data-cart-fly-source="{SourceKey}"` → 按钮自身的优先级解析飞出源；利用重叠 CSS Grid 在 `Label` 与 `AddedLabel` 之间保持严格固定宽度，并在 `ConfirmForMs`（默认 `1600` ms）内展示自绘 `ArcStrokeDraw` 对勾。

### 变体与源定位

- **`CartFlyButtonVariant`**：`Primary`（高对比前景色填充）与 `Secondary`（带边框柔和表面，适合密集商品行）。
- **零位移确认与连击重置**：在 `AddedLabel` 展示期间再次点击 `CartFlyButton`，会递增内部确认代数，重新绘制对勾并刷新 `ConfirmForMs` 倒计时。
- **实例级动效覆写**：通过 `CartFly.MotionLevelOverride` 可单独指定 `Full`、`Reduced` 或 `Off`，而不影响全局主题设置。

### 设计令牌

本组件及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-md`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **抛物线轨迹与自动裁切**：商品快照离卡瞬间轻微上浮放大 `4.5%`，在飞行前段裁切为居中正方形小片（目标尺寸 `22px`），沿时长随距离自适应（`580ms`–`860ms`）的三次贝塞尔弧线从上方落入购物袋开口。
- **叠加接住冲量与源图回弹**：源商品图在发飞瞬间触发轻微物理回弹；每个副本飞至 `93%` 进度时向 `CartFlyCart` 注入垂直下沉、底部锚定挤压拉伸、交替摆动与徽章弹跳冲量，多次点击连续叠加而互不中断。
- **确定性帧循环**：所有飞行与弹簧物理均通过 `UIClock.ScheduleFrame` 驱动；在 `Reduced` / `Off` 模式或源/目标不在视口内时直接即时更新计数，跳过飞行阶段。

## 无障碍与键盘

- **`CartFly` 实时播报区**：按下瞬间立即更新 `sr-only` 的 `aria-live="polite"` + `aria-atomic="true"` 区域（通过 `Announce` 生成，默认 `"{name} added to cart. {countLabel} in cart."`），无需等待动画落地。
- **`CartFlyCart`**：将 `aria-label` 设为 `AriaLabel` 或 `"Cart, {countLabel}"`（`CountLabel` 默认生成 `"empty"`、`"1 item"`、`"{n} items"`）。可点击时为 `<button type="button">` 并带 `focus-visible:ring-2`，只读时为 `role="img"`。
- **`CartFlyButton`**：始终保持稳定的 `aria-label`（`"{Label}, {Name}"` 或 `Label`），并将视觉确认切换包裹在 `aria-hidden="true"` 内，避免屏幕阅读器在点击瞬间重复变更按钮名称。

## API 参考

### `CartFly`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Count` | `int?` | `null` | 受控的购物车商品总件数，需配合 `CountChanged` 使用。 |
| `DefaultCount` | `int` | `0` | 非受控模式下的初始商品件数。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 可选的实例级动效级别覆写（默认跟随 `ArcThemeManager.MotionLevel`）。 |
| `Announce` | `Func<string?, int, string>?` | `null` | 自定义 `aria-live="polite"` 无障碍播报文案生成器。 |
| `CountChanged` | `Action<int>?` | `null` | 点击加购瞬间立即触发，传入最新真实总件数（早于动画落地）。 |
| `CountLabel` | `Func<int, string>?` | `null` | 自定义口语化计数格式器（默认为 `"empty"`、`"1 item"`、`"{n} items"`）。 |
| `OnAdd` | `Action<CartFlyAddOptions>?` | `null` | 每次加购触发，传入商品名称、图片地址、源元素与数量。 |
| `Children` | `NodeList?` | `null` | 包含一个 `CartFlyCart` 与任意数量 `CartFlyButton` 的子节点树。 |
| `Class` | `string?` | `null` | 合并到可选外层包装 `div` 的额外 Tailwind/Arc 类名。 |
| `Style` | `string?` | `null` | 应用于外层包装 `div` 的内联 CSS 样式。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到外层包装 `div` 的未匹配属性（未传入包装属性时渲染为 Fragment）。 |

### `CartFlyCart`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | 自定义无障碍名称（默认生成 `"Cart, {countLabel}"`）。 |
| `Icon` | `SvgDocument?` | `null` | 以 `20px` 渲染的购物袋图标（默认 `ArcIcons.ShoppingBag`）。 |
| `Label` | `Node?` | `null` | 购物袋图标旁可选的自定义标签节点。 |
| `LabelText` | `string?` | `null` | 省略 `Label` 时图标旁显示的文本标签快捷属性。 |
| `OnClick` | `Action<PointerEvent>?` | `null` | 传入后渲染为可点击 `<button type="button">`；省略时渲染为 `role="img"`。 |
| `Ref` | `Ref<Element>?` | `null` | 暴露购物袋按钮或容器元素引用（如关闭抽屉后归还焦点）。 |
| `Class` | `string?` | `null` | 合并到购物袋根元素的额外 Tailwind/Arc 类名。 |
| `Style` | `string?` | `null` | 应用于购物袋根元素的内联 CSS 样式。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到购物袋根元素的未匹配属性字典。 |

### `CartFlyButton`

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AddedLabel` | `string` | `"Added"` | 点击后与自绘对勾一同显示的确认文案。 |
| `ConfirmForMs` | `int` | `1600` | `AddedLabel` 在恢复为 `Label` 前保持显示的毫秒数。 |
| `Disabled` | `bool` | `false` | 禁用指针与键盘触发（如商品售罄时）。 |
| `Image` | `string?` | `null` | 传递给 `OnAdd` 的可选图片 URL（默认回退读取源元素内的 `src` 属性）。 |
| `Label` | `string` | `"Add to cart"` | 空闲态按钮文案。 |
| `Name` | `string?` | `null` | 用于 `aria-label`（`"{Label}, {Name}"`）与实时播报的商品名称。 |
| `Quantity` | `int` | `1` | 每次点击加入的件数（至少为 `1`）。 |
| `SourceKey` | `string?` | `null` | 源元素位于 `[data-cart-fly-item]` 外部时用于匹配 `data-cart-fly-source="{SourceKey}"` 的键值。 |
| `SourceRef` | `Ref<Element>?` | `null` | 显式指定快照起飞的源元素引用。 |
| `Variant` | `CartFlyButtonVariant` | `CartFlyButtonVariant.Primary` | 按钮视觉样式（`Primary` 实心或 `Secondary` 描边）。 |
| `OnAdd` | `Action?` | `null` | 单按钮级别的即时回调，用于在按下时更新外部购物车明细行。 |
| `Class` | `string?` | `null` | 合并到按钮根元素的额外 Tailwind/Arc 类名。 |
| `Ref` | `Ref<Element>?` | `null` | 暴露按钮根元素的引用。 |
| `Style` | `string?` | `null` | 应用于按钮根元素的内联 CSS 样式。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到按钮根元素的未匹配属性字典。 |

## 配套类型

### `CartFlyButtonVariant`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Primary` | `0` | 高对比度前景色填充主按钮，适合主推商品卡片。 |
| `Secondary` | `1` | 带边框柔和表面按钮，适合密集商品网格与多行列表。 |

### `CartFlyAddOptions`（记录类型）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string?` | `—` | 来自 `CartFlyButton.Name` 的商品名称。 |
| `Image` | `string?` | `—` | 来自 `CartFlyButton.Image` 或源元素 `src` 的解析图片地址。 |
| `Source` | `Element?` | `—` | 被截取飞行快照的源 DOM 元素引用。 |
| `Quantity` | `int` | `1` | 本次点击加购的商品数量。 |

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用抛物线快照飞行、源图回弹与叠加接住弹簧物理。 |
| `Reduced` | `1` | 立即更新计数并播放轻量淡入淡出，跳过空中飞行。 |
| `Off` | `2` | 立即更新计数与标签，关闭所有动画。 |

## 相关组件

- [购物车抽屉](/arc/cart-drawer)：常由 `CartFlyCart.OnClick` 打开的侧滑购物袋抽屉。
- [按钮](/arc/button)：通用的主/次/幽灵/危险/文本按钮。
- [操作按钮](/arc/action-button)：带原地加载与完成对勾的状态化异步提交按钮。
- [状态切换按钮](/arc/action-swap)：适合收藏/已收藏等持久双态切换的变形胶囊。
- [庆祝按钮](/arc/celebrate-button)：带粒子迸发效果的轻量化反馈触发按钮。

## 源码

- `src/AwA.Arc.Primitives/Buttons/CartFly.cs`
- NuGet 包：`AwAUI.Arc`

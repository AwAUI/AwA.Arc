---
title: "全息收藏卡"
summary: "5:7 比例的 3D 透视全息收藏卡：随指针移动流转彩虹衍射箔、视差星尘闪粉与镜面高光，支持左右半区点按 180° 双面翻转。"
---

<Demo name="HoloCard" />

## 何时使用

`HoloCard` 将单张会员卡、大会胸卡或奖励凭证打造成页面上的 5:7 实体收藏品。指针经过时卡片朝指针产生 3D 透视倾斜，同时彩虹衍射箔（`ColorDodge`）、视差星尘闪粉（`Overlay`）、径向镜面高光（`Overlay`）、1 px 边缘亮线与反向偏移阴影随之实时流动。配置了 `Back` 卡面（或使用内置示例卡面）时，点击右半区卡片向右旋转 `+180°`，点击左半区向左转回 `−180°`，按 `Enter` 或 `Space` 亦可翻面。

- **会员通行证与等级权益**：在用户加入俱乐部或升级会员等级时颁发具有仪式感的实体感卡证。
- **活动胸卡与入场凭证**：正面呈现持卡人姓名与插画，背面展示日程、展区或校验码。
- **成就徽章与礼品卡揭晓**：引导收卡人翻转卡片查看背面兑换码或祝贺附言。

## 何时不用

- **列表或网格中大量平铺展示**：每张移动中的 `HoloCard` 都会实时重绘混合多层光效；同屏建议保留一至两张，大量内容卡片请使用 [Card](/arc/card)。
- **卡面内部需要放置可点击按钮或表单**：卡面在 3D 投影层中以 `pointer-events-none` 渲染，不接收内部控件输入；操作按钮请置于卡片外侧。
- **多张支付卡的层叠翻阅**：请使用 [Wallet stack](/arc/wallet-stack)。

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
@using AwAUI.UI

<HoloCard Width="290"
          Label="Mira Okafor, Lumen Society patron pass"
          MaxTilt="14"
          Intensity="1">
    <Front>
        <Div Class="flex h-full w-full flex-col justify-between bg-[#0D0D0D] p-5 text-white">
            <Text Class="text-xs uppercase tracking-widest opacity-70">Patron</Text>
            <Text Class="text-xl font-semibold">Mira Okafor</Text>
        </Div>
    </Front>
    <Back>
        <Div Class="flex h-full w-full flex-col justify-between bg-[#0D0D0D] p-5 text-white">
            <Text Class="text-lg font-semibold">Clear skies</Text>
            <Text Class="text-xs opacity-70">Telescope bay 4, Fridays at dusk</Text>
        </Div>
    </Back>
</HoloCard>
```

### C# 示例

```csharp
using AwA.Arc.Special;

var card = new HoloCard
{
    Width = 290.0,
    Label = "Mira Okafor, Lumen Society patron pass",
    IsFlipped = isBackShown.Value,
    FlippedChanged = args =>
    {
        isBackShown.Value = args.IsFlipped;
        log.Add($"Showing {(args.IsFlipped ? "Back" : "Front")} via {args.Side}");
    },
};
```

### 结构、仅倾斜徽章与受控翻面

- **结构分层**：包含反向偏移阴影（`arc-holo-card-shadow`）、正面容器（`arc-holo-card-front`）、可选背面容器（`arc-holo-card-back`），每面顶部覆盖由 `DrawingSurface` 实时绘制的彩虹箔、正面闪粉、径向高光与 1 px 边缘亮线，以及随卡片共同倾斜的键盘专用焦点环（`arc-holo-card-focus-ring`）。
- **仅倾斜模式**：传入 `Front` 而不设置 `Back`（或在默认双面卡上设置 `TiltOnly = true`）时，卡片变为不可翻转的纯展示徽章（`role="group"`，移出 Tab 顺序）。可通过 `MaxTilt`（`0..60`，默认 `14`）调节最大倾角，通过 `Intensity`（`0..1`）调节光效强度（浅色卡面建议设在 `0.5` 左右）。
- **受控与命令式翻面**：绑定 `IsFlipped`（平滑旋转 `+180°` 且不触发翻面回调）或调用 `Flip()` / `Flip(HoloCardFlipSide)`。旋转角度累计叠加（`0° -> 180° -> 360° -> 180°`），旋转中途再次触发会保留当前角速度转向新目标。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **实测拟合物理弹簧**：倾斜使用 `SpringSpec.FromPhysical(230, 31)` 紧跟指针，光斑与 `1.035×` 悬停抬升使用 `SpringSpec.FromPhysical(122, 20)` 略微滞后跟随；180° 翻面采用 `SpringSpec.FromPhysical(77, 15.8)`，并在转至半程时让彩虹箔色相扫过最多 90°。
- **触屏手势与零重建渲染**：触屏按下拖动时在指尖下倾斜但不触发悬停抬起，移动不超过 `10px` 的轻点按落点半区翻面；整个动效周期通过变换样式与 `DrawingSurface` 重绘驱动，零 DOM 重建。
- **动效等级**：遵循 `MotionLevel`、`ReducedMotion` 或 `ArcThemeManager.MotionLevel`。在 **Reduced** 模式下禁用倾斜、抬升与闪粉，翻面改为正反面 `240ms` 交叉淡入淡出；在 **Off** 模式下直接切换正反面。

## 无障碍与键盘

- 允许翻面（`CanFlip == true`）时卡片暴露 `role="button"`、`aria-roledescription="flip card"`（`RoleDescription`）、`aria-label`（`Label`）及实时更新的 `aria-pressed` 状态。
- 仅倾斜模式（`CanFlip == false`）下卡片暴露 `role="group"` 并退出键盘焦点顺序。2 px 键盘焦点环随卡片同步倾斜，仅在键盘聚焦时可见。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在 `CanFlip` 为 `true` 时聚焦全息卡。 |
| `Enter` / `Space` | 向右旋转 `+180°` 翻面并触发 `OnFlippedChanged` 与 `FlippedChanged`。 |

## API 参考

`HoloCard` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `BackDetail` | `string` | `"Telescope bay 4, Fridays at dusk"` | 省略 `Back` 时内置背面展示的详情说明文本。 |
| `BackTitle` | `string` | `"Clear skies"` | 省略 `Back` 时内置背面展示的主标题文本。 |
| `BadgeText` | `string` | `"Patron"` | 省略 `Front` 时内置正面展示的顶部徽标文本。 |
| `CornerRadius` | `double` | `22` | 卡片圆角半径（逻辑像素）。 |
| `FrontSubtitle` | `string` | `"Night observer"` | 省略 `Front` 时内置正面展示的副标题文本。 |
| `FrontTitle` | `string` | `"Mira Okafor"` | 省略 `Front` 时内置正面展示的持卡人主标题。 |
| `Intensity` | `double` | `1` | 彩虹箔、闪粉与镜面高光的综合光效强度（`0..1`；`0` 显示素面内容）。 |
| `IsFlipped` | `bool?` | `null` | 受控翻面状态；更新时会旋转 `+180°` 且不触发翻面回调。 |
| `Label` | `string` | `"Holographic member card"` | 卡片的无障碍名称。 |
| `MaxTilt` | `double` | `14` | 指针位于边缘时的最大 3D 倾斜角度（`0..60`；`0` 关闭倾斜）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 单实例动效等级覆盖（`Full`、`Reduced` 或 `Off`）。 |
| `ReducedMotion` | `bool?` | `null` | 便捷的减弱动效布尔覆盖属性。 |
| `RoleDescription` | `string` | `"flip card"` | 可翻面时暴露给辅助技术的 `aria-roledescription`。 |
| `SerialNumber` | `string` | `"Pass LX-0417-MO"` | 省略 `Front` 时内置正面展示的序列号文本。 |
| `TiltOnly` | `bool` | `false` | 即使使用内置双面卡时也禁用翻面，仅保留倾斜交互。 |
| `TiltX` | `double?` | `null` | 可选的受控 X 轴倾斜角覆盖（度）。 |
| `TiltY` | `double?` | `null` | 可选的受控 Y 轴倾斜角覆盖（度）。 |
| `Width` | `double?` | `null` | 显式卡片宽度（逻辑像素，保持 `5:7` 比例，默认 `300px`）。 |
| `Back` | `Node?` | `null` | 自定义背面内容节点；提供 `Front` 而省略 `Back` 时退化为仅倾斜模式。 |
| `Front` | `Node?` | `null` | 自定义正面内容节点，铺满整个 `5:7` 卡面并按 `CornerRadius` 裁剪。 |
| `FlippedChanged` | `Action<HoloCardFlippedEventArgs>?` | `null` | 用户或命令式翻面时触发，传入 `IsFlipped` 与触发方向 `HoloCardFlipSide`。 |
| `OnFlippedChanged` | `Action<bool>?` | `null` | 用户点击、按键或调用 `Flip()` 翻面时触发的简化回调。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |
| `CanFlip` | `bool` | `true` | 只读属性，指示当前卡片是否具备背面且允许翻面。 |
| `CurrentFade` | `double` | `0` | 只读属性，减弱动效模式下的交叉淡化进度（`0` 正面、`1` 背面）。 |
| `CurrentFlipAngle` | `double` | `0` | 只读属性，当前累计的翻面旋转角度（度）。 |
| `CurrentFlipTarget` | `double` | `0` | 只读属性，目标翻面角度（度）。 |
| `CurrentHover` | `double` | `0` | 只读属性，弹簧平滑后的悬停抬升进度（`0..1`）。 |
| `CurrentLightX` | `double` | `0.5` | 只读属性，弹簧平滑后的高光横向归一化坐标（`0..1`）。 |
| `CurrentLightY` | `double` | `0.5` | 只读属性，弹簧平滑后的高光纵向归一化坐标（`0..1`）。 |
| `CurrentTiltX` | `double` | `0` | 只读属性，当前实际 X 轴倾斜角（度）。 |
| `CurrentTiltY` | `double` | `0` | 只读属性，当前实际 Y 轴倾斜角（度）。 |
| `EffectiveIsFlipped` | `bool` | `false` | 只读属性，当前实际生效的翻面布尔状态。 |
| `IsFlipping` | `bool` | `false` | 只读属性，指示 3D 翻面弹簧是否仍在运行。 |

公开方法：`Flip()`、`Flip(HoloCardFlipSide side)`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用 3D 透视倾斜、彩虹箔/闪粉/高光追踪与 180° 翻面弹簧。 |
| `Reduced` | `1` | 减弱动效：关闭倾斜、抬起与闪粉，翻面改为 `240ms` 交叉淡入淡出。 |
| `Off` | `2` | 关闭全部动效，正反面立即切换。 |

### `HoloCardFlipSide`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Right` | `0` | 点击或轻点右半区向右旋转 `+180°`。 |
| `Left` | `1` | 点击或轻点左半区向左转回 `−180°`。 |
| `Keyboard` | `2` | 按下 `Enter` 或 `Space` 向右旋转 `+180°`。 |
| `Programmatic` | `3` | 通过 `Flip(HoloCardFlipSide)` 或代码调用触发翻面。 |

### `HoloCardFlippedEventArgs`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsFlipped` | `bool` | `—` | 当前是否由背面朝向观众。 |
| `Side` | `HoloCardFlipSide` | `—` | 本次触发翻面的交互来源或旋转方向。 |

## 相关组件

- [Card](/arc/card)：适合内容网格与列表展示的轻量卡片容器。
- [Wallet stack](/arc/wallet-stack)：多张真实材质支付卡的垂直叠放卡包。
- [Card mirror form](/arc/card-mirror-form)：与输入实时联动并在填写安全码时翻转的支付表单。
- [Card stack](/arc/card-stack)：支持手势拨动翻页的卡片堆叠容器。
- [Card to article](/arc/card-to-article)：可平滑生长展开为长文阅读面板的图文卡片。

## 源码

- `src/AwA.Arc.Special.Surfaces/Surfaces/HoloCard.cs`
- NuGet 包：`AwAUI.Arc.Special`

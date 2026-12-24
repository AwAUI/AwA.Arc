---
title: "实体质感卡包"
summary: "真实材质支付卡的垂直叠放卡包：悬停扇开倾斜、纵向拖拽顺滑翻卡，点选一张卡即可抬升展开并计数展示余额与近期交易明细。"
---

<Demo name="WalletStack" />

## 何时使用

`WalletStack` 以手机系统数字钱包的方式呈现一叠支付卡、通行卡或会员卡。每张卡片采用独特的物理质感材质（`Metal` 拉丝金属、`Black` 雕刻黑卡、带真实合成器背景模糊的 `Glass` 磨砂玻璃，或 `Color` 纯色渐变），包含 EMV 芯片、非接触标志、压印尾号、有效期与随指针移动的镜面高光。鼠标悬停时卡叠向上扇开并随指针倾斜；上下拖拽可带着 iOS 橡皮筋弹性翻卡；点选任意卡片会以 `88%` 比例升至顶部，其余卡片收入底部口袋，并在下方计数显示可用余额与错峰浮现的近期交易明细。

- **数字钱包与银行总览页**：以极高拟物还原度展示 2–5 张常用银行卡，并支持随时抽出一张核对余额与流水。
- **会员通行证与账户切换器**：让用户拨动挑选卡证，通过 `SelectedCard` / `SelectedCardId` 实时驱动当前激活账户。
- **单卡快速概览**：同屏只展开一张卡片的明细，避免多个并列表格带来的视觉拥挤。

## 何时不用

- **账户或卡片数量较多（超过 5–6 张）**：垂直口袋会遮住过深层级的卡片；请使用 [Data grid](/arc/data-grid) 或 [Table](/arc/table)。
- **非卡包隐喻的通用内容划卡**：若展示文章或推荐卡片而非支付卡，请使用 [Card stack](/arc/card-stack)。
- **需要并排对比多张卡余额**：卡包一次仅展开一张卡片，并行对比请使用 [Metric card](/arc/metric-card) 或 [Wallet card](/arc/wallet-card)。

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

<WalletStack Label="Mira’s wallet"
             Currency="USD"
             Cards="@_cards"
             SelectedCardId="@_selectedId"
             OnCardSelectionChanged="@HandleCardSelection" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var wallet = new WalletStack
{
    Label = "Mira’s wallet",
    Currency = "USD",
    Cards =
    [
        new WalletStackCard(
            Id: "current",
            Issuer: "Larkspur",
            Product: "Current account",
            LastFour: "5306",
            Holder: "Mira Castell",
            Expires: "08/29",
            Material: WalletStackMaterial.Metal,
            Balance: 2914.35m,
            BalanceLabel: "Available",
            Transactions:
            [
                new WalletStackTransaction("t1", "Pinecrest Power", "Electricity · This morning", -96.40m),
                new WalletStackTransaction("t2", "Harbor Roasters", "Coffee · Yesterday", -5.80m),
            ]),
    ],
    OnPositionChanged = (oldPos, newPos, card) => frontIndex.Value = newPos,
    OnSelectedCardChanged = card => openCard.Value = card,
};
```

### 材质、手势与本地化

- **四种表面材质（`WalletStackMaterial`）**：`Metal`（拉丝金属纹理与柔和高光）、`Black`（细腻颗粒与雕刻团花纹）、`Glass`（透出后方卡片并施加真实背景模糊与饱和度增强）及 `Color`（基于 `Tint` 的明暗渐变）。可通过 `Artwork` 铺设自定义底图，通过 `NetworkMark` 替换卡组织标志或设 `ShowNetwork = false` 隐藏。
- **交互手势与代码控制**：鼠标悬停扇开卡叠并倾斜最多 `5°`（`IsFanEnabled`、`IsTiltEnabled`）；垂直拖拽超过 `8px` 后 1:1 跟随指针并按 `0.2s` 速度预测吸附至邻近卡片；点击任意可见卡片即可展开，向下拉动已展开卡片即可放回。代码端支持 `Next()`、`Previous()`、`GoTo(index)`、`Open(card/index)`、`Close()`，或受控绑定 `Position`、`SelectedCard` 与 `SelectedCardId`。
- **货币与文案**：通过 `Currency`（ISO 4217 货币代码）、`Culture` 或 `CurrencySymbol` 格式化金额，并通过 `WalletStackLabels` 本地化全部文本与读屏模板。
- **等比例缩放**：默认最宽 `296px`（可用 `Width` 指定），卡号、芯片、标志与间距均按宽度等比缩放并保持标准 ID-1 卡面比例。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **统一平滑弹簧**：展开扇形、悬停抬升（`8px`）、指针倾斜、翻卡与展开收起均运行在 `ArcMotionPresets.Smooth`（视觉时长约 `0.4s`，无过冲）上，动画中途打断可无缝保留当前速度转向。
- **余额向上计数与交易错峰淡入**：打开卡片时卡面升至顶部并缩放到 `88%`，其余卡片滑入底部口袋；余额数值从零（或上一张卡金额）计数跳动至目标值，最新 3 条交易明细依次在 `80ms`、`136ms` 与 `192ms` 错峰浮现；右上角页码在 `6px` 纵向滚动中与 `"All cards"` 药丸按钮交叉切换。
- **动效等级**：遵循 `MotionLevel` 或 `ArcThemeManager.MotionLevel`。在 **Reduced** 模式下卡片保持平整不倾斜、余额直接显示最终金额、交易行原地淡入；在 **Off** 模式下所有切换瞬时到位。

## 无障碍与键盘

- 卡叠容器暴露 `role="group"`，以 `Label` 命名并绑定 `Labels.KeyboardHint` 作为键盘说明；仅当前最前或已展开卡片位于 `Tab` 顺序中，读屏标签包含发卡方、产品名、尾号后四位、位置序号与格式化余额（`aria-expanded`）。
- 展开卡片后激活明细 `region`（`Labels.ActivityName` 与 `Labels.TransactionsName`），并通过礼貌播报提示前移与打开卡片操作；键盘聚焦时在卡片外绘制 `2px` 同步倾斜的焦点环。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 聚焦最前方的卡片（展开状态下先聚焦 `"All cards"` 返回按钮，再聚焦展开的卡片）。 |
| `ArrowDown` / `ArrowRight` | 将下一张卡移至最前（若已有卡片展开，则直接切换展开下一张卡）。 |
| `ArrowUp` / `ArrowLeft` | 将上一张卡移至最前（若已有卡片展开，则直接切换展开上一张卡）。 |
| `Home` / `End` | 跳至卡叠的第一张或最后一张卡片。 |
| `Enter` / `Space` | 打开当前最前面的卡片，或将已展开的卡片放回卡叠。 |
| `Escape` | 将已展开的卡片放回卡叠，并将焦点保持在该卡片上。 |

## API 参考

`WalletStack` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Culture` | `CultureInfo?` | `null` | 用于格式化余额、交易金额及页码数字的区域文化（默认 `en-US`）。 |
| `Currency` | `string` | `"USD"` | 用于金额格式化的 ISO 4217 货币代码。 |
| `CurrencySymbol` | `string` | `"$"` | 当不修改默认 `Currency` 且设为非 `"$"` 值时生效的向后兼容货币符号覆盖。 |
| `IsFanEnabled` | `bool` | `true` | 鼠标悬停时是否扇开卡叠并抬起悬停卡片 `8px`。 |
| `IsTiltEnabled` | `bool` | `true` | 鼠标悬停时卡片是否随指针产生 3D 倾斜与高光移动。 |
| `Label` | `string` | `"Mira’s wallet"` | 显示在卡叠上方的标题及容器的无障碍名称。 |
| `Labels` | `WalletStackLabels?` | `null` | 可选的本地化文案覆盖（为 `null` 时从当前本地化目录解析默认英文/中文文案）。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 单实例动效等级覆盖（默认读取 `ArcThemeManager.MotionLevel`）。 |
| `Position` | `int?` | `null` | 初始或受控的当前最前方卡片索引。 |
| `SelectedCard` | `WalletStackCard?` | `null` | 初始或受控的当前已展开 `WalletStackCard` 实例。 |
| `SelectedCardId` | `string?` | `null` | 初始或受控的当前已展开卡片 `Id`。 |
| `Width` | `double?` | `null` | 显式卡包宽度（逻辑像素，默认自适应最大 `296px`）。 |
| `Cards` | `IReadOnlyList<WalletStackCard>?` | `null` | 按从前到后顺序排列的卡片集合（默认使用内置示例卡组）。 |
| `OnCardSelectionChanged` | `Action<WalletStackCard?, WalletStackCard?>?` | `null` | 选中展开卡片变更回调，传入 `(oldCard, newCard)`。 |
| `OnPositionChanged` | `Action<int, int, WalletStackCard?>?` | `null` | 最前方卡片索引变化时触发，传入 `(oldPosition, newPosition, frontCard)`。 |
| `OnSelectedCardChanged` | `Action<WalletStackCard?>?` | `null` | 卡片打开、切换或放回卡叠时触发（放回时传入 `null`）。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |
| `CurrentSelectedCard` | `WalletStackCard?` | `null` | 只读属性，当前已展开的 `WalletStackCard`，全部收起时为 `null`。 |
| `FrontIndex` | `int` | `0` | 只读属性，当前最前方或已展开卡片的索引。 |
| `IsOpen` | `bool` | `false` | 只读属性，指示当前是否有卡片处于升起展开状态。 |

公开方法：`Next()`、`Previous()`、`GoTo(int index)`、`Open(WalletStackCard card)`、`Open(int index)`、`Close()`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用平滑卡叠弹簧、悬停扇开倾斜高光、余额计数与交易错峰浮现。 |
| `Reduced` | `1` | 减弱动效：保持卡面平整无倾斜高光、余额直接落定且交易行原地淡入。 |
| `Off` | `2` | 关闭全部动效，翻卡与详情展开立即切换到位。 |

### `WalletStackMaterial`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Metal` | `0` | 拉丝金属质感，带径向车削纹理与柔和高光（默认值）。 |
| `Black` | `1` | 深色细颗粒质感卡面，饰有精细雕刻团花纹。 |
| `Glass` | `2` | 半透明磨砂玻璃材质，真实模糊透出后方重叠卡片。 |
| `Color` | `3` | 基于 `WalletStackCard.Tint` 明暗渐变的纯色卡面。 |

### `WalletStackCard`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于 `SelectedCardId` 与状态追踪的唯一稳定标识符。 |
| `Issuer` | `string` | `—` | 印在卡面及明细页眉的发卡机构名称。 |
| `Product` | `string` | `—` | 卡种等级或账户产品副标题。 |
| `LastFour` | `string` | `—` | 显示在掩码卡号末尾的四位尾号。 |
| `Holder` | `string` | `—` | 印在卡片左下方的持卡人姓名。 |
| `Expires` | `string?` | `null` | 可选的有效期字符串（如 `"08/29"`）。 |
| `Material` | `WalletStackMaterial` | `Metal` | 卡片表面物理材质（`Metal`、`Black`、`Glass` 或 `Color`）。 |
| `Balance` | `decimal` | `—` | 卡片展开后格式化并动态计数的可用余额数值。 |
| `BalanceLabel` | `string` | `—` | 与余额搭配显示的说明标签（如 `"Available"`）。 |
| `Transactions` | `IReadOnlyList<WalletStackTransaction>` | `[]` | 展开卡片下方展示的近期交易列表（最多渲染前 3 条）。 |
| `Tint` | `Color?` | `null` | 当 `Material` 为 `WalletStackMaterial.Color` 时使用的基础色调。 |
| `ShowNetwork` | `bool` | `true` | 是否在卡片右下角显示卡组织标志。 |
| `NetworkMark` | `SvgDocument?` | `null` | 替换内置双圆环卡组织标志的可选自定义 SVG 图形。 |
| `Artwork` | `Bitmap?` | `null` | 铺设在卡面材质之下的可选自定义背景位图。 |

### `WalletStackTransaction`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 交易流水的稳定唯一标识符。 |
| `Merchant` | `string` | `—` | 商户或收付款方名称。 |
| `Detail` | `string` | `—` | 交易分类与时间说明（如 `"Coffee · This morning"`）。 |
| `Amount` | `decimal` | `—` | 带符号交易金额（入账显示 `+` 号，支出显示标准负号 `−`）。 |
| `Icon` | `SvgDocument?` | `null` | 显示在交易行左侧圆形徽章内的可选矢量图标。 |
| `Avatar` | `Bitmap?` | `null` | 用于个人转账的可选头像位图。 |
| `AvatarInitials` | `string?` | `null` | 未提供图标或头像时展示在圆形徽章内的首字母缩写。 |

### `WalletStackLabels`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `CountBefore` | `Func<int, string>` | `—` | 标题栏计数器当前卡片序号前的文本前缀。 |
| `CountAfter` | `Func<int, string>` | `—` | 标题栏计数器当前序号后的文本后缀（如 `" of 4"`）。 |
| `AllCards` | `string` | `"All cards"` | 卡片展开时右上角用于返回卡叠的药丸按钮文本。 |
| `ValidThru` | `string` | `"Valid thru"` | 印在每张卡有效期数字上方的微标签。 |
| `NetworkName` | `string` | `—` | 内置卡组织图标旁展示的文字标识。 |
| `KeyboardHint` | `string` | `—` | 绑定为卡叠无障碍描述的键盘操作提示文案。 |
| `CardName` | `Func<WalletStackCard, int, int, string, string>` | `—` | 根据卡信息、1 基序号、总卡数与格式化余额生成卡片无障碍名称的委托。 |
| `FrontAnnouncement` | `Func<WalletStackCard, int, int, string>` | `—` | 翻动切换至前排新卡片时的实时播报模板。 |
| `OpenAnnouncement` | `Func<WalletStackCard, string>` | `—` | 某张卡片升起展开时的实时播报模板。 |
| `ActivityName` | `Func<WalletStackCard, string>` | `—` | 已展开卡片交易明细区域的无障碍区域名称模板。 |
| `TransactionsName` | `Func<WalletStackCard, string>` | `—` | 已展开卡片近期交易列表的无障碍列表名称模板。 |

## 相关组件

- [Wallet card](/arc/wallet-card)：含冻结开关与月度限额仪表盘的单张支付卡详情区块。
- [Holo card](/arc/holo-card)：5:7 彩虹全息收藏卡，支持指针倾斜与 180° 双面翻转。
- [Card mirror form](/arc/card-mirror-form)：与输入实时联动并在填写安全码时翻转的支付表单。
- [Card stack](/arc/card-stack)：适用于普通内容卡片滑动浏览的堆叠容器。
- [Data grid](/arc/data-grid)：需要在多列中横向对比大量账户时的数据表格。

## 源码

- `src/AwA.Arc.Special.Surfaces/Surfaces/WalletStack.cs`
- NuGet 包：`AwAUI.Arc.Special`

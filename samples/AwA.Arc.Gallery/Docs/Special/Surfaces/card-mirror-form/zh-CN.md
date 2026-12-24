---
title: "镜像银行卡表单"
summary: "实时映射到立体 ID-1 银行卡表面的支付表单：自动识别卡组织并擦拭切换材质、玻璃透镜跟随焦点滑移，输入安全码时优雅翻面。"
---

<Demo name="Test checkout" />

## 何时使用

`CardMirrorForm` 将经过完整校验的银行卡表单与基于保留式 `DrawingSurface` 绘制的 3D 透视 ID-1 卡片预览实时联动。每输入一位数字都会落入压印槽位并按卡组织自动分组（Visa、Mastercard、Discover 为 `4 4 4 4`，American Express 为 `4 6 5`）；识别卡组织后，新材质自徽标角落擦拭铺满卡面并弹出对应网络徽标；毛玻璃透镜随焦点在各字段间平滑滑移；聚焦安全码时卡片翻转至背面签名条（American Express 则保留正面并框选 4 位 CID）。

- **结账支付与订阅绑卡表单**：为输入卡号、姓名、有效期与安全码提供即时反馈，并内置 Luhn 校验与过期检测。
- **沙盒测试与产品演示**：通过 `TestCards` 提供一键逐字模拟输入，直观呈现各卡组织材质与动画效果。
- **降低安全码填写困惑**：直观引导用户区分常规背面 3 位 CVC 与 American Express 正面 4 位 CID。

## 何时不用

- **从已保存卡片中选择支付方式**：无需输入新卡号而只是翻选已有卡片时，请使用 [Wallet stack](/arc/wallet-stack) 或 [Wallet card](/arc/wallet-card)。
- **包含收货地址与订单明细的完整结账页**：请配合或使用 [Checkout summary](/arc/checkout-summary) 与 [Payment flow](/arc/payment-flow)。
- **普通单行文本录入**：常规表单输入请使用 [Input](/arc/input) 或 [Form field](/arc/form-field)。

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

<CardMirrorForm Title="Pay with card"
                Issuer="Fieldnote"
                SubmitLabel="Pay $48.00"
                OnBrandChange="@HandleBrandChanged"
                OnSubmit="@HandleSubmitAsync" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var form = new CardMirrorForm
{
    Title = "Pay with card",
    Issuer = "Northwind",
    SubmitLabel = "Pay $48.00",
    DefaultValues = new CardMirrorValues(Name: "Emma Collins"),
    TestCards =
    [
        new("Visa", "4242424242424242", "Emma Collins", "1234", "123"),
        new("Mastercard", "5555555555554444", "Alex Chen", "1134", "123"),
        new("Amex", "378282246310005", "Maya Patel", "1034", "1234"),
    ],
    OnBrandChange = brand => activeBrand.Value = brand,
    OnSubmit = async payload =>
    {
        await paymentsApi.ChargeAsync(payload.Number, payload.Month, payload.Year, payload.Cvc);
    },
};
```

### 结构与卡组织材质

1. **ID-1 立体卡舞台（`1.586:1` 比例）**：支持 `280px` 至 `440px` 宽度；容器宽度小于 `720px` 时卡面位于表单上方，达到 `720px` 及以上时与表单左右并排（卡区占 `52%`）。
2. **卡组织材质切换**：`Visa` 切换为墨蓝，`Mastercard` 为暖黑，`Amex` 为拉丝铂金，`Discover` 为纸白，未识别前缀（`Unknown`）为中性石墨灰。
3. **卡面直接点击与拖拽旋转**：点击卡面上印制的任一字段可直接聚焦对应 `<Input>`（`cc-number`、`cc-name`、`cc-exp`、`cc-csc`）；按住卡面拖拽可自由旋转并在松手时落回较近一面；开启 `MaskNumber` 时，卡号失焦后中间数字滚动收起为掩码圆点。
4. **校验与异步提交状态**：失焦或提交时自动校验 Luhn 校验和、持卡人非空、有效期未过期与 3/4 位安全码；`OnSubmit` 返回 `Task` 期间显示 `PendingLabel` 加载动画，成功后切换为 `SuccessLabel` 并播报，异常时在按钮下方显示 `role="alert"` 错误提示。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **数字落槽与焦点透镜**：输入的数字通过弹簧（`s_dropSpring`、`s_rollSpring`）落入或滚入卡面槽位，玻璃聚焦透镜（`ArcMotionPresets.Morph`）随输入框焦点平滑滑移框选对应区域。
- **材质擦拭与 3D 翻面**：识别新卡组织时从徽标角向外擦拭铺开材质并弹出徽标；聚焦安全码框时卡片平稳翻转 `180°`（`Amex` 则保持正面高亮 4 位 CID）。
- **动效等级**：遵循 `MotionLevelOverride` 或 `ArcThemeManager.MotionLevel`。在 **Reduced** 与 **Off** 模式下关闭指针倾斜与高光追踪，翻面、数字与透镜切换直接落定。

## 无障碍与键盘

- 根容器设置为 `role="form"` 并通过 `Title` 命名（空标题时命名为 `"Card details"`）；纯视觉镜像的 `DrawingSurface` 卡片标记为 `aria-hidden="true"`，确保读屏器聚焦真实表单控件。
- 各输入框配置标准 `autocomplete`（`cc-number`、`cc-name`、`cc-exp`、`cc-csc`）、`aria-invalid` 与 `aria-describedby` 错误关联，并通过 `aria-live="polite"` 状态区播报处理中与支付成功信息。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在卡号、持卡人姓名、有效期、安全码、测试卡胶囊与提交按钮之间移动焦点。 |
| `Enter` | 在任意输入框或提交按钮上触发校验并提交表单。 |
| `Backspace` / `Delete` | 智能越过自动插入的空格与斜杠删除数字，光标不会卡在分隔符上。 |

## API 参考

`CardMirrorForm` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | 焦点玻璃透镜色调覆盖（与卡面油墨混色，默认取主题 `--arc-accent`）。 |
| `DefaultValues` | `CardMirrorValues?` | `null` | 首次构建时填充的初始表单值（`Expiry` 支持 `MMYY` 或 `"MM / YY"`）。 |
| `Issuer` | `string` | `"Fieldnote"` | 印在卡片正面左上角与背面左下角的发卡方名称。 |
| `MaskNumber` | `bool` | `true` | 卡号输入框失焦后是否将卡面中间位数字滚动掩码为圆点。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例动效等级覆盖（默认读取 `ArcThemeManager.MotionLevel`）。 |
| `NamePlaceholder` | `string` | `"Your name"` | 未输入姓名时卡面上显示的默认占位名称。 |
| `PendingLabel` | `string` | `"Processing"` | `OnSubmit` 异步任务运行期间按钮文案及实时播报文本。 |
| `Speed` | `double` | `1` | 点击 `TestCards` 自动模拟输入时的打字速度倍率。 |
| `SubmitLabel` | `string` | `"Pay $48.00"` | 提交按钮文本（建议包含支付金额）。 |
| `SuccessLabel` | `string` | `"Paid"` | 支付成功完成时按钮文案及播报文本。 |
| `Tilt` | `bool` | `true` | 悬停时卡片是否随指针倾斜并移动镜面高光（减弱动效下自动禁用）。 |
| `Title` | `string` | `"Pay with card"` | 输入区上方标题；传入空字符串则隐藏标题并将表单命名为 `"Card details"`。 |
| `TestCards` | `IReadOnlyList<CardMirrorTestCard>?` | `null` | 显示在输入区下方的测试卡快捷药丸按钮集合。 |
| `OnBrandChange` | `Action<CardBrand>?` | `null` | 识别到的支付卡组织 `CardBrand` 发生变化时触发。 |
| `OnSubmit` | `Func<CardMirrorSubmit, Task?>?` | `null` | 表单校验通过后执行的提交处理函数；抛出异常将在按钮下方展示错误提示。 |
| `Class` | `string?` | `null` | 合并到根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |
| `Style` | `string?` | `null` | 附加到根元素的可选内联 CSS 样式。 |

静态辅助方法：`CardMirrorForm.DetectBrand(string digits)`、`CardMirrorForm.FormatCardNumber(string digits, CardBrand brand)`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整启用 3D 翻面、指针倾斜、材质擦拭、数字落槽与玻璃透镜弹簧动画。 |
| `Reduced` | `1` | 减弱动效：关闭指针倾斜与高光追踪，卡片状态平稳切换无弹跳。 |
| `Off` | `2` | 关闭全部动效，所有卡片状态立即切换到位。 |

### `CardBrand`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Unknown` | `0` | 未识别或不完整卡号前缀：中性石墨灰材质，按 4-4-4-4 分组。 |
| `Visa` | `1` | Visa 卡组织（`4...`）：墨蓝材质，4-4-4-4 分组，背面 3 位 CVC。 |
| `Mastercard` | `2` | Mastercard 卡组织（`51–55`、`2221–2720`）：暖黑材质，4-4-4-4 分组。 |
| `Amex` | `3` | American Express（`34`、`37`）：拉丝铂金材质，4-6-5 分组，正面 4 位 CID。 |
| `Discover` | `4` | Discover 卡组织（`6011`、`65`、`644–649`）：纸白材质，4-4-4-4 分组。 |

### `CardMirrorSubmit`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Number` | `string` | `—` | 去除空格后的纯数字卡号。 |
| `Name` | `string` | `—` | 去除首尾空白后的持卡人姓名。 |
| `Month` | `int` | `—` | 校验通过的有效期月份（`1..12`）。 |
| `Year` | `int` | `—` | 校验通过的四位年份（`2000 + YY`）。 |
| `Cvc` | `string` | `—` | 校验通过的 3 位或 4 位安全码。 |
| `Brand` | `CardBrand` | `—` | 自动识别出的支付卡组织枚举值。 |
| `Last4` | `string` | `—` | 提交卡号的末四位数字。 |

### `CardMirrorTestCard`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | 显示在表单下方的测试卡药丸按钮文本。 |
| `Number` | `string` | `—` | 将自动逐字填入卡号框的测试卡号（自动忽略空格）。 |
| `Name` | `string` | `""` | 卡号填完后自动输入的持卡人姓名。 |
| `Expiry` | `string` | `""` | 有效期文本（`MMYY` 或 `"MM / YY"`）。 |
| `Cvc` | `string` | `""` | 将填入安全码框的数字。 |

### `CardMirrorValues`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Number` | `string` | `""` | 初始卡号（忽略空格）。 |
| `Name` | `string` | `""` | 初始持卡人姓名。 |
| `Expiry` | `string` | `""` | 初始有效期（`MMYY` 或 `"MM / YY"`）。 |
| `Cvc` | `string` | `""` | 初始安全码数字。 |

## 相关组件

- [Holo card](/arc/holo-card)：5:7 彩虹全息收藏卡，支持指针倾斜与双面翻转。
- [Wallet stack](/arc/wallet-stack)：多张真实材质支付卡的垂直叠放卡包。
- [Wallet card](/arc/wallet-card)：单张支付卡面板，含冻结开关、限额仪表与近期交易。
- [Checkout summary](/arc/checkout-summary)：展示商品清单、税费与合计金额的结账摘要区块。
- [Payment flow](/arc/payment-flow)：多支付方式切换与结算确认流程区块。

## 源码

- `src/AwA.Arc.Special.Surfaces/Surfaces/CardMirrorForm.cs`
- NuGet 包：`AwAUI.Arc.Special`

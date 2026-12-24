---
title: "轻提示"
summary: "可独立使用的展示型与可关闭 Arc 轻提示通知卡片。"
---

<Demo name="Playground" />

## 何时使用

`Toast` 是独立于 `ToastStack` 之外的展示型与可关闭通知卡片，可直接嵌入页面布局、内联预览或自定义通知容器中使用。当你需要完全掌控卡片的放置位置、生命周期或受控显隐（`Open`），而无需挂载全局 `ToastStore` 队列时，可以直接使用 `Toast`。

- **页面内部掌控的表单保存确认**：在表单底部或卡片角落渲染单条确认卡片，并通过 `Open` 控制显隐。
- **通知样式预览与偏好设置演示**：在主题页或通知设置页中直观展示 `Default`、`Info`、`Success`、`Warning`、`Danger` 与 `Loading` 卡片样式。
- **自定义浮层或抽屉通知容器**：将 `Toast` 嵌入自定义容器，并绑定独立的 `ActionLabel` / `OnAction` 与 `OnDismiss` 回调。

## 何时不用

- **需要在应用任意位置入队的全局通知**：请使用 [轻提示堆叠](/arc/toast)（`ToastStack` + `ToastStore`），它内建 FIFO 堆叠、`UIClock` 自动关闭计时、悬停展开与滑动关闭。
- **嵌入文档流且需长期保留的问题提示**（如扣款失败或配额告警）：请使用 [警告提示](/arc/alert)。
- **必须阻断流程并等待用户确认的决策**：请使用 [对话框](/arc/dialog)。
- **页面顶部的版本发布或维护横幅**：请使用 [公告栏](/arc/announcement-bar)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<Toast Title="部署成功"
       Description="v2.4.0 已在 3 个边缘区域上线。"
       Tone="@ToastTone.Success"
       ActionLabel="查看日志"
       OnAction="OpenLogs"
       Dismissible="true"
       OnDismiss="HandleDismiss" />
```

### C# 组合用法

```csharp
new Toast
{
    Title = "部署成功",
    Description = "v2.4.0 已在 3 个边缘区域上线。",
    Tone = ToastTone.Success,
    ActionLabel = "查看日志",
    OnAction = () => OpenDeploymentLogs(),
    Dismissible = true,
    OnDismiss = () => status = "通知已关闭",
};
```

## 示例

### 全部五种语义色调

对比堆叠在通知列表中的 `Default`、`Info`、`Success`、`Warning` 与 `Danger` 卡片（同时支持 `ToastTone.Loading` 以显示旋转的 `ArcSpinner`）。

<Demo name="All five semantic tones" />

```xml
@using AwA.Arc

<div class="flex w-full max-w-[420px] flex-col gap-2.5">
    <Toast Title="草稿已保存" Description="已同步到本地存储。" Tone="@ToastTone.Default" />
    <Toast Title="发现新版本" Description="AwA.Arc 2.4.1 包含 12 项细节优化。" Tone="@ToastTone.Info" ActionLabel="更新日志" />
    <Toast Title="构建成功" Description="耗时 2.8 秒，0 警告，0 错误。" Tone="@ToastTone.Success" />
    <Toast Title="配额已用 85%" Description="建议在月底前考虑升级套餐。" Tone="@ToastTone.Warning" />
    <Toast Title="Webhook 投递失败" Description="目标端点返回 HTTP 503。" Tone="@ToastTone.Danger" ActionLabel="重试" />
</div>
```

## 结构与状态

1. **卡片表面**：最大宽度 `380px` 的 `rounded-panel` 容器（`border-border bg-surface-raised py-3 pr-3 pl-4 shadow-floating`），附带 `data-tone="<tone>"`。
2. **语义图标**：随 `Tone` 自动匹配的 `18px` Lucide 图标（`ToastTone.Loading` 时渲染旋转 `ArcSpinner`；`ToastTone.Default` 未传 `Icon` 时省略）。
3. **文案栈**：`Title`（`text-sm font-medium leading-snug text-foreground`）与可选 `Description`（`text-xs leading-relaxed text-secondary`）。
4. **行内操作按钮**（`ActionLabel` / `OnAction`）：位于文案下方的可选 `28px`（`h-7`）胶囊按钮（`data-slot="arc-toast-action"`）。
5. **关闭按钮**（`Dismissible` / `OnDismiss`）：默认 `true`，渲染 `28px`（`size-7`）关闭按钮（`aria-label="Dismiss notification"`，`data-slot="arc-toast-dismiss"`）。

### 交互状态与受控模式

- **非受控模式**：保持 `Open` 为 `null`，点击关闭按钮会通过内部状态隐藏卡片并触发 `OnDismiss`。
- **受控模式**：通过 `Open = true/false` 从外部控制显隐；点击关闭按钮仍会触发 `OnDismiss`，以便父组件将 `Open` 更新为 `false`。

### 文案规范与最佳实践

- `Title` 保持一眼可读的简短结果陈述（如“构建成功”“草稿已保存”），将明细与结果放进 `Description`（如“耗时 2.8 秒，0 警告，0 错误。”）。
- `ActionLabel` 使用一到两个动词（如“查看日志”“重试”“撤销”），开启 `Dismissible` 时避免再用“关闭”作为操作按钮文字。
- 独立 `Toast` 卡片本身不包含自动关闭计时器；如需定时消失或队列管理，请使用 [轻提示堆叠](/arc/toast)。

### 组合属性与设计令牌

所有 AwA.Arc 控件共享统一的 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到卡片根元素，`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`。

本组件引用的令牌：`--arc-accent`、`--arc-border`、`--arc-border-strong`、`--arc-danger`、`--arc-focus-ring`、`--arc-foreground`、`--arc-secondary`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`、`--arc-warning`。

## 动效

- 遵循 `ArcThemeManager.MotionLevel`：操作按钮与关闭按钮按下时带有轻盈的 `arc-press-96` 反馈，`ToastTone.Loading` 通过基于 AwAUI `UIClock` 的 `ArcSpinner` 顺滑旋转。

## 无障碍与键盘

- **ARIA 角色**：`ToastTone.Warning` 与 `ToastTone.Danger` 自动使用 `Role.Alert`，其余语气（`Default`、`Info`、`Success`、`Loading`）使用 `Role.Status`。
- **键盘交互**：`Tab` / `Shift+Tab` 可顺序聚焦可选的 `ActionLabel` 按钮与关闭按钮（`aria-label="Dismiss notification"`），按 `Enter` 或 `Space` 激活当前聚焦按钮。

## API 参考

`Toast` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string?` | `null` | 轻提示主标题文本。 |
| `Description` | `string?` | `null` | 标题下方的可选辅助消息文本。 |
| `Tone` | `ToastTone` | `ToastTone.Default` | 视觉语义色调（`Default`、`Info`、`Success`、`Warning`、`Danger` 或 `Loading`）。 |
| `Icon` | `SvgDocument?` | `null` | 用于覆盖当前语气默认图标的可选自定义 Lucide 图标。 |
| `ActionLabel` | `string?` | `null` | 渲染在文案下方的可选行内操作按钮文本。 |
| `OnAction` | `Action?` | `null` | 点击行内操作按钮时触发的回调。 |
| `Dismissible` | `bool` | `true` | 为 `true` 时在右上角渲染关闭按钮。 |
| `OnDismiss` | `Action?` | `null` | 用户点击关闭按钮时触发的回调。 |
| `Open` | `bool?` | `null` | 受控可见性覆盖；为 `null` 时使用内部关闭状态。 |
| `Class` | `string?` | `null` | 合并到卡片根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到卡片根元素的未匹配属性字典。 |

## 配套类型

### `ToastTone` (enum)

| 成员 | 数值 | 说明 |
| --- | --- | --- |
| `Default` | `0` | 无默认图标的中性卡片（`Role.Status`）。 |
| `Success` | `1` | 带 `text-success` 着色 `CircleCheck` 图标的成功卡片。 |
| `Warning` | `2` | 带 `text-warning` 着色 `TriangleAlert` 图标的警示卡片（`Role.Alert`）。 |
| `Danger` | `3` | 带 `text-danger` 着色 `CircleAlert` 图标的错误卡片（`Role.Alert`）。 |
| `Info` | `4` | 带 `text-accent` 着色 `Info` 图标的信息卡片。 |
| `Loading` | `5` | 渲染旋转 `ArcSpinner`（`LoaderCircle`）的进行中卡片。 |

## 相关组件

- [轻提示堆叠](/arc/toast)：带 `ToastStore`、`UIClock` 自动关闭与悬停展开的 FIFO 响应式通知队列。
- [警告提示](/arc/alert)：适用于页面内容流中持久提示的语义横幅。
- [公告栏](/arc/announcement-bar)：带徽标、行动链接与关闭按钮的顶部全局公告条。
- [Cookie 同意](/arc/cookie-consent)：支持全部接受、拒绝可选项及分项开关的隐私同意横幅。

## 源码

- `src/AwA.Arc.Primitives/Messages/Toast.cs`
- NuGet 包：`AwAUI.Arc`

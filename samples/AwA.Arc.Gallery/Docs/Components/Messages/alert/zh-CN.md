---
title: "警告提示"
summary: "支持 Neutral、Info、Success、Warning 与 Danger 五种语义色调的行内状态提示。"
---

<Demo name="Dismiss" />

## 何时使用

警告提示是嵌入页面或表单内容流中的持久通知，紧贴其所关联的内容展示，直到问题被解决或用户主动关闭。与自动定时消失的轻提示不同，警告提示确保关键错误、账单异常或配额提醒在用户处理期间始终保持可见。

- **账单与套餐异常**：在付款方式区域上方展示扣款失败或即将续费提示，说明需要采取的下一步操作。
- **配额与容量临界告警**：在“邀请成员”或“上传文件”按钮上方提醒席位或存储即将达到上限。
- **域名与集成校验状态**：在控制台配置页展示域名验证成功或连接检查失败的持久反馈。
- **可关闭的维护提示或指引**：在设置面板中使用 `Dismissible = true` 展示非阻塞性提示，读完后可手动收起。

## 何时不用

- **已完成操作的简短确认**（如“更改已保存”）：请使用会自动消失的 [轻提示堆叠](/arc/toast) 或 [轻提示](/arc/toast-card)。
- **必须由用户立即确认才能继续的决策**：请使用 [对话框](/arc/dialog)。
- **横跨全站顶部的版本发布或维护公告条**：请使用 [公告栏](/arc/announcement-bar)。
- **单个表单字段的输入校验错误**：请将错误信息直接绑定到 [字段](/arc/field) 或 [输入框](/arc/input)。
- **列表或页面完全无数据时的占位展示**：请使用 [空状态](/arc/empty-state)。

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

<Alert Tone="@AlertTone.Success"
       Title="域名已验证"
       Description="现在可以正常投递来自 acme.dev 的邮件。"
       Dismissible="true"
       OnDismiss="OnDismiss" />
```

### C# 组合用法

```csharp
new Alert
{
    Tone = AlertTone.Warning,
    Title = "存储空间即将达到上限",
    Description = "已使用 8.9 GB / 10 GB。请清理空间或升级套餐，以免上传暂停。",
    Dismissible = true,
    OnDismiss = () => SaveDismissedState(),
    Children =
    [
        new Button
        {
            Variant = ButtonVariant.Secondary,
            Size = ControlSize.Small,
            Children = [new Text("升级套餐")],
        },
    ],
};
```

## 示例

### 语义色调

五种语义色调（`Neutral`、`Info`、`Success`、`Warning`、`Danger`）会自动匹配对应的 Lucide 图标与语义着色，同时维持克制统一的表面容器外观。

<Demo name="Tones" />

```xml
@using AwA.Arc

<div class="flex w-full max-w-xl flex-col gap-3">
    <Alert Tone="@AlertTone.Neutral" Title="您的银行卡将于下月到期" Description="请更新付款方式以保持订阅有效。" />
    <Alert Tone="@AlertTone.Info" Title="键盘导航已启用" Description="使用 Tab、方向键与 Escape 在浮层间移动。" />
    <Alert Tone="@AlertTone.Success" Title="域名已验证" Description="现在可以正常投递来自 acme.dev 的邮件。" />
    <Alert Tone="@AlertTone.Warning" Title="存储空间即将达到上限" Description="请清理空间或升级套餐，以免上传暂停。" />
    <Alert Tone="@AlertTone.Danger" Title="付款失败" Description="无法扣款尾号为 4242 的银行卡。" />
</div>
```

## 结构与状态

1. **语气图标**：`18px` Lucide 图标（可通过 `Icon` 覆盖各色调默认图标），与标题首行对齐并按 `AlertTone` 着色（`text-secondary`、`text-accent`、`text-success`、`text-warning` 或 `text-danger`）。
2. **标题**（`Title`）：`font-medium leading-snug text-foreground` 标题文本，支持自然换行且不截断。
3. **描述**（`Description`）：位于 `Title` 下方的可选辅助说明（`text-xs text-secondary leading-relaxed`）。
4. **自定义主体**（`Children`）：渲染在 `Description` 下方的可选内容槽位，适合放置单个重试或跳转按钮。
5. **关闭按钮**（`Dismissible`）：设为 `true` 时在右上角渲染 `28px`（`size-7`）圆形关闭按钮（`aria-label="Dismiss alert"`），点击后隐藏提示并触发 `OnDismiss`。

### 文案规范与最佳实践

- 每种状态只保留**一条提示**，状态变化时原地更新其 `Tone`、`Title` 与 `Description`，避免堆叠多条重复提示。
- 仅在需要用户立即处理的故障场景使用 `AlertTone.Danger`，过度使用危险色会削弱紧迫感。
- 仅对非关键提示开启 `Dismissible = true`；未解决的扣款失败或安全阻断应保持展示直至问题修复。
- `Title` 使用简洁的陈述句（不加末尾句号），在 `Description` 中明确下一步可执行措施。

### 组合属性与设计令牌

所有 AwA.Arc 控件共享统一的 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根节点（附带 `data-tone="<tone>"`），`Rest` 透传未匹配属性，`Ref` 暴露已挂载的 `Element`，`Children` 接收 `NodeList`。

本组件引用的令牌：`--arc-accent`、`--arc-border`、`--arc-danger`、`--arc-foreground`、`--arc-secondary`、`--arc-success`、`--arc-surface`、`--arc-warning`。

## 动效

- 遵循 `ArcThemeManager.MotionLevel`：在色调切换时提供平滑颜色过渡（`transition-colors`），关闭图标按钮按下时呈现轻盈的 `arc-press-96` 按压反馈，同时避免引发布局跳动。

## 无障碍与键盘

- **ARIA 角色**：根节点以 `Role.Alert`（`role="alert"`）渲染，并通过 `data-tone` 标记当前 `AlertTone`。
- **键盘交互**：当 `Dismissible` 为 `true` 时，`Tab` 可聚焦关闭按钮（`aria-label="Dismiss alert"`），按 `Enter` 或 `Space` 隐藏提示并触发 `OnDismiss`。
- 切勿仅依赖图标颜色区分状态，务必在 `Title` 中清楚说明当前状态或所需操作。

## API 参考

`Alert` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Tone` | `AlertTone` | `AlertTone.Neutral` | 决定默认图标与语义着色的视觉语气。 |
| `Title` | `string?` | `null` | 显示在提示顶部的可选加粗标题。 |
| `Description` | `string?` | `null` | 显示在标题下方的可选辅助描述文本。 |
| `Icon` | `SvgDocument?` | `null` | 用于覆盖当前色调默认图标的可选自定义 Lucide 图标。 |
| `Dismissible` | `bool` | `false` | 为 `true` 时在右上角渲染可隐藏提示的关闭按钮。 |
| `OnDismiss` | `Action?` | `null` | 用户点击关闭按钮后触发的回调。 |
| `Children` | `NodeList?` | `null` | 渲染在 `Description` 下方的可选自定义主体内容（如操作按钮）。 |
| `Class` | `string?` | `null` | 合并到根容器的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `AlertTone` (enum)

| 成员 | 数值 | 说明 |
| --- | --- | --- |
| `Neutral` | `0` | 默认中性提示，使用信息图标与次要文字色（`text-secondary`）。 |
| `Info` | `1` | 信息提示，使用信息图标与强调色（`text-accent`）。 |
| `Success` | `2` | 成功确认提示，使用对勾图标与成功色（`text-success`）。 |
| `Warning` | `3` | 警示提示，使用三角警示图标与警告色（`text-warning`）。 |
| `Danger` | `4` | 危险错误提示，使用圆圈警示图标与危险色（`text-danger`）。 |

## 相关组件

- [轻提示堆叠](/arc/toast)：FIFO 响应式通知队列，支持自动倒计时关闭、语义色调与行内操作按钮。
- [轻提示](/arc/toast-card)：可独立使用的展示型与可关闭 Arc 轻提示卡片。
- [公告栏](/arc/announcement-bar)：带强调胶囊徽标、行动链接与关闭按钮的顶部发布横幅。
- [Cookie 同意](/arc/cookie-consent)：支持全部接受、拒绝可选项及分项开关的隐私同意横幅。

## 源码

- `src/AwA.Arc.Primitives/Messages/Alert.cs`
- NuGet 包：`AwAUI.Arc`

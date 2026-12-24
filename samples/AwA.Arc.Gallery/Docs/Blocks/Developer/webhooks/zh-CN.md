---
title: "Webhooks"
summary: "Webhook 控制台：查看每个端点的健康状态与送达率，在双树视图中检查请求负载与响应正文，原地重试失败投递，并添加带一次性签名密钥的新端点。"
---

<Demo name="Webhooks" />

## 何时使用

`Webhooks` 是开发者控制台中的出站 Webhook 管理与排障面板。它在一个视图内组合了端点健康选择器、按端点过滤的投递列表、基于 `JsonViewer` 的请求/响应负载检查器、失败投递的原地重试以及可生成一次性签名密钥的 **Add endpoint** 内联表单：

- **出站 Webhook 运维监控。** 直观查看各端点的健康状态（`Healthy` 与 `Degraded`）、送达率百分比（`99.4%`、`91.2%`）及订阅事件清单。
- **失败投递原地排障。** 选中失败投递（如 `502`、`500`）即可同时展开请求负载与响应正文，点击 **Retry** 即可立即重发并将其状态更新为 HTTP `200`。
- **安全创建新端点。** 点击 **Add endpoint** 展开内联 URL 输入框，提交后自动选中新端点并在提示条中仅展示一次 `whsec_arc_...` 签名密钥与 `CopyButton`。

## 何时不用

- **针对单个 URL 编辑原始 JSON 并发送测试事件。** 需要交互式挑选事件、编辑 JSON 负载并发送签名测试请求时，请使用 [Webhook 测试器](/arc/webhook-tester)。
- **检索成千上万条历史投递记录。** 投递列表不做虚拟化；长期历史归档请使用带分页筛选的 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。
- **管理常规 API 访问令牌。** 请使用 [API 密钥](/arc/api-keys)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与 App 区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在挂载 UIRoot 时：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc
@using AwA.Arc.Blocks

<div class="mx-auto max-w-5xl p-6">
    <Webhooks Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class WebhookConsolePage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new Webhooks
            {
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与工作流

- **页头栏**：显示 `Zap` 图标、`"Webhooks"` 标题、端点计数摘要（`2 endpoints · Signed with HMAC-SHA256`）及 **Add endpoint** / **Close** 切换按钮。
- **新增端点与密钥横幅**：展开 **Add endpoint** 后可输入 `Endpoint URL`（支持回车触发 `OnSubmit`，校验非空且以 `http://` 或 `https://` 开头，无效时设置 `Invalid = true` 并展示行内错误）并提交 **Create endpoint**；创建成功后上方出现绿色提示条，展示一次性 `whsec_arc_...` 签名密钥、`CopyButton` 以及点击后清除密钥的 **Done** 按钮。
- **端点选择网格**：双列展示 `WebhookEndpoint` 卡片，包含健康状态 `Badge`（`Healthy` / `Degraded`）、等宽送达率、回调 URL 与订阅事件列表。
- **投递列表与检查器**：采用 5 列响应式布局（`grid-cols-1 lg:grid-cols-5`），左侧 2 列展示所选端点的 `WebhookDelivery` 列表（每行将带 `aria-pressed` 的可选 `<button type="button">` 与失败项 **Retry** 按钮分离以避免按钮嵌套；点击重试会选中该投递并重新计算所属端点的 `DeliveryRatePct` 与 `Healthy` 健康状态），右侧 3 列以双 `JsonViewer` 分别展示 `Request payload` 与 `Response body`。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 端点与投递选中高亮、内联创建面板展开以及 `JsonViewer` 节点折叠均遵循 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 减弱空间移动，**Off** 立即生效。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 端点健康度与 HTTP 状态码同时展示清晰文本（`Healthy`、`Degraded`、`200`、`502`、`500`）与语义徽章样式，不单纯依赖颜色区分。
- 创建端点或重试投递成功后，会更新礼貌型 `BlockAnnouncer` 实时播报区域（`"Created webhook endpoint ..."`、`"Retried delivery succeeded with HTTP 200"`）。
- 键盘用户可通过 **Tab** 依次导航 **Add endpoint**、各端点卡片、带 `aria-pressed` 的投递选择按钮、同级 **Retry** 按钮及 `JsonViewer` 树节点，按 **Enter** 或 **Space** 激活。

## API 参考

`Webhooks` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 配套类型

### `Webhooks.WebhookEndpoint` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Webhook 端点的唯一标识符。 |
| `Url` | `string` | `—` | 接收带签名 Webhook 事件的目标 HTTPS 地址。 |
| `DeliveryRatePct` | `double` | `—` | 端点卡片上展示的成功送达率百分比。 |
| `Healthy` | `bool` | `—` | 控制端点状态徽章显示为 `Healthy` 还是 `Degraded`。 |
| `Events` | `string[]` | `—` | 显示在端点 URL 下方的已订阅事件列表。 |

### `Webhooks.WebhookDelivery` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 单次投递记录的唯一标识符。 |
| `EndpointId` | `string` | `—` | 所属 `WebhookEndpoint` 的标识符。 |
| `EventName` | `string` | `—` | 本次投递的事件类型名称（如 `invoice.paid`）。 |
| `StatusCode` | `int` | `—` | 目标端点返回的 HTTP 状态码（如 `200`、`502`、`500`）。 |
| `LatencyMs` | `int` | `—` | 往返投递耗时（毫秒）。 |
| `Timestamp` | `string` | `—` | 投递发生的相对时间文本。 |
| `RequestJson` | `string` | `—` | 在 Request payload `JsonViewer` 中渲染的请求 JSON 字符串。 |
| `ResponseJson` | `string` | `—` | 在 Response body `JsonViewer` 中渲染的响应 JSON 字符串。 |

## 相关组件

- [API keys](/arc/api-keys)：API 密钥管理：内联创建表单、一次性密钥展示、可展开用量详情及长按吊销。
- [Integrations](/arc/integrations)：可连接应用目录：搜索、分类筛选、连接状态与配置检查面板。
- [Import wizard](/arc/import-wizard)：四步 CSV 导入向导：文件预览、字段匹配、问题修复及分批导入汇总。
- [Env variables](/arc/env-variables)：跨环境环境变量矩阵：遮罩显隐、行内新增、`.env` 导入与重新部署横幅。
- [Code review](/arc/code-review)：单卡片代码评审：跟踪已查看状态的文件标签、内联行评论、折叠已解决讨论、应用建议及批准流。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Developer/Webhooks.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

---
title: "Webhook 测试器"
summary: "Webhook 交互测试台：选择事件类型、编辑 JSON 负载并发送带签名的测试事件，观察签名、发送与响应阶段，展开查看 JSON 响应并在最近列表中重试失败的投递。"
---

<Demo name="Webhook tester" />

## 何时使用

`WebhookTester` 是面向发出签名 Webhook 的产品的交互式端点测试界面。开发者选择事件类型、编辑 JSON 负载并发送签名测试事件，随后跟踪投递阶段（`Signed` -> `Sent` -> `Response`），在结构化树视图中检查响应正文，并对最近列表中的失败记录执行重试：

- **上线前回调处理器验证。** 帮助客户在开启生产流量前确认接收端点返回 `2xx` 状态码并正确校验 `X-Arc-Signature` HMAC-SHA256 请求头。
- **事件负载调试。** 切换 `Event type` 选择器（`invoice.paid`、`subscription.updated`、`deploy.succeeded`、`member.invited`）时，会自动更新可编辑的 JSON 模板。
- **重放失败的测试投递。** **Recent test deliveries** 中非 2xx 状态码的条目附带行内 **Retry** 按钮，可立即重发并记录新的 `200` 响应。

## 何时不用

- **管理多个端点、送达率与端点创建。** 多端点控制台请使用 [Webhooks](/arc/webhooks)，仅针对单个目标 URL 测试时再跳转到本区块。
- **只读展示单个 JSON 文档。** 若无需发送测试请求，直接使用 [JSON 查看器](/arc/json-viewer) 即可。
- **分页查询海量历史投递日志。** 本测试器仅保留最近几条测试投递记录；完整日志检索请使用 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。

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
    <WebhookTester EndpointUrl="https://api.acme.dev/webhooks/billing"
                   Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class EndpointTestPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new WebhookTester
            {
                EndpointUrl = "https://api.acme.dev/webhooks/billing",
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与双栏布局

- **页头栏**：显示 `SendHorizontal` 图标、`"Webhook tester"` 标题、`"Target: " + EndpointUrl` 副标题及 `HMAC-SHA256` 徽章。
- **左侧请求栏**：包含 `Event type` `Select`、等宽字体的 `JSON payload` `Textarea`（`Rows = 6`，发送前通过 `JsonDocument.Parse` 校验空值与 JSON 语法，错误时设置 `Invalid = true` 并显示行内提示）、签名头预览（`X-Arc-Signature: t=17700192,v1=...`）以及 **Send signed test event** 主按钮（发送时计算 FNV-1a 签名摘要并在模拟响应中回传 `event`、UTF-8 `bytes` 与可选 `ack` 字段）。
- **右侧响应与历史栏**：依次展示三阶段投递 `Stepper`（`Signed`、`Sent`、`Response`）、展示当前选中记录的 **Response · {EventType}** 响应检查卡片（含耗时、签名摘要与 `JsonViewer`），以及支持点击切换选中（`<button type="button">` 且带 `aria-pressed`）的 **Recent test deliveries** 列表，同时展示 HTTP 状态码徽章（`200`、`500`）、毫秒耗时与失败项 **Retry** 按钮。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 步骤条状态推进、徽章切换及 `JsonViewer` 节点展开均遵循 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 减弱空间变化，**Off** 立即生效。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 投递结果同时展示具体 HTTP 状态码文本（`200`、`500`）与 `BadgeVariant.Success` / `BadgeVariant.Danger` 语义样式，不单纯依赖颜色。
- 发送或重试测试 Webhook 时，会更新礼貌型 `BlockAnnouncer` 实时区域（`"Test webhook returned HTTP 200"`）；当 JSON 负载无效时，也会播报对应的校验错误。
- 键盘用户可通过 **Tab** 依次移动至 `Event type` `Select`、`JSON payload` `Textarea`、**Send signed test event** 按钮、`JsonViewer` 节点、可点击的历史记录项（带 `aria-pressed`）及失败记录的 **Retry** 按钮。

## API 参考

`WebhookTester` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `EndpointUrl` | `string` | `"https://api.acme.dev/webhooks/arc"` | 在页头副标题中展示的目标 Webhook 端点 URL。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 相关组件

- [API keys](/arc/api-keys)：API 密钥管理：内联创建表单、一次性密钥展示、可展开用量详情及长按吊销。
- [Webhooks](/arc/webhooks)：Webhook 控制台：端点健康状态、投递负载检查、原地重试及签名密钥生成。
- [Integrations](/arc/integrations)：可连接应用目录：搜索、分类筛选、连接状态与配置检查面板。
- [Import wizard](/arc/import-wizard)：四步 CSV 导入向导：文件预览、字段匹配、问题修复及分批导入汇总。
- [Env variables](/arc/env-variables)：跨环境环境变量矩阵：遮罩显隐、行内新增、`.env` 导入与重新部署横幅。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Developer/WebhookTester.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

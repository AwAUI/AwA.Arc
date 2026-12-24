---
title: "API 密钥"
summary: "API 密钥管理面板：点击 Create key 展开内联表单，新密钥只展示一次，每一行可展开查看用量详情，长按即可吊销密钥。"
---

<Demo name="API keys" />

## 何时使用

`ApiKeys` 是 API 产品开发者设置中的密钥管理页面。顶部页头说明密钥用途并实时统计活跃令牌数量，每一行展示密钥名称、权限范围徽章、前缀掩码与最近使用时间。创建与吊销均在原地完成，开发者无需离开当前列表：

- **创建密钥。** 点击 **Create key** 会在页头下方展开内联创建面板，提供密钥名称输入框与权限范围选择器（`Full access`、`Read-only`、`Deployments`）。提交后新密钥插入列表顶部，并在警告横幅中仅展示一次完整密钥与 `CopyButton`。
- **查看用量详情。** 点击行左侧的展开箭头，可在原地展开三项 KPI 指标：24 小时请求量、错误率百分比与创建日期。
- **安全吊销密钥。** 每行末尾配备 `HoldToConfirm` 吊销按钮，需要长按确认才能删除，避免误触，同时通过 `BlockAnnouncer` 播报结果。

## 何时不用

- **需要反复读取的秘密值。** `ApiKeys` 只在创建后展示一次完整密钥并在关闭横幅后清除。如果需要管理可切换环境、可按需显隐的配置项，请使用 [环境变量](/arc/env-variables)。
- **需要服务端分页与搜索的数百条密钥。** 列表行直接渲染而不做虚拟化；大规模令牌清单更适合使用 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。
- **只需一次性复制单个值。** 如果只需要行内复制已有令牌或标识，使用 [复制按钮](/arc/copy-button) 即可。
- **只读凭证列表。** 当用户无法在此创建或吊销令牌时，使用简单的 [卡片](/arc/card) 或 [表格](/arc/table) 更轻量。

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

<div class="mx-auto max-w-4xl p-6">
    <ApiKeys Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class DeveloperSettingsPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-4xl p-6",
        Children =
        [
            new ApiKeys
            {
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与交互流程

- **页头栏**：显示 `Key` 图标、`"API keys"` 标题、实时活跃令牌数量说明，以及 `"Create key"` / `"Close"` 切换按钮。
- **内联创建面板**：在页头下方展开，包含 `Key name` 输入框（`Input`）、`Scope` 下拉选择（`read-write` / `Full access`、`read-only` / `Read-only`、`deploy` / `Deployments`）、`Cancel` 按钮和 `Generate secret` 提交按钮。
- **一次性密钥横幅**：以警告色带呈现，包含 `TriangleAlert` 图标、等宽字体显示的完整密钥、`CopyButton`（`Copy secret` -> `Copied`），以及点击后清除状态中密钥的 `Dismiss` 按钮。
- **密钥行与详情**：每条 `ApiKeyEntry` 包含展开/收起按钮、密钥名称、权限范围 `Badge`、前缀掩码（如 `arc_live_94f2•••••••• · Last used 2m ago`）以及 `HoldToConfirm` 危险确认按钮（`Hold to revoke` -> `Revoking...` -> `Revoked`）。展开后显示 3 列 KPI 网格（`Requests (24h)`、`Error rate`、`Created`）。
- **空状态**：所有密钥均被吊销后，展示 `EmptyState` 提示并提供 `Create key` 按钮，可直接重新打开创建面板。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 吊销按钮复用 `HoldToConfirm` 的连续填充反馈，在按住期间清晰传达确认进度。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用标准交互过渡，**Reduced** 减弱空间位移同时保留清晰反馈，**Off** 立即应用状态变更。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 创建或吊销密钥时会更新礼貌型实时播报区域 `BlockAnnouncer`（`Created API key "..."`、`Revoked key "..."`），向读屏器反馈结果。
- 键盘用户可通过 **Tab** 依次聚焦 `Create key` 按钮、每行的展开按钮及 `HoldToConfirm` 按钮，按 **Enter** 或 **Space** 触发（在 `HoldToConfirm` 上长按 **Enter** 或 **Space** 完成吊销）。
- 若在同一页面嵌入多个 `ApiKeys` 区块，可通过 `Rest` 补充描述性的 `aria-label`。

## API 参考

`ApiKeys` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 配套类型

### `ApiKeys.ApiKeyEntry` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | API 密钥条目的唯一标识符。 |
| `Name` | `string` | `—` | 用于说明密钥用途的可读名称。 |
| `Prefix` | `string` | `—` | 与掩码后缀一同展示的公开密钥前缀。 |
| `Scope` | `string` | `—` | 在行内徽章中显示的权限范围标签。 |
| `LastUsed` | `string` | `—` | 最近一次签名请求的相对时间描述。 |
| `Requests24h` | `int` | `—` | 过去 24 小时内该密钥鉴权的请求总数。 |
| `ErrorRatePct` | `double` | `—` | 过去 24 小时内的请求错误率百分比。 |
| `CreatedAt` | `string` | `—` | 在展开的用量网格中显示的创建日期。 |

## 相关组件

- [Webhooks](/arc/webhooks)：Webhook 控制台：检查端点健康状态与投递记录、查看请求和响应负载、原地重试并创建带一次性签名密钥的端点。
- [Integrations](/arc/integrations)：可连接应用目录：支持搜索、分类计数筛选、状态切换及权限/同步频率配置面板。
- [Import wizard](/arc/import-wizard)：四步 CSV 导入向导：上传预览、列映射置信度、校验修复与分批导入汇总。
- [Env variables](/arc/env-variables)：跨环境环境变量矩阵：支持遮罩显隐、行内新增、`.env` 导入与重新部署横幅。
- [Code review](/arc/code-review)：单卡片代码评审：跟踪已查看状态的文件标签、内联行评论、折叠已解决讨论、应用建议及批准流。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Developer/ApiKeys.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

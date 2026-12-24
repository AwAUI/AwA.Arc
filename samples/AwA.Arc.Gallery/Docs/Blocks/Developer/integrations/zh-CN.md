---
title: "应用集成"
summary: "可连接的应用目录：支持实时搜索、带数量统计的分类筛选、状态动作胶囊（连接、已连接、重试），以及用于查看授权范围、调整同步频率和长按断开的配置检查面板。"
---

<Demo name="Integrations" />

## 何时使用

`Integrations` 是工作区设置中用于关联外部服务的应用目录。每个应用显示为一张卡片，包含图标、名称、分类标签、一行说明以及状态按钮（`Connect`、`Connected`、`Retry`），右侧配置检查面板可管理同步频率、已授予权限范围以及长按断开确认：

- **工作区扩展与插件目录。** 支持按分类胶囊（`All`、`Developer`、`Messaging`、`Billing`、`Productivity`、`Monitoring`、`Data`）实时统计并筛选，同时可通过页头 `SearchField` 按名称、分类或说明过滤。
- **单应用权限与同步频率检查。** 点击任意卡片即可在右侧（窄屏时在下方）展开详情面板，查看已授予的权限范围（如 `repo:status`、`pull_requests:read`、`invoices:read`）、连接健康状态并切换 `Sync frequency`。
- **防止误操作断开。** 已连接应用在检查面板底部提供 `HoldToConfirm`（`Hold to disconnect`）长按确认，避免误点中断线上同步。

## 何时不用

- **包含数百个应用的开放市场。** 卡片网格直接渲染而不做虚拟化；超大规模目录请使用支持分页的 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。
- **仅需连接单个服务。** 如果页面只集成一个外部服务，使用单独的 [卡片](/arc/card) 搭配 [开关](/arc/switch) 或 [按钮](/arc/button) 会更简洁。
- **需要多步骤表单的连接器配置。** 若集成需要填写密钥、回调地址及多字段映射，请使用 [连接器设置](/arc/connector-setup) 或 [设置页](/arc/settings-page)。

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
    <Integrations Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class WorkspaceIntegrationsPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-5xl p-6",
        Children =
        [
            new Integrations
            {
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与响应式布局

- **页头栏**：显示 `Layers3` 图标、`"Integrations"` 标题、实时已连接数量说明以及 `SearchField`（`Search apps...`）。
- **分类筛选栏**：渲染带计数的筛选胶囊（`All`、`Developer`、`Messaging`、`Billing`、`Productivity`、`Monitoring`、`Data`），各分类数量会随搜索关键词动态更新。
- **卡片网格与检查面板**：采用 5 列响应式分栏（`grid-cols-1 lg:grid-cols-5`），左侧 3 列展示双列应用卡片，右侧 2 列展示选中应用的配置面板。
- **检查面板**：显示选中 `IntegrationApp` 的状态 `Badge`（`Connected`、`Sync error` 或 `Not connected`）、说明文字、`Sync frequency` `Select`（`Real-time`、`Every 1m`、`Every 5m`、`Every 15m`、`Hourly`）、已授权权限徽章，以及 `Connect` / `Reconnect` 按钮或 `HoldToConfirm` 断开确认。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 分类胶囊选中态、`HoldToConfirm` 填充进度及检查面板切换均遵循 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 减弱空间移动，**Off** 立即生效。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 连接状态同时使用清晰的文本标签（`Connect`、`Connected`、`Retry`、`Sync error`）和语义样式，不单纯依赖颜色。
- 连接、断开或调整同步频率时，会更新礼貌型 `BlockAnnouncer` 实时播报区域（`Connected ...`、`Disconnected ...`、`... sync set to ...`）。
- 键盘用户可通过 **Tab** 依次移动至 `SearchField`、分类筛选胶囊、卡片操作按钮、检查面板中的 `Sync frequency` `Select` 与 `HoldToConfirm` 触发器，按 **Enter** 或 **Space** 激活。

## API 参考

`Integrations` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 配套类型

### `Integrations.IntegrationStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Disconnected` | `0` | 应用尚未关联，卡片显示 `Connect` 操作按钮。 |
| `Connected` | `1` | 应用已成功关联，检查面板提供 `Hold to disconnect`。 |
| `Error` | `2` | 应用同步出错，提供 `Retry` / `Reconnect` 重连操作。 |

### `Integrations.IntegrationApp` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 集成条目的唯一标识符。 |
| `Name` | `string` | `—` | 外部服务的展示名称。 |
| `Category` | `string` | `—` | 用于分类筛选与卡片元信息的类别名称。 |
| `Description` | `string` | `—` | 说明该集成同步或启用能力的单行摘要。 |
| `Status` | `IntegrationStatus` | `—` | 当前集成的连接状态。 |
| `SyncFrequency` | `string` | `—` | 当前选中的同步频率键（如 `Real-time`、`Every 15m`、`Hourly`）。 |
| `Permissions` | `string[]` | `—` | 检查面板中展示的已授予权限范围列表。 |
| `Icon` | `SvgDocument` | `—` | 在卡片图标框与检查面板页头显示的矢量图标。 |

## 相关组件

- [API keys](/arc/api-keys)：API 密钥管理：内联创建表单、一次性密钥展示、可展开用量详情及长按吊销。
- [Webhooks](/arc/webhooks)：Webhook 控制台：端点健康状态、投递负载检查、原地重试及签名密钥生成。
- [Import wizard](/arc/import-wizard)：四步 CSV 导入向导：文件预览、字段匹配、问题修复及分批导入汇总。
- [Env variables](/arc/env-variables)：跨环境环境变量矩阵：遮罩显隐、行内新增、`.env` 导入与重新部署横幅。
- [Code review](/arc/code-review)：单卡片代码评审：跟踪已查看状态的文件标签、内联行评论、折叠已解决讨论、应用建议及批准流。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Developer/Integrations.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

---
title: "环境变量"
summary: "项目环境变量矩阵：按环境提供开关列，支持敏感值遮罩与显隐、行内新增、.env 批量粘贴导入以及待生效重新部署横幅。"
---

<Demo name="Env variables" />

## 何时使用

`EnvVariables` 是团队管理项目运行时配置与敏感密钥的设置面板。每一行包含一个键值对以及对应各环境的 `Switch` 开关（`Dev`、`Staging`、`Prod`），敏感值默认以圆点遮罩直到主动展开，任何变更都会触发待生效提示并给出重新部署入口：

- **多环境项目配置。** 在同一张矩阵视图中统一管理 `DATABASE_URL`、`STRIPE_WEBHOOK_SECRET` 或公开 API 来源在开发、预发布和生产环境中的启用状态。
- **通过 `.env` 粘贴快速导入。** 点击 **Import .env** 展开多行输入框，粘贴 `KEY=VALUE` 格式文本即可批量追加环境变量。
- **上线前的变更追踪。** 切换环境开关、新增、删除或导入变量都会将面板标记为未同步状态，并在顶部展示警告横幅与 **Redeploy now** 按钮，同时通过 `BlockAnnouncer` 播报操作结果。

## 何时不用

- **直接编辑保留注释和行序的配置文件。** 需要按原始文件格式编辑时，请使用 [代码编辑器](/arc/code-editor) 或 [代码块](/arc/code-block)。
- **带用量统计的一次性签名令牌。** 仅在创建时展示一次且需长按吊销的密钥，请使用 [API 密钥](/arc/api-keys)。
- **成千上万条变量记录。** 矩阵行直接渲染开关而不做虚拟化；超大规模配置清单请改用带分页的 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。
- **与环境无关的通用设置。** 普通开关和选项表单请使用 [设置页](/arc/settings-page) 搭配 [开关](/arc/switch) 与 [选择器](/arc/select)。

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
    <EnvVariables Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class ProjectEnvPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-4xl p-6",
        Children =
        [
            new EnvVariables
            {
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与交互控件

- **页头栏**：显示 `Terminal` 图标、`"Environment variables"` 标题、跨环境已配置键数摘要，以及 **Import .env** / **Close .env import** 切换按钮。
- **待重新部署横幅**：当发生新增、删除、导入或环境开关变更时自动以警告底色呈现，提供 **Redeploy now** 按钮以清除待发布标记并更新状态提示。
- **`.env` 粘贴导入面板**：包含等宽字体多行文本框（`Paste .env lines (KEY=VALUE)`）和 **Import variables** 按钮，自动跳过空行与 `#` 注释行并去除行首 `export ` 前缀后解析 `KEY=VALUE`（若无有效行则保持面板打开、将文本框置为 `Invalid = true` 并显示行内错误提示）。
- **快速行内新增栏**：提供 `Key`（`NEW_API_KEY`）和 `Value` 输入框以及 **Add** 按钮，自动将键名规范化为大写。
- **变量矩阵行**：每条 `EnvEntry` 显示等宽键名、遮罩（`••••••••••••••••`）或明文值（敏感项配有 `Eye` / `EyeOff` 显隐按钮）、三个环境 `Switch`（`Dev`、`Staging`、`Prod`）以及删除按钮（`Trash2`）。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 环境开关切换、敏感值显隐与提示横幅的呈现均遵循 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 减弱空间移动，**Off** 立即应用状态。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 每个环境 `Switch` 均带有可见标签（`Dev`、`Staging`、`Prod`），确保读屏器能明确播报对应的目标环境。
- 新增、删除、导入变量或触发重新部署时，会更新礼貌型 `BlockAnnouncer` 实时区域（`Added ...`、`Removed ...`、`Imported ... variable(s) from .env`、`Triggered zero-downtime redeploy with updated env snapshot`）。
- 键盘用户可通过 **Tab** 依次移动至 **Import .env**、行内 `Key`/`Value` 输入框、显隐按钮、环境开关与删除按钮，按 **Space** 或 **Enter** 操作。
- 仅图标的显隐和删除按钮默认内置了语义化的 `aria-label`（`"Reveal {KEY}"` / `"Hide {KEY}"` 与 `"Delete {KEY}"`）。

## API 参考

`EnvVariables` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 配套类型

### `EnvVariables.EnvEntry` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 环境变量行的唯一标识符。 |
| `Key` | `string` | `—` | 以等宽字体显示的环境变量键名。 |
| `Value` | `string` | `—` | 明文显示时呈现的环境变量值。 |
| `Dev` | `bool` | `—` | 是否在 Development 环境中启用该变量。 |
| `Staging` | `bool` | `—` | 是否在 Staging 环境中启用该变量。 |
| `Prod` | `bool` | `—` | 是否在 Production 环境中启用该变量。 |
| `Secret` | `bool` | `true` | 控制默认值是否遮罩并显示显隐切换按钮。 |

## 相关组件

- [API keys](/arc/api-keys)：API 密钥管理：内联创建表单、一次性密钥展示、可展开用量详情及长按吊销。
- [Webhooks](/arc/webhooks)：Webhook 控制台：端点健康状态、投递负载检查、原地重试及签名密钥生成。
- [Integrations](/arc/integrations)：可连接应用目录：搜索、分类筛选、连接状态与配置检查面板。
- [Import wizard](/arc/import-wizard)：四步 CSV 导入向导：文件预览、字段匹配、问题修复及分批导入汇总。
- [Code review](/arc/code-review)：单卡片代码评审：跟踪已查看状态的文件标签、内联行评论、折叠已解决讨论、应用建议及批准流。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Developer/EnvVariables.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

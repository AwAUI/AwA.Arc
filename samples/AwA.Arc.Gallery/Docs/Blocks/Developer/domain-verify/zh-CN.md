---
title: "域名验证"
summary: "自定义域名配置卡片：用户输入域名并复制 DNS 记录，实时校验器逐条标记有效、缺失或配置错误并给出单行修复提示，全部通过后完成验证并签发 SSL 证书。"
---

<Demo name="Domain verify" />

## 何时使用

`DomainVerify` 是产品设置中的“自定义域名”配置卡片。用户输入域名后即可复制所需的 `TXT`、`CNAME` 和 `A` 记录，并逐步触发 DNS 检查直至启用 HTTPS：

- **自定义应用、文档站或店铺域名。** 引导用户在域名注册商处配置子域名或根域名记录（如 `docs.northstar.dev`），每条记录均附带一键复制按钮。
- **多状态 DNS 诊断。** 清晰区分 `Pending`、`Valid`、`Misconfigured` 和 `Missing` 状态；当 CNAME 指向旧目标或缺少根域名 A 记录时，直接在行内展示可执行的修复建议。
- **TLS 证书签发确认。** 所有记录验证通过后，页头状态徽章切换为 `Verified · SSL Issued`，并展示成功态 `Alert` 提示 Let's Encrypt 自动续期已生效。

## 何时不用

- **搜索或购买新域名。** 请使用 [搜索框](/arc/search-field) 搭配域名查询结果列表。
- **批量管理大量域名。** 多域名列表请使用 [表格](/arc/table) 或 [数据网格](/arc/data-grid)，点击单个域名后再打开本配置卡片。
- **只需一次性复制单个值。** 在值旁放置单个 [复制按钮](/arc/copy-button) 即可。
- **查看多解析节点传播延迟与解析链路。** 请使用 [DNS 解析](/arc/dns-resolution)。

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

<div class="mx-auto max-w-3xl p-6">
    <DomainVerify Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class CustomDomainPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-3xl p-6",
        Children =
        [
            new DomainVerify
            {
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与验证流程

- **页头栏**：显示 `Globe` 图标、`"Custom domain verification"` 标题、当前配置域名副标题，以及实时状态 `Badge`（`DNS Pending` 或 `Verified · SSL Issued`）。
- **域名输入栏**：提供 `Domain name` `Input`（支持回车触发 `OnSubmit`）、**Update domain** 按钮（校验非空、包含 `.` 且不含空格，无效时置 `Invalid = true` 并显示 `"Enter a valid domain name such as docs.yourdomain.com."`；通过后自动提取子域名前缀并重置记录集）以及 **Verify DNS records** / **Re-check DNS** 校验按钮（逐步推进校验，全部通过后继续点击会累加复检计数）。
- **DNS 记录行**：每条 `DnsRecord` 显示记录类型轮廓徽章（`TXT`、`CNAME`、`A`）、主机名、箭头分隔符、期望值、带圆点的状态徽章以及 `CopyButton`（`Copy` -> `Copied`）。处于 `Misconfigured` 或 `Missing` 状态时，会在记录下方显示警告色 `FixHint` 修复提示。
- **验证完成提示与播报**：当所有记录均为 `DnsRecordStatus.Valid` 时，下方展示成功态 `Alert` 确认 TLS 1.3 生效（再次点击 **Re-check DNS** 后会附加 `"Re-checked DNS (#N): all 3 records remain healthy."` 复检摘要），并通过礼貌型 `BlockAnnouncer` 播报 `"Domain verified and SSL certificate issued"` 或 `"Re-checked DNS (#N): all records valid"`。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 状态徽章、成功提示横幅及复制按钮的状态切换均遵循 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 减弱空间变化，**Off** 立即切换。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 每条记录状态均采用带文字标签的 `Badge`（`Pending`、`Valid`、`Missing`、`Misconfigured`）与图标/颜色组合，不单纯依赖颜色区分状态。
- 验证通过或点击 **Re-check DNS** 时会更新礼貌型 `BlockAnnouncer` 实时区域（`"Domain verified and SSL certificate issued"` 或 `"Re-checked DNS (#N): all records valid"`）；域名格式无效时输入框设置 `Invalid = true` 并展示行内错误提示。
- 键盘用户可通过 **Tab** 依次导航域名输入框、**Update domain**、**Verify DNS records** 以及每行的 `CopyButton`，按 **Enter** 或 **Space** 触发。

## API 参考

`DomainVerify` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 配套类型

### `DomainVerify.DnsRecordStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Pending` | `0` | 尚未执行 DNS 检查前的初始待验证状态。 |
| `Valid` | `1` | DNS 记录与期望的主机名和目标值完全匹配。 |
| `Missing` | `2` | 在权威解析器中未检测到预期的 DNS 记录。 |
| `Misconfigured` | `3` | 检测到冲突或过期的记录值，并展示 `FixHint` 修复提示。 |

### `DomainVerify.DnsRecord` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | DNS 记录行的唯一标识符。 |
| `Type` | `string` | `—` | DNS 记录类型标签（`TXT`、`CNAME` 或 `A`）。 |
| `Host` | `string` | `—` | 需要在域名注册商处配置的主机记录名。 |
| `ExpectedValue` | `string` | `—` | 需复制到 DNS 配置中的目标值或校验令牌。 |
| `Status` | `DnsRecordStatus` | `—` | 该记录当前的验证状态。 |
| `FixHint` | `string?` | `null` | 记录为 `Missing` 或 `Misconfigured` 时显示的单行修复建议。 |

## 相关组件

- [API keys](/arc/api-keys)：API 密钥管理：内联创建表单、一次性密钥展示、可展开用量详情及长按吊销。
- [Webhooks](/arc/webhooks)：Webhook 控制台：端点健康状态、投递负载检查、原地重试及签名密钥生成。
- [Integrations](/arc/integrations)：可连接应用目录：搜索、分类筛选、连接状态与配置检查面板。
- [Import wizard](/arc/import-wizard)：四步 CSV 导入向导：文件预览、字段匹配、问题修复及分批导入汇总。
- [Env variables](/arc/env-variables)：跨环境环境变量矩阵：遮罩显隐、行内新增、`.env` 导入与重新部署横幅。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Developer/DomainVerify.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

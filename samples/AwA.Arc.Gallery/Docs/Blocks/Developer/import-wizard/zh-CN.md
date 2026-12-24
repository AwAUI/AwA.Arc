---
title: "导入向导"
summary: "单张卡片内的四步 CSV 导入向导：拖放文件并预览，带匹配置信度的列字段映射，逐项或一键清理校验问题，最后执行分批导入并查看结果摘要。"
---

<Demo name="Import wizard" />

## 何时使用

`ImportWizard` 将电子表格导出数据的完整导入流程收拢在一张多步骤卡片中。用户选择 CSV、预览前几行、核对带置信度徽章的字段映射、清理格式问题并执行分批导入汇总：

- **导入联系人、客户或商品目录。** 将其他工具导出的 CSV 客户清单安全导入工作区。
- **自助式工作区初始化。** 引导新用户在配置权限或计费之前导入历史业务数据。
- **带预校验的后台批量录入。** 在正式提交前拦截并修复如 `alex@acme..dev`、`$290/mo` 等格式异常单元格。

## 何时不用

- **仅上传附件而不解析表格内容。** 如果文件只需作为附件保存，请使用 [文件上传](/arc/file-upload) 或 [文件拖放区](/arc/file-dropzone)。
- **无需校验与分批摘要的简单单步表单。** 可直接使用 [表单](/arc/form) 搭配 [选择器](/arc/select)。
- **与外部 SaaS 工具保持持续双向同步。** 定时或事件驱动的同步流请使用 [应用集成](/arc/integrations)。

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
    <ImportWizard Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class CustomerImportPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-4xl p-6",
        Children =
        [
            new ImportWizard
            {
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与四步流程

- **页头与步骤条**：展示 `FileSpreadsheet` 图标、`"CSV import wizard"` 标题、当前文件名、行数 `Badge` 以及四阶段 `Stepper`（`Upload`、`Map columns`、`Clean up`、`Import`），实时反映剩余待修复问题数。
- **第 1 步 — 上传与预览**：组合 `FileDropzone`（`Accept = ".csv"`、支持 `FilesChanged`）与 3 行预览 `Table`（`full_name`、`work_email`、`plan_tier`、`mrr_usd`）。点击浏览可切换示例文件（`customers_q3_export.csv` -> `workspace_contacts_2026.csv`）；清空已选文件后徽标显示 `"No file loaded"` 并禁用 **Continue** 按钮。
- **第 2 步 — 列映射**：为每个源列提供目标字段 `Select`（`Customer Name`、`Email Address`、`Subscription Plan`、`Monthly Spend (USD)`、`Skip column`）与置信度 `Badge`（`99% match`、`97% match`、`86% match`、`74% match`）；手动选定目标后置信度更新为 `100% match`。
- **第 3 步 — 数据清理**：列出每条异常单元格的行号、字段名、原值与建议值对比、错误原因、单行 **Apply fix** 按钮以及顶部 **Auto-fix all** 一键修复按钮。
- **第 4 步 — 分批导入与摘要**：进入时从第 1 批开始（`Importing batch 1 of 4...`），提供 **Run next batch (+30 rows)** 按钮推进至第 4 批完成；通过 `Progress` 追踪可导入行数（`120` 减去未修复问题数）、三项 KPI 统计卡片（`Imported`、`Cleaned cells`、`Skipped`）、完成态 `Alert`（存在未修复行时注明跳过的行数）以及页脚的 **Import another file** 重置操作。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 步骤条推进、进度条填充及校验行状态切换均遵循 `ArcThemeManager.MotionLevel`：**Full** 启用标准动效，**Reduced** 减弱位移，**Off** 立即跳转。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 置信度徽章将数值（如 `99% match`）与语义变体结合，异常单元格同时展示文字原因（如 `Double dot in domain`），不单纯依赖颜色表达状态。
- 键盘用户可通过 **Tab** 依次导航 `FileDropzone`、列映射 `Select`、**Apply fix** / **Auto-fix all** 以及页脚 **Back** / **Continue** / **Start import** / **Import another file** 按钮，按 **Enter** 或 **Space** 触发。

## API 参考

`ImportWizard` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 相关组件

- [API keys](/arc/api-keys)：API 密钥管理：内联创建表单、一次性密钥展示、可展开用量详情及长按吊销。
- [Webhooks](/arc/webhooks)：Webhook 控制台：端点健康状态、投递负载检查、原地重试及签名密钥生成。
- [Integrations](/arc/integrations)：可连接应用目录：搜索、分类筛选、连接状态与配置检查面板。
- [Env variables](/arc/env-variables)：跨环境环境变量矩阵：遮罩显隐、行内新增、`.env` 导入与重新部署横幅。
- [Code review](/arc/code-review)：单卡片代码评审：跟踪已查看状态的文件标签、内联行评论、折叠已解决讨论、应用建议及批准流。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Developer/ImportWizard.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

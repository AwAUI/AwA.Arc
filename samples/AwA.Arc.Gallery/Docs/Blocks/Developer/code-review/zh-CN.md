---
title: "代码评审"
summary: "单张卡片内的拉取请求评审：文件标签记录已查看状态，语法着色的差异任意行可评论，已解决的讨论折叠成一行，建议修改直接应用到差异，Approve PR 按钮切换为 Approved。"
---

<Demo name="Code review" />

## 何时使用

`CodeReview` 将完整的拉取请求评审流程放进一张自包含卡片中，适合开发者控制台与内部审阅工具：

- **拉取请求逐行评审。** 文件标签显示 `+新增` / `-删除` 行数并跟踪哪些文件已勾选 `Viewed`。点击任意差异行即可在该行下方打开内联评论输入框。
- **可解决的讨论与一键应用建议。** 未解决讨论展示 `Avatar` 头像、评审人姓名、行号标注及 **Resolve** 按钮（点击后折叠为单行摘要并提供 **Reopen**）。包含代码建议的讨论提供 **Apply suggestion** 按钮，可直接将建议代码应用到当前差异行。
- **卡片内批准流。** 页头按钮在 **Approve PR** 与 **Approved** 之间切换，并在批准时通过 `BlockAnnouncer` 进行无障碍播报。

## 何时不用

- **展示只读代码片段。** 无需行内评论或建议应用时，请使用 [代码块](/arc/code-block)。
- **无评审讨论的纯文本对比。** 需要双栏编辑或纯粹差异比对时，请使用 [差异编辑器](/arc/diff-editor)。
- **实时观察智能体写代码。** 呈现自主执行步骤时，请使用 [智能体运行](/arc/agent-run)。
- **不绑定代码行的常规多楼层讨论。** 独立评论流请使用 [评论串](/arc/comment-thread)。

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
    <CodeReview PullRequestTitle="PR #418 · Add 30s grace window for concurrent token refresh"
                Class="shadow-resting" />
</div>
```

### C# 用法

```csharp
using AwA.Arc.Blocks;
using AwAUI.UI;

public sealed partial class PullRequestReviewPage : Component
{
    protected override Node Build() => new Div
    {
        Class = "mx-auto max-w-4xl p-6",
        Children =
        [
            new CodeReview
            {
                PullRequestTitle = "PR #418 · Add 30s grace window for concurrent token refresh",
                Class = "shadow-resting",
            },
        ],
    };
}
```

### 结构与交互流程

- **页头栏**：显示 `GitCompareArrows` 图标、`PullRequestTitle`、实时已查看文件计数（`1 of 2 files viewed · Click any diff line to comment`），以及 **Approve PR** / **Approved** 切换按钮。
- **文件标签栏**：列出每个变更文件（如 `src/Auth/TokenStore.cs`、`tests/Auth/TokenStoreTests.cs`），附带已查看图标、增删行统计，以及与当前文件同步的 `Viewed` `Checkbox`。
- **差异行与内联评论框**：新增（`+`）与删除（`-`）行使用语义化的 `bg-success-subtle/35` 和 `bg-danger-subtle/35` 着色。点击任意行即可展开内联 `Input` 输入框与 `Comment` 提交按钮。
- **讨论串与代码建议**：每个展开的讨论包含评审人 `Avatar`、正文、可选的 `Suggested change` 面板（**Apply suggestion** -> **Applied to diff**）以及 **Resolve** / **Reopen** 折叠切换。

### 组合与外壳属性

所有 AwA.Arc 控件均支持 AwAUI 组合钩子：`Class` 将 Tailwind/Arc 工具类合并到根外壳，`Rest` 将未匹配属性透传至渲染后的根元素。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- 文件标签切换、批准状态变更与已解决讨论折叠均遵循 `ArcThemeManager.MotionLevel`：**Full** 启用平滑过渡，**Reduced** 减少空间变化，**Off** 立即切换。

## 无障碍与键盘

- 通过 OKLCH 主题令牌在浅色与深色外观下保持语义对比度，并展示清晰的键盘焦点环。
- 差异行在行号旁显式渲染 `+`、`-` 与空格前缀，不单纯依赖颜色传达增删状态。
- 批准拉取请求时会更新礼貌型实时播报区域 `BlockAnnouncer`（`"Pull request approved"`）。
- 键盘用户可通过 **Tab** 依次导航 **Approve PR** 按钮、文件标签、`Viewed` 复选框、各差异行按钮及讨论操作按钮，按 **Enter** 或 **Space** 激活。

## API 参考

`CodeReview` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `PullRequestTitle` | `string` | `"PR #418 · Add 30s grace window for concurrent token refresh"` | 在区块页头栏展示的拉取请求标题。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的附加 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获的未匹配属性，透传至渲染后的根元素。 |

## 相关组件

- [API keys](/arc/api-keys)：API 密钥管理：内联创建表单、一次性密钥展示、可展开用量详情及长按吊销。
- [Webhooks](/arc/webhooks)：Webhook 控制台：端点健康状态、投递负载检查、原地重试及签名密钥生成。
- [Integrations](/arc/integrations)：可连接应用目录：搜索、分类筛选、连接状态与配置检查面板。
- [Import wizard](/arc/import-wizard)：四步 CSV 导入向导：文件预览、字段匹配、问题修复及分批导入汇总。
- [Env variables](/arc/env-variables)：跨环境环境变量矩阵：遮罩显隐、行内新增、`.env` 导入与重新部署横幅。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Developer/CodeReview.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

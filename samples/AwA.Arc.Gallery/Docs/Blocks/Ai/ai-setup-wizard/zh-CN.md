---
title: "AI 设置向导"
summary: "为工作区开启 AI 的五步配置向导：依次完成服务商、模型与密钥配置，数据访问范围授权，隐私与合规规则设定，连接测试，以及最终上线概览与启用。"
---

<Demo name="AI setup wizard" />

## 何时使用

`AiSetupWizard` 通过内置 `Stepper` 引导工作区管理员分五步安全启用 AI 能力：选择服务商、默认模型与 API 密钥；勾选允许助手读取的数据范围；配置零留存与 PII 脱敏等隐私规则；执行预检连接测试；最后在汇总概览中确认并正式上线。

- **工作区首次启用 AI**：在向普通成员开放能力前，引导管理员依次完成凭证、数据边界与合规开关设定。
- **服务商切换或自带密钥（BYOK）配置**：在同一页集中选择服务商（`Anthropic`、`OpenAI`、`Google`）、默认模型与密钥凭证。
- **上线前合规复核**：在最终步通过 KPI 概览卡片汇总展示已启用范围数与隐私策略，点击 **Enable workspace AI** 正式生效。

## 何时不用

- **仅需单项开关或常规偏好设置**：请使用 [开关](/arc/switch) 或 [设置页](/arc/settings-page)。
- **仅需选择模型与推理强度**：请使用 [模型选择器](/arc/model-picker)。
- **通用非 AI 分步表单**：请使用 [分步表单](/arc/multi-step-form)。

## 用法

安装 `AwAUI.Arc.Blocks.Ai`，并在应用启动时注册 Arc 主题令牌与 AI 区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<div class="mx-auto max-w-3xl">
    <AiSetupWizard Class="shadow-raised" />
</div>
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var wizard = new AiSetupWizard
{
    Class = "max-w-3xl",
};

// 也可通过 AOT 安全的 BlockRegistry 创建：
var fromRegistry = BlockRegistry.Create("AiSetupWizard");
```

## 结构与状态

### 内置交互流程与状态

- **顶部栏**：显示设置图标、`"AI setup wizard"` 标题、副标题，以及实时显示 `"Step <N> of 5"` 或 `"Live"` 的状态徽标。
- **`Stepper` 步骤条**：包含 `Provider`、`Data access`、`Privacy`、`Test`、`Go live` 五个可点击步骤，并与底部的 **Back** / **Continue** 按钮保持同步。
- **第 1 步（服务商与凭证）**：以 `grid-cols-1 sm:grid-cols-2` 排布服务商与默认模型 `Select`（来源于 `AiModelCatalog.DefaultModels`），下方提供密码型 `Input` 密钥框。
- **第 2 步（数据访问范围）**：通过三个带说明文字的 `Switch` 行分别控制文档、工单与代码仓库读取权限。
- **第 3 步（隐私与治理规则）**：提供零数据留存推理、自动 PII 脱敏与不可变审计日志开关。
- **第 4 步（连接测试）**：展示当前服务商与模型摘要及 **Run connection test** 按钮，执行后切换为 **Re-run check** 并展示预检通过徽标。
- **第 5 步（概览与上线）**：以三张 `BlockParts.KpiTile` 总结模型、已启用范围数与隐私策略，点击 **Enable workspace AI** 后显示绿色上线确认横幅。

### 组合与外壳属性

`AiSetupWizard` 使用 `BlockParts.Shell("arc-block-ai-setup-wizard", Class, Rest, ...)` 包裹：`Class` 合并工具类至根容器，`Rest` 透传未匹配属性。

### 设计令牌

本区块及 `AwA.Arc.Blocks.Ai` 样式表引用的核心令牌：

`--arc-accent`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-secondary`

## 动效

- 外层卡片及内部 `Stepper`、`Switch`、`Select` 原语均遵循 `ArcThemeManager.MotionLevel`：**Full** 启用标准过渡，**Reduced** 退化为短淡入淡出并取消位移动画，**Off** 立即更新无动画。

## 无障碍与键盘

- **实时状态播报**：内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），播报连接测试通过（`"Connection test passed in 214ms."`）及上线启用结果（`"Workspace AI enabled and live."`）。
- **边界禁用态**：第 1 步自动禁用 **Back**，第 5 步自动禁用 **Continue**，防止越界跳转。
- **键盘导航**：`Tab` 依次遍历步骤条、当前步骤表单控件以及底部 **Back** / **Continue** 按钮。

## 响应式

- 第 1 步服务商与模型选择器在 `sm` 断点切换为双列网格（`grid-cols-1 sm:grid-cols-2`），第 5 步概览卡片在 `sm` 断点切换为三列（`grid-cols-1 sm:grid-cols-3`）。
- 顶部栏徽标与开关行采用 `flex-wrap` 与 `min-w-0`，在窄容器下不溢出。

## API 参考

`AiSetupWizard` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传至渲染后的根元素。 |

## 相关组件

- [模型选择器](/arc/model-picker)：仅需选择模型与推理强度时使用的紧凑控件。
- [步骤条](/arc/stepper)：向导顶部使用的横向步骤指示原语。
- [分步表单](/arc/multi-step-form)：用于非 AI 场景的通用多步表单模板。
- [设置页](/arc/settings-page)：适合常规工作区偏好的单页配置布局。
- [安全设置](/arc/security-settings)：专注工作区安全与合规项的设置界面。

## 源码

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiSetupWizard.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Ai`

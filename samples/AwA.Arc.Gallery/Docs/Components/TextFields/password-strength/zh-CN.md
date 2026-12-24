---
title: "密码强度 (PasswordStrength)"
summary: "四段式密码复杂度实时评估条，按长度、大小写、数字与符号给出 0–4 级语义色反馈与状态标签。"
---

<Demo name="Preview" />

## 何时使用

`PasswordStrength` 用于在用户创建新密码、修改密码或通过重置链接设置新口令时提供即时视觉反馈。将其紧邻放置在[密码框 (PasswordField)](/arc/password-field) 下方（或置于[表单字段 (FormField)](/arc/form-field) 内），即可通过 `EvaluateScore(string?)` 驱动四段动画胶囊条与语义状态标签（`Weak` / `Fair` / `Good` / `Strong`）。

- **注册与工作区引导**：在用户提交前直观提示密码强度变化，减少因复杂度不足导致的表单提交失败。
- **修改密码与重置流程**：随着用户输入满足长度、大小写混合、数字及符号等条件，实时展示从 `Weak` 到 `Strong` 的递进过程。
- **提交前客户端辅助校验**：在表单校验逻辑中直接调用纯静态方法 `PasswordStrength.EvaluateScore(password)` 判断是否达到最低强度要求（例如 `>= 3`）。

## 何时不用

- **登录已有账号**：请单独使用[密码框 (PasswordField)](/arc/password-field)。登录界面不应评估已有密码强度，否则既干扰用户，又可能向试探者暴露复杂度策略。
- **非密码类的通用进度展示**：文件上传、导出或存储配额请使用[进度条 (Progress)](/arc/progress)。
- **系统生成的 API 密钥或一次性令牌**：此类值不由用户编排，请使用只读[输入框 (Input)](/arc/input) 搭配[复制按钮 (CopyButton)](/arc/copy-button)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc

<div class="flex flex-col gap-2.5 max-w-sm">
    <PasswordField Value="@_password.Value"
                   ValueChanged="v => _password.Value = v"
                   Placeholder="请设置高强度密码" />
    <PasswordStrength Password="@_password.Value" ShowLabel="true" />
</div>

@code {
    readonly State<string> _password = new("Arc2026!");
}
```

### C# 代码用法

```csharp
using AwA.Arc;
using AwAUI.UI;

var pw = new State<string>("Arc2026!");

new Div
{
    Class = "flex flex-col gap-2.5 max-w-sm",
    Children =
    [
        new PasswordField
        {
            Value = pw.Value,
            ValueChanged = v => pw.Value = v,
            Placeholder = "请设置高强度密码",
        },
        new PasswordStrength
        {
            Password = pw.Value,
            ShowLabel = true,
        },
    ],
};
```

## 结构与状态

### 结构组成

1. **状态根容器**（`data-slot="arc-password-strength"`、`role="status"`）：包裹色条轨道与可选文字标签，并在属性中输出 `data-score="0"` 至 `"4"`。
2. **四段胶囊进度条**（`data-slot="arc-password-strength-bars"`、`aria-hidden="true"`）：四个等宽的 `h-1.5 rounded-pill bg-control-track` 轨道，当 `index < score` 时内部填充条平滑展开至 `w-full`。
3. **语义状态标签**（`data-slot="arc-password-strength-label"`）：当 `ShowLabel="true"` 且 `score > 0` 时在色条下方渲染与当前等级匹配的语义色文本。

### 评分规则（`EvaluateScore`）

`PasswordStrength.EvaluateScore(string? password)` 在客户端确定性地返回 `0..4` 分值：

| 分值 | 标签 | 色条与文字色调 | 判定条件与封顶规则 |
| --- | --- | --- | --- |
| `0` | *（隐藏）* | 仅显示底轨（`bg-control-track`） | `password` 为 `null` 或空字符串 `""`。 |
| `1` | `Weak` | 危险色（`bg-danger` / `text-danger`） | 非空密码满足 0 或 1 项条件（长度 `>= 8`、大小写混合、数字、符号）。 |
| `2` | `Fair` | 警告色（`bg-warning` / `text-warning`） | 满足 2 项条件，或长度 `< 6`（无论字符种类多少均封顶为 `2`）。 |
| `3` | `Good` | 成功色（`bg-success` / `text-success`） | 满足 3 项条件且长度 `>= 6`。 |
| `4` | `Strong` | 成功色（`bg-success` / `text-success`） | 长度 `>= 8`、同时包含大小写字母、至少一个数字以及至少一个符号。 |

### 最佳实践

- 不要仅因 `EvaluateScore` 低于 `4` 就禁用提交按钮；应在提交时根据业务策略校验，并通过[表单与表单项 (Form & FormItem)](/arc/form) 或[表单字段 (FormField)](/arc/form-field) 给出清晰的错误提示。
- 面向用户的界面保持 `ShowLabel="true"`，确保颜色提示始终搭配明确的文字等级（`Weak`、`Fair`、`Good`、`Strong`）。
- 保存新密码时仍需在服务端执行弱口令库与泄露密码校验。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-control-track`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-warning`

## 动效

- 每个色条填充段均通过 `transition-[width,background-color] duration-300` 在 `300ms` 内平滑过渡宽度与颜色，状态文本颜色也随分值变化柔和切换。

## 无障碍与键盘

- 根容器带有 `role="status"`，使屏幕阅读器在不打断[密码框 (PasswordField)](/arc/password-field) 焦点输入的情况下感知实时强度更新。
- 装饰性四段轨道设置 `aria-hidden="true"`，避免辅助技术逐个朗读空色块，而是直接读取有意义的等级文本（`Weak`、`Fair`、`Good`、`Strong`）。
- `PasswordStrength` 为纯展示状态组件，不额外占用 `Tab` 焦点顺序。

## API 参考

`PasswordStrength` 公开属性与静态方法：

| 属性 / 方法 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Password` | `string?` | `null` | 参与评估的密码文本，按长度、大小写、数字与符号计算 `0..4` 分值。 |
| `ShowLabel` | `bool` | `true` | 当 `score > 0` 时显示语义状态标签（`Weak`、`Fair`、`Good`、`Strong`）。 |
| `Class` | `string?` | `null` | 合并到 `role="status"` 根容器上的附加 Tailwind/Arc 样式类。 |
| `EvaluateScore(string?)` | `static int` | `0..4` | 纯静态辅助方法，返回密码的 `0..4` 复杂度评分，便于自定义校验逻辑复用。 |

## 相关组件

- [密码框 (PasswordField)](/arc/password-field)：带眼睛显隐切换按钮的掩码凭据输入框。
- [输入框 (Input)](/arc/input)：用于非机密文本的标准单行输入框。
- [进度条 (Progress)](/arc/progress)：用于上传、导出或任务完成度的通用进度指示器。
- [表单字段 (FormField)](/arc/form-field)：带预留不跳动校验消息行与实时字数统计的单字段包装器。

## 源码

- `src/AwA.Arc.Primitives/TextFields/PasswordStrength.cs`
- NuGet 包：`AwAUI.Arc`

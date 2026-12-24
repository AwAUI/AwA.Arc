---
title: "密码框 (PasswordField)"
summary: "基于 Input 构建的掩码凭据输入框，内置显示/隐藏眼睛切换按钮、aria-pressed 状态与多尺寸支持。"
---

<Demo name="Preview" />

## 何时使用

`PasswordField` 用于采集用户输入或粘贴的既有密码、口令或密钥凭据——例如账号登录表单、敏感操作前的二次身份验证，以及管理后台中的数据库或 SMTP 密码设置。它基于 `Input` 组合，默认将 `InputType` 设为 `"password"`，并在 `Trailing` 插槽中放置无障碍眼睛切换按钮，方便用户在提交前核对输入内容。

- **账号登录与计费门户**：在[表单与表单项 (Form & FormItem)](/arc/form) 中将邮箱[输入框 (Input)](/arc/input) 与 `PasswordField` 纵向排列，方便用户在提交前点击查看长口令是否输入准确。
- **敏感操作前的重新认证**：在修改收款账户、轮换 API 密钥或删除工作区前要求输入当前密码。
- **后台管理凭据配置**：默认掩码隐藏 SMTP 密码、Webhook 密钥或代理凭据，同时允许运维人员短暂展开核对粘贴结果。
- **密码修改流程中的确认输入**：搭配[密码强度 (PasswordStrength)](/arc/password-strength) 作为新密码输入，或作为“确认密码”输入框使用。

## 何时不用

- **设置新密码并实时反馈复杂度**：请将 `PasswordField` 与[密码强度 (PasswordStrength)](/arc/password-strength) 搭配使用，向用户实时展示 0–4 级强度评估。
- **非机密文本（如用户名、邮箱或工作区 ID）**：请使用[输入框 (Input)](/arc/input)，保持文本默认可见。
- **需要复制的系统生成令牌或恢复码**：请使用 `ReadOnly="true"` 的[输入框 (Input)](/arc/input) 搭配[复制按钮 (CopyButton)](/arc/copy-button)，因为掩码文本不利于核对与复制。
- **一次性短信或验证器动态验证码**：请使用[一次性验证码输入框 (OTP Input)](/arc/otp-input) 或[输入框 (Input)](/arc/input)。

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

<FormItem Label="密码" For="signin-password" Required="true" Error="@_error.Value">
    <PasswordField Id="signin-password"
                   Value="@_password.Value"
                   Invalid="@(!string.IsNullOrEmpty(_error.Value))"
                   ValueChanged="v => { _password.Value = v; _error.Value = null; }"
                   Placeholder="请输入密码..." />
</FormItem>

@code {
    readonly State<string> _password = new("ArcSpring#2026");
    readonly State<string?> _error = new((string?)null);
}
```

### C# 代码用法

```csharp
using AwA.Arc;

var secret = new State<string>("");

new PasswordField
{
    Id = "signin-password",
    Value = secret.Value,
    ValueChanged = v => secret.Value = v,
    Placeholder = "请输入密码...",
    Size = ControlSize.Medium,
};
```

### 尺寸与状态

`PasswordField` 会将 `Size`（`Small` 36 px、`Medium` 44 px 默认、`Large` 50 px）、`Invalid` 与 `Disabled` 透传到底层 `Input`；当 `Disabled="true"` 时，尾部的显隐切换按钮也会同步禁用。

<Demo name="Sizes & States" />

## 结构与状态

### 结构组成

1. **底层 `Input` 外壳**（`arc-input`）：渲染由 `Size` 决定高度的标准 `FieldVariant.Outline` 外框，并将 `Id` 与 `Rest` 属性转发至内部 `<input>`。
2. **掩码 / 明文切换**：激活显隐按钮时，在 `"password"`（默认）与 `"text"` 之间切换 `InputType`。
3. **显隐切换按钮**（`data-slot="arc-password-toggle"`）：位于 `Input.Trailing` 中的紧凑图标按钮（`size-7 -mr-1`），遮蔽时显示 `ArcIcons.Eye`（`aria-pressed="false"`），明文显示时切换为 `ArcIcons.EyeOff`（`aria-pressed="true"`）。

### 交互状态

- **遮蔽与明文态**：由内部 `State<bool>` 管理，挂载时默认处于遮蔽态（`false`），避免在共享屏幕或录屏中暴露密码。
- **无效态**（`Invalid`）：应用 `--arc-danger` 边框颜色并在内部输入框上设置 `aria-invalid="true"`。
- **禁用态**（`Disabled`）：同时禁用文本输入框与显隐切换按钮，并降低整体透明度（`opacity-50`）。

### 文案规范与最佳实践

- 登录验证失败时，使用通用错误提示（如 `"邮箱或密码不正确。"`），不要泄露具体是账号不存在还是密码错误，也不要在登录页校验新密码复杂度规则。
- 登录请求完成后及时清空内存中的密码 `State<string>`。
- 配合[表单与表单项 (Form & FormItem)](/arc/form) 或[表单字段 (FormField)](/arc/form-field) 使用，确保 `<label for="...">` 与错误提示行正确关联。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-sm`, `--arc-control-md`, `--arc-control-lg`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## 动效

- 边框悬停与聚焦过渡继承自 `Input` 的平滑 `border-color` 与 `box-shadow` 动画。
- 切换显隐时立即更新眼睛图标（`Eye` / `EyeOff`）与输入掩码状态，反馈干脆明确。

## 无障碍与键盘

- 显隐切换按钮在遮蔽时设置 `aria-label="Show password"`，明文显示时切换为 `"Hide password"`，并同步维护 `aria-pressed="true"` / `"false"`。
- `Invalid="true"` 会在内部 `<input>` 上设置 `aria-invalid="true"`。
- 请搭配 `Id` 与 `FormItem.For` / `Field.For`（或通过 `Rest` 提供 `aria-label`），让屏幕阅读器清晰播报字段用途。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在密码输入框、尾部显隐切换按钮及相邻控件间移动焦点。 |
| 显隐按钮上按 `Enter` / `Space` | 切换密码明文/掩码显示状态并更新 `aria-pressed`。 |
| 文本与剪贴板快捷键 | 原生掩码输入编辑、选区与粘贴快捷键（`Disabled="true"` 时跳过）。 |

## API 参考

`PasswordField` 公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Disabled` | `bool` | `false` | 同时禁用文本输入与尾部显隐切换按钮。 |
| `Id` | `string?` | `null` | 转发至内部 `<input>` 的元素 ID，用于标签关联。 |
| `Invalid` | `bool` | `false` | 应用危险色边框并设置 `aria-invalid="true"`。 |
| `Placeholder` | `string?` | `null` | 字段为空时显示的弱化提示文本。 |
| `Size` | `ControlSize` | `Medium` | 控件高度预设（`Small`、`Medium` 或 `Large`）。 |
| `Value` | `string?` | `null` | 当前密码字符串。 |
| `ValueChanged` | `Action<string>?` | `null` | 每次输入变更时触发并传回最新密码字符串的回调。 |
| `Class` | `string?` | `null` | 合并到底层 `Input` 外壳的附加 Tailwind/Arc 样式类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传至内部 `<input>` 元素的未匹配属性字典。 |

## 配套类型

### `ControlSize` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Small` | `0` | 紧凑尺寸，36 px 高度（`--arc-control-sm`）与 13 px 字体。 |
| `Medium` | `1` | 默认尺寸，44 px 高度（`--arc-control-md`）与 14 px 字体。 |
| `Large` | `2` | 醒目尺寸，50 px 高度（`--arc-control-lg`）与 15 px 字体。 |

## 相关组件

- [密码强度 (PasswordStrength)](/arc/password-strength)：实时计算 `0..4` 复杂度的四段式密码强度指示器。
- [输入框 (Input)](/arc/input)：用于非机密文本的通用单行输入框。
- [一次性验证码输入框 (OTP Input)](/arc/otp-input)：用于双因素认证或邮箱验证码的分段输入控件。
- [表单与表单项 (Form & FormItem)](/arc/form)：提供 `<label>` 关联、必填星号与统一提交编排的表单容器。

## 源码

- `src/AwA.Arc.Primitives/TextFields/PasswordField.cs`
- NuGet 包：`AwAUI.Arc`

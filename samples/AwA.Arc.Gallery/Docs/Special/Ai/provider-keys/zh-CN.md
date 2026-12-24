---
title: "服务商密钥管理 Provider keys"
summary: "面向自带密钥（BYOK）AI 产品的保险库设置卡片：展示各服务商的掩码密钥、连接状态与最近使用时间，支持定时明文查看、复制、轮换、可撤销删除及内联校验保存。"
---

<Demo name="Interactive BYOK vault with verification & countdown rings" />

## 何时使用

`ProviderKeys` 是面向自带密钥（BYOK）AI 产品的凭据管理卡片。每个服务商占一行，依次展示品牌标志或首字母徽标、等宽掩码密钥（`sk-••••4f2a`）、带图标的连接状态与相对最近使用时间。已存储的密钥支持 5 秒定时明文查看、一键复制、无缝轮换以及带倒计时撤销窗口的删除操作；点击添加或轮换时，会在该行下方以弹簧展开内联表单，实时校验前缀、字符合法性与最小长度，并在保存前向服务端验证连通性。

- **工作区或个人账户设置**：让用户自行配置 OpenAI、Anthropic、Google、Groq 或自建网关的 API 密钥。
- **产品新手引导步骤**：收集用户首个上游模型密钥，并在连接成功后立即给出可视化确认。
- **模型网关管理界面**：集中检查哪些服务商处于 Connected、哪些密钥被拒绝以及各自最近一次调用时间。
- **安全轮换与防误删**：在轮换时保留旧密钥直至新密钥验证通过，删除时提供短暂撤销缓冲期。

## 何时不用

- **为单次请求选择具体模型**：请使用 [Model picker](/arc/model-picker) 或 [Model card](/arc/model-card)。
- **管理你自家产品颁发给客户的 API 密钥**（含权限范围与过期时间）：请使用 [API keys](/arc/api-keys)。
- **监控 token 费用或速率配额**：请使用 [Usage meter](/arc/usage-meter)。

## 用法

安装 `AwAUI.Arc.Special.Ai`，并在应用启动时注册 Arc 主题 Token 与 AI 运维控件：

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// 在你的 UIRoot 挂载时：
ArcTheme.Attach(root);
```

通过 `Providers` 传入支持的服务商目录，通过 `Keys` 传入已保存的密钥元数据，连接 `TestKey` 在服务端验证密钥有效性，并通过 `OnKeySavedDetail` / `OnKeyRemoved` 持久化变更。若未设置 `TestKey` 且显式把 `Simulation` 设为 `null`，每次验证都会返回 `Labels.NoKeyTest` 错误，确保密钥不会未经校验就显示为已连接。

```xml
@using AwA.Arc.Special.Ai

<ProviderKeys Title="Provider API Keys"
              Description="Keys are encrypted at rest and verified before saving."
              Providers="@_providers"
              Keys="@_storedKeys"
              TestKey="@VerifyKeyAsync"
              OnKeySavedDetail="@(e => SaveProviderKey(e.Provider, e.Key, e.Mode))"
              OnKeyRemoved="@(provider => DeleteProviderKey(provider))" />
```

```csharp
var vault = new ProviderKeys
{
    Providers =
    [
        new ProviderKeyProvider("anthropic", "Anthropic", "sk-ant-api03-", 20),
        new ProviderKeyProvider("google", "Google AI", "", 16), // 未声明固定前缀时跳过前缀校验
    ],
    Keys = await api.GetProviderKeysAsync(),
    TestKey = request => api.TestProviderKeyAsync(
        request.Provider,
        request.Key,
        request.CancellationToken),
    OnKeySavedDetail = e => api.SaveProviderKey(e.Provider, e.Key),
    OnKeyRemoved = provider => api.DeleteProviderKey(provider),
    OnKeyCopied = provider => audit.Log("provider_key.copied", provider),
};
```

### 结构

1. **品牌标志**：24 × 24 描边 SVG 标志（`MarkSvg`）或放在着色圆角方块中的 `Monogram`。
2. **名称与密钥**：服务商显示名称下方为等宽掩码密钥（`sk-••••4f2a`），点击查看时切换为完整明文。
3. **状态与最近使用**：带图标的 `Connected`、`Invalid`、`Not set` 或 `Testing` 状态按钮，下方为 `"Used 2 min ago"`、`"Never used"` 或拒绝原因；点击状态按钮可重新验证已存密钥。
4. **操作按钮**：带倒计时细环的明文查看、1.5 秒对勾形变复制、轮换以及带内联撤销倒计时环的删除；未配置密钥的行显示 `Add key`。
5. **内联表单抽屉**：带前缀/字符/长度实时校验的输入框，以及 `Cancel` 和 `Save` 按钮（验证中显示旋转加载圈，通过后绘制绿色对勾并保持 `"Connected"` 650 ms 再收起）。

### 仅服务端密钥（仅返回 Last4）

生产环境中切勿将完整 API 密钥下发到前端或桌面客户端。只需在 `ProviderKey` 中填入 `Last4` 并将 `Value` 留空：每行仍可清晰展示掩码后缀，自动禁用 Reveal 与 Copy 按钮，同时保留 Rotate、Retest 与 Remove 的完整交互。

<Demo name="Server-only keys (Last4 only)" />

### 加载骨架屏闪烁

从后端拉取密钥期间设置 `IsLoading="true"`，组件会以精确匹配真实行高的 OKLab 脉冲骨架行占位，并自动收起未关闭的抽屉或明文预览。

<Demo name="Loading skeleton shimmer" />

### 模拟验证与本地化

用于离线演示时，`Simulation` 默认提供内置 `ProviderKeysSimulation`（`700 ms` 延迟），会对已存无效密钥重复返回失败并连接其余新密钥。需要强制依赖真实 `TestKey` 时，请显式将 `Simulation` 设为 `null`。替换 `Labels` 为自定义的 `ProviderKeysLabels` 即可本地化所有状态标签、校验提示与屏幕阅读器播报。

### 组合属性与设计 Token

`ProviderKeys` 支持 `Class` 与 `Rest`，其保留式 `DrawingSurface` 图层使用以下设计 Token：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-danger`、`--arc-foreground`、`--arc-scrim` 与 `--arc-surface`。

## 动效

全部行内文字交叉淡化、倒计时圆环、弹簧抽屉高度、图标切换与骨架闪烁均由单一 `UIClock` 循环驱动，零逐帧 DOM 重建：

| 变化 | 完整（Full） | 减弱（Reduced） | 关闭（Off） |
| --- | --- | --- | --- |
| 状态、密钥、最近使用与提示行 | 原位交叉淡化（100 ms 淡出 / 160 ms 淡入并上移 2 px） | 短时交叉淡化，无位移 | 立即切换 |
| 内联表单抽屉展开 / 收起 | 0.24 秒无回弹高度弹簧 + 淡入淡出 | 立即切换 | 立即切换 |
| 查看与撤销倒计时环 | 细线圆环在 `RevealDuration` / `UndoDuration` 内线性排空 | 隐藏圆环（后台到期计时仍生效） | 隐藏圆环 |
| 眼睛图标与 Copy → Check 形变 | 缩放 + 淡入（`160 ms`）与对勾弹簧形变 | 仅淡入淡出 | 立即切换 |
| 验证加载圈 | 270° 圆弧每 0.8 秒旋转一周 + 650 ms 绿色对勾停留 | 减速为每 1.6 秒一周 | 静止指示器 |

## 无障碍与键盘

- **面向服务商的精准命名**：每个图标按钮都包含具体服务商名称（例如 `"Copy the Anthropic key"`）；状态按钮名称包含拒绝原因（如 `"OpenAI key: Invalid, 401 Unauthorized. Test again"`）。
- **焦点管理**：展开 Add 或 Rotate 时自动聚焦密钥输入框；按 `Cancel` 或 `Escape` 将焦点归还触发按钮；点击 `Remove` 将焦点移至 `Undo`，点击 `Undo` 再归还至 `Remove`。
- **礼貌实时播报**：带有 `aria-live="polite"` 与 `aria-atomic="true"` 的播报区朗读查看、复制、验证结果、删除与撤销状态。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Tab` | 依次经过每行的状态重试按钮、Reveal、Copy、Rotate、Remove 或 Add key 按钮。 |
| `Enter` / `Space` | 激活当前聚焦按钮；在内联表单中按 `Enter` 触发格式校验、异步验证并保存密钥。 |
| `Escape` | 关闭当前展开的 Add/Rotate 表单抽屉并将焦点归还触发按钮。 |

## 响应式与性能说明

- **响应式**：`ProviderKeys` 按自身宽度与 `NarrowWidth`（`560 px`）比较切换布局。宽度 ≥ `560 px` 时单行多列排布；低于 `560 px` 时状态移至名称旁，掩码密钥独占一行，最近使用时间与操作按钮同行，内联表单将输入框堆叠在 `Cancel` 与 `Save` 上方，低至 `360 px` 仍无横向滚动。
- **性能**：严格保持零逐帧 DOM 重建（`BuildCount` 恒定），在倒计时、验证停留与抽屉稳定后零空闲定时器。

## API 参考

`ProviderKeys` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Description` | `string?` | `"Keys are encrypted at rest and verified before saving."` | 标题下方的说明文字；`null` 或空字符串时隐藏。 |
| `IsLoading` | `bool` | `false` | 密钥加载期间显示与真实行几何一致的骨架屏占位行。 |
| `Labels` | `ProviderKeysLabels` | `Default` | 全部可见文案、格式化消息与屏幕阅读器播报的本地化表。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级 `Full` / `Reduced` / `Off` 动效策略覆盖。 |
| `NarrowWidth` | `double` | `560` | 触发行与表单堆叠布局的宽度阈值（默认 `560 px`）。 |
| `RevealDuration` | `TimeSpan` | `5s` | 明文查看后自动重新遮盖的持续时间。 |
| `Simulation` | `ProviderKeysSimulation?` | `Default simulation` | 当 `TestKey` 为 `null` 时的内置模拟验证器；显式设为 `null` 将以 `Labels.NoKeyTest` 失败。 |
| `Title` | `string?` | `"Provider API Keys"` | 卡片主标题；`null` 或空字符串时隐藏。 |
| `UndoDuration` | `TimeSpan` | `5s` | 删除后 `Undo` 按钮保留的时长，结束后触发 `OnKeyRemoved`。 |
| `Keys` | `IReadOnlyList<ProviderKey>?` | `DefaultKeys` | 按服务商配置或受控的已存密钥列表；省略 `Value` 可保持完整密钥仅驻留服务端。 |
| `Providers` | `IReadOnlyList<ProviderKeyProvider>?` | `DefaultProviders` | 有序服务商目录，包含前缀、最小长度、首字母徽标及可选 SVG 标志/颜色。 |
| `Footer` | `string?` | `"Keys are encrypted at rest and only used for requests you make."` | 列表底部的加密提示说明；`null` 或空字符串时隐藏。 |
| `OnKeyCopied` | `Action<string>?` | `null` | 将密钥复制到剪贴板时触发，传入服务商 ID。 |
| `OnKeyRemoved` | `Action<string>?` | `null` | 撤销窗口关闭并确认删除时触发（或 `UndoDuration` 为零时立即触发）。 |
| `OnKeySaved` | `Action<ProviderKey>?` | `null` | 密钥添加、轮换或重测并连接成功时触发。 |
| `OnKeySavedDetail` | `Action<ProviderKeySavedEventArgs>?` | `null` | 新密钥或轮换密钥验证通过时触发，附带 `Add` / `Rotate` 模式详情。 |
| `OnKeysChanged` | `Action<ProviderKeysChangedEventArgs>?` | `null` | 密钥列表发生任意变化（`Added`、`Rotated`、`Removed`、`Restored`、`Retested`）时触发。 |
| `OnReady` | `Action<ProviderKeys>?` | `null` | 组件挂载后回调，传出实时实例以便检查或命令式控制。 |
| `TestKey` | `Func<ProviderKeyTestRequest, Task<ProviderKeyTestResult>>?` | `null` | Add、Rotate 与 Retest 操作的异步服务端校验回调。 |
| `Class` | `string?` | `null` | 合并到组件根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配特性集合。 |

## 配套类型

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整抽屉弹簧、图标形变、倒计时圆环与骨架屏闪烁。 |
| `Reduced` | `1` | 减弱动效：短时交叉淡化，禁用抽屉弹簧与倒计时圆环。 |
| `Off` | `2` | 关闭动效：抽屉、状态与图标立即切换。 |

### `ProviderKey` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | 对应 `ProviderKeyProvider.Id` 的服务商标识。 |
| `Status` | `ProviderKeyStatus` | `—` | 当前连接状态（`Unset`、`Connected`、`Invalid`）。 |
| `Value` | `string?` | `—` | 客户端持有的完整密钥值；仅服务端密钥请留 `null`。 |
| `Last4` | `string?` | `—` | 当省略 `Value` 时展示的末尾 4 位字符。 |
| `LastUsed` | `string?` | `—` | 当 `LastUsedAt` 为 `null` 时显示的预格式化使用时间文本。 |
| `Error` | `string?` | `—` | `Status` 为 `Invalid` 时的拒绝原因（如 `"401 Unauthorized"`）。 |
| `LastUsedAt` | `DateTimeOffset?` | `—` | 密钥最近一次请求时间；为 `null` 时回退至 `LastUsed` 或 `"Never used"`。 |
| `CheckedAt` | `DateTimeOffset?` | `—` | 最近一次验证通过或检查的时间戳。 |
| `DisplayLast4` | `string` | `—` | 由 `Last4` 或 `Value` 解析出的展示用末尾 4 位字符串。 |

### `ProviderKeyProvider` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 稳定的服务商标识符。 |
| `Name` | `string` | `—` | 显示在行内与输入标签上的服务商名称。 |
| `KeyPrefix` | `string` | `—` | 输入时校验的预期前缀（空字符串表示不校验前缀）。 |
| `MinimumLength` | `int` | `—` | 允许保存前要求的最小密钥字符长度。 |
| `MarkSvg` | `string?` | `—` | 可选的 24 × 24 服务商 SVG 图形；为 `null` 时渲染 `Monogram`。 |
| `Monogram` | `string?` | `—` | 当 `MarkSvg` 为 `null` 时的简短字母徽标；默认取 `Name` 首字母。 |
| `MarkColor` | `Color?` | `—` | 可选标志方块着色；为 `null` 时使用中性前景色/表面色 Token。 |

### `ProviderKeySaveMode` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Add` | `0` | 该行此前未配置任何密钥。 |
| `Rotate` | `1` | 新密钥替换了该行原有的已存密钥。 |

### `ProviderKeySavedEventArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | 已保存密钥对应的服务商 ID。 |
| `Key` | `string` | `—` | 通过验证并保存的新密钥文本。 |
| `Mode` | `ProviderKeySaveMode` | `—` | 本次保存属于 `Add` 还是 `Rotate`。 |

### `ProviderKeyStatus` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Unset` | `0` | 未配置密钥：该行显示 `"Not set"` 并提供 `Add key`。 |
| `Connected` | `1` | 密钥最近一次验证已通过。 |
| `Invalid` | `2` | 服务商拒绝了该密钥；`Error` 说明具体原因。 |

### `ProviderKeyTestRequest` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Provider` | `string` | `—` | 待验证的服务商 ID。 |
| `Key` | `string?` | `—` | 添加或轮换时输入的密钥；重新测试已存密钥时为 `null`。 |
| `CancellationToken` | `CancellationToken` | `—` | 抽屉关闭或组件卸载时自动取消的令牌。 |

### `ProviderKeyTestResult` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsOk` | `bool` | `—` | 指示服务商是否接受该密钥。 |
| `Detail` | `string?` | `—` | 可选成功附加信息（如 `"12 models available"`）。 |
| `Error` | `string?` | `—` | 当 `IsOk` 为 `false` 时的拒绝原因（如 `"401 Unauthorized"`）。 |

### `ProviderKeysChange` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Added` | `0` | 空行新添了密钥并通过测试。 |
| `Rotated` | `1` | 原有密钥被新验证通过的密钥替换。 |
| `Removed` | `2` | 密钥被移除（处于 Undo 撤销窗口期）。 |
| `Restored` | `3` | 通过点击 Undo 恢复了刚移除的密钥。 |
| `Retested` | `4` | 重新测试已存密钥并更新了其状态。 |

### `ProviderKeysChangedEventArgs` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Keys` | `IReadOnlyList<ProviderKey>` | `—` | 变更后的最新密钥列表快照。 |
| `Provider` | `string` | `—` | 受本次变更影响的服务商 ID。 |
| `Change` | `ProviderKeysChange` | `—` | 本次发生的密钥变更类型。 |

### `ProviderKeysLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Connected` | `string` | `—` | 通过验证的密钥状态文本。 |
| `Invalid` | `string` | `—` | 被服务商拒绝的密钥状态文本。 |
| `NotSet` | `string` | `—` | 未配置密钥时的状态文本。 |
| `Testing` | `string` | `—` | 重新验证已存密钥时的状态文本。 |
| `NoKey` | `string` | `—` | 未配置密钥行的密钥占位文本。 |
| `KeyRemoved` | `string` | `—` | 移除密钥后、Undo 窗口期间显示的提示文本。 |
| `NeverUsed` | `string` | `—` | 没有使用记录的密钥时间说明。 |
| `LastUsed` | `Func<TimeSpan, string>` | `—` | 相对最近使用时间的格式化函数（如 `"Used 5 min ago"`）。 |
| `Rejected` | `string` | `—` | 无自定义 `Error` 时无效密钥的兜底说明。 |
| `AddKey` | `string` | `—` | 空行的添加密钥按钮文案。 |
| `Undo` | `string` | `—` | 删除后的撤销按钮文案。 |
| `Cancel` | `string` | `—` | 内联表单取消按钮文案。 |
| `Save` | `string` | `—` | 内联表单保存按钮文案。 |
| `InputLabel` | `Func<string, string>` | `—` | 表单输入框无障碍标签格式化函数（`"{provider} API key"`）。 |
| `FormHint` | `Func<string, string, string>` | `—` | 输入前展示的提示行（传入服务商名与前缀）。 |
| `WrongPrefix` | `Func<string, string, string>` | `—` | 前缀不符合 `KeyPrefix` 时的格式错误提示。 |
| `BadCharacters` | `string` | `—` | 包含非法字符时的格式错误提示。 |
| `TooShort` | `string` | `—` | 短于 `MinimumLength` 时的格式错误提示。 |
| `LooksRight` | `string` | `—` | 本地格式校验全部通过时的提示文本。 |
| `TestingConnection` | `string` | `—` | 异步验证连接进行中的提示文本。 |

### `ProviderKeysSimulation` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Delay` | `TimeSpan` | `—` | 模拟验证耗时（默认 `700 ms`）。 |
| `RejectedError` | `string?` | `—` | 重新测试无自带 `Error` 的无效密钥时返回的模拟错误信息。 |

## 相关组件

- [API keys](/arc/api-keys)：颁发与吊销产品自身 API 密钥的管理表格。
- [Model picker](/arc/model-picker)：在请求上下文中选择具体推理模型的紧凑选择器。
- [Usage meter](/arc/usage-meter)：token 费用与配额消耗进度条。
- [Copy button](/arc/copy-button)：带确认状态的单值复制按钮。
- [Provider status](/arc/provider-status)：监控上游 AI 服务商实时健康度、延迟与可用率的面板。

## 源码

- `src/AwA.Arc.Special.Ai.Ops/Ai/ProviderKeys.cs`
- NuGet 包：`AwAUI.Arc.Special.Ai`

---
title: "Cookie 同意"
summary: "支持全部接受、拒绝可选项与分项类别开关的隐私同意横幅。"
---

<Demo name="Interactive privacy consent & category preferences" />

## 何时使用

`CookieConsent` 为用户提供清晰的非阻塞隐私偏好卡片，将权重对等的**全部接受**与**拒绝可选项**按钮与可展开的**自定义**分类开关面板结合在一起。用户点击保存、全部接受或拒绝可选项后，`OnConsentSaved` 会收到解析后的 `IReadOnlyDictionary<string, bool>` 映射并收起卡片。

- **Web 与桌面端遥测同意**：在用户明确确认偏好之前，先阻止加载分析、崩溃诊断或个性化追踪逻辑。
- **对等合规按钮布局**：将“全部接受”和“拒绝可选项”并排呈现，让拒绝非必要项与接受同样便捷。
- **精细化类别开关**：允许用户展开“自定义”面板单独切换各 `CookieConsentCategory` 开关，同时锁定 `Required = true` 的必要类别。
- **受控重开流程**：绑定 `Open` 与 `OpenChanged`，以便从页脚隐私链接或设置页按钮随时重新唤起偏好面板。

## 何时不用

- **无需用户选择的全站通告**（如版本发布或停机维护通知）：请使用 [公告栏](/arc/announcement-bar)。
- **会自动消失的操作确认反馈**：请使用 [轻提示堆叠](/arc/toast) 或 [轻提示](/arc/toast-card)。
- **必须阻断页面流程并等待确认的弹窗**（如年龄校验或不可逆操作确认）：请使用 [对话框](/arc/dialog)。
- **页面局部区块内的静态说明或警告**：请使用 [警告提示](/arc/alert)。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc

<CookieConsent Title="我们重视您的隐私"
               Description="我们使用必要 Cookie 保障应用流畅运行，并使用可选 Cookie 衡量稳定性。"
               Categories="@privacyCategories"
               Open="@_consentOpen"
               OpenChanged="open => _consentOpen = open"
               OnConsentSaved="SaveConsent" />

@code {
    bool _consentOpen = true;

    IReadOnlyList<CookieConsentCategory> privacyCategories =>
    [
        new("necessary", "严格必要", "核心会话安全与页面导航所必需。", Required: true, DefaultEnabled: true),
        new("analytics", "分析统计", "帮助我们了解使用模式并改进性能。", Required: false, DefaultEnabled: false),
        new("marketing", "个性化推荐", "记住偏好设置并定制产品通知。", Required: false, DefaultEnabled: false),
    ];

    void SaveConsent(IReadOnlyDictionary<string, bool> choices)
    {
        // 持久化偏好设置，仅对值为 true 的类别启用对应功能。
    }
}
```

### C# 组合用法

```csharp
new CookieConsent
{
    Categories = CookieConsent.DefaultCategories,
    DefaultOpen = true,
    OnConsentSaved = prefs =>
    {
        bool analyticsAllowed = prefs.TryGetValue("analytics", out bool enabled) && enabled;
        ApplyTelemetryPreference(analyticsAllowed);
    },
};
```

## 示例

### 紧凑合规横幅

自定义 `Title`、`Description`、`AcceptAllLabel`、`RejectOptionalLabel` 与 `Categories`，适用于桌面端崩溃诊断等精简双类别合规场景。

<Demo name="Compact compliance banner" />

```csharp
new CookieConsent
{
    Title = "遥测偏好设置",
    Description = "核心存储始终启用。可选崩溃诊断有助于提升稳定性。",
    AcceptAllLabel = "允许诊断",
    RejectOptionalLabel = "仅限必要",
    Categories =
    [
        new("essential", "必要存储", "会话安全与主题偏好。", Required: true, DefaultEnabled: true),
        new("diagnostics", "崩溃诊断", "匿名化的堆栈追踪与帧耗时指标。", Required: false, DefaultEnabled: true),
    ],
    OnConsentSaved = prefs => SaveConsent(prefs),
};
```

## 结构与状态

1. **头部区**：左侧渲染 `36px`（`size-9`）淡底色 `ArcIcons.Cookie` 图标徽章，右侧展示 `Title`（`text-sm font-semibold`）与 `Description`（`text-xs leading-relaxed text-secondary`）。
2. **可展开类别面板**（`data-slot="arc-cookie-preferences"`）：点击“自定义”后展开（`data-customizing="true"`）。每条 `CookieConsentCategory` 行展示标题、可选 `"Required"` 胶囊徽标、描述以及 `Role.Switch` 开关（`data-slot="arc-cookie-category-toggle"`）。
3. **底部操作栏**：左侧放置 `Customize` / `"Hide options"` 切换按钮（`data-slot="arc-cookie-customize"`），右侧并排放置 `Reject optional`（`data-slot="arc-cookie-reject"`）与主按钮（`Accept all` 或 `Save preferences`，对应 `data-slot="arc-cookie-accept"` / `"arc-cookie-save"`）。
4. **卡片表面**：最大宽度 `520px` 的 `rounded-surface` 浮起面板（`bg-surface-raised`、`border-border`、`shadow-floating`）。

### 交互状态与受控模式

- **默认类别**：未设置 `Categories` 时自动采用 `CookieConsent.DefaultCategories`（含必选且开启的 `necessary`，以及可选的 `analytics` 和 `marketing`）。
- **必选项锁定**：`Required: true` 的类别在 `OnConsentSaved` 结果中始终为 `true`，界面上显示 `"Required"` 标签并禁用其开关（`opacity-60 cursor-default`）。
- **受控 / 非受控可见性**：省略 `Open` 时使用由 `DefaultOpen`（默认 `true`）初始化的内部状态；绑定 `Open` 与 `OpenChanged` 可跨会话持久化并在需要时重新显示。

### 文案规范与最佳实践

- 为 `AcceptAllLabel` 与 `RejectOptionalLabel` 使用清晰对等的文案，避免将拒绝按钮藏在深层链接里。
- 每个类别的 `Description` 保持一句话，直白说明收集什么数据以及用途。
- 严格在 `OnConsentSaved`（或启动时读取的已保存同意记录）确认允许后，再初始化可选分析或追踪逻辑。

### 组合属性与设计令牌

`Class` 将 Tailwind/Arc 工具类合并到同意卡片上，`Rest` 透传未匹配属性。

本组件引用的令牌：`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-border`、`--arc-border-subtle`、`--arc-control-on`、`--arc-control-thumb`、`--arc-control-track`、`--arc-focus-ring`、`--arc-foreground`、`--arc-muted`、`--arc-secondary`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`。

## 动效

- 遵循 `ArcThemeManager.MotionLevel`：类别开关滑块通过 `transition-transform` 平滑位移动画切换，轨道底色通过 `transition-colors` 过渡，底部操作按钮带有轻盈的 `arc-press-97` 按压反馈。

## 无障碍与键盘

- **ARIA 属性**：卡片根节点使用 `Role.Dialog`（`aria-label` 取自 `Title`）与 `data-customizing="true"|"false"`；每个类别开关设置 `Role.Switch`、`aria-checked="true"|"false"`、`aria-label` 取自类别 `Title`，必选类别同时设置 `Disabled = true`。
- **键盘交互**：`Tab` / `Shift+Tab` 依次遍历展开后的类别开关以及自定义、拒绝可选项与全部接受/保存按钮；`Space` 或 `Enter` 切换开关或触发当前聚焦按钮。

## API 参考

`CookieConsent` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"We value your privacy"` | 卡片标题与对话框无障碍名称。 |
| `Description` | `string` | `"We use essential cookies to keep this app running smoothly and optional cookies to measure reliability."` | 标题下方的隐私说明文案。 |
| `Categories` | `IReadOnlyList<CookieConsentCategory>` | `DefaultCategories` | 自定义模式下可配置的隐私类别列表；必选类别保持锁定开启。 |
| `Open` | `bool?` | `null` | 受控可见性覆盖；配合 `OpenChanged` 实现外部状态控制。 |
| `DefaultOpen` | `bool` | `true` | 非受控模式（`Open` 为 `null`）下的初始显示状态。 |
| `OpenChanged` | `Action<bool>?` | `null` | 卡片可见性变化时触发的回调（例如保存偏好后自动关闭）。 |
| `AcceptAllLabel` | `string` | `"Accept all"` | 全部接受主按钮的文本标签。 |
| `RejectOptionalLabel` | `string` | `"Reject optional"` | 拒绝可选类别按钮的文本标签。 |
| `CustomizeLabel` | `string` | `"Customize"` | 展开或收起类别偏好面板按钮的文本标签。 |
| `SaveLabel` | `string` | `"Save preferences"` | 在自定义模式下展示的保存偏好主按钮标签。 |
| `OnConsentSaved` | `Action<IReadOnlyDictionary<string, bool>>?` | `null` | 点击全部接受、拒绝可选项或保存自定义偏好时触发，传入各类别的最终布尔映射。 |
| `Class` | `string?` | `null` | 合并到同意卡片根元素的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根卡片元素的未匹配属性字典。 |

## 配套类型

### `CookieConsentCategory` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 必填的类别唯一键名，将作为 `OnConsentSaved` 字典的键返回。 |
| `Title` | `string` | `—` | 类别展示标题，同时作为对应开关的 `aria-label`。 |
| `Description` | `string` | `—` | 说明该类别用途的简短描述。 |
| `Required` | `bool` | `false` | 为 `true` 时锁定开启、显示 `"Required"` 标签并禁用切换开关。 |
| `DefaultEnabled` | `bool` | `false` | 用户手动切换前，该类别在自定义模式下的初始开关状态。 |

## 相关组件

- [警告提示](/arc/alert)：适用于页面局部区块的语义状态提示横幅。
- [公告栏](/arc/announcement-bar)：带徽标、行动链接与关闭按钮的顶部全局公告条。
- [轻提示堆叠](/arc/toast)：带自动计时关闭与行内操作按钮的 FIFO 响应式通知队列。
- [对话框](/arc/dialog)：用于阻断流程并等待用户明确决策的模态对话框。

## 源码

- `src/AwA.Arc.Primitives/Messages/CookieConsent.cs`
- NuGet 包：`AwAUI.Arc`

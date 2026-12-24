---
title: "发布就绪度"
summary: "发布前门禁检查区块：将自动与人工检查项、整体进度条、负责人标记、通知开关以及门禁解锁后的上线操作与结果横幅聚合在一处。"
---

<Demo name="Release readiness" />

## 何时使用

`ReleaseReadiness` 用于不可逆上线或版本发布前的最后一道人工核验门禁。系统级自动检查项默认锁定为已通过，人工必选项需由对应负责人逐一勾选以填满 `Progress` 进度条并解锁 `"Ship"` 按钮；可选项会正常展示但不会阻塞发布；点击发布后，界面会在原地展示包含通知广播状态的成功 `Alert` 并提供重置入口。

- **生产发布审批门禁**：将 CI 测试、AOT 裁剪与安全扫描等自动项与预发冒烟测试、更新日志签核等人工项同屏收敛，在全部必需门禁完成前锁定发布按钮。
- **跨团队交接确认**：清晰列出每项检查的责任人（如 `Owner: Maya Lin`、`Owner: Priya Nair`）以及 `"Auto"`、`"Manual · Required"`、`"Optional"` 标签，避免阻塞原因不透明。
- **带频道通知开关的上线动作**：让发布负责人通过 `"Notify #releases on ship"` 开关决定是否向团队频道广播，并在发布结果横幅中明确回显通知状态。

## 何时不用

- **包含数十张卡片的多列任务板**：请使用 [项目看板](/arc/project-board) 或 [看板视图](/arc/kanban-board)。
- **需要填写具体数值的周期目标**：请使用 [目标追踪器](/arc/goal-tracker) 追踪量化指标。
- **无需前置清单的单一确认按钮**：请使用 [操作按钮](/arc/action-button) 处理单个异步动作的加载与完成状态。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Blocks

<ReleaseReadiness ReleaseVersion="v2.4.0"
                  Class="max-w-3xl" />
```

### 命令式 C# 用法

```csharp
using AwA.Arc.Blocks;

var gate = new ReleaseReadiness
{
    ReleaseVersion = "v2.5.0-rc.1",
    Class = "max-w-3xl",
};
```

## 结构与状态

### 页眉栏、就绪进度条、检查清单、结果横幅与操作页脚

1. **页眉栏**：通过 `BlockParts.HeaderBar` 与 `ArcIcons.ShieldCheck` 渲染，显示 `"Release readiness · {ReleaseVersion}"`、剩余门禁提示（`"{N} required check(s) remaining"` 或 `"All required release gates passed"`）以及带圆点的状态 `Badge`（`"Gated"`/`Warning`、`"Ready to ship"`/`Secondary` 或 `"Shipped"`/`Success`）。
2. **就绪进度条**：使用 AwA.Arc `Progress` 组件（`Value = requiredPassed`、`Max = Math.Max(1, requiredTotal)`、`ShowLabel = true`、`Label = "{passed} of {total} required gates verified"`），当所有必需项全部通过后自动由 `ProgressTone.Accent` 切换为 `ProgressTone.Success`。
3. **检查项列表**：
   - **自动门禁**（`Automated = true`）：复选框处于禁用状态并附带 `"Auto"` `Badge`，防止人工误改 CI/构建状态。
   - **人工必选门禁**（`Automated = false` 且 `Required = true`）：带有 `"Manual · Required"` 轮廓徽章，在未发布前点击 `Checkbox` 或该检查项的标题/负责人文本区域均可切换通过状态，直接决定发布按钮是否解锁。
   - **可选门禁**（`Required = false`）：带有 `"Optional"` 徽章，同样支持点击复选框或文本区域记录，但不计入 `requiredPassed`，也不阻塞发布。
   - 每行均标注 `Owner` 并在右侧显示 `"Passed"`（`Success`）或 `"Pending"`（`Warning`）徽章。
4. **发布结果横幅与页脚**：
   - 发布前，页脚左侧放置 `"Notify #releases on ship"` `Switch`，右侧放置主按钮 `"Ship {ReleaseVersion}"`（`ArcIcons.Zap`，在未全部通过必选项前保持禁用）。
   - 点击发布后，清单与开关锁定，卡片内展开绿色 `Alert`（`"{ReleaseVersion} shipped to production"`），根据开关状态说明已广播至 `#releases` 或静默部署，页脚按钮变为 `"Reset gate"` 以便重置检查列表。

### 组合与通用属性

`ReleaseReadiness` 外层由 `BlockParts.Shell`（`data-slot="arc-block-release-readiness"`）包裹：`Class` 用于向根节点合并 Tailwind/Arc 工具类，`Rest` 通过 `[CaptureUnmatchedAttributes]` 将未匹配属性透传到根元素。

### 设计令牌

本区块及其样式表引用以下设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-success`、`--arc-surface`、`--arc-surface-muted`、`--arc-text-muted`、`--arc-warning`

## 动效

- 内嵌的 `Progress` 进度条、`Checkbox` 勾选标记、`Switch` 滑块与发布结果 `Alert` 均遵循 AwA.Arc 基础控件过渡曲线。
- 遵循 `ArcThemeManager.MotionLevel`：**Full** 启用进度条与控件状态过渡；**Reduced** 收敛为轻量淡入淡出；**Off** 立即应用状态切换。

## 无障碍与键盘

- 可交互的人工 `Checkbox`（均以检查项 `Title` 作为 `aria-label`）、通知 `Switch` 与页脚 `"Ship"` / `"Reset gate"` `Button` 均处于标准 `Tab` 焦点流中；自动化检查项与未解锁的发布按钮通过 `Disabled` 正确禁用。
- 门禁类型与状态均配有明确文本标签（`"Auto"`、`"Manual · Required"`、`"Optional"`、`"Passed"`、`"Pending"`、`"Gated"`、`"Ready to ship"`、`"Shipped"`），不单独依靠颜色传达语义。
- 内置礼貌实时播报区域 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`），发布完成后自动播报 `"{ReleaseVersion} shipped to production"`。

## API 参考

`ReleaseReadiness` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `ReleaseVersion` | `string` | `"v2.4.0"` | 显示在页眉标题、发布按钮与发布成功提示中的版本号文本。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 配套类型

### `ReleaseReadiness.GateCheck` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 唯一标识，用于绑定行内复选框与状态徽章键值。 |
| `Title` | `string` | `—` | 检查项名称，显示在复选框右侧。 |
| `Owner` | `string` | `—` | 负责该项验证的成员或自动化系统名称（如 `"GitHub Actions"` 或 `"Maya Lin"`）。 |
| `Automated` | `bool` | `—` | 为 `true` 时锁定复选框并显示 `"Auto"` 徽章。 |
| `Required` | `bool` | `—` | 为 `true` 时计入必需门禁总数，未全部通过前不允许执行发布。 |
| `Passed` | `bool` | `—` | 当前检查项是否已通过。 |

## 相关组件

- [复选框](/arc/checkbox)、[开关](/arc/switch) 与 [按钮](/arc/button)：构成门禁清单、通知开关与发布按钮的核心基础控件。
- [进度条](/arc/progress)：用于呈现必需门禁完成比例的线性进度组件。
- [提示框](/arc/alert)：发布成功后在卡片内展示结果反馈的横幅组件。
- [目标追踪器](/arc/goal-tracker)：面向周期性量化目标的 OKR 追踪区块。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/Projects/ReleaseReadiness.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

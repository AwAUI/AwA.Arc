---
title: "角色与权限"
summary: "工作区角色与权限矩阵区块，支持锁定的所有者权限、分组能力列表、复制角色列，以及提供放弃与保存操作的未保存更改审阅栏。"
---

<Demo name="Roles and permissions" />

## 何时使用

`RolesPermissions` 为工作区设置提供交互式的基于角色的访问控制（RBAC）矩阵：纵向按逻辑分组（`Workspace`、`Members`、`Billing`）排列权限项，横向列示角色列（`Owner`、`Admin`、`Editor`、`Viewer` 以及复制出的自定义角色），每个交叉单元格放置一个 `Checkbox`。编辑单元格时不会静默覆盖已保存状态，而是累积待保存计数，并在底部展示包含 `"Discard"` 与 `"Save matrix"` 按钮的审阅栏。

- **工作区 RBAC 权限管理**：以清晰直观的网格对比 `Owner`、`Admin`、`Editor` 与 `Viewer` 在工作区、成员管理与账单模块中的授权差异。
- **受保护的所有者权限**：`Owner` 列标题带有锁图标，且该列所有复选框均设置 `Disabled = true`，防止核心管理权限被误取消。
- **基于现有角色快速派生自定义角色**：点击 `"Duplicate Editor"` 可将 `Editor` 的授权集合复制为新的 `"Custom N"` 列，计入相对已保存基线的待保存变更并向屏幕阅读器播报。

## 何时不用

- **为具体成员分配角色**：需要为成员或受邀者指定所属角色时，请使用 [团队成员](/arc/team-members) 或 [邀请成员](/arc/invite-people)。
- **彼此独立的偏好开关**：不需要跨角色二维矩阵时，请使用 [设置页](/arc/settings-page) 呈现平铺开关行。
- **个人账号安全设置**：密码修改、双因素认证与登录会话管理请使用 [安全设置](/arc/security-settings)。

## 用法

安装 `AwAUI.Arc.Blocks.App`，并在应用启动时注册 Arc 主题令牌与应用区块样式：

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// 在 UIRoot 挂载时：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Blocks

<RolesPermissions Class="max-w-4xl mx-auto" />
```

### C# 组合用法

```csharp
using AwA.Arc.Blocks;

var matrix = new RolesPermissions
{
    Class = "max-w-4xl mx-auto",
};
matrix.Rest = new()
{
    ["aria-label"] = "工作区角色与权限矩阵",
};
```

### 结构

- **页头栏**：显示盾牌图标、`"Roles & permissions"` 标题、提示所有者权限已锁定的副标题，以及次要样式的 `"Duplicate Editor"` 按钮。
- **列标题行**：左侧 `"Permission"` 标签列（`min-w-[200px]`）后接固定宽度（`w-24`）的各角色表头；锁定的角色带有 `ArcIcons.Lock` 图标。
- **分组权限行**：按 `Workspace`、`Members` 与 `Billing` 分组分隔行组织，每行左侧显示权限名称，每个角色列居中放置一个 `Checkbox`（`Key = "m-{roleId}-{permId}"`）。
- **横向可滚动容器**：外层包裹 `overflow-x-auto`，即使多次复制新增 `"Custom N"` 角色列，在较窄容器中也能横向滚动浏览。
- **审阅与状态栏**：当当前矩阵与最近一次保存的基线存在差异（`CountChanges > 0`）时出现在底部，显示 `"{dirty} unsaved permission change(s)"`、`"Discard"`（回退至上次保存的基线，而非重置回出厂默认）与 `"Save matrix"`（将当前矩阵提交为新的基线）。若将某项权限切回原保存状态，差异计数会自动减少，差异归零时审阅栏自动隐藏。保存或放弃后，底部会显示绿色确认提示直到下次编辑。

### 组合与外壳属性

`RolesPermissions` 使用共享的 `arc-block-card` 外壳。通过 `Class` 调整最大宽度或边距，通过 `Rest` 向根容器传入 `id`、`data-*` 或 `aria-*` 属性。

### 设计令牌

本区块及其包样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **复选框与卡片表面**：每个 `Checkbox` 按 Arc 标准曲线播放勾选与焦点环动效，`.arc-block-card` 在 160 ms 内过渡边框与阴影。
- **减弱与关闭模式**：遵循 `ArcThemeManager.MotionLevel`（`ArcMotionLevel.Reduced` 将卡片过渡收敛为 120 ms 透明度渐变；`ArcMotionLevel.Off` 立即应用所有视觉变更）。

## 无障碍与键盘

- **键盘导航**：按 `Tab` 可从 `"Duplicate Editor"` 按钮起，按行序依次聚焦所有未禁用的 `Checkbox`，并在存在未保存更改时继续移至 `"Discard"` 与 `"Save matrix"` 按钮。按 `Space` 键切换当前聚焦的 `Checkbox`。每个权限单元格均附带 `aria-label`（`"{role.Name}: {perm.Label}"`），使屏幕阅读器能清晰播报所属角色列与权限行。
- **所有者锁定状态**：`Owner` 列的复选框均设置了 `Disabled = true`，既防止误操作，又通过锁图标提供清晰视觉提示。
- **实时状态播报**：复制角色、放弃更改与保存矩阵均会更新 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`、`aria-atomic="true"`）。

## API 参考

`RolesPermissions` 的公开属性：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到渲染根元素的未匹配属性字典。 |

## 相关组件

- [团队成员](/arc/team-members)：为现有成员分配角色、按角色筛选并撤回待接受邀请。
- [邀请成员](/arc/invite-people)：发送新工作区邀请时为受邀者选择初始角色。
- [个人资料页](/arc/profile-page)：查看单个成员的简介、活动时间线与项目列表。
- [复选框](/arc/checkbox)：矩阵每个权限单元格所使用的基础开关控件。

## 源码

- `src/AwA.Arc.Blocks.App/Blocks/People/RolesPermissions.cs`
- NuGet 包：`AwAUI.Arc.Blocks.App`

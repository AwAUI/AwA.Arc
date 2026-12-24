---
title: "CRM 客户管理"
summary: "功能完整的 Vela CRM 联系人工作台：高密度人员表格、已保存视图、状态与负责人筛选、可排序与拖拽调宽列、带撤销的批量操作、可调宽侧边档案面板（时间线、商机与备注），以及 Companies、Deals 与 Tasks 联动页面。"
---

<Demo name="CRM contacts" />

## 何时使用

`CrmContacts` 是一个整页 Vela CRM 客户关系工作台，以高密度交互式联系人表格为核心，右侧配有可拖拽调整宽度的联系人档案面板，并在同一数据源上实时派生出 **Companies**（公司汇总）、**Deals**（商机与月度目标）和 **Tasks**（跟进任务）三个子页面。它内置已保存视图（`All`、`My contacts`、`Favorites`、`Going cold`）、状态与负责人筛选、列显示控制与列宽拖拽调整、带可撤销提示的批量操作，以及内联商机阶段推进和跟进备注撰写功能。

- **B2B 销售与客户成功团队**：快速检索联系人、基于 `Today` 筛选长期未跟进的 `Going cold` 线索、勾选多行批量修改状态或负责人、复制 CSV 或删除记录（带 Undo 撤销）。
- **不离开表格上下文查看与编辑详情**：在右侧 `376 px`（可在 `300`–`540 px` 间拖拽调宽；窄于 `1080 px` 时自动切换为滑出抽屉）的详情面板中直接编辑状态与负责人、查看按天分组的互动时间线、推进 `Stages` 商机阶段并撰写团队备注。
- **跨实体一体化数据联动**：所有对联系人、商机或任务的改动会即时同步至 `Companies`、`Deals`（含 `MonthlyTarget` 达成进度与滚动计数）与 `Tasks` 页面，且全程零根组件重建。

## 何时不用

- **内部员工通讯录、汇报组织架构与请假审批**：请改用 [Team directory](/arc/team-directory)，它提供员工资料、办公区本地时钟与树形组织图拖拽调整。
- **通用报表型大表格或数据透视**：无需 CRM 时间线、商机阶段与右侧档案面板时，请使用 [Data grid](/arc/data-grid) 或 [Table](/arc/table)。
- **仅需单条表单记录编辑**：在轻量页面中使用 [Record editor](/arc/record-editor) 即可。

## 用法

安装 `AwAUI.Arc.Blocks.Screens`，并在应用启动时注册 Arc 主题令牌与 Commerce 屏幕控件样式：

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensCommerceControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<CrmContacts Workspace="Vela"
             Title="People"
             CurrentUser="Ryan Sullivan"
             CurrentUserEmail="ryan@vela.so"
             DefaultView="all"
             DefaultPage="people" />
```

### C# 示例

```csharp
using System;
using AwA.Arc.Blocks;

var crm = new CrmContacts
{
    Workspace = "Vela",
    CurrentUser = "Ryan Sullivan",
    Currency = "USD",
    MonthlyTarget = 250000m,
    OnSelectedChange = id => Console.WriteLine($"Selected contact: {id}"),
    OnContactsChange = contacts => Console.WriteLine($"Total contacts: {contacts.Count}"),
};
```

### 结构与状态

1. **左侧工作区导航与跟进小部件**：在 `People`、`Companies`、`Deals`、`Tasks` 页面间切换，展示已保存视图与待办跟进任务（`DefaultTasks`），并在底部显示当前登录账号（`CurrentUser`、`CurrentUserEmail`）。
2. **页头与已保存视图工具栏**：集成 `⌘K` 搜索框、带滑动下划线的视图标签（`All`、`My contacts`、`Favorites`、`Going cold`）、状态与负责人筛选菜单、列显隐开关及 `+ Add person` 新建弹窗触发器；勾选任意行后工具栏会平滑交叉淡入为批量操作栏（批量改状态、改负责人、复制 CSV、删除并支持 Undo）。
3. **可排序与可调宽联系人表格**：支持点击表头排序（`Person`、`Company`、`Status`、`Owner`、`Pipeline`、`Last contact`、`Source`）、拖动列边框调整宽度、行多选复选框以及键盘快速游标选择。
4. **边缘可调宽右侧档案面板**：宽屏（`>= 1080 px`）时停靠在右侧并支持 `300`–`540 px` 拖拽调宽，窄屏下转为滑出式抽屉；内含 `Overview`、`Timeline`、`Deals`、`Notes` 四个标签页、一键复制邮箱以及可交互商机阶段轨道。
5. **Companies、Deals 与 Tasks 联动页面**：基于 `EffectiveContacts` 与 `_tasks` 实时汇总公司维度管道金额、对比 `MonthlyTarget` 的月度成交进度，并支持勾选任务完成状态（`OnTasksChange`）。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- 已保存视图切换时激活下划线在标签之间平滑滑动；勾选表格行时默认工具栏与批量操作栏原地交叉淡入切换；`Deals` 页指标卡随数据变更平滑滚动计数。
- 遵循 `ArcThemeManager.MotionLevel`（或组件 `MotionLevel`）：**Full** 播放滑动指示条、交叉淡入、抽屉滑出与数字滚动动画，**Reduced** 退化为快速淡入淡出，**Off** 立即应用所有更改。

## 无障碍与键盘

- **角色与实时播报**：切页、切换视图、应用/清除筛选、批量操作、复制邮箱/CSV 以及撤销操作均通过 `role="status"`、`aria-live="polite"` 实时区域播报结果。
- **焦点恢复**：关闭工具栏筛选下拉或右侧记录属性菜单后，焦点会自动恢复至对应的触发按钮。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `Cmd+K` / `Ctrl+K` | 从工作区任意位置聚焦联系人搜索框。 |
| `ArrowDown` / `J` | 将联系人表格选中行向下移动一项。 |
| `ArrowUp` / `K` | 将联系人表格选中行向上移动一项。 |
| `Home` / `End` | 跳至当前可见联系人列表的首行或末行。 |
| `Enter` | 在窄屏视口下打开当前选中联系人的右侧详情抽屉。 |
| `Escape` | 依次关闭新建联系人弹窗、关闭已打开的下拉菜单、清空搜索文本或收起窄屏详情抽屉。 |

## API 参考

`CrmContacts` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"People"` | People 页面主标题及侧边栏主导航项名称。 |
| `Workspace` | `string` | `"Vela"` | 显示在侧边栏与面包屑中的工作区名称。 |
| `CurrentUser` | `string` | `"Ryan Sullivan"` | 当前登录用户姓名（记录备注/通话的默认作者及 `My contacts` 归属过滤依据）。 |
| `CurrentUserEmail` | `string` | `"ryan@vela.so"` | 显示在侧边栏底部账号卡片第二行的邮箱地址。 |
| `DefaultPage` | `string` | `"people"` | 初始激活页面（`"people"`、`"companies"`、`"deals"` 或 `"tasks"`）。 |
| `DefaultView` | `string` | `"all"` | 初始激活的已保存视图（`"all"`、`"mine"`、`"starred"` 或 `"cold"`）。 |
| `DefaultSelectedId` | `string?` | `null` | 非受控模式下初始选中的联系人 ID（默认取第一条）。 |
| `SelectedId` | `string?` | `null` | 受控模式下展示在右侧档案面板中的联系人 ID。 |
| `Today` | `string` | `"2026-11-12"` | 用于计算相对日期、`Going cold` 判定与任务逾期的基准 ISO 日期（`yyyy-MM-dd`）。 |
| `Currency` | `string` | `"USD"` | 商机金额与统计汇总使用的 ISO 货币代码。 |
| `Locale` | `string` | `"en-US"` | 数字与货币格式化所使用的区域设置标识。 |
| `MonthlyTarget` | `decimal` | `250000` | `Deals` 页面展示的月度已赢单（Won）目标金额。 |
| `Contacts` | `IReadOnlyList<CrmContact>?` | `null` | 受控联系人列表，通常与 `OnContactsChange` 配合使用。 |
| `DefaultContacts` | `IReadOnlyList<CrmContact>?` | `null` | 非受控模式下的初始联系人数据（默认加载 Vela 示例数据集）。 |
| `DefaultTasks` | `IReadOnlyList<CrmTask>?` | `null` | 展示在侧边栏 Follow ups 与 `Tasks` 页面的初始跟进任务列表。 |
| `Owners` | `IReadOnlyList<CrmOwner>?` | `null` | 可用于筛选、指派与头像展示的客户负责人列表。 |
| `Stages` | `IReadOnlyList<string>` | `4 items` | 按顺序排列的商机管道阶段名称，最后一项计为已赢单。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 可选的局部动效强度覆盖。 |
| `OnContactsChange` | `Action<IReadOnlyList<CrmContact>>?` | `null` | 联系人数据发生任何增删改后触发，传出最新完整列表。 |
| `OnSelectedChange` | `Action<string>?` | `null` | 选中的联系人 ID 发生变化时触发。 |
| `OnTasksChange` | `Action<IReadOnlyList<CrmTask>>?` | `null` | 新增跟进任务或切换任务完成状态时触发。 |
| `OnReady` | `Action<CrmContacts>?` | `null` | 组件首次挂载完成后触发一次，用于编程控制或测试检查。 |
| `Class` | `string?` | `null` | 合并到外层根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配特性集合。 |
| `ActivePage` | `string` | `not extracted` | 只读当前激活页面（`"people"`、`"companies"`、`"deals"` 或 `"tasks"`）。 |
| `ActiveRecordTab` | `string` | `not extracted` | 只读右侧档案面板当前标签页（`"overview"`、`"timeline"`、`"deals"` 或 `"notes"`）。 |
| `ActiveView` | `string` | `not extracted` | 只读当前激活的已保存视图（`"all"`、`"mine"`、`"starred"` 或 `"cold"`）。 |
| `CheckedIds` | `IReadOnlyCollection<string>` | `not extracted` | 只读当前已勾选用于批量操作的联系人 ID 集合。 |
| `CurrentContacts` | `IReadOnlyList<CrmContact>` | `not extracted` | 只读工作区当前生效的联系人列表。 |
| `CurrentSelectedId` | `string?` | `not extracted` | 只读当前右侧面板正在展示的联系人 ID。 |
| `CurrentTasks` | `IReadOnlyList<CrmTask>` | `not extracted` | 只读当前跟进任务列表。 |
| `LastCopiedCsv` | `string?` | `not extracted` | 只读最近一次批量复制生成的 CSV 文本，无记录时为 `null`。 |
| `LastCopiedEmail` | `string?` | `not extracted` | 只读最近一次从档案面板复制的邮箱地址，无记录时为 `null`。 |
| `NarrowSidebarOpen` | `bool` | `not extracted` | 只读标志，指示窄屏侧边栏遮罩是否打开。 |
| `NewPersonModalOpen` | `bool` | `not extracted` | 只读标志，指示 `+ Add person` 新建联系人弹窗是否打开。 |
| `OwnerFilter` | `string` | `not extracted` | 只读当前负责人筛选条件（`"all"` 或具体负责人姓名）。 |
| `RecordPanelWidth` | `int` | `not extracted` | 只读当前停靠右侧档案面板的像素宽度（`300`–`540`）。 |
| `RecordSheetOpen` | `bool` | `not extracted` | 只读标志，指示窄屏档案抽屉是否打开。 |
| `SearchQuery` | `string` | `not extracted` | 只读当前搜索过滤文本。 |
| `SortDir` | `int` | `not extracted` | 只读当前排序方向（`1` 为升序，`-1` 为降序）。 |
| `SortKey` | `string` | `not extracted` | 只读当前表格排序列键。 |
| `StatusFilter` | `string` | `not extracted` | 只读当前状态筛选条件（`"all"` 或具体状态标签）。 |
| `ToastText` | `string?` | `not extracted` | 只读当前提示条消息文本，无提示时为 `null`。 |

## 配套类型

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整弹簧物理效果与平滑过渡动画。 |
| `Reduced` | `1` | 减弱动效：仅保留快速淡入淡出，取消缩放与拉伸弹簧。 |
| `Off` | `2` | 关闭所有动效，状态变更立即生效。 |

### `CrmActivity`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 时间线活动记录稳定唯一 ID。 |
| `Kind` | `string` | `—` | 活动类型（例如 `"note"`、`"call"`、`"email"` 或 `"deal"`）。 |
| `Title` | `string` | `—` | 展示在时间线行中的活动标题。 |
| `At` | `string` | `—` | 可读时间标签（例如 `"2:15 PM"`）。 |
| `Body` | `string?` | `null` | 可选的详细备注或通话纪要正文。 |
| `Author` | `string?` | `null` | 可选的记录创建人姓名。 |
| `Date` | `string?` | `null` | 可选的 ISO 日期字符串，用于按天分组时间线。 |
| `Via` | `string?` | `null` | 可选的沟通渠道或来源附注（如 `"Email"` 或 `"Zoom"`）。 |

### `CrmContact`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 联系人稳定唯一标识符。 |
| `Name` | `string` | `—` | 显示在表格与面板页头的联系人姓名。 |
| `Role` | `string` | `—` | 联系人职位或角色。 |
| `Company` | `string` | `—` | 所属公司名称，用于表格展示与 `Companies` 页聚合分组。 |
| `Email` | `string` | `—` | 支持一键复制的联系人邮箱地址。 |
| `Phone` | `string` | `—` | 联系人电话号码。 |
| `Location` | `string` | `—` | 联系人所在城市或地区。 |
| `Owner` | `string` | `—` | 归属的销售负责人，对应 `Owners` 中的记录。 |
| `Tag` | `string` | `—` | 生命周期状态标签（例如 `"Lead"`、`"Active"` 或 `"Prospect"`）。 |
| `LastContact` | `string` | `—` | 格式化的最近互动时间文案。 |
| `Deals` | `IReadOnlyList<CrmDeal>` | `—` | 关联的销售商机列表。 |
| `Activity` | `IReadOnlyList<CrmActivity>` | `—` | 展示在 `Timeline` 与 `Notes` 标签页中的活动时间线。 |
| `Avatar` | `string?` | `null` | 可选的头像图片链接或标识。 |
| `LastContactAt` | `string?` | `null` | 可选的 ISO 日期（`yyyy-MM-dd`），用于准确排序与 `Going cold` 识别。 |
| `Starred` | `bool` | `false` | 是否标记为星标收藏（归入 `Favorites` 视图）。 |
| `Brand` | `string?` | `null` | 可选的公司品牌图标键。 |
| `Domain` | `string?` | `null` | 可选的公司官网域名，展示在 `Companies` 页面中。 |
| `Source` | `string?` | `null` | 可选的线索获取渠道（例如 `"Inbound web"` 或 `"Referral"`）。 |

### `CrmDeal`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 商机稳定唯一标识符。 |
| `Name` | `string` | `—` | 显示在档案面板与 `Deals` 页中的商机名称。 |
| `Amount` | `decimal` | `—` | 按 `Currency` 格式化的商机金额。 |
| `Stage` | `int` | `—` | 对应 `CrmContacts.Stages` 的从零开始阶段索引。 |
| `CloseDate` | `string?` | `null` | 可选的预计或实际成单日期文案。 |

### `CrmOwner`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | 客户负责人显示姓名。 |
| `Avatar` | `string?` | `null` | 可选的头像图片链接或缩写标识。 |

### `CrmTask`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 跟进任务稳定唯一 ID。 |
| `Title` | `string` | `—` | 显示在侧边栏 Follow ups 与 `Tasks` 页面的任务描述。 |
| `ContactId` | `string` | `—` | 关联的 `CrmContact` 联系人 ID。 |
| `Due` | `string` | `—` | ISO 截止日期（`yyyy-MM-dd`），用于与 `Today` 比对标出逾期项。 |
| `Done` | `bool` | `false` | 通过复选框切换的任务完成状态。 |

## 相关组件

- [Team directory](/arc/team-directory)：带组织架构拖拽调整与休假审批的公司成员目录。
- [Data grid](/arc/data-grid)：通用的高性能数据网格组件。
- [Record editor](/arc/record-editor)：聚焦单条记录编辑的基础区块。
- [Table](/arc/table)：轻量级结构化数据表格组件。

## 源码

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/PeopleCustomers/CrmContacts.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Screens`

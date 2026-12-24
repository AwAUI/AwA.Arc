---
title: "语义缩放"
summary: "一张支持 1× 至 53× 连续缩放的组织架构地图：从团队、项目逐级深入到单个任务及其可勾选清单，每一缩放层级自动显露新细节，并配备面包屑、小地图与 7 站式自动导览。"
---

<Demo name="Semantic zoom" />

## 何时使用

`SemanticZoom` 将整套组织架构（`SemanticTeam` → `SemanticProject` → `SemanticTask` 及实时任务清单）绘制在支持 `1×`–`53×` 连续缩放的无限画布上。与简单的几何放大不同，9 个平滑的细节层级（LOD）会随缩放倍率渐进交叉显现：总览视图呈现团队分区与按状态着色的任务色块；拉近后浮现团队元数据、项目标题、健康状态、截止日期与人员圆点；深入任务级别后则展开完整任务卡与可点击勾选的清单项，并实时联动重算项目与团队完成度。左上角面包屑、左下角可拖拽小地图、可选右侧检查器以及 7 站式 van Wijk 自动导览让深层探索始终不迷失方向。

- **管理层项目组合总览**：从全公司视角出发，飞入存在告警或进度滞后的团队，再一键深入阻塞任务查看原因。
- **版本发布就绪地图**：把各发布轨道、子工作流与上线检查清单铺陈在同一张空间地图上。
- **汇报演示自动导览**：设置 `AutoStartTour = true` 或点击 `"▶ Guided tour"` 启动 7 站式 van Wijk 镜头导览；任意拖拽、点击或滚轮缩放都会立即把控制权交还给演示者。
- **协同规划核对**：直接在画布深层缩放态或同步 `SidePanel` 中勾选清单项，即时观察百分比汇总刷新。

## 何时不用

- **逐行浏览极深层级的文本树**：若主要诉求是按文本行展开折叠任意层级，请使用 [Tree view](/arc/tree-view)。
- **按属性聚合的扁平群体**：`SemanticZoom` 依赖团队→项目→任务的嵌套容器结构；按属性分簇请使用 [Customer galaxy](/arc/customer-galaxy)。
- **跨数十个项目的表格排序对比**：需要同时对多列数据排序或过滤请使用 [Data grid](/arc/data-grid) 或 [Table](/arc/table)。
- **极小侧边栏小部件**：连续缩放地图需要充足的画布空间（`360px`–`480px` 高度）以供平移和缩放。

## 用法

安装 `AwAUI.Arc.Blocks.Analytics`，并在应用启动时注册 Arc 主题令牌与分析区块控件：

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Blocks

<SemanticZoom Title="Harbor Line Transit"
              Subtitle="Zoom from the organization down to every team, project, task, and live checklist."
              SidePanel="true" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var orgMap = new SemanticZoom
{
    Title = "v3.0 Launch readiness map",
    Subtitle = "Zoom from release tracks down to launch blockers and checklists.",
    SidePanel = true,
    Teams =
    [
        new("web", "Web & Docs", "Marketing site, interactive docs, and changelog.", 8, 82, 0,
        [
            new("p-site", "Launch Microsite", "Clara V.", 90,
            [
                new("lt1", "Interactive hero canvas", "Clara V.", "Done", 5),
                new("lt2", "Pricing FAQ audit", "Theo M.", "In Review", 3),
            ], "Public launch microsite and interactive showcase."),
        ], "Clara V."),
    ],
};
```

### 示例

#### 自动导览

设置 `AutoStartTour="true"`（或调用 `ToggleTour()`）启动 7 站式 van Wijk 自动飞行导览，从团队一路深入单个任务清单再退回全局；任何手动拖拽、点击或缩放都会立即中止导览。

<Demo name="Guided tour" />

#### 侧边检查面板

设置 `SidePanel="true"` 在画布右侧停靠 `244px` 同步检查面板，随当前聚焦层级列出下属团队、项目、任务或可交互清单。

<Demo name="Side panel" />

#### 自定义数据 · 版本发布地图

向 `Teams` 传入任意 `IReadOnlyList<SemanticTeam>` 层级数据，即可自动完成容器排版、任务色块生成与清单联动。

<Demo name="Your data · Release launch map" />

#### 窄容器适配

开启 `CompactLayout="true"` 会将舞台高度收紧为 `360px` 并隐藏侧边面板，确保小屏下画布依然宽敞。

<Demo name="Narrow container" />

### 结构与状态

1. **头部标题区**：展示 `Title` 与 `Subtitle`。
2. **无限缩放画布（`DrawingSurface`）**：绘制多尺度无限背景点阵（`96 · 4^n · k`，带不透明项目卡片遮挡剔除）、团队分区、批量绘制人员头像圆点的项目卡片，以及从任务色块到完整清单的 9 层 LOD 细节。
3. **左上角面包屑胶囊**：实时追踪当前聚焦节点的路径（`组织 › 团队 › 项目 › 任务`），点击任意祖先层级即可飞回。
4. **右上角导览按钮**：切换 `"▶ Guided tour"` 与 `"■ Stop tour"`。
5. **左下角小地图（`148 × 92`）**：复用保留模式 `DisplayList` 绘制静态组织轮廓，并叠加实时强调色视口框，支持点击与拖拽定位。
6. **右下角缩放控制栏**：提供 `−`、实时倍率读数（`1.0×`–`53.0×`）、`+` 与 `Fit` 按钮。
7. **可选侧边检查面板（`SidePanel = true`）**：与 `_focusedBox` 双向同步，可在面板中直接导航子节点或勾选任务清单项。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`

## 动效

- **van Wijk 缩放平移飞行路径**：调用 `FlyToTeam`、`FlyToProject`、点击节点或运行自动导览时，相机沿 van Wijk 曲线（`460 + 380·S ms`，`cubic-bezier(.65,0,.35,1)`）先拉远后平移再俯冲聚焦目标区域。
- **LOD 渐进显现与作用域暗化**：9 个 LOD 图层及聚焦暗化（`TeamDim`、`ProjectDim`）随缩放倍率以约 `140ms` 时间常数平滑过渡；拖拽平移带有释放惯性（`×0.941/frame`）与缩放极限橡皮筋回弹。
- **减弱与关闭模式**：遵循 `MotionLevel` 与 `ArcThemeManager.MotionLevel`，直接跳转相机位置、导览停靠点与 LOD 可见性，不运行连续插值帧循环。

## 无障碍与键盘

- 主地图 `DrawingSurface` 支持键盘聚焦（`tabindex="0"`），面包屑节点、导览按钮、缩放栏按钮与侧边面板行和清单按钮均为标准 `<button type="button">`。
- 项目健康度（`"On track"`、`"At risk"`、`"Off track"`）与任务状态（`"Done"`、`"In Review"`、`"In Progress"`、`"Blocked"`）在项目头部、任务胶囊与侧边面板中同时使用语义色彩和清晰文字标签。
- 在画布或侧边面板勾选清单项后，两者状态与项目/团队完成度百分比立即保持一致。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `+` / `=` | 将组织架构画布放大 `1.5×`。 |
| `-` / `_` | 将组织架构画布缩小 `1.5×`。 |
| `0` / `Home` | 清除聚焦并飞回完整组织总览（`FitAll`）。 |
| `Escape` | 若导览正在运行则先停止导览；否则退回上一级父节点或全局总览。 |
| `Tab` / `Enter` | 在面包屑、导览按钮、缩放控制栏与侧边面板项间移动焦点并激活。 |

## API 参考

`SemanticZoom` 的公开属性与方法（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Harbor Line Transit"` | 显示在头部和面包屑根节点的组织名称。 |
| `Subtitle` | `string` | `"Zoom from the organization down to every team, project, task, and live checklist."` | 显示在主标题下方的说明文字。 |
| `Teams` | `IReadOnlyList<SemanticTeam>` | `DefaultTeams (5)` | 团队、项目与任务层级数据（默认 5 个团队、22 个项目、约 150 项任务）。 |
| `AutoStartTour` | `bool` | `false` | 是否在挂载后自动启动 7 站式 van Wijk 导览飞行。 |
| `SidePanel` | `bool` | `false` | 在非紧凑模式下是否于画布右侧展示 `244px` 检查面板。 |
| `CompactLayout` | `bool` | `false` | 开启紧凑模式：将舞台高度设为 `360px` 并隐藏侧边面板。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 为当前组件实例覆盖全局 `ArcThemeManager.MotionLevel`。 |
| `OnReady` | `Action<SemanticZoom>?` | `null` | 挂载就绪回调，便于宿主触发导览或命令式飞行。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |

### 命令式方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| `FlyToTeam` | `void FlyToTeam(string teamId)` | 停止导览并沿 van Wijk 曲线飞入匹配的团队分区。 |
| `FlyToProject` | `void FlyToProject(string teamId, string projectId)` | 停止导览并飞入指定项目卡片，使任务卡片交叉淡入。 |
| `FitAll` | `void FitAll()` | 停止导览、清除聚焦并平滑退回 `1×` 组织总览。 |
| `ToggleTour` | `void ToggleTour()` | 启动或停止 7 站式 van Wijk 自动导览。 |

## 配套类型

### `SemanticTeam`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 团队唯一标识符，供 `FlyToTeam` 定位。 |
| `Name` | `string` | `—` | 显示在画布分区、面包屑及侧边面板中的团队名称。 |
| `Description` | `string` | `—` | 聚焦团队时显示在侧边面板的团队简介。 |
| `Headcount` | `int` | `—` | 团队人员规模元数据。 |
| `VelocityPts` | `int` | `—` | 团队迭代速率点数元数据。 |
| `ActiveAlerts` | `int` | `—` | 团队当前活跃告警数量。 |
| `Projects` | `IReadOnlyList<SemanticProject>` | `—` | 归属该团队分区内的项目列表。 |
| `Lead` | `string` | `"Team Lead"` | 显示在团队信息行中的团队负责人姓名。 |

### `SemanticProject`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 项目唯一标识符，供 `FlyToProject` 定位。 |
| `Name` | `string` | `—` | 显示在项目卡片、面包屑与侧边面板中的项目名称。 |
| `Owner` | `string` | `—` | 项目负责人姓名，同步计入项目参与人列表。 |
| `ProgressPct` | `int` | `—` | 初始完成进度百分比（`0`–`100`），随清单勾选动态更新。 |
| `Tasks` | `IReadOnlyList<SemanticTask>` | `—` | 随缩放层级显示为色块、磁贴或详情清单的任务集合。 |
| `Description` | `string` | `""` | 可选的项目补充说明。 |

### `SemanticTask`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 任务唯一标识符。 |
| `Title` | `string` | `—` | 在中等与深层缩放态展示的任务标题。 |
| `Assignee` | `string` | `—` | 任务负责人姓名，显示在详情卡与侧边面板中。 |
| `Status` | `string` | `—` | 任务状态（`"Done"`、`"In Review"`、`"In Progress"`、`"Blocked"` 或 `"Todo"`），决定色块颜色与初始清单完成度。 |
| `Points` | `int` | `—` | 任务故事点估算值，随截止日期一并展示。 |

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 van Wijk 飞行曲线、惯性平移、LOD 渐变与自动导览过渡。 |
| `Reduced` | `1` | 减弱动效：镜头飞行、导览停靠点与 LOD 显示直接跳转切换。 |
| `Off` | `2` | 关闭动效：所有缩放、飞行与聚焦状态变更立即完成。 |

## 相关组件

- [Tree view](/arc/tree-view)：按行展开折叠任意深度的标准树形控件。
- [Customer galaxy](/arc/customer-galaxy)：按属性聚簇的 2,400 客户星系画布浏览器。
- [Activity terrain](/arc/activity-terrain)：一周 7×24 小时三维活动地形图与俯视热力图。
- [Revenue globe](/arc/revenue-globe)：带有大圆支付弧线与 24 小时 UTC 回放的全球营收地球。
- [Layout morph](/arc/layout-morph)：同一组卡片在网格、瀑布流、列表、堆叠、轮播与螺旋间切换。
- [Breadcrumb](/arc/breadcrumb)：独立的层级路径面包屑导航原语。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/SemanticZoom.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`

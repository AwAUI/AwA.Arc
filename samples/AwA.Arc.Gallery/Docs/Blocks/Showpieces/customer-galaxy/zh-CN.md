---
title: "客户星系"
summary: "把每位客户绘制为一颗星点：面积随月度经常性收入变化，颜色表示健康度，整体如星系般旋转；支持分组聚簇、镜头飞入与实时汇总统计。"
---

<Demo name="Customer galaxy" />

## 何时使用

`CustomerGalaxy` 在保留式画布上把数千名客户账户绘制成发光星点：圆点面积随月度经常性收入（`MrrUsd`）增长，颜色映射账户健康度（`Growing`、`Steady`、`Cooling`、`At risk`）。在默认的 `"all"` 总览视图中，账户排布为倾斜的双臂螺旋星系（开启 `AutoRotate` 时以 `0.028 rad/s` 缓缓旋转，指针悬停即平稳暂停）。切换分组模式后，每颗星点沿错峰游走与顺时针旋涡弹簧飞入按向日葵螺旋紧密排布的 `Plan`、`Region`、`Health` 或 `Industry` 簇群，同时摘要面板实时汇总当前范围的 MRR、簇占比与头部大客户。

- **客户成功周会复盘**：按 `health` 分组并双击或点击 `"At risk"` 簇行，快速聚焦高风险大额续约客户，悬停即可查看 `Owner` 负责人与备注。
- **管理层营收评审**：按 `plan` 分组对比 `Solo`、`Team`、`Business` 与 `Corporate` 各档位的 MRR 集中度及客户数量。
- **区域销售分布观察**：按 `region` 分组并调用 `FlyToCluster` 飞入指定大区，从最大账户开始自上而下排查。
- **看板与董事会总览**：在总览视图开启 `AutoRotate = true`，让旋转星系与健康度分布、总 MRR 与大客户列表一屏呈现。

## 何时不用

- **只有少数几个分类数值**：星系在数十到数千个账户时最具洞察价值；若只有 5 个汇总分类，请改用 [Bar chart](/arc/bar-chart) 或 [Donut chart](/arc/donut-chart)。
- **需要横向对比多个账户字段**：画布一次仅聚焦展示单颗星点的提示卡；如需排序、筛选和多列对比请使用 [Data grid](/arc/data-grid) 或 [Table](/arc/table)。
- **展示时间序列趋势**：星系反映的是当前截面快照；月度或季度走势请使用 [Line chart](/arc/line-chart) 或 [Streamgraph](/arc/streamgraph)。
- **严格按面积比例切分整体**：圆形向日葵排布会保留空隙；需要无空隙的精确面积比例请使用 [Treemap](/arc/treemap) 或 [Waffle chart](/arc/waffle-chart)。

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

<CustomerGalaxy Title="Customer galaxy"
                Subtitle="2,400 accounts sized by monthly revenue and colored by health."
                InitialGroupMode="all"
                AutoRotate="true"
                SidePanel="true" />
```

### C# 示例

```csharp
using AwA.Arc.Blocks;

var galaxy = new CustomerGalaxy
{
    Title = "Strategic renewals",
    Subtitle = "Focused executive book of enterprise accounts.",
    Customers =
    [
        new("s1", "Orbital Health", "Corporate", "Growing", 480_000, 620, 0, 0, "Aurora", "Biotech", "Ada Abernathy", "Second team onboarded"),
        new("s2", "Aether Bank", "Corporate", "Steady", 410_000, 540, 0, 0, "Meridian", "Banking", "Bruno Castellan", "Quarterly review done"),
        new("s3", "Boreal Energy", "Corporate", "At risk", 295_000, 360, 0, 0, "Highlands", "Analytics", "Dario Eastbrook", "Renewal in 12 days"),
    ],
    InitialGroupMode = "plan",
    SidePanel = true,
};
```

### 示例

#### 簇群视图

设置 `InitialGroupMode="plan"` 直接按套餐维度聚簇展示，每个簇配备不重叠向日葵圆盘与双行浮动簇标题。

<Demo name="Clusters" />

#### 聚焦单个簇群

同时设置 `InitialGroupMode="region"` 与 `InitialFocusCluster="Meridian"`，挂载时即飞入目标区域簇，其余簇暗化为背景，总计面板同步切换为该区域口径。

<Demo name="Focused cluster" />

#### 侧边面板布局

设置 `SidePanel="true"` 将总 MRR、分组明细和前 5 大客户停靠在 `440px` 高的星系舞台右侧 `260px` 边栏中。

<Demo name="Side panel" />

#### 自定义数据 · 战略大客户

通过 `Customers` 传入任意 `IReadOnlyList<GalaxyCustomer>` 集合，自动保留螺旋排布、旋涡形变与 `1×`–`9×` 平移缩放。

<Demo name="Your data · Strategic accounts" />

#### 窄容器适配

启用 `CompactLayout = true` 时，合计数据、分组明细与大客户列表会在 `360px` 舞台下方以单列堆叠。

<Demo name="Narrow container" />

### 结构与状态

1. **顶部标题与分组切换器**：展示 `Title`、`Subtitle` 以及包含 `"all"`、`"plan"`、`"region"`、`"health"` 和 `"industry"` 的 `SegmentedControl`。
2. **星系舞台（`DrawingSurface`）**：按半径分桶批量调用 `FillCircles` 绘制数千颗星点，并在静止时通过保留模式 `DisplayList` 缓存实现 O(1) 重放。包含簇标题/副标题、悬停提示卡（`MrrUsd/mo · Tier · Owner` 与 `HealthBand`）、左下角手势提示胶囊、聚焦时左上角的 `"← Show all"` 返回按钮，以及右下角缩放栏（`−`、实时倍率读数、`+`、`Fit`）。
3. **健康度图例**：舞台下方列出 `Growing`、`Steady`、`Cooling` 与 `At risk` 四种健康状态色点及对应账户数。
4. **合计与明细面板**：展示当前范围 MRR 与账户总数、可点击飞入的分组行（含 MRR 与占比百分比），以及可点击聚焦的头部前 5 名客户列表。

### 设计令牌

本组件及其样式表引用的令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **星系自转（`AutoRotate`）**：在 `ArcMotionLevel.Full` 下以 `0.028 rad/s` 缓缓旋转双臂螺旋，指针进入舞台时平滑减速停稳。
- **旋涡聚簇形变**：调用 `SetGroupMode` 切换分组维度时，星点按错峰游走与顺时针旋涡弹簧（`ShowpieceCamera2D`）飞入各自向日葵簇位。
- **相机飞入与缩放**：双击簇圆盘或点击明细行将平滑飞入对应簇并暗化兄弟簇；滚轮、快捷键或按钮支持 `1×`–`9×` 锚定缩放及边缘橡皮筋回弹。
- **减弱与关闭模式**：遵循 `MotionLevel` 与 `ArcThemeManager.MotionLevel`，关闭环境自转并使分组切换、暗化与镜头定位直接到位。

## 无障碍与键盘

- `DrawingSurface` 舞台可接收键盘焦点（`tabindex="0"`），顶部分组 `SegmentedControl`、右下角缩放按钮、`"← Show all"` 返回按钮、分组明细行与大客户行均为标准可聚焦按钮。
- 分组切换、聚焦簇变更与账户选中结果会通过内置 `BlockAnnouncer`（`role="status"`、`aria-live="polite"`）实时播报，便于辅助技术读取上下文。
- 健康状态不单独依赖颜色表达：图例带文本标签与计数，悬停详情卡同时展示 `HealthBand` 文本状态与负责人信息。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `+` / `=` | 将星系舞台视角放大 `1.6×`。 |
| `-` / `_` | 将星系舞台视角缩小 `1.6×`。 |
| `0` / `Home` / `Escape` | 清除簇聚焦与客户选中并重置视角至全局适配（`ResetView`）。 |
| `Tab` | 在分组切换器、星系舞台、缩放栏、分组行与头部客户行之间依次移动焦点。 |

## API 参考

`CustomerGalaxy` 的公开属性与方法（继承自 `AwAUI.UI.Component`）：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `"Customer galaxy"` | 显示在区块顶部的主标题。 |
| `Subtitle` | `string` | `"2,400 accounts sized by monthly revenue and colored by health."` | 显示在主标题下方的副标题说明。 |
| `Customers` | `IReadOnlyList<GalaxyCustomer>` | `DefaultCustomers (2,400)` | 待绘制的客户账户集合（默认示例含 2,400 个账户，约 $6M MRR）。 |
| `InitialGroupMode` | `string` | `"all"` | 初始分组模式：`"all"`、`"plan"`、`"region"`、`"health"` 或 `"industry"`。 |
| `InitialFocusCluster` | `string?` | `null` | 可选的挂载后立即飞入聚焦的簇名称或键值。 |
| `AutoRotate` | `bool` | `false` | 是否在总览视图启用 `0.028 rad/s` 轻柔自转（指针悬停自动暂停）。 |
| `SidePanel` | `bool` | `false` | 是否在舞台右侧以 `260px` 边栏并排显示总计与明细。 |
| `CompactLayout` | `bool` | `false` | 是否强制采用适合窄容器的舞台下方单列堆叠布局。 |
| `MotionLevel` | `ArcMotionLevel?` | `null` | 为当前组件实例覆盖全局 `ArcThemeManager.MotionLevel`。 |
| `OnReady` | `Action<CustomerGalaxy>?` | `null` | 组件挂载完成后的回调，便于外部持有引用并调用命令式方法。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发到根元素的未匹配特性集合。 |
| `ActiveGroupMode` | `string` | `"all"` | 只读属性，返回当前激活的分组模式键。 |

### 命令式方法

| 方法 | 签名 | 说明 |
| --- | --- | --- |
| `SetGroupMode` | `void SetGroupMode(string mode)` | 在 `"all"`（或 `"galaxy"`）与 `"plan"`、`"region"`、`"health"`、`"industry"` 之间形变切换。 |
| `FlyToCluster` | `void FlyToCluster(string name, int index = -1)` | 平滑飞入指定名称的簇并暗化其他簇。 |
| `SelectCustomer` | `void SelectCustomer(string id)` | 按 `Id` 选中客户账户并将镜头缩放到至少 `3×` 聚焦显示。 |
| `ResetView` | `void ResetView()` | 清除簇聚焦与客户选中状态，将视角重置为全局适配（`1×`）。 |

## 配套类型

### `GalaxyCustomer`（record）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 客户唯一标识符，用于选中与快速检索。 |
| `Name` | `string` | `—` | 显示在提示卡及大客户列表中的客户名称。 |
| `Tier` | `string` | `—` | 订阅套餐档位（如 `"Solo"`、`"Team"`、`"Business"`、`"Corporate"`）。 |
| `HealthBand` | `string` | `—` | 健康度分级标签（`"Growing"`、`"Steady"`、`"Cooling"` 或 `"At risk"`）。 |
| `ArrUsd` | `double` | `—` | 年经常性收入（美元），用于推导 `MrrUsd` 与星点半径。 |
| `Seats` | `int` | `—` | 账户已购席位数。 |
| `AngleRad` | `double` | `—` | 可选初始螺旋角度（弧度，传入 `0` 由布局引擎自动分配）。 |
| `RadiusNorm` | `double` | `—` | 可选归一化径向坐标（传入 `0` 由布局引擎按 MRR 排布）。 |
| `Region` | `string` | `"Aurora"` | 所属大区名称，用于 `"region"` 聚簇。 |
| `Industry` | `string` | `"Analytics"` | 所属行业分类，用于 `"industry"` 聚簇。 |
| `Owner` | `string` | `"Self-serve"` | 客户负责人姓名，显示在悬停详情卡中。 |
| `Note` | `string` | `"Usage steady"` | 简短状态备注，随客户详情一并展示。 |
| `MrrUsd` | `double` | `ArrUsd / 12.0` | 只读计算属性，月度经常性收入（`ArrUsd / 12.0`）。 |

### `ArcMotionLevel`（enum）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整旋涡弹簧形变、星系自转与镜头飞行过渡。 |
| `Reduced` | `1` | 减弱动效：停止环境旋转并直接切换分组与镜头位置。 |
| `Off` | `2` | 关闭动效：所有分组、聚焦与缩放变更瞬时完成。 |

## 相关组件

- [Activity terrain](/arc/activity-terrain)：一周 7×24 小时三维活动地形图与俯视热力图。
- [Revenue globe](/arc/revenue-globe)：带有大圆支付弧线与 24 小时 UTC 回放的全球营收地球。
- [Semantic zoom](/arc/semantic-zoom)：支持 1×–53× 连续缩放的组织地图与任务清单。
- [Layout morph](/arc/layout-morph)：在网格、瀑布流、列表、堆叠、三维轮播与螺旋间切换的卡片画廊。
- [Exploded view](/arc/exploded-view)：可逐层展开的三维屏幕结构展示区块。
- [Data grid](/arc/data-grid)：适合多列排序、筛选与逐行对比的表格组件。

## 源码

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/CustomerGalaxy.cs`
- NuGet 包：`AwAUI.Arc.Blocks.Analytics`

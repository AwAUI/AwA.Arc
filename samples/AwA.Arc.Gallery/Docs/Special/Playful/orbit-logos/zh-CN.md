---
title: "集成轨道"
summary: "双层反向旋转的品牌徽章轨道：中心展示产品标识，点击任意集成标志即可生长出交互式详情卡片。"
---

<Demo name="OrbitLogos" />

## 何时使用

`OrbitLogos` 将产品可接入的生态工具排布在两条反向缓慢旋转的同心细线轨道上（内环顺时针 64 秒一圈，外环逆时针 88 秒一圈），环绕中央的产品主标志。当指针或键盘焦点进入舞台、选定筛选分类或打开某项集成时，轨道会经由临界阻尼弹簧平缓停驻；点选任意徽章后，它会旋转停靠在详情面板一侧，从中心延伸出强调色连接线，并展开包含描述、连接状态、文档入口与异步 `ConnectHandler` 连接流程的详情卡片。

- **集成生态展示与官网首屏**：以生动且克制的方式展现产品生态规模，同时支持访客逐一查看细节。
- **应用内集成目录页**：借助带滑动高亮胶囊的分类筛选栏浏览工具，并在同一视图内完成连接操作。
- **产品发布或合作伙伴页面**：一眼呈现产品可协同工作的全部服务与平台。

## 何时不用

- **仅用于背书的静态品牌墙**：如果访客无需点开单个标志查看说明，使用静态网格或 [Logo marquee](/arc/logo-marquee) 更为轻量。
- **数十项以上的大型可搜索目录**：超过约二十余个标志后两条圆环会显得拥挤，用户更需要关键字筛选；请使用配合 [Search box](/arc/search-box) 的 [Table](/arc/table) 或 [Filter toolbar](/arc/filter-toolbar)。
- **需要固定顺序或横向对比的信息列表**：轨道持续旋转，条目没有固定坐标；请改用 [Card](/arc/card) 或 [Hover card](/arc/hover-card)。

## 用法

安装 `AwAUI.Arc.Special`，并在应用启动时注册 Arc 主题令牌与 Special Motion 控件：

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式示例

```xml
@using AwA.Arc.Special

<OrbitLogos Label="Integrations"
            DefaultSelected="vercel"
            Logos="@_logos"
            ConnectHandler="@HandleConnectAsync" />
```

### C# 示例

```csharp
using AwA.Arc.Special;

var orbit = new OrbitLogos
{
    Label = "Integrations",
    DefaultSelected = "vercel",
    Speed = 1.0,
    Logos =
    [
        new OrbitLogo(
            Id: "vercel",
            Name: "Vercel",
            Monogram: "V",
            Category: "Dev",
            Description: "Comments preview links on pull requests.",
            Connected: true,
            Ring: 0,
            IconPath: "m12 1.608 12 20.784H0Z"),
        new OrbitLogo(
            Id: "slack",
            Name: "Slack",
            Monogram: "S",
            Category: "Comms",
            Description: "Posts deploy alerts to your channels.",
            Connected: false,
            Ring: 1,
            Href: "https://example.com/docs/slack"),
    ],
    ConnectHandler = async logo => await integrationsApi.ConnectAsync(logo.Key),
};
```

### 结构与图形标记

1. **中心圆盘**：默认渲染四芒强调色星形徽标；传入 `Center`（`Node?`）或显式设置 `CenterLabel` 时可替换为自定义标志或文字。
2. **双层同心圆环**：通过保留式 `DrawingSurface` 绘制，线条颜色由 `RingColor`（默认 `--arc-border-subtle`）控制。每个 `OrbitLogo` 支持 `IconSvg`（`SvgDocument`）、24×24 网格的 SVG `IconPath` 路径或退回至 `Monogram` 首字母；单色路径跟随 `--arc-foreground`，设置 `Color` 则渲染品牌专属色调。
3. **分类筛选胶囊栏**：当 `Logos` 中包含非空 `Category` 时自动显示，首项为 `AllLabel`（`"All"`）。选中分类后，匹配徽章会转向详情一侧，其余徽章淡化至 30% 不透明度，方向键仅在当前分类内步进。
4. **连接线与详情卡片**：`ConnectorColor`（默认 `--arc-accent`）从中心圆盘生长至停靠徽章，详情卡片展示连接状态徽标、说明文案、`Docs` 文档按钮（触发 `OnOpenDocs`）及 `Connect` 按钮（调用 `ConnectHandler`）。

### 选择与连接流程

- **受控与非受控选择**：`DefaultSelected` 指定首次挂载时默认打开的标志；`SelectedId` 按 `Id` 或 `Name` 双向/受控切换打开项（`null` 关闭卡片）。也可调用 `Select(int)` 与 `SelectCategory(int)` 进行命令式控制。
- **异步连接状态**：点击连接后调用 `ConnectHandler` 并将状态切换为 `"Connecting…"`；任务成功完成时标记为已连接并触发 `OnConnect(logo, true)`；任务抛出异常则提示 `"Could not connect"` 与 `"Try again"`。若未提供 `ConnectHandler`，默认执行 900 ms 模拟连接。

### 响应式布局

- 容器宽度达到 `760px` 及以上（或设置 `SideBySideOverride = true`）时，正方形轨道舞台（最大 `MaxStageSize`，默认 `460px`）与分类栏及详情卡片左右并排，选中徽章停靠在右侧（`0°`）。
- 宽度低于 `760px`（或 `SideBySideOverride = false`）时，详情卡片落于轨道下方，选中徽章停靠在底部（`90°`）。

### 设计令牌

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **轨道物理模拟**：由 AwAUI `UIClock` 驱动并直接绘制在 `DrawingSurface` 上，动画帧零 DOM 重建；指针悬停、键盘聚焦、筛选或打开卡片时，转速通过临界阻尼弹簧平滑减至静止。
- **外环让位间隙**：当外环徽章停靠至连接位时，内环自动向对应侧转出空隙，避免中心连接线穿过其他徽章。
- **卡片形变与分类胶囊**：打开卡片采用 `ArcMotionPresets.Morph` 弹簧形变，切换上下项时内容沿方向水平滑动，分类高亮药丸在标签间平滑滑移。
- **动效等级**：遵循 `MotionLevelOverride` 或 `ArcThemeManager.MotionLevel`——**Full** 运行旋转、弹簧与连线动画；**Reduced** 与 **Off** 停用待机旋转，并直接落定圆环位置、连线与卡片切换。

## 无障碍与键盘

- 每个轨道徽章均作为可切换按钮暴露给辅助技术，播报名称、分类与连接状态；悬浮名称标签仅在悬停或键盘聚焦时显示。
- 整个轨道在 `Tab` 顺序中只保留一个焦点停靠点，避免键盘用户在十余个图标间逐个穿行。
- 连接状态在详情卡片中同时以文本与图标呈现，状态变更通过 `aria-live` 礼貌区域播报（配合 `aria-label`、`aria-pressed`、`aria-hidden`）。

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 在分类胶囊、轨道当前焦点徽章与详情卡片控件之间切换焦点。 |
| `ArrowLeft` / `ArrowUp` | 移至当前分类中的上一个集成徽章（卡片打开时同步切换）。 |
| `ArrowRight` / `ArrowDown` | 移至当前分类中的下一个集成徽章（卡片打开时同步切换）。 |
| `Home` / `End` | 跳至当前分类的第一个或最后一个集成徽章。 |
| `Enter` / `Space` | 打开当前聚焦徽章的详情卡片，若已打开则关闭。 |
| `Escape` | 关闭当前详情卡片，并将焦点归还至对应徽章。 |

## API 参考

`OrbitLogos` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `AllLabel` | `string` | `"All"` | 显示全部集成的首个分类胶囊文案。 |
| `AutoPlay` | `bool` | `true` | 挂载后且未暂停/未悬停时是否自动旋转。 |
| `CenterLabel` | `string` | `"Arc"` | 中心圆盘可选文字标签；保持默认且未传 `Center` 时渲染四芒星形徽标。 |
| `ConnectorColor` | `Color?` | `null` | 中心连接线的颜色覆盖（默认使用 `--arc-accent`）。 |
| `DefaultSelected` | `string?` | `null` | 未设置 `SelectedId` 时，首次展示默认展开的徽章 `Id` 或 `Name`。 |
| `IsPaused` | `bool` | `false` | 暂停轨道自由旋转但不选中目标，适用于页面级动效开关。 |
| `Label` | `string` | `"Integrations"` | 集成列表的无障碍名称与空闲详情面板标题。 |
| `MaxStageSize` | `double` | `460` | 轨道舞台的最大正方形边长（逻辑像素）。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 单实例动效等级覆盖（默认读取 `ArcThemeManager.MotionLevel`）。 |
| `RingColor` | `Color?` | `null` | 同心圆环细线的颜色覆盖（默认使用 `--arc-border-subtle`）。 |
| `SelectedId` | `string?` | `null` | 受控的当前展开徽章 `Id` 或 `Name`，变更时自动选中或关闭卡片。 |
| `SideBySideOverride` | `bool?` | `null` | 布局覆盖：`true` 强制并排，`false` 强制上下堆叠，`null` 在 `760px` 处自动切换。 |
| `Speed` | `double` | `1` | 自由旋转速度倍率（`1` 为内环 64s 顺时针、外环 88s 逆时针；`0` 表示静止）。 |
| `Logos` | `IReadOnlyList<OrbitLogo>?` | `null` | 分布于双环的集成条目集合；为 `null` 时使用内置 14 项示例数据。 |
| `Center` | `Node?` | `null` | 放置于中心圆盘内的自定义节点（优先级高于默认星标与 `CenterLabel`）。 |
| `ConnectHandler` | `Func<OrbitLogo, Task>?` | `null` | 可选异步连接处理函数；异常时显示 `"Could not connect"` 与 `"Try again"`，为 `null` 时模拟 900 ms 连接。 |
| `OnConnect` | `Action<OrbitLogo, bool>?` | `null` | 集成的连接状态发生变化时触发。 |
| `OnOpenDocs` | `Action<OrbitLogo, string>?` | `null` | 用户点击带有 `Href` 的集成文档按钮时触发。 |
| `OnSelect` | `Action<OrbitLogo>?` | `null` | 选中某个徽章时触发。 |
| `OnSelectionChanged` | `Action<OrbitLogo?, int>?` | `null` | 选中项变化时触发，传入当前徽章与索引，关闭时传入 `(null, -1)`。 |
| `Class` | `string?` | `null` | 合并到组件根元素上的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 转发至根元素的未匹配特性字典。 |
| `SelectedIndex` | `int` | `-1` | 只读当前打开徽章的索引，未打开时为 `-1`。 |
| `SelectedLogo` | `OrbitLogo?` | `null` | 只读当前打开的 `OrbitLogo`，未打开时为 `null`。 |

公开方法：`Select(int index)`、`SelectCategory(int index)`。

## 配套类型

### `ArcMotionLevel`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整运行轨道旋转、弹簧阻尼物理与卡片形变过渡。 |
| `Reduced` | `1` | 减弱动效：关闭待机旋转与空间弹簧，直接落定圆环并简化卡片切换。 |
| `Off` | `2` | 关闭全部动效，所有状态变更立即到位。 |

### `OrbitLogo`（记录）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 用于选择匹配与连接状态追踪的稳定标识符。 |
| `Name` | `string` | `—` | 悬浮标签、无障碍名称与详情卡片中展示的名称。 |
| `Monogram` | `string` | `—` | 未提供矢量图标时绘制的后备首字母缩写。 |
| `Category` | `string` | `—` | 用于生成顶部分类筛选药丸的类别名称。 |
| `Description` | `string` | `—` | 显示在详情卡片中的单行功能说明。 |
| `Connected` | `bool` | `false` | 集成项的初始连接状态。 |
| `Ring` | `int` | `0` | 所在圆环索引（`0` 为内环，`1` 为外环）。 |
| `Color` | `Color?` | `null` | 应用于徽章图形或字母的可选品牌色。 |
| `IconPath` | `string?` | `null` | 可选的 24×24 网格 SVG 路径数据。 |
| `Href` | `string?` | `null` | 可选文档链接地址，设置后详情卡显示 Docs 按钮。 |
| `IconSvg` | `SvgDocument?` | `null` | 可选的已解析 `SvgDocument` 矢量图形。 |
| `Key` | `string` | `—` | 计算属性：非空时返回 `Id`，否则返回 `Name`。 |
| `IsConnected` | `bool` | `—` | `Connected` 属性的别名。 |

## 相关组件

- [Page curl](/arc/page-curl)：支持抓角折叠并实时渲染背面的翻页预览书册。
- [Prize wheel](/arc/prize-wheel)：带真实惯性与指针拨动弹性的抽奖转盘。
- [Spoiler dust](/arc/spoiler-dust)：以漂浮星尘遮盖内容、点击吹散揭晓的剧透遮罩。
- [Hover card](/arc/hover-card)：悬停或聚焦时展示链接或个人预览卡片。
- [Logo marquee](/arc/logo-marquee)：持续横向滚动的品牌标志跑马灯。

## 源码

- `src/AwA.Arc.Special.Motion/Playful/OrbitLogos.cs`
- NuGet 包：`AwAUI.Arc.Special`

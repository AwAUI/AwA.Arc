---
title: "向量搜索"
summary: "倾斜 2.5D 嵌入空间平面：文档按主题聚类、构建近邻图连接、沿最短路径跳转并排出 Top-K 匹配结果。"
---

<Demo name="Tilted 2.5D embedding plane & graph retrieval" />

## 何时使用

`VectorSearch` 在倾斜的 2.5D 等距嵌入平面上完整演示语义检索过程：文档卡片落入平面并折叠为按主题着色的向量点，k-NN 图索引连接最近邻与跨簇桥梁，查询语句逐字输入并投影为 16 条带符号双向柱状向量后沿垂线落入平面，搜索信号沿图最短路径跳转，最终通过扩散的椭圆高亮环点亮 `TopK` 个最相似文档、浮动相似度芯片以及右侧排序列表。适合放在 AI 搜索文档、RAG 教程和帮助中心引导页中。

- **帮助中心语义搜索落地页**：让访客理解为什么提问 `"How do I rotate a leaked API key?"` 时，即使措辞不完全一致，依然能把 `"Rotate an API key"` 和 `"Revoke a session"` 排到最前。
- **RAG 与 AI 开发者文档**：在代码片段旁可视化解释文档向量化、k-NN 索引图、查询投影与 Top-K 余弦相似度排序。
- **交互式语料库探索**：传入业务相关的 `Documents` 与 `Queries`，或让读者直接点击 2.5D 平面上的任意文档圆点即时触发 `Search(title)`。
- **知识库作者培训**：展示 `Title`、`Topic` 与隐藏 `Keywords` 如何影响聚簇位置与最终检索得分。

## 何时不用

- **回答真实用户的线上搜索请求**：内置 `VectorSearchIndex` 采用确定性的词元与字符三元组哈希，仅供教学演示，并非训练好的神经网络嵌入模型。真实检索请使用 [搜索框](/arc/search-field) 或 [展开式搜索](/arc/expanding-search) 接入你的搜索服务。
- **绘制真实可度量的业务指标**：请使用 [折线图](/arc/line-chart) 或 [柱状图](/arc/bar-chart)。
- **需要排序、筛选或导出的大型结果表**：请使用 [表格](/arc/table) 或 [数据网格](/arc/data-grid)。
- **说明文档如何采集、转换并入库**：请使用 [数据流](/arc/data-flow) 来解释检索前的摄取管道。

## 用法

安装 `AwAUI.Arc`，并在应用启动时注册 Arc 主题令牌与扩展控件：

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

未显式配置时，`VectorSearch` 默认索引 18 篇涵盖 `Billing`、`Access`、`Deploys` 三个主题的帮助文章，并在 18 秒循环内依次演示 3 个语义查询。

```xml
@using AwA.Arc

<VectorSearch TopK="3"
              Dimensions="1536"
              Controls="true"
              Speed="1" />
```

```csharp
var search = new VectorSearch
{
    TopK = 3,
    Dimensions = 1536,
    Query = "How do I configure spring physics?",
    Documents =
    [
        new("Spring physics guide", "Motion", "spring damping stiffness curve animation", IllustrationBrandMark.GitHub),
        new("Reduced motion policy", "Motion", "motion reduced off poster accessibility", IllustrationBrandMark.Notion),
        new("OKLCH color tokens", "Theming", "oklch contrast dark light theme palette", IllustrationBrandMark.Linear),
        new("NativeAOT deployment", "Runtime", "aot trimming reflection zero sourcegen", IllustrationBrandMark.GitHub),
    ],
    OnResultsChanged = (query, hits) =>
        Console.WriteLine($"'{query}' 的最佳匹配：{hits[0].Document.Title} ({hits[0].Score:0.00})"),
};
```

### 结构

1. **顶部 4 阶段交互步骤栏**（`Controls`）：包含 `Embed`、`Index`、`Query`、`Rank` 四个带进度条的阶段按钮及播放/暂停按钮。
2. **倾斜 2.5D 等距嵌入平面**（左侧主舞台）：绘制主题聚类虚线轮廓、k-NN 索引图连线（每点连接 2–3 个近邻及跨主题桥接边）、按 `Topic` 着色的文档圆点、最短路径跳跃动画以及不断扩大的 Top-K 椭圆邻域环。
3. **16 维双极向量条与查询卡片**（右上角）：展示逐字输入的查询语句、旁边的 `Dimensions`（默认 `1,536`）标签，以及实时计算的 16 柱双向向量投影。
4. **最邻近文档排序列表**（右下角）：按相似度由高到低列出 `TopK`（`1`–`5`）个命中文档、来源图标和得分。
5. **交互式点选检索**：点击平面上的任意文档圆点即可立即调用 `Search(doc.Title)` 并跳转至 `Query` 阶段；悬停圆点会通过弹簧放慢时钟并展示文档详情。

### 自定义语料库与减弱动效快照

通过 `Documents`（建议 6–24 项，支持显式指定 `[-0.92, 0.92]` 范围内的 `PlaneX`/`PlaneY`，或自动按 `Topic` 以黄金角螺旋聚类）以及 `Queries` / `Query` 定制你的业务知识库。在 `Reduced` 或 `Off` 动效下，所有散点、聚类、最短路径、连线、得分芯片与排行列表会一次性呈现，同时顶部 4 阶段步骤栏仍可点击查看各阶段定格状态。

<Demo name="Custom corpus & reduced-motion answer frame" />

### 编程式检索与阶段跳转

- 调用 `Search(string query)` 可立即嵌入并检索任意自定义查询，无需重建索引。
- 调用 `GoToStep(int stepIndex)`（`0 = Embed`、`1 = Index`、`2 = Query`、`3 = Rank`）可直接跳转到指定阶段。
- 通过 `Results`（`IReadOnlyList<VectorSearchResult>`）或订阅 `OnResultsChanged` / `ResultsChanged` 读取按相似度排序的匹配项（`Document`、`Score`、`Rank`）。

### 组合与外壳属性

`VectorSearch` 继承自 `Illustration`，支持 `Class`、`Rest`、`Ref`、`Labels`（`VectorSearchLabels`）、`IsCaptionVisible` 与 `MotionLevelOverride`。

### 设计令牌

本组件引用的设计令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-foreground`、`--arc-scrim`、`--arc-surface`

## 动效

- **18 秒 4 阶段周期**：`Embed`（`0`–`4.5s`，文档卡片落入平面并折叠为点）、`Index`（`4.5`–`8.5s`，主题轮廓与 k-NN 图连线渐入）、`Query`（`8.5`–`12.5s`，查询语句逐字输入、生成 16 柱向量并沿垂线落入空间）与 `Rank`（`12.5`–`18.0s`，信号沿图最短路径跳跃并由椭圆环点亮 Top-K 结果）。
- **悬停阻尼弹簧**：悬停任意文档圆点时，通过临界阻尼弹簧（`omega = 9.0`）将流程速率放缓至 `0.35×`。
- **减弱 / 关闭动效**：停止连续计时器（`IsPoster = true`），并直接渲染完整的 `Rank` 答案定格帧。

## 无障碍与键盘

- 根容器设置了 `role="region"`、`tabindex="0"`、`aria-label`（由 `Label` 控制）以及与 `CurrentCaption` 同步的 `aria-description`。
- 由于画布绘制的排行列表属于视觉图元，若页面面向屏幕阅读器用户，请同时将 `Results` 渲染为可导航的语义化列表。
- **键盘交互**：

| 按键 | 操作 |
| --- | --- |
| `Tab` / `Shift+Tab` | 将焦点移入或移出插图容器。 |
| `ArrowLeft` / `ArrowRight` | 在 `Embed`、`Index`、`Query`、`Rank` 四个阶段之间前后切换。 |
| `Home` / `End` | 跳转至第 `0` 步（`Embed`）或第 `3` 步（`Rank`）。 |
| `Space` 或 `Enter` | 切换播放/暂停（`Play` / `Pause`）。 |
| `R` | 从第 `0` 步重新开始检索演示循环。 |

## API 参考

`VectorSearch` 的公开属性、事件与方法：

| 属性 / 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Documents` | `IReadOnlyList<VectorSearchDocument>?` | `DefaultDocuments`（18 篇） | 嵌入并聚类到 2.5D 平面上的文档语料集合。 |
| `Queries` | `IReadOnlyList<string>?` | `DefaultQueries`（3 条） | 多轮循环中依次演示的预设查询列表。 |
| `Query` | `string?` | `"How do I rotate a leaked API key?"` | 可选的单个查询覆盖，设置后锁定当前查询。 |
| `TopK` | `int` | `3` | 高亮与排名的最邻近文档数量（`1`–`5`）。 |
| `Dimensions` | `int` | `1536` | 右侧面板标题中展示的嵌入维度数（`64`–`16384`）。 |
| `Controls` | `bool` | `true` | 是否显示顶部 4 阶段交互步骤栏及播放/暂停按钮。 |
| `Labels` | `VectorSearchLabels` | `VectorSearchLabels` | 步骤标签、指标名称、标题与解说词本地化配置。 |
| `AccentColor` | `Color?` | `主题强调色` | 可选强调色覆盖。 |
| `Title` / `Badge` / `Caption` | `string?` | `null` | 可选标题、徽标与静态说明覆盖。 |
| `Label` | `string?` | `DefaultAccessibleLabel` | 面向屏幕阅读器的 `aria-label` 描述。 |
| `CanvasWidth` / `CanvasHeight` | `float` | `560 / 220` | 请求的逻辑尺寸（舞台按 `940 × 516` 比例自适应缩放）。 |
| `DefaultPlaying` / `IsPlaying` / `Paused` | `bool / bool?` | `true / null / null` | 非受控默认播放状态及受控播放/暂停属性。 |
| `Speed` | `double` | `1` | 播放速度倍率（`0.25`–`4.0`）。 |
| `ShowControls` / `IsCaptionVisible` / `IsPlaybackButtonVisible` | `bool` | `true` | 控制说明行与控制条显示状态。 |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | 实例级动效等级覆盖（`Full`、`Reduced`、`Off`）。 |
| `OnResultsChanged` | `Action<string, IReadOnlyList<VectorSearchResult>>?` | `null` | 排序结果更新时触发的回调，传入 `(query, results)`。 |
| `ResultsChanged` | `event EventHandler<VectorSearchResultsChangedEventArgs>?` | `—` | 排序结果更新时触发的标准事件。 |
| `IsPlayingChanged` | `Action<bool>?` | `null` | 播放状态切换时触发。 |
| `OnStepChanged` / `StepChanged` | `Action / event` | `null` | 当前阶段（`0`–`3`）变更时触发。 |
| `OnPaint` | `Action<DrawingContext, Rect, float, IllustrationPalette>?` | `null` | 基类 `Illustration` 自定义绘制回调。 |
| `Class` / `Rest` | `string? / AttributeDictionary?` | `null` | 额外工具类与透传属性字典。 |
| `Results` | `IReadOnlyList<VectorSearchResult>` | `只读` | 按相似度降序排列的当前 Top-K 匹配结果。 |
| `Step` / `StepCount` | `int` | `0 / 4` | 当前阶段索引（`0`–`3`）与总阶段数（`4`）。 |
| `CurrentCaption` | `string` | `只读` | 当前显示的说明文案。 |
| `CurrentlyPlaying` / `IsAnimating` / `IsPoster` | `bool` | `只读` | 播放状态、定时器状态与静态海报模式标记。 |
| `HoveredNodeId` | `string?` | `只读` | 当前悬停文档圆点 ID（如 `"doc-0"`），未悬停为 `null`。 |
| `PacketCount` / `SceneNodeCount` / `BuildCount` / `PaintCount` | `int` | `只读` | 索引文档数与构建/绘制诊断计数。 |
| `Search(string)` / `GoToStep(int)` | `方法` | `—` | 立即执行自定义查询或跳转到阶段 `0`–`3`。 |

## 配套类型

### `VectorSearchDocument` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | 显示在排行列表与悬停标签中的文档标题。 |
| `Topic` | `string` | `—` | 所属主题聚类名称与配色分组（如 `"Billing"`、`"Access"`）。 |
| `Keywords` | `string?` | `null` | 参与语义向量计算但不直接显示的补充关键词。 |
| `SourceMark` | `IllustrationBrandMark` | `None` | 显示在结果行左侧的来源图标。 |
| `PlaneX` | `double?` | `null` | 可选的平面归一化 U 坐标覆盖（`-0.92`–`0.92`）。 |
| `PlaneY` | `double?` | `null` | 可选的平面归一化 V 坐标覆盖（`-0.92`–`0.92`）。 |

### `VectorSearchResult` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Document` | `VectorSearchDocument` | `—` | 命中的文档记录。 |
| `Score` | `double` | `—` | 展示在匹配项旁的校准相似度分值（`0.50`–`0.96`）。 |
| `Rank` | `int` | `—` | 1 基匹配名次（`1` 为最接近匹配）。 |

### `VectorSearchLabels` (class)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `EmbedStep` / `IndexStep` / `QueryStep` / `RankStep` | `string` | `"Embed"` / `"Index"` / `"Query"` / `"Rank"` | 顶部 4 阶段进度条按钮的文字标签。 |
| `EmbeddedMetric` / `LinksMetric` / `HopsMetric` | `string` | `"Embedded"` / `"Links"` / `"Hops"` | 平面下方指标读数的标签文字。 |
| `EmbeddingHeading` / `QueryHeading` / `QueryChip` / `ResultsHeading` | `string` | `"Embedding"` / `"Query"` / `"Query"` / `"Nearest documents"` | 右侧信息面板各区块的标题文字。 |
| `EmbedCaption` / `IndexCaption` / `QueryCaption` | `string` | 本地化字符串 | 阶段 `0`–`2` 的解说文字。 |
| `RankCaption` | `Func<int, string>` | `k => $"The {k} closest points..."` | 阶段 `3` 的动态解说格式化回调（接收 `TopK`）。 |
| `Summary` | `string` | `"Documents fold onto a tilted..."` | 减弱动效模式下显示的汇总说明文字。 |

### `ArcMotionLevel` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Full` | `0` | 完整 4 阶段嵌入、图路径跳跃与 Top-K 邻域环动画。 |
| `Reduced` | `1` | 减弱动效：直接渲染完整答案定格画面并保留可点击步骤栏。 |
| `Off` | `2` | 关闭动效：立即呈现静态答案快照，不运行定时器。 |

### `IllustrationBrandMark` (enum)

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `None` | `0` | 不显示品牌图标或回退到默认图标。 |
| `AppWindow` / `Supabase` / `Stripe` / `Warehouse` / `Dashboard` / `Slack` | `1`–`6` | 应用窗口、数据库、支付、数仓、仪表板与频道图标。 |
| `Mastercard` / `Bank` / `Store` / `NfcTap` | `7`–`10` | 卡组织、银行、商店与 NFC 轻触图标。 |
| `Cloudflare` / `GitHub` / `Notion` / `Linear` / `Database` / `Webhook` / `Server` | `11`–`17` | 开发者基础设施与文档库来源图标（常用于 `VectorSearchDocument.SourceMark`）。 |

## 相关组件

- [插图宿主](/arc/illustration)：用于自定义 Arc 动态架构图的可复用保留模式 `DrawingSurface` 宿主。
- [数据流](/arc/data-flow)：事件源沿曲线发出空心圆点进入 Transform 核心并扇出到目标端。
- [多区域故障转移](/arc/multi-region-failover)：带 6 实例区域平台、抛物线请求弧线、健康检查与 6 步进度条的 2.5D 等距全局负载均衡演示。
- [支付流程](/arc/payment-flow)：双轨银行卡授权与次日结算示意图，含实时手续费扣除演示。

## 源码

- `src/AwA.Arc.Extras/Illustrations/VectorSearch.cs`
- NuGet 包：`AwAUI.Arc`

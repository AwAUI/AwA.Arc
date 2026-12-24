---
title: "地理地图"
summary: "基于 Web Mercator 投影的 2D 地图控件，支持可插拔瓦片源、离线经纬网降级、基于距离的标记点聚合、折线与多边形图层控制及 AOT 安全 GeoJSON 解析。"
---

<Demo name="Offline-ready Web Mercator map" />

## 何时使用

`GeoMap` 在 AwAUI 的保留式 `DrawingSurface` 上渲染交互式 Web Mercator（`EPSG:3857`）二维地图。当未配置 `TileProvider` 或处于离线环境时，控件零网络请求即可绘制整洁的经纬网（Graticule）底图；传入 `TemplateGeoTileProvider` 等自定义瓦片源后，栅格瓦片会自动合成在矢量标记点、距离聚合气泡、折线、多边形与 `GeoJson` 解析要素之下。

- **内网隔离或离线桌面部署**：无需依赖外部地图 SDK 或联网底图，即可利用内置经纬网或本地离线瓦片加载器展示站点聚合、航线与地理围栏。
- **全球节点、物流航线与区域态势**：通过 `GeoMarker` 标出节点、用 `GeoPolyline` 连线轨迹、用 `GeoPolygon` 划分片区，并借助 `GeoLayer` 在工具栏一键切换图层显隐。
- **高密度空间点位展示**：开启 `EnableClustering = true` 并调整 `ClusterRadiusPx`，相邻标记会自动聚合成计数气泡，点击后自动放大展开。
- **零反射 GeoJSON 加载**：直接向 `GeoJson` 属性传入 `Point`、`LineString`、`Polygon`、`Feature` 或 `FeatureCollection` 字符串，由 `GeoJsonParser` 以 NativeAOT 兼容方式解析叠加。

## 何时不用

- **以国家/地区热力填色为主的指标探索器**：需要按区域数值着色与图例筛选时，请使用[分级统计地图](/arc/choropleth-explorer)。
- **办公地点名录与地址卡片组合**：请使用预组装的[办公地点地图](/arc/offices-map)区块。
- **3D 旋转地球仪营收展示**：需要球面三维旋转效果时，请使用[营收地球仪](/arc/revenue-globe)。

## 用法

安装 `AwAUI.Arc.Planning`，并在应用启动时注册一次 Arc 主题令牌与规划套件样式：

```bash
dotnet add package AwAUI.Arc.Planning
```

```csharp
ArcTheme.Register();
AwA.Arc.Planning.ArcPlanningControls.Register();
// 在 UIRoot 挂载时调用：
ArcTheme.Attach(root);
```

### `.awaui` 声明式用法

```xml
@using AwA.Arc.Planning

<GeoMap Layers="@_layers"
        Markers="@_markers"
        Polylines="@_routes"
        Center="@(new GeoCoordinate(36.0, -10.0))"
        Zoom="2.0"
        EnableClustering="true"
        ClusterRadiusPx="42"
        Height="400"
        OnMarkerClick="@HandleMarkerClick"
        OnLayerToggle="@HandleLayerToggle" />

@code {
    readonly GeoLayer[] _layers =
    [
        new("hubs", "节点", Visible: true),
        new("routes", "航线", Visible: true),
    ];

    readonly GeoMarker[] _markers =
    [
        new("sf", new GeoCoordinate(37.7749, -122.4194), "San Francisco", LayerId: "hubs"),
        new("ny", new GeoCoordinate(40.7128, -74.0060), "New York", LayerId: "hubs"),
        new("ldn", new GeoCoordinate(51.5072, -0.1276), "London", LayerId: "hubs"),
    ];

    readonly GeoPolyline[] _routes =
    [
        new("us-eu", [new(37.7749, -122.4194), new(40.7128, -74.0060), new(51.5072, -0.1276)], LayerId: "routes"),
    ];

    void HandleMarkerClick(GeoMarker marker) { }
    void HandleLayerToggle(string layerId, bool visible) { }
}
```

### C# 代码用法

```csharp
using AwA.Arc.Planning;

var tiles = new TemplateGeoTileProvider(
    urlTemplate: "https://tile.example.com/{z}/{x}/{y}.png",
    attribution: "© Example Map Contributors",
    loader: async (z, x, y, ct) => await LoadCachedBitmapAsync(z, x, y, ct));

var map = new GeoMap
{
    TileProvider = tiles,
    Center = new GeoCoordinate(35.6762, 139.6503),
    Zoom = 5.0,
    MinZoom = 1.0,
    MaxZoom = 18.0,
    GeoJson = geoJsonPayload,
    Height = 460.0,
    OnMapClick = coord => Console.WriteLine($"{coord.Latitude:F4}, {coord.Longitude:F4}"),
};
```

## 结构与状态

`GeoMap` 由顶部图层/缩放工具栏（`GeoToolbarLeaf`）与保留式 `DrawingSurface`（`[data-slot="arc-geomap-surface"]`）组成：

1. **工具栏**：左侧提供 `−` / `+` 缩放按钮、等宽数字缩放读数（`z2.0`）以及 **Fit**（`FitAll()`）自适应视图按钮；右侧根据 `Layers` 生成图层显隐切换按钮（`[data-slot="arc-geomap-layer-toggle"]`）。
2. **离线经纬网底图**：`PaintGraticule` 按当前缩放级别自适应选择 `30°` 到 `0.05°` 步长绘制经纬线，并使用 `--arc-border-strong` 突出本初子午线与赤道。
3. **栅格瓦片叠加层**：配置 `TileProvider` 后，`PaintTiles` 通过 `GeoMapEngine.GetVisibleTiles` 计算视口 XYZ 瓦片索引并异步加载位图；加载失败或断网时保持经纬网兜底显示。
4. **矢量要素层**：依次绘制支持内外环镂空的 `Polygons`、`Polylines` 以及经距离聚合后的 `Markers`（聚合气泡显示成员数，点击自动放大 `+2.0` 级）。
5. **版权脚注**：当 `TileProvider.Attribution` 非空时，自动在画布右下角渲染半透明版权条。

### 交互状态

- **标记悬停**：指针移到单个标记点上时半径放大 `2.5px` 并触发 `OnMarkerHover`。
- **聚合气泡与点位点击**：点击聚合气泡触发 `OnClusterClick` 并以该聚合中心放大 `2.0` 级；点击单个标记触发 `OnMarkerClick`；点击空白区域触发 `OnMapClick` 并返回反投影后的 WGS-84 经纬度。
- **图层隐藏**：点击工具栏图层按钮将隐藏所有关联该 `LayerId` 的标记、折线与多边形，并触发 `OnLayerToggle`。

### 组合与通用外壳属性

所有 AwA.Arc 控件均支持 AwAUI 的通用组合属性：`Class` 将 Tailwind/Arc 工具类合并到根节点，`Rest` 透传未匹配属性，`Ref` 获取挂载后的 `Element`，`Children` 接收 `NodeList`。事件回调采用标准 C# 委托（`Action`、`Action<T>`、`Func<Task>`）。

### 设计令牌

`GeoMap` 与 `AwAUI.Arc.Planning` 引用的语义令牌：

`--arc-accent`、`--arc-accent-foreground`、`--arc-accent-strong`、`--arc-accent-subtle`、`--arc-background`、`--arc-border`、`--arc-border-strong`、`--arc-border-subtle`、`--arc-control-glyph`、`--arc-control-on`、`--arc-control-on-subtle`、`--arc-focus-ring`、`--arc-foreground`、`--arc-scrim`、`--arc-series-2`、`--arc-surface`、`--arc-surface-muted`、`--arc-surface-raised`

## 动效

- `GeoMap` 在拖拽平移、滚轮缩放及瓦片到位时直接在 `DrawingSurface` 上重绘，全程零 DOM 重建。
- 工具栏缩放与图层按钮遵循 `ArcThemeManager.MotionLevel`，在 **Reduced** 或 **Off** 模式下禁用 CSS 过渡。

## 无障碍与键盘

- **语义角色**：外层容器与 `DrawingSurface` 均暴露 `role="region"` 与 `aria-label`（取自 `AriaLabel`，默认 `"Geographic map"`）。
- **实时播报**：调用 `FitBounds` 或 `FitAll` 时通过 `[data-slot="arc-planning-announcer"]`（`role="status"`、`aria-live="polite"`）播报视图适配结果。
- **工具栏标签**：缩放与图层开关按钮均提供清晰的 `aria-label` 与 `aria-pressed` 状态。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | 向西或向东平移地图 `60` 屏幕像素。 |
| `ArrowUp` / `ArrowDown` | 向北或向南平移地图 `60` 屏幕像素。 |
| `+` / `=` | 放大 `1.0` 个缩放级别（不超过 `MaxZoom`）。 |
| `-` | 缩小 `1.0` 个缩放级别（不低于 `MinZoom`）。 |
| `0` | 执行 `FitAll()` 自动缩放并居中全部可见矢量要素。 |

## 响应式与性能说明

- **响应式**：`Measure` 自动填满父容器宽度，高度由 `Height` 控制（默认 `460`，最小 `200`）。
- **性能**：已加载的瓦片位图按 `GeoTileIndex(Z, X, Y)` 缓存并在组件卸载 `OnUnmount` 时统一释放；`GeoJsonParser` 零反射解析 JSON；`GeoMapEngine.ClusterMarkers` 在绘制前完成屏幕空间聚类。

## API 参考

`GeoMap` 的公开属性、只读状态与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Center` | `GeoCoordinate` | `(20.0, 0.0)` | 初始视口中心 WGS-84 经纬度坐标。 |
| `Zoom` | `double` | `2.0` | 初始 Web Mercator 缩放级别。 |
| `MinZoom` | `double` | `1.0` | 允许的最小缩放级别。 |
| `MaxZoom` | `double` | `18.0` | 允许的最大缩放级别。 |
| `EnableClustering` | `bool` | `true` | 是否开启基于屏幕像素距离的标记点聚合。 |
| `ClusterRadiusPx` | `double` | `42.0` | 合并相邻标记为 `GeoCluster` 的屏幕像素半径。 |
| `TileProvider` | `IGeoTileProvider?` | `null` | 可选栅格瓦片提供者；为 `null` 时使用内置离线经纬网。 |
| `Layers` | `IReadOnlyList<GeoLayer>?` | `null` | 在工具栏中展示的可切换图层定义列表。 |
| `Markers` | `IReadOnlyList<GeoMarker>?` | `null` | 叠加在地图上的点标记集合。 |
| `Polylines` | `IReadOnlyList<GeoPolyline>?` | `null` | 叠加在地图上的折线路径集合。 |
| `Polygons` | `IReadOnlyList<GeoPolygon>?` | `null` | 叠加在地图上的多边形区域集合（支持内环镂空）。 |
| `GeoJson` | `string?` | `null` | 可选 GeoJSON 文本，通过 AOT 安全的 `GeoJsonParser` 解析为点、线、面要素。 |
| `Height` | `double` | `460` | 地图视口高度（逻辑像素，最小 `200`）。 |
| `AriaLabel` | `string` | `"Geographic map"` | 暴露在根区域与绘图表面的无障碍名称。 |
| `OnMarkerClick` | `Action<GeoMarker>?` | `null` | 点击未聚合的单个标记点时触发。 |
| `OnMarkerHover` | `Action<GeoMarker?>?` | `null` | 指针悬停进入或离开标记点时触发（离开时传入 `null`）。 |
| `OnClusterClick` | `Action<GeoCluster>?` | `null` | 点击聚合气泡时触发（同时视图会自动放大）。 |
| `OnMapClick` | `Action<GeoCoordinate>?` | `null` | 点击地图空白区域时触发，传入反投影后的 WGS-84 坐标。 |
| `OnViewportChange` | `Action<GeoCoordinate, double>?` | `null` | 平移或缩放改变视口后触发，传入 `(center, zoom)`。 |
| `OnLayerToggle` | `Action<string, bool>?` | `null` | 切换工具栏图层开关时触发，传入 `(layerId, isVisible)`。 |
| `CurrentCenter` | `GeoCoordinate` | `—` | 只读：当前视口中心经纬度坐标。 |
| `CurrentZoom` | `double` | `—` | 只读：当前缩放级别。 |
| `CurrentClusters` | `IReadOnlyList<GeoCluster>` | `—` | 只读：最近一次绘制计算得到的聚合簇与单点列表。 |
| `Class` | `string?` | `null` | 合并到组件根节点上的附加 Tailwind / Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 捕获未匹配属性并透传到渲染的根元素。 |

## 配套类型

### `GeoCoordinate` (struct)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Latitude` | `double` | `—` | WGS-84 纬度（十进制度，`-90..90`）。 |
| `Longitude` | `double` | `—` | WGS-84 经度（十进制度，`-180..180`）。 |
| `ClampedLatitude` | `double` | `—` | 截断到 Web Mercator 有效范围（`±85.0511°`）后的纬度。 |

### `GeoLayer` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 图层唯一标识，用于匹配要素的 `LayerId`。 |
| `Name` | `string` | `—` | 显示在工具栏开关按钮上的图层名称。 |
| `Visible` | `bool` | `true` | 图层的初始可见状态。 |
| `Opacity` | `float` | `1f` | 图层不透明度乘数（`0..1`）。 |

### `GeoMarker` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 标记唯一标识。 |
| `Position` | `GeoCoordinate` | `—` | 标记所在地理坐标。 |
| `Label` | `string?` | `null` | 显示在未聚合标记旁的可选文本标签。 |
| `Color` | `Color?` | `null` | 可选填充色；默认使用 `--arc-accent`。 |
| `LayerId` | `string?` | `null` | 关联控制的 `GeoLayer.Id`。 |
| `Radius` | `float` | `6f` | 圆点半径（逻辑像素）。 |
| `Metadata` | `object?` | `null` | 附加在标记上的业务元数据对象。 |

### `GeoPolyline` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 折线唯一标识。 |
| `Points` | `IReadOnlyList<GeoCoordinate>` | `—` | 沿路径依次连接的地理坐标顶点。 |
| `StrokeColor` | `Color?` | `null` | 可选描边颜色；默认使用 `--arc-series-2`。 |
| `StrokeWidth` | `float` | `2.2f` | 线条描边宽度（逻辑像素）。 |
| `LayerId` | `string?` | `null` | 关联控制的 `GeoLayer.Id`。 |
| `Label` | `string?` | `null` | 可选路径名称描述。 |
| `Metadata` | `object?` | `null` | 附加在折线上的业务元数据对象。 |

### `GeoPolygon` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | 多边形唯一标识。 |
| `Rings` | `IReadOnlyList<IReadOnlyList<GeoCoordinate>>` | `—` | 外轮廓环及可选内环镂空坐标序列。 |
| `FillColor` | `Color?` | `null` | 可选内部填充色；默认使用 `20%` 不透明度的 `--arc-accent`。 |
| `StrokeColor` | `Color?` | `null` | 可选边界描边色；默认使用 `--arc-accent`。 |
| `StrokeWidth` | `float` | `1.6f` | 边界线宽度（逻辑像素）。 |
| `LayerId` | `string?` | `null` | 关联控制的 `GeoLayer.Id`。 |
| `Label` | `string?` | `null` | 可选区域名称描述。 |
| `Metadata` | `object?` | `null` | 附加在多边形上的业务元数据对象。 |

### `GeoCluster` (record)

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Center` | `GeoCoordinate` | `—` | 聚合簇的质心地理坐标。 |
| `ScreenPoint` | `Point` | `—` | 投影后的画布屏幕像素坐标。 |
| `Members` | `IReadOnlyList<GeoMarker>` | `—` | 包含的标记列表（未聚合单点时数量为 `1`）。 |
| `IsCluster` | `bool` | `—` | 当 `Members.Count > 1` 时为 `true`。 |
| `Count` | `int` | `—` | 该聚类项所代表的标记总数。 |

## 相关组件

- [Choropleth explorer](/arc/choropleth-explorer)：带数值图例与悬停高亮的区域分级填色地图区块。
- [Offices map](/arc/offices-map)：预组装办公网点列表与坐标地图区块。
- [Revenue globe](/arc/revenue-globe)：用于全球区域营收展示的 3D 球体控件。
- [Dashboard host](/arc/dashboard-host)：支持共享筛选总线的可拖拽仪表盘容器。

## 源码

- `src/AwA.Arc.Planning/GeoMap/GeoMap.cs`
- `src/AwA.Arc.Planning/GeoMap/GeoMapModels.cs`
- `src/AwA.Arc.Planning/GeoMap/GeoMapEngine.cs`
- NuGet 包：`AwAUI.Arc.Planning`

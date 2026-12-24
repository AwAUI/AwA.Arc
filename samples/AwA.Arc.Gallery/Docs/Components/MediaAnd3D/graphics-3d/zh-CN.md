---
title: "3D 图形与模型查看器"
summary: "集成 GPU OpenGL 与软件 PBR 光栅化的 3D 场景引擎，支持 glTF 2.0/GLB 加载、骨骼/节点动画、OrbitControls 轨道控制、BVH 射线拾取、Viewport3D 与 ModelViewer。"
---

<Demo name="Interactive 3D ModelViewer — Dafeiyu" />

## 何时使用

`ModelViewer` 将 AwA.Arc 的 3D 渲染管线（`Viewport3D`、`Scene`、`PerspectiveCamera`、`OrbitControls`、`AnimationMixer` 与 PBR 材质系统）封装为开箱即用的三维展示舞台，用于呈现 glTF 2.0 / `.glb` 模型或代码构建的 `Object3D` 场景层级。它会自动计算包围盒并完成取景，配置柔和的地面投影接收面与基于算法生成的 IBL 环境光（`Studio`、`Outdoor`、`Sunset`、`Neutral`、`Night`、`None`），并在桌面端通过 GPU OpenGL（macOS 上采用零拷贝 Metal 呈现）渲染，同时支持自动软件渲染回退。

- **商品 3D 展示与数字资产库**：加载本地或上传的 `.glb`/`.gltf` 模型，开箱支持左键拖拽环绕、滚轮缩放、右键拖拽平移与一键 **Reset View** 复位视角。
- **角色与骨骼动画预览**：读取 glTF 内置动画剪辑（`Animations`），通过 `PlayAnimation(index)`、`PlayAnimation(name)` 与 `StopAnimation()` 控制循环播放或恢复静止姿态。
- **PBR 材质与打光调试**：随时切换程序计算的 IBL 光照预设（`Studio`、`Outdoor`、`Sunset`、`Neutral`、`Night`、`None`），切换线框模式（`Wireframe`），并通过 BVH 加速的 `OnPick` 点击拾取具体网格。
- **自定义多光源/多相机 3D 场景**：当需要完全掌控 `Scene`、`Camera`、灯光与 `OnFrameRendering` 逐帧动画循环时，可直接使用底层的 `Viewport3D`。

## 何时不用

- **仅需展示静态产品图片或精修渲染图**：请使用[插画](/arc/illustration)或普通图像元素，避免不必要的 3D GPU 开销。
- **包含时间轴、字幕与章节的视频短片**：请使用[视频播放器](/arc/video-player)。
- **二维文档与图像审阅或标注**：请使用[页面查看器](/arc/page-viewer)或[图像标注器](/arc/image-annotator)。

## 用法

安装 `AwAUI.Arc.Graphics3D`，并在应用启动时注册 Arc 主题令牌与 3D 控件：

```bash
dotnet add package AwAUI.Arc.Graphics3D
```

```csharp
ArcTheme.Register();
AwA.Arc.Graphics3D.ArcGraphics3DControls.Register();
// 在 UIRoot 挂载时附加主题：
ArcTheme.Attach(root);
```

### 声明式 `.awaui` 用法

```xml
@using AwA.Arc.Graphics3D

<ModelViewer GltfBytes="@_glbBytes"
             DefaultPreset="ModelViewerEnvironmentPreset.Studio"
             DefaultAnimation="Idle"
             ToneMapping="ToneMapping.Neutral"
             ShadowIntensity="0.35"
             AutoRotate="false"
             Width="700"
             Height="480" />
```

### C# 编程使用

可通过 `Source`、`GltfBytes`、`Asset`、`LoadAsync(Stream)` 或程序化构建的 `Model`（`Object3D`）传入模型，并绑定 `OnPick`、`OnModelLoaded` 与 `OnLoadFailed` 回调：

```csharp
using AwA.Arc.Graphics3D;

var viewer = new ModelViewer
{
    Source = Path.Combine(AppContext.BaseDirectory, "Assets", "Dafeiyu.glb"),
    DefaultPreset = ModelViewerEnvironmentPreset.Studio,
    DefaultAnimation = "Idle",
    ShadowIntensity = 0.35f,
    Width = 700f,
    Height = 480f,
    OnPick = hit => InspectMesh(hit?.Object.Name),
    OnLoadFailed = ex => LogError(ex.Message),
};

// 或者直接传入代码构建的网格：
viewer.Model = new Mesh(
    new TorusKnotGeometry(0.6f, 0.2f, 160, 24),
    new PhysicalMaterial { Color = ColorF.FromHex(0xc2410c), Roughness = 0.35f, Clearcoat = 1f });
```

## 示例

### 光照、PBR 材质与地面阴影

抛光黄金金属、清漆红色车漆与哑光白陶瓷材质球展示了基于算法计算的室内/室外 IBL 环境反射、自动旋转与柔和地面投影，无需额外打包 HDRI 贴图。

<Demo name="Lighting, PBR Materials & Ground Shadows" />

```csharp
var viewer = new ModelViewer
{
    Model = materialsGroup,
    DefaultPreset = ModelViewerEnvironmentPreset.Studio,
    ShadowIntensity = 0.35f,
    AutoRotate = true,
    Width = 700f,
    Height = 360f,
};
```

### 直接使用 Viewport3D 与 OrbitControls

当你需要自主控制 `Scene`、`PerspectiveCamera`、自定义灯光、`OrbitControls` 以及 `OnFrameRendering` 逐帧渲染循环时，可直接挂载 `Viewport3D`。

<Demo name="Direct Viewport3D & OrbitControls" />

```csharp
var scene = new Scene();
var camera = new PerspectiveCamera(45f, 2f, 0.1f, 100f)
{
    Position = new Vector3(3.2f, 2.6f, 4.2f),
};

var viewport = new Viewport3D
{
    Scene = scene,
    Camera = camera,
    Orbit = new OrbitControls(camera) { EnableDamping = true },
    OnFrameRendering = e =>
    {
        box.RotateY((float)e.Elapsed.TotalSeconds * 1.2f);
        e.RequestNextFrame = true;
    },
};
```

### 结构与状态

1. **3D 视口舞台**：内嵌开启 4× MSAA（`Samples="4"`）、`ToneMapping` 与 `Exposure` 的 `Viewport3D`，并在模型包围盒正下方自动铺设 `ShadowMaterial` 阴影接收平面。
2. **加载失败覆盖层**：当 `Source`、`GltfBytes` 或 `LoadAsync` 加载异常时，舞台上方会叠加提示 `"Failed to load 3D model: {ErrorMessage}"`，并触发 `OnLoadFailed` / `LoadFailed`。
3. **底部控制工具栏（`ShowControls`）**：提供环境光预设按钮（`ShowEnvironmentPresets="true"` 时显示 `Studio`、`Outdoor`、`Sunset`、`Night`、`None`）、**Auto-Rotate** / **Stop Spin**、**Wireframe** / **Shaded** 与 **Reset View**。
4. **材质渲染面（`Side`）**：材质支持 `Front`（正面）、`Back`（背面）与 `Double`（双面）剔除模式。

### 组合与外壳属性

`ModelViewer` 通过 `TailwindMerge.Cn` 将 `Class` 合并到外层容器，并通过 `Rest` 透传未匹配属性，同时公开 `Scene`、`Camera`、`Orbit`（`CameraControls`）、`Animations`、`PlayingAnimationIndex`、`LastStats` 与 `Presentation` 供深度控制。

### 设计令牌

本组件及其样式表引用的设计令牌：

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## 动效

- **按需渲染驱动**：画面静止时不执行无意义的连续重绘；仅在 `OrbitControls` 阻尼滑行、`AutoRotate` 开启（默认速度 `12°/s`）或 glTF `AnimationMixer` 播放期间持续请求下一帧。
- **工具栏即时控制**：用户可随时点击 **Auto-Rotate** 启停旋转，或在代码中调用 `SetAutoRotate(false)` / `StopAnimation()`。

## 无障碍与键盘

- **描述性标签**：3D 画布内部不包含可供屏幕阅读器读取的文本节点，建议通过 `Rest` 为容器设置 `aria-label`，并在旁侧搭配文字说明。
- **键盘环绕与平移**：当 `CameraControlsEnabled="true"` 时，聚焦 `Viewport3D` 后可通过方向键移动或旋转视角。

### 键盘交互

| 按键 | 操作 |
| --- | --- |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | 沿视口平面平移相机观察目标。 |
| `Shift` / `Ctrl` / `Cmd` + 方向键 | 围绕 `Orbit.Target` 旋转环绕相机。 |
| `Tab` / `Shift+Tab` | 在环境光预设按钮、**Auto-Rotate**、**Wireframe** 与 **Reset View** 之间切换焦点。 |
| `Enter` / `Space` | 激活当前获得焦点的工具栏按钮。 |

## 响应式与性能

- **GPU 优先与软件回退**：优先通过 OpenGL（macOS 上采用零拷贝 Metal 呈现）渲染，在无 GPU 上下文环境自动回退至内置多线程软件 PBR 光栅器（也可通过 `ForceSoftwareRenderer="true"` 强制开启）。
- **BVH 加速射线拾取**：`OnPick` 会自动忽略地面阴影接收面，仅返回指向真实模型网格的 `RayHit?`。

## API 参考

`ModelViewer` 的公开属性与回调：

| 属性 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Asset` | `GltfAsset?` | `null` | 已预先解析的 `GltfAsset` 实例，直接挂载取景并渲染。 |
| `AutoRotate` | `bool` | `false` | 当指针未在拖拽时，是否让模型持续绕垂直轴自动旋转。 |
| `AutoRotateSpeed` | `float` | `12` | 自动旋转角速度（度/秒）。 |
| `CameraControlsEnabled` | `bool` | `true` | 是否启用鼠标、触控与键盘 `OrbitControls` 视角交互。 |
| `DefaultAnimation` | `string?` | `null` | 资产加载完成后自动循环播放的 glTF `AnimationClip` 名称。 |
| `DefaultPreset` | `ModelViewerEnvironmentPreset` | `ModelViewerEnvironmentPreset.Studio` | 算法生成的 IBL 与灯光环境预设（`Studio`、`Outdoor`、`Sunset`、`Neutral`、`Night`、`None`）。 |
| `EnvironmentIntensity` | `float` | `1` | IBL 环境反射与环境光照的强度倍率。 |
| `Exposure` | `float` | `1` | 传入色调映射管线的曝光乘数。 |
| `ForceSoftwareRenderer` | `bool` | `false` | 强制使用内置软件 PBR 渲染器替代 GPU OpenGL。 |
| `GltfBytes` | `ReadOnlyMemory<byte>` | `Empty` | 通过 `GltfLoader` 解码的二进制 `.glb` 或 `.gltf` 字节数据。 |
| `Height` | `float` | `400` | 3D 视口高度（设备无关像素，钳制范围 `160–1536`）。 |
| `Model` | `Object3D?` | `null` | 代码构建或外部传入的 `Object3D` 对象树（`ModelViewer` 不会自动释放它）。 |
| `ShadowIntensity` | `float` | `0.35` | 模型下方地面投影接收面的阴影不透明度（`0–1`）。 |
| `ShowControls` | `bool` | `true` | 是否显示底部包含预设、自动旋转、线框和重置视角的工具栏。 |
| `ShowEnvironmentPresets` | `bool` | `true` | 是否在工具栏左侧显示环境光预设切换按钮。 |
| `Source` | `string?` | `null` | 异步加载的 `.glb` 或 `.gltf` 文件路径或 URI。 |
| `StageColor` | `ColorF?` | `null` | 可选的 3D 舞台自定义背景颜色。 |
| `ToneMapping` | `ToneMapping` | `ToneMapping.Neutral` | 应用于最终画面的色调映射曲线（`Neutral`、`AcesFilmic`、`None` 等）。 |
| `Width` | `float` | `640` | 3D 视口宽度（设备无关像素，钳制范围 `240–2048`）。 |
| `OnAutoRotateChanged` | `Action<bool>?` | `null` | 通过 `SetAutoRotate` 或工具栏开关改变自动旋转状态时触发。 |
| `OnLoadFailed` | `Action<Exception>?` | `null` | 加载 glTF/GLB 模型失败时触发。 |
| `OnModelLoaded` | `Action?` | `null` | 模型加载并完成自动取景后触发。 |
| `OnPick` | `Action<RayHit?>?` | `null` | 点击场景网格时通过 BVH 加速 `Raycaster` 触发（点中空白或阴影面传 `null`）。 |
| `Class` | `string?` | `null` | 合并到组件根节点的额外 Tailwind/Arc 工具类。 |
| `Rest` | `AttributeDictionary?` | `null` | 透传到根元素的未匹配属性字典。 |
| `Animations` | `IReadOnlyList<AnimationClip>` | `[]` | 只读列表，包含当前 glTF 资产解析出的所有动画剪辑。 |
| `Camera` | `PerspectiveCamera` | `—` | 只读的用于为舞台取景的透视相机。 |
| `CameraControls` | `OrbitControls` | `—` | 只读的绑定到 `Camera` 的轨道/平移/缩放控制器。 |
| `ErrorMessage` | `string?` | `null` | 只读的最近一次模型加载失败错误信息。 |
| `LastStats` | `SoftwareRenderStats` | `—` | 只读的最近一帧渲染统计信息（绘制三角形数、耗时等）。 |
| `Orbit` | `OrbitControls` | `—` | 只读属性，`CameraControls` 的别名。 |
| `PlayingAnimationIndex` | `int` | `-1` | 只读的当前正在播放的动画剪辑索引，停止时为 `-1`。 |
| `Presentation` | `Viewport3DPresentation` | `—` | 只读的由 `Viewport3D` 上报的当前渲染呈现路径。 |
| `Scene` | `Scene` | `—` | 只读的根 `Scene`，包含灯光组、地面阴影接收平面与模型根节点。 |

## 配套类型

### `AnimationClip`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | glTF 资产中的剪辑名称（供 `PlayAnimation(string)` 查找）。 |
| `Tracks` | `KeyframeTrack[]` | `—` | 驱动节点变换或变形权重的关键帧轨道数组。 |
| `Duration` | `float` | `—` | 动画剪辑总时长（秒）。 |

### `BlendMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Opaque` | `0` | 不透明绘制，片元直接覆盖目标像素。 |
| `Alpha` | `1` | 标准直通 Alpha 混合（`src.rgb * src.a + dst.rgb * (1 - src.a)`）。 |
| `PremultipliedAlpha` | `2` | 预乘 Alpha 混合（`src.rgb + dst.rgb * (1 - src.a)`）。 |
| `Additive` | `3` | 加法发光混合（`src.rgb * src.a + dst.rgb`）。 |
| `Multiply` | `4` | 正片叠底混合（`src.rgb * dst.rgb`）。 |
| `Subtractive` | `5` | 减法混合（`dst.rgb * (1 - src.rgb)`）。 |

### `BoundingBox`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsEmpty` | `bool` | `—` | 当包围盒未包含有效空间点时为 `true`。 |
| `Center` | `Vector3` | `—` | 轴对齐包围盒的几何中心点。 |
| `Size` | `Vector3` | `—` | 包围盒在各轴向上的尺寸范围 `(width, height, depth)`。 |
| `SurfaceArea` | `float` | `—` | 供 BVH 空间划分构建器使用的表面积。 |

### `BoundingSphere`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `IsEmpty` | `bool` | `—` | 当包围球未包含有效空间点时为 `true`。 |

### `BufferGeometry`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Id` | `int` | `—` | 进程内唯一的几何体编号，用于渲染排序键。 |
| `Name` | `string` | `—` | 用于调试的几何体名称。 |
| `Topology` | `PrimitiveTopology` | `—` | 顶点图元拓扑模式（三角形、线段或点）。 |
| `DrawStart` | `int` | `—` | 起始绘制的索引或顶点偏移量。 |
| `DrawCount` | `int` | `—` | 绘制的索引或顶点数量（负值表示绘制全部）。 |
| `Groups` | `IReadOnlyList<GeometryGroup>` | `—` | 多材质网格的子绘制区间分组。 |
| `Attributes` | `IReadOnlyList<KeyValuePair<string, VertexAttribute>>` | `—` | 顶点属性缓冲集合（`position`、`normal`、`uv` 等）。 |
| `MorphTargets` | `IReadOnlyList<MorphTarget>` | `—` | 变形目标（Blend Shape）属性列表。 |
| `StructureVersion` | `int` | `—` | 增删或替换顶点属性/索引缓冲时递增的版本号。 |
| `IndexVersion` | `int` | `—` | 索引缓冲内容变更时递增的版本号。 |
| `MorphVersion` | `int` | `—` | 变形目标数据变更时递增的版本号。 |
| `IsDisposed` | `bool` | `—` | 调用 `Dispose()` 释放几何体资源后为 `true`。 |
| `Index` | `Array?` | `—` | 可选的索引数组（`ushort[]` 或 `uint[]`）。 |
| `IndexCount` | `int` | `—` | `Index` 数组中的元素总数。 |
| `VertexCount` | `int` | `—` | `position` 属性包含的顶点总数。 |
| `IndexFormat` | `IndexFormat` | `—` | 索引元素位宽格式（`UInt16` 或 `UInt32`）。 |
| `ElementCount` | `int` | `—` | 实际绘制元素数（有索引时为 `IndexCount`，否则为 `VertexCount`）。 |
| `BoundingBox` | `BoundingBox` | `—` | 基于所有顶点位置计算的轴对齐包围盒。 |
| `BoundingSphere` | `BoundingSphere` | `—` | 基于所有顶点位置计算的包围球。 |

### `Camera`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Near` | `float` | `—` | 近裁剪面距离。 |
| `Far` | `float` | `—` | 远裁剪面距离。 |
| `Zoom` | `float` | `—` | 光学缩放倍率（`2` 表示视野缩小一半）。 |
| `IsOrthographic` | `bool` | `—` | 正交相机为 `true`，透视相机为 `false`。 |
| `ProjectionMatrix` | `Matrix4x4` | `—` | 视图空间到裁剪空间的投影矩阵（深度范围 `0..1`）。 |
| `ViewMatrix` | `Matrix4x4` | `—` | 世界空间到相机视图空间的变换矩阵。 |
| `ViewProjectionMatrix` | `Matrix4x4` | `—` | 视图矩阵与投影矩阵的乘积。 |

### `ColorF`（结构体）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Luminance` | `float` | `—` | 根据线性 RGB 通道计算的相对感知亮度。 |

### `CompareFunction`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Never` | `0` | 深度/模板比较永不通过。 |
| `Less` | `1` | 输入值严格小于缓冲值时通过。 |
| `Equal` | `2` | 输入值等于缓冲值时通过。 |
| `LessEqual` | `3` | 输入值小于或等于缓冲值时通过。 |
| `Greater` | `4` | 输入值严格大于缓冲值时通过。 |
| `NotEqual` | `5` | 输入值不等于缓冲值时通过。 |
| `GreaterEqual` | `6` | 输入值大于或等于缓冲值时通过。 |
| `Always` | `7` | 深度/模板比较始终通过。 |

### `Fog`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Color` | `ColorF` | `—` | 叠加在远景几何体上的大气雾颜色。 |
| `Mode` | `FogMode` | `—` | 雾效衰减曲线模式（`Linear` 或 `Exponential`）。 |
| `Near` | `float` | `—` | 线性雾开始生效的起始距离。 |
| `Far` | `float` | `—` | 线性雾达到完全不透明的终止距离。 |
| `Density` | `float` | `—` | 指数平方雾的浓度系数。 |

### `FogMode`（枚举）

| 成员 | 值 | 说明 |
| --- | --- | --- |
| `Linear` | `0` | 在 `Near` 与 `Far` 距离之间线性插值雾效。 |
| `Exponential` | `1` | 按 `Density` 指数衰减场景可见度。 |

### `GltfAsset`（类）

| 成员 | 类型 | 默认值 | 说明 |
| --- | --- | --- | --- |
| `Scene` | `Group` | `—` | glTF 文件默认场景的根 `Group`。 |
| `Scenes` | `IReadOnlyList<Group>` | `—` | 文件中定义的所有场景根节点集合。 |
| `Animations` | `IReadOnlyList<AnimationClip>` | `—` | 已绑定到加载节点层级的动画剪辑列表。 |
| `Cameras` | `IReadOnlyList<Camera>` | `—` | 挂载在对应场景节点下的相机列表。 |
| `Lights` | `IReadOnlyList<Light>` | `—` | 由 `KHR_lights_punctual` 解析出的场景灯光列表。 |
| `Materials` | `IReadOnlyList<Material>` | `—` | 加载过程中创建的所有 PBR 材质实例。 |
| `Textures` | `IReadOnlyList<Texture>` | `—` | 为资产解码创建的所有纹理实例。 |
| `Geometries` | `IReadOnlyList<BufferGeometry>` | `—` | 为资产创建的所有顶点与索引几何体。 |
| `Warnings` | `IReadOnlyList<string>` | `—` | 加载期间跳过的不支持扩展或非致命警告信息。 |

### `Group`（类）

场景图分组节点（继承自 `Object3D`），用于在统一局部变换下组织子网格、灯光与装配体层级。

## 相关组件

- [转盘查看器](/arc/turntable-viewer)：基于预渲染序列帧的 360° 拖拽旋转产品展示组件。
- [视频播放器](/arc/video-player)：支持字幕与章节的原生视频播放器，适合预渲染三维漫游视频。
- [PDF 查看器](/arc/pdf-viewer)：带缩略图、目录大纲与搜索功能的 PDF 阅读器。
- [终端](/arc/terminal-view)：高性能 VT100/xterm 终端模拟器。

## 源码

- `src/AwA.Arc.Graphics3D/UI/ModelViewer.cs`
- NuGet 包：`AwAUI.Arc.Graphics3D`

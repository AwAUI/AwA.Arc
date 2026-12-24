---
title: "Graphics 3D"
summary: "GPU OpenGL and software PBR 3D scene graph with glTF 2.0/GLB asset loading, skeletal/node animations, OrbitControls, BVH Raycaster picking, Viewport3D, and ModelViewer."
---

<Demo name="Interactive 3D ModelViewer — Dafeiyu" />

## When to use

`ModelViewer` wraps AwA.Arc's 3D rendering stack (`Viewport3D`, `Scene`, `PerspectiveCamera`, `OrbitControls`, `AnimationMixer`, and PBR materials) into a turnkey stage for displaying glTF 2.0 / `.glb` files or procedural `Object3D` hierarchies. It automatically frames the model bounding box, configures a soft ground shadow catcher and computed IBL environment lighting (`Studio`, `Outdoor`, `Sunset`, `Neutral`, `Night`, `None`), and presents via GPU OpenGL (zero-copy Metal on macOS) with automatic software rendering fallback.

- **Product showcases and asset browsers**: display uploaded or bundled `.glb`/`.gltf` models with drag-to-orbit, scroll-to-zoom, right-drag pan, and one-click **Reset View**.
- **Animated 3D character previews**: load glTF skeletal or node clips (`Animations`) and switch clips with `PlayAnimation(index)` / `PlayAnimation(name)` / `StopAnimation()`.
- **PBR material & lighting inspection**: switch computed IBL environment presets (`Studio`, `Outdoor`, `Sunset`, `Neutral`, `Night`, `None`), toggle `Wireframe`, or inspect clicked meshes via BVH-accelerated `OnPick` raycasting.
- **Custom multi-camera 3D scenes**: drop down to `Viewport3D` directly when you manage your own `Scene`, `Camera`, lights, and `OnFrameRendering` simulation loop.

## When not to use

- **Static product photography or renders**: use [Illustration](/arc/illustration) or a plain image element for zero 3D GPU overhead.
- **Video clips with timelines and captions**: use [Video player](/arc/video-player).
- **2D document/image inspection and annotation**: use [Page viewer](/arc/page-viewer) or [Image annotator](/arc/image-annotator).

## Usage

Install `AwAUI.Arc.Graphics3D` and register Arc theme tokens and 3D controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Graphics3D
```

```csharp
ArcTheme.Register();
AwA.Arc.Graphics3D.ArcGraphics3DControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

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

### Programmatic C# usage

Load models via `Source`, `GltfBytes`, `Asset`, `LoadAsync(Stream)`, or procedural `Model` (`Object3D`), and wire `OnPick`, `OnModelLoaded`, and `OnLoadFailed`:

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

// Procedural geometry alternative:
viewer.Model = new Mesh(
    new TorusKnotGeometry(0.6f, 0.2f, 160, 24),
    new PhysicalMaterial { Color = ColorF.FromHex(0xc2410c), Roughness = 0.35f, Clearcoat = 1f });
```

## Examples

### Lighting, PBR Materials & Ground Shadows

Polished gold metal, clearcoat red paint, and matte white ceramic demonstrate computed studio/outdoor IBL reflections, auto-rotation, and soft ground shadows with zero external HDRI textures.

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

### Direct Viewport3D & OrbitControls

Use `Viewport3D` directly when you own the `Scene`, `PerspectiveCamera`, custom lights, `OrbitControls`, and `OnFrameRendering` animation loop.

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

### Anatomy and states

1. **3D viewport stage**: hosts `Viewport3D` with `Samples="4"` MSAA, `ToneMapping`, `Exposure`, and a plane `ShadowMaterial` ground catcher sized beneath the model's bounding box.
2. **Error overlay**: if loading from `Source`, `GltfBytes`, or `LoadAsync` fails, a dark scrim displays `"Failed to load 3D model: {ErrorMessage}"` and invokes `OnLoadFailed` / `LoadFailed`.
3. **Toolbar (`ShowControls`)**: renders computed environment preset buttons (`Studio`, `Outdoor`, `Sunset`, `Night`, `None` when `ShowEnvironmentPresets="true"`), **Auto-Rotate** / **Stop Spin**, **Wireframe** / **Shaded**, and **Reset View**.
4. **Material side options (`Side`)**: materials support `Front`, `Back`, and `Double` face culling modes.

### Composition and shell properties

`ModelViewer` merges `Class` onto the outer container via `TailwindMerge.Cn`, forwards unmatched attributes through `Rest`, and exposes `Scene`, `Camera`, `Orbit` (`CameraControls`), `Animations`, `PlayingAnimationIndex`, `LastStats`, and `Presentation` for advanced control.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **On-demand rendering**: a static scene draws zero continuous frames; the render loop advances only while `OrbitControls` damping settles, `AutoRotate` is enabled (`AutoRotateSpeed` defaults to `12°/s`), or a glTF `AnimationMixer` clip is playing.
- **Toolbar controls**: users can toggle **Auto-Rotate** at any time or call `SetAutoRotate(false)` / `StopAnimation()`.

## Accessibility and keyboard

- **Descriptive labeling**: 3D geometry contains no text nodes for screen readers—provide a descriptive `aria-label` via `Rest` and pair the viewer with concise product copy nearby.
- **Keyboard orbit & pan**: focus `Viewport3D` to pan or orbit using the arrow keys when `CameraControlsEnabled="true"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | Pans the camera target across the viewport. |
| `Shift` / `Ctrl` / `Cmd` + Arrow keys | Orbits the camera around `Orbit.Target`. |
| `Tab` / `Shift+Tab` | Navigates between environment preset buttons, **Auto-Rotate**, **Wireframe**, and **Reset View**. |
| `Enter` / `Space` | Activates the focused toolbar button. |

## Responsive and performance notes

- **GPU & software fallback**: renders via OpenGL (zero-copy Metal presentation on macOS) and automatically falls back to the built-in multi-threaded software PBR renderer (or forces it with `ForceSoftwareRenderer="true"`).
- **BVH-accelerated picking**: `OnPick` ignores the ground shadow catcher plane and returns `RayHit?` against actual model meshes.

## API reference

Public properties and callbacks on `ModelViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Asset` | `GltfAsset?` | `null` | Pre-loaded `GltfAsset` instance to frame and display. |
| `AutoRotate` | `bool` | `false` | Continuously orbits the model when the pointer is not dragging. |
| `AutoRotateSpeed` | `float` | `12` | Orbit rotation rate in degrees per second. |
| `CameraControlsEnabled` | `bool` | `true` | Enables pointer and keyboard `OrbitControls` interaction. |
| `DefaultAnimation` | `string?` | `null` | Name of the glTF `AnimationClip` played automatically after load. |
| `DefaultPreset` | `ModelViewerEnvironmentPreset` | `ModelViewerEnvironmentPreset.Studio` | Computed IBL and lighting preset (`Studio`, `Outdoor`, `Sunset`, `Neutral`, `Night`, `None`). |
| `EnvironmentIntensity` | `float` | `1` | Multiplier applied to IBL environment reflections and ambient lighting. |
| `Exposure` | `float` | `1` | Exposure multiplier passed into tone mapping. |
| `ForceSoftwareRenderer` | `bool` | `false` | Forces the built-in software PBR renderer instead of GPU OpenGL. |
| `GltfBytes` | `ReadOnlyMemory<byte>` | `Empty` | Binary `.glb` or `.gltf` bytes decoded via `GltfLoader`. |
| `Height` | `float` | `400` | Viewport height in device-independent units (clamped `160–1536`). |
| `Model` | `Object3D?` | `null` | Procedural or externally constructed `Object3D` scene hierarchy (not disposed by `ModelViewer`). |
| `ShadowIntensity` | `float` | `0.35` | Opacity of the soft ground shadow catcher beneath the model (`0–1`). |
| `ShowControls` | `bool` | `true` | Shows or hides the bottom toolbar with presets, auto-rotate, wireframe, and reset view. |
| `ShowEnvironmentPresets` | `bool` | `true` | Shows computed lighting preset buttons inside the toolbar. |
| `Source` | `string?` | `null` | File path or URI to a `.glb` / `.gltf` asset loaded asynchronously. |
| `StageColor` | `ColorF?` | `null` | Optional custom backdrop color for the 3D stage. |
| `ToneMapping` | `ToneMapping` | `ToneMapping.Neutral` | Tone-mapping curve (`Neutral`, `AcesFilmic`, `None`, etc.) applied to the rendered frame. |
| `Width` | `float` | `640` | Viewport width in device-independent units (clamped `240–2048`). |
| `OnAutoRotateChanged` | `Action<bool>?` | `null` | Invoked when `SetAutoRotate` or the toolbar toggle changes auto-rotation state. |
| `OnLoadFailed` | `Action<Exception>?` | `null` | Invoked when loading a glTF/GLB asset fails. |
| `OnModelLoaded` | `Action?` | `null` | Invoked after the model finishes loading and framing. |
| `OnPick` | `Action<RayHit?>?` | `null` | Invoked when clicking a mesh via BVH-accelerated `Raycaster` (`null` on background/ground). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Animations` | `IReadOnlyList<AnimationClip>` | `[]` | Read-only list of animation clips discovered on the loaded glTF asset. |
| `Camera` | `PerspectiveCamera` | `—` | Read-only perspective camera framing the stage. |
| `CameraControls` | `OrbitControls` | `—` | Read-only orbit/pan/zoom controller bound to `Camera`. |
| `ErrorMessage` | `string?` | `null` | Read-only error text from the most recent failed load, or `null`. |
| `LastStats` | `SoftwareRenderStats` | `—` | Read-only rendering statistics (triangle counts, timings) from the latest frame. |
| `Orbit` | `OrbitControls` | `—` | Read-only alias for `CameraControls`. |
| `PlayingAnimationIndex` | `int` | `-1` | Read-only index of the currently playing animation clip, or `-1` when stopped. |
| `Presentation` | `Viewport3DPresentation` | `—` | Read-only active presentation path reported by `Viewport3D`. |
| `Scene` | `Scene` | `—` | Read-only root `Scene` containing lighting rig, ground shadow plane, and model root. |

## Supporting types

### `AnimationClip` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Clip name from the glTF asset (used by `PlayAnimation(string)`). |
| `Tracks` | `KeyframeTrack[]` | `—` | Keyframe animation tracks targeting node transforms or morph weights. |
| `Duration` | `float` | `—` | Total clip length in seconds. |

### `BlendMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Opaque` | `0` | No blending; the fragment replaces the target. |
| `Alpha` | `1` | Standard straight alpha blending (`src.rgb * src.a + dst.rgb * (1 - src.a)`). |
| `PremultipliedAlpha` | `2` | Premultiplied alpha blending (`src.rgb + dst.rgb * (1 - src.a)`). |
| `Additive` | `3` | Additive glow blending (`src.rgb * src.a + dst.rgb`). |
| `Multiply` | `4` | Multiplicative tint blending (`src.rgb * dst.rgb`). |
| `Subtractive` | `5` | Subtractive blending (`dst.rgb * (1 - src.rgb)`). |

### `BoundingBox` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsEmpty` | `bool` | `—` | True when the box encloses no finite points. |
| `Center` | `Vector3` | `—` | Geometric midpoint of the axis-aligned bounding box. |
| `Size` | `Vector3` | `—` | Extents `(width, height, depth)` along each axis. |
| `SurfaceArea` | `float` | `—` | Total box surface area used by the BVH spatial builder. |

### `BoundingSphere` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsEmpty` | `bool` | `—` | True when the sphere encloses no finite points. |

### `BufferGeometry` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `int` | `—` | Process-wide unique geometry ID used in draw-call sorting. |
| `Name` | `string` | `—` | Optional debug name for the geometry. |
| `Topology` | `PrimitiveTopology` | `—` | Primitive assembly mode (triangles, lines, or points). |
| `DrawStart` | `int` | `—` | First index or vertex offset drawn. |
| `DrawCount` | `int` | `—` | Number of indices or vertices drawn (negative draws the full buffer). |
| `Groups` | `IReadOnlyList<GeometryGroup>` | `—` | Sub-mesh draw ranges for multi-material meshes. |
| `Attributes` | `IReadOnlyList<KeyValuePair<string, VertexAttribute>>` | `—` | Named vertex buffers (`position`, `normal`, `uv`, etc.). |
| `MorphTargets` | `IReadOnlyList<MorphTarget>` | `—` | Blend-shape attribute targets. |
| `StructureVersion` | `int` | `—` | Incremented when vertex attributes or the index buffer change structure. |
| `IndexVersion` | `int` | `—` | Incremented when index buffer contents are updated. |
| `MorphVersion` | `int` | `—` | Incremented when morph target buffers change. |
| `IsDisposed` | `bool` | `—` | True after `Dispose()` has released geometry buffers. |
| `Index` | `Array?` | `—` | Optional index array (`ushort[]` or `uint[]`). |
| `IndexCount` | `int` | `—` | Number of elements in `Index`. |
| `VertexCount` | `int` | `—` | Number of vertices in the `position` attribute. |
| `IndexFormat` | `IndexFormat` | `—` | Element bit-width (`UInt16` or `UInt32`). |
| `ElementCount` | `int` | `—` | Effective draw count (`IndexCount` if indexed, else `VertexCount`). |
| `BoundingBox` | `BoundingBox` | `—` | Axis-aligned bounding box around vertex positions. |
| `BoundingSphere` | `BoundingSphere` | `—` | Bounding sphere around vertex positions. |

### `Camera` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Near` | `float` | `—` | Distance to the near clipping plane. |
| `Far` | `float` | `—` | Distance to the far clipping plane. |
| `Zoom` | `float` | `—` | Optical zoom multiplier (`2` halves the field of view). |
| `IsOrthographic` | `bool` | `—` | True for `OrthographicCamera`, false for `PerspectiveCamera`. |
| `ProjectionMatrix` | `Matrix4x4` | `—` | View-space to clip-space projection matrix (`[0, 1]` depth). |
| `ViewMatrix` | `Matrix4x4` | `—` | World-space to camera view-space transform matrix. |
| `ViewProjectionMatrix` | `Matrix4x4` | `—` | Combined view and projection matrix. |

### `ColorF` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Luminance` | `float` | `—` | Relative perceptual luminance computed from linear RGB channels. |

### `CompareFunction` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Never` | `0` | Depth/stencil comparison never passes. |
| `Less` | `1` | Passes when incoming value is strictly less than stored buffer value. |
| `Equal` | `2` | Passes when incoming value equals stored buffer value. |
| `LessEqual` | `3` | Passes when incoming value is less than or equal to stored buffer value. |
| `Greater` | `4` | Passes when incoming value is strictly greater than stored buffer value. |
| `NotEqual` | `5` | Passes when incoming value differs from stored buffer value. |
| `GreaterEqual` | `6` | Passes when incoming value is greater than or equal to stored buffer value. |
| `Always` | `7` | Depth/stencil comparison always passes. |

### `Fog` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Color` | `ColorF` | `—` | Atmospheric fog color blended over distant geometry. |
| `Mode` | `FogMode` | `—` | Attenuation curve (`Linear` or `Exponential`). |
| `Near` | `float` | `—` | Starting distance where linear fog begins. |
| `Far` | `float` | `—` | Distance where linear fog reaches full opacity. |
| `Density` | `float` | `—` | Density factor for exponential squared fog. |

### `FogMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Linear` | `0` | Linearly interpolates fog factor between `Near` and `Far`. |
| `Exponential` | `1` | Exponentially attenuates visibility according to `Density`. |

### `GltfAsset` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Scene` | `Group` | `—` | Root `Group` of the glTF file's default scene. |
| `Scenes` | `IReadOnlyList<Group>` | `—` | All scene roots defined in the glTF file. |
| `Animations` | `IReadOnlyList<AnimationClip>` | `—` | Animation clips bound to the loaded node hierarchy. |
| `Cameras` | `IReadOnlyList<Camera>` | `—` | Cameras attached to their owning scene nodes. |
| `Lights` | `IReadOnlyList<Light>` | `—` | `KHR_lights_punctual` lights attached to scene nodes. |
| `Materials` | `IReadOnlyList<Material>` | `—` | All PBR materials instantiated while loading the asset. |
| `Textures` | `IReadOnlyList<Texture>` | `—` | All decoded textures created for the asset. |
| `Geometries` | `IReadOnlyList<BufferGeometry>` | `—` | All vertex/index geometries created for the asset. |
| `Warnings` | `IReadOnlyList<string>` | `—` | Non-fatal loader warnings for unsupported extensions or skipped items. |

### `Group` (class)

Scene-graph container node (`Object3D`) used to group child meshes, lights, and sub-assemblies under a shared transform.

## Related

- [Turntable viewer](/arc/turntable-viewer): Drag-to-spin 360° image-sequence product viewer for pre-rendered frames.
- [Video player](/arc/video-player): Native video player for pre-rendered 3D flythroughs with captions and chapters.
- [PDF viewer](/arc/pdf-viewer): Full-featured PDF viewer with thumbnails, outline, and search.
- [Terminal](/arc/terminal-view): High-performance VT100/xterm terminal emulator.

## Source

- `src/AwA.Arc.Graphics3D/UI/ModelViewer.cs`
- NuGet package: `AwAUI.Arc.Graphics3D`

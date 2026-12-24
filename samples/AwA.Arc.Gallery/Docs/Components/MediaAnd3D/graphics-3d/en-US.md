---
title: "Graphics 3D"
summary: "GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer."
---

<Demo name="Interactive 3D ModelViewer — Dafeiyu" />

## When to use

`ModelViewer` — GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.

- Use when you need GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.
- **Developer and ops consoles**: embed live terminal emulation, PDF inspection, or native media playback directly in desktop apps.
- **Interactive 3D product previews**: load glTF/GLB assets with orbit camera controls, raycast picking, and lighting presets.
- **Synchronized caption and waveform playback**: review audio or video assets with frame-accurate seeking and keyboard shortcuts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Graphics3D` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Graphics3D
```

```csharp
ArcTheme.Register();
AwA.Arc.Graphics3D.ArcGraphics3DControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Lighting, PBR Materials & Ground Shadows

Polished gold metal, clearcoat red paint, and matte white ceramic demonstrate computed studio/outdoor IBL reflections, auto-rotation, and soft ground shadows.

<Demo name="Lighting, PBR Materials & Ground Shadows" />

### Direct Viewport3D & OrbitControls

Low-level Viewport3D mounted directly onto a custom Scene, PerspectiveCamera, shadows, OrbitControls, and OnFrameRendering animation loop.

<Demo name="Direct Viewport3D & OrbitControls" />

## Anatomy and states

### Variants and sizes

- **`Side`**: `Front`, `Back`, `Double`

### Interaction states

- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.
- Turnkey 3D model viewer wrapping Viewport3D with automatic bounding-box framing, glTF/GLB asset loading, skeletal/node animation playback (AnimationMixer), computed studio IBL & lighting environment presets, soft ground shadow catcher, auto-rotation, wireframe inspection, camera reset, and click raycasting.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: GPU OpenGL & software PBR 3D scene graph, glTF/GLB loader with textures & animations, OrbitControls, Raycaster picking, Viewport3D and ModelViewer.
- **Responsive**: Turnkey 3D model viewer wrapping Viewport3D with automatic bounding-box framing, glTF/GLB asset loading, skeletal/node animation playback (AnimationMixer), computed studio IBL & lighting environment presets, soft ground shadow catcher, auto-rotation, wireframe inspection, camera reset, and click raycasting.

## API reference

Public properties and callbacks on `ModelViewer`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Asset` | `GltfAsset?` | `null` | Controls the asset setting. |
| `AutoRotate` | `bool` | `false` | Continuously orbits the model while the pointer is not dragging. |
| `AutoRotateSpeed` | `float` | `12` | Controls the auto rotate speed setting. |
| `CameraControlsEnabled` | `bool` | `true` | Controls the camera controls enabled behavior or state. |
| `DefaultAnimation` | `string?` | `null` | Text value controlling the component's default animation content. |
| `DefaultPreset` | `ModelViewerEnvironmentPreset` | `Studio` | Environment lighting preset: Studio, Outdoor, Sunset, Neutral, Night or None. |
| `EnvironmentIntensity` | `float` | `1` | Controls the environment intensity setting. |
| `Exposure` | `float` | `1` | Controls the exposure setting. |
| `ForceSoftwareRenderer` | `bool` | `false` | Controls the force software renderer behavior or state. |
| `GltfBytes` | `ReadOnlyMemory<byte>` | `ReadOnlyMemory`1` | Controls the gltf bytes setting. |
| `Height` | `float` | `400` | Height of the component or drawing surface, in device-independent units. |
| `Model` | `Object3D?` | `null` | Procedural or loaded 3D object hierarchy to frame and render. |
| `ShadowIntensity` | `float` | `0.35` | Darkness of the soft ground shadow catcher under the model (0..1). |
| `ShowControls` | `bool` | `true` | Controls whether the controls is visible. |
| `ShowEnvironmentPresets` | `bool` | `true` | Controls whether the environment presets is visible. |
| `Source` | `string?` | `null` | Text value controlling the component's source content. |
| `StageColor` | `ColorF?` | `null` | Controls the stage color setting. |
| `ToneMapping` | `ToneMapping` | `Neutral` | Tone mapping curve (Neutral, AcesFilmic, None, etc.) applied to the rendered image. |
| `Width` | `float` | `640` | Width of the component or drawing surface, in device-independent units. |
| `OnAutoRotateChanged` | `Action<bool>?` | `null` | Invoked after auto rotate changes; inspect the delegate signature for the updated value or event payload. |
| `OnLoadFailed` | `Action<Exception>?` | `null` | Invoked when the load failed event occurs; inspect the delegate signature for its event payload. |
| `OnModelLoaded` | `Action?` | `null` | Invoked when the model loaded event occurs; inspect the delegate signature for its event payload. |
| `OnPick` | `Action<RayHit?>?` | `null` | Invoked when clicking a mesh via BVH-accelerated Raycaster. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Animations` | `IReadOnlyList<AnimationClip>` | `not extracted` | Read-only animations state exposed by the component. |
| `Camera` | `PerspectiveCamera` | `not extracted` | Read-only camera state exposed by the component. |
| `CameraControls` | `OrbitControls` | `not extracted` | Read-only camera controls state exposed by the component. |
| `ErrorMessage` | `string?` | `not extracted` | Read-only error message state exposed by the component. |
| `LastStats` | `SoftwareRenderStats` | `not extracted` | Read-only last stats state exposed by the component. |
| `Orbit` | `OrbitControls` | `not extracted` | Read-only orbit state exposed by the component. |
| `PlayingAnimationIndex` | `int` | `not extracted` | Read-only playing animation index state exposed by the component. |
| `Presentation` | `Viewport3DPresentation` | `not extracted` | Read-only presentation state exposed by the component. |
| `Scene` | `Scene` | `not extracted` | Read-only scene state exposed by the component. |

## Supporting types

### `AnimationClip` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Tracks` | `KeyframeTrack[]` | `—` | Collection data supplied by the consuming application. |
| `Duration` | `float` | `—` | Length in seconds. |

### `BlendMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Opaque` | `0` | No blending; the fragment replaces the target. |
| `Alpha` | `1` | src.rgb * src.a + dst.rgb * (1 - src.a). |
| `PremultipliedAlpha` | `2` | src.rgb + dst.rgb * (1 - src.a). |
| `Additive` | `3` | src.rgb * src.a + dst.rgb. |
| `Multiply` | `4` | src.rgb * dst.rgb. |
| `Subtractive` | `5` | dst.rgb * (1 - src.rgb). |

### `BoundingBox` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsEmpty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Center` | `Vector3` | `—` | Structured data supplied by the consuming application. |
| `Size` | `Vector3` | `—` | Structured data supplied by the consuming application. |
| `SurfaceArea` | `float` | `—` | The surface area (used by the BVH builder). |

### `BoundingSphere` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsEmpty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `BufferGeometry` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `int` | `—` | A process-wide unique number (used in sort keys). |
| `Name` | `string` | `—` | A name for debugging. |
| `Topology` | `PrimitiveTopology` | `—` | How vertices form primitives. |
| `DrawStart` | `int` | `—` | First index (or vertex) to draw. |
| `DrawCount` | `int` | `—` | Number of indices (or vertices) to draw; negative draws everything. |
| `Groups` | `IReadOnlyList<GeometryGroup>` | `—` | Collection data supplied by the consuming application. |
| `Attributes` | `IReadOnlyList<KeyValuePair<string, VertexAttribute>>` | `—` | Collection data supplied by the consuming application. |
| `MorphTargets` | `IReadOnlyList<MorphTarget>` | `—` | Collection data supplied by the consuming application. |
| `StructureVersion` | `int` | `—` | Changes when attributes or the index are added, removed or replaced. |
| `IndexVersion` | `int` | `—` | Changes when index contents change. |
| `MorphVersion` | `int` | `—` | Changes when morph targets change. |
| `IsDisposed` | `bool` | `—` | True after Dispose. |
| `Index` | `Array?` | `—` | Collection data supplied by the consuming application. |
| `IndexCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `VertexCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IndexFormat` | `IndexFormat` | `—` | Structured data supplied by the consuming application. |
| `ElementCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `BoundingBox` | `BoundingBox` | `—` | The box around all positions (morph targets and skinning are not considered). |
| `BoundingSphere` | `BoundingSphere` | `—` | The sphere around all positions. |

### `Camera` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Near` | `float` | `—` | Distance of the near plane. |
| `Far` | `float` | `—` | Distance of the far plane. |
| `Zoom` | `float` | `—` | Magnification; 2 shows half as much. |
| `IsOrthographic` | `bool` | `—` | True for orthographic cameras. |
| `ProjectionMatrix` | `Matrix4x4` | `—` | View space to clip space (clip depth 0..1). |
| `ViewMatrix` | `Matrix4x4` | `—` | Structured data supplied by the consuming application. |
| `ViewProjectionMatrix` | `Matrix4x4` | `—` | Structured data supplied by the consuming application. |

### `ColorF` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Luminance` | `float` | `—` | Numeric value supplied by the consuming application. |

### `CompareFunction` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Never` | `0` |  |
| `Less` | `1` |  |
| `Equal` | `2` |  |
| `LessEqual` | `3` |  |
| `Greater` | `4` |  |
| `NotEqual` | `5` |  |
| `GreaterEqual` | `6` |  |
| `Always` | `7` |  |

### `Fog` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Color` | `ColorF` | `—` | Structured data supplied by the consuming application. |
| `Mode` | `FogMode` | `—` | Structured data supplied by the consuming application. |
| `Near` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Far` | `float` | `—` | Numeric value supplied by the consuming application. |
| `Density` | `float` | `—` | Numeric value supplied by the consuming application. |

### `FogMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Linear` | `0` | Linear between Near and Far. |
| `Exponential` | `1` | Exponential squared with Density. |

### `GltfAsset` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Scene` | `Group` | `—` | The root of the file's default scene. |
| `Scenes` | `IReadOnlyList<Group>` | `—` | The roots of all scenes of the file. |
| `Animations` | `IReadOnlyList<AnimationClip>` | `—` | The animations, bound to the loaded objects. |
| `Cameras` | `IReadOnlyList<Camera>` | `—` | The cameras, each a child of the node that carries it. |
| `Lights` | `IReadOnlyList<Light>` | `—` | The lights of `KHR_lights_punctual`, each a child of the node that carries it. |
| `Materials` | `IReadOnlyList<Material>` | `—` | Every material that was created (one glTF material can give several, for example with and without vertex colors). |
| `Textures` | `IReadOnlyList<Texture>` | `—` | Every texture that was created. |
| `Geometries` | `IReadOnlyList<BufferGeometry>` | `—` | Every geometry that was created. |
| `Warnings` | `IReadOnlyList<string>` | `—` | Things in the file that were skipped because the engine does not support them. |

### `Group` (class)

## Related

- [Terminal](/arc/terminal-view): High-performance VT100/xterm terminal emulator with TrueColor SGR, OSC hyperlinks, CJK wide glyphs, alternate screen, search, selection and row-cache painting.
- [PDF viewer](/arc/pdf-viewer): Full-featured PDF document viewer with page navigation, outline sidebar, text search, selection, zoom and safe link policy.
- [Audio player](/arc/audio-player): Native AVFoundation & PCM/WAV audio player with cover art, interactive waveform scrubbing, playlist controls, loop, volume and keyboard shortcuts.
- [Video player](/arc/video-player): Zero-copy Metal/AVFoundation video surface and player with WebP posters, WebVTT/SRT captions, chapter markers, scrubbing, speed and keyboard shortcuts.

## Source

- `src/AwA.Arc.Graphics3D/UI/ModelViewer.cs`
- NuGet package: `AwAUI.Arc.Graphics3D`

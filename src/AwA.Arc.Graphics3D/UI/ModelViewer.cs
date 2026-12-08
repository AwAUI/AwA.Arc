using System;
using System.Globalization;
using System.Numerics;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Graphics3D;

public enum ModelViewerEnvironmentPreset
{
    Studio,
    Sunset,
    Neutral,
    Night,
}

/// <summary>
/// Turnkey 3D model viewer wrapping <see cref="Viewport3D"/> with automatic bounding-box framing,
/// glTF/GLB asset loading, lighting environment presets, wireframe toggle, camera reset, and render telemetry.
/// </summary>
public sealed partial class ModelViewer : Component
{
    private readonly State<int> _revision = new(0);
    private readonly State<bool> _wireframe = new(false);
    private readonly State<ModelViewerEnvironmentPreset> _preset = new(ModelViewerEnvironmentPreset.Studio);

    private readonly Scene _scene = new();
    private readonly PerspectiveCamera _camera = new(45f, 16f / 9f, 0.05f, 500f);
    private readonly OrbitControls _orbit;
    private readonly Group _rigLights = new() { Name = "ModelViewerLights" };
    private readonly Group _modelRoot = new() { Name = "ModelViewerRoot" };

    private Object3D? _attachedModel;
    private GltfAsset? _ownedAsset;
    private ReadOnlyMemory<byte> _loadedBytes;
    private ModelViewerEnvironmentPreset? _appliedPreset;

    public ModelViewer()
    {
        _orbit = new OrbitControls(_camera) { EnableDamping = false };
        _camera.Position = new Vector3(0f, 1.5f, 4f);
        _scene.Add(_rigLights);
        _scene.Add(_modelRoot);
    }

    public Object3D? Model { get; set; }
    public GltfAsset? Asset { get; set; }
    public ReadOnlyMemory<byte> GltfBytes { get; set; }
    public ModelViewerEnvironmentPreset DefaultPreset { get; set; } = ModelViewerEnvironmentPreset.Studio;
    public bool ShowControls { get; set; } = true;
    public float Width { get; set; } = 640f;
    public float Height { get; set; } = 400f;
    public Action<RayHit?>? OnPick { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public Scene Scene => _scene;
    public PerspectiveCamera Camera => _camera;
    public OrbitControls Orbit => _orbit;
    public SoftwareRenderStats LastStats { get; private set; }

    protected override void OnUnmount()
    {
        _ownedAsset?.Dispose();
        _ownedAsset = null;
    }

    public void ResetCamera()
    {
        FitCameraToModel();
        _revision.Value = _revision.Peek() + 1;
    }

    public void SetCameraView(Vector3 position, Vector3? target = null)
    {
        var lookTarget = target ?? _orbit.Target;
        _orbit.Target = lookTarget;
        _camera.Position = position;
        _camera.LookAt(lookTarget);
        _orbit.Update(1f / 60f);
        _revision.Value = _revision.Peek() + 1;
    }

    public void RequestRender()
    {
        _revision.Value = _revision.Peek() + 1;
    }

    public void SetPreset(ModelViewerEnvironmentPreset preset)
    {
        _preset.Value = preset;
    }

    public void SetWireframe(bool enabled)
    {
        _wireframe.Value = enabled;
    }

    private void SyncModel()
    {
        Object3D? desired = Model ?? Asset?.Scene;
        if (desired is null && !GltfBytes.IsEmpty)
        {
            if (!_loadedBytes.Equals(GltfBytes))
            {
                _ownedAsset?.Dispose();
                _ownedAsset = GltfLoader.Load(GltfBytes);
                _loadedBytes = GltfBytes;
            }
            desired = _ownedAsset?.Scene;
        }

        if (ReferenceEquals(desired, _attachedModel)) return;
        if (_attachedModel is not null) _modelRoot.Remove(_attachedModel);
        _attachedModel = desired;
        if (desired is not null)
        {
            _modelRoot.Add(desired);
            FitCameraToModel();
        }
    }

    private void FitCameraToModel()
    {
        var bounds = _scene.ComputeBounds();
        if (!bounds.IsEmpty)
        {
            _orbit.FitToBounds(bounds, 1.35f);
            _orbit.Update(1f / 60f);
        }
        else
        {
            _camera.Position = new Vector3(0f, 1.5f, 4f);
            _camera.LookAt(Vector3.Zero);
        }
    }

    private void SyncLighting(ModelViewerEnvironmentPreset preset)
    {
        if (_appliedPreset == preset) return;
        _appliedPreset = preset;
        while (_rigLights.Children.Count > 0)
        {
            _rigLights.Remove(_rigLights.Children[^1]);
        }

        switch (preset)
        {
            case ModelViewerEnvironmentPreset.Sunset:
                _scene.Background = new ColorF(0.14f, 0.08f, 0.11f);
                _rigLights.Add(new HemisphereLight(new ColorF(1f, 0.72f, 0.52f), new ColorF(0.18f, 0.12f, 0.22f), 0.75f));
                _rigLights.Add(new DirectionalLight(new ColorF(1f, 0.64f, 0.38f), 2.2f) { Position = new Vector3(4f, 3f, 3f) });
                _rigLights.Add(new DirectionalLight(new ColorF(0.45f, 0.52f, 0.95f), 0.8f) { Position = new Vector3(-4f, 2f, -3f) });
                break;
            case ModelViewerEnvironmentPreset.Neutral:
                _scene.Background = new ColorF(0.16f, 0.17f, 0.19f);
                _rigLights.Add(new AmbientLight(ColorF.White, 0.65f));
                _rigLights.Add(new DirectionalLight(ColorF.White, 1.6f) { Position = new Vector3(3f, 5f, 4f) });
                break;
            case ModelViewerEnvironmentPreset.Night:
                _scene.Background = new ColorF(0.03f, 0.04f, 0.07f);
                _rigLights.Add(new HemisphereLight(new ColorF(0.28f, 0.42f, 0.75f), new ColorF(0.04f, 0.05f, 0.08f), 0.7f));
                _rigLights.Add(new PointLight(new ColorF(0.45f, 0.72f, 1f), 2.4f) { Position = new Vector3(2.5f, 3f, 3f) });
                break;
            default: // Studio
                _scene.Background = new ColorF(0.09f, 0.10f, 0.13f);
                _rigLights.Add(new HemisphereLight(new ColorF(0.95f, 0.97f, 1f), new ColorF(0.20f, 0.22f, 0.26f), 0.8f));
                _rigLights.Add(new DirectionalLight(new ColorF(1f, 0.98f, 0.94f), 1.9f) { Position = new Vector3(4f, 6f, 5f) });
                _rigLights.Add(new DirectionalLight(new ColorF(0.65f, 0.78f, 1f), 0.75f) { Position = new Vector3(-5f, 2f, -3f) });
                break;
        }
    }

    protected override Node Build()
    {
        _ = _revision.Value;
        var preset = _appliedPreset is null ? DefaultPreset : _preset.Value;
        SyncLighting(preset);
        SyncModel();

        float w = Math.Clamp(Width, 240f, 2048f);
        float h = Math.Clamp(Height, 160f, 1536f);
        bool wire = _wireframe.Value;

        var viewport = new Viewport3D
        {
            Scene = _scene,
            Camera = _camera,
            Orbit = _orbit,
            Wireframe = wire,
            Width = w,
            Height = h,
            OnPick = OnPick,
            OnRendered = stats => LastStats = stats,
        };

        var children = new NodeList(2) { viewport };

        if (ShowControls)
        {
            var bar = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border bg-surface px-3 py-2 text-xs",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children =
                        [
                            PresetBtn("Studio", ModelViewerEnvironmentPreset.Studio, preset),
                            PresetBtn("Sunset", ModelViewerEnvironmentPreset.Sunset, preset),
                            PresetBtn("Neutral", ModelViewerEnvironmentPreset.Neutral, preset),
                            PresetBtn("Night", ModelViewerEnvironmentPreset.Night, preset),
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-1.5",
                        Children =
                        [
                            ActionBtn(wire ? "Shaded" : "Wireframe", () => _wireframe.Value = !wire, active: wire, slot: "arc-mv-wireframe"),
                            ActionBtn("Reset View", ResetCamera, slot: "arc-mv-reset"),
                        ],
                    },
                ],
            };
            bar.Attributes["data-slot"] = "arc-model-viewer-controls";
            children.Add(bar);
        }

        var root = new Div
        {
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", w),
            Children = children,
        };
        root.Attributes["data-slot"] = "arc-model-viewer";
        root.Attributes["data-preset"] = preset.ToString().ToLowerInvariant();
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        root.Class = TailwindMerge.Cn("inline-flex flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground shadow-resting", root.Class.Text, Class);
        return root;
    }

    private UIButton PresetBtn(string label, ModelViewerEnvironmentPreset value, ModelViewerEnvironmentPreset current)
        => ActionBtn(label, () => _preset.Value = value, active: value == current);

    private static UIButton ActionBtn(string label, Action onClick, bool active = false, string? slot = null)
    {
        var btn = new UIButton
        {
            Class = active
                ? "rounded-control border border-accent bg-accent px-2 py-1 text-xs font-medium text-accent-foreground cursor-pointer"
                : "rounded-control border border-border bg-surface px-2 py-1 text-xs text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        if (slot is not null) btn.Attributes["data-slot"] = slot;
        return btn;
    }
}

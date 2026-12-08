using System.Buffers.Binary;
using System.Numerics;
using System.Text;
using AwA.Arc.Graphics3D;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.MediaAndProtocol.Tests;

[Collection("MediaAndProtocolTheme")]
public sealed class Graphics3DTests
{
    private static byte[] BuildMinimalTriangleGlb()
    {
        // Single equilateral-ish triangle in XY plane (3 float3 positions = 36 bytes)
        float[] verts =
        [
            -0.8f, -0.6f, 0f,
             0.8f, -0.6f, 0f,
             0.0f,  0.8f, 0f,
        ];
        byte[] bin = new byte[verts.Length * 4];
        Buffer.BlockCopy(verts, 0, bin, 0, bin.Length);

        string json = """
        {"asset":{"version":"2.0"},"scene":0,"scenes":[{"nodes":[0]}],"nodes":[{"mesh":0,"name":"TriangleNode"}],"meshes":[{"name":"TriMesh","primitives":[{"attributes":{"POSITION":0}}]}],"buffers":[{"byteLength":36}],"bufferViews":[{"buffer":0,"byteOffset":0,"byteLength":36,"target":34962}],"accessors":[{"bufferView":0,"componentType":5126,"count":3,"type":"VEC3","min":[-0.8,-0.6,0],"max":[0.8,0.8,0]}]}
        """;
        byte[] jsonBytes = Encoding.UTF8.GetBytes(json);
        int jsonPad = (4 - (jsonBytes.Length % 4)) % 4;
        int jsonChunkLen = jsonBytes.Length + jsonPad;
        int binPad = (4 - (bin.Length % 4)) % 4;
        int binChunkLen = bin.Length + binPad;
        int totalLen = 12 + 8 + jsonChunkLen + 8 + binChunkLen;

        byte[] glb = new byte[totalLen];
        var span = glb.AsSpan();
        BinaryPrimitives.WriteUInt32LittleEndian(span[0..], 0x46546C67u); // "glTF"
        BinaryPrimitives.WriteUInt32LittleEndian(span[4..], 2u);
        BinaryPrimitives.WriteUInt32LittleEndian(span[8..], (uint)totalLen);

        int offset = 12;
        BinaryPrimitives.WriteUInt32LittleEndian(span[offset..], (uint)jsonChunkLen);
        BinaryPrimitives.WriteUInt32LittleEndian(span[(offset + 4)..], 0x4E4F534Au); // JSON
        jsonBytes.CopyTo(span[(offset + 8)..]);
        for (int i = 0; i < jsonPad; i++) span[offset + 8 + jsonBytes.Length + i] = (byte)' ';
        offset += 8 + jsonChunkLen;

        BinaryPrimitives.WriteUInt32LittleEndian(span[offset..], (uint)binChunkLen);
        BinaryPrimitives.WriteUInt32LittleEndian(span[(offset + 4)..], 0x004E4942u); // BIN\0
        bin.CopyTo(span[(offset + 8)..]);
        return glb;
    }

    [Fact]
    public void SceneRaycasterAndOrbitControls_WorkTogether()
    {
        var scene = new Scene();
        var cube = new Mesh(new BoxGeometry(2f, 2f, 2f), new StandardMaterial
        {
            Color = new ColorF(0.25f, 0.55f, 0.95f),
            Metalness = 0.2f,
            Roughness = 0.35f,
        })
        {
            Name = "HeroCube",
        };
        scene.Add(cube);

        var camera = new PerspectiveCamera(45f, 16f / 9f, 0.1f, 100f)
        {
            Position = new Vector3(0f, 0f, 6f),
        };
        camera.LookAt(Vector3.Zero);

        var orbit = new OrbitControls(camera) { EnableDamping = false };
        orbit.FitToBounds(scene.ComputeBounds(), 1.3f);
        orbit.RotateLeft(0.3f);
        orbit.Update(1f / 60f);

        var raycaster = new Raycaster();
        raycaster.SetFromCamera(new Vector2(0f, 0f), camera);
        Assert.True(raycaster.IntersectFirst(scene, out var hit));
        Assert.Same(cube, hit.Object);
        Assert.True(hit.Distance > 0f);
    }

    [Fact]
    public void GltfLoader_LoadsBinaryGlbIntoSceneGraph()
    {
        byte[] glb = BuildMinimalTriangleGlb();
        using var asset = GltfLoader.Load(glb);

        Assert.NotNull(asset.Scene);
        Assert.Single(asset.Geometries);
        Assert.Equal(3, asset.Geometries[0].VertexCount);
        Assert.NotEmpty(asset.Scene.Children);
    }

    [Fact]
    public void SoftwareRenderer3D_RasterizesPbrSceneAndWireframeIntoBitmap()
    {
        var scene = new Scene { Background = new ColorF(0.05f, 0.06f, 0.09f) };
        scene.Add(new AmbientLight(ColorF.White, 0.4f));
        scene.Add(new DirectionalLight(new ColorF(1f, 0.96f, 0.9f), 2.0f) { Position = new Vector3(4f, 6f, 5f) });
        scene.Add(new Mesh(new SphereGeometry(1.2f, 20, 14), new StandardMaterial
        {
            Color = new ColorF(0.9f, 0.32f, 0.24f),
            Metalness = 0.35f,
            Roughness = 0.28f,
        }));

        var camera = new PerspectiveCamera(45f, 4f / 3f, 0.1f, 100f) { Position = new Vector3(0f, 0.8f, 4.2f) };
        camera.LookAt(Vector3.Zero);

        var renderer = new SoftwareRenderer3D();
        using var bmp = new Bitmap(new PixelSize(240, 180), PixelFormat.Rgba8888);
        var stats = renderer.Render(scene, camera, bmp);

        Assert.Equal(1, stats.MeshesDrawn);
        Assert.True(stats.TrianglesDrawn > 100);
        Assert.True(stats.PixelsShaded > 2000);

        renderer.Wireframe = true;
        var wireStats = renderer.Render(scene, camera, bmp);
        Assert.True(wireStats.TrianglesDrawn > 100);
    }

    [Fact]
    public void Viewport3DAndModelViewer_HeadlessSoftwareRenderAndPick()
    {
        byte[] glb = BuildMinimalTriangleGlb();
        var viewer = new ModelViewer
        {
            GltfBytes = glb,
            Width = 520f,
            Height = 320f,
        };

        using var host = new MediaProtocolHost(640f, 480f);
        host.Mount(viewer);

        Assert.NotNull(host.FindBySlot("arc-model-viewer"));
        Assert.NotNull(host.FindBySlot("arc-viewport-3d"));
        Assert.True(viewer.LastStats.TrianglesDrawn >= 1);

        // Switch preset and wireframe
        viewer.SetPreset(ModelViewerEnvironmentPreset.Sunset);
        viewer.SetWireframe(true);
        host.Frame();
        Assert.Equal("sunset", host.FindBySlot("arc-model-viewer")?.GetAttribute("data-preset"));

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(MediaProtocolHost.CountNonColorPixels(bmp, Color.White) > 100000);
    }
}

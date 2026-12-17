using System;
using System.Collections.Concurrent;
using System.Text;
using AwAUI;
using AwAUI.Platform;
using AwAUI.Threading;
using AwAUI.UI;

namespace AwA.Arc.Tests;

/// <summary>
/// AwA.Code#14: lines below the editor's pre-layout viewport were painted without syntax colors on first open and
/// only recovered after scrolling. The minimap's paint forces tokenization; the resulting text-layer invalidation was
/// issued inside the frame's paint pass and dropped when the frame cleared its dirty flags.
/// </summary>
[Collection("ArcTheme")]
public sealed class CodeEditorPaintInvalidationTests
{
    private const string Csproj = """
        <Project Sdk="Microsoft.NET.Sdk">
          <!--
            桌面端 WebView 聚合组合根 (design/31 §5, 对齐 AwAUI.Desktop 的 RID 构建期选择模式)：
            按 AwAUIDesktopTargetOS 仅引用当前目标平台的 WebView 后端 (Windows → WebView2, macOS → WKWebView; Wave 4 补齐 Linux)，
            同时支持运行期 DesktopWebView.Register(...) 注册以适配平台中立 NuGet 打包。
          -->
          <Import Project="$(RepoRoot)build/TargetFrameworks.props" />
          <Import Project="$(RepoRoot)build/Polyfills.props" />
          <PropertyGroup>
            <RootNamespace>AwAUI.WebView.Desktop</RootNamespace>
          </PropertyGroup>
          <PropertyGroup Condition="'$(AwAUIDesktopTargetOS)' == 'Windows'">
            <DefineConstants>$(DefineConstants);AWAUI_WEBVIEW_WIN32</DefineConstants>
          </PropertyGroup>
          <PropertyGroup Condition="'$(AwAUIDesktopTargetOS)' == 'macOS'">
            <DefineConstants>$(DefineConstants);AWAUI_WEBVIEW_MACOS</DefineConstants>
          </PropertyGroup>
          <PropertyGroup Condition="'$(AwAUIDesktopTargetOS)' == 'Linux'">
            <DefineConstants>$(DefineConstants);AWAUI_WEBVIEW_LINUX</DefineConstants>
          </PropertyGroup>
          <ItemGroup>
            <ProjectReference Include="../../AwAUI.Foundation/AwAUI.Foundation.csproj" />
            <ProjectReference Include="../../AwAUI.Platform/AwAUI.Platform.csproj" />
            <ProjectReference Include="../../AwAUI.UI/AwAUI.UI.csproj" />
            <ProjectReference Condition="'$(AwAUIDesktopTargetOS)' == 'Windows'" Include="../AwAUI.WebView.Win32/AwAUI.WebView.Win32.csproj" />
            <ProjectReference Condition="'$(AwAUIDesktopTargetOS)' == 'macOS'" Include="../AwAUI.WebView.MacOS/AwAUI.WebView.MacOS.csproj" />
          </ItemGroup>
        </Project>
        """;

    private static string CSharp()
    {
        var sb = new StringBuilder("using System;\n\nnamespace AwAUI.Platform;\n\n/// <summary>\n/// 系统级外观与输入设置（design/04「平台偏好」）。\n/// </summary>\npublic abstract class PlatformSettings\n{\n");
        for (int i = 0; i < 16; i++)
        {
            sb.Append("    /// <summary>两次点击被视为双击的最大距离（逻辑像素，各方向）。</summary>\n");
            sb.Append($"    public virtual double Value{i} => {i};\n\n");
        }
        return sb.Append("}\n").ToString();
    }

    [Theory]
    [InlineData("xml", "\n")]
    [InlineData("xml", "\r\n")]
    [InlineData("csharp", "\n")]
    [InlineData("csharp", "\r\n")]
    public void FirstPaintOfTallEditorMatchesAFreshRepaint(string languageId, string eol)
    {
        var previous = Reactive.CurrentThreadDispatcher;
        var dispatcher = new QueueDispatcher();
        Reactive.CurrentThreadDispatcher = dispatcher;
        try
        {
            var text = (languageId == "xml" ? Csproj : CSharp()).Replace("\r\n", "\n").Replace("\n", eol);
            using var doc = new EditorDocument(new Uri($"file:///issue14/file.{languageId}"), text, languageId);
            using var host = new ArcTestHost(width: 1200f, height: 1000f);
            CodeEditor? editor = null;
            host.Mount(new CodeEditor(doc) { ShowMinimap = true, OnReady = e => editor = e });
            for (int i = 0; i < 10; i++)
            {
                dispatcher.Drain();
                host.AdvanceClock(40);
            }
            Assert.NotNull(editor);
            Assert.True(editor!.Model.GetLineCount() >= 25);

            using var firstPaint = host.RenderBitmap();
            editor.Surface.InvalidateLineCache();
            editor.Surface.InvalidateLayers(CodeEditorLayers.All);
            using var freshPaint = host.RenderBitmap();

            Assert.Equal(0, ArcTestHost.CountDifferentPixels(firstPaint, freshPaint, 0));
            Assert.Empty(host.Diagnostics);
        }
        finally
        {
            Reactive.CurrentThreadDispatcher = previous;
        }
    }

    [Fact]
    public void WheelScrolling_PreciseTrackpadFollowsImmediatelyWithSubpixelAccumulation_AndDiscreteSmoothAccumulatesFutureTarget()
    {
        var previous = Reactive.CurrentThreadDispatcher;
        var dispatcher = new QueueDispatcher();
        Reactive.CurrentThreadDispatcher = dispatcher;
        try
        {
            var sb = new StringBuilder();
            for (int i = 1; i <= 200; i++)
                sb.Append($"public int Line{i} => {i};\n");

            using var doc = new EditorDocument(new Uri("file:///wheel/scroll.cs"), sb.ToString(), "csharp");
            using var host = new ArcTestHost(width: 800f, height: 400f);
            CodeEditor? editor = null;
            host.Mount(new CodeEditor(doc)
            {
                SmoothScrolling = true,
                ShowMinimap = false,
                OnReady = e => editor = e,
            });
            for (int i = 0; i < 6; i++)
            {
                dispatcher.Drain();
                host.AdvanceClock(20);
            }
            Assert.NotNull(editor);
            var vm = editor!.ViewModel!;
            var center = new Point(200f, 200f);

            // 1. 精确触控板事件（带小数增量）即使 SmoothScrolling=true 也必须 Immediate 1:1 跟随，并正确累计亚像素（5 × 0.4 = 2px）
            for (int i = 0; i < 5; i++)
            {
                host.Root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
                    center, 0f, -0.4f, WheelDeltaMode.Pixel, precise: true,
                    i == 0 ? ScrollPhase.Began : ScrollPhase.Changed, ScrollPhase.None,
                    PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(i * 8)));
            }
            Assert.Equal(2.0, vm.ViewLayout.GetCurrentScrollTop());
            Assert.False(vm.ViewLayout.GetScrollable().HasPendingScrollAnimation());

            // 2. 离散鼠标滚轮在 SmoothScrolling=true 下连续触发两次 60px，应累加到未来目标（2 + 60 + 60 = 122），不吞位移
            host.Root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
                center, 0f, -60f, WheelDeltaMode.Line, precise: false,
                ScrollPhase.None, ScrollPhase.None,
                PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(100)));
            host.Root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
                center, 0f, -60f, WheelDeltaMode.Line, precise: false,
                ScrollPhase.None, ScrollPhase.None,
                PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(108)));

            Assert.True(vm.ViewLayout.GetScrollable().HasPendingScrollAnimation());
            Assert.Equal(122.0, vm.ViewLayout.GetFutureViewport().Top);

            // 3. 触控板 MayBegin（手指轻放）应立即取消在途平滑滚动动画
            host.Root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
                center, 0f, 0f, WheelDeltaMode.Pixel, precise: true,
                ScrollPhase.MayBegin, ScrollPhase.None,
                PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(120)));
            Assert.False(vm.ViewLayout.GetScrollable().HasPendingScrollAnimation());
        }
        finally
        {
            Reactive.CurrentThreadDispatcher = previous;
        }
    }

    [Fact]
    public void RetinaSubpixelScrollAndCachedMinimapMatchFreshRepaint()
    {
        var previous = Reactive.CurrentThreadDispatcher;
        var dispatcher = new QueueDispatcher();
        Reactive.CurrentThreadDispatcher = dispatcher;
        try
        {
            var sb = new StringBuilder();
            for (int i = 1; i <= 200; i++)
                sb.Append($"public int Property{i} => {i};\n");

            using var doc = new EditorDocument(new Uri("file:///retina/minimap.cs"), sb.ToString(), "csharp");
            using var host = new ArcTestHost(width: 900f, height: 500f, scale: 2f);
            CodeEditor? editor = null;
            host.Mount(new CodeEditor(doc)
            {
                ShowMinimap = true,
                SmoothScrolling = true,
                OnReady = e => editor = e,
            });
            for (int i = 0; i < 8; i++)
            {
                dispatcher.Drain();
                host.AdvanceClock(20);
            }
            Assert.NotNull(editor);
            using var initialFrame = host.RenderBitmap();

            // 2x Retina 下 0.5pt 精确触控板增量应推进 1 个物理像素（0.5pt 逻辑偏移）
            var y0 = editor!.Surface.GetY(1);
            var center = new Point(250f, 200f);
            host.Root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
                center, 0f, -0.5f, WheelDeltaMode.Pixel, precise: true,
                ScrollPhase.Began, ScrollPhase.None,
                PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(10)));
            Assert.Equal(y0 - 0.5, editor.Surface.GetY(1), precision: 3);

            // 滚动多帧后，缓存的 Minimap DisplayList 应与彻底重置后的全量重绘像素完全一致
            host.Root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
                center, 0f, -80f, WheelDeltaMode.Pixel, precise: true,
                ScrollPhase.Changed, ScrollPhase.None,
                PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(20)));
            using var scrolledCached1 = host.RenderBitmap();
            host.Root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
                center, 0f, -12f, WheelDeltaMode.Pixel, precise: true,
                ScrollPhase.Changed, ScrollPhase.None,
                PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(28)));
            using var scrolledCached2 = host.RenderBitmap();

            editor.Surface.ResetMinimap();
            editor.Surface.InvalidateLayers(CodeEditorLayers.All);
            using var freshPaint = host.RenderBitmap();

            Assert.Equal(0, ArcTestHost.CountDifferentPixels(scrolledCached2, freshPaint, 0));
            Assert.Empty(host.Diagnostics);
        }
        finally
        {
            Reactive.CurrentThreadDispatcher = previous;
        }
    }

    private sealed class QueueDispatcher : IDispatcher
    {
        private readonly int _thread = Environment.CurrentManagedThreadId;
        private readonly ConcurrentQueue<Action> _queue = new();
        public bool CheckAccess() => Environment.CurrentManagedThreadId == _thread;
        public void Post(Action action) => _queue.Enqueue(action);
        public void Drain()
        {
            for (int guard = 0; guard < 100_000 && _queue.TryDequeue(out var action); guard++) action();
        }
    }
}

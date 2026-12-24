using AwA.Arc.Spreadsheet;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text.Testing;
using AwAUI.UI;

namespace AwA.Arc.Spreadsheet.Tests;

[CollectionDefinition("SpreadsheetTheme", DisableParallelization = true)]
public sealed class SpreadsheetThemeCollection;

/// <summary>Self-contained headless AwAUI render and interaction host for Spreadsheet tests.</summary>
internal sealed class SpreadsheetTestHost : IDisposable
{
    private TimeSpan _inputTime;

    public UIRoot Root { get; }
    public RenderPipeline Pipeline { get; }
    public ManualUIClock Clock { get; }
    public SoftwareRenderBackend Backend { get; }

    public SpreadsheetTestHost(float width = 1280f, float height = 720f)
    {
        ArcSpreadsheetControls.Register();
        ArcTheme.Register();
        ArcThemeManager.Apply(ArcThemeState.Default);

        Pipeline = new RenderPipeline(new TestTextEngine()) { IncludeAppStyleSheets = true };
        Pipeline.SetViewport(new Size(width, height), 1f);
        Clock = new ManualUIClock();
        Backend = new SoftwareRenderBackend();
        Root = new UIRoot { Pipeline = Pipeline, Clock = Clock };
        ArcTheme.Attach(Root);
    }

    public void Mount(Node node)
    {
        Root.Mount(node);
        Frame();
    }

    public void Frame()
    {
        for (int i = 0; i < 24; i++)
        {
            Root.RunFrame();
            if (!Root.NeedsFrame) return;
        }
    }

    public Bitmap RenderBitmap(Color? clear = null)
    {
        Frame();
        var px = PixelSize.FromSize(Pipeline.Viewport, Pipeline.Scale);
        using var target = (BitmapRenderTarget)Backend.CreateOffscreenTarget(px, Pipeline.Scale);
        target.Render(Pipeline.Frame, new RenderOptions(clear ?? Color.White, visualSlots: Pipeline.VisualSlots));
        var copy = new Bitmap(px);
        target.Bitmap.CopyTo(copy);
        return copy;
    }

    public static int CountNonColorPixels(Bitmap bmp, Color bg)
    {
        byte br = (byte)Math.Clamp((int)MathF.Round(bg.R * 255f), 0, 255);
        byte bgc = (byte)Math.Clamp((int)MathF.Round(bg.G * 255f), 0, 255);
        byte bb = (byte)Math.Clamp((int)MathF.Round(bg.B * 255f), 0, 255);
        int count = 0;
        for (int y = 0; y < bmp.Height; y++)
        {
            var row = bmp.GetRow(y);
            for (int x = 0; x < bmp.Width; x++)
            {
                int i = x * 4;
                if (Math.Abs(row[i] - br) > 3 || Math.Abs(row[i + 1] - bgc) > 3 || Math.Abs(row[i + 2] - bb) > 3)
                {
                    count++;
                }
            }
        }
        return count;
    }

    public List<Element> FindAll(Func<Element, bool> predicate)
    {
        var result = new List<Element>();
        Walk(Root.RootElement, predicate, result);
        return result;
    }

    public Element? FindBySlot(string slot)
        => FindAll(e => string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal)).FirstOrDefault();

    public List<Element> FindAllBySlot(string slot)
        => FindAll(e => string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal));

    public void Click(Element element)
    {
        var rect = element.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = element.GetBoundingClientRect();
        var pt = new Point(rect.Left + rect.Width * 0.5f, rect.Top + rect.Height * 0.5f);
        _inputTime += TimeSpan.FromMilliseconds(16);
        Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, _inputTime));
        _inputTime += TimeSpan.FromMilliseconds(16);
        Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, _inputTime));
        _inputTime += TimeSpan.FromMilliseconds(16);
        Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, _inputTime));
        Frame();
    }

    public void PressKey(PhysicalKey physicalKey, string key, KeyModifiers modifiers = KeyModifiers.None)
    {
        _inputTime += TimeSpan.FromMilliseconds(16);
        Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, physicalKey, modifiers, false, 0, _inputTime, key));
        _inputTime += TimeSpan.FromMilliseconds(16);
        Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, physicalKey, modifiers, false, 0, _inputTime, key));
        Frame();
    }

    private static void Walk(Element el, Func<Element, bool> predicate, List<Element> acc)
    {
        if (predicate(el)) acc.Add(el);
        foreach (var child in el.Children)
        {
            if (child is Element ce) Walk(ce, predicate, acc);
        }
    }

    public void Dispose()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        Root.Unmount();
        Backend.Dispose();
    }
}

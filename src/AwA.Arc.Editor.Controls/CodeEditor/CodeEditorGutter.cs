using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using AwA.Arc.Editor.Platform;

namespace AwA.Arc;

internal readonly record struct CodeEditorGutterLine(int ViewLineNumber, int ModelLineNumber, bool IsFirstOfModelLine, Rect Bounds, bool HasCursor);

internal sealed record CodeEditorGutterPointerEvent(PointerEvent Event, int ViewLineNumber, int ModelLineNumber, Rect Bounds, bool IsFirstOfModelLine = true);

internal sealed class CodeEditorGutterColumn
{
    private double _width;
    private bool _isVisible;

    public CodeEditorGutterColumn(string id, double order, double width = 0, bool isVisible = true)
    {
        Id = id;
        Order = order;
        _width = width;
        _isVisible = isVisible;
    }

    public string Id { get; }
    public double Order { get; }
    public bool IsBeforeLineNumbers => Order < 0;

    public double Width
    {
        get => _width;
        set
        {
            if (_width != value)
            {
                _width = value;
                Changed?.Invoke();
            }
        }
    }

    public bool IsVisible
    {
        get => _isVisible;
        set
        {
            if (_isVisible != value)
            {
                _isVisible = value;
                Changed?.Invoke();
            }
        }
    }

    public Action<DrawingContext, CodeEditorGutterLine>? Draw { get; set; }
    public Func<CodeEditorGutterPointerEvent, bool>? PointerPressed { get; set; }
    public Action<CodeEditorGutterPointerEvent?>? PointerMoved { get; set; }
    public Func<int, bool, bool>? IsInteractive { get; set; }

    internal event Action? Changed;
    public void Invalidate() => Invalidated?.Invoke();
    internal event Action? Invalidated;
    internal double EffectiveWidth => _isVisible ? Math.Max(0, _width) : 0;
}

internal sealed class CodeEditorGutter
{
    public const double GlyphMarginOrder = -100;
    public const double LinesDecorationsOrder = 100;
    public const double GitDiffOrder = 150;
    public const double FoldingOrder = 200;
    public const string GlyphMarginId = "glyphMargin";
    public const string LinesDecorationsId = "linesDecorations";
    public const string GitDiffId = "gitDiff";

    private readonly List<CodeEditorGutterColumn> _columns = [];

    public CodeEditorGutter()
    {
        GlyphMargin = new CodeEditorGutterColumn(GlyphMarginId, GlyphMarginOrder, 18, isVisible: false);
        LinesDecorations = new CodeEditorGutterColumn(LinesDecorationsId, LinesDecorationsOrder, 10, isVisible: false);
        GitDiff = new CodeEditorGutterColumn(GitDiffId, GitDiffOrder, 6, isVisible: false);
        Add(GlyphMargin);
        Add(LinesDecorations);
        Add(GitDiff);
    }

    public CodeEditorGutterColumn GlyphMargin { get; }
    public CodeEditorGutterColumn LinesDecorations { get; }
    public CodeEditorGutterColumn GitDiff { get; }
    public IReadOnlyList<CodeEditorGutterColumn> Columns => _columns;

    public event Action? LayoutChanged;
    public event Action? Invalidated;

    public CodeEditorGutterColumn? Get(string id) => _columns.FirstOrDefault(c => c.Id == id);

    public IDisposable Add(CodeEditorGutterColumn column)
    {
        var index = 0;
        while (index < _columns.Count && _columns[index].Order <= column.Order) index++;
        _columns.Insert(index, column);
        column.Changed += OnColumnChanged;
        column.Invalidated += OnColumnInvalidated;
        LayoutChanged?.Invoke();
        return RegistrationDisposable.ToDisposable(() =>
        {
            if (_columns.Remove(column))
            {
                column.Changed -= OnColumnChanged;
                column.Invalidated -= OnColumnInvalidated;
                LayoutChanged?.Invoke();
            }
        });
    }

    private void OnColumnChanged() => LayoutChanged?.Invoke();
    private void OnColumnInvalidated() => Invalidated?.Invoke();
}

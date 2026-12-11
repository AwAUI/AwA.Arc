using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AwA.Arc;

/// <summary>
/// A zero-reflection JSON tree node backed directly by <see cref="JsonElement"/>.
/// Children are materialized lazily on demand so huge documents only allocate nodes for opened branches.
/// Mirrors <c>TKCode.Arc/Tables/JsonViewer/JsonViewerModel.cs</c>.
/// </summary>
internal sealed class JsonViewerNode
{
    private List<JsonViewerNode>? _children;
    private JsonElement.ObjectEnumerator _objects;
    private bool _objectsStarted;
    private int _count = -1;
    private string? _primitiveText;

    public JsonViewerNode(JsonElement element, string path, string? key, int index, JsonViewerNode? parent, int depth)
    {
        Element = element;
        Path = path;
        Key = key;
        Index = index;
        Parent = parent;
        Depth = depth;
        Type = TypeOf(element);
    }

    public JsonElement Element { get; }
    public string Path { get; }

    /// <summary>Property name, or null for array items and the root.</summary>
    public string? Key { get; }

    /// <summary>Array index, or -1.</summary>
    public int Index { get; }

    public JsonViewerNode? Parent { get; }

    /// <summary>0-based depth (root is 0).</summary>
    public int Depth { get; }

    public JsonViewerValueType Type { get; }

    public bool IsBranch => Type is JsonViewerValueType.Object or JsonViewerValueType.Array;

    public bool IsRoot => Parent is null;

    /// <summary>Number of children of a branch (cached after first read).</summary>
    public int Count
    {
        get
        {
            if (_count >= 0)
            {
                return _count;
            }
            _count = Type switch
            {
                JsonViewerValueType.Array => Element.GetArrayLength(),
                JsonViewerValueType.Object => CountProperties(Element),
                _ => 0,
            };
            return _count;
        }
    }

    /// <summary>Cached primitive text representation.</summary>
    public string PrimitiveText => _primitiveText ??= JsonViewerPaths.PrimitiveText(Element);

    private static int CountProperties(JsonElement element)
    {
        int count = 0;
        foreach (var _ in element.EnumerateObject())
        {
            count++;
        }
        return count;
    }

    /// <summary>Returns the first <paramref name="limit"/> children, creating them lazily.</summary>
    public IReadOnlyList<JsonViewerNode> Children(int limit)
    {
        limit = Math.Min(limit, Count);
        _children ??= new List<JsonViewerNode>(Math.Min(limit, 64));

        if (Type == JsonViewerValueType.Array)
        {
            for (int i = _children.Count; i < limit; i++)
            {
                _children.Add(new JsonViewerNode(Element[i], JsonViewerPaths.Child(Path, i), null, i, this, Depth + 1));
            }
        }
        else if (Type == JsonViewerValueType.Object)
        {
            if (!_objectsStarted)
            {
                _objects = Element.EnumerateObject();
                _objectsStarted = true;
            }
            while (_children.Count < limit && _objects.MoveNext())
            {
                var prop = _objects.Current;
                _children.Add(new JsonViewerNode(prop.Value, JsonViewerPaths.Child(Path, prop.Name), prop.Name, -1, this, Depth + 1));
            }
        }

        return _children;
    }

    public static JsonViewerValueType TypeOf(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => JsonViewerValueType.Object,
        JsonValueKind.Array => JsonViewerValueType.Array,
        JsonValueKind.String => JsonViewerValueType.String,
        JsonValueKind.Number => JsonViewerValueType.Number,
        JsonValueKind.True or JsonValueKind.False => JsonViewerValueType.Boolean,
        _ => JsonViewerValueType.Null,
    };
}

/// <summary>Path, text, preview, and copy formatting helpers (zero reflection, NativeAOT safe).</summary>
internal static class JsonViewerPaths
{
    private static readonly JavaScriptEncoder s_encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;

    public static string Child(string parent, int index)
        => string.Create(CultureInfo.InvariantCulture, $"{parent}[{index}]");

    public static string Child(string parent, string key) => IsIdentifier(key)
        ? string.Concat(parent, ".", key)
        : string.Concat(parent, "[\"", JsonEncodedText.Encode(key, s_encoder).Value, "\"]");

    /// <summary>Matches <c>/^[A-Za-z_$][\w$]*$/</c>.</summary>
    private static bool IsIdentifier(string key)
    {
        if (key.Length == 0 || !(char.IsAsciiLetter(key[0]) || key[0] is '_' or '$'))
        {
            return false;
        }
        foreach (char c in key.AsSpan(1))
        {
            if (!(char.IsAsciiLetterOrDigit(c) || c is '_' or '$'))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Whether <paramref name="id"/> equals <paramref name="ancestor"/> or is nested inside it.</summary>
    public static bool Within(string ancestor, string id)
        => string.Equals(id, ancestor, StringComparison.Ordinal)
        || (id.Length > ancestor.Length
            && id.StartsWith(ancestor, StringComparison.Ordinal)
            && id[ancestor.Length] is '.' or '[');

    public static string PrimitiveText(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString() ?? string.Empty,
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        JsonValueKind.Null => "null",
        JsonValueKind.Undefined => "undefined",
        _ => element.GetRawText(),
    };

    /// <summary>Copied text: strings raw, branches as 2-space indented JSON, primitives as their literal.</summary>
    public static string CopyText(JsonElement element)
    {
        if (element.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
        {
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = s_encoder }))
            {
                element.WriteTo(writer);
            }
            return Encoding.UTF8.GetString(stream.GetBuffer(), 0, (int)stream.Length);
        }
        return PrimitiveText(element);
    }

    public static string TypeName(JsonViewerValueType type) => type switch
    {
        JsonViewerValueType.Object => "object",
        JsonViewerValueType.Array => "array",
        JsonViewerValueType.String => "string",
        JsonViewerValueType.Number => "number",
        JsonViewerValueType.Boolean => "boolean",
        _ => "null",
    };

    public static string CountLabel(JsonViewerValueType type, int count) => type == JsonViewerValueType.Array
        ? string.Create(CultureInfo.InvariantCulture, $"{count} {(count == 1 ? "item" : "items")}")
        : string.Create(CultureInfo.InvariantCulture, $"{count} {(count == 1 ? "key" : "keys")}");

    /// <summary>Collapsed summary preview: <c>{ 4 keys }</c>, <c>[ 12 items ]</c>, <c>{}</c>, <c>[]</c>.</summary>
    public static string CollapsedSummary(JsonViewerValueType type, int count)
    {
        string open = type == JsonViewerValueType.Array ? "[" : "{";
        string close = type == JsonViewerValueType.Array ? "]" : "}";
        if (count == 0)
        {
            return open + close;
        }
        return string.Concat(open, " ", CountLabel(type, count), " ", close);
    }

    /// <summary>Collects every branch path up to <paramref name="maxDepth"/>.</summary>
    public static List<string> AllBranches(JsonElement root, string rootName, int maxDepth = int.MaxValue)
    {
        var output = new List<string>();
        Visit(root, rootName, 0);
        return output;

        void Visit(JsonElement element, string path, int depth)
        {
            if (depth >= maxDepth || element.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))
            {
                return;
            }
            output.Add(path);
            if (element.ValueKind == JsonValueKind.Array)
            {
                int i = 0;
                foreach (var item in element.EnumerateArray())
                {
                    if (item.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                    {
                        Visit(item, Child(path, i), depth + 1);
                    }
                    i++;
                }
            }
            else
            {
                foreach (var prop in element.EnumerateObject())
                {
                    if (prop.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
                    {
                        Visit(prop.Value, Child(path, prop.Name), depth + 1);
                    }
                }
            }
        }
    }
}

/// <summary>
/// Search result: matching paths in document order (up to <see cref="MaxMatches"/>), ancestor paths for
/// preservation & auto-expansion, and page reach needed per ancestor.
/// </summary>
internal sealed class JsonViewerSearch
{
    public const int MaxMatches = 2000;

    private JsonViewerSearch(string needle) => Needle = needle;

    public string Needle { get; }
    public List<string> Matches { get; } = new();
    public HashSet<string> MatchSet { get; } = new(StringComparer.Ordinal);
    public HashSet<string> Ancestors { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> Needed { get; } = new(StringComparer.Ordinal);

    private sealed class Frame
    {
        public Frame? Parent;
        public string? Path;
        public string? Key;
        public int Index = -1;
        public int ChildIndex;

        public string GetPath(string rootName)
        {
            if (Path is not null)
            {
                return Path;
            }
            Path = Parent is null
                ? rootName
                : Key is not null
                    ? JsonViewerPaths.Child(Parent.GetPath(rootName), Key)
                    : JsonViewerPaths.Child(Parent.GetPath(rootName), Index);
            return Path;
        }
    }

    public static JsonViewerSearch Run(JsonElement root, string rootName, string needle)
    {
        var search = new JsonViewerSearch(needle);
        search.Visit(root, new Frame { Path = rootName }, null, rootName);
        return search;
    }

    private void Visit(JsonElement element, Frame frame, string? name, string rootName)
    {
        if (Matches.Count >= MaxMatches)
        {
            return;
        }

        var kind = element.ValueKind;
        bool isBranch = kind is JsonValueKind.Object or JsonValueKind.Array;
        bool keyHit = name is not null && name.Contains(Needle, StringComparison.OrdinalIgnoreCase);
        bool valueHit = !isBranch && JsonViewerPaths.PrimitiveText(element).Contains(Needle, StringComparison.OrdinalIgnoreCase);

        if (keyHit || valueHit)
        {
            string path = frame.GetPath(rootName);
            Matches.Add(path);
            MatchSet.Add(path);

            for (var ancestor = frame.Parent; ancestor is not null; ancestor = ancestor.Parent)
            {
                Ancestors.Add(ancestor.GetPath(rootName));
            }

            var child = frame;
            for (var ancestor = frame.Parent; ancestor is not null; ancestor = ancestor.Parent)
            {
                string ancestorPath = ancestor.GetPath(rootName);
                int reach = child.ChildIndex + 1;
                Needed[ancestorPath] = Needed.TryGetValue(ancestorPath, out int current) ? Math.Max(current, reach) : reach;
                child = ancestor;
            }
        }

        if (!isBranch)
        {
            return;
        }

        int index = 0;
        if (kind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                Visit(item, new Frame { Parent = frame, Index = index, ChildIndex = index }, null, rootName);
                index++;
                if (Matches.Count >= MaxMatches)
                {
                    return;
                }
            }
        }
        else
        {
            foreach (var prop in element.EnumerateObject())
            {
                Visit(prop.Value, new Frame { Parent = frame, Key = prop.Name, ChildIndex = index }, prop.Name, rootName);
                index++;
                if (Matches.Count >= MaxMatches)
                {
                    return;
                }
            }
        }
    }
}

/// <summary>One flat visible row projected from the JSON tree (either a node or a "Show N more" pagination row).</summary>
internal sealed class JsonViewerRowModel
{
    public JsonViewerRowModel(
        string id,
        JsonViewerNode? node,
        JsonViewerNode? owner,
        int depth,
        bool isOpen,
        int position,
        int setSize,
        int hidden,
        string[] ancestorBranchIds)
    {
        Id = id;
        Node = node;
        Owner = owner;
        Depth = depth;
        IsOpen = isOpen;
        Position = position;
        SetSize = setSize;
        Hidden = hidden;
        AncestorBranchIds = ancestorBranchIds;
    }

    public string Id { get; }
    public JsonViewerNode? Node { get; }
    public JsonViewerNode? Owner { get; }
    public int Depth { get; }
    public bool IsOpen { get; }
    public int Position { get; }
    public int SetSize { get; }
    public int Hidden { get; }

    /// <summary>Ancestor branch paths from depth 0..Depth-1 for active-branch guide highlighting.</summary>
    public string[] AncestorBranchIds { get; }
}

/// <summary>
/// Cached zero-reflection projection engine for <see cref="JsonViewer"/>.
/// Separates document parsing, search, and flat visible-row projection so scroll/hover/focus rebuilds are O(1).
/// </summary>
internal sealed class JsonViewerProjectionEngine : IDisposable
{
    private JsonDocument? _document;
    private JsonViewerNode? _root;
    private string? _parseError;

    // Input cache keys
    private string? _lastRawJson;
    private JsonNode? _lastJsonNode;
    private bool _hasLastElement;
    private string _lastRootName = "$";
    private int _lastExpandDepth = -1;

    // Search cache
    private string _lastNeedle = "";
    private JsonViewerSearch? _search;

    // Flat projection cache
    private int _lastExpandedVersion = -1;
    private int _lastPageSize = -1;
    private bool _lastFilterMatchesOnly;
    private bool _projectionValid;

    private readonly List<JsonViewerRowModel> _rows = new(64);
    private readonly Dictionary<string, int> _rowIndex = new(StringComparer.Ordinal);
    private readonly List<string> _ancestorStack = new(16);

    public JsonViewerNode? Root => _root;
    public string? ParseError => _parseError;
    public JsonViewerSearch? Search => _search;
    public IReadOnlyList<JsonViewerRowModel> Rows => _rows;
    public int RowCount => _rows.Count;

    public int IndexOf(string? id)
        => id is not null && _rowIndex.TryGetValue(id, out int idx) ? idx : -1;

    public JsonViewerRowModel? FindRow(string? id)
        => id is not null && _rowIndex.TryGetValue(id, out int idx) && idx < _rows.Count ? _rows[idx] : null;

    /// <summary>
    /// Ensures the backing <see cref="JsonDocument"/> and root <see cref="JsonViewerNode"/> are up to date.
    /// Returns true if the document changed (so the caller can reset expansion state).
    /// </summary>
    public bool EnsureDocument(string? rawJson, JsonNode? valueNode, JsonElement? element, string rootName, int expandDepth)
    {
        bool rootNameChanged = !string.Equals(_lastRootName, rootName, StringComparison.Ordinal);
        bool depthChanged = _lastExpandDepth != expandDepth;

        if (element.HasValue)
        {
            if (_hasLastElement && !rootNameChanged && !depthChanged)
            {
                return false;
            }
            _document?.Dispose();
            _document = null;
            _parseError = null;
            _root = new JsonViewerNode(element.Value.Clone(), rootName, null, -1, null, 0);
            _lastRawJson = null;
            _lastJsonNode = null;
            _hasLastElement = true;
            _lastRootName = rootName;
            _lastExpandDepth = expandDepth;
            InvalidateSearchAndProjection();
            return true;
        }

        if (valueNode is not null)
        {
            if (ReferenceEquals(_lastJsonNode, valueNode) && !rootNameChanged && !depthChanged)
            {
                return false;
            }
            _document?.Dispose();
            _document = null;
            _parseError = null;
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream))
            {
                valueNode.WriteTo(writer);
            }
            _document = JsonDocument.Parse(stream.ToArray());
            _root = new JsonViewerNode(_document.RootElement, rootName, null, -1, null, 0);
            _lastRawJson = null;
            _lastJsonNode = valueNode;
            _hasLastElement = false;
            _lastRootName = rootName;
            _lastExpandDepth = expandDepth;
            InvalidateSearchAndProjection();
            return true;
        }

        string safeJson = rawJson ?? "";
        if (!_hasLastElement && _lastJsonNode is null && string.Equals(_lastRawJson, safeJson, StringComparison.Ordinal) && !rootNameChanged && !depthChanged)
        {
            return false;
        }

        _document?.Dispose();
        _document = null;
        _root = null;
        _parseError = null;
        _lastRawJson = safeJson;
        _lastJsonNode = null;
        _hasLastElement = false;
        _lastRootName = rootName;
        _lastExpandDepth = expandDepth;

        try
        {
            _document = JsonDocument.Parse(safeJson);
            _root = new JsonViewerNode(_document.RootElement, rootName, null, -1, null, 0);
        }
        catch (JsonException ex)
        {
            _parseError = ex.Message;
        }

        InvalidateSearchAndProjection();
        return true;
    }

    public bool EnsureSearch(string needle)
    {
        if (string.Equals(_lastNeedle, needle, StringComparison.Ordinal) && (_search is not null || needle.Length == 0))
        {
            return false;
        }

        _lastNeedle = needle;
        _search = _root is not null && needle.Length > 0
            ? JsonViewerSearch.Run(_root.Element, _lastRootName, needle)
            : null;
        _projectionValid = false;
        return true;
    }

    public void EnsureProjected(
        HashSet<string> expanded,
        HashSet<string> closedWhileSearching,
        string closedNeedle,
        Dictionary<string, int> pages,
        int pageSize,
        bool filterMatchesOnly,
        int stateVersion)
    {
        if (_projectionValid
            && _lastExpandedVersion == stateVersion
            && _lastPageSize == pageSize
            && _lastFilterMatchesOnly == filterMatchesOnly)
        {
            return;
        }

        _rows.Clear();
        _rowIndex.Clear();
        _ancestorStack.Clear();

        if (_root is not null)
        {
            Visit(_root, 1, 1, expanded, closedWhileSearching, closedNeedle, pages, pageSize, filterMatchesOnly);
        }

        _lastExpandedVersion = stateVersion;
        _lastPageSize = pageSize;
        _lastFilterMatchesOnly = filterMatchesOnly;
        _projectionValid = true;
    }

    public bool IsBranchOpen(string id, HashSet<string> expanded, HashSet<string> closedWhileSearching, string closedNeedle)
    {
        if (_search is not null && _search.Ancestors.Contains(id))
        {
            return !(string.Equals(closedNeedle, _lastNeedle, StringComparison.Ordinal) && closedWhileSearching.Contains(id));
        }
        return expanded.Contains(id);
    }

    /// <summary>Computes the active branch path for vertical indent guide highlighting.</summary>
    public string? ComputeActiveBranch(string? hoveredId, string? focusedId)
    {
        string? targetId = hoveredId ?? focusedId;
        var row = FindRow(targetId);
        if (row is null)
        {
            return null;
        }
        if (row.Node is { IsBranch: true } && row.IsOpen)
        {
            return row.Id;
        }
        return row.Node?.Parent?.Path ?? row.Owner?.Path;
    }

    private void Visit(
        JsonViewerNode node,
        int position,
        int setSize,
        HashSet<string> expanded,
        HashSet<string> closedWhileSearching,
        string closedNeedle,
        Dictionary<string, int> pages,
        int pageSize,
        bool filterMatchesOnly)
    {
        // When filtering matches only, skip subtrees that neither match nor contain a match
        if (filterMatchesOnly && _search is not null && !node.IsRoot)
        {
            bool isMatch = _search.MatchSet.Contains(node.Path);
            bool isAncestor = _search.Ancestors.Contains(node.Path);
            if (!isMatch && !isAncestor)
            {
                return;
            }
        }

        bool isOpen = node.IsBranch && IsBranchOpen(node.Path, expanded, closedWhileSearching, closedNeedle);
        string[] ancestorSnapshot = _ancestorStack.Count == 0 ? Array.Empty<string>() : _ancestorStack.ToArray();

        _rowIndex[node.Path] = _rows.Count;
        _rows.Add(new JsonViewerRowModel(node.Path, node, null, node.Depth, isOpen, position, setSize, 0, ancestorSnapshot));

        if (!isOpen)
        {
            return;
        }

        int count = node.Count;
        if (count == 0)
        {
            return;
        }

        int shown;
        if (pageSize <= 0)
        {
            shown = count;
        }
        else
        {
            int pageCount = pages.TryGetValue(node.Path, out int p) ? p : 1;
            int needed = _search is not null && _search.Needed.TryGetValue(node.Path, out int n) ? n : 0;
            shown = Math.Min(count, Math.Max(pageCount * pageSize, needed));
        }

        int hidden = count - shown;
        int childSetSize = shown + (hidden > 0 ? 1 : 0);
        var children = node.Children(shown);

        _ancestorStack.Add(node.Path);
        try
        {
            for (int i = 0; i < shown; i++)
            {
                Visit(children[i], i + 1, childSetSize, expanded, closedWhileSearching, closedNeedle, pages, pageSize, filterMatchesOnly);
            }

            if (hidden > 0 && !(filterMatchesOnly && _search is not null))
            {
                string moreId = node.Path + "::more";
                string[] moreAncestors = _ancestorStack.ToArray();
                _rowIndex[moreId] = _rows.Count;
                _rows.Add(new JsonViewerRowModel(moreId, null, node, node.Depth + 1, false, childSetSize, childSetSize, hidden, moreAncestors));
            }
        }
        finally
        {
            _ancestorStack.RemoveAt(_ancestorStack.Count - 1);
        }
    }

    public void InvalidateProjection()
    {
        _projectionValid = false;
    }

    private void InvalidateSearchAndProjection()
    {
        _lastNeedle = "";
        _search = null;
        _projectionValid = false;
    }

    public void Dispose()
    {
        _document?.Dispose();
        _document = null;
        _root = null;
        _search = null;
        _rows.Clear();
        _rowIndex.Clear();
        _ancestorStack.Clear();
        _lastRawJson = null;
        _lastJsonNode = null;
        _hasLastElement = false;
        _projectionValid = false;
    }
}

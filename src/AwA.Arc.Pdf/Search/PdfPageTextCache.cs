using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Pdf;

/// <summary>Bounded LRU cache for extracted <see cref="PdfPageText"/> instances.</summary>
public sealed class PdfPageTextCache
{
    private readonly PdfDocument _document;
    private readonly int _capacity;
    private readonly Dictionary<int, PdfPageText> _map = new();
    private readonly LinkedList<int> _order = new();

    public PdfPageTextCache(PdfDocument document, int capacity = 64)
    {
        _document = document;
        _capacity = capacity > 4 ? capacity : 64;
    }

    public async Task<PdfPageText> GetAsync(int pageIndex, CancellationToken cancellationToken)
    {
        lock (_map)
        {
            if (_map.TryGetValue(pageIndex, out var cached))
            {
                return cached;
            }
        }

        var loaded = await _document.GetPageTextAsync(pageIndex, cancellationToken).ConfigureAwait(false);
        lock (_map)
        {
            if (!_map.ContainsKey(pageIndex))
            {
                if (_order.Count >= _capacity && _order.First is { } oldest)
                {
                    _map.Remove(oldest.Value);
                    _order.RemoveFirst();
                }
                _map[pageIndex] = loaded;
                _order.AddLast(pageIndex);
            }
        }
        return loaded;
    }

    public void Clear()
    {
        lock (_map)
        {
            _map.Clear();
            _order.Clear();
        }
    }
}

using System.Globalization;
using System.Text;
using AwA.Arc.Terminal;

namespace AwA.Arc.MediaAndProtocol.Tests;

/// <summary>A full scrollback reuses the rows it drops: neither the rows that stay nor frames handed out earlier may notice.</summary>
public sealed class TerminalScrollbackTests
{
    private const int Columns = 40;
    private const int Rows = 8;

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    [InlineData(97)]
    public void FullScrollback_KeepsTheSameRowsAsAnUnlimitedOne(int limit)
    {
        var random = new Random(limit);
        using var limited = new ManagedVtBackend(Columns, Rows, limit);
        using var unlimited = new ManagedVtBackend(Columns, Rows, 100_000);

        for (var step = 0; step < 60; step++)
        {
            var output = RandomOutput(random);
            limited.Feed(output);
            unlimited.Feed(output);

            var kept = AllRows(limited);
            var expected = AllRows(unlimited);
            Assert.True(kept.Count <= limit + Rows);
            Assert.Equal(expected.Skip(expected.Count - kept.Count), kept);
        }
    }

    [Fact]
    public void EarlierFrame_IsNotChangedByRowsThatAreReused()
    {
        using var vt = new ManagedVtBackend(Columns, Rows, 10);
        for (var i = 0; i < 40; i++) vt.Feed($"\x1b[3{i % 8}mold {i} e\u0301\x1b[0m\r\n");
        var frame = vt.CaptureFrame();
        var before = frame.Rows.Select(Describe).ToArray();

        for (var i = 0; i < 200; i++) vt.Feed($"new {i}\r\n");

        Assert.Equal(before, frame.Rows.Select(Describe));
    }

    [Fact]
    public void ReusedRows_GetIdsOfTheirOwn()
    {
        using var vt = new ManagedVtBackend(Columns, Rows, 5);
        for (var i = 0; i < Rows; i++) vt.Feed("\r\n"); // from here on every line scrolls
        var seen = new HashSet<ulong>();
        for (var i = 0; i < 100; i++)
        {
            vt.Feed($"line {i}\r\n");
            seen.Add(vt.CaptureFrame().Rows[^2].RowId);
        }

        Assert.Equal(100, seen.Count);
    }

    private static string RandomOutput(Random random)
    {
        var sb = new StringBuilder();
        for (var n = random.Next(1, 30); n > 0; n--)
        {
            switch (random.Next(12))
            {
                case 0: sb.Append("宽字符 e\u0301 👍🏽\r\n"); break;
                case 1: sb.Append(CultureInfo.InvariantCulture, $"\x1b[2;{random.Next(4, Rows)}r\x1b[{random.Next(1, Rows + 1)};1H\r\n\n\x1b[r\x1b[{Rows};1H"); break;
                case 2: sb.Append(CultureInfo.InvariantCulture, $"\x1b[{random.Next(1, 4)}S"); break;
                case 3: sb.Append(CultureInfo.InvariantCulture, $"\x1b[H\x1b[{random.Next(1, 3)}L\x1b[{Rows};1H"); break;
                case 4: sb.Append("\x1b[?1049h full screen\r\n\n\n\n\n\n\n\n\n\n\x1b[?1049l"); break;
                case 5: sb.Append('w', random.Next(30, 130)).Append("\r\n"); break;
                default:
                    for (var s = random.Next(0, 7); s > 0; s--) sb.Append(CultureInfo.InvariantCulture, $"\x1b[38;5;{random.Next(256)}m{s}");
                    sb.Append(CultureInfo.InvariantCulture, $"\x1b[0m line {random.Next(10_000)}\r\n");
                    break;
            }
        }

        return sb.ToString();
    }

    private static List<string> AllRows(ManagedVtBackend vt)
    {
        vt.Scroll(ViewportScroll.Top);
        var frame = vt.CaptureFrame();
        var total = frame.Scrollbar.TotalRows;
        var rows = new List<string>();
        for (long top = 0; top < total; top += Rows)
        {
            vt.Scroll(ViewportScroll.ToRow(top));
            frame = vt.CaptureFrame();
            foreach (var (row, i) in frame.Rows.Select((r, i) => (r, i)))
            {
                if (frame.Scrollbar.Offset + i == rows.Count) rows.Add(Describe(row));
            }
        }

        vt.Scroll(ViewportScroll.Bottom);
        return rows;
    }

    private static string Describe(RowSnapshot row) => $"{row.ContentHash:x} {row.Flags} {row.GetPlainText()}";
}

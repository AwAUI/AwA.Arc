using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Connection lifecycle state for one app in <see cref="ConnectorSetup"/>.</summary>
public enum ConnectorPhase
{
    /// <summary>Not connected: the row shows the app's description and Connect.</summary>
    Idle,

    /// <summary>The first step: the app's sign-in page is opening (OAuth redirect or popup).</summary>
    Redirecting,

    /// <summary>The person is approving the access in the app.</summary>
    Authorizing,

    /// <summary>Access was granted and the first sync runs; the row counts what it has read.</summary>
    Syncing,

    /// <summary>Connected: the row shows the account and Connected, which opens the granted scopes.</summary>
    Connected,

    /// <summary>The connect failed: an alert, the reason and Retry.</summary>
    Failed,

    /// <summary>Access is being revoked after the inline confirmation.</summary>
    Disconnecting,
}

/// <summary>
/// Built-in neutral marks of <see cref="ConnectorMark"/> (Lucide glyphs for common kinds of apps, no brand logos).
/// Preserves all legacy <c>AwA.Arc.Special.Ai</c> values (<see cref="Cloud"/>) alongside all official <c>TKCode.Arc</c> values.
/// </summary>
public enum ConnectorMarkKind
{
    /// <summary>No built-in glyph: the mark shows <see cref="ConnectorMark.Glyph"/>, or the first letter of the name.</summary>
    None = 0,

    /// <summary>Team chat (a speech bubble).</summary>
    Chat,

    /// <summary>A code host (a branch).</summary>
    Code,

    /// <summary>Documents and wikis (a page).</summary>
    Docs,

    /// <summary>A file drive (a folder).</summary>
    Drive,

    /// <summary>An issue tracker (a dotted circle).</summary>
    Issues,

    /// <summary>A calendar.</summary>
    Calendar,

    /// <summary>Email (an envelope).</summary>
    Mail,

    /// <summary>A CRM (people).</summary>
    Crm,

    /// <summary>A database.</summary>
    Database,

    /// <summary>Analytics (a bar chart).</summary>
    Analytics,

    /// <summary>Cloud infrastructure / deployments (a cloud).</summary>
    Cloud,
}

/// <summary>
/// One external app or tool integration listed inside <see cref="ConnectorSetup"/>.
/// Write <see cref="Scopes"/> as plain-language capabilities ("Post replies as your assistant"), not raw OAuth scope strings.
/// </summary>
public sealed record ConnectorApp(
    string Id,
    string Name,
    string Description,
    ConnectorMarkKind Kind = ConnectorMarkKind.None,
    string? Account = null,
    IReadOnlyList<string>? Scopes = null)
{
    /// <summary>Custom 24 × 24 stroked glyph that takes the place of the built-in <see cref="Kind"/> glyph.</summary>
    public SvgDocument? Glyph { get; init; }

    /// <summary>The host the sign-in opens on ("Opening chat.example.com…"); <see cref="Name"/> when not set.</summary>
    public string? Host { get; init; }

    /// <summary>How many items the first sync reads, when known (reserves the count's width while rolling).</summary>
    public long? SyncCount { get; init; }

    /// <summary>What the sync counts, plural ("messages", "files", "repositories").</summary>
    public string? SyncNoun { get; init; }

    /// <summary>Extra search keywords matched by the filter field.</summary>
    public IReadOnlyList<string>? Keywords { get; init; }
}

/// <summary>What a finished connect reports back: the account, granted scopes, and how many items the first sync read.</summary>
public sealed record ConnectorConnectResult
{
    /// <summary>The account or workspace that granted access.</summary>
    public string? Account { get; init; }

    /// <summary>The granted scopes in plain language; the app's own list when null.</summary>
    public IReadOnlyList<string>? Scopes { get; init; }

    /// <summary>How many items the first sync read.</summary>
    public long? Synced { get; init; }
}

/// <summary>
/// Passed to a <see cref="ConnectorSetupConnectHandler"/>: a <see cref="CancellationToken"/> that cancels on Cancel or unmount,
/// plus progress callbacks (<see cref="ReportAuthorizing"/> and <see cref="ReportSyncing"/>) that may be called from any thread.
/// </summary>
public sealed class ConnectorConnectContext
{
    private readonly Action<ConnectorPhase, long?, long?> _report;

    internal ConnectorConnectContext(CancellationToken cancellationToken, Action<ConnectorPhase, long?, long?> report)
    {
        CancellationToken = cancellationToken;
        _report = report;
    }

    /// <summary>Cancelled on Cancel or when the card is unmounted; pass it to your OAuth and sync calls.</summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>The sign-in page is open and waits for the person to approve.</summary>
    public void ReportAuthorizing()
    {
        if (!CancellationToken.IsCancellationRequested)
        {
            _report(ConnectorPhase.Authorizing, null, null);
        }
    }

    /// <summary>Access was granted and the first sync runs: <paramref name="synced"/> items so far, of <paramref name="total"/> when known.</summary>
    public void ReportSyncing(long synced, long? total = null)
    {
        if (!CancellationToken.IsCancellationRequested)
        {
            _report(ConnectorPhase.Syncing, Math.Max(0, synced), total);
        }
    }
}

/// <summary>
/// Runs your OAuth flow for <paramref name="app"/>: report steps through <paramref name="context"/>,
/// throw an exception with a short human message ("Needs admin approval") to show it with Retry, and return the result to finish.
/// </summary>
public delegate Task<ConnectorConnectResult?> ConnectorSetupConnectHandler(ConnectorApp app, ConnectorConnectContext context);

/// <summary>Revokes the assistant's access to <paramref name="app"/> after the person confirms.</summary>
public delegate Task ConnectorSetupDisconnectHandler(ConnectorApp app, CancellationToken cancellationToken);

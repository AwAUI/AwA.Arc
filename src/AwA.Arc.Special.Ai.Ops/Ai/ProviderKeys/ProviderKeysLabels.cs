using System;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="ProviderKeys"/> shows or says, in English by default. Replace the whole object to localize or
/// reword; words that name a provider, a prefix, a time or an error are format functions.
/// </summary>
public sealed class ProviderKeysLabels
{
    /// <summary>The English defaults.</summary>
    public static ProviderKeysLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ProviderKeysLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ProviderKeysLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ProviderKeysLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new ProviderKeysLabels
        {
            Connected = ArcLocalization.Text(localization, "arc.ProviderKeys.Connected", d.Connected),
            Invalid = ArcLocalization.Text(localization, "arc.ProviderKeys.Invalid", d.Invalid),
            NotSet = ArcLocalization.Text(localization, "arc.ProviderKeys.NotSet", d.NotSet),
            Testing = ArcLocalization.Text(localization, "arc.ProviderKeys.Testing", d.Testing),
            NoKey = ArcLocalization.Text(localization, "arc.ProviderKeys.NoKey", d.NoKey),
            KeyRemoved = ArcLocalization.Text(localization, "arc.ProviderKeys.KeyRemoved", d.KeyRemoved),
            NeverUsed = ArcLocalization.Text(localization, "arc.ProviderKeys.NeverUsed", d.NeverUsed),
            LastUsed = age => ArcLocalization.Text(
                localization, "arc.ProviderKeys.LastUsed", "Used {0}", LocalizedAgo(localization, age)),
            Rejected = ArcLocalization.Text(localization, "arc.ProviderKeys.Rejected", d.Rejected),
            AddKey = ArcLocalization.Text(localization, "arc.ProviderKeys.AddKey", d.AddKey),
            Undo = ArcLocalization.Text(localization, "arc.ProviderKeys.Undo", d.Undo),
            Cancel = ArcLocalization.Text(localization, "arc.ProviderKeys.Cancel", d.Cancel),
            Save = ArcLocalization.Text(localization, "arc.ProviderKeys.Save", d.Save),
            InputLabel = provider => ArcLocalization.Text(
                localization, "arc.ProviderKeys.InputLabel", "{0} API key", provider),
            FormHint = (provider, prefix) => prefix.Length > 0
                ? ArcLocalization.Text(
                    localization, "arc.ProviderKeys.FormHintWithPrefix",
                    "Paste a {0} key. It starts with {1}", provider, prefix)
                : ArcLocalization.Text(
                    localization, "arc.ProviderKeys.FormHint", "Paste a {0} key.", provider),
            WrongPrefix = (provider, prefix) => ArcLocalization.Text(
                localization, "arc.ProviderKeys.WrongPrefix", "{0} keys start with {1}", provider, prefix),
            BadCharacters = ArcLocalization.Text(localization, "arc.ProviderKeys.BadCharacters", d.BadCharacters),
            TooShort = ArcLocalization.Text(localization, "arc.ProviderKeys.TooShort", d.TooShort),
            LooksRight = ArcLocalization.Text(localization, "arc.ProviderKeys.LooksRight", d.LooksRight),
            TestingConnection = ArcLocalization.Text(localization, "arc.ProviderKeys.TestingConnection", d.TestingConnection),
            ConnectedDetail = detail => string.IsNullOrEmpty(detail)
                ? ArcLocalization.Text(localization, "arc.ProviderKeys.Connected", d.Connected)
                : ArcLocalization.Text(localization, "arc.ProviderKeys.ConnectedDetail", "Connected · {0}", detail),
            RejectedDetail = error => ArcLocalization.Text(
                localization, "arc.ProviderKeys.RejectedDetail", "Rejected: {0}", error),
            UnknownError = ArcLocalization.Text(localization, "arc.ProviderKeys.UnknownError", d.UnknownError),
            NoKeyTest = ArcLocalization.Text(localization, "arc.ProviderKeys.NoKeyTest", d.NoKeyTest),
            RevealName = provider => ArcLocalization.Text(
                localization, "arc.ProviderKeys.RevealName", "Reveal the {0} key", provider),
            CopyName = provider => ArcLocalization.Text(
                localization, "arc.ProviderKeys.CopyName", "Copy the {0} key", provider),
            RotateName = provider => ArcLocalization.Text(
                localization, "arc.ProviderKeys.RotateName", "Rotate the {0} key", provider),
            RemoveName = provider => ArcLocalization.Text(
                localization, "arc.ProviderKeys.RemoveName", "Remove the {0} key", provider),
            AddName = provider => ArcLocalization.Text(
                localization, "arc.ProviderKeys.AddName", "Add a {0} key", provider),
            UndoName = provider => ArcLocalization.Text(
                localization, "arc.ProviderKeys.UndoName", "Undo removing the {0} key", provider),
            RetestName = (provider, status, error) => string.IsNullOrEmpty(error)
                ? ArcLocalization.Text(
                    localization, "arc.ProviderKeys.RetestName", "{0} key: {1}. Test again", provider, status)
                : ArcLocalization.Text(
                    localization, "arc.ProviderKeys.RetestNameWithError", "{0} key: {1}, {2}. Test again",
                    provider, status, error),
            ValueHidden = ArcLocalization.Text(localization, "arc.ProviderKeys.ValueHidden", d.ValueHidden),
            RevealedAnnouncement = (provider, seconds) => ArcLocalization.Text(
                localization, "arc.ProviderKeys.RevealedAnnouncement",
                "{0} key shown for {1} seconds", provider, seconds),
            HiddenAnnouncement = provider => ArcLocalization.Text(
                localization, "arc.ProviderKeys.HiddenAnnouncement", "{0} key hidden", provider),
            CopiedAnnouncement = provider => ArcLocalization.Text(
                localization, "arc.ProviderKeys.CopiedAnnouncement", "{0} key copied", provider),
            PassedAnnouncement = provider => ArcLocalization.Text(
                localization, "arc.ProviderKeys.PassedAnnouncement", "{0} key connected", provider),
            FailedAnnouncement = (provider, error) => ArcLocalization.Text(
                localization, "arc.ProviderKeys.FailedAnnouncement", "{0} key rejected: {1}", provider, error),
            SavedAnnouncement = (provider, mode) => mode == ProviderKeySaveMode.Add
                ? ArcLocalization.Text(
                    localization, "arc.ProviderKeys.SavedAnnouncementAdd",
                    "{0} key added and connected", provider)
                : ArcLocalization.Text(
                    localization, "arc.ProviderKeys.SavedAnnouncementRotate",
                    "{0} key rotated and connected", provider),
            RemovedAnnouncement = (provider, seconds) => ArcLocalization.Text(
                localization, "arc.ProviderKeys.RemovedAnnouncement",
                "{0} key removed. Undo is available for {1} seconds", provider, seconds),
            RestoredAnnouncement = provider => ArcLocalization.Text(
                localization, "arc.ProviderKeys.RestoredAnnouncement", "{0} key restored", provider),
            Simulated = ArcLocalization.Text(localization, "arc.ProviderKeys.Simulated", d.Simulated),
        };
    }

    private static string LocalizedAgo(LocalizationManager localization, TimeSpan age)
    {
        if (age < TimeSpan.FromMinutes(1))
        {
            return ArcLocalization.Text(localization, "arc.ProviderKeys.AgoJustNow", "just now");
        }
        if (age < TimeSpan.FromHours(1))
        {
            return ArcLocalization.Text(
                localization, "arc.ProviderKeys.AgoMinutes", "{0} min ago", (int)age.TotalMinutes);
        }
        if (age < TimeSpan.FromDays(1))
        {
            return ArcLocalization.Text(
                localization, "arc.ProviderKeys.AgoHours", "{0} h ago", (int)age.TotalHours);
        }
        int days = (int)age.TotalDays;
        return days == 1
            ? ArcLocalization.Text(localization, "arc.ProviderKeys.AgoYesterday", "yesterday")
            : ArcLocalization.Text(localization, "arc.ProviderKeys.AgoDays", "{0} days ago", days);
    }

    /// <summary>The status of a key that passed its last test.</summary>
    public string Connected { get; init; } = "Connected";

    /// <summary>The status of a key the provider rejected.</summary>
    public string Invalid { get; init; } = "Invalid";

    /// <summary>The status of a row without a key.</summary>
    public string NotSet { get; init; } = "Not set";

    /// <summary>The status while a stored key is tested again.</summary>
    public string Testing { get; init; } = "Testing";

    /// <summary>The key line of a row without a key.</summary>
    public string NoKey { get; init; } = "No key added";

    /// <summary>The key line after a removal, while Undo is on screen.</summary>
    public string KeyRemoved { get; init; } = "Key removed";

    /// <summary>The last-used line of a key that has never been used.</summary>
    public string NeverUsed { get; init; } = "Never used";

    /// <summary>The last-used line, from how long ago the key was used: "Used just now", "Used 5 min ago".</summary>
    public Func<TimeSpan, string> LastUsed { get; init; } = static age => "Used " + Ago(age);

    /// <summary>The last-used line of an invalid key without an error of its own.</summary>
    public string Rejected { get; init; } = "Rejected";

    /// <summary>The Add key button of an empty row.</summary>
    public string AddKey { get; init; } = "Add key";

    /// <summary>The Undo button after a removal.</summary>
    public string Undo { get; init; } = "Undo";

    /// <summary>The form's Cancel button.</summary>
    public string Cancel { get; init; } = "Cancel";

    /// <summary>The form's Save button.</summary>
    public string Save { get; init; } = "Save";

    /// <summary>The form's input label, from the provider's name: "{provider} API key".</summary>
    public Func<string, string> InputLabel { get; init; } = static provider => provider + " API key";

    /// <summary>The helper line before anything is typed, from the provider's name and prefix.</summary>
    public Func<string, string, string> FormHint { get; init; } = static (provider, prefix) =>
        prefix.Length > 0 ? $"Paste a {provider} key. It starts with {prefix}" : $"Paste a {provider} key.";

    /// <summary>The format error of a key with the wrong start, from the provider's name and prefix.</summary>
    public Func<string, string, string> WrongPrefix { get; init; } = static (provider, prefix) => $"{provider} keys start with {prefix}";

    /// <summary>The format error of a key with characters keys never have.</summary>
    public string BadCharacters { get; init; } = "Keys only use letters, numbers, dashes and underscores.";

    /// <summary>The format error of a key that is too short.</summary>
    public string TooShort { get; init; } = "This key looks too short.";

    /// <summary>The helper line of a key whose format looks right.</summary>
    public string LooksRight { get; init; } = "Looks right. Save tests the connection.";

    /// <summary>The helper line while a pasted key is tested.</summary>
    public string TestingConnection { get; init; } = "Testing connection…";

    /// <summary>The helper line once a pasted key passed, with the test's note when it gave one.</summary>
    public Func<string?, string> ConnectedDetail { get; init; } = static detail =>
        string.IsNullOrEmpty(detail) ? "Connected" : "Connected · " + detail;

    /// <summary>The helper line of a rejected key, from the error.</summary>
    public Func<string, string> RejectedDetail { get; init; } = static error => "Rejected: " + error;

    /// <summary>The error used when a test fails without saying why.</summary>
    public string UnknownError { get; init; } = "The provider did not accept this key";

    /// <summary>The reason a test fails when the card has neither a key test nor a simulation.</summary>
    public string NoKeyTest { get; init; } = "No key test is set up";

    /// <summary>The name of the reveal toggle, from the provider's name.</summary>
    public Func<string, string> RevealName { get; init; } = static provider => $"Reveal the {provider} key";

    /// <summary>The name of the copy button, from the provider's name.</summary>
    public Func<string, string> CopyName { get; init; } = static provider => $"Copy the {provider} key";

    /// <summary>The name of the rotate button, from the provider's name.</summary>
    public Func<string, string> RotateName { get; init; } = static provider => $"Rotate the {provider} key";

    /// <summary>The name of the remove button, from the provider's name.</summary>
    public Func<string, string> RemoveName { get; init; } = static provider => $"Remove the {provider} key";

    /// <summary>The name of the Add key button, from the provider's name.</summary>
    public Func<string, string> AddName { get; init; } = static provider => $"Add a {provider} key";

    /// <summary>The name of the Undo button, from the provider's name.</summary>
    public Func<string, string> UndoName { get; init; } = static provider => $"Undo removing the {provider} key";

    /// <summary>The name of the status button, from the provider's name, the status and the rejection reason (or null).</summary>
    public Func<string, string, string?, string> RetestName { get; init; } = static (provider, status, error) =>
        string.IsNullOrEmpty(error)
            ? $"{provider} key: {status}. Test again"
            : $"{provider} key: {status}, {error}. Test again";

    /// <summary>Why reveal and copy are off when only the last four characters are known.</summary>
    public string ValueHidden { get; init; } = "Only the last four characters are stored here";

    /// <summary>Announced when a key is revealed, from the provider's name and the seconds it stays.</summary>
    public Func<string, int, string> RevealedAnnouncement { get; init; } = static (provider, seconds) =>
        $"{provider} key shown for {seconds} seconds";

    /// <summary>Announced when a revealed key is masked again.</summary>
    public Func<string, string> HiddenAnnouncement { get; init; } = static provider => $"{provider} key hidden";

    /// <summary>Announced when a key was copied.</summary>
    public Func<string, string> CopiedAnnouncement { get; init; } = static provider => $"{provider} key copied";

    /// <summary>Announced when a key passed its test.</summary>
    public Func<string, string> PassedAnnouncement { get; init; } = static provider => $"{provider} key connected";

    /// <summary>Announced when a key was rejected, from the provider's name and the error.</summary>
    public Func<string, string, string> FailedAnnouncement { get; init; } = static (provider, error) => $"{provider} key rejected: {error}";

    /// <summary>Announced when a new key was saved.</summary>
    public Func<string, ProviderKeySaveMode, string> SavedAnnouncement { get; init; } = static (provider, mode) =>
        mode == ProviderKeySaveMode.Add ? $"{provider} key added and connected" : $"{provider} key rotated and connected";

    /// <summary>Announced when a key was removed, from the provider's name and the seconds Undo stays.</summary>
    public Func<string, int, string> RemovedAnnouncement { get; init; } = static (provider, seconds) =>
        $"{provider} key removed. Undo is available for {seconds} seconds";

    /// <summary>Announced when Undo put a key back.</summary>
    public Func<string, string> RestoredAnnouncement { get; init; } = static provider => $"{provider} key restored";

    /// <summary>Added to test announcements when no <see cref="ProviderKeys.TestKey"/> is set.</summary>
    public string Simulated { get; init; } = "Simulated, nothing was sent.";

    /// <summary>"just now", "5 min ago", "3 h ago", "2 days ago".</summary>
    public static string Ago(TimeSpan age)
    {
        if (age < TimeSpan.FromMinutes(1))
        {
            return "just now";
        }
        if (age < TimeSpan.FromHours(1))
        {
            return FormattableString.Invariant($"{(int)age.TotalMinutes} min ago");
        }
        if (age < TimeSpan.FromDays(1))
        {
            return FormattableString.Invariant($"{(int)age.TotalHours} h ago");
        }
        int days = (int)age.TotalDays;
        return days == 1 ? "yesterday" : FormattableString.Invariant($"{days} days ago");
    }
}

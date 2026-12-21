using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="DesignToCode"/> shows or announces, in English by default
/// (1:1 port of official <c>TKCode.Arc.DesignToCodeLabels</c>). Replace the whole object to localize
/// or reword; sentences with values are format functions so the word order can change.
/// </summary>
public sealed class DesignToCodeLabels
{
    /// <summary>The English defaults.</summary>
    public static DesignToCodeLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static DesignToCodeLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static DesignToCodeLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static DesignToCodeLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new DesignToCodeLabels
        {
            Title = ArcLocalization.Text(localization, "arc.DesignToCode.Title", d.Title),
            Design = ArcLocalization.Text(localization, "arc.DesignToCode.Design", d.Design),
            Output = ArcLocalization.Text(localization, "arc.DesignToCode.Output", d.Output),
            Sample = ArcLocalization.Text(localization, "arc.DesignToCode.Sample", d.Sample),
            DesignFile = ArcLocalization.Text(localization, "arc.DesignToCode.DesignFile", d.DesignFile),
            DropTitle = ArcLocalization.Text(localization, "arc.DesignToCode.DropTitle", d.DropTitle),
            DropHint = (types, size) => ArcLocalization.Text(localization, "arc.DesignToCode.DropHint", "{0}, up to {1}", types, size),
            ChooseFile = ArcLocalization.Text(localization, "arc.DesignToCode.ChooseFile", d.ChooseFile),
            UseSample = ArcLocalization.Text(localization, "arc.DesignToCode.UseSample", d.UseSample),
            DropCover = ArcLocalization.Text(localization, "arc.DesignToCode.DropCover", d.DropCover),
            Remove = ArcLocalization.Text(localization, "arc.DesignToCode.Remove", d.Remove),
            Import = ArcLocalization.Text(localization, "arc.DesignToCode.Import", d.Import),
            Generate = ArcLocalization.Text(localization, "arc.DesignToCode.Generate", d.Generate),
            Stop = ArcLocalization.Text(localization, "arc.DesignToCode.Stop", d.Stop),
            Regenerate = ArcLocalization.Text(localization, "arc.DesignToCode.Regenerate", d.Regenerate),
            TryAgain = ArcLocalization.Text(localization, "arc.DesignToCode.TryAgain", d.TryAgain),
            Code = ArcLocalization.Text(localization, "arc.DesignToCode.Code", d.Code),
            Preview = ArcLocalization.Text(localization, "arc.DesignToCode.Preview", d.Preview),
            ViewToggle = ArcLocalization.Text(localization, "arc.DesignToCode.ViewToggle", d.ViewToggle),
            Copy = file => string.IsNullOrEmpty(file)
                ? ArcLocalization.Text(localization, "arc.DesignToCode.CopyEmpty", "Copy code")
                : ArcLocalization.Text(localization, "arc.DesignToCode.CopyFile", "Copy {0}", file),
            CodeArea = file => string.IsNullOrEmpty(file)
                ? ArcLocalization.Text(localization, "arc.DesignToCode.CodeAreaEmpty", "Generated code")
                : ArcLocalization.Text(localization, "arc.DesignToCode.CodeAreaFile", "Generated code, {0}", file),
            Busy = ArcLocalization.Text(localization, "arc.DesignToCode.Busy", d.Busy),
            Screenshot = name => ArcLocalization.Text(localization, "arc.DesignToCode.Screenshot", "Design: {0}", name),
            RegionTag = label => ArcLocalization.Text(localization, "arc.DesignToCode.RegionTag", "{0}: show its code", label),
            StatusEmpty = ArcLocalization.Text(localization, "arc.DesignToCode.StatusEmpty", d.StatusEmpty),
            StatusReady = ArcLocalization.Text(localization, "arc.DesignToCode.StatusReady", d.StatusReady),
            StatusAnalyzing = ArcLocalization.Text(localization, "arc.DesignToCode.StatusAnalyzing", d.StatusAnalyzing),
            StatusWriting = ArcLocalization.Text(localization, "arc.DesignToCode.StatusWriting", d.StatusWriting),
            StatusDone = ArcLocalization.Text(localization, "arc.DesignToCode.StatusDone", d.StatusDone),
            StatusStopped = ArcLocalization.Text(localization, "arc.DesignToCode.StatusStopped", d.StatusStopped),
            Regions = count => count == 1
                ? ArcLocalization.Text(localization, "arc.DesignToCode.RegionsOne", "1 region")
                : ArcLocalization.Text(localization, "arc.DesignToCode.RegionsMany", "{0} regions", count.ToString(CultureInfo.InvariantCulture)),
            DoneMeta = (lines, time) =>
            {
                string seconds = time.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture);
                return lines == 1
                    ? ArcLocalization.Text(localization, "arc.DesignToCode.DoneMetaOne", "{0} line in {1}s", lines.ToString(CultureInfo.InvariantCulture), seconds)
                    : ArcLocalization.Text(localization, "arc.DesignToCode.DoneMetaMany", "{0} lines in {1}s", lines.ToString(CultureInfo.InvariantCulture), seconds);
            },
            StoppedMeta = ArcLocalization.Text(localization, "arc.DesignToCode.StoppedMeta", d.StoppedMeta),
            PlaceholderEmpty = ArcLocalization.Text(localization, "arc.DesignToCode.PlaceholderEmpty", d.PlaceholderEmpty),
            PlaceholderReady = file => ArcLocalization.Text(localization, "arc.DesignToCode.PlaceholderReady", "Generate to write {0} from this design.", file),
            PlaceholderAnalyzing = ArcLocalization.Text(localization, "arc.DesignToCode.PlaceholderAnalyzing", d.PlaceholderAnalyzing),
            PreviewPending = ArcLocalization.Text(localization, "arc.DesignToCode.PreviewPending", d.PreviewPending),
            PreviewUnavailable = ArcLocalization.Text(localization, "arc.DesignToCode.PreviewUnavailable", d.PreviewUnavailable),
            WrongType = types => ArcLocalization.Text(localization, "arc.DesignToCode.WrongType", "That file type isn't supported. Choose a {0} image.", types),
            TooLarge = size => ArcLocalization.Text(localization, "arc.DesignToCode.TooLarge", "That file is over {0}. Choose a smaller image.", size),
            Unreadable = ArcLocalization.Text(localization, "arc.DesignToCode.Unreadable", d.Unreadable),
            Failed = reason => string.IsNullOrWhiteSpace(reason)
                ? ArcLocalization.Text(localization, "arc.DesignToCode.FailedEmpty", "Generation failed. Try again.")
                : ArcLocalization.Text(localization, "arc.DesignToCode.Failed", "Generation failed: {0}. Try again.", reason.TrimEnd('.')),
            ImportFailed = reason => string.IsNullOrWhiteSpace(reason)
                ? ArcLocalization.Text(localization, "arc.DesignToCode.ImportFailedEmpty", "The design file couldn't be imported. Try again.")
                : ArcLocalization.Text(localization, "arc.DesignToCode.ImportFailed", "Import failed: {0}. Try again.", reason.TrimEnd('.')),
            AnnounceAnalyzing = ArcLocalization.Text(localization, "arc.DesignToCode.AnnounceAnalyzing", d.AnnounceAnalyzing),
            AnnounceRegions = labels => labels.Count == 0
                ? ArcLocalization.Text(localization, "arc.DesignToCode.AnnounceRegionsEmpty", "Writing code.")
                : labels.Count == 1
                    ? ArcLocalization.Text(localization, "arc.DesignToCode.AnnounceRegionsOne", "Found 1 region: {0}. Writing code.", labels[0])
                    : ArcLocalization.Text(localization, "arc.DesignToCode.AnnounceRegionsMany", "Found {0} regions: {1}. Writing code.", labels.Count.ToString(CultureInfo.InvariantCulture), string.Join(", ", labels)),
            AnnounceDone = (lines, time) =>
            {
                string seconds = time.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture);
                return lines == 1
                    ? ArcLocalization.Text(localization, "arc.DesignToCode.AnnounceDoneOne", "Done. {0} line in {1} seconds.", lines.ToString(CultureInfo.InvariantCulture), seconds)
                    : ArcLocalization.Text(localization, "arc.DesignToCode.AnnounceDoneMany", "Done. {0} lines in {1} seconds.", lines.ToString(CultureInfo.InvariantCulture), seconds);
            },
            AnnounceStopped = ArcLocalization.Text(localization, "arc.DesignToCode.AnnounceStopped", d.AnnounceStopped),
            AnnounceSource = name => ArcLocalization.Text(localization, "arc.DesignToCode.AnnounceSource", "{0} added.", name),
            SimulationNote = ArcLocalization.Text(localization, "arc.DesignToCode.SimulationNote", d.SimulationNote),
            Copied = ArcLocalization.Text(localization, "arc.DesignToCode.Copied", d.Copied),
        };
    }

    /// <summary>The card's accessible name.</summary>
    public string Title { get; init; } = "Design to code";

    /// <summary>The design side's heading and group name.</summary>
    public string Design { get; init; } = "Design";

    /// <summary>The output side's group name.</summary>
    public string Output { get; init; } = "Output";

    /// <summary>The tag after the sample design's name.</summary>
    public string Sample { get; init; } = "Sample";

    /// <summary>The tag after an imported frame's name.</summary>
    public string DesignFile { get; init; } = "Design file";

    /// <summary>The drop zone's heading.</summary>
    public string DropTitle { get; init; } = "Drop a UI screenshot";

    /// <summary>The drop zone's hint, from the accepted types ("PNG, JPEG or WebP") and the size limit ("10 MB").</summary>
    public Func<string, string, string> DropHint { get; init; } = static (types, size) => types + ", up to " + size;

    /// <summary>The drop zone's file picker button.</summary>
    public string ChooseFile { get; init; } = "Choose file";

    /// <summary>The drop zone's sample button.</summary>
    public string UseSample { get; init; } = "Use sample";

    /// <summary>The cover shown while a file is dragged over the design side.</summary>
    public string DropCover { get; init; } = "Drop to use this design";

    /// <summary>The name of the button that removes the design.</summary>
    public string Remove { get; init; } = "Remove design";

    /// <summary>The footer's import button (also its accessible name when it shows only its icon).</summary>
    public string Import { get; init; } = "Import design file";

    /// <summary>The main action before a run.</summary>
    public string Generate { get; init; } = "Generate code";

    /// <summary>The main action while a run analyzes or writes.</summary>
    public string Stop { get; init; } = "Stop";

    /// <summary>The main action after a finished or stopped run.</summary>
    public string Regenerate { get; init; } = "Regenerate";

    /// <summary>The main action after a failed run.</summary>
    public string TryAgain { get; init; } = "Try again";

    /// <summary>The Code segment of the view toggle.</summary>
    public string Code { get; init; } = "Code";

    /// <summary>The Preview segment of the view toggle.</summary>
    public string Preview { get; init; } = "Preview";

    /// <summary>The view toggle's accessible name.</summary>
    public string ViewToggle { get; init; } = "Show code or preview";

    /// <summary>The copy button's accessible name, from the file name.</summary>
    public Func<string, string> Copy { get; init; } = static file => string.IsNullOrEmpty(file) ? "Copy code" : "Copy " + file;

    /// <summary>The code area's accessible name, from the file name.</summary>
    public Func<string, string> CodeArea { get; init; } = static file => string.IsNullOrEmpty(file) ? "Generated code" : "Generated code, " + file;

    /// <summary>The code area's status while code streams in (its busy state).</summary>
    public string Busy { get; init; } = "Writing";

    /// <summary>The screenshot's accessible name, from the design's name.</summary>
    public Func<string, string> Screenshot { get; init; } = static name => "Design: " + name;

    /// <summary>A region tag's accessible name, from the region's label ("Price: show its code").</summary>
    public Func<string, string> RegionTag { get; init; } = static label => label + ": show its code";

    /// <summary>The status with no design.</summary>
    public string StatusEmpty { get; init; } = "Add a design to start";

    /// <summary>The status with a design and no run yet.</summary>
    public string StatusReady { get; init; } = "Ready";

    /// <summary>The status while the design is analyzed.</summary>
    public string StatusAnalyzing { get; init; } = "Analyzing layout";

    /// <summary>The status while code is written.</summary>
    public string StatusWriting { get; init; } = "Writing";

    /// <summary>The status of a finished run.</summary>
    public string StatusDone { get; init; } = "Done";

    /// <summary>The status of a stopped run.</summary>
    public string StatusStopped { get; init; } = "Stopped";

    /// <summary>The meta text while analyzing or writing, from the regions found so far ("5 regions").</summary>
    public Func<int, string> Regions { get; init; } = static count => count == 1 ? "1 region" : count.ToString(CultureInfo.InvariantCulture) + " regions";

    /// <summary>The meta text of a finished run, from its lines and time ("52 lines in 3.4s").</summary>
    public Func<int, TimeSpan, string> DoneMeta { get; init; } = static (lines, time) =>
        Lines(lines) + " in " + time.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s";

    /// <summary>The meta text of a stopped run.</summary>
    public string StoppedMeta { get; init; } = "Partial code kept";

    /// <summary>The code side before a design is added.</summary>
    public string PlaceholderEmpty { get; init; } = "Code appears here once you add a design.";

    /// <summary>The code side with a design and no run yet, from the file name.</summary>
    public Func<string, string> PlaceholderReady { get; init; } = static file => "Generate to write " + file + " from this design.";

    /// <summary>The code side while the design is analyzed and no code has arrived.</summary>
    public string PlaceholderAnalyzing { get; init; } = "Finding the layout regions…";

    /// <summary>The preview side before the code is finished.</summary>
    public string PreviewPending { get; init; } = "The preview opens once the code is written.";

    /// <summary>The preview side when there is code but nothing renders it.</summary>
    public string PreviewUnavailable { get; init; } = "No preview for this design yet.";

    /// <summary>The error for a file of another type, from the accepted types ("PNG, JPEG or WebP").</summary>
    public Func<string, string> WrongType { get; init; } = static types => "That file type isn't supported. Choose a " + types + " image.";

    /// <summary>The error for a file over the limit, from the limit ("10 MB").</summary>
    public Func<string, string> TooLarge { get; init; } = static size => "That file is over " + size + ". Choose a smaller image.";

    /// <summary>The error for a file that cannot be read.</summary>
    public string Unreadable { get; init; } = "That image couldn't be opened. Try another file.";

    /// <summary>The error of a failed run, from the reason ("Generation failed: timeout. Try again.").</summary>
    public Func<string, string> Failed { get; init; } = static reason =>
        string.IsNullOrWhiteSpace(reason) ? "Generation failed. Try again." : "Generation failed: " + reason.TrimEnd('.') + ". Try again.";

    /// <summary>The error of a design file import that failed, from the reason.</summary>
    public Func<string, string> ImportFailed { get; init; } = static reason =>
        string.IsNullOrWhiteSpace(reason) ? "The design file couldn't be imported. Try again." : "Import failed: " + reason.TrimEnd('.') + ". Try again.";

    /// <summary>Announced when a run starts.</summary>
    public string AnnounceAnalyzing { get; init; } = "Analyzing the design.";

    /// <summary>Announced when writing starts, from the labels of the regions found.</summary>
    public Func<IReadOnlyList<string>, string> AnnounceRegions { get; init; } = static labels => labels.Count == 0
        ? "Writing code."
        : "Found " + labels.Count.ToString(CultureInfo.InvariantCulture) + (labels.Count == 1 ? " region: " : " regions: ")
          + string.Join(", ", labels) + ". Writing code.";

    /// <summary>Announced when a run finishes, from its lines and time.</summary>
    public Func<int, TimeSpan, string> AnnounceDone { get; init; } = static (lines, time) =>
        "Done. " + Lines(lines) + " in " + time.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " seconds.";

    /// <summary>Announced when a run is stopped.</summary>
    public string AnnounceStopped { get; init; } = "Stopped. The partial code is kept.";

    /// <summary>Announced when a design is added, from its name.</summary>
    public Func<string, string> AnnounceSource { get; init; } = static name => name + " added.";

    /// <summary>Added to announcements of a simulated run or import.</summary>
    public string SimulationNote { get; init; } = "This is a sample: nothing was uploaded or opened.";

    /// <summary>Announced when code is copied.</summary>
    public string Copied { get; init; } = "Copied";

    private static string Lines(int lines) =>
        lines == 1 ? "1 line" : lines.ToString(CultureInfo.InvariantCulture) + " lines";
}

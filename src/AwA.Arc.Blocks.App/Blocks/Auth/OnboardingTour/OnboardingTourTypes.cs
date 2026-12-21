using System.Collections.Generic;

namespace AwA.Arc.Blocks;

/// <summary>
/// A single guided step inside <see cref="OnboardingTour"/> targeting a real <c>data-tour</c> element.
/// </summary>
public sealed record TourStep(
    string Id,
    string Title,
    string Body,
    string Target,
    bool Done = false);

/// <summary>Built-in default steps and sample workspace records for <see cref="OnboardingTour"/>.</summary>
internal static class OnboardingTourDefaults
{
    public static readonly IReadOnlyList<TourStep> Steps =
    [
        new(
            Id: "create",
            Title: "Create your first project",
            Body: "Spin up a workspace for your team's specs, previews, and environments in one place.",
            Target: "create"),
        new(
            Id: "invite",
            Title: "Invite your teammates",
            Body: "Bring collaborators in to review diffs, assign owners, and ship updates together.",
            Target: "invite"),
        new(
            Id: "connect",
            Title: "Connect a repository",
            Body: "Link Git so pull requests automatically publish live previews and status checks.",
            Target: "connect"),
        new(
            Id: "filter",
            Title: "Filter active work",
            Body: "Slice the project list by release stage so you only focus on items needing review.",
            Target: "filter"),
    ];

    public sealed record SampleProject(
        string Id,
        string Name,
        string Repo,
        string Owner,
        string Status,
        string Updated,
        BlockStatusTone Tone);

    public static List<SampleProject> CreateInitialProjects() =>
    [
        new("p-1", "Arc Design System", "acme/arc-ui", "Maya Lin", "Active", "2m ago", BlockStatusTone.Accent),
        new("p-2", "Checkout Edge API", "acme/edge-pay", "Devon Brooks", "Review", "18m ago", BlockStatusTone.Warning),
        new("p-3", "Customer Portal", "acme/portal-web", "Priya Nair", "Active", "1h ago", BlockStatusTone.Success),
        new("p-4", "Docs & Changelog", "acme/docs", "Liam Patel", "Review", "3h ago", BlockStatusTone.Neutral),
    ];

    public static string TargetHintFor(string target) => target switch
    {
        "create" => "Click New project above to complete this step.",
        "invite" => "Click Invite above to add a teammate.",
        "connect" => "Click Connect repo to link your workspace.",
        "filter" => "Click the Status filter to narrow the project list.",
        _ => "Perform the highlighted action to complete this step.",
    };
}

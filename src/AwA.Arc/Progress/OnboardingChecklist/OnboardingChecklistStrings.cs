namespace AwA.Arc;

/// <summary>
/// Fixed visible and spoken strings for <see cref="OnboardingChecklist"/> (1:1 port of
/// <c>TKCode.Arc/Progress/OnboardingChecklist/OnboardingChecklistStrings.cs</c>).
/// Assign a custom instance to localize labels; formats use <c>{0}</c>, <c>{1}</c>, and <c>{2}</c>.
/// </summary>
public sealed class OnboardingChecklistStrings
{
    /// <summary>Default English strings.</summary>
    public static readonly OnboardingChecklistStrings Default = new();

    /// <summary>Label of the button that shows a hidden checklist.</summary>
    public string Show { get; set; } = "Show";

    /// <summary>Label of the button that hides the checklist.</summary>
    public string Hide { get; set; } = "Hide";

    /// <summary>Accessible name of the show button.</summary>
    public string ShowChecklist { get; set; } = "Show checklist";

    /// <summary>Accessible name of the hide button.</summary>
    public string HideChecklist { get; set; } = "Hide checklist";

    /// <summary>Text after the rolling count under the title; {0} is total steps.</summary>
    public string CountFormat { get; set; } = "of {0} done";

    /// <summary>Text after the rolling count on the completed row.</summary>
    public string Completed { get; set; } = "completed";

    /// <summary>Accessible name of the progress ring.</summary>
    public string Progress { get; set; } = "Setup progress";

    /// <summary>Spoken value of the progress ring; {0} is steps done, {1} is total steps.</summary>
    public string ProgressFormat { get; set; } = "{0} of {1} steps done";

    /// <summary>Accessible name of the list of open steps.</summary>
    public string OpenSteps { get; set; } = "Steps to do";

    /// <summary>Accessible name of the list of completed steps.</summary>
    public string CompletedSteps { get; set; } = "Completed steps";

    /// <summary>Announced when a step is checked; {0} is title, {1} is done count, {2} is total.</summary>
    public string StepDoneFormat { get; set; } = "{0} done. {1} of {2} complete.";

    /// <summary>Announced when a step is unchecked; {0} is title, {1} is done count, {2} is total.</summary>
    public string StepUndoneFormat { get; set; } = "{0} marked as not done. {1} of {2} complete.";

    /// <summary>Announced when the last step is checked; {0} is total steps.</summary>
    public string AllDoneFormat { get; set; } = "All {0} steps done.";

    /// <summary>Shown when an async step action fails with an exception that has no message.</summary>
    public string ActionFailed { get; set; } = "That didn’t work. Try again.";
}

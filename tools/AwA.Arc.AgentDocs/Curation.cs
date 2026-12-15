using System.Collections.Generic;

namespace AwA.Arc.AgentDocs;

public sealed record CuratedAgentDoc(
    IReadOnlyList<string>? WhenToUse = null,
    IReadOnlyList<string>? WhenNotToUse = null,
    IReadOnlyList<string>? AiNotes = null,
    IReadOnlyList<string>? Keywords = null,
    IReadOnlyList<string>? Accessibility = null,
    IReadOnlyList<string>? Motion = null,
    IReadOnlyList<string>? Responsive = null,
    IReadOnlyList<string>? Performance = null);

/// <summary>
/// Hand-curated selection and agent-usage rules for high-traffic controls. The generator intentionally
/// keeps these rules separate from inferred API facts so generated prose never invents behavior.
/// </summary>
public static class Curation
{
    public static IReadOnlyDictionary<string, CuratedAgentDoc> Items { get; } = new Dictionary<string, CuratedAgentDoc>(System.StringComparer.Ordinal)
    {
        ["button"] = new(
            WhenToUse:
            [
                "Use for one clear action in a page, toolbar, form, card, or dialog.",
                "Use when a short async operation can be represented with IsLoading without moving feedback elsewhere.",
                "Use Variant to communicate hierarchy instead of inventing raw colors or custom button markup."
            ],
            WhenNotToUse:
            [
                "Use action-button when the button itself should complete through pending and success states.",
                "Use action-swap when the control toggles between lasting states such as Follow and Following.",
                "Use hold-to-confirm or confirm-morph for destructive actions that need deliberate confirmation.",
                "Use split-button when one primary action has closely related alternate commands."
            ],
            AiNotes:
            [
                "This is the default single-action control; do not compose AwAUI.UI.Button manually unless the Arc Button behavior is intentionally unwanted.",
                "Pass changing text through Children so the width morph and label transition remain intact.",
                "Prefer Variant and Size over ad-hoc Tailwind color, radius, or height utilities."
            ],
            Keywords: ["button", "action", "loading button", "primary action", "danger action", "awaui button"]),
        ["action-button"] = new(
            WhenToUse:
            [
                "Use for a single async commit such as Save, Publish, or Submit when pending and success feedback belongs on the button.",
                "Use when the button should reset itself after the success acknowledgement."
            ],
            WhenNotToUse:
            [
                "Use button with IsLoading for plain submits that do not need a success state.",
                "Use action-swap when the control remains in a persistent alternate state.",
                "Use hold-to-confirm when the operation is destructive."
            ],
            AiNotes: ["Return or wire the real asynchronous operation instead of faking success with a timer in production code."]),
        ["action-swap"] = new(
            WhenToUse: ["Use when one control cycles through related persistent states such as Follow/Following or Send/Sent."],
            WhenNotToUse: ["Use action-button for a one-shot commit, button for an unchanging label, and theme-switcher only for appearance switching."]),
        ["input"] = new(
            WhenToUse: ["Use for single-line text, email, password, search-like, or numeric text entry.", "Use inside Field or FormField when the input needs a visible label, hint, or validation message."],
            WhenNotToUse: ["Use textarea for multiline prose, search-box for submit-oriented search, number-input for numeric stepping, and token-text-editor for structured mention/token input."],
            AiNotes: ["Bind user input through Value plus OnInput or OnChange exactly as shown by the API table; do not invent HTML input event names."]),
        ["textarea"] = new(
            WhenToUse: ["Use for multiline free-form text such as descriptions, comments, and messages."],
            WhenNotToUse: ["Use input for one-line values, markdown for rendered Markdown, and rich-text-editor when formatting/editing rich document structure is required."]),
        ["select"] = new(
            WhenToUse: ["Use for choosing one option from a compact list.", "Use when the option set is too large or visually repetitive for radio cards."],
            WhenNotToUse: ["Use radio-group or radio-cards for a small set that benefits from always-visible choices, multi-select for multiple values, and combobox-style search controls when filtering is central."]),
        ["checkbox"] = new(
            WhenToUse: ["Use for an independent boolean choice or multi-select item."],
            WhenNotToUse: ["Use switch when the change applies immediately like a setting, and radio controls for mutually exclusive choices."]),
        ["switch"] = new(
            WhenToUse: ["Use for immediate on/off settings and feature toggles."],
            WhenNotToUse: ["Use checkbox for form values that are submitted later or for selecting multiple rows/items."]),
        ["radio-group"] = new(
            WhenToUse: ["Use for one choice among a small number of mutually exclusive options."],
            WhenNotToUse: ["Use select when space is scarce or the option list is long; use checkbox or multi-select for multiple selections."]),
        ["dialog"] = new(
            WhenToUse: ["Use for a focused modal task that must interrupt the current flow, such as confirmation or a short form."],
            WhenNotToUse: ["Use drawer for side-panel detail or navigation, bottom-sheet for mobile-first contextual actions, popover for non-modal anchored content, and toast for transient status."]),
        ["drawer"] = new(
            WhenToUse: ["Use for edge-docked detail, navigation, filters, or secondary workflows that benefit from more vertical space."],
            WhenNotToUse: ["Use dialog for a centered blocking decision and popover for lightweight non-modal anchored content."]),
        ["popover"] = new(
            WhenToUse: ["Use for lightweight anchored content or actions that should not block the underlying page."],
            WhenNotToUse: ["Use tooltip for a short non-interactive hint and dialog/drawer when focus must be trapped in a modal workflow."]),
        ["tooltip"] = new(
            WhenToUse: ["Use for a short label or clarification attached to a control."],
            WhenNotToUse: ["Do not place essential interactive controls inside a tooltip; use popover or hover-card instead."]),
        ["tabs"] = new(
            WhenToUse: ["Use to switch between a small number of peer panels within the same page or card."],
            WhenNotToUse: ["Use navigation components for moving between different pages, and accordion for independently expandable stacked sections."]),
        ["accordion"] = new(
            WhenToUse: ["Use for stacked sections that users can expand independently or as a single-open group."],
            WhenNotToUse: ["Use tabs when exactly one peer panel should be visible and expandable-card for one rich card detail region."]),
        ["toast"] = new(
            WhenToUse: ["Use for transient status feedback that does not require immediate action."],
            WhenNotToUse: ["Use alert for persistent contextual status, dialog for required acknowledgement, and undo-toast when a destructive action needs an undo affordance."]),
        ["card"] = new(
            WhenToUse: ["Use as a semantic grouped surface with optional header, content, and footer regions."],
            WhenNotToUse: ["Do not use a card merely to add a border; use Div with Arc surface tokens when no card semantics are needed."]),
        ["data-grid"] = new(
            WhenToUse: ["Use for dense interactive tabular data with filtering, sorting, column visibility, density, or bulk operations."],
            WhenNotToUse: ["Use table for straightforward static or lightly interactive rows, tree-table for hierarchical rows, and property-grid for editing object properties."]),
        ["line-chart"] = new(
            WhenToUse: ["Use for one or more continuous series over ordered x values, especially trends over time."],
            WhenNotToUse: ["Use bar-chart for discrete categorical comparison, sparkline for compact inline trends, realtime-stream for live rolling telemetry, and brush-chart when range selection is central."]),
        ["bar-chart"] = new(
            WhenToUse: ["Use for comparing discrete categories or periods."],
            WhenNotToUse: ["Use line-chart for continuous trend shape, split-bar for proportional composition, and data-grid when exact values matter more than visual comparison."]),
        ["markdown"] = new(
            WhenToUse: ["Use to render streaming or static Markdown with GFM, code highlighting, diagrams, and math support."],
            WhenNotToUse: ["Use rich-text-editor for editing rich documents and code-editor for editing source code."]),
        ["code-editor"] = new(
            WhenToUse: ["Use for full source-code editing with syntax highlighting, folding, minimap, multi-cursor, IME, snippets, and language-service integration."],
            WhenNotToUse: ["Use diff-editor for comparing versions, markdown for rendering Markdown, and simpler text inputs for plain text."]),
        ["mobile-shell"] = new(
            WhenToUse: ["Use the family when building touch-native mobile navigation, page structure, tab bars, toolbars, or drawers."],
            WhenNotToUse: ["Do not treat the family page as one component; choose the individual mobile-* component document for the control being composed."],
            AiNotes: ["The mobile family expands to mobile-page, mobile-navbar, mobile-tabbar, mobile-toolbar, mobile-navigation-stack, and mobile-side-drawer."]),
        ["mobile-button"] = new(
            WhenToUse: ["Use for touch-native mobile actions requiring 44px minimum targets and mobile haptic/press behavior."],
            WhenNotToUse: ["Use the desktop/core button for desktop-first layouts unless a mobile shell explicitly requires the mobile variant."]),
        ["server-rack"] = new(
            WhenToUse: ["Use for infrastructure or homelab-style operational status where a physical rack metaphor makes state scanning immediate."],
            WhenNotToUse: ["Do not use as a generic dashboard decoration; use metric-card, data-grid, or monitoring blocks when the physical metaphor adds no meaning."]),
        ["tool-call"] = new(
            WhenToUse: ["Use to present an agent tool invocation, arguments, output, approval state, and retry/expand affordances."],
            WhenNotToUse: ["Use chat-thread for conversational messages and code-block for static source output without tool invocation semantics."]),
    };
}

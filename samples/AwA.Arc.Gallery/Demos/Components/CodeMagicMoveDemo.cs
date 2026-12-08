using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

internal static class CodeMagicMoveDemoRegistration
{
#pragma warning disable CA2255 // Gallery sample assembly registers per-component demos via module initializer.
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-type",
            "CodeMagicMove",
            new SpecialDemoItem(
                "CodeMagicMove",
                "A code block that moves between versions of a snippet: unchanged words glide to their new place, removed ones lift away, and new code types in behind an accent caret.",
                static () => new CodeMagicMoveShowcase()));
    }
}

/// <summary>
/// Faithful 1:1 recreation of official ArcGallery <c>Demos/Type/CodeMagicMove/Preview.axaml</c>
/// (<c>theme-toggle.tsx</c> 4-step walkthrough) plus an interactive multi-language playground (C# / JSON / Speed).
/// </summary>
public sealed partial class CodeMagicMoveShowcase : Component
{
    private readonly State<string> _tab = new("preview");

    protected override Node Build()
    {
        string activeTab = _tab.Value;

        var tabs = new Div
        {
            Class = "flex flex-wrap items-center gap-1.5",
            Children =
            [
                BuildTab("preview", "Preview", activeTab == "preview"),
                BuildTab("languages", "C# & JSON", activeTab == "languages"),
            ],
        };
        tabs.Attributes["data-slot"] = "code-magic-move-demo-tabs";

        Node stage = activeTab == "languages"
            ? new CodeMagicMoveLanguagesView { Key = "cmm-languages" }
            : new CodeMagicMovePreviewView { Key = "cmm-preview" };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Children = [tabs, stage],
        };
    }

    private Node BuildTab(string id, string label, bool active)
    {
        var btn = new UIButton
        {
            Class = active
                ? "inline-flex h-7 items-center rounded-full bg-foreground px-3 text-xs font-medium text-background transition-colors cursor-pointer outline-none"
                : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => _tab.Value = id,
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = $"code-magic-move-demo-tab-{id}";
        return btn;
    }
}

/// <summary>
/// Faithful 1:1 recreation of official ArcGallery <c>CodeMagicMovePreviewDemo</c> (<c>Preview.axaml</c> +
/// <c>Preview.axaml.cs</c>): the four-step <c>theme-toggle.tsx</c> walkthrough that plays by itself, pauses on hover,
/// and supports step dots, arrow keys, and sideways drag scrubbing.
/// </summary>
public sealed partial class CodeMagicMovePreviewView : Component
{
    internal static readonly IReadOnlyList<CodeMagicMoveStep> ThemeToggleSteps =
    [
        CodeMagicMoveStep.From(
            "Start with a label",
            """
            export function ThemeToggle() {
              return <span>Light</span>;
            }
            """,
            "A label that always says light."),
        CodeMagicMoveStep.From(
            "Remember the mode",
            """
            import { useState } from "react";

            export function ThemeToggle() {
              const [mode, setMode] = useState("light");
              return <span>Light</span>;
            }
            """,
            "Import useState and keep the current mode."),
        CodeMagicMoveStep.From(
            "Flip it on click",
            """
            import { useState } from "react";

            export function ThemeToggle() {
              const [mode, setMode] = useState("light");
              const dark = mode === "dark";
              function flip() {
                setMode(dark ? "light" : "dark");
              }
              return (
                <button onClick={flip}>{mode}</button>
              );
            }
            """,
            "Turn the label into a button that swaps the mode."),
        CodeMagicMoveStep.From(
            "Say what it does",
            """
            import { useState } from "react";

            export function ThemeToggle() {
              const [mode, setMode] = useState("light");
              const dark = mode === "dark";
              function flip() {
                setMode(dark ? "light" : "dark");
              }
              return (
                <button
                  onClick={flip}
                  aria-pressed={dark}
                >
                  {dark ? "Dark" : "Light"}
                </button>
              );
            }
            """,
            "Mark the button pressed while dark mode is on."),
    ];

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex w-full flex-col items-center gap-3",
            Children =
            [
                new CodeMagicMove
                {
                    FileName = "theme-toggle.tsx",
                    Language = "tsx",
                    Label = "Building a theme toggle",
                    AutoPlay = true,
                    Steps = ThemeToggleSteps,
                    Class = "max-w-[680px]",
                },
                new UIText("Hover to pause autoplay. Use the step dots, arrow keys, or drag sideways across the code to scrub.")
                {
                    Class = "text-center text-xs text-muted",
                },
            ],
        };
    }
}

/// <summary>
/// Interactive multi-language playground demonstrating C# refactoring and JSON config evolution with live speed presets.
/// </summary>
public sealed partial class CodeMagicMoveLanguagesView : Component
{
    private static readonly IReadOnlyList<CodeMagicMoveStep> s_csharpSteps =
    [
        CodeMagicMoveStep.From(
            "Naive fetch",
            """
            public async Task<string> LoadAsync(string city)
            {
              var raw = await http.GetStringAsync(city);
              return raw;
            }
            """,
            "Direct call with no caching or cancellation."),
        CodeMagicMoveStep.From(
            "Add cache lookup",
            """
            public async Task<string> LoadAsync(string city, CancellationToken ct)
            {
              if (cache.TryGetValue(city, out var hit))
                return hit;
              var raw = await http.GetStringAsync(city, ct);
              cache[city] = raw;
              return raw;
            }
            """,
            "Fast-path memory cache with cooperative cancellation."),
        CodeMagicMoveStep.From(
            "Guard & telemetry",
            """
            public async Task<string> LoadAsync(string city, CancellationToken ct)
            {
              ArgumentException.ThrowIfNullOrWhiteSpace(city);
              if (cache.TryGetValue(city, out var hit))
                return hit;
              using var span = meter.StartFetch(city);
              var raw = await http.GetStringAsync(city, ct);
              cache[city] = raw;
              return raw;
            }
            """,
            "Production validation and tracing span."),
    ];

    private static readonly IReadOnlyList<CodeMagicMoveStep> s_jsonSteps =
    [
        CodeMagicMoveStep.From(
            "Minimal config",
            """
            {
              "compilerOptions": {
                "target": "ES2022",
                "module": "ESNext"
              }
            }
            """,
            "Baseline TypeScript compiler target."),
        CodeMagicMoveStep.From(
            "Enable strict checks",
            """
            {
              "compilerOptions": {
                "target": "ES2022",
                "module": "ESNext",
                "strict": true,
                "noUncheckedIndexedAccess": true
              }
            }
            """,
            "Catch nullability and index access bugs at compile time."),
        CodeMagicMoveStep.From(
            "Add JSX & path alias",
            """
            {
              "compilerOptions": {
                "target": "ES2022",
                "module": "ESNext",
                "jsx": "react-jsx",
                "strict": true,
                "noUncheckedIndexedAccess": true,
                "paths": {
                  "@/*": ["./src/*"]
                }
              }
            }
            """,
            "Modern JSX transform and clean root import alias."),
    ];

    private readonly State<string> _preset = new("csharp");
    private readonly State<double> _speed = new(1.0);

    protected override Node Build()
    {
        string preset = _preset.Value;
        double speed = _speed.Value;
        bool isJson = preset == "json";

        var controls = new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-2",
            Children =
            [
                BuildPill("C# Service", !isJson, () => _preset.Value = "csharp"),
                BuildPill("JSON Config", isJson, () => _preset.Value = "json"),
                new Span("|") { Class = "text-border-strong px-1 text-xs" },
                BuildPill("0.5×", Math.Abs(speed - 0.5) < 0.01, () => _speed.Value = 0.5),
                BuildPill("1×", Math.Abs(speed - 1.0) < 0.01, () => _speed.Value = 1.0),
                BuildPill("2×", Math.Abs(speed - 2.0) < 0.01, () => _speed.Value = 2.0),
            ],
        };

        return new Div
        {
            Class = "flex w-full flex-col items-center gap-4",
            Children =
            [
                controls,
                new CodeMagicMove
                {
                    Key = isJson ? "cmm-json" : "cmm-csharp",
                    FileName = isJson ? "tsconfig.json" : "WeatherService.cs",
                    Language = isJson ? "json" : "csharp",
                    Label = isJson ? "Hardening tsconfig.json" : "Refactoring WeatherService",
                    AutoPlay = true,
                    Speed = speed,
                    Steps = isJson ? s_jsonSteps : s_csharpSteps,
                    Class = "max-w-[680px]",
                },
            ],
        };
    }

    private static Node BuildPill(string label, bool active, Action onClick)
    {
        var btn = new UIButton
        {
            Class = active
                ? "inline-flex h-7 items-center rounded-full bg-accent px-3 text-xs font-medium text-accent-foreground transition-colors cursor-pointer outline-none"
                : "inline-flex h-7 items-center rounded-full border border-border-subtle bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none",
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }
}

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class OnboardingChecklistDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("onboarding-checklist", BuildSpec);
    }

    private static ComponentPageSpec BuildSpec()
    {
        var playgroundKnobs = new PlaygroundKnob[]
        {
            new("GroupCompleted", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
            new("Dismissible", PlaygroundKnobKind.Switch, false, Group: "Behavior"),
            new("UseDoneTitle", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new("MotionLevel", PlaygroundKnobKind.Choice, "full", Group: "Motion",
                Choices: [new("full", "Full"), new("reduced", "Reduced"), new("off", "Off")]),
        };

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive workspace setup guide",
                    "1:1 Arc onboarding checklist with a retained DrawingSurface progress ring, stroke-drawn completion tick, 720ms settling strikethrough into a collapsible completed group, auto-advancing step expansion, and keyboard navigation.",
                    toasts => new HeroDemo { Toasts = toasts },
                    """
                    new OnboardingChecklist
                    {
                        Title = "Launch your workspace",
                        DoneTitle = "You’re all set",
                        GroupCompleted = true,
                        Steps = setupSteps,
                        CompletedChanged = done => UpdateProgress(done),
                    };
                    """,
                    IsHero: true,
                    Playground: new ComponentPlaygroundSpec(
                        "OnboardingChecklist",
                        playgroundKnobs,
                        (values, _) => BuildPlaygroundPreview(values),
                        values => BuildPlaygroundAwaui(values),
                        values => BuildPlaygroundCSharp(values))),
                new ComponentDemoSection(
                    "Async step actions & inline error recovery",
                    "Steps with AsyncAction run asynchronously with a pending indicator, automatically check off on success, and surface inline errors with one-click retry on failure.",
                    toasts => new AsyncActionDemo { Toasts = toasts },
                    """
                    new OnboardingStep(
                        "dns",
                        "Verify custom domain",
                        "Check TXT record propagation for docs.awaui.com.",
                        ActionLabel: "Verify DNS")
                    {
                        AsyncAction = () => VerifyDomainAsync(),
                    }
                    """),
                new ComponentDemoSection(
                    "Dismissible & compact bar",
                    "Users can hide the body into a compact header bar or dismiss the checklist once they are ready.",
                    toasts => new DismissibleDemo { Toasts = toasts },
                    """
                    new OnboardingChecklist
                    {
                        Title = "Quick start",
                        Dismissible = true,
                        OnDismiss = () => dismissed = true,
                        Steps = quickSteps,
                    };
                    """),
            ],
            [
                new("Title / DoneTitle", "string", "\"Get started\" / \"You’re all set\"", "Header title while steps remain vs. once all steps are complete."),
                new("Steps", "IReadOnlyList<OnboardingStep>", "[]", "Ordered onboarding steps with optional Description, ActionLabel, EstimatedTime, OnAction, and AsyncAction."),
                new("CompletedIds / CompletedChanged", "IReadOnlyCollection<string>? / Action<IReadOnlyList<string>>?", "null", "Controlled completion state and ordered completion change callback."),
                new("GroupCompleted / SettleDelayMs", "bool / int", "true / 720", "Folds settled completed steps into a collapsible disclosure row after the settling strikethrough window."),
                new("IsHidden / DefaultCollapsed / Dismissible", "bool? / bool / bool", "null / false / false", "Hide/show body bar and optional header dismiss button."),
                new("Strings", "OnboardingChecklistStrings", "Default", "Localizable visible and screen-reader labels and format strings."),
            ]);
    }

    private static Node BuildPlaygroundPreview(IReadOnlyDictionary<string, object> values)
    {
        bool groupCompleted = values.TryGetValue("GroupCompleted", out var gc) && gc is bool b1 && b1;
        bool dismissible = values.TryGetValue("Dismissible", out var dis) && dis is bool b2 && b2;
        bool useDoneTitle = values.TryGetValue("UseDoneTitle", out var dt) && dt is bool b3 && b3;
        string motionStr = values.TryGetValue("MotionLevel", out var m) && m is string ms ? ms : "full";
        var motion = motionStr switch
        {
            "reduced" => ArcMotionLevel.Reduced,
            "off" => ArcMotionLevel.Off,
            _ => ArcMotionLevel.Full,
        };

        return new OnboardingChecklist
        {
            Title = "Configure your workspace",
            DoneTitle = "You’re all set",
            GroupCompleted = groupCompleted,
            Dismissible = dismissible,
            UseDoneTitle = useDoneTitle,
            MotionLevel = motion,
            Steps =
            [
                new("theme", "Choose OKLCH palette", "Select your brand accent and surface contrast.", Completed: true, EstimatedTime: "1 min"),
                new("domain", "Connect custom domain", "Verify DNS records for your documentation portal.", ActionLabel: "Verify DNS", EstimatedTime: "2 min"),
                new("team", "Invite collaborators", "Add maintainers and reviewers to your organization.", ActionLabel: "Send invites", EstimatedTime: "1 min"),
            ],
            Class = "w-full max-w-[460px]",
        };
    }

    private static string BuildPlaygroundAwaui(IReadOnlyDictionary<string, object> values)
    {
        bool groupCompleted = values.TryGetValue("GroupCompleted", out var gc) && gc is bool b1 && b1;
        bool dismissible = values.TryGetValue("Dismissible", out var dis) && dis is bool b2 && b2;
        return $$"""
            <OnboardingChecklist
                Title="Configure your workspace"
                DoneTitle="You’re all set"
                GroupCompleted="{{(groupCompleted ? "true" : "false")}}"
                Dismissible="{{(dismissible ? "true" : "false")}}"
                Steps="{steps}" />
            """;
    }

    private static string BuildPlaygroundCSharp(IReadOnlyDictionary<string, object> values)
    {
        bool groupCompleted = values.TryGetValue("GroupCompleted", out var gc) && gc is bool b1 && b1;
        bool dismissible = values.TryGetValue("Dismissible", out var dis) && dis is bool b2 && b2;
        return $$"""
            new OnboardingChecklist
            {
                Title = "Configure your workspace",
                DoneTitle = "You’re all set",
                GroupCompleted = {{(groupCompleted ? "true" : "false")}},
                Dismissible = {{(dismissible ? "true" : "false")}},
                Steps = steps,
            };
            """;
    }

    private sealed partial class HeroDemo : Component
    {
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new OnboardingChecklist
            {
                Title = "Launch your Arc workspace",
                DoneTitle = "Workspace ready to ship",
                GroupCompleted = true,
                Steps =
                [
                    new("theme", "Configure OKLCH theme & accent", "Choose light/dark appearance and primary accent ramp.", Completed: true, EstimatedTime: "1 min"),
                    new("domain", "Connect custom domain", "Verify DNS records for docs.yourcompany.com.", ActionLabel: "Verify DNS", EstimatedTime: "2 min"),
                    new("invite", "Invite engineering collaborators", "Assign Maintainer or Reviewer roles.", ActionLabel: "Send invites", EstimatedTime: "1 min"),
                    new("deploy", "Publish production snapshot", "Build and deploy the standalone container bundle.", ActionLabel: "Deploy now", EstimatedTime: "3 min"),
                ],
                StepAction = step => Toasts?.Show("Step action", step.Title, ToastTone.Success, 1600),
                Class = "w-full max-w-[520px]",
            };
        }
    }

    private sealed partial class AsyncActionDemo : Component
    {
        private int _dnsAttempts;
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new OnboardingChecklist
            {
                Title = "Production pre-flight",
                DoneTitle = "All checks passed",
                Steps =
                [
                    new("dns", "Verify DNS propagation", "First attempt simulates a transient DNS timeout; retry succeeds.", ActionLabel: "Run check", EstimatedTime: "10s")
                    {
                        AsyncAction = async () =>
                        {
                            await Task.Delay(180);
                            if (++_dnsAttempts == 1)
                            {
                                throw new InvalidOperationException("TXT record not found yet. Try again.");
                            }
                            Toasts?.Show("DNS verified", "TXT record propagated.", ToastTone.Success, 1600);
                        },
                    },
                    new("tls", "Provision TLS certificate", "Issue automated edge certificate for awaui.com.", ActionLabel: "Provision", EstimatedTime: "15s")
                    {
                        AsyncAction = async () =>
                        {
                            await Task.Delay(150);
                            Toasts?.Show("TLS active", "Certificate provisioned.", ToastTone.Success, 1600);
                        },
                    },
                ],
                Class = "w-full max-w-[500px]",
            };
        }
    }

    private sealed partial class DismissibleDemo : Component
    {
        private readonly State<bool> _dismissed = new(false);
        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            if (_dismissed.Value)
            {
                return new Div
                {
                    Class = "flex items-center gap-3 rounded-panel border border-border-subtle bg-surface px-4 py-3",
                    Children =
                    [
                        new UIText("Checklist dismissed.") { Class = "text-xs text-secondary" },
                        new AwA.Arc.Button
                        {
                            Size = ControlSize.Small,
                            Variant = ButtonVariant.Secondary,
                            OnClick = _ => _dismissed.Value = false,
                            Children = [new UIText("Reopen guide")],
                        },
                    ],
                };
            }

            return new OnboardingChecklist
            {
                Title = "Quick start checklist",
                Dismissible = true,
                OnDismiss = () =>
                {
                    _dismissed.Value = true;
                    Toasts?.Show("Guide dismissed", "You can reopen it anytime.", ToastTone.Info, 1600);
                },
                Steps =
                [
                    new("pkg", "Install AwA.Arc NuGet package", Completed: true),
                    new("tokens", "Import design tokens stylesheet", Completed: true),
                    new("build", "Run NativeAOT publish check", "Verify zero trimming warnings across net10.0 and net11.0.", ActionLabel: "Run check", EstimatedTime: "30s"),
                ],
                Class = "w-full max-w-[500px]",
            };
        }
    }
}

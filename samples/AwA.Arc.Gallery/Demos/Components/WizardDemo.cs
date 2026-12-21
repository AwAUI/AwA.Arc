using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class WizardDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("wizard", BuildSpec);

    public static ComponentPageSpec BuildSpec() => new(
        [
            new(
                "Multi-step workflow wizard",
                "Orchestrates Stepper navigation with per-step sync/async validation, optional skippable steps, locking, and final async submission.",
                toasts => new WizardPreview { Toasts = toasts },
                """
                new Wizard
                {
                    Steps =
                    [
                        new("details", "Details", () => new Text("Enter workspace details"))
                        {
                            Validate = () => string.IsNullOrWhiteSpace(name) ? "Name is required." : null,
                        },
                        new("extras", "Optional extras", () => new Text("Configure notifications"))
                        {
                            CanSkip = true,
                        },
                        new("confirm", "Confirm", () => new Text("Review and submit")),
                    ],
                    OnFinishAsync = async ct => new WizardSubmitResult(true),
                    CompletedContent = new Text("Workspace provisioned."),
                };
                """,
                IsHero: true),
            new(
                "ChineseCurrencyFormatter helper",
                "Zero-reflection RMB uppercase currency converter used alongside RecordEditor totals and MoneyInput.",
                _ => new CurrencyPreview(),
                """
                using AwA.Arc;

                string text = ChineseCurrencyFormatter.Format(1234.56m);
                // -> "壹仟贰佰叁拾肆元伍角陆分"

                string zero = ChineseCurrencyFormatter.Format(-0.001m);
                // -> "零元整"

                string negative = ChineseCurrencyFormatter.Format(-123.45m, includeCurrencyPrefix: true);
                // -> "人民币负壹佰贰拾叁元肆角伍分"
                """),
        ],
        [
            new("Steps", "IReadOnlyList<WizardStep>", "[]", "Ordered step definitions with content factory, validation, and skip/lock flags."),
            new("CompletedContent", "Node?", "null", "Optional completion view shown after OnFinishAsync succeeds."),
            new("OnFinishAsync", "Func<CancellationToken, Task<WizardSubmitResult>>?", "null", "Final async submission handler."),
            new("OnStepSkipped", "Action<int>?", "null", "Raised when the user skips an optional step."),
            new("CurrentState", "WizardState", "Idle", "Idle, Validating, Submitting, Error, or Completed."),
        ]);

    private sealed partial class WizardPreview : Component
    {
        private readonly State<string> _name = new("AwA Finance");
        private readonly WizardStep[] _steps;
        public ToastStore? Toasts { get; set; }

        public WizardPreview()
        {
            _steps =
            [
                new("account", "Account", () => new Div
                {
                    Class = "flex flex-col gap-2 py-2",
                    Children =
                    [
                        new UIText("Organization name (required):") { Class = "text-xs font-medium text-secondary" },
                        new Input { Value = _name.Value, ValueChanged = v => _name.Value = v, Placeholder = "Enter name..." },
                    ],
                })
                {
                    Description = "Basic profile",
                    Validate = () => string.IsNullOrWhiteSpace(_name.Peek()) ? "Organization name is required." : null,
                },
                new("options", "Options", () => new UIText("Optional step — skip or continue when ready.") { Class = "py-2 text-sm text-secondary" })
                {
                    Description = "Skippable",
                    CanSkip = true,
                },
                new("review", "Review", () => new UIText($"Ready to create \"{_name.Value}\".") { Class = "py-2 text-sm text-foreground" })
                {
                    Description = "Confirm",
                },
            ];
        }

        protected override Node Build() => new Wizard
        {
            Class = "w-full max-w-2xl",
            Steps = _steps,
            OnFinishAsync = _ =>
            {
                Toasts?.Show(new ToastOptions { Title = "Wizard completed", Tone = ToastTone.Success, DurationMs = 2200 });
                return Task.FromResult(new WizardSubmitResult(true));
            },
            CompletedContent = new UIText("All steps completed successfully.") { Class = "text-sm font-medium text-success" },
        };
    }

    private sealed partial class CurrencyPreview : Component
    {
        private static readonly decimal[] s_samples = [1234.56m, 10001.05m, 100000000m, -123.45m, 0m];
        private readonly State<int> _index = new(0);

        protected override Node Build()
        {
            decimal amount = s_samples[_index.Value % s_samples.Length];
            return new Div
            {
                Class = "flex w-full max-w-lg flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap gap-2",
                        Children =
                        [
                            .. s_samples.Select((v, i) => new Button
                            {
                                Key = $"amt-{i}",
                                Size = ControlSize.Small,
                                Variant = i == _index.Value ? ButtonVariant.Primary : ButtonVariant.Secondary,
                                OnClick = _ => _index.Value = i,
                                Children = [new UIText($"¥{v:N2}")],
                            }),
                        ],
                    },
                    new Div
                    {
                        Class = "rounded-[12px] border border-border-subtle bg-surface p-4",
                        Children =
                        [
                            new UIText(ChineseCurrencyFormatter.Format(amount, includeCurrencyPrefix: true))
                            {
                                Class = "text-base font-medium text-foreground",
                            },
                        ],
                    },
                ],
            };
        }
    }
}

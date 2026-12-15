using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class FormFieldDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("form-field", BuildSpec);

    public static ComponentPageSpec BuildSpec() => new(
        [
            new("Workspace name", "Enter at least three characters. The hint, error and success message share one line.",
                _ => new WorkspaceField(),
                """
                new FormField
                {
                    Label = "Workspace name", Required = true, MaxLength = 24,
                    Hint = "Use 3 to 24 characters.", Count = name.Value.Length,
                    Error = name.Value.Length is 1 or 2 ? "Name is too short." : null,
                    Success = name.Value.Length is >= 3 and <= 24 ? "Name looks good." : null,
                    Child = new AwAUI.UI.Input { Value = name.Value, OnInput = e => name.Value = e.Value },
                };
                """, IsHero: true),
        ],
        [
            new("Child", "Node", "null", "Control associated with the label and message."),
            new("Required / Optional", "bool", "false", "Show the corresponding marker beside the label."),
            new("Hint / Error / Success", "string", "null", "Error takes priority over success and hint."),
            new("MaxLength", "int?", "null", "Show a counter and flag overflow without truncating input."),
            new("Count", "int?", "null", "Override the observed length for a custom control."),
        ]);

    private sealed partial class WorkspaceField : Component
    {
        private readonly State<string> _name = new("");

        protected override Node Build()
        {
            string value = _name.Value;
            return new FormField
            {
                Class = "w-full max-w-sm",
                Label = "Workspace name",
                Required = true,
                MaxLength = 24,
                Count = value.Length,
                Hint = "Use 3 to 24 characters.",
                Error = value.Length switch
                {
                    1 or 2 => "Name is too short.",
                    > 24 => "Name is too long.",
                    _ => null,
                },
                Success = value.Length is >= 3 and <= 24 ? "Name looks good." : null,
                Child = new AwAUI.UI.Input
                {
                    Class = "h-10 w-full rounded-control border border-border bg-surface px-3 text-sm text-foreground focus-visible:border-border-strong",
                    Placeholder = "Northwind",
                    Value = value,
                    OnInput = e => _name.Value = e.Value,
                },
            };
        }
    }
}

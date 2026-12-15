using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class QuantityMorphDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("quantity-morph", BuildSpec);

    public static ComponentPageSpec BuildSpec() => new(
        [
            new("Add to cart", "Add up to three notebooks. Press + again at the limit, or remove the last one to return to Add.",
                _ => new QuantityMorph { Name = "notebook", Max = 3 },
                """new QuantityMorph { Name = "notebook", Max = 3 };""", IsHero: true),
            new("Packs of five", "The minimum stays in the cart. Arrow keys change the quantity in steps of five.",
                _ => new QuantityMorph { Name = "cards", DefaultValue = 10, Min = 5, Max = 25, Step = 5, Removable = false },
                """new QuantityMorph { Name = "cards", DefaultValue = 10, Min = 5, Max = 25, Step = 5, Removable = false };"""),
        ],
        [
            new("DefaultValue", "int", "0", "Start at zero to show Add."),
            new("Value / ValueChanged", "int? / Action<int>", "null", "Control the quantity from a cart."),
            new("Min / Max / Step", "int", "1 / 10 / 1", "Bounds and increment for the expanded stepper."),
            new("Removable", "bool", "true", "Allow removal when the minimum is reached."),
            new("OnRefuse", "Action<QuantityRefuseReason>", "null", "Receive an attempted step past a limit."),
        ]);
}

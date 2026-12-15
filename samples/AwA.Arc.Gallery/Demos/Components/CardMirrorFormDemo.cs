using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using System.Threading.Tasks;
using AwA.Arc.Special;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class CardMirrorFormDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("card-mirror-form", BuildSpec);

    public static ComponentPageSpec BuildSpec() => new(
        [
            new("Test checkout", "Use a sample card and focus the security code to flip the card. This demo simulates payment locally.",
                _ => new CardMirrorForm
                {
                    TestCards =
                    [
                        new("Visa", "4242424242424242", "Emma Collins", "1234", "123"),
                        new("Mastercard", "5555555555554444", "Alex Chen", "1134", "123"),
                        new("Amex", "378282246310005", "Maya Patel", "1034", "1234"),
                    ],
                    OnSubmit = _ => Task.Delay(900),
                },
                """
                new CardMirrorForm
                {
                    TestCards = [new("Visa", "4242424242424242", "Emma Collins", "1234", "123")],
                    OnSubmit = _ => Task.Delay(900),
                };
                """, IsHero: true),
        ],
        [
            new("TestCards", "IReadOnlyList<CardMirrorTestCard>", "null", "Offer sample cards for a test checkout."),
            new("MaskNumber", "bool", "true", "Mask the number on the mirrored card."),
            new("Tilt", "bool", "true", "Follow pointer movement with the card."),
            new("OnBrandChange", "Action<CardBrand>", "null", "Observe changes to the detected network."),
            new("OnSubmit", "Func<CardMirrorSubmit, Task?>", "null", "Handle validated details and signal completion."),
        ]);
}

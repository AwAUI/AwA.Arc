using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class LookupDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("lookup", BuildSpec);

    private static readonly LookupItem[] s_items =
    [
        new("bj", "ORG-001", "Beijing HQ", "BJHQ", Fields: new Dictionary<string, string?> { ["region"] = "North" }),
        new("sh", "ORG-002", "Shanghai R&D", "SHRD", Fields: new Dictionary<string, string?> { ["region"] = "East" }),
        new("sz", "ORG-003", "Shenzhen Ops", "SZOP", Fields: new Dictionary<string, string?> { ["region"] = "South" }),
        new("cd", "ORG-004", "Chengdu Studio", "CDST", Fields: new Dictionary<string, string?> { ["region"] = "West" }),
        new("hz", "ORG-005", "Hangzhou Cloud", "HZCL", Fields: new Dictionary<string, string?> { ["region"] = "East" }),
        new("wh", "ORG-006", "Wuhan Support", "WHSP", Fields: new Dictionary<string, string?> { ["region"] = "Central" }),
        new("nj", "ORG-007", "Nanjing Lab", "NJLB", Fields: new Dictionary<string, string?> { ["region"] = "East" }),
        new("xa", "ORG-008", "Xi'an Infra", "XAIN", Fields: new Dictionary<string, string?> { ["region"] = "West" }),
    ];

    private static readonly LookupColumn[] s_columns =
    [
        new("code", "Code", Width: "100px"),
        new("name", "Name"),
        new("region", "Region", Width: "96px"),
    ];

    public static ComponentPageSpec BuildSpec() => new(
        [
            new(
                "Dropdown multi-column lookup",
                "Search by code, name, or mnemonic initials with pagination, recents, favorites, and quick-create.",
                toasts => new LookupPreview { Toasts = toasts },
                """
                new Lookup
                {
                    Items = items,
                    Columns =
                    [
                        new("code", "Code", Width: "100px"),
                        new("name", "Name"),
                        new("region", "Region", Width: "96px"),
                    ],
                    PageSize = 5,
                    MnemonicMatcher = (item, q) =>
                        item.Mnemonic?.Contains(q, StringComparison.OrdinalIgnoreCase) == true,
                    OnQuickCreate = q => CreateBranch(q),
                };
                """,
                IsHero: true),
            new(
                "Modal multi-select",
                "Open a modal picker that drafts multi-selection until explicitly confirmed.",
                _ => new Lookup
                {
                    Mode = LookupMode.Modal,
                    SelectionMode = LookupSelectionMode.Multiple,
                    Items = s_items,
                    Columns = s_columns,
                    DefaultValues = ["bj", "sh"],
                },
                """
                new Lookup
                {
                    Mode = LookupMode.Modal,
                    SelectionMode = LookupSelectionMode.Multiple,
                    Items = items,
                    DefaultValues = ["bj", "sh"],
                };
                """),
        ],
        [
            new("Items", "IReadOnlyList<LookupItem>", "[]", "Local item collection for filtering, recents, and favorites."),
            new("Columns", "IReadOnlyList<LookupColumn>", "Code/Name/Mnemonic", "Table columns rendered inside the dropdown or modal grid."),
            new("Mode", "LookupMode", "Dropdown", "Dropdown popover table or Modal picker with draft confirmation."),
            new("SelectionMode", "LookupSelectionMode", "Single", "Single or Multiple selection mode."),
            new("PageSize", "int", "10", "Rows per page for local or remote pagination."),
            new("LoadAsync", "Func<...>", "null", "Optional debounced, cancellable async query handler."),
            new("MnemonicMatcher", "Func<LookupItem, string, bool>?", "null", "Custom initial/pinyin matching predicate."),
            new("OnQuickCreate", "Action<string>?", "null", "Optional quick-create callback receiving the search query."),
        ]);

    private sealed partial class LookupPreview : Component
    {
        private readonly State<string> _selected = new("bj");
        public ToastStore? Toasts { get; set; }

        protected override Node Build() => new Div
        {
            Class = "flex w-full max-w-md flex-col gap-3",
            Children =
            [
                new Lookup
                {
                    Items = s_items,
                    Columns = s_columns,
                    PageSize = 5,
                    Value = _selected.Value,
                    ValueChanged = v => _selected.Value = v,
                    OnQuickCreate = q => Toasts?.Show(new ToastOptions { Title = "Quick create", Description = $"Create \"{q}\"" }),
                },
                new UIText($"Selected key: {_selected.Value}") { Class = "font-mono text-xs text-muted" },
            ],
        };
    }
}

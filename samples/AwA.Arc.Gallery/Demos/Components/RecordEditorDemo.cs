using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class RecordEditorDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("record-editor", BuildSpec);

    private sealed class InvoiceHeader
    {
        public string Number { get; set; } = "INV-2026-0042";
        public string Customer { get; set; } = "Acme Manufacturing";
        public decimal Subtotal { get; set; }
        public decimal GrandTotal { get; set; }
    }

    private sealed class InvoiceLine
    {
        public string Sku { get; set; } = "";
        public decimal Qty { get; set; } = 1m;
        public decimal UnitPrice { get; set; }
        public decimal Amount { get; set; }
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new(
                "Master-detail invoice editor",
                "Object-bound header and editable line items with live CalculatedFieldsEngine rollups, dirty tracking, and RMB uppercase totals.",
                toasts => new InvoicePreview { Toasts = toasts },
                """
                var doc = RecordDocument.ForObject(header, headerSchema, lines, lineSchema, id: "inv-42");
                var lineCalc = new CalculatedFieldsEngine()
                    .AddRule(CalculatedFieldRule.Decimal(
                        "amount", ["qty", "unitPrice"],
                        d => RecordValueConvert.ReadDecimal(d, "qty") * RecordValueConvert.ReadDecimal(d, "unitPrice"),
                        precision: 2));

                new RecordEditor
                {
                    Title = "Sales Invoice",
                    Document = doc,
                    LineCalculations = lineCalc,
                    Totals =
                    [
                        new("grand", "Grand Total", d => RecordValueConvert.ReadDecimal(d.Header, "grandTotal"),
                            Currency: "CNY", IsGrandTotal: true, ShowChineseUppercase: true),
                    ],
                    OnSaveAsync = async (d, ct) => new RecordSaveResult(true, SavedTimestamp: "Saved"),
                };
                """,
                IsHero: true),
        ],
        [
            new("Title / Subtitle", "string?", "null", "Document header title and secondary record code."),
            new("Document", "RecordDocument?", "null", "Master-detail document backing header and line records."),
            new("HeaderFields", "IReadOnlyList<RecordFieldDef>", "[]", "Editable header field definitions."),
            new("DetailColumns", "IReadOnlyList<RecordFieldDef>", "[]", "Editable detail grid columns."),
            new("LineCalculations", "CalculatedFieldsEngine?", "null", "Dependency-ordered calculated field engine for lines."),
            new("Totals", "IReadOnlyList<RecordTotalDef>", "[]", "Summary rows with optional currency and Chinese uppercase output."),
            new("OnSaveAsync", "Func<RecordDocument, CancellationToken, Task<RecordSaveResult>>?", "null", "Async persistence handler."),
        ]);

    private sealed partial class InvoicePreview : Component
    {
        private readonly IReadOnlyList<RecordFieldAccessor<InvoiceLine>> _lineSchema;
        private readonly RecordDocument _doc;
        private readonly CalculatedFieldsEngine _lineCalc;

        public ToastStore? Toasts { get; set; }

        public InvoicePreview()
        {
            var headerSchema = new RecordSchemaBuilder<InvoiceHeader>()
                .Field("number", h => h.Number, (h, v) => h.Number = v)
                .Field("customer", h => h.Customer, (h, v) => h.Customer = v)
                .Field("subtotal", h => h.Subtotal, (h, v) => h.Subtotal = v)
                .Field("grandTotal", h => h.GrandTotal, (h, v) => h.GrandTotal = v)
                .Build();

            _lineSchema = new RecordSchemaBuilder<InvoiceLine>()
                .Field("sku", l => l.Sku, (l, v) => l.Sku = v)
                .Field("qty", l => l.Qty, (l, v) => l.Qty = v)
                .Field("unitPrice", l => l.UnitPrice, (l, v) => l.UnitPrice = v)
                .Field("amount", l => l.Amount, (l, v) => l.Amount = v)
                .Build();

            var header = new InvoiceHeader();
            InvoiceLine[] lines =
            [
                new() { Sku = "SENSOR-A1", Qty = 4m, UnitPrice = 320m, Amount = 1280m },
                new() { Sku = "VALVE-B7", Qty = 2m, UnitPrice = 490m, Amount = 980m },
            ];
            _doc = RecordDocument.ForObject(header, headerSchema, lines, _lineSchema, id: "inv-2026-0042");
            _lineCalc = new CalculatedFieldsEngine()
                .AddRule(CalculatedFieldRule.Decimal(
                    "amount",
                    ["qty", "unitPrice"],
                    d => RecordValueConvert.ReadDecimal(d, "qty") * RecordValueConvert.ReadDecimal(d, "unitPrice"),
                    precision: 2));
        }

        protected override Node Build() => new RecordEditor
        {
            Class = "w-full",
            Title = "Sales Invoice",
            Subtitle = "INV-2026-0042",
            Document = _doc,
            LineFactory = () => new ObjectRecordData<InvoiceLine>(new InvoiceLine { Sku = "NEW-SKU", Qty = 1m, UnitPrice = 100m }, _lineSchema),
            LineCloner = src =>
            {
                var copy = new ObjectRecordData<InvoiceLine>(new InvoiceLine(), _lineSchema);
                copy.RestoreSnapshot(src.CreateSnapshot());
                return copy;
            },
            LineCalculations = _lineCalc,
            OnRecalculate = d =>
            {
                decimal sub = 0m;
                foreach (var l in d.Lines) sub += RecordValueConvert.ReadDecimal(l, "amount");
                d.Header.SetValue("subtotal", sub);
                d.Header.SetValue("grandTotal", Math.Round(sub * 1.13m, 2, MidpointRounding.AwayFromZero));
            },
            HeaderFields =
            [
                new("number", "Number") { Required = true },
                new("customer", "Customer") { Required = true },
            ],
            DetailColumns =
            [
                new("sku", "SKU") { Required = true, Width = "130px" },
                new("qty", "Qty", RecordFieldType.Number) { Min = 0.01, Width = "90px" },
                new("unitPrice", "Unit Price", RecordFieldType.Money) { Width = "120px" },
                new("amount", "Amount", RecordFieldType.Number) { ReadOnly = true, Width = "110px" },
            ],
            Totals =
            [
                new("subtotal", "Subtotal", d => RecordValueConvert.ReadDecimal(d.Header, "subtotal"), Currency: "CNY"),
                new("grand", "Grand Total (incl. 13% VAT)", d => RecordValueConvert.ReadDecimal(d.Header, "grandTotal"), Currency: "CNY", IsGrandTotal: true, ShowChineseUppercase: true),
            ],
            OnSaveAsync = (_, _) =>
            {
                Toasts?.Show(new ToastOptions { Title = "Invoice saved", Tone = ToastTone.Success, DurationMs = 2000 });
                return Task.FromResult(new RecordSaveResult(true, SavedTimestamp: DateTime.Now.ToString("HH:mm:ss")));
            },
        };
    }
}

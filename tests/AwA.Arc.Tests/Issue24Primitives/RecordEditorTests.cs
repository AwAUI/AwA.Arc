using AwA.Arc;
using AwAUI;

namespace AwA.Arc.Tests.Issue24Primitives;

[Collection("ArcTheme")]
public sealed class RecordEditorTests
{
    private sealed class InvoiceHeader
    {
        public string Number { get; set; } = "INV-001";
        public string Customer { get; set; } = "Acme Corp";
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

    [Fact]
    public async Task RecordEditor_ObjectBinding_CalculatesTotals_TracksDirty_GuardsUnsaved_And_SavesAsync()
    {
        using var host = new ArcTestHost(width: 1024f, height: 760f);

        var headerSchema = new RecordSchemaBuilder<InvoiceHeader>()
            .Field("number", h => h.Number, (h, v) => h.Number = v)
            .Field("customer", h => h.Customer, (h, v) => h.Customer = v)
            .Field("subtotal", h => h.Subtotal, (h, v) => h.Subtotal = v)
            .Field("grandTotal", h => h.GrandTotal, (h, v) => h.GrandTotal = v)
            .Build();

        var lineSchema = new RecordSchemaBuilder<InvoiceLine>()
            .Field("sku", l => l.Sku, (l, v) => l.Sku = v)
            .Field("qty", l => l.Qty, (l, v) => l.Qty = v)
            .Field("unitPrice", l => l.UnitPrice, (l, v) => l.UnitPrice = v)
            .Field("amount", l => l.Amount, (l, v) => l.Amount = v)
            .Build();

        var headerObj = new InvoiceHeader();
        var lineObj = new InvoiceLine { Sku = "P-100", Qty = 2m, UnitPrice = 50m, Amount = 100m };
        var doc = RecordDocument.ForObject(headerObj, headerSchema, [lineObj], lineSchema, id: "inv-1");

        var lineCalc = new CalculatedFieldsEngine()
            .AddRule(CalculatedFieldRule.Decimal("amount", ["qty", "unitPrice"], d => RecordValueConvert.ReadDecimal(d, "qty") * RecordValueConvert.ReadDecimal(d, "unitPrice"), precision: 2));

        bool dirtyNotified = false;
        int prevCalled = 0;
        int insertedCount = 0;
        int duplicatedCount = 0;
        int deletedCount = 0;
        int savedCalls = 0;
        bool failSave = false;
        RecordEditor? editor = null;

        host.Mount(new RecordEditor
        {
            Title = "Invoice",
            Subtitle = "INV-001",
            Document = doc,
            CanNavigatePrev = true,
            LineFactory = () => new ObjectRecordData<InvoiceLine>(new InvoiceLine { Sku = "NEW", Qty = 1m, UnitPrice = 25m }, lineSchema),
            LineCloner = src =>
            {
                var copy = new ObjectRecordData<InvoiceLine>(new InvoiceLine(), lineSchema);
                copy.RestoreSnapshot(src.CreateSnapshot());
                return copy;
            },
            LineCalculations = lineCalc,
            OnRecalculate = d =>
            {
                decimal sub = 0m;
                foreach (var l in d.Lines) sub += RecordValueConvert.ReadDecimal(l, "amount");
                d.Header.SetValue("subtotal", sub);
                d.Header.SetValue("grandTotal", Math.Round(sub * 1.1m, 2, MidpointRounding.AwayFromZero));
            },
            HeaderFields =
            [
                new("number", "Number") { Required = true },
                new("customer", "Customer") { Required = true },
            ],
            DetailColumns =
            [
                new("sku", "SKU") { Required = true, Width = "120px" },
                new("qty", "Qty", RecordFieldType.Number) { Min = 0.01, Width = "90px" },
                new("unitPrice", "Price", RecordFieldType.Money) { Width = "120px" },
                new("amount", "Amount", RecordFieldType.Number) { ReadOnly = true, Width = "100px" },
            ],
            Totals =
            [
                new("subtotal", "Subtotal", d => RecordValueConvert.ReadDecimal(d.Header, "subtotal"), Currency: "CNY"),
                new("grand", "Grand Total", d => RecordValueConvert.ReadDecimal(d.Header, "grandTotal"), Currency: "CNY", IsGrandTotal: true, ShowChineseUppercase: true),
            ],
            OnDirtyChanged = dirty => dirtyNotified = dirty,
            OnLineInserted = (_, _) => insertedCount++,
            OnLineDuplicated = (_, _) => duplicatedCount++,
            OnLineDeleted = (_, _) => deletedCount++,
            OnNavigatePrev = () => prevCalled++,
            OnSaveAsync = async (_, _) =>
            {
                savedCalls++;
                await Task.Yield();
                return failSave
                    ? new RecordSaveResult(false, "Server rejected invoice.")
                    : new RecordSaveResult(true, SavedTimestamp: "12:00:00");
            },
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.DoesNotContain(host.Diagnostics, d => d.Code == "AW1005");
        Assert.False(editor!.IsDirty);

        // Insert, duplicate, delete lines
        editor.InsertLine();
        host.Frame();
        Assert.Equal(1, insertedCount);
        Assert.Equal(2, doc.Lines.Count);
        Assert.Equal(25m, RecordValueConvert.ReadDecimal(doc.Lines[1], "amount"));
        Assert.Equal(125m, headerObj.Subtotal);
        Assert.True(editor.IsDirty);
        Assert.True(dirtyNotified);

        editor.DuplicateLine(0);
        host.Frame();
        Assert.Equal(1, duplicatedCount);
        Assert.Equal(3, doc.Lines.Count);
        Assert.Equal(225m, headerObj.Subtotal);

        editor.DeleteLine(2);
        host.Frame();
        Assert.Equal(1, deletedCount);
        Assert.Equal(2, doc.Lines.Count);

        // Unsaved-changes confirmation guard blocks Prev navigation
        host.Click(host.FindBySlot("arc-record-editor-prev")!);
        Assert.True(editor.IsUnsavedPromptOpen);
        Assert.Equal(0, prevCalled);
        Assert.NotNull(host.FindBySlot("arc-record-editor-unsaved-dialog"));

        // Keep editing cancels navigation
        host.Click(host.FindBySlot("arc-record-editor-unsaved-cancel")!);
        Assert.False(editor.IsUnsavedPromptOpen);
        Assert.Equal(0, prevCalled);

        // Async save failure keeps dirty state and surfaces error
        failSave = true;
        Assert.False(await editor.SaveAsync());
        host.Frame();
        Assert.Equal(RecordSaveState.Error, editor.SaveState);
        Assert.True(editor.IsDirty);

        // Save & continue succeeds and fires guarded Prev navigation
        failSave = false;
        editor.RequestNavigatePrev();
        host.Frame();
        Assert.True(await editor.ConfirmSaveAndContinueAsync());
        host.Frame();
        Assert.Equal(RecordSaveState.Saved, editor.SaveState);
        Assert.False(editor.IsDirty);
        Assert.Equal(1, prevCalled);
        Assert.Equal(2, savedCalls);
    }

    [Fact]
    public void RecordEditor_DictionaryBinding_ValidationErrorSummary_And_ModeToggle()
    {
        using var host = new ArcTestHost(width: 960f, height: 640f);
        var doc = RecordDocument.ForDictionary(
            header: new Dictionary<string, object?> { ["title"] = "", ["notes"] = "Draft" },
            lines: [new Dictionary<string, object?> { ["item"] = "Widget", ["qty"] = -2 }]);

        RecordEditor? editor = null;
        host.Mount(new RecordEditor
        {
            Title = "Order",
            Document = doc,
            DefaultMode = RecordEditorMode.Create,
            HeaderFields = [new("title", "Title") { Required = true }],
            DetailColumns =
            [
                new("item", "Item") { Required = true },
                new("qty", "Qty", RecordFieldType.Number) { Min = 1 },
            ],
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var errors = editor!.Validate();
        host.Frame();
        Assert.Equal(2, errors.Count);
        Assert.NotNull(host.FindBySlot("arc-record-editor-error-summary"));
        Assert.True(editor.FocusError(errors[0]));

        // Toggle Create -> View mode
        host.Click(host.FindBySlot("arc-record-editor-mode-toggle")!);
        Assert.Equal("view", host.FindBySlot("arc-record-editor")!.GetAttribute("data-mode"));
    }
}

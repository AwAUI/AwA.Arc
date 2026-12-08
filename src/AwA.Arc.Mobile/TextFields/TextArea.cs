using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;
using UITextArea = AwAUI.UI.TextArea;

namespace AwA.Arc.Mobile;

/// <summary>
/// Touch-first mobile multi-line text area with 44px+ minimum height, label,
/// optional <see cref="MaxLength"/> enforcement, live character counter, and error text.
/// </summary>
public sealed partial class TextArea : Component
{
    private readonly ControllableState<string> _value = new(StringComparer.Ordinal);

    public string? Label { get; set; }
    public string? Value { get; set; }
    public string DefaultValue { get; set; } = "";
    public Action<string>? ValueChanged { get; set; }
    public string? Placeholder { get; set; }
    public int Rows { get; set; } = 4;
    public int? MaxLength { get; set; }
    public bool ShowCount { get; set; }
    public string? ErrorText { get; set; }
    public bool Disabled { get; set; }
    public bool ReadOnly { get; set; }
    public string? Id { get; set; }
    public string? Class { get; set; }
    public Ref<Element>? Ref { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int rows = Math.Max(1, Rows);
        int minHeight = Math.Max((int)MobileParts.MinTouchTarget, rows * 24 + 20);
        string current = _value.Sync(Value, DefaultValue, ValueChanged);
        bool hasError = !string.IsNullOrEmpty(ErrorText);
        int? limit = MaxLength;

        var editor = new UITextArea
        {
            Id = Id,
            Value = current,
            Placeholder = Placeholder,
            Disabled = Disabled,
            ReadOnly = ReadOnly,
            Ref = Ref,
            Role = Role.TextBox,
            Class = MobileParts.Cn(
                "w-full min-h-[44px] rounded-[14px] border bg-surface p-3.5 text-[16px] leading-relaxed text-foreground placeholder:text-muted outline-none transition-colors focus-visible:border-accent disabled:opacity-50 disabled:pointer-events-none disabled:bg-surface-muted",
                hasError ? "border-danger focus-visible:border-danger" : "border-border-strong"),
            Style = "min-height: " + minHeight.ToString(CultureInfo.InvariantCulture) + "px",
            OnInput = e =>
            {
                string next = e.Value;
                if (limit is { } max && max >= 0 && next.Length > max)
                {
                    next = next.Substring(0, max);
                }
                _value.Set(next);
            },
        };
        editor.Attributes["data-slot"] = "arc-mobile-text-area-input";
        editor.Attributes["rows"] = rows.ToString(CultureInfo.InvariantCulture);
        if (limit is { } maxLen && maxLen >= 0)
        {
            editor.Attributes["maxlength"] = maxLen.ToString(CultureInfo.InvariantCulture);
        }
        if (hasError) editor.Attributes["aria-invalid"] = "true";
        MobileParts.TouchTarget(editor);

        var wrapperChildren = new NodeList();
        if (!string.IsNullOrEmpty(Label))
        {
            var labelNode = new UIText(Label)
            {
                Class = "text-xs font-semibold text-secondary px-1",
            };
            labelNode.Attributes["data-slot"] = "arc-mobile-text-area-label";
            wrapperChildren.Add(labelNode);
        }

        wrapperChildren.Add(editor);

        if (hasError || ShowCount)
        {
            var footerChildren = new NodeList();
            if (hasError)
            {
                var errNode = new UIText(ErrorText!)
                {
                    Class = "text-xs font-medium text-danger",
                };
                errNode.Attributes["data-slot"] = "arc-mobile-text-area-error";
                errNode.Attributes["role"] = "alert";
                footerChildren.Add(errNode);
            }
            if (ShowCount)
            {
                int count = current.Length;
                bool atLimit = limit is { } cap && cap >= 0 && count >= cap;
                string text = limit is { } lim && lim >= 0
                    ? string.Concat(count.ToString(CultureInfo.InvariantCulture), " / ", lim.ToString(CultureInfo.InvariantCulture))
                    : count.ToString(CultureInfo.InvariantCulture);
                var countNode = new UIText(text)
                {
                    Class = MobileParts.Cn("ml-auto text-xs tabular-nums", atLimit ? "text-danger" : "text-muted"),
                };
                countNode.Attributes["data-slot"] = "arc-mobile-text-area-count";
                footerChildren.Add(countNode);
            }
            wrapperChildren.Add(new Div
            {
                Class = "flex w-full items-center justify-between gap-2 px-1",
                Children = footerChildren,
            });
        }

        var root = new Div { Children = wrapperChildren };
        if (hasError) root.Attributes["data-invalid"] = "true";
        if (Disabled) root.Attributes["data-disabled"] = "true";

        return MobileParts.Style(
            root,
            "arc-mobile-text-area",
            "flex w-full flex-col gap-1.5",
            Class,
            Rest);
    }
}

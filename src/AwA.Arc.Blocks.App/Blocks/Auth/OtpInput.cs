using System;
using System.Globalization;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>6-digit verification code flow with individual digit cells, auto-advance, demo paste/fill helper, resend timer, and verify state.</summary>
public sealed partial class OtpInput : Component
{
    private readonly State<string[]> _digits = new(["", "", "", "", "", ""]);
    private readonly State<bool> _verified = new(false);
    private readonly State<int> _resendCount = new(0);
    private readonly State<string?> _error = new((string?)null);
    private readonly Ref<Element>[] _cellRefs = [new(), new(), new(), new(), new(), new()];

    public string Destination { get; set; } = "maya@acme.dev";
    public string DemoCode { get; set; } = "482916";
    public Action<string>? OnVerify { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var digits = _digits.Value;
        string code = string.Concat(digits);
        bool verified = _verified.Value;

        if (verified)
        {
            return BlockParts.Shell(
                "arc-block-otp-input",
                Class,
                Rest,
                [
                    new Div
                    {
                        Class = "flex flex-col items-center gap-3 p-6 text-center",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex size-12 items-center justify-center rounded-pill bg-success-subtle text-success",
                                Children = [BlockParts.Glyph(ArcIcons.ShieldCheck, "size-6")],
                            },
                            new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText("Code verified")] },
                            new Div { Class = "text-xs text-secondary", Children = [new UIText("Verified 6-digit code " + code + " for " + Destination + ".")] },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _verified.Value = false;
                                    _digits.Value = ["", "", "", "", "", ""];
                                    _error.Value = null;
                                },
                                Children = [new UIText("Try another code")],
                            },
                        ],
                    },
                    new BlockAnnouncer { Message = "Verification code accepted" },
                ],
                "max-w-sm w-full");
        }

        var cells = new NodeList();
        for (int i = 0; i < 6; i++)
        {
            int idx = i;
            if (i == 3)
            {
                cells.Add(new Span { Class = "text-muted font-semibold select-none", Children = [new UIText("–")] });
            }

            var cell = new UIInput
            {
                Value = digits[idx],
                Ref = _cellRefs[idx],
                Class = BlockParts.Cn(
                    // min-w-0: an input in a flex row otherwise keeps its 160px intrinsic width.
                    "size-11 min-w-0 shrink-0 rounded-control border text-center font-mono text-base font-semibold text-foreground bg-surface outline-none focus:border-accent focus:ring-2 focus:ring-focus-ring",
                    !string.IsNullOrEmpty(_error.Value) ? "border-danger" : "border-border-strong"),
                OnInput = e => HandleCellInput(idx, e.Value),
                OnKeyDown = e =>
                {
                    switch (e.Key)
                    {
                        case "Backspace" when string.IsNullOrEmpty(digits[idx]) && idx > 0:
                            SetDigit(idx - 1, "");
                            FocusCell(idx - 1);
                            break;
                        case "ArrowLeft":
                            FocusCell(idx - 1);
                            break;
                        case "ArrowRight":
                            FocusCell(idx + 1);
                            break;
                        case "Home":
                            FocusCell(0);
                            break;
                        case "End":
                            FocusCell(5);
                            break;
                        case "Enter":
                            Verify(code);
                            break;
                        default:
                            return;
                    }
                    e.PreventDefault();
                },
            };
            cell.Attributes["inputmode"] = "numeric";
            // One more than the code, so pasting into a filled cell is not cut short.
            cell.Attributes["maxlength"] = "7";
            cell.Attributes["aria-label"] = "Digit " + (idx + 1).ToString(CultureInfo.InvariantCulture);
            cells.Add(cell);
        }

        var body = new NodeList
        {
            new Div
            {
                Class = "flex flex-col gap-1 text-center",
                Children =
                [
                    new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText("Enter verification code")] },
                    new Div { Class = "text-xs text-secondary", Children = [new UIText("We sent a 6-digit code to " + Destination + ".")] },
                ],
            },
            new Div { Class = "flex items-center justify-center gap-1.5", Children = cells },
        };

        if (!string.IsNullOrEmpty(_error.Value))
        {
            body.Add(new Alert { Tone = AlertTone.Danger, Title = _error.Value });
        }

        body.Add(new Div
        {
            Class = "flex flex-col gap-2",
            Children =
            [
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Medium,
                    Class = "w-full",
                    OnClick = _ => Verify(code),
                    Children = [new UIText("Verify code")],
                },
                new Div
                {
                    Class = "flex items-center justify-between gap-2 text-xs",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ => FillDemo(),
                            Children = [BlockParts.Glyph(ArcIcons.ClipboardPaste, "size-3.5"), new UIText("Paste " + DemoCode)],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            OnClick = _ =>
                            {
                                _resendCount.Value++;
                                _error.Value = null;
                            },
                            Children = [new UIText(_resendCount.Value > 0
                                ? "Resent (" + _resendCount.Value.ToString(CultureInfo.InvariantCulture) + ")"
                                : "Resend code")],
                        },
                    ],
                },
            ],
        });

        body.Add(new BlockAnnouncer { Message = _error.Value });

        return BlockParts.Shell(
            "arc-block-otp-input",
            Class,
            Rest,
            [new Div { Class = "flex flex-col gap-4 p-6", Children = body }],
            "max-w-sm w-full");
    }

    private void HandleCellInput(int idx, string raw)
    {
        string old = _digits.Value[idx];
        string clean = "";
        for (int i = 0; i < raw.Length; i++)
        {
            if (char.IsDigit(raw[i])) clean += raw[i];
        }

        // The cell's own digit arrives together with what was typed or pasted beside it; drop it.
        if (old.Length == 1 && clean.Length is 2 or 7)
        {
            clean = clean[0] == old[0] ? clean[1..] : clean[^1] == old[0] ? clean[..^1] : clean;
        }

        if (clean.Length <= 1)
        {
            SetDigit(idx, clean);
            if (clean.Length == 1) FocusCell(idx + 1);
            return;
        }

        // A full code fills every cell from any of them; a partial one continues from here.
        int start = clean.Length >= 6 ? 0 : idx;
        var next = (string[])_digits.Value.Clone();
        for (int i = 0; i < clean.Length && start + i < 6; i++)
        {
            next[start + i] = clean[i].ToString();
        }
        _digits.Value = next;
        _error.Value = null;
        FocusCell(Math.Min(start + clean.Length, 5));
    }

    private void SetDigit(int idx, string digit)
    {
        var next = (string[])_digits.Value.Clone();
        next[idx] = digit;
        _digits.Value = next;
        _error.Value = null;
    }

    private void FocusCell(int idx)
    {
        if (idx is >= 0 and < 6) _cellRefs[idx].Current?.Focus();
    }

    private void FillDemo()
    {
        var next = new string[6];
        for (int i = 0; i < 6; i++)
        {
            next[i] = i < DemoCode.Length ? DemoCode[i].ToString() : "0";
        }
        _digits.Value = next;
        _error.Value = null;
    }

    private void Verify(string code)
    {
        if (code.Length < 6)
        {
            _error.Value = "Enter all 6 digits to verify.";
            return;
        }
        _error.Value = null;
        _verified.Value = true;
        OnVerify?.Invoke(code);
    }
}

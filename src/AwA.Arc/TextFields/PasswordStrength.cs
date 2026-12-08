using System;
using System.Globalization;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Password strength meter scoring 0..4 with 4 animated Arc pill bars and strength label.</summary>
public sealed partial class PasswordStrength : Component
{
    public string? Password { get; set; }
    public bool ShowLabel { get; set; } = true;
    public string? Class { get; set; }

    /// <summary>Evaluates a password's strength on a 0..4 scale (length, case mix, digits, symbols).</summary>
    public static int EvaluateScore(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return 0;
        }

        bool hasLower = false;
        bool hasUpper = false;
        bool hasDigit = false;
        bool hasSymbol = false;

        for (int i = 0; i < password.Length; i++)
        {
            char c = password[i];
            if (char.IsLower(c)) hasLower = true;
            else if (char.IsUpper(c)) hasUpper = true;
            else if (char.IsDigit(c)) hasDigit = true;
            else hasSymbol = true;
        }

        int score = 0;
        if (password.Length >= 8) score++;
        if (hasLower && hasUpper) score++;
        if (hasDigit) score++;
        if (hasSymbol) score++;

        if (score == 0)
        {
            score = 1;
        }
        else if (password.Length < 6 && score > 2)
        {
            score = 2;
        }

        return Math.Clamp(score, 0, 4);
    }

    protected override Node Build()
    {
        int score = EvaluateScore(Password);

        (string label, string barColor, string textColor) = score switch
        {
            1 => ("Weak", "bg-danger", "text-danger"),
            2 => ("Fair", "bg-warning", "text-warning"),
            3 => ("Good", "bg-success", "text-success"),
            4 => ("Strong", "bg-success", "text-success"),
            _ => ("", "bg-control-track", "text-muted"),
        };

        var bars = new Div { Class = "flex w-full items-center gap-1.5" };
        bars.Attributes["data-slot"] = "arc-password-strength-bars";
        bars.Attributes["aria-hidden"] = "true";

        for (int i = 0; i < 4; i++)
        {
            bool active = i < score;
            var fill = new Div
            {
                Class = ArcParts.Cn(
                    "h-full rounded-pill transition-[width,background-color] duration-300",
                    active ? ArcParts.Cn("w-full", barColor) : "w-0 bg-transparent"),
            };
            var segment = new Div
            {
                Class = "h-1.5 flex-1 overflow-hidden rounded-pill bg-control-track",
                Children = [fill],
            };
            bars.Children.Add(segment);
        }

        var root = new Div
        {
            Role = Role.Status,
            Class = ArcParts.Cn("flex w-full flex-col gap-1.5", Class),
            Children = [bars],
        };
        root.Attributes["data-slot"] = "arc-password-strength";
        root.Attributes["data-score"] = score.ToString(CultureInfo.InvariantCulture);

        if (ShowLabel && score > 0)
        {
            var caption = new UIText(label)
            {
                Class = ArcParts.Cn("text-xs font-medium transition-colors", textColor),
            };
            caption.Attributes["data-slot"] = "arc-password-strength-label";
            root.Children.Add(caption);
        }

        return root;
    }
}

using System;
using AwAUI.UI;

namespace AwA.Arc.Ribbon;

/// <summary>
/// Stateful toggle command button (e.g. Bold, Italic, Gridlines) on a <see cref="RibbonGroup"/>.
/// Supports both controlled (<see cref="IsChecked"/> + <see cref="OnCheckedChange"/>) and uncontrolled toggling.
/// </summary>
public sealed partial class RibbonToggleButton : RibbonButton
{
    private readonly State<bool> _localChecked = new(false);
    private bool _hasSyncedProp;
    private bool _lastPropValue;

    /// <summary>Whether the toggle command is currently checked.</summary>
    public bool IsChecked { get; set; }

    /// <summary>Invoked when the user toggles the button's checked state.</summary>
    public Action<bool>? OnCheckedChange { get; set; }

    protected override Node Build()
    {
        bool currentChecked;
        if (OnCheckedChange is not null)
        {
            currentChecked = IsChecked;
        }
        else
        {
            if (!_hasSyncedProp || _lastPropValue != IsChecked)
            {
                _hasSyncedProp = true;
                _lastPropValue = IsChecked;
                currentChecked = IsChecked;
            }
            else
            {
                currentChecked = _localChecked.Value;
            }
        }

        var displaySize = ResolveDisplaySize();
        var button = BuildStandardButton(
            displaySize,
            isChecked: currentChecked,
            isOpen: false,
            showChevron: false,
            slotName: "arc-ribbon-toggle-button",
            ariaPressed: currentChecked,
            onClick: () =>
            {
                bool next = !currentChecked;
                if (OnCheckedChange is null)
                {
                    _hasSyncedProp = true;
                    _lastPropValue = IsChecked;
                    _localChecked.Value = next;
                }
                else
                {
                    OnCheckedChange.Invoke(next);
                }

                OnClick?.Invoke();
                EmitInvoked();
            });

        return WrapInteractiveChrome(button);
    }
}

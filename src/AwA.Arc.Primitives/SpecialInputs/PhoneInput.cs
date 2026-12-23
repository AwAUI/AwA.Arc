using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Arc phone input: international phone number field with a virtualized searchable country picker (210+ countries
/// with precomputed search index), live as-you-type national formatting, faint format guide overlay, E.164 output,
/// automatic international number detection (including +1 Canada area codes and trunk-zero stripping), clear button,
/// length validation, and Light/Dark + Full/Reduced/Off motion compliance.
/// </summary>
public sealed partial class PhoneInput : Component
{
    private const int PageStep = 8;
    private static readonly IReadOnlyList<string> s_defaultPreferred = Array.AsReadOnly(["US", "CA", "GB"]);

    private ControllableState<string> _value => field ??= new(StringComparer.Ordinal);
    private ControllableState<string> _country => field ??= new(StringComparer.OrdinalIgnoreCase);
    private State<bool> _pickerOpen => field ??= new(false);
    private State<string> _search => field ??= new("");
    private State<bool> _touched => field ??= new(false);
    private State<int> _windowTick => field ??= new(0);
    private State<int> _activeTick => field ??= new(0);
    private State<string> _announcement => field ??= new("");

    private Ref<Element> _inputRef => field ??= new();
    private Ref<Element> _triggerRef => field ??= new();
    private Ref<Element> _searchRef => field ??= new();
    private Ref<Element> _listScrollRef => field ??= new();
    private ScrollController _scrollController => field ??= new();

    private PhoneCountryListLayout _layout => field ??= new();
    private PhoneRowHighlightSync _rowHighlightSync => field ??= new();
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal int ListBuildCount => _rowHighlightSync.ListBuildCount;

    // Cached search index & layout inputs (mutated only when inputs change; zero State writes in Build)
    private IReadOnlyList<string>? _cachedCountriesProp;
    private PhoneCountrySearchIndex _index = PhoneCountrySearchIndex.Default;
    private string? _builtQuery;
    private IReadOnlyList<string>? _builtPreferred;
    private string? _builtSuggestedLabel;
    private string? _builtAllLabel;
    private PhoneCountrySearchIndex? _builtIndex;

    // Preserved typed digits (keeps trunk prefix while E.164 strips it)
    private string _lastKnownE164 = "";
    private string _lastKnownIso = "";
    private string _typedDigits = "";

    // Virtualization & active row tracking (zero outer re-renders on scroll/hover)
    private double _scrollTop;
    private int _renderedFirst = -1;
    private int _renderedLast = -1;
    private int _activeRow = -1;
    private string? _activeKey;
    private int _filteredCount;
    private int _renderedOptionCount;
    private PhoneCountry _selectedCountry = PhoneNumbers.FindByIso("US");
    private PhoneNumberStatus _currentStatus = PhoneNumberStatus.Empty;

    // ---- Public API (100% backward compatible + 1:1 AtomUI.Arc properties) ----

    /// <summary>Controlled E.164 phone number (e.g. "+14155550132").</summary>
    public string? Value { get; set; }

    /// <summary>Initial E.164 phone number when uncontrolled.</summary>
    public string DefaultValue { get; set; } = "";

    /// <summary>Callback invoked when the E.164 value changes.</summary>
    public Action<string>? ValueChanged { get; set; }

    /// <summary>Rich callback invoked with old/new E.164, selected country, formatted national text, and validation status.</summary>
    public Action<PhoneInputValueChangedInfo>? OnValueChanged { get; set; }

    /// <summary>Controlled ISO 3166-1 alpha-2 country code (default "US").</summary>
    public string? Country { get; set; }

    /// <summary>Initial country ISO code when uncontrolled.</summary>
    public string DefaultCountry { get; set; } = "US";

    /// <summary>Callback invoked when the selected country changes.</summary>
    public Action<string>? CountryChanged { get; set; }

    /// <summary>Optional ISO code allow-list limiting the picker to these countries (null or empty: all 210+ countries).</summary>
    public IReadOnlyList<string>? Countries { get; set; }

    /// <summary>Preferred countries pinned at the top under "Suggested" (default US, CA, GB; empty list hides Suggested).</summary>
    public IReadOnlyList<string>? PreferredCountries { get; set; }

    /// <summary>Enables built-in length validation after blur (default true).</summary>
    public bool IsValidationEnabled { get; set; } = true;

    /// <summary>Marks the input as required for forms and assistive technology.</summary>
    public bool IsRequired { get; set; }

    /// <summary>Prevents editing while keeping the value selectable and readable.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Shows a clear button when national digits are present (default true).</summary>
    public bool ShowClearButton { get; set; } = true;

    /// <summary>Shows the faint live format guide after typed digits (default true).</summary>
    public bool ShowFormatGuide { get; set; } = true;

    /// <summary>Optional visible field label.</summary>
    public string? Label { get; set; }

    /// <summary>Optional helper description.</summary>
    public string? Description { get; set; }

    /// <summary>Explicit error message overriding built-in validation.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Placeholder of the picker's search input.</summary>
    public string SearchPlaceholder { get; set; } = "Country or code";

    /// <summary>Accessible name of the picker's search input.</summary>
    public string SearchLabel { get; set; } = "Search countries or calling codes";

    /// <summary>Accessible name of the country listbox.</summary>
    public string ListLabel { get; set; } = "Countries";

    /// <summary>Header label for the preferred countries group.</summary>
    public string SuggestedLabel { get; set; } = "Suggested";

    /// <summary>Header label for the full country list when a Suggested group is shown.</summary>
    public string AllCountriesLabel { get; set; } = "All countries";

    /// <summary>Empty search message format; <c>{0}</c> is the trimmed query.</summary>
    public string NoMatchesTextFormat { get; set; } = "No countries match “{0}”";

    /// <summary>Built-in validation message format; <c>{0}</c> is country name, <c>{1}</c> is expected lengths.</summary>
    public string ValidationTextFormat { get; set; } = "Numbers in {0} have {1} digits";

    /// <summary>Accessible name of the search clear button.</summary>
    public string ClearSearchLabel { get; set; } = "Clear search";

    /// <summary>Accessible name of the phone number clear button.</summary>
    public string ClearNumberLabel { get; set; } = "Clear phone number";

    /// <summary>Accessible name of the close-picker chevron button.</summary>
    public string CloseListLabel { get; set; } = "Close country list";

    /// <summary>Control height preset.</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Runtime Introspection ----

    /// <summary>Total countries available in the active picker pool.</summary>
    public int TotalCountryCount => _index.Count;

    /// <summary>Number of countries matching the current search query.</summary>
    public int FilteredCountryCount => _filteredCount;

    /// <summary>Number of country option rows currently materialized in the virtualized DOM window.</summary>
    public int RenderedOptionCount => _renderedOptionCount;

    /// <summary>Whether the country picker popup is currently open.</summary>
    public bool IsPickerOpen => !Disabled && !ReadOnly && _pickerOpen.Peek();

    /// <summary>Index of the currently active (highlighted) row in the picker list, or -1.</summary>
    public int ActiveOptionIndex => _activeRow;

    /// <summary>Current validation status of the phone number.</summary>
    public PhoneNumberStatus CurrentStatus => _currentStatus;

    /// <summary>Currently selected <see cref="PhoneCountry"/>.</summary>
    public PhoneCountry SelectedCountry => _selectedCountry;

    /// <summary>Most recent polite status announcement text.</summary>
    public string LastAnnouncement => _announcement.Peek();

    /// <summary>Programmatically opens the country picker, optionally seeded with a search query.</summary>
    public void OpenPicker(string seed = "")
    {
        if (Disabled || ReadOnly) return;
        EnsureIndex();
        string nextQuery = seed ?? "";
        _search.Value = nextQuery;
        _scrollTop = 0.0;
        _renderedFirst = -1;
        _renderedLast = -1;
        EnsureLayout(nextQuery, EffectivePreferred());

        if (nextQuery.Length == 0)
        {
            int idx = _layout.IndexOfKey("p-" + _selectedCountry.Iso);
            if (idx < 0) idx = _layout.IndexOfKey("a-" + _selectedCountry.Iso);
            _activeRow = idx >= 0 ? idx : (_layout.RowCount > 0 ? 0 : -1);
        }
        else
        {
            _activeRow = _layout.RowCount > 0 ? 0 : -1;
        }
        _activeKey = _activeRow >= 0 ? _layout.KeyAt(_activeRow) : null;
        _pickerOpen.Value = true;
    }

    /// <summary>Programmatically closes the country picker.</summary>
    public void ClosePicker()
    {
        if (_pickerOpen.Peek())
        {
            _pickerOpen.Value = false;
        }
    }

    protected override void OnUnmount()
    {
        _scrollController.Stop();
        _cachedCountriesProp = null;
        _builtPreferred = null;
        _builtIndex = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        EnsureIndex();

        string currentE164 = _value.Sync(Value is not null, Value ?? "", DefaultValue, ValueChanged);
        string currentIso = _country.Sync(Country is not null, Country ?? "US", DefaultCountry, CountryChanged);
        var country = _index.FindInPool(currentIso) ?? PhoneNumbers.FindByIso(currentIso);
        _selectedCountry = country;

        // Sync national digits when external E.164 or country changes; keep typed trunk prefix otherwise
        if (!string.Equals(currentE164, _lastKnownE164, StringComparison.Ordinal) ||
            !string.Equals(country.Iso, _lastKnownIso, StringComparison.OrdinalIgnoreCase))
        {
            _lastKnownE164 = currentE164;
            _lastKnownIso = country.Iso;
            _typedDigits = ExtractNationalDigits(currentE164, country);
        }

        string nationalDigits = _typedDigits;
        string formatted = PhoneNumbers.FormatNational(country, nationalDigits);
        string guideText = ShowFormatGuide ? PhoneNumbers.Guide(country, nationalDigits, formatted) : string.Empty;
        var status = PhoneNumbers.GetStatus(country, nationalDigits);
        _currentStatus = status;

        bool pickerOpen = !Disabled && !ReadOnly && _pickerOpen.Value;
        string query = pickerOpen ? _search.Value : "";
        var motion = ArcThemeManager.MotionLevel;

        if (pickerOpen)
        {
            EnsureLayout(query, EffectivePreferred());
        }
        else
        {
            _renderedOptionCount = 0;
        }

        string? validationError = ErrorMessage;
        if (string.IsNullOrEmpty(validationError) &&
            IsValidationEnabled &&
            _touched.Value &&
            status is PhoneNumberStatus.Incomplete or PhoneNumberStatus.TooLong)
        {
            validationError = string.Format(
                CultureInfo.InvariantCulture,
                ValidationTextFormat,
                country.Name,
                PhoneNumbers.LengthCopy(country));
        }

        UseEffect(() =>
        {
            if (pickerOpen)
            {
                _searchRef.Current?.Focus();
                if (_activeRow >= 0)
                {
                    ScrollRowIntoView(_activeRow);
                }
            }
            return null;
        }, pickerOpen);

        var countryTrigger = BuildCountryPicker(country, nationalDigits, pickerOpen, query, motion);

        string inputTextSize = Size switch
        {
            ControlSize.Small => "text-[13px]",
            ControlSize.Large => "text-[15px]",
            _ => "text-sm",
        };

        var input = new UIInput
        {
            Ref = _inputRef,
            Value = formatted,
            Placeholder = ShowFormatGuide ? "" : PhoneNumbers.FormatNational(country, country.ExampleDigits),
            InputType = "tel",
            InputMode = "tel",
            Disabled = Disabled,
            ReadOnly = ReadOnly,
            Class = ArcParts.Cn(
                "relative z-10 h-full w-full min-w-0 flex-1 border-0 bg-transparent font-medium tabular-nums text-foreground placeholder:text-muted outline-none disabled:cursor-not-allowed",
                inputTextSize),
            OnInput = e => HandlePhoneInput(e.Value, country),
            OnBlur = _ =>
            {
                if (_typedDigits.Length > 0 && !_touched.Peek())
                {
                    _touched.Value = true;
                }
            },
        };
        input.Attributes["data-slot"] = "arc-phone-input-control";
        if (IsRequired) input.Attributes["aria-required"] = "true";
        if (!string.IsNullOrEmpty(validationError)) input.Attributes["aria-invalid"] = "true";

        var editorChildren = new NodeList(2);
        var guideNode = PhoneInputGuide.Build(formatted, guideText, ShowFormatGuide && !Disabled, Size);
        if (guideNode is not null)
        {
            editorChildren.Add(guideNode);
        }
        editorChildren.Add(input);

        var editorWrap = new Div
        {
            Class = "relative flex h-full min-w-0 flex-1 items-center overflow-hidden",
            Children = editorChildren,
        };

        // Suffix: optional clear button + valid checkmark badge
        var suffixChildren = new NodeList(2);
        if (ShowClearButton && !Disabled && !ReadOnly && nationalDigits.Length > 0)
        {
            var clearBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex size-5 shrink-0 items-center justify-center rounded-pill border-0 bg-surface-muted/80 p-0 text-secondary hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    motion == ArcMotionLevel.Off ? null : "transition-colors duration-100"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    ClearPhoneNumber(country);
                },
                Children = [ArcParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
            };
            clearBtn.Attributes["type"] = "button";
            clearBtn.Attributes["aria-label"] = ClearNumberLabel;
            clearBtn.Attributes["data-slot"] = "arc-phone-clear";
            suffixChildren.Add(clearBtn);
        }

        if (status == PhoneNumberStatus.Valid)
        {
            string validAnim = motion switch
            {
                ArcMotionLevel.Full => "transition-transform duration-150 ease-out",
                ArcMotionLevel.Reduced => "transition-opacity duration-100",
                _ => "",
            };
            var badge = new Span
            {
                Class = ArcParts.Cn(
                    "inline-flex size-5 shrink-0 items-center justify-center rounded-pill bg-success-subtle text-success",
                    validAnim),
                Children = [ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")],
            };
            badge.Attributes["data-slot"] = "arc-phone-valid";
            badge.Attributes["aria-hidden"] = "true";
            suffixChildren.Add(badge);
        }

        Node? suffix = suffixChildren.Count switch
        {
            0 => null,
            1 => suffixChildren[0],
            _ => new Div { Class = "flex shrink-0 items-center gap-1.5", Children = suffixChildren },
        };

        var frame = new FieldFrame
        {
            Size = Size,
            Invalid = !string.IsNullOrEmpty(validationError),
            Disabled = Disabled,
            ReadOnly = ReadOnly,
            FocusActive = pickerOpen,
            Prefix = countryTrigger,
            Suffix = suffix,
            OnPointerDown = e =>
            {
                if (Disabled || e.DefaultPrevented) return;
                if (e.Target is not null && !string.Equals(e.Target.Tag, "button", StringComparison.OrdinalIgnoreCase))
                {
                    _inputRef.Current?.Focus();
                }
            },
            Children = [editorWrap],
        };

        // Polite live region for assistive technology
        string liveText = _announcement.Value;
        if (string.IsNullOrEmpty(liveText) && status == PhoneNumberStatus.Valid)
        {
            liveText = $"Valid {country.Name} number";
        }
        var liveRegion = new Span(liveText)
        {
            Class = "sr-only",
        };
        liveRegion.Attributes["role"] = "status";
        liveRegion.Attributes["aria-live"] = "polite";
        liveRegion.Attributes["data-slot"] = "arc-phone-live";

        // Description is hidden while a validation/error message is shown (matching AtomUI.Arc)
        string? effectiveDescription = string.IsNullOrEmpty(validationError) ? Description : null;

        Node body = string.IsNullOrEmpty(Label) && string.IsNullOrEmpty(effectiveDescription) && string.IsNullOrEmpty(validationError)
            ? frame
            : new Field
            {
                Label = Label,
                Description = effectiveDescription,
                ErrorMessage = validationError,
                Size = Size,
                Children = [frame],
            };

        var root = ArcParts.Style(
            new Div
            {
                Children = [body, liveRegion],
            },
            "arc-phone-input",
            "relative w-full",
            Class,
            Rest);
        root.Attributes["data-slot"] = "arc-phone-input";
        root.Attributes["data-country"] = country.Iso;
        root.Attributes["data-status"] = status.ToString().ToLowerInvariant();
        root.Attributes["data-open"] = pickerOpen ? "true" : "false";
        root.Attributes["data-motion"] = motion.ToString().ToLowerInvariant();
        return root;
    }

    private Node BuildCountryPicker(PhoneCountry active, string nationalDigits, bool open, string query, ArcMotionLevel motion)
    {
        string chevronClass = ArcParts.Cn(
            "size-3.5 text-muted pointer-events-none",
            motion == ArcMotionLevel.Off ? null : "transition-transform duration-150",
            open ? "rotate-180" : null);

        var trigger = new UIButton
        {
            Ref = _triggerRef,
            Disabled = Disabled || ReadOnly,
            AriaLabel = $"Country, {active.Name} +{active.Dial}",
            Class = ArcParts.Cn(
                "inline-flex h-7 items-center gap-1.5 rounded-[10px] border-r border-border-subtle pr-2.5 pl-1 text-xs font-medium text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                motion == ArcMotionLevel.Off ? null : "transition-colors duration-100",
                Disabled || ReadOnly ? "cursor-default" : "hover:bg-surface-muted cursor-pointer"),
            OnClick = e =>
            {
                e.StopPropagation();
                if (Disabled || ReadOnly) return;
                if (open)
                {
                    ClosePicker();
                }
                else
                {
                    OpenPicker("");
                }
            },
            OnKeyDown = e => OnTriggerKeyDown(e, open),
            Children =
            [
                new Span(active.Flag) { Class = "inline-flex w-5 justify-center text-[15px] leading-none" },
                new Span("+" + active.Dial) { Class = "tabular-nums text-secondary" },
                ArcParts.Glyph(ArcIcons.ChevronDown, chevronClass),
            ],
        };
        trigger.Attributes["type"] = "button";
        trigger.Attributes["data-slot"] = "arc-phone-country-trigger";
        trigger.Attributes["aria-haspopup"] = "listbox";
        trigger.Attributes["aria-expanded"] = open ? "true" : "false";

        var popupChildren = new NodeList(2);
        if (open)
        {
            var searchInput = new UIInput
            {
                Ref = _searchRef,
                Value = query,
                Placeholder = SearchPlaceholder,
                Class = "h-9 min-w-0 flex-1 border-0 bg-transparent text-[13px] text-foreground placeholder:text-muted outline-none",
                OnInput = e => HandleSearchInput(e.Value),
                OnKeyDown = e => OnSearchKeyDown(e, nationalDigits),
            };
            searchInput.Attributes["data-slot"] = "arc-phone-country-search";
            searchInput.Attributes["role"] = "combobox";
            searchInput.Attributes["aria-label"] = SearchLabel;
            searchInput.Attributes["aria-expanded"] = "true";

            var searchRowChildren = new NodeList(4)
            {
                ArcParts.Glyph(ArcIcons.Search, "size-4 shrink-0 text-muted pointer-events-none"),
                searchInput,
            };

            if (query.Length > 0)
            {
                var clearSearchBtn = new UIButton
                {
                    Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-pill border-0 bg-surface-muted/80 p-0 text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        HandleSearchInput("");
                        _searchRef.Current?.Focus();
                    },
                    Children = [ArcParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
                };
                clearSearchBtn.Attributes["type"] = "button";
                clearSearchBtn.Attributes["aria-label"] = ClearSearchLabel;
                clearSearchBtn.Attributes["data-slot"] = "arc-phone-search-clear";
                searchRowChildren.Add(clearSearchBtn);
            }

            var closeBtn = new UIButton
            {
                Class = "inline-flex size-7 shrink-0 items-center justify-center rounded-pill border-0 bg-transparent p-0 text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none",
                OnClick = e =>
                {
                    e.StopPropagation();
                    ClosePicker();
                    _triggerRef.Current?.Focus();
                },
                Children = [ArcParts.Glyph(ArcIcons.ChevronDown, "size-3.5 rotate-180 pointer-events-none")],
            };
            closeBtn.Attributes["type"] = "button";
            closeBtn.Attributes["aria-label"] = CloseListLabel;
            closeBtn.Attributes["data-slot"] = "arc-phone-picker-close";
            searchRowChildren.Add(closeBtn);

            popupChildren.Add(new Div
            {
                Class = "flex items-center gap-2 border-b border-border-subtle px-3 py-1",
                Children = searchRowChildren,
            });

            string emptyMsg = string.Format(CultureInfo.InvariantCulture, NoMatchesTextFormat, query.Trim());

            var virtualList = new PhoneCountryVirtualList
            {
                Layout = _layout,
                HighlightSync = _rowHighlightSync,
                WindowTick = _windowTick,
                ActiveTick = _activeTick,
                GetScrollTop = () => _scrollTop,
                GetActiveRow = () => _activeRow,
                SelectedCountry = active,
                EmptyMessage = emptyMsg,
                OnRowHover = row => SetActiveRow(row, scrollIntoView: false),
                OnRowPick = row => PickCountryRow(row, nationalDigits),
                OnRenderedCountChanged = count => _renderedOptionCount = count,
            };

            var scrollViewport = new Div
            {
                Ref = _listScrollRef,
                ScrollController = _scrollController,
                Class = "max-h-[280px] w-[300px] overflow-y-auto overflow-x-hidden overscroll-contain p-1.5",
                OnScroll = OnListScroll,
                Children = [virtualList],
            };
            scrollViewport.Attributes["data-slot"] = "arc-phone-country-list";
            scrollViewport.Attributes["role"] = "listbox";
            scrollViewport.Attributes["aria-label"] = ListLabel;
            popupChildren.Add(scrollViewport);
        }

        string popupAnim = motion switch
        {
            ArcMotionLevel.Full => "animate-arc-menu-in",
            ArcMotionLevel.Reduced => "transition-opacity duration-100",
            _ => "",
        };

        var content = new PopoverPrimitive.Content
        {
            Side = Side.Bottom,
            Align = PopperAlign.Start,
            SideOffset = 6,
            Class = ArcParts.Cn(
                "z-50 rounded-[18px] border border-border bg-surface-raised shadow-floating outline-none overflow-hidden",
                popupAnim),
            Attributes = new AttributeDictionary { ["data-slot"] = "arc-phone-picker-popup" },
            Children = popupChildren,
        };

        return new PopoverPrimitive.Root
        {
            Open = open,
            OnOpenChange = next =>
            {
                if (next) OpenPicker("");
                else ClosePicker();
            },
            Children =
            [
                new PopoverPrimitive.Anchor { Children = [trigger] },
                new PopoverPrimitive.Portal { Children = [content] },
            ],
        };
    }

    // ---- Event Handlers ----

    private void OnTriggerKeyDown(KeyEvent e, bool open)
    {
        if (Disabled || ReadOnly) return;

        if (!open && (string.Equals(e.Key, "ArrowDown", StringComparison.Ordinal) ||
                      string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal)))
        {
            e.PreventDefault();
            OpenPicker("");
            return;
        }

        if (!open &&
            (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) == 0 &&
            e.Key is { Length: 1 } k &&
            k != " " &&
            !char.IsControl(k[0]))
        {
            e.PreventDefault();
            OpenPicker(k);
        }
    }

    private void HandleSearchInput(string next)
    {
        string value = next ?? "";
        _search.Value = value;
        _scrollTop = 0.0;
        _renderedFirst = -1;
        _renderedLast = -1;
        _scrollController.JumpTo(0, 0);

        EnsureLayout(value, EffectivePreferred());
        _activeRow = _layout.RowCount > 0 ? 0 : -1;
        _activeKey = _activeRow >= 0 ? _layout.KeyAt(_activeRow) : null;
        _activeTick.Value = _activeTick.Peek() + 1;
        _windowTick.Value = _windowTick.Peek() + 1;

        string trimmed = value.Trim();
        if (trimmed.Length == 0)
        {
            _announcement.Value = "";
        }
        else if (_filteredCount == 0)
        {
            _announcement.Value = "No matches";
        }
        else
        {
            _announcement.Value = _filteredCount == 1
                ? "1 country"
                : _filteredCount.ToString(CultureInfo.InvariantCulture) + " countries";
        }
    }

    private void OnSearchKeyDown(KeyEvent e, string nationalDigits)
    {
        int rows = _layout.RowCount;
        int at = _activeRow >= 0 && _activeRow < rows ? _activeRow : (rows > 0 ? 0 : -1);

        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                if (rows > 0) SetActiveRow(Math.Min(rows - 1, at + 1), scrollIntoView: true);
                break;
            case "ArrowUp":
                e.PreventDefault();
                if (rows > 0) SetActiveRow(Math.Max(0, at - 1), scrollIntoView: true);
                break;
            case "PageDown":
                e.PreventDefault();
                if (rows > 0) SetActiveRow(Math.Min(rows - 1, at + PageStep), scrollIntoView: true);
                break;
            case "PageUp":
                e.PreventDefault();
                if (rows > 0) SetActiveRow(Math.Max(0, at - PageStep), scrollIntoView: true);
                break;
            case "Home" when _search.Peek().Length == 0:
                e.PreventDefault();
                if (rows > 0) SetActiveRow(0, scrollIntoView: true);
                break;
            case "End" when _search.Peek().Length == 0:
                e.PreventDefault();
                if (rows > 0) SetActiveRow(rows - 1, scrollIntoView: true);
                break;
            case "Enter":
                e.PreventDefault();
                if (at >= 0) PickCountryRow(at, nationalDigits);
                break;
            case "Escape":
                e.PreventDefault();
                ClosePicker();
                _triggerRef.Current?.Focus();
                break;
            case "Tab":
                e.PreventDefault();
                ClosePicker();
                if (e.Modifiers.HasFlag(KeyModifiers.Shift)) _triggerRef.Current?.Focus();
                else _inputRef.Current?.Focus();
                break;
        }
    }

    private void OnListScroll(ScrollEvent e)
    {
        double nextTop = Math.Max(0.0, e.Offset.Y);
        _scrollTop = nextTop;
        var (first, last) = _layout.VisibleItemRange(nextTop, PhoneCountryListLayout.ListMaxHeight);
        if (first != _renderedFirst || last != _renderedLast)
        {
            _renderedFirst = first;
            _renderedLast = last;
            _windowTick.Value = _windowTick.Peek() + 1;
        }
    }

    private void SetActiveRow(int row, bool scrollIntoView)
    {
        if (row < 0 || row >= _layout.RowCount) return;
        if (_activeRow != row)
        {
            int prevRow = _activeRow;
            _activeRow = row;
            _activeKey = _layout.KeyAt(row);
            _rowHighlightSync.UpdateActiveRow(prevRow, row, _layout);
        }
        if (scrollIntoView)
        {
            ScrollRowIntoView(row);
        }
    }

    private void ScrollRowIntoView(int row)
    {
        if (row < 0 || row >= _layout.RowCount) return;
        const double pad = 6.0;
        double top = _layout.RowTop(row);
        double bottom = _layout.RowBottom(row);
        double viewHeight = PhoneCountryListLayout.ListMaxHeight;
        double nextTop = _scrollTop;

        if (top < nextTop + pad)
        {
            nextTop = Math.Max(0.0, top - pad);
        }
        else if (bottom > nextTop + viewHeight - pad)
        {
            nextTop = Math.Max(0.0, bottom - viewHeight + pad);
        }

        if (Math.Abs(nextTop - _scrollTop) > 0.5)
        {
            _scrollTop = nextTop;
            _scrollController.JumpTo(0, nextTop);
            var (first, last) = _layout.VisibleItemRange(nextTop, viewHeight);
            if (first != _renderedFirst || last != _renderedLast)
            {
                _renderedFirst = first;
                _renderedLast = last;
                _windowTick.Value = _windowTick.Peek() + 1;
            }
        }
    }

    private void PickCountryRow(int row, string nationalDigits)
    {
        var picked = _layout.CountryAt(row);
        if (picked is null) return;

        string oldE164 = _lastKnownE164;
        bool countryChanged = !string.Equals(picked.Iso, _selectedCountry.Iso, StringComparison.OrdinalIgnoreCase);

        _pickerOpen.Value = false;
        _search.Value = "";

        if (countryChanged)
        {
            string cappedDigits = PhoneNumbers.CapDigits(picked, nationalDigits);
            string nextE164 = cappedDigits.Length > 0 ? PhoneNumbers.ToE164(picked, cappedDigits) : "";
            _typedDigits = cappedDigits;
            _lastKnownIso = picked.Iso;
            _lastKnownE164 = nextE164;
            _selectedCountry = picked;

            _country.Set(picked.Iso);
            if (cappedDigits.Length > 0 || oldE164.Length > 0)
            {
                _value.Set(nextE164);
            }

            _announcement.Value = $"{picked.Name}, +{picked.Dial}";
            EmitRichChange(oldE164, nextE164, picked, cappedDigits);
        }

        _inputRef.Current?.Focus();
    }

    private void HandlePhoneInput(string raw, PhoneCountry activeCountry)
    {
        if (Disabled || ReadOnly) return;

        string text = raw ?? "";
        string trimmedStart = text.TrimStart();

        // Typing "+" alone jumps into the picker seeded with a calling-code search (AtomUI.Arc fidelity)
        if (string.Equals(trimmedStart, "+", StringComparison.Ordinal))
        {
            OpenPicker("+");
            return;
        }

        // Pasted or typed international number ("+44...", "0044...", "+1416...") auto-detects country
        if (text.Contains('+') || (trimmedStart.StartsWith("00", StringComparison.Ordinal) && PhoneNumbers.DigitsOnly(text).Length > 6))
        {
            int plusIdx = text.IndexOf('+');
            string parseSource = plusIdx >= 0 ? text.Substring(plusIdx) : trimmedStart;
            var parsed = PhoneNumbers.Parse(parseSource, _index.SortedCountries);
            if (parsed is { National.Length: > 0 } match)
            {
                string oldE164 = _lastKnownE164;
                string capped = match.National;
                string nextE164 = PhoneNumbers.ToE164(match.Country, capped);
                bool switched = !string.Equals(match.Country.Iso, activeCountry.Iso, StringComparison.OrdinalIgnoreCase);

                _typedDigits = capped;
                _lastKnownIso = match.Country.Iso;
                _lastKnownE164 = nextE164;
                _selectedCountry = match.Country;

                if (switched)
                {
                    _country.Set(match.Country.Iso);
                    _announcement.Value = $"Country set to {match.Country.Name}";
                }
                _value.Set(nextE164);
                EmitRichChange(oldE164, nextE164, match.Country, capped);
                return;
            }
        }

        string digits = PhoneNumbers.DigitsOnly(text);
        int trunkLen = PhoneNumbers.SplitTrunk(activeCountry, digits).Trunk.Length;
        int cap = trunkLen + activeCountry.MaxLength + 2;
        if (digits.Length > cap)
        {
            digits = digits.Substring(0, cap);
        }

        string prevE164 = _lastKnownE164;
        string e164 = PhoneNumbers.ToE164(activeCountry, digits);
        _typedDigits = digits;
        _lastKnownIso = activeCountry.Iso;
        _lastKnownE164 = e164;

        _value.Set(e164);
        EmitRichChange(prevE164, e164, activeCountry, digits);
    }

    private void ClearPhoneNumber(PhoneCountry activeCountry)
    {
        string prevE164 = _lastKnownE164;
        _typedDigits = "";
        _lastKnownE164 = "";
        _touched.Value = false;
        _value.Set("");
        EmitRichChange(prevE164, "", activeCountry, "");
        _inputRef.Current?.Focus();
    }

    private void EmitRichChange(string oldE164, string newE164, PhoneCountry country, string nationalDigits)
    {
        if (OnValueChanged is null) return;
        string formatted = PhoneNumbers.FormatNational(country, nationalDigits);
        var status = PhoneNumbers.GetStatus(country, nationalDigits);
        OnValueChanged(new PhoneInputValueChangedInfo(oldE164, newE164, country, formatted, status));
    }

    // ---- Pool & Layout Caching ----

    private IReadOnlyList<string> EffectivePreferred() => PreferredCountries ?? s_defaultPreferred;

    private void EnsureIndex()
    {
        var countriesProp = Countries;
        if (ReferenceEquals(countriesProp, _cachedCountriesProp)) return;

        _cachedCountriesProp = countriesProp;
        if (countriesProp is null || countriesProp.Count == 0)
        {
            _index = PhoneCountrySearchIndex.Default;
            return;
        }

        var subset = new List<PhoneCountry>(countriesProp.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < countriesProp.Count; i++)
        {
            var found = PhoneNumbers.Find(countriesProp[i]);
            if (found is not null && seen.Add(found.Iso))
            {
                subset.Add(found);
            }
        }
        _index = subset.Count > 0 ? new PhoneCountrySearchIndex(subset) : PhoneCountrySearchIndex.Default;
    }

    private void EnsureLayout(string query, IReadOnlyList<string> preferred)
    {
        if (ReferenceEquals(_builtIndex, _index) &&
            string.Equals(_builtQuery, query, StringComparison.Ordinal) &&
            ReferenceEquals(_builtPreferred, preferred) &&
            string.Equals(_builtSuggestedLabel, SuggestedLabel, StringComparison.Ordinal) &&
            string.Equals(_builtAllLabel, AllCountriesLabel, StringComparison.Ordinal))
        {
            return;
        }

        _builtIndex = _index;
        _builtQuery = query;
        _builtPreferred = preferred;
        _builtSuggestedLabel = SuggestedLabel;
        _builtAllLabel = AllCountriesLabel;

        var sections = _index.BuildSections(query, preferred, SuggestedLabel, AllCountriesLabel, out int matches);
        _filteredCount = matches;
        _layout.Rebuild(sections);

        int keyIdx = _layout.IndexOfKey(_activeKey);
        if (keyIdx >= 0)
        {
            _activeRow = keyIdx;
        }
        else
        {
            _activeRow = _layout.RowCount > 0 ? 0 : -1;
            _activeKey = _activeRow >= 0 ? _layout.KeyAt(_activeRow) : null;
        }
    }

    private static string ExtractNationalDigits(string e164, PhoneCountry country)
    {
        if (string.IsNullOrEmpty(e164)) return "";
        string digits = PhoneNumbers.DigitsOnly(e164);
        if (e164.StartsWith('+') && digits.StartsWith(country.Dial, StringComparison.Ordinal))
        {
            return digits.Substring(country.Dial.Length);
        }
        return digits;
    }
}

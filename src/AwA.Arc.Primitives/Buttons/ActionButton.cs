using System;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.Threading;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Execution feedback state for <see cref="ActionButton"/>.</summary>
public enum ActionButtonState
{
    Idle,
    Loading,
    Success,
    Error,
}

/// <summary>
/// Arc asynchronous action button with P4 per-character <see cref="TextMorph"/>, P5 <see cref="ArcSpringWidth"/>
/// morphing, directional arrow/glyph swap (<see cref="ArcBlurSwap"/>), and P15 <see cref="ArcStrokeDraw"/> check.
/// </summary>
public sealed partial class ActionButton : Component
{
    private const string CheckPathData = "M4 12l5 5L20 6";

    private ControllableState<ActionButtonState> _state => field ??= new();
    private ActionButtonState _previousState = ActionButtonState.Idle;
    private IDisposable? _resetTimer;
    private int _generation;
    private bool _unmounted;

    public ActionButtonState? State { get; set; }
    public ActionButtonState DefaultState { get; set; } = ActionButtonState.Idle;
    public Action<ActionButtonState>? StateChanged { get; set; }
    public Action? OnAction { get; set; }
    public Func<Task>? OnActionAsync { get; set; }
    public int FeedbackDurationMs { get; set; } = 2400;
    public string? Label { get; set; }
    public string? LoadingLabel { get; set; }
    public string? SuccessLabel { get; set; }
    public string? ErrorLabel { get; set; }
    public SvgDocument? Icon { get; set; }
    public ButtonVariant Variant { get; set; } = ButtonVariant.Primary;
    public ControlSize Size { get; set; } = ControlSize.Medium;
    public bool Disabled { get; set; }
    public string? Class { get; set; }
    public Ref<Element>? Ref { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _unmounted = false;
        var tokens = ArcThemeManager.Tokens;
        ActionButtonState current = _state.Sync(State, DefaultState, StateChanged);
        ActionButtonState prev = _previousState;
        _previousState = current;

        bool isLoading = current == ActionButtonState.Loading;
        bool useTrailingArrow = Icon is null;

        ButtonVariant effectiveVariant = current == ActionButtonState.Error
            ? ButtonVariant.Danger
            : Variant;

        string? stateClass = current switch
        {
            ActionButtonState.Error => "border-danger text-danger animate-arc-limit-shake",
            ActionButtonState.Loading => "cursor-progress",
            _ => null,
        };

        float glyphPx = Size switch
        {
            ControlSize.Small => 14f,
            ControlSize.Large => 18f,
            _ => 16f,
        };

        string glyphSizeClass = Size switch
        {
            ControlSize.Small => "size-3.5 shrink-0 pointer-events-none",
            ControlSize.Large => "size-[18px] shrink-0 pointer-events-none",
            _ => "size-4 shrink-0 pointer-events-none",
        };

        string gapClass = Size switch
        {
            ControlSize.Small => "gap-1.5",
            ControlSize.Large => "gap-2.5",
            _ => "gap-2",
        };

        Node? glyphContent = current switch
        {
            ActionButtonState.Loading => ArcParts.Glyph(ArcIcons.LoaderCircle, glyphSizeClass + " animate-arc-spin"),
            ActionButtonState.Success => new ArcStrokeDraw
            {
                Key = "action-check",
                PathData = CheckPathData,
                Size = glyphPx,
                StrokeWidth = 2.0f,
                StrokeColor = effectiveVariant == ButtonVariant.Primary ? tokens.Background : tokens.Success,
                Spring = ArcSpring.Snappy,
            },
            ActionButtonState.Error => ArcParts.Glyph(ArcIcons.CircleAlert, glyphSizeClass),
            _ => useTrailingArrow
                ? ArcParts.Glyph(ArcIcons.ArrowRight, glyphSizeClass)
                : ArcParts.Glyph(Icon!, glyphSizeClass),
        };

        ArcSwapMode glyphSwapMode = useTrailingArrow
            ? current == ActionButtonState.Idle
                ? ArcSwapMode.ArrowIn
                : prev == ActionButtonState.Idle
                    ? ArcSwapMode.ArrowOut
                    : ArcSwapMode.Pop
            : ArcSwapMode.Pop;

        var glyphSlot = new ArcBlurSwap
        {
            ContentKey = current.ToString(),
            Mode = glyphSwapMode,
            Class = Size switch
            {
                ControlSize.Small => "size-3.5 shrink-0",
                ControlSize.Large => "size-[18px] shrink-0",
                _ => "size-4 shrink-0",
            },
            Content = glyphContent,
        };

        string? text = current switch
        {
            ActionButtonState.Loading => LoadingLabel ?? Label,
            ActionButtonState.Success => SuccessLabel ?? Label,
            ActionButtonState.Error => ErrorLabel ?? Label,
            _ => Label,
        };

        var innerChildren = new NodeList();
        if (!useTrailingArrow)
        {
            innerChildren.Add(glyphSlot);
        }

        if (!string.IsNullOrEmpty(text))
        {
            innerChildren.Add(new TextMorph
            {
                Text = text,
                Matching = TextMorphMatching.PrefixSuffix,
            });
        }
        else if (Children is not null)
        {
            innerChildren.AddRange(Children);
        }

        if (useTrailingArrow)
        {
            innerChildren.Add(glyphSlot);
        }

        var row = new Span
        {
            Class = ArcParts.Cn("inline-flex items-center justify-center whitespace-nowrap", gapClass),
            Children = innerChildren,
        };

        var widthSpring = new ArcSpringWidth
        {
            ContentKey = $"{current}:{text ?? ""}",
            Spring = ArcSpring.Morph,
            Children = [row],
        };

        var attrs = new AttributeDictionary(Rest);
        attrs["data-action-state"] = current switch
        {
            ActionButtonState.Loading => "loading",
            ActionButtonState.Success => "success",
            ActionButtonState.Error => "error",
            _ => "idle",
        };
        if (isLoading)
        {
            attrs["aria-busy"] = "true";
            attrs["aria-disabled"] = "true";
            attrs["data-loading"] = "true";
        }

        return new Button
        {
            Variant = effectiveVariant,
            Size = Size,
            IsLoading = false, // ActionButton displays inline morphing label + spinner directly
            IsPressScaleEnabled = !isLoading,
            Disabled = Disabled,
            Ref = Ref,
            Class = ArcParts.Cn(stateClass, Class),
            OnClick = HandleClick,
            Children = [widthSpring],
            Rest = attrs,
        };
    }

    protected override void OnUnmount()
    {
        _unmounted = true;
        _generation++;
        _resetTimer?.Dispose();
        _resetTimer = null;
    }

    private void HandleClick(PointerEvent e)
    {
        if (Disabled || e.DefaultPrevented || _state.Value == ActionButtonState.Loading)
        {
            return;
        }

        _resetTimer?.Dispose();
        _resetTimer = null;

        if (OnActionAsync is { } asyncAction)
        {
            int gen = ++_generation;
            _state.Set(ActionButtonState.Loading);
            IDispatcher? dispatcher = Root?.Host?.Dispatcher ?? Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
            _ = ExecuteAsync(asyncAction, gen, dispatcher);
            return;
        }

        if (OnAction is { } syncAction)
        {
            int gen = ++_generation;
#pragma warning disable CA1031
            try
            {
                syncAction();
                FinishState(gen, ActionButtonState.Success);
            }
            catch (Exception)
            {
                FinishState(gen, ActionButtonState.Error);
            }
#pragma warning restore CA1031
        }
    }

    private async Task ExecuteAsync(Func<Task> action, int generation, IDispatcher? dispatcher)
    {
        ActionButtonState result;
#pragma warning disable CA1031
        try
        {
            if (action() is { } task)
            {
                await task.ConfigureAwait(false);
            }
            result = ActionButtonState.Success;
        }
        catch (Exception)
        {
            result = ActionButtonState.Error;
        }
#pragma warning restore CA1031

        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.Post(() => FinishState(generation, result));
        }
        else
        {
            FinishState(generation, result);
        }
    }

    private void FinishState(int generation, ActionButtonState next)
    {
        if (_unmounted || generation != _generation)
        {
            return;
        }

        _state.Set(next);

        if (!_state.IsControlled && FeedbackDurationMs > 0 && Root?.Clock is { } clock)
        {
            _resetTimer?.Dispose();
            _resetTimer = clock.Schedule(TimeSpan.FromMilliseconds(FeedbackDurationMs), () =>
            {
                _resetTimer = null;
                if (!_unmounted && generation == _generation)
                {
                    _state.Set(ActionButtonState.Idle);
                }
            });
        }
    }
}

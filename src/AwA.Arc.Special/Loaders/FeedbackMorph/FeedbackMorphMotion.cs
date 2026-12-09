using System;
using System.Collections.Generic;
using AwA.Arc.Motion;

namespace AwA.Arc.Special;

/// <summary>
/// Pure, zero-allocation animation engine driving every continuous spring, tween, stagger, highlight glide,
/// empty-send nudge, send-button busy swap, stroke-drawn check, and blur-swap channel of <see cref="FeedbackMorph"/>.
/// </summary>
internal sealed class FeedbackMorphMotionEngine
{
    internal sealed class FaceChannel
    {
        public double Opacity = 1.0;
        public double Blur;
        public double Scale = 1.0;
        public bool Active;
        public bool Visible;
        public bool Exiting;

        public double DelayLeft;
        public double FadeElapsed;
        public double FadeDuration;
        public double FadeFrom;
        public double FadeTo;
        public bool Fading;

        public double BlurFrom;
        public double BlurTo;
        public double BlurElapsed;
        public double BlurDuration;
        public bool Blurring;

        public double ScaleTarget = 1.0;
        public double ScaleVel;
        public double ScaleFrom = 1.0;
        public double ScaleElapsed;
        public double ScaleDuration;
        public bool ScaleSpringing;
        public bool ScaleTweening;

        public void Jump(bool shown)
        {
            Active = shown;
            Visible = shown;
            Exiting = false;
            Opacity = shown ? 1.0 : 0.0;
            Blur = 0.0;
            Scale = 1.0;
            ScaleTarget = 1.0;
            ScaleVel = 0.0;
            DelayLeft = 0.0;
            Fading = false;
            Blurring = false;
            ScaleSpringing = false;
            ScaleTweening = false;
        }

        public void StartEnter(ArcMotionLevel motion, double delaySec, bool scaleIn)
        {
            bool fresh = !Visible;
            Active = true;
            Visible = true;
            Exiting = false;

            if (motion == ArcMotionLevel.Off)
            {
                Jump(true);
                return;
            }

            if (motion == ArcMotionLevel.Reduced)
            {
                Scale = 1.0;
                ScaleTarget = 1.0;
                ScaleVel = 0.0;
                ScaleSpringing = false;
                ScaleTweening = false;
                Blur = 0.0;
                Blurring = false;
                DelayLeft = 0.0;
                if (fresh) Opacity = 0.0;
                FadeFrom = Opacity;
                FadeTo = 1.0;
                FadeElapsed = 0.0;
                FadeDuration = FeedbackMorphTokens.ReducedFadeSec;
                Fading = true;
                return;
            }

            DelayLeft = Math.Max(0.0, delaySec);
            if (fresh)
            {
                Opacity = 0.0;
                Blur = FeedbackMorphTokens.FaceBlurPx;
                Scale = scaleIn ? FeedbackMorphTokens.FaceScale : 1.0;
                ScaleVel = 0.0;
            }
            FadeFrom = Opacity;
            FadeTo = 1.0;
            FadeElapsed = 0.0;
            FadeDuration = FeedbackMorphTokens.FadeSec;
            Fading = true;

            BlurFrom = Blur;
            BlurTo = 0.0;
            BlurElapsed = 0.0;
            BlurDuration = FeedbackMorphTokens.FadeSec;
            Blurring = true;

            ScaleTarget = 1.0;
            ScaleTweening = false;
            ScaleSpringing = Math.Abs(Scale - 1.0) > 0.001 || Math.Abs(ScaleVel) > 0.01;
        }

        public void StartExit(ArcMotionLevel motion, double exitDurationSec)
        {
            Active = false;
            if (!Visible || motion == ArcMotionLevel.Off)
            {
                Jump(false);
                return;
            }

            Exiting = true;
            DelayLeft = 0.0;
            double dur = motion == ArcMotionLevel.Full
                ? Math.Max(0.001, exitDurationSec)
                : FeedbackMorphTokens.QuickFadeSec;

            FadeFrom = Opacity;
            FadeTo = 0.0;
            FadeElapsed = 0.0;
            FadeDuration = dur;
            Fading = true;

            if (motion == ArcMotionLevel.Full)
            {
                BlurFrom = Blur;
                BlurTo = FeedbackMorphTokens.FaceBlurPx;
                BlurElapsed = 0.0;
                BlurDuration = dur;
                Blurring = true;

                ScaleFrom = Scale;
                ScaleTarget = FeedbackMorphTokens.FaceScale;
                ScaleElapsed = 0.0;
                ScaleDuration = dur;
                ScaleSpringing = false;
                ScaleTweening = true;
            }
            else
            {
                Blur = 0.0;
                Blurring = false;
                Scale = 1.0;
                ScaleSpringing = false;
                ScaleTweening = false;
            }
        }

        public bool Step(double dt)
        {
            if (!Visible) return false;

            if (DelayLeft > 0.0)
            {
                DelayLeft = Math.Max(0.0, DelayLeft - dt);
                return true;
            }

            bool moving = false;

            if (Fading)
            {
                FadeElapsed += dt;
                double raw = FadeDuration <= 0.0 ? 1.0 : Math.Clamp(FadeElapsed / FadeDuration, 0.0, 1.0);
                double eased = FeedbackMorphTokens.EaseStandard(raw);
                Opacity = FadeFrom + (FadeTo - FadeFrom) * eased;
                if (raw >= 1.0)
                {
                    Opacity = FadeTo;
                    Fading = false;
                }
                else
                {
                    moving = true;
                }
            }

            if (Blurring)
            {
                BlurElapsed += dt;
                double raw = BlurDuration <= 0.0 ? 1.0 : Math.Clamp(BlurElapsed / BlurDuration, 0.0, 1.0);
                double eased = FeedbackMorphTokens.EaseStandard(raw);
                Blur = BlurFrom + (BlurTo - BlurFrom) * eased;
                if (raw >= 1.0)
                {
                    Blur = BlurTo;
                    Blurring = false;
                }
                else
                {
                    moving = true;
                }
            }

            if (ScaleSpringing)
            {
                if (ArcSpecialParts.StepSpring(ref Scale, ref ScaleVel, ScaleTarget, dt, FeedbackMorphTokens.ShapeSpring))
                {
                    moving = true;
                }
                else
                {
                    ScaleSpringing = false;
                }
            }
            else if (ScaleTweening)
            {
                ScaleElapsed += dt;
                double raw = ScaleDuration <= 0.0 ? 1.0 : Math.Clamp(ScaleElapsed / ScaleDuration, 0.0, 1.0);
                double eased = FeedbackMorphTokens.EaseStandard(raw);
                Scale = ScaleFrom + (ScaleTarget - ScaleFrom) * eased;
                if (raw >= 1.0)
                {
                    Scale = ScaleTarget;
                    ScaleTweening = false;
                }
                else
                {
                    moving = true;
                }
            }

            if (Exiting && !Fading && Opacity <= 0.002)
            {
                Jump(false);
                return false;
            }

            return moving;
        }
    }

    internal sealed class RowStaggerChannel
    {
        public double Opacity = 1.0;
        public double Y;
        public double YVel;
        public double Blur;

        private double _delayLeft;
        private double _fadeElapsed;
        private bool _fading;
        private double _yTarget;
        private bool _ySpringing;
        private bool _yLeaving;
        private double _yLeaveFrom;
        private double _yLeaveTo;
        private double _yLeaveElapsed;

        public void Rest()
        {
            Opacity = 1.0;
            Y = 0.0;
            YVel = 0.0;
            Blur = 0.0;
            _delayLeft = 0.0;
            _fading = false;
            _ySpringing = false;
            _yLeaving = false;
        }

        public void PlayEnter(double delaySec, double startOffsetPx)
        {
            _delayLeft = Math.Max(0.0, delaySec);
            Opacity = 0.0;
            Blur = FeedbackMorphTokens.RowBlurPx;
            Y = startOffsetPx;
            YVel = 0.0;
            _yTarget = 0.0;
            _fadeElapsed = 0.0;
            _fading = true;
            _ySpringing = true;
            _yLeaving = false;
        }

        public void PlayLeave(double targetOffsetPx)
        {
            _delayLeft = 0.0;
            _fading = false;
            _ySpringing = false;
            _yLeaving = true;
            _yLeaveFrom = Y;
            _yLeaveTo = targetOffsetPx;
            _yLeaveElapsed = 0.0;
        }

        public bool Step(double dt)
        {
            if (_delayLeft > 0.0)
            {
                _delayLeft = Math.Max(0.0, _delayLeft - dt);
                return true;
            }

            bool moving = false;

            if (_fading)
            {
                _fadeElapsed += dt;
                double raw = Math.Clamp(_fadeElapsed / FeedbackMorphTokens.FadeSec, 0.0, 1.0);
                double p = FeedbackMorphTokens.EaseStandard(raw);
                Opacity = p;
                Blur = FeedbackMorphTokens.RowBlurPx * (1.0 - p);
                if (raw >= 1.0)
                {
                    Opacity = 1.0;
                    Blur = 0.0;
                    _fading = false;
                }
                else
                {
                    moving = true;
                }
            }

            if (_ySpringing)
            {
                if (ArcSpecialParts.StepSpring(ref Y, ref YVel, _yTarget, dt, FeedbackMorphTokens.ShapeSpring))
                {
                    moving = true;
                }
                else
                {
                    _ySpringing = false;
                }
            }
            else if (_yLeaving)
            {
                _yLeaveElapsed += dt;
                double raw = Math.Clamp(_yLeaveElapsed / FeedbackMorphTokens.QuickFadeSec, 0.0, 1.0);
                double p = FeedbackMorphTokens.EaseStandard(raw);
                Y = _yLeaveFrom + (_yLeaveTo - _yLeaveFrom) * p;
                if (raw >= 1.0)
                {
                    Y = _yLeaveTo;
                    _yLeaving = false;
                }
                else
                {
                    moving = true;
                }
            }

            return moving;
        }
    }

    internal sealed class MoodItemChannel
    {
        public double EnterOpacity = 1.0;
        public double EnterScale = 1.0;
        public double EnterScaleVel;
        public double SelectScale = 1.0;
        public double SelectScaleVel;
        public double Emphasis; // 0 = TextSecondary, 1 = Foreground (OKLab mix)

        private double _enterDelay;
        private double _enterFadeElapsed;
        private bool _enterFading;
        private bool _enterScaling;

        private double _selectTarget = 1.0;
        private bool _selectSpringing;

        private double _emphasisFrom;
        private double _emphasisTarget;
        private double _emphasisElapsed;
        private bool _emphasisAnimating;

        public double EffectiveScale => EnterScale * SelectScale;

        public void RestEntrance()
        {
            EnterOpacity = 1.0;
            EnterScale = 1.0;
            EnterScaleVel = 0.0;
            _enterDelay = 0.0;
            _enterFading = false;
            _enterScaling = false;
        }

        public void PlayEntrance(double delaySec)
        {
            _enterDelay = Math.Max(0.0, delaySec);
            EnterOpacity = 0.0;
            EnterScale = FeedbackMorphTokens.MoodEnterScale;
            EnterScaleVel = 0.0;
            _enterFadeElapsed = 0.0;
            _enterFading = true;
            _enterScaling = true;
        }

        public void SetVisualTarget(double selectScale, double emphasis, ArcMotionLevel motion)
        {
            if (motion != ArcMotionLevel.Full)
            {
                SelectScale = selectScale;
                SelectScaleVel = 0.0;
                _selectTarget = selectScale;
                _selectSpringing = false;

                if (motion == ArcMotionLevel.Off)
                {
                    Emphasis = emphasis;
                    _emphasisTarget = emphasis;
                    _emphasisAnimating = false;
                }
                else if (Math.Abs(_emphasisTarget - emphasis) > 0.001)
                {
                    _emphasisFrom = Emphasis;
                    _emphasisTarget = emphasis;
                    _emphasisElapsed = 0.0;
                    _emphasisAnimating = true;
                }
                return;
            }

            if (Math.Abs(_selectTarget - selectScale) > 0.001)
            {
                _selectTarget = selectScale;
                _selectSpringing = true;
            }

            if (Math.Abs(_emphasisTarget - emphasis) > 0.001)
            {
                _emphasisFrom = Emphasis;
                _emphasisTarget = emphasis;
                _emphasisElapsed = 0.0;
                _emphasisAnimating = true;
            }
        }

        public bool Step(double dt)
        {
            bool moving = false;

            if (_enterDelay > 0.0)
            {
                _enterDelay = Math.Max(0.0, _enterDelay - dt);
                moving = true;
            }
            else
            {
                if (_enterFading)
                {
                    _enterFadeElapsed += dt;
                    double raw = Math.Clamp(_enterFadeElapsed / FeedbackMorphTokens.FadeSec, 0.0, 1.0);
                    EnterOpacity = FeedbackMorphTokens.EaseStandard(raw);
                    if (raw >= 1.0)
                    {
                        EnterOpacity = 1.0;
                        _enterFading = false;
                    }
                    else
                    {
                        moving = true;
                    }
                }

                if (_enterScaling)
                {
                    if (ArcSpecialParts.StepSpring(ref EnterScale, ref EnterScaleVel, 1.0, dt, FeedbackMorphTokens.ShapeSpring))
                    {
                        moving = true;
                    }
                    else
                    {
                        _enterScaling = false;
                    }
                }
            }

            if (_selectSpringing)
            {
                if (ArcSpecialParts.StepSpring(ref SelectScale, ref SelectScaleVel, _selectTarget, dt, FeedbackMorphTokens.ShapeSpring))
                {
                    moving = true;
                }
                else
                {
                    _selectSpringing = false;
                }
            }

            if (_emphasisAnimating)
            {
                _emphasisElapsed += dt;
                double raw = Math.Clamp(_emphasisElapsed / FeedbackMorphTokens.ColorFadeSec, 0.0, 1.0);
                Emphasis = _emphasisFrom + (_emphasisTarget - _emphasisFrom) * FeedbackMorphTokens.EaseStandard(raw);
                if (raw >= 1.0)
                {
                    Emphasis = _emphasisTarget;
                    _emphasisAnimating = false;
                }
                else
                {
                    moving = true;
                }
            }

            return moving;
        }
    }

    internal sealed class WordRiseChannel
    {
        public double Opacity = 1.0;
        public double Y;
        public double YVel;
        public double Blur;

        private double _delayLeft;
        private double _fadeElapsed;
        private bool _fading;
        private bool _rising;

        public void Rest()
        {
            Opacity = 1.0;
            Y = 0.0;
            YVel = 0.0;
            Blur = 0.0;
            _delayLeft = 0.0;
            _fading = false;
            _rising = false;
        }

        public void Play(double delaySec)
        {
            _delayLeft = Math.Max(0.0, delaySec);
            Opacity = 0.0;
            Blur = FeedbackMorphTokens.WordBlurPx;
            Y = FeedbackMorphTokens.WordRisePx;
            YVel = 0.0;
            _fadeElapsed = 0.0;
            _fading = true;
            _rising = true;
        }

        public bool Step(double dt)
        {
            if (_delayLeft > 0.0)
            {
                _delayLeft = Math.Max(0.0, _delayLeft - dt);
                return true;
            }

            bool moving = false;
            if (_fading)
            {
                _fadeElapsed += dt;
                double raw = Math.Clamp(_fadeElapsed / FeedbackMorphTokens.FadeSec, 0.0, 1.0);
                double p = FeedbackMorphTokens.EaseStandard(raw);
                Opacity = p;
                Blur = FeedbackMorphTokens.WordBlurPx * (1.0 - p);
                if (raw >= 1.0)
                {
                    Opacity = 1.0;
                    Blur = 0.0;
                    _fading = false;
                }
                else
                {
                    moving = true;
                }
            }

            if (_rising)
            {
                if (ArcSpecialParts.StepSpring(ref Y, ref YVel, 0.0, dt, FeedbackMorphTokens.ShapeSpring))
                {
                    moving = true;
                }
                else
                {
                    _rising = false;
                }
            }

            return moving;
        }
    }

    internal sealed class BlurSwapChannel
    {
        public double InOpacity = 1.0;
        public double InY;
        public double InBlur;

        public double OutOpacity;
        public double OutY;
        public double OutBlur;
        public bool OutVisible;

        private double _inElapsed;
        private double _outElapsed;
        private bool _inRunning;
        private bool _outRunning;
        private bool _fullMotion;

        public void JumpRest()
        {
            InOpacity = 1.0;
            InY = 0.0;
            InBlur = 0.0;
            OutOpacity = 0.0;
            OutY = 0.0;
            OutBlur = 0.0;
            OutVisible = false;
            _inRunning = false;
            _outRunning = false;
        }

        public void Trigger(ArcMotionLevel motion, bool hasOutgoing)
        {
            if (motion == ArcMotionLevel.Off)
            {
                JumpRest();
                return;
            }

            _fullMotion = motion == ArcMotionLevel.Full;
            InOpacity = 0.0;
            InY = _fullMotion ? FeedbackMorphTokens.SwapOffsetPx : 0.0;
            InBlur = _fullMotion ? FeedbackMorphTokens.SwapBlurPx : 0.0;
            _inElapsed = 0.0;
            _inRunning = true;

            if (hasOutgoing)
            {
                OutVisible = true;
                OutOpacity = 1.0;
                OutY = 0.0;
                OutBlur = 0.0;
                _outElapsed = 0.0;
                _outRunning = true;
            }
            else
            {
                OutVisible = false;
                OutOpacity = 0.0;
                _outRunning = false;
            }
        }

        public bool Step(double dt)
        {
            bool moving = false;

            if (_inRunning)
            {
                _inElapsed += dt;
                double dur = _fullMotion ? FeedbackMorphTokens.SwapEnterSec : FeedbackMorphTokens.ReducedFadeSec;
                double raw = Math.Clamp(_inElapsed / dur, 0.0, 1.0);
                double p = FeedbackMorphTokens.EaseStandard(raw);
                InOpacity = p;
                InY = _fullMotion ? FeedbackMorphTokens.SwapOffsetPx * (1.0 - p) : 0.0;
                InBlur = _fullMotion ? FeedbackMorphTokens.SwapBlurPx * (1.0 - p) : 0.0;
                if (raw >= 1.0)
                {
                    InOpacity = 1.0;
                    InY = 0.0;
                    InBlur = 0.0;
                    _inRunning = false;
                }
                else
                {
                    moving = true;
                }
            }

            if (_outRunning)
            {
                _outElapsed += dt;
                double raw = Math.Clamp(_outElapsed / FeedbackMorphTokens.SwapExitSec, 0.0, 1.0);
                double p = FeedbackMorphTokens.EaseStandard(raw);
                OutOpacity = 1.0 - p;
                OutY = _fullMotion ? -3.0 * p : 0.0;
                OutBlur = _fullMotion ? FeedbackMorphTokens.SwapBlurPx * p : 0.0;
                if (raw >= 1.0)
                {
                    OutVisible = false;
                    OutOpacity = 0.0;
                    OutY = 0.0;
                    OutBlur = 0.0;
                    _outRunning = false;
                }
                else
                {
                    moving = true;
                }
            }

            return moving;
        }
    }

    // Surface size spring
    public double SurfaceWidth = 148.0;
    public double SurfaceHeight = FeedbackMorphTokens.PillHeight;
    public double TargetWidth = 148.0;
    public double TargetHeight = FeedbackMorphTokens.PillHeight;
    private double _widthVel;
    private double _heightVel;
    private bool _sizeInitialized;
    public bool IsSizeMoving { get; private set; }

    // Trigger press scale spring
    public double PressScale = 1.0;
    private double _pressTarget = 1.0;
    private double _pressVel;
    private bool _pressSpringing;

    // Shadow blend
    public FeedbackMorphState ShadowFromState = FeedbackMorphState.Closed;
    public FeedbackMorphState ShadowToState = FeedbackMorphState.Closed;
    public double ShadowProgress = 1.0;
    private double _shadowElapsed;
    private double _shadowDuration;
    private bool _shadowAnimating;

    // Faces
    public readonly FaceChannel TriggerFace = new();
    public readonly FaceChannel PanelFace = new();
    public readonly FaceChannel SentFace = new();

    // Panel 4 rows (Header, MoodBlock, Field, Actions)
    public readonly RowStaggerChannel[] Rows =
    [
        new RowStaggerChannel(),
        new RowStaggerChannel(),
        new RowStaggerChannel(),
        new RowStaggerChannel(),
    ];

    // Mood faces + gliding highlight + empty-send nudge
    public readonly List<MoodItemChannel> Moods = new();
    public double HighlightX;
    private double _highlightTargetX;
    private double _highlightXVel;
    private bool _highlightXSpringing;
    public double HighlightOpacity;
    private double _highlightOpFrom;
    private double _highlightOpTarget;
    private double _highlightOpElapsed;
    private bool _highlightOpAnimating;
    private bool _highlightHasPosition;

    public double NudgeX;
    private double _nudgeVel;
    private bool _nudgeSpringing;

    // Busy dimming of mood row
    public double MoodsRowOpacity = 1.0;
    private double _moodsRowFrom = 1.0;
    private double _moodsRowTarget = 1.0;
    private double _moodsRowElapsed;
    private bool _moodsRowAnimating;

    // Send button: empty opacity, busy swap, continuous spinner
    public double SendOpacity = FeedbackMorphTokens.EmptySendOpacity;
    private double _sendOpFrom = FeedbackMorphTokens.EmptySendOpacity;
    private double _sendOpTarget = FeedbackMorphTokens.EmptySendOpacity;
    private double _sendOpElapsed;
    private bool _sendOpAnimating;

    public bool IsBusy;
    public double BusyOpacity; // 0 = idle "Send", 1 = busy "Sending"
    private double _busyOpFrom;
    private double _busyOpTarget;
    private double _busyOpElapsed;
    private bool _busyOpAnimating;
    public double BusyDrift; // 0 = idle, 1 = busy (springs on ShapeSpring)
    private double _busyDriftVel;
    private bool _busyDriftSpringing;
    public double SpinnerAngleRad;

    // Sent pill stroke-drawn ring + check + words
    public double RingProgress = 1.0;
    private double _ringDelay;
    private double _ringElapsed;
    private bool _ringAnimating;

    public double CheckProgress = 1.0;
    private double _checkDelay;
    private double _checkElapsed;
    private bool _checkAnimating;

    public readonly List<WordRiseChannel> SentWords = new();

    // BlurSwap channels for Caption, Prompt, Status
    public readonly BlurSwapChannel CaptionSwap = new();
    public readonly BlurSwapChannel PromptSwap = new();
    public readonly BlurSwapChannel StatusSwap = new();

    // Rolling counter digit offsets (up to 6 digits, 0..9)
    public readonly double[] DigitValues = new double[6];
    private readonly double[] _digitTargets = new double[6];
    private readonly double[] _digitVels = new double[6];
    private readonly bool[] _digitSpringing = new bool[6];
    private bool _digitsInitialized;

    public bool ShouldClipStage
    {
        get
        {
            if (IsSizeMoving) return true;
            int visibleCount = (TriggerFace.Visible ? 1 : 0) + (PanelFace.Visible ? 1 : 0) + (SentFace.Visible ? 1 : 0);
            return visibleCount > 1;
        }
    }

    public bool HasActiveMotion =>
        IsSizeMoving || _pressSpringing || _shadowAnimating
        || TriggerFace.Fading || TriggerFace.Blurring || TriggerFace.ScaleSpringing || TriggerFace.ScaleTweening || TriggerFace.DelayLeft > 0
        || PanelFace.Fading || PanelFace.Blurring || PanelFace.ScaleSpringing || PanelFace.ScaleTweening || PanelFace.DelayLeft > 0
        || SentFace.Fading || SentFace.Blurring || SentFace.ScaleSpringing || SentFace.ScaleTweening || SentFace.DelayLeft > 0
        || _highlightXSpringing || _highlightOpAnimating || _nudgeSpringing
        || _moodsRowAnimating || _sendOpAnimating || _busyOpAnimating || _busyDriftSpringing
        || IsBusy || _ringAnimating || _checkAnimating
        || HasAnyRowOrMoodOrWordOrSwapMotion();

    private bool HasAnyRowOrMoodOrWordOrSwapMotion()
    {
        for (int i = 0; i < Rows.Length; i++)
        {
            if (Rows[i].Opacity < 0.999 || Math.Abs(Rows[i].Y) > 0.04 || Math.Abs(Rows[i].YVel) > 0.04) return true;
        }
        for (int i = 0; i < Moods.Count; i++)
        {
            if (Moods[i].EnterOpacity < 0.999 || Math.Abs(Moods[i].EnterScale - 1.0) > 0.002 || Math.Abs(Moods[i].SelectScaleVel) > 0.01) return true;
        }
        for (int i = 0; i < SentWords.Count; i++)
        {
            if (SentWords[i].Opacity < 0.999 || Math.Abs(SentWords[i].Y) > 0.04) return true;
        }
        if (CaptionSwap.InOpacity < 0.999 || CaptionSwap.OutVisible) return true;
        if (PromptSwap.InOpacity < 0.999 || PromptSwap.OutVisible) return true;
        if (StatusSwap.InOpacity < 0.999 || StatusSwap.OutVisible) return true;
        for (int i = 0; i < _digitSpringing.Length; i++)
        {
            if (_digitSpringing[i]) return true;
        }
        return false;
    }

    public void EnsureMoodCount(int count)
    {
        while (Moods.Count < count) Moods.Add(new MoodItemChannel());
        if (Moods.Count > count) Moods.RemoveRange(count, Moods.Count - count);
    }

    public void EnsureSentWordCount(int count)
    {
        while (SentWords.Count < count) SentWords.Add(new WordRiseChannel());
        if (SentWords.Count > count) SentWords.RemoveRange(count, SentWords.Count - count);
    }

    public void SyncSurfaceSize(double width, double height, ArcMotionLevel motion, bool jump)
    {
        if (width <= 0.5 || height <= 0.5) return;

        if (!_sizeInitialized || jump || motion != ArcMotionLevel.Full)
        {
            _sizeInitialized = true;
            SurfaceWidth = width;
            SurfaceHeight = height;
            TargetWidth = width;
            TargetHeight = height;
            _widthVel = 0.0;
            _heightVel = 0.0;
            IsSizeMoving = false;
            return;
        }

        if (Math.Abs(TargetWidth - width) > 0.25 || Math.Abs(TargetHeight - height) > 0.25)
        {
            TargetWidth = width;
            TargetHeight = height;
            IsSizeMoving = true;
        }
    }

    public void SyncShadowState(FeedbackMorphState next, ArcMotionLevel motion, bool jump)
    {
        if (jump || motion == ArcMotionLevel.Off)
        {
            ShadowFromState = next;
            ShadowToState = next;
            ShadowProgress = 1.0;
            _shadowAnimating = false;
            return;
        }

        if (ShadowToState == next) return;

        ShadowFromState = ShadowProgress >= 0.5 ? ShadowToState : ShadowFromState;
        ShadowToState = next;
        ShadowProgress = 0.0;
        _shadowElapsed = 0.0;
        _shadowDuration = motion == ArcMotionLevel.Full
            ? FeedbackMorphTokens.ShadowFullSec
            : FeedbackMorphTokens.ShadowReducedSec;
        _shadowAnimating = true;
    }

    public void SetTriggerPressed(bool pressed, ArcMotionLevel motion)
    {
        if (motion != ArcMotionLevel.Full)
        {
            PressScale = 1.0;
            _pressTarget = 1.0;
            _pressVel = 0.0;
            _pressSpringing = false;
            return;
        }
        double target = pressed ? FeedbackMorphTokens.TriggerPressScale : 1.0;
        if (Math.Abs(_pressTarget - target) > 0.0005)
        {
            _pressTarget = target;
            _pressSpringing = true;
        }
    }

    public void StartPanelEntrance(FeedbackMorphSide side, ArcMotionLevel motion)
    {
        if (motion != ArcMotionLevel.Full)
        {
            for (int i = 0; i < Rows.Length; i++) Rows[i].Rest();
            for (int i = 0; i < Moods.Count; i++) Moods[i].RestEntrance();
            return;
        }

        double sign = side == FeedbackMorphSide.Top ? 1.0 : -1.0;
        for (int i = 0; i < Rows.Length; i++)
        {
            Rows[i].PlayEnter(FeedbackMorphTokens.RowDelaySec + FeedbackMorphTokens.RowStaggerSec * i, sign * FeedbackMorphTokens.RowOffsetPx);
        }

        double middle = (Moods.Count - 1) * 0.5;
        for (int i = 0; i < Moods.Count; i++)
        {
            double dist = Math.Floor(Math.Abs(i - middle));
            Moods[i].PlayEntrance(FeedbackMorphTokens.MoodDelaySec + FeedbackMorphTokens.MoodStaggerSec * dist);
        }
    }

    public void StartPanelLeave(FeedbackMorphSide side, ArcMotionLevel motion)
    {
        if (motion != ArcMotionLevel.Full) return;
        double sign = side == FeedbackMorphSide.Top ? 1.0 : -1.0;
        for (int i = 0; i < Rows.Length; i++)
        {
            Rows[i].PlayLeave(sign * FeedbackMorphTokens.RowOffsetPx);
        }
    }

    public void SyncMoodSelection(int selectedIdx, int hoveredIdx, double rowWidth, ArcMotionLevel motion, bool animate)
    {
        bool hasSelection = selectedIdx >= 0 && selectedIdx < Moods.Count;
        for (int i = 0; i < Moods.Count; i++)
        {
            bool picked = i == selectedIdx;
            bool hovered = i == hoveredIdx;
            double scale = picked
                ? FeedbackMorphTokens.MoodSelectedScale
                : hasSelection ? FeedbackMorphTokens.MoodRestScale : 1.0;
            double emphasis = (picked || hovered) ? 1.0 : 0.0;
            Moods[i].SetVisualTarget(scale, emphasis, animate ? motion : ArcMotionLevel.Off);
        }

        if (!hasSelection)
        {
            if (!animate || motion == ArcMotionLevel.Off)
            {
                HighlightOpacity = 0.0;
                _highlightOpTarget = 0.0;
                _highlightOpAnimating = false;
                _highlightHasPosition = false;
            }
            else
            {
                _highlightOpFrom = HighlightOpacity;
                _highlightOpTarget = 0.0;
                _highlightOpElapsed = 0.0;
                _highlightOpAnimating = true;
            }
            return;
        }

        if (rowWidth > 0.5 && Moods.Count > 0)
        {
            double colW = rowWidth / Moods.Count;
            double targetX = colW * selectedIdx + (colW - FeedbackMorphTokens.MoodHighlightSize) * 0.5;
            if (!_highlightHasPosition || !animate || motion != ArcMotionLevel.Full)
            {
                HighlightX = targetX;
                _highlightTargetX = targetX;
                _highlightXVel = 0.0;
                _highlightXSpringing = false;
                _highlightHasPosition = true;
            }
            else if (Math.Abs(_highlightTargetX - targetX) > 0.25)
            {
                _highlightTargetX = targetX;
                _highlightXSpringing = true;
            }
        }

        if (!animate || motion == ArcMotionLevel.Off)
        {
            HighlightOpacity = 1.0;
            _highlightOpTarget = 1.0;
            _highlightOpAnimating = false;
        }
        else if (Math.Abs(_highlightOpTarget - 1.0) > 0.001)
        {
            _highlightOpFrom = HighlightOpacity;
            _highlightOpTarget = 1.0;
            _highlightOpElapsed = 0.0;
            _highlightOpAnimating = true;
        }
    }

    public void TriggerEmptyNudge(ArcMotionLevel motion)
    {
        if (motion != ArcMotionLevel.Full) return;
        _nudgeVel = FeedbackMorphTokens.NudgeVelocity;
        _nudgeSpringing = true;
    }

    public void SyncBusyAndEmpty(bool busy, bool empty, ArcMotionLevel motion, bool jump)
    {
        IsBusy = busy;
        double targetMoodsOp = busy ? FeedbackMorphTokens.BusyMoodsOpacity : 1.0;
        double targetSendOp = (empty && !busy) ? FeedbackMorphTokens.EmptySendOpacity : 1.0;
        double targetBusy = busy ? 1.0 : 0.0;

        if (jump || motion == ArcMotionLevel.Off)
        {
            MoodsRowOpacity = targetMoodsOp;
            _moodsRowTarget = targetMoodsOp;
            _moodsRowAnimating = false;

            SendOpacity = targetSendOp;
            _sendOpTarget = targetSendOp;
            _sendOpAnimating = false;

            BusyOpacity = targetBusy;
            _busyOpTarget = targetBusy;
            _busyOpAnimating = false;

            BusyDrift = targetBusy;
            _busyDriftVel = 0.0;
            _busyDriftSpringing = false;
            return;
        }

        if (Math.Abs(_moodsRowTarget - targetMoodsOp) > 0.001)
        {
            _moodsRowFrom = MoodsRowOpacity;
            _moodsRowTarget = targetMoodsOp;
            _moodsRowElapsed = 0.0;
            _moodsRowAnimating = true;
        }

        if (Math.Abs(_sendOpTarget - targetSendOp) > 0.001)
        {
            _sendOpFrom = SendOpacity;
            _sendOpTarget = targetSendOp;
            _sendOpElapsed = 0.0;
            _sendOpAnimating = true;
        }

        if (Math.Abs(_busyOpTarget - targetBusy) > 0.001)
        {
            _busyOpFrom = BusyOpacity;
            _busyOpTarget = targetBusy;
            _busyOpElapsed = 0.0;
            _busyOpAnimating = true;
        }

        if (motion == ArcMotionLevel.Full)
        {
            if (Math.Abs(BusyDrift - targetBusy) > 0.001 || Math.Abs(_busyDriftVel) > 0.01)
            {
                _busyDriftSpringing = true;
            }
        }
        else
        {
            BusyDrift = targetBusy;
            _busyDriftVel = 0.0;
            _busyDriftSpringing = false;
        }
    }

    public void StartSentEntrance(int wordCount, ArcMotionLevel motion)
    {
        EnsureSentWordCount(wordCount);

        if (motion != ArcMotionLevel.Full)
        {
            RingProgress = 1.0;
            CheckProgress = 1.0;
            _ringAnimating = false;
            _checkAnimating = false;
            for (int i = 0; i < SentWords.Count; i++) SentWords[i].Rest();
            return;
        }

        RingProgress = 0.0;
        _ringDelay = FeedbackMorphTokens.RingDelaySec;
        _ringElapsed = 0.0;
        _ringAnimating = true;

        CheckProgress = 0.0;
        _checkDelay = FeedbackMorphTokens.CheckDelaySec;
        _checkElapsed = 0.0;
        _checkAnimating = true;

        for (int i = 0; i < SentWords.Count; i++)
        {
            SentWords[i].Play(FeedbackMorphTokens.WordsDelaySec + FeedbackMorphTokens.WordStaggerSec * i);
        }
    }

    public void SyncRemainingCounter(int remaining, ArcMotionLevel motion)
    {
        int clamped = Math.Max(0, remaining);
        int temp = clamped;
        for (int slot = 0; slot < DigitValues.Length; slot++)
        {
            int digit = temp % 10;
            temp /= 10;
            if (!_digitsInitialized || motion != ArcMotionLevel.Full)
            {
                DigitValues[slot] = digit;
                _digitTargets[slot] = digit;
                _digitVels[slot] = 0.0;
                _digitSpringing[slot] = false;
            }
            else if (Math.Abs(_digitTargets[slot] - digit) > 0.001)
            {
                _digitTargets[slot] = digit;
                _digitSpringing[slot] = true;
            }
        }
        _digitsInitialized = true;
    }

    public bool Step(double dt)
    {
        if (dt <= 0.0) return HasActiveMotion;
        bool moving = false;

        // 1. Surface size springs
        if (IsSizeMoving)
        {
            bool wm = ArcSpecialParts.StepSpring(ref SurfaceWidth, ref _widthVel, TargetWidth, dt, FeedbackMorphTokens.ShapeSpring);
            bool hm = ArcSpecialParts.StepSpring(ref SurfaceHeight, ref _heightVel, TargetHeight, dt, FeedbackMorphTokens.ShapeSpring);
            IsSizeMoving = wm || hm;
            if (IsSizeMoving) moving = true;
        }

        // 2. Trigger press scale spring
        if (_pressSpringing)
        {
            if (ArcSpecialParts.StepSpring(ref PressScale, ref _pressVel, _pressTarget, dt, FeedbackMorphTokens.PressSpring))
            {
                moving = true;
            }
            else
            {
                _pressSpringing = false;
            }
        }

        // 3. Shadow transition
        if (_shadowAnimating)
        {
            _shadowElapsed += dt;
            double raw = _shadowDuration <= 0.0 ? 1.0 : Math.Clamp(_shadowElapsed / _shadowDuration, 0.0, 1.0);
            ShadowProgress = FeedbackMorphTokens.EaseStandard(raw);
            if (raw >= 1.0)
            {
                ShadowProgress = 1.0;
                ShadowFromState = ShadowToState;
                _shadowAnimating = false;
            }
            else
            {
                moving = true;
            }
        }

        // 4. Faces
        if (TriggerFace.Step(dt)) moving = true;
        if (PanelFace.Step(dt)) moving = true;
        if (SentFace.Step(dt)) moving = true;

        // 5. Panel rows
        for (int i = 0; i < Rows.Length; i++)
        {
            if (Rows[i].Step(dt)) moving = true;
        }

        // 6. Mood faces + highlight + nudge + busy dim
        for (int i = 0; i < Moods.Count; i++)
        {
            if (Moods[i].Step(dt)) moving = true;
        }

        if (_highlightXSpringing)
        {
            if (ArcSpecialParts.StepSpring(ref HighlightX, ref _highlightXVel, _highlightTargetX, dt, FeedbackMorphTokens.ShapeSpring))
            {
                moving = true;
            }
            else
            {
                _highlightXSpringing = false;
            }
        }

        if (_highlightOpAnimating)
        {
            _highlightOpElapsed += dt;
            double raw = Math.Clamp(_highlightOpElapsed / FeedbackMorphTokens.FadeSec, 0.0, 1.0);
            HighlightOpacity = _highlightOpFrom + (_highlightOpTarget - _highlightOpFrom) * FeedbackMorphTokens.EaseStandard(raw);
            if (raw >= 1.0)
            {
                HighlightOpacity = _highlightOpTarget;
                _highlightOpAnimating = false;
                if (HighlightOpacity <= 0.001) _highlightHasPosition = false;
            }
            else
            {
                moving = true;
            }
        }

        if (_nudgeSpringing)
        {
            if (ArcSpecialParts.StepSpring(ref NudgeX, ref _nudgeVel, 0.0, dt, FeedbackMorphTokens.NudgeSpring))
            {
                moving = true;
            }
            else
            {
                _nudgeSpringing = false;
            }
        }

        if (_moodsRowAnimating)
        {
            _moodsRowElapsed += dt;
            double raw = Math.Clamp(_moodsRowElapsed / FeedbackMorphTokens.FadeSec, 0.0, 1.0);
            MoodsRowOpacity = _moodsRowFrom + (_moodsRowTarget - _moodsRowFrom) * FeedbackMorphTokens.EaseStandard(raw);
            if (raw >= 1.0)
            {
                MoodsRowOpacity = _moodsRowTarget;
                _moodsRowAnimating = false;
            }
            else
            {
                moving = true;
            }
        }

        // 7. Send button empty fade + busy swap + spinner
        if (_sendOpAnimating)
        {
            _sendOpElapsed += dt;
            double raw = Math.Clamp(_sendOpElapsed / FeedbackMorphTokens.FadeSec, 0.0, 1.0);
            SendOpacity = _sendOpFrom + (_sendOpTarget - _sendOpFrom) * FeedbackMorphTokens.EaseStandard(raw);
            if (raw >= 1.0)
            {
                SendOpacity = _sendOpTarget;
                _sendOpAnimating = false;
            }
            else
            {
                moving = true;
            }
        }

        if (_busyOpAnimating)
        {
            _busyOpElapsed += dt;
            double raw = Math.Clamp(_busyOpElapsed / FeedbackMorphTokens.SendSwapFadeSec, 0.0, 1.0);
            BusyOpacity = _busyOpFrom + (_busyOpTarget - _busyOpFrom) * FeedbackMorphTokens.EaseStandard(raw);
            if (raw >= 1.0)
            {
                BusyOpacity = _busyOpTarget;
                _busyOpAnimating = false;
            }
            else
            {
                moving = true;
            }
        }

        if (_busyDriftSpringing)
        {
            double target = IsBusy ? 1.0 : 0.0;
            if (ArcSpecialParts.StepSpring(ref BusyDrift, ref _busyDriftVel, target, dt, FeedbackMorphTokens.ShapeSpring))
            {
                moving = true;
            }
            else
            {
                _busyDriftSpringing = false;
            }
        }

        if (IsBusy || BusyOpacity > 0.01)
        {
            SpinnerAngleRad = (SpinnerAngleRad + dt * FeedbackMorphTokens.SpinnerRevPerSec * Math.PI * 2.0) % (Math.PI * 2.0);
            if (IsBusy) moving = true;
        }

        // 8. Sent check ring + tick + word rises
        if (_ringAnimating)
        {
            if (_ringDelay > 0.0)
            {
                _ringDelay = Math.Max(0.0, _ringDelay - dt);
                moving = true;
            }
            else
            {
                _ringElapsed += dt;
                double raw = Math.Clamp(_ringElapsed / FeedbackMorphTokens.RingDurationSec, 0.0, 1.0);
                RingProgress = FeedbackMorphTokens.EaseStandard(raw);
                if (raw >= 1.0)
                {
                    RingProgress = 1.0;
                    _ringAnimating = false;
                }
                else
                {
                    moving = true;
                }
            }
        }

        if (_checkAnimating)
        {
            if (_checkDelay > 0.0)
            {
                _checkDelay = Math.Max(0.0, _checkDelay - dt);
                moving = true;
            }
            else
            {
                _checkElapsed += dt;
                double raw = Math.Clamp(_checkElapsed / FeedbackMorphTokens.CheckDurationSec, 0.0, 1.0);
                CheckProgress = FeedbackMorphTokens.EaseStandard(raw);
                if (raw >= 1.0)
                {
                    CheckProgress = 1.0;
                    _checkAnimating = false;
                }
                else
                {
                    moving = true;
                }
            }
        }

        for (int i = 0; i < SentWords.Count; i++)
        {
            if (SentWords[i].Step(dt)) moving = true;
        }

        // 9. BlurSwap channels
        if (CaptionSwap.Step(dt)) moving = true;
        if (PromptSwap.Step(dt)) moving = true;
        if (StatusSwap.Step(dt)) moving = true;

        // 10. Rolling digits
        for (int i = 0; i < _digitSpringing.Length; i++)
        {
            if (_digitSpringing[i])
            {
                if (ArcSpecialParts.StepSpring(ref DigitValues[i], ref _digitVels[i], _digitTargets[i], dt, FeedbackMorphTokens.ShapeSpring))
                {
                    moving = true;
                }
                else
                {
                    _digitSpringing[i] = false;
                }
            }
        }

        return moving;
    }
}

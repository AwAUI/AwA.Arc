using System;

namespace AwA.Arc.Special;

/// <summary>
/// A simulated voice conversation that drives a <see cref="VoiceOrb"/>, a <see cref="VoiceTranscript"/> and a
/// <see cref="VoiceControls"/> together with official Arc timing: listens (user words appear 0.9 s in, then every
/// 150 ms + 22 ms per character of the previous word), thinks 0.7 s after the last word for 1.5 s, speaks the answer
/// word by word (pulsing the orb with each word), and listens again 1.3 s after the last word, looping through
/// <see cref="Script"/>. Muting pauses the conversation, not the call timer.
/// </summary>
public sealed class VoiceOrbSession
{
    /// <summary>The first user word appears this long after listening starts.</summary>
    public static readonly TimeSpan FirstWordDelay = TimeSpan.FromMilliseconds(900);

    /// <summary>Thinking starts this long after the user's last word.</summary>
    public static readonly TimeSpan ThinkDelay = TimeSpan.FromMilliseconds(700);

    /// <summary>How long the assistant thinks.</summary>
    public static readonly TimeSpan ThinkDuration = TimeSpan.FromMilliseconds(1500);

    /// <summary>The first answer word appears this long after speaking starts.</summary>
    public static readonly TimeSpan FirstAnswerWordDelay = TimeSpan.FromMilliseconds(270);

    /// <summary>The next exchange starts this long after the answer's last word.</summary>
    public static readonly TimeSpan NextTurnDelay = TimeSpan.FromMilliseconds(1300);

    private enum Phase
    {
        Idle,
        Hearing,
        Heard,
        Thinking,
        Speaking,
        Spoken,
    }

    private Phase _phase;
    private double _wait;
    private string[] _words = [];
    private int _shown;
    private double _elapsed;

    /// <summary>Creates a session that plays <paramref name="script"/>.</summary>
    public VoiceOrbSession(VoiceOrbScript script)
    {
        Script = script ?? throw new ArgumentNullException(nameof(script));
        Text = script.Intro;
        Speaker = VoiceTranscriptSpeaker.System;
        IsComplete = true;
    }

    /// <summary>The conversation script played by this session.</summary>
    public VoiceOrbScript Script { get; }

    /// <summary>Whether a call is currently running.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Whether the microphone is muted (pauses the conversation, not the elapsed timer).</summary>
    public bool IsMuted { get; private set; }

    /// <summary>The current orb state.</summary>
    public VoiceOrbState State { get; private set; }

    /// <summary>The call's elapsed duration.</summary>
    public TimeSpan Elapsed => TimeSpan.FromSeconds(_elapsed);

    /// <summary>Whole-second floored elapsed duration for the call bar clock.</summary>
    public TimeSpan ClockElapsed => TimeSpan.FromSeconds(Math.Floor(_elapsed));

    /// <summary>The caption text of the current turn.</summary>
    public string Text { get; private set; }

    /// <summary>The caption turn number (increments with each new line).</summary>
    public int Turn { get; private set; }

    /// <summary>Who the current caption belongs to.</summary>
    public VoiceTranscriptSpeaker Speaker { get; private set; }

    /// <summary>Whether the current caption turn is complete.</summary>
    public bool IsComplete { get; private set; }

    /// <summary>The index of the current exchange in <see cref="Script"/>.</summary>
    public int ExchangeIndex { get; private set; }

    /// <summary>Raised after any of the session's observable properties change.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised with each word the assistant speaks (used to pulse the orb).</summary>
    public event EventHandler<string>? AnswerWord;

    /// <summary>The gap after <paramref name="word"/> before the next word appears: 150 ms + 22 ms per character.</summary>
    public static TimeSpan WordGap(string word) => TimeSpan.FromMilliseconds(150 + 22 * word.Length);

    /// <summary>Starts a call at the first exchange.</summary>
    public void Start()
    {
        if (IsActive)
        {
            return;
        }
        IsActive = true;
        IsMuted = false;
        _elapsed = 0;
        ExchangeIndex = 0;
        Listen();
    }

    /// <summary>Ends the call and shows how long it lasted.</summary>
    public void End()
    {
        if (!IsActive)
        {
            return;
        }
        IsActive = false;
        IsMuted = false;
        _phase = Phase.Idle;
        State = VoiceOrbState.Idle;
        Turn++;
        Speaker = VoiceTranscriptSpeaker.System;
        Text = Script.Ended(Elapsed);
        IsComplete = true;
        Raise();
    }

    /// <summary>Mutes or unmutes the microphone; while muted the conversation waits where it is.</summary>
    public void SetMuted(bool muted)
    {
        if (IsMuted == muted || !IsActive)
        {
            return;
        }
        IsMuted = muted;
        Raise();
    }

    /// <summary>
    /// What a tap on the orb does in the current state: start the call, send the user's sentence now, cancel the
    /// answer and keep talking, or interrupt the assistant.
    /// </summary>
    public void Tap()
    {
        switch (State)
        {
            case VoiceOrbState.Idle:
                Start();
                break;
            case VoiceOrbState.Listening:
                SendNow();
                break;
            case VoiceOrbState.Thinking:
                CancelAnswer();
                break;
            case VoiceOrbState.Speaking:
                Interrupt();
                break;
        }
    }

    /// <summary>Completes the user's sentence immediately and begins thinking.</summary>
    public void SendNow()
    {
        if (!IsActive || State != VoiceOrbState.Listening)
        {
            return;
        }
        _words = VoiceTranscriptLayout.Words(Exchange.User);
        _shown = _words.Length;
        Text = Exchange.User;
        Think();
    }

    /// <summary>Stops thinking and returns to listening; the sentence will be sent again after <see cref="ThinkDelay"/>.</summary>
    public void CancelAnswer()
    {
        if (!IsActive || State != VoiceOrbState.Thinking)
        {
            return;
        }
        State = VoiceOrbState.Listening;
        _phase = Phase.Heard;
        _wait = ThinkDelay.TotalSeconds;
        Raise();
    }

    /// <summary>Stops the assistant at the current word and starts listening for the next exchange.</summary>
    public void Interrupt()
    {
        if (!IsActive || State != VoiceOrbState.Speaking)
        {
            return;
        }
        ExchangeIndex = (ExchangeIndex + 1) % Math.Max(1, Script.Turns.Count);
        Listen();
    }

    /// <summary>Advances the session's clock by <paramref name="delta"/>.</summary>
    public void Advance(TimeSpan delta)
    {
        if (!IsActive || delta <= TimeSpan.Zero)
        {
            return;
        }
        double whole = Math.Floor(_elapsed);
        double dt = delta.TotalSeconds;
        _elapsed += dt;
        bool changed = Math.Floor(_elapsed) != whole;
        if (!IsMuted)
        {
            _wait -= dt;
            int guard = 0;
            while (_wait <= 0 && _phase != Phase.Idle && guard++ < 64)
            {
                Beat();
                changed = true;
            }
        }
        if (changed)
        {
            Raise();
        }
    }

    private VoiceOrbScriptTurn Exchange => Script.Turns.Count == 0
        ? new VoiceOrbScriptTurn("", "")
        : Script.Turns[ExchangeIndex % Script.Turns.Count];

    private void Listen()
    {
        _phase = Phase.Hearing;
        _words = VoiceTranscriptLayout.Words(Exchange.User);
        _shown = 0;
        _wait = FirstWordDelay.TotalSeconds;
        State = VoiceOrbState.Listening;
        Turn++;
        Speaker = VoiceTranscriptSpeaker.User;
        Text = "";
        IsComplete = false;
        Raise();
    }

    private void Think()
    {
        _phase = Phase.Thinking;
        _wait = ThinkDuration.TotalSeconds;
        State = VoiceOrbState.Thinking;
        IsComplete = true;
        Raise();
    }

    private void Beat()
    {
        switch (_phase)
        {
            case Phase.Hearing:
                if (_shown < _words.Length)
                {
                    _shown++;
                    Text = string.Join(' ', _words, 0, _shown);
                }
                if (_shown >= _words.Length)
                {
                    _phase = Phase.Heard;
                    _wait += ThinkDelay.TotalSeconds;
                }
                else
                {
                    _wait += WordGap(_words[_shown - 1]).TotalSeconds;
                }
                break;

            case Phase.Heard:
            {
                double carry = _wait;
                Think();
                _wait += carry;
                break;
            }

            case Phase.Thinking:
                _phase = Phase.Speaking;
                _words = VoiceTranscriptLayout.Words(Exchange.Assistant);
                _shown = 0;
                State = VoiceOrbState.Speaking;
                Turn++;
                Speaker = VoiceTranscriptSpeaker.Assistant;
                Text = "";
                IsComplete = false;
                _wait += FirstAnswerWordDelay.TotalSeconds;
                break;

            case Phase.Speaking:
                if (_shown < _words.Length)
                {
                    _shown++;
                    Text = string.Join(' ', _words, 0, _shown);
                    AnswerWord?.Invoke(this, _words[_shown - 1]);
                }
                if (_shown >= _words.Length)
                {
                    IsComplete = true;
                    _phase = Phase.Spoken;
                    _wait += NextTurnDelay.TotalSeconds;
                }
                else
                {
                    _wait += WordGap(_words[_shown - 1]).TotalSeconds;
                }
                break;

            case Phase.Spoken:
            {
                ExchangeIndex = (ExchangeIndex + 1) % Math.Max(1, Script.Turns.Count);
                double carry = _wait;
                Listen();
                _wait += carry;
                break;
            }
        }
    }

    private void Raise() => Changed?.Invoke(this, EventArgs.Empty);
}

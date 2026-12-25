using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AwA.Arc.Editor.Standalone;
using AwA.Arc.Editor.Tokens;

namespace AwA.Arc.Editor.Languages.TextMate;

/// <summary>Resolves external included scopes (<c>include: "source.sql"</c>) and <c>injectTo</c> grammars.</summary>
internal interface ITextMateGrammarLocator
{
    TextMateGrammar? TryGetGrammar(string scopeName);
    IReadOnlyList<TextMateGrammar> GetInjectionsForScope(string scopeName);
}

/// <summary>
/// Immutable, value-comparable TextMate stack frame for incremental line-by-line tokenization.
/// </summary>
internal sealed class TextMateRuleState : IState
{
    private readonly int _hashCode;

    public TextMateRuleState(
        TextMateRuleState? parent,
        TextMateGrammar grammar,
        TextMateRule? rule,
        Regex? endRegex,
        Regex? whileRegex,
        string[] scopes,
        string? contentScope,
        int anchorPos = -1,
        int depth = 0)
    {
        Parent = parent;
        Grammar = grammar;
        Rule = rule;
        EndRegex = endRegex;
        WhileRegex = whileRegex;
        Scopes = scopes;
        ContentScope = contentScope;
        AnchorPos = anchorPos;
        Depth = depth;
        _hashCode = ComputeHashCode();
    }

    public TextMateRuleState? Parent { get; }
    public TextMateGrammar Grammar { get; }
    public TextMateRule? Rule { get; }
    public Regex? EndRegex { get; }
    public Regex? WhileRegex { get; }
    public string[] Scopes { get; }
    public string? ContentScope { get; }
    public int AnchorPos { get; }
    public int Depth { get; }

    public TextMateRuleState WithResetAnchor() =>
        AnchorPos == -1
            ? this
            : new TextMateRuleState(Parent, Grammar, Rule, EndRegex, WhileRegex, Scopes, ContentScope, anchorPos: -1, Depth);

    public IState Clone() => this;

    public bool Equals(IState other)
    {
        if (ReferenceEquals(this, other)) return true;
        if (other is not TextMateRuleState o) return false;
        if (_hashCode != o._hashCode || Depth != o.Depth) return false;

        var a = this;
        var b = o;
        while (a is not null && b is not null)
        {
            if (ReferenceEquals(a, b)) return true;
            if (!ReferenceEquals(a.Rule, b.Rule)) return false;
            if (!string.Equals(a.Grammar.ScopeName, b.Grammar.ScopeName, StringComparison.Ordinal)) return false;
            if (!string.Equals(a.ContentScope, b.ContentScope, StringComparison.Ordinal)) return false;
            if (!string.Equals(a.EndRegex?.ToString(), b.EndRegex?.ToString(), StringComparison.Ordinal)) return false;
            if (!string.Equals(a.WhileRegex?.ToString(), b.WhileRegex?.ToString(), StringComparison.Ordinal)) return false;
            if (a.Scopes.Length != b.Scopes.Length) return false;
            for (int i = 0; i < a.Scopes.Length; i++)
            {
                if (!string.Equals(a.Scopes[i], b.Scopes[i], StringComparison.Ordinal))
                    return false;
            }
            a = a.Parent;
            b = b.Parent;
        }
        return a is null && b is null;
    }

    private int ComputeHashCode()
    {
        var hc = new HashCode();
        hc.Add(Depth);
        hc.Add(Grammar.ScopeName, StringComparer.Ordinal);
        hc.Add(Rule);
        hc.Add(ContentScope, StringComparer.Ordinal);
        hc.Add(EndRegex?.ToString(), StringComparer.Ordinal);
        hc.Add(WhileRegex?.ToString(), StringComparer.Ordinal);
        for (int i = 0; i < Scopes.Length; i++)
            hc.Add(Scopes[i], StringComparer.Ordinal);
        if (Parent is not null)
            hc.Add(Parent._hashCode);
        return hc.ToHashCode();
    }
}

/// <summary>
/// NativeAOT-safe TextMate <see cref="ITokenizationSupport"/> implementation that evaluates VS Code
/// <c>.tmLanguage.json</c> and <c>.tmLanguage</c> grammars directly against <see cref="StandaloneThemeService"/>.
/// </summary>
internal sealed class TextMateTokenizer : ITokenizationSupport
{
    public const int DefaultMaxTokenizationLineLength = 20_000;
    private const int MaxStackDepth = 48;
    private const int MaxStepsPerLine = 4_096;
    private const int MaxZeroWidthStepsAtSamePosition = 16;

    private readonly LanguageService _languageService;
    private readonly StandaloneThemeService _themeService;
    private readonly string _languageId;
    private readonly TextMateGrammar _rootGrammar;
    private readonly ITextMateGrammarLocator _locator;
    private readonly int _maxTokenizationLineLength;

    public TextMateTokenizer(
        LanguageService languageService,
        StandaloneThemeService themeService,
        string languageId,
        TextMateGrammar rootGrammar,
        ITextMateGrammarLocator locator,
        int maxTokenizationLineLength = DefaultMaxTokenizationLineLength)
    {
        _languageService = languageService;
        _themeService = themeService;
        _languageId = languageId;
        _rootGrammar = rootGrammar;
        _locator = locator;
        _maxTokenizationLineLength = maxTokenizationLineLength;
    }

    public IState GetInitialState() =>
        new TextMateRuleState(
            parent: null,
            grammar: _rootGrammar,
            rule: null,
            endRegex: null,
            whileRegex: null,
            scopes: [_rootGrammar.ScopeName],
            contentScope: null,
            anchorPos: -1,
            depth: 0);

    public TokenizationResult Tokenize(string line, bool hasEOL, IState state)
    {
        var tmState = state as TextMateRuleState ?? (TextMateRuleState)GetInitialState();
        if (line.Length > _maxTokenizationLineLength)
        {
            return NullTokenize.Tokenize(_languageId, tmState.WithResetAnchor());
        }

        var spans = new List<RawScopeSpan>(32);
        var endState = TokenizeLineCore(line, tmState, spans);
        if (spans.Count == 0)
        {
            var topScope = GetPrimaryScopeName(endState);
            return new TokenizationResult([new Token(0, topScope, _languageId)], endState);
        }

        var tokens = new List<Token>(spans.Count);
        string? lastType = null;
        for (int i = 0; i < spans.Count; i++)
        {
            var s = spans[i];
            if (s.End <= s.Start || s.Start >= line.Length) continue;
            var scope = GetPrimaryScopeName(s.Scopes);
            if (tokens.Count == 0 || !string.Equals(scope, lastType, StringComparison.Ordinal))
            {
                tokens.Add(new Token(s.Start, scope, _languageId));
                lastType = scope;
            }
        }

        if (tokens.Count == 0)
        {
            tokens.Add(new Token(0, GetPrimaryScopeName(endState), _languageId));
        }
        return new TokenizationResult(tokens, endState);
    }

    public EncodedTokenizationResult TokenizeEncoded(string line, bool hasEOL, IState state)
    {
        var tmState = state as TextMateRuleState ?? (TextMateRuleState)GetInitialState();
        var langId = _languageService.Codec.EncodeLanguageId(_languageId);
        var tokenTheme = _themeService.GetColorTheme().TokenTheme;

        if (line.Length == 0 || line.Length > _maxTokenizationLineLength)
        {
            var defaultMeta = ResolveMetadata(tokenTheme, langId, tmState.Scopes, tmState.ContentScope);
            return new EncodedTokenizationResult([0u, defaultMeta], tmState.WithResetAnchor());
        }

        var spans = new List<RawScopeSpan>(32);
        var endState = TokenizeLineCore(line, tmState, spans);

        var encoded = new List<uint>(Math.Max(2, spans.Count * 2));
        uint lastMeta = 0;
        bool hasLast = false;
        int cursor = 0;

        for (int i = 0; i < spans.Count; i++)
        {
            var span = spans[i];
            int start = Math.Clamp(span.Start, 0, line.Length);
            int end = Math.Clamp(span.End, 0, line.Length);
            if (end <= start) continue;
            if (start < cursor) start = cursor;
            if (end <= start) continue;

            if (start > cursor)
            {
                var gapMeta = ResolveMetadata(tokenTheme, langId, tmState.Scopes, tmState.ContentScope);
                AppendEncoded(encoded, cursor, gapMeta, ref hasLast, ref lastMeta);
            }

            var meta = ResolveMetadata(tokenTheme, langId, span.Scopes, extraScope: null);
            AppendEncoded(encoded, start, meta, ref hasLast, ref lastMeta);
            cursor = end;
        }

        if (encoded.Count == 0)
        {
            var fallback = ResolveMetadata(tokenTheme, langId, endState.Scopes, endState.ContentScope);
            encoded.Add(0u);
            encoded.Add(fallback);
        }

        return new EncodedTokenizationResult([.. encoded], endState);
    }

    private static void AppendEncoded(List<uint> encoded, int offset, uint metadata, ref bool hasLast, ref uint lastMeta)
    {
        if (hasLast && lastMeta == metadata)
            return;
        encoded.Add((uint)offset);
        encoded.Add(metadata);
        lastMeta = metadata;
        hasLast = true;
    }

    private readonly record struct RawScopeSpan(int Start, int End, string[] Scopes);

    private readonly record struct CandidateMatch(
        int Index,
        int Length,
        Match RegexMatch,
        TextMateRule? Rule,
        TextMateGrammar Grammar,
        bool IsEndMatch);

    private TextMateRuleState TokenizeLineCore(string line, TextMateRuleState initialState, List<RawScopeSpan> output)
    {
        // Append '\n' just like vscode-textmate/Oniguruma so end patterns such as `(?=\n)` match at EOL.
        var input = line + "\n";
        var lineLength = line.Length;
        var state = initialState.WithResetAnchor();
        int pos = 0;

        // 1. Validate active `while` frames from outermost to innermost at line start.
        state = ValidateWhileStack(input, lineLength, state, ref pos, output);

        int steps = 0;
        int zeroWidthAtSamePos = 0;
        int lastZeroWidthPos = -1;

        var expandedRules = new List<(TextMateRule Rule, TextMateGrammar Grammar)>(32);
        var visitedIncludes = new HashSet<string>(StringComparer.Ordinal);

        while (pos <= lineLength && steps++ < MaxStepsPerLine)
        {
            expandedRules.Clear();
            visitedIncludes.Clear();
            CollectActiveRules(state, expandedRules, visitedIncludes);

            var best = FindBestMatch(input, lineLength, pos, state, expandedRules);
            if (!best.HasValue)
            {
                if (pos < lineLength)
                {
                    EmitSpan(output, pos, lineLength, GetEffectiveScopes(state));
                }
                break;
            }

            var chosen = best.Value;

            // Emit unconsumed text before the match under the current state's effective scope.
            if (chosen.Index > pos)
            {
                EmitSpan(output, pos, Math.Min(chosen.Index, lineLength), GetEffectiveScopes(state));
                pos = Math.Min(chosen.Index, lineLength);
            }

            int matchEnd = Math.Min(chosen.Index + chosen.Length, lineLength);
            bool zeroWidth = matchEnd == pos;

            if (zeroWidth)
            {
                if (pos == lastZeroWidthPos)
                {
                    if (++zeroWidthAtSamePos > MaxZeroWidthStepsAtSamePosition)
                    {
                        if (pos < lineLength)
                        {
                            EmitSpan(output, pos, pos + 1, GetEffectiveScopes(state));
                            pos++;
                            zeroWidthAtSamePos = 0;
                            continue;
                        }
                        break;
                    }
                }
                else
                {
                    lastZeroWidthPos = pos;
                    zeroWidthAtSamePos = 1;
                }
            }
            else
            {
                zeroWidthAtSamePos = 0;
            }

            if (chosen.IsEndMatch)
            {
                var endingRule = state.Rule!;
                var endCaptures = endingRule.EndCaptures ?? endingRule.Captures;
                EmitMatchWithCaptures(
                    input,
                    lineLength,
                    chosen.RegexMatch,
                    pos,
                    matchEnd,
                    state.Scopes,
                    endCaptures,
                    state.Grammar,
                    output);
                pos = matchEnd;
                state = state.Parent ?? (TextMateRuleState)GetInitialState();
                continue;
            }

            var rule = chosen.Rule!;
            if (rule.IsMatchRule)
            {
                var matchScopes = AppendScope(GetEffectiveScopes(state), rule.Name);
                EmitMatchWithCaptures(
                    input,
                    lineLength,
                    chosen.RegexMatch,
                    pos,
                    matchEnd,
                    matchScopes,
                    rule.Captures,
                    chosen.Grammar,
                    output);
                pos = matchEnd;
                if (zeroWidth)
                {
                    if (pos < lineLength)
                    {
                        EmitSpan(output, pos, pos + 1, GetEffectiveScopes(state));
                        pos++;
                    }
                    else
                    {
                        break;
                    }
                }
                continue;
            }

            // Begin/End or Begin/While rule
            var pushedScopes = AppendScope(GetEffectiveScopes(state), rule.Name);
            var beginCaptures = rule.BeginCaptures ?? rule.Captures;
            EmitMatchWithCaptures(
                input,
                lineLength,
                chosen.RegexMatch,
                pos,
                matchEnd,
                pushedScopes,
                beginCaptures,
                chosen.Grammar,
                output);
            pos = matchEnd;

            if (state.Depth < MaxStackDepth)
            {
                var endRegex = rule.IsBeginEndRule ? rule.GetEndRegex(chosen.RegexMatch) : null;
                var whileRegex = rule.IsBeginWhileRule ? rule.GetWhileRegex(chosen.RegexMatch) : null;
                state = new TextMateRuleState(
                    parent: state,
                    grammar: chosen.Grammar,
                    rule: rule,
                    endRegex: endRegex,
                    whileRegex: whileRegex,
                    scopes: pushedScopes,
                    contentScope: rule.ContentName,
                    anchorPos: pos,
                    depth: state.Depth + 1);
            }
            else if (zeroWidth)
            {
                if (pos < lineLength) pos++;
                else break;
            }
        }

        return state.WithResetAnchor();
    }

    private TextMateRuleState ValidateWhileStack(
        string input,
        int lineLength,
        TextMateRuleState state,
        ref int pos,
        List<RawScopeSpan> output)
    {
        if (state.Parent is null)
            return state;

        var frames = new List<TextMateRuleState>(state.Depth + 1);
        for (var cur = state; cur is not null; cur = cur.Parent)
            frames.Add(cur);

        // Check from outermost to innermost
        for (int i = frames.Count - 1; i >= 0; i--)
        {
            var frame = frames[i];
            if (frame.WhileRegex is null || frame.Rule is null)
                continue;

            Match? m = TryMatch(frame.WhileRegex, input, pos);
            if (m is null || !m.Success || m.Index != pos)
            {
                // Pop this frame and all frames inside it
                return frame.Parent ?? (TextMateRuleState)GetInitialState();
            }

            int end = Math.Min(m.Index + m.Length, lineLength);
            if (end > pos)
            {
                var caps = frame.Rule.WhileCaptures ?? frame.Rule.Captures;
                EmitMatchWithCaptures(input, lineLength, m, pos, end, frame.Scopes, caps, frame.Grammar, output);
                pos = end;
            }
        }

        return state;
    }

    private void CollectActiveRules(
        TextMateRuleState state,
        List<(TextMateRule Rule, TextMateGrammar Grammar)> results,
        HashSet<string> visited)
    {
        // 1. Collect rules from active rule's patterns (or root grammar patterns)
        var ownPatterns = state.Rule is not null ? state.Rule.Patterns : state.Grammar.Patterns;
        if (ownPatterns is { Count: > 0 })
        {
            ExpandPatterns(ownPatterns, state.Grammar, results, visited, depth: 0);
        }

        // 2. Collect grammar-level and registry-level `injectTo` grammars targeting any active scope
        var effectiveScopes = GetEffectiveScopes(state);
        for (int s = effectiveScopes.Length - 1; s >= 0; s--)
        {
            var scope = effectiveScopes[s];
            var injections = _locator.GetInjectionsForScope(scope);
            for (int j = 0; j < injections.Count; j++)
            {
                var injGrammar = injections[j];
                var key = "inj:" + injGrammar.ScopeName;
                if (visited.Add(key))
                {
                    ExpandPatterns(injGrammar.Patterns, injGrammar, results, visited, depth: 0);
                }
            }
        }
    }

    private void ExpandPatterns(
        IReadOnlyList<TextMateRule> patterns,
        TextMateGrammar currentGrammar,
        List<(TextMateRule Rule, TextMateGrammar Grammar)> results,
        HashSet<string> visited,
        int depth)
    {
        if (depth > 16) return;

        for (int i = 0; i < patterns.Count; i++)
        {
            var rule = patterns[i];
            if (rule.IsIncludeOnly)
            {
                ResolveInclude(rule.Include!, currentGrammar, results, visited, depth + 1);
            }
            else if (rule.MatchPattern is not null || rule.BeginPattern is not null)
            {
                results.Add((rule, currentGrammar));
            }
            else if (rule.Patterns is { Count: > 0 })
            {
                // Container rule without match/begin (common in repository entries)
                ExpandPatterns(rule.Patterns, currentGrammar, results, visited, depth + 1);
            }
        }
    }

    private void ResolveInclude(
        string include,
        TextMateGrammar currentGrammar,
        List<(TextMateRule Rule, TextMateGrammar Grammar)> results,
        HashSet<string> visited,
        int depth)
    {
        if (depth > 16 || string.IsNullOrEmpty(include))
            return;

        if (include == "$self")
        {
            var key = "$self:" + currentGrammar.ScopeName;
            if (visited.Add(key))
                ExpandPatterns(currentGrammar.Patterns, currentGrammar, results, visited, depth + 1);
            return;
        }

        if (include == "$base")
        {
            var key = "$base:" + _rootGrammar.ScopeName;
            if (visited.Add(key))
                ExpandPatterns(_rootGrammar.Patterns, _rootGrammar, results, visited, depth + 1);
            return;
        }

        if (include[0] == '#')
        {
            var repoKey = include[1..];
            var visitKey = currentGrammar.ScopeName + "#" + repoKey;
            if (!visited.Add(visitKey)) return;
            if (currentGrammar.Repository.TryGetValue(repoKey, out var repoRule))
            {
                ExpandSingleRepositoryRule(repoRule, currentGrammar, results, visited, depth + 1);
            }
            return;
        }

        // External scope or external scope#repo
        var hashIdx = include.IndexOf('#');
        if (hashIdx > 0)
        {
            var extScope = include[..hashIdx];
            var repoKey = include[(hashIdx + 1)..];
            var visitKey = extScope + "#" + repoKey;
            if (!visited.Add(visitKey)) return;
            var extGrammar = _locator.TryGetGrammar(extScope);
            if (extGrammar is not null && extGrammar.Repository.TryGetValue(repoKey, out var repoRule))
            {
                ExpandSingleRepositoryRule(repoRule, extGrammar, results, visited, depth + 1);
            }
            return;
        }

        var extVisit = "ext:" + include;
        if (!visited.Add(extVisit)) return;
        var targetGrammar = _locator.TryGetGrammar(include);
        if (targetGrammar is not null)
        {
            ExpandPatterns(targetGrammar.Patterns, targetGrammar, results, visited, depth + 1);
        }
    }

    private void ExpandSingleRepositoryRule(
        TextMateRule repoRule,
        TextMateGrammar grammar,
        List<(TextMateRule Rule, TextMateGrammar Grammar)> results,
        HashSet<string> visited,
        int depth)
    {
        if (repoRule.IsIncludeOnly)
        {
            ResolveInclude(repoRule.Include!, grammar, results, visited, depth + 1);
        }
        else if (repoRule.MatchPattern is not null || repoRule.BeginPattern is not null)
        {
            results.Add((repoRule, grammar));
        }
        else if (repoRule.Patterns is { Count: > 0 })
        {
            ExpandPatterns(repoRule.Patterns, grammar, results, visited, depth + 1);
        }
    }

    private CandidateMatch? FindBestMatch(
        string input,
        int lineLength,
        int pos,
        TextMateRuleState state,
        List<(TextMateRule Rule, TextMateGrammar Grammar)> rules)
    {
        CandidateMatch? best = null;
        bool applyEndLast = state.Rule?.ApplyEndPatternLast == true;

        void ConsiderEnd()
        {
            if (state.EndRegex is null) return;
            var endMatch = TryMatch(state.EndRegex, input, pos);
            if (endMatch is null || !endMatch.Success || endMatch.Index > lineLength)
                return;

            var cand = new CandidateMatch(endMatch.Index, endMatch.Length, endMatch, state.Rule, state.Grammar, IsEndMatch: true);
            if (!best.HasValue || cand.Index < best.Value.Index)
            {
                best = cand;
            }
        }

        if (!applyEndLast)
        {
            ConsiderEnd();
            if (best is { Index: var idx } && idx == pos)
                return best;
        }

        for (int i = 0; i < rules.Count; i++)
        {
            var (rule, grammar) = rules[i];
            Regex? regex;
            bool hasAnchorG;
            if (rule.IsMatchRule)
            {
                regex = rule.GetMatchRegex();
                hasAnchorG = rule.MatchHasAnchorG;
            }
            else
            {
                regex = rule.GetBeginRegex();
                hasAnchorG = rule.BeginHasAnchorG;
            }

            if (regex is null) continue;
            if (hasAnchorG && (state.AnchorPos < 0 || pos != state.AnchorPos))
                continue;

            var m = TryMatch(regex, input, pos);
            if (m is null || !m.Success) continue;
            if (hasAnchorG && m.Index != state.AnchorPos) continue;
            // At pos == lineLength (EOL), only end patterns should fire; skip non-end rules at EOL
            // unless it's a \G begin right after an EOL match.
            if (m.Index >= lineLength && !hasAnchorG) continue;

            if (!best.HasValue || m.Index < best.Value.Index)
            {
                best = new CandidateMatch(m.Index, m.Length, m, rule, grammar, IsEndMatch: false);
                if (m.Index == pos && (!applyEndLast || state.EndRegex is null))
                {
                    return best;
                }
            }
        }

        if (applyEndLast)
        {
            ConsiderEnd();
        }

        return best;
    }

    private void EmitMatchWithCaptures(
        string input,
        int lineLength,
        Match match,
        int matchStart,
        int matchEnd,
        string[] baseScopes,
        IReadOnlyDictionary<int, TextMateCapture>? captures,
        TextMateGrammar grammar,
        List<RawScopeSpan> output)
    {
        if (matchEnd <= matchStart)
            return;

        if (captures is null || captures.Count == 0)
        {
            EmitSpan(output, matchStart, matchEnd, baseScopes);
            return;
        }

        // Apply capture group 0 scope if present.
        var outerScopes = baseScopes;
        if (captures.TryGetValue(0, out var cap0) && cap0.Name is not null)
        {
            outerScopes = AppendScope(outerScopes, cap0.Name);
        }

        // Collect sub-captures (group >= 1) that succeeded within [matchStart, matchEnd].
        List<(int Start, int End, TextMateCapture Capture)>? subCaps = null;
        for (int g = 1; g < match.Groups.Count; g++)
        {
            if (!captures.TryGetValue(g, out var cap)) continue;
            var grp = match.Groups[g];
            if (!grp.Success || grp.Length == 0) continue;
            int gs = Math.Clamp(grp.Index, matchStart, matchEnd);
            int ge = Math.Clamp(grp.Index + grp.Length, matchStart, matchEnd);
            if (ge <= gs) continue;

            subCaps ??= new List<(int, int, TextMateCapture)>(4);
            subCaps.Add((gs, ge, cap));
        }

        if (subCaps is null || subCaps.Count == 0)
        {
            if (cap0?.Patterns is { Count: > 0 })
            {
                TokenizeNestedCapture(input, matchStart, matchEnd, outerScopes, cap0.Patterns, grammar, output);
            }
            else
            {
                EmitSpan(output, matchStart, matchEnd, outerScopes);
            }
            return;
        }

        subCaps.Sort(static (a, b) =>
        {
            int cmp = a.Start.CompareTo(b.Start);
            return cmp != 0 ? cmp : b.End.CompareTo(a.End);
        });

        int cursor = matchStart;
        for (int i = 0; i < subCaps.Count; i++)
        {
            var (gs, ge, cap) = subCaps[i];
            if (gs < cursor)
            {
                // Nested or overlapping inner capture; skip already-painted prefix
                if (ge <= cursor) continue;
                gs = cursor;
            }

            if (gs > cursor)
            {
                EmitSpan(output, cursor, gs, outerScopes);
            }

            var capScopes = AppendScope(outerScopes, cap.Name);
            if (cap.Patterns is { Count: > 0 })
            {
                TokenizeNestedCapture(input, gs, ge, capScopes, cap.Patterns, grammar, output);
            }
            else
            {
                EmitSpan(output, gs, ge, capScopes);
            }
            cursor = ge;
        }

        if (cursor < matchEnd)
        {
            EmitSpan(output, cursor, matchEnd, outerScopes);
        }
    }

    private void TokenizeNestedCapture(
        string fullInput,
        int start,
        int end,
        string[] scopes,
        IReadOnlyList<TextMateRule> patterns,
        TextMateGrammar grammar,
        List<RawScopeSpan> output)
    {
        if (end <= start) return;
        var slice = fullInput[start..end];
        var syntheticRule = new TextMateRule(patterns: patterns);
        var nestedState = new TextMateRuleState(null, grammar, syntheticRule, null, null, scopes, null, anchorPos: 0, depth: 0);
        var nestedSpans = new List<RawScopeSpan>(8);
        TokenizeLineCore(slice, nestedState, nestedSpans);
        if (nestedSpans.Count == 0)
        {
            EmitSpan(output, start, end, scopes);
            return;
        }

        for (int i = 0; i < nestedSpans.Count; i++)
        {
            var s = nestedSpans[i];
            EmitSpan(output, start + s.Start, start + s.End, s.Scopes);
        }
    }

    private static Match? TryMatch(Regex regex, string input, int startAt)
    {
        try
        {
            return regex.Match(input, startAt);
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }

    private static string[] GetEffectiveScopes(TextMateRuleState state) =>
        state.ContentScope is null ? state.Scopes : AppendScope(state.Scopes, state.ContentScope);

    private static string[] AppendScope(string[] scopes, string? added)
    {
        if (string.IsNullOrWhiteSpace(added))
            return scopes;

        var result = new string[scopes.Length + 1];
        Array.Copy(scopes, result, scopes.Length);
        result[scopes.Length] = added;
        return result;
    }

    private static void EmitSpan(List<RawScopeSpan> output, int start, int end, string[] scopes)
    {
        if (end <= start) return;
        output.Add(new RawScopeSpan(start, end, scopes));
    }

    private static string GetPrimaryScopeName(TextMateRuleState state) =>
        GetPrimaryScopeName(GetEffectiveScopes(state));

    private static string GetPrimaryScopeName(string[] scopes)
    {
        for (int i = scopes.Length - 1; i >= 0; i--)
        {
            if (!string.IsNullOrWhiteSpace(scopes[i]))
                return scopes[i];
        }
        return string.Empty;
    }

    /// <summary>
    /// Resolves the deepest explicitly matched theme rule from the active TextMate scope stack,
    /// falling back to semantic segment inference for non-standard extension scopes (such as <c>sas.commentblock</c>
    /// or <c>sas.string.quoted.double</c>).
    /// </summary>
    internal static uint ResolveMetadata(
        TokenTheme tokenTheme,
        LanguageId languageId,
        string[] scopes,
        string? extraScope)
    {
        // Walk from innermost (most specific) scope to outermost.
        if (!string.IsNullOrWhiteSpace(extraScope) &&
            TryMatchScopeString(tokenTheme, languageId, extraScope!, out var extraMeta))
        {
            return extraMeta;
        }

        for (int i = scopes.Length - 1; i >= 0; i--)
        {
            if (TryMatchScopeString(tokenTheme, languageId, scopes[i], out var meta))
                return meta;
        }

        // Second pass: semantic fallback for non-standard prefixed scopes (e.g. `sas.commentblock`, `sas.string.quoted.*`).
        if (!string.IsNullOrWhiteSpace(extraScope) &&
            TryMatchFallbackScope(tokenTheme, languageId, extraScope!, out var extraFallback))
        {
            return extraFallback;
        }

        for (int i = scopes.Length - 1; i >= 0; i--)
        {
            if (TryMatchFallbackScope(tokenTheme, languageId, scopes[i], out var fallbackMeta))
                return fallbackMeta;
        }

        return tokenTheme.Match(languageId, string.Empty);
    }

    private static bool TryMatchScopeString(
        TokenTheme tokenTheme,
        LanguageId languageId,
        string scopeEntry,
        out uint metadata)
    {
        metadata = 0;
        if (string.IsNullOrWhiteSpace(scopeEntry))
            return false;

        // A TextMate `name` can contain space-separated scopes; try from rightmost (most specific) to leftmost.
        if (!scopeEntry.Contains(' '))
        {
            if (tokenTheme.TryMatchRule(scopeEntry, out _, out _))
            {
                metadata = tokenTheme.Match(languageId, scopeEntry);
                return true;
            }
            return false;
        }

        var parts = scopeEntry.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int i = parts.Length - 1; i >= 0; i--)
        {
            if (tokenTheme.TryMatchRule(parts[i], out _, out _))
            {
                metadata = tokenTheme.Match(languageId, parts[i]);
                return true;
            }
        }
        return false;
    }

    private static bool TryMatchFallbackScope(
        TokenTheme tokenTheme,
        LanguageId languageId,
        string scopeEntry,
        out uint metadata)
    {
        metadata = 0;
        if (string.IsNullOrWhiteSpace(scopeEntry))
            return false;

        var lower = scopeEntry.ToLowerInvariant();
        string? mapped = null;
        if (lower.Contains("comment", StringComparison.Ordinal))
            mapped = "comment";
        else if (lower.Contains(".string", StringComparison.Ordinal) || lower.StartsWith("string", StringComparison.Ordinal))
            mapped = "string";
        else if (lower.Contains(".regexp", StringComparison.Ordinal) || lower.Contains(".regex", StringComparison.Ordinal))
            mapped = "regexp";
        else if (lower.Contains(".numeric", StringComparison.Ordinal) || lower.Contains(".number", StringComparison.Ordinal))
            mapped = "number";
        else if (lower.Contains(".keyword", StringComparison.Ordinal))
            mapped = "keyword";
        else if (lower.Contains(".operator", StringComparison.Ordinal))
            mapped = "operator";
        else if (lower.Contains(".function", StringComparison.Ordinal))
            mapped = "function";
        else if (lower.Contains(".variable", StringComparison.Ordinal))
            mapped = "variable";
        else if (lower.Contains(".type", StringComparison.Ordinal))
            mapped = "type";

        if (mapped is not null && tokenTheme.TryMatchRule(mapped, out _, out _))
        {
            metadata = tokenTheme.Match(languageId, mapped);
            return true;
        }
        return false;
    }
}

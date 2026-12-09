// Ported from vscode (src/vs/editor/standalone/common/monarch/monarchCompile.ts, commit b57d5c9e), MIT license.
//
// Differences:
// - The definition is a typed MonarchLanguage (MonarchTypes.cs), so most of upstream's type checks of the JSON are
//   done by the types; the checks that remain (an undefined state or attribute, a bad bracket) throw as upstream.
// - compileRegExp translates the JavaScript source with JsRegex.TranslateMonarch and builds a .NET Regex with
//   RegexOptions.ECMAScript (\d, \w, \b ASCII-only, as in JavaScript without u) and IgnoreCase for the i flag. The
//   compiled expressions of a definition are cached by source and flags in the lexer, so a pattern used by many rules
//   is built once.
// - The lexer matches a rule's ^(?:...) at the position in the line with Regex.Match(line, position, length), whose
//   input is that slice only: ^ anchors at the position and what is before it is invisible to \b and lookbehinds, as
//   upstream's match on line.substr(position), without copying the rest of the line.
// - Unmatched capture groups are empty strings in the matches array (upstream: undefined, which the lexer treats as
//   empty where it reads them).

using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace AwA.Arc.Editor.Standalone.Monarch;

/// <summary>Compiles a Monarch language definition into a checked lexer.</summary>
internal static class MonarchCompile
{
    private delegate bool SpanPredicate(ReadOnlySpan<char> value);

    private static readonly Regex s_attributeReference = new(@"@(\w+)", RegexOptions.CultureInvariant);
    private static readonly Regex s_stateReference = new(@"\$[sS](\d\d?)", RegexOptions.CultureInvariant);
    private static readonly Regex s_guardKey = new(@"^\$(([sS]?)(\d\d?)|#)(.*)$", RegexOptions.CultureInvariant | RegexOptions.Singleline);
    private static readonly Regex s_guardOperator = new(@"^(@|!@|~|!~|==|!=)(.*)$", RegexOptions.CultureInvariant | RegexOptions.Singleline);
    private static readonly Regex s_word = new(@"^\w*$", RegexOptions.CultureInvariant | RegexOptions.ECMAScript);
    private static readonly Regex s_words = new(@"^(\w|\|)*$", RegexOptions.CultureInvariant | RegexOptions.ECMAScript);
    private static readonly Regex s_nextSpecial = new(@"^(@pop|@push|@popall)$", RegexOptions.CultureInvariant);

    private static (Func<string, bool> StringMatcher, SpanPredicate SpanMatcher) CreateKeywordMatcher(IReadOnlyList<string> arr, bool caseInsensitive)
    {
        var comparer = caseInsensitive ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var set = arr.ToFrozenSet(comparer);
#if NET9_0_OR_GREATER
        var lookup = set.GetAlternateLookup<ReadOnlySpan<char>>();
        return (set.Contains, span => lookup.Contains(span));
#else
        return (set.Contains, span => set.Contains(span.ToString()));
#endif
    }

    // Lexer helpers

    /// <summary>
    /// Compiles a regular expression string, adding the 'i' flag if 'ignoreCase' is set, and the 'u' flag if 'unicode' is
    /// set. Also replaces <c>@\w+</c> sequences with the content of the specified attribute; <c>@@</c> stands for a
    /// literal <c>@</c>. With <paramref name="handleSn"/>, a pattern with <c>$Sn</c> becomes a function of the state.
    /// </summary>
    internal static (Regex? Regex, Func<string, Regex>? Dynamic) CompileRegExp(CompiledLexer lexer, string str, bool handleSn) =>
        CompileRegExp(lexer, str, handleSn, out _);

    internal static (Regex? Regex, Func<string, Regex>? Dynamic) CompileRegExp(CompiledLexer lexer, string str, bool handleSn, out string? expandedStaticPattern)
    {
        expandedStaticPattern = null;
        // @@ must be interpreted as a literal @, so we replace all occurences of @@ with a placeholder character
        str = str.Replace("@@", "\x01", StringComparison.Ordinal);

        var n = 0;
        bool hadExpansion;
        do
        {
            hadExpansion = false;
            var current = str;
            str = s_attributeReference.Replace(str, m =>
            {
                hadExpansion = true;
                var attr = m.Groups[1].Value;
                string sub;
                var value = lexer.Attributes[attr];
                if (lexer.GetStringAttribute(attr) is { } text)
                {
                    sub = text;
                }
                else if (value is { Kind: MonarchValueKind.RegExp })
                {
                    sub = value.Text!;
                }
                else if (value is null)
                {
                    throw MonarchCommon.CreateError(lexer, "language definition does not contain attribute '" + attr + "', used at: " + current);
                }
                else
                {
                    throw MonarchCommon.CreateError(lexer, "attribute reference '" + attr + "' must be a string, used at: " + current);
                }

                return MonarchCommon.Empty(sub) ? string.Empty : "(?:" + sub + ")";
            });
            n++;
        }
        while (hadExpansion && n < 5);

        // handle escaped @@
        str = str.Replace('\x01', '@');

        // handle $Sn (thread-safe bounded cache so compiled lexers can be shared across editors without unbounded growth)
        if (handleSn && s_stateReference.IsMatch(str))
        {
            const int MaxDynamicRegexCache = 128;
            var cache = new ConcurrentDictionary<string, Regex>(StringComparer.Ordinal);
            var cacheCount = 0;
            var pattern = str;
            return (null, state =>
            {
                if (cache.TryGetValue(state, out var existing))
                {
                    return existing;
                }
                var compiled = CreateRegex(lexer, MonarchCommon.SubstituteMatchesRe(lexer, pattern, state), cache: false);
                if (Volatile.Read(ref cacheCount) < MaxDynamicRegexCache)
                {
                    if (cache.TryAdd(state, compiled))
                    {
                        Interlocked.Increment(ref cacheCount);
                        return compiled;
                    }
                    if (cache.TryGetValue(state, out var raced))
                    {
                        return raced;
                    }
                }
                return compiled;
            });
        }

        expandedStaticPattern = str;
        return (CreateRegex(lexer, str, cache: true), null);
    }

    private static Regex CreateRegex(CompiledLexer lexer, string source, bool cache)
    {
        if (cache && lexer.RegexCache.TryGetValue(source, out var cached))
        {
            return cached;
        }

        var options = RegexOptions.ECMAScript | RegexOptions.CultureInvariant;
        if (RuntimeFeature.IsDynamicCodeCompiled)
        {
            options |= RegexOptions.Compiled;
        }
        if (lexer.IgnoreCase)
        {
            options |= RegexOptions.IgnoreCase;
        }

        Regex regex;
        try
        {
            var translated = Model.JsRegex.TranslateMonarch(source, lexer.Unicode);
            regex = new Regex(translated, options, Model.JsRegex.MatchTimeout);
        }
        catch (ArgumentException e)
        {
            throw MonarchCommon.CreateError(lexer, "invalid regular expression /" + source + "/: " + e.Message);
        }

        if (cache)
        {
            lexer.RegexCache[source] = regex;
        }

        return regex;
    }

    /// <summary>Upstream's regex.test for a guard: the whole string matched by an anchored, non-sticky expression.</summary>
    private static bool Test(Regex regex, string s) => regex.IsMatch(s);

    // Compiles guard functions for case matches.

    private static string? SelectScrutinee(string id, string[] matches, string state, int num)
    {
        if (num < 0)
        {
            return id;
        }

        if (num < matches.Length)
        {
            return matches[num];
        }

        if (num >= 100)
        {
            num -= 100;
            var parts = MonarchCommon.SplitState(state);
            if (num < parts.Length)
            {
                return parts[num];
            }
        }

        return null;
    }

    private delegate bool SpanBranchTest(ReadOnlySpan<char> id, string state, bool eos);

    private sealed record Branch(
        string Name,
        CompiledAction Value,
        Func<string, string[], string, bool, bool>? Test,
        SpanBranchTest? SpanTest,
        bool IsAlwaysMatch = false);

    private static Branch CreateGuard(CompiledLexer lexer, string ruleName, string tkey, CompiledAction val)
    {
        // get the scrutinee and pattern
        var scrut = -1; // -1: $!, 0-99: $n, 100+n: $Sn
        var oppat = tkey;
        var matches = s_guardKey.Match(tkey);
        if (matches.Success)
        {
            if (matches.Groups[3].Success && matches.Groups[3].Value.Length > 0)
            {
                // if digits
                scrut = int.Parse(matches.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture);
                if (matches.Groups[2].Value.Length > 0)
                {
                    scrut += 100; // if [sS] present
                }
            }

            oppat = matches.Groups[4].Value;
        }

        // get operator
        var op = "~";
        var pat = oppat;
        if (string.IsNullOrEmpty(oppat))
        {
            op = "!=";
            pat = string.Empty;
        }
        else if (s_word.IsMatch(pat))
        {
            // just a word
            op = "==";
        }
        else
        {
            var opMatch = s_guardOperator.Match(oppat);
            if (opMatch.Success)
            {
                op = opMatch.Groups[1].Value;
                pat = opMatch.Groups[2].Value;
            }
        }

        // set the tester function
        Func<string, string, string[], string, bool, bool> tester;
        SpanPredicate? spanTester = null;

        // special case a regexp that matches just words
        if ((op == "~" || op == "!~") && s_words.IsMatch(pat))
        {
            var (inWords, inWordsSpan) = CreateKeywordMatcher(pat.Split('|'), lexer.IgnoreCase);
            var expect = op == "~";
            tester = (s, _, _, _, _) => expect ? inWords(s) : !inWords(s);
            spanTester = span => expect ? inWordsSpan(span) : !inWordsSpan(span);
        }
        else if (op == "@" || op == "!@")
        {
            var words = lexer.Attributes[pat];
            if (words is null)
            {
                throw MonarchCommon.CreateError(lexer, "the @ match target '" + pat + "' is not defined, in rule: " + ruleName);
            }

            if (words.Kind != MonarchValueKind.StringArray)
            {
                throw MonarchCommon.CreateError(lexer, "the @ match target '" + pat + "' must be an array of strings, in rule: " + ruleName);
            }

            var (inWords, inWordsSpan) = CreateKeywordMatcher(words.Words!, lexer.IgnoreCase);
            var expect = op == "@";
            tester = (s, _, _, _, _) => expect ? inWords(s) : !inWords(s);
            spanTester = span => expect ? inWordsSpan(span) : !inWordsSpan(span);
        }
        else if (op == "~" || op == "!~")
        {
            if (pat.IndexOf('$') < 0)
            {
                // precompile regular expression
                var re = CompileRegExp(lexer, "^" + pat + "$", false).Regex!;
                var expect = op == "~";
                tester = (s, _, _, _, _) => expect ? Test(re, s) : !Test(re, s);
                spanTester = span => expect ? re.IsMatch(span) : !re.IsMatch(span);
            }
            else
            {
                tester = (s, id, matchesArr, state, _) =>
                {
                    var re = CompileRegExp(lexer, "^" + MonarchCommon.SubstituteMatches(lexer, pat, id, matchesArr, state) + "$", false).Regex!;
                    return Test(re, s);
                };
            }
        }
        else
        {
            // if (op==='==' || op==='!=')
            var patx = MonarchCommon.FixCase(lexer, pat);
            if (pat.IndexOf('$') < 0)
            {
                var expect = op == "==";
                var comparison = lexer.IgnoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
                tester = (s, _, _, _, _) => expect ? string.Equals(s, patx, comparison) : !string.Equals(s, patx, comparison);
                spanTester = span => expect ? span.Equals(patx, comparison) : !span.Equals(patx, comparison);
            }
            else
            {
                tester = (s, id, matchesArr, state, _) =>
                {
                    var patexp = MonarchCommon.SubstituteMatches(lexer, patx, id, matchesArr, state);
                    return op == "==" ? s == patexp : s != patexp;
                };
            }
        }

        // return the branch object
        if (scrut == -1 || scrut == 0)
        {
            SpanBranchTest? spanBranch = spanTester is { } st ? (span, _, _) => st(span) : null;
            return new Branch(tkey, val, (id, matchesArr, state, eos) => tester(id, id, matchesArr, state, eos), spanBranch);
        }

        if (scrut >= 100 && spanTester is { } stateSpanTester)
        {
            var statePartIndex = scrut - 100;
            return new Branch(
                tkey,
                val,
                (id, matchesArr, state, eos) =>
                {
                    var scrutinee = SelectScrutinee(id, matchesArr, state, scrut);
                    return tester(string.IsNullOrEmpty(scrutinee) ? string.Empty : scrutinee, id, matchesArr, state, eos);
                },
                (_, state, _) => stateSpanTester(MonarchCommon.GetStatePartSpan(state, statePartIndex)));
        }

        return new Branch(tkey, val, (id, matchesArr, state, eos) =>
        {
            var scrutinee = SelectScrutinee(id, matchesArr, state, scrut);
            return tester(string.IsNullOrEmpty(scrutinee) ? string.Empty : scrutinee, id, matchesArr, state, eos);
        }, null);
    }

    private static string? ResolveStaticToken(CompiledLexer lexer, string token)
    {
        if (token == "@rematch" || token.StartsWith("@brackets", StringComparison.Ordinal))
        {
            return null;
        }

        return token.Length == 0 ? string.Empty : MonarchCommon.Sanitize(token + lexer.TokenPostfix);
    }

    /// <summary>
    /// Builds a cached zero-allocation resolver for token templates containing only a single <c>$0</c> or <c>$#</c>
    /// (for example C#'s <c>keyword.$0</c>). Returns null for templates referencing capture groups or state parts.
    /// </summary>
    private static MonarchSpanTokenResolver? TryCreateSimpleTokenResolver(CompiledLexer lexer, string tokenTemplate)
    {
        if (tokenTemplate.StartsWith("@brackets", StringComparison.Ordinal) || tokenTemplate == "@rematch")
        {
            return null;
        }

        var firstDollar = tokenTemplate.IndexOf('$');
        if (firstDollar < 0 || firstDollar + 1 >= tokenTemplate.Length)
        {
            return null;
        }

        // Only a single $0 or $# substitution with no other '$' anywhere in the template.
        var marker = tokenTemplate[firstDollar + 1];
        if (marker is not ('0' or '#'))
        {
            return null;
        }

        var afterMarker = firstDollar + 2;
        if (marker == '0' && afterMarker < tokenTemplate.Length && char.IsAsciiDigit(tokenTemplate[afterMarker]))
        {
            // $01 etc. — keep general path
            return null;
        }

        if (tokenTemplate.IndexOf('$', afterMarker) >= 0)
        {
            return null;
        }

        var prefix = tokenTemplate[..firstDollar];
        var suffix = tokenTemplate[afterMarker..] + lexer.TokenPostfix;
        var ignoreCase = lexer.IgnoreCase;
        var comparer = ignoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        var cache = new ConcurrentDictionary<string, string>(comparer);
        var cacheCount = 0;
        var emptyResolved = MonarchCommon.Sanitize(prefix + suffix);

        return matched =>
        {
            if (matched.IsEmpty)
            {
                return emptyResolved;
            }

#if NET9_0_OR_GREATER
            if (cache.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(matched, out var cached))
            {
                return cached;
            }
#else
            var keyLookup = matched.ToString();
            if (cache.TryGetValue(keyLookup, out var cached))
            {
                return cached;
            }
#endif
            var key = matched.ToString();
            var middle = ignoreCase ? key.ToLowerInvariant() : key;
            var resolved = MonarchCommon.Sanitize(prefix + middle + suffix);
            // Keep bounded for arbitrary identifiers if ever used outside keyword guards.
            if (Volatile.Read(ref cacheCount) < 1024 && cache.TryAdd(key, resolved))
            {
                Interlocked.Increment(ref cacheCount);
            }

            return resolved;
        };
    }

    /// <summary>Compiles an action: i.e. optimize regular expressions and case matches and do many sanity checks.</summary>
    private static CompiledAction CompileAction(CompiledLexer lexer, string ruleName, MonarchAction? action)
    {
        if (action is null)
        {
            return new CompiledAction { Token = string.Empty, ResolvedToken = string.Empty };
        }

        if (action.IsString)
        {
            var text = action.Text!;
            return CompiledAction.FromString(text, ResolveStaticToken(lexer, text)); // { token: action }
        }

        if (action.Token is not null)
        {
            // only copy specific typed fields (only happens once during compile Lexer)
            var bracket = MonarchBracket.None;
            if (action.Bracket is { } bracketText)
            {
                bracket = bracketText switch
                {
                    "@open" => MonarchBracket.Open,
                    "@close" => MonarchBracket.Close,
                    _ => throw MonarchCommon.CreateError(lexer, "a 'bracket' attribute must be either '@open' or '@close', in rule: " + ruleName),
                };
            }

            string? next = null;
            if (!string.IsNullOrEmpty(action.Next))
            {
                next = action.Next;
                if (!s_nextSpecial.IsMatch(next))
                {
                    if (next[0] == '@')
                    {
                        next = next[1..]; // peel off starting @ sign
                    }

                    if (next.IndexOf('$') < 0)
                    {
                        // no dollar substitution, we can check if the state exists
                        if (!MonarchCommon.StateExists(lexer, MonarchCommon.SubstituteMatches(lexer, next, string.Empty, [], string.Empty)))
                        {
                            throw MonarchCommon.CreateError(lexer, "the next state '" + action.Next + "' is not defined in rule: " + ruleName);
                        }
                    }
                }
            }

            if (action.NextEmbedded is not null)
            {
                lexer.UsesEmbedded = true;
            }

            var tokenSubst = action.Token.IndexOf('$') >= 0;
            var spanTokenResolver = tokenSubst ? TryCreateSimpleTokenResolver(lexer, action.Token) : null;
            var needsMatches = (tokenSubst && spanTokenResolver is null)
                || (next is not null && next.IndexOf('$') >= 0)
                || (action.SwitchTo is not null && action.SwitchTo.IndexOf('$') >= 0)
                || (action.NextEmbedded is not null && action.NextEmbedded.IndexOf('$') >= 0)
                || (action.Log is not null && action.Log.IndexOf('$') >= 0);

            return new CompiledAction
            {
                Token = action.Token,
                TokenSubst = tokenSubst,
                ResolvedToken = tokenSubst ? null : ResolveStaticToken(lexer, action.Token),
                SpanTokenResolver = spanTokenResolver,
                NeedsMatches = needsMatches,
                Bracket = bracket,
                Next = next,
                GoBack = action.GoBack,
                SwitchTo = action.SwitchTo,
                Log = action.Log,
                NextEmbedded = action.NextEmbedded,
            };
        }

        if (action.Array is { } array)
        {
            var results = new CompiledAction[array.Count];
            var allChildrenSpanSafe = true;
            for (var i = 0; i < array.Count; i++)
            {
                results[i] = CompileAction(lexer, ruleName, array[i]);
                if (results[i].NeedsMatches)
                {
                    allChildrenSpanSafe = false;
                }
            }

            return new CompiledAction { Group = results, NeedsMatches = true, GroupUsesSpan = allChildrenSpanSafe };
        }

        if (action.Cases is { } actionCases)
        {
            // build an array of test cases
            var cases = new List<Branch>();

            var hasEmbeddedEndInCases = false;
            var canUseSpan = true;
            // for each case, push a test function and result value
            foreach (var (tkey, value) in actionCases)
            {
                var val = CompileAction(lexer, ruleName, value);

                // what kind of case
                Branch branch;
                if (tkey is "@default" or "@" or "")
                {
                    branch = new Branch(tkey, val, null, null, IsAlwaysMatch: true);
                }
                else if (tkey == "@eos")
                {
                    branch = new Branch(tkey, val, static (_, _, _, eos) => eos, static (_, _, eos) => eos);
                }
                else
                {
                    branch = CreateGuard(lexer, ruleName, tkey, val); // call separate function to avoid local variable capture
                }

                cases.Add(branch);
                if ((!branch.IsAlwaysMatch && branch.SpanTest is null) || val.NeedsMatches)
                {
                    canUseSpan = false;
                }

                if (!hasEmbeddedEndInCases)
                {
                    hasEmbeddedEndInCases = !val.IsString && (val.HasEmbeddedEndInCases || val.NextEmbedded is "@pop" or "@popall");
                }
            }

            // create a matching function
            var branchArray = cases.ToArray();
            var def = CompiledAction.FromString(lexer.DefaultToken, ResolveStaticToken(lexer, lexer.DefaultToken));
            MonarchSpanCaseTest? spanTest = canUseSpan
                ? (span, state, eos) =>
                {
                    for (var i = 0; i < branchArray.Length; i++)
                    {
                        var c = branchArray[i];
                        if (c.IsAlwaysMatch || c.SpanTest!(span, state, eos))
                        {
                            return c.Value;
                        }
                    }

                    return def;
                }
                : null;

            return new CompiledAction
            {
                HasEmbeddedEndInCases = hasEmbeddedEndInCases,
                NeedsMatches = !canUseSpan,
                SpanTest = spanTest,
                Test = (id, matches, state, eos) =>
                {
                    for (var i = 0; i < branchArray.Length; i++)
                    {
                        var c = branchArray[i];
                        var didmatch = c.Test is null || c.Test(id, matches, state, eos);
                        if (didmatch)
                        {
                            return c.Value;
                        }
                    }

                    return def;
                },
            };
        }

        throw MonarchCommon.CreateError(lexer, "an action must be a string, an object with a 'token' or 'cases' attribute, or an array of actions; in rule: " + ruleName);
    }

    /// <summary>Monarch's Rule.setRegex.</summary>
    private static void SetRegex(CompiledLexer lexer, CompiledRule rule, string sregex)
    {
        rule.MatchOnlyAtLineStart = sregex.Length > 0 && sregex[0] == '^';
        rule.Name = rule.Name + ": " + sregex;
        var body = rule.MatchOnlyAtLineStart ? sregex[1..] : sregex;
        var (regex, dynamic) = CompileRegExp(lexer, "^(?:" + body + ")", true, out var expanded);
        rule.SetSearchRegexFactory(() => CompileRegExp(lexer, body, true));
        if (regex is not null)
        {
            rule.SetRegex(regex);
            if (expanded is not null && TryComputeFirstAsciiMask(expanded, lexer.IgnoreCase, out var lo, out var hi))
            {
                rule.FirstAsciiLow = lo;
                rule.FirstAsciiHigh = hi;
            }
        }
        else
        {
            rule.SetDynamicRegex(dynamic!);
        }
    }

    private static StateRuleDispatch BuildStateDispatch(IReadOnlyList<CompiledRule> rules)
    {
        if (rules.Count <= 64)
        {
            var masks = new ulong[128];
            for (var r = 0; r < rules.Count; r++)
            {
                var bit = 1UL << r;
                var lo = rules[r].FirstAsciiLow;
                var hi = rules[r].FirstAsciiHigh;
                for (var c = 0; c < 64; c++)
                {
                    if ((lo & (1UL << c)) != 0) masks[c] |= bit;
                    if ((hi & (1UL << c)) != 0) masks[64 + c] |= bit;
                }
            }
            return new StateRuleDispatch { AsciiMasks = masks };
        }

        var indices = new int[128][];
        var scratch = new List<int>(rules.Count);
        for (var ch = 0; ch < 128; ch++)
        {
            scratch.Clear();
            var isHigh = ch >= 64;
            var charBit = 1UL << (ch & 63);
            for (var r = 0; r < rules.Count; r++)
            {
                var ruleMask = isHigh ? rules[r].FirstAsciiHigh : rules[r].FirstAsciiLow;
                if ((ruleMask & charBit) != 0)
                {
                    scratch.Add(r);
                }
            }
            indices[ch] = scratch.ToArray();
        }
        return new StateRuleDispatch { AsciiIndices = indices };
    }

    /// <summary>
    /// Conservative static analyzer computing the set of ASCII characters (0..127) that may start a match of an
    /// expanded Monarch regex pattern <c>^(?:...)</c>. Returns false on any complex/nullable pattern so callers fall
    /// back to matching all ASCII characters (zero false negatives).
    /// </summary>
    private static bool TryComputeFirstAsciiMask(string pattern, bool ignoreCase, out ulong lo, out ulong hi)
    {
        lo = ulong.MaxValue;
        hi = ulong.MaxValue;
        var span = pattern.AsSpan();
        var pos = 0;
        if (!ParseAlt(span, ref pos, ignoreCase, out var rLo, out var rHi, out var nullable) || pos != span.Length || nullable)
        {
            return false;
        }
        lo = rLo;
        hi = rHi;
        return true;

        static void SetChar(ref ulong mLo, ref ulong mHi, int ch, bool ic)
        {
            if ((uint)ch >= 128u) return;
            if (ch < 64) mLo |= 1UL << ch;
            else mHi |= 1UL << (ch - 64);
            if (ic)
            {
                if (ch is >= 'A' and <= 'Z')
                {
                    var l = ch + 32;
                    mHi |= 1UL << (l - 64);
                }
                else if (ch is >= 'a' and <= 'z')
                {
                    var u = ch - 32;
                    mHi |= 1UL << (u - 64);
                }
            }
        }

        static void SetRange(ref ulong mLo, ref ulong mHi, int from, int to, bool ic)
        {
            var clampedEnd = Math.Min(to, 127);
            for (var c = Math.Max(0, from); c <= clampedEnd; c++)
            {
                SetChar(ref mLo, ref mHi, c, ic);
            }
        }

        static void SetEscapeClass(ref ulong mLo, ref ulong mHi, char esc)
        {
            // ECMAScript ASCII classes
            const ulong digitsLo = 0x03FF_0000_0000_0000UL; // '0'..'9' (48..57)
            const ulong wordHi = 0x07FF_FFFE_87FF_FFFEUL;   // 'A'..'Z' (65..90), '_' (95), 'a'..'z' (97..122)
            const ulong spaceLo = (1UL << '\t') | (1UL << '\n') | (1UL << '\v') | (1UL << '\f') | (1UL << '\r') | (1UL << ' ');
            switch (esc)
            {
                case 'd': mLo |= digitsLo; break;
                case 'D': mLo |= ~digitsLo; mHi |= ulong.MaxValue; break;
                case 'w': mLo |= digitsLo; mHi |= wordHi; break;
                case 'W': mLo |= ~digitsLo; mHi |= ~wordHi; break;
                case 's': mLo |= spaceLo; break;
                case 'S': mLo |= ~spaceLo; mHi |= ulong.MaxValue; break;
            }
        }

        static bool TryReadEscapeChar(ReadOnlySpan<char> s, ref int p, out int ch, out char classEsc)
        {
            ch = -1;
            classEsc = '\0';
            if (p >= s.Length) return false;
            var e = s[p++];
            switch (e)
            {
                case 'd': case 'D': case 'w': case 'W': case 's': case 'S':
                    classEsc = e;
                    return true;
                case 't': ch = '\t'; return true;
                case 'n': ch = '\n'; return true;
                case 'r': ch = '\r'; return true;
                case 'f': ch = '\f'; return true;
                case 'v': ch = '\v'; return true;
                case '0': ch = '\0'; return true;
                case 'x':
                    if (p + 2 <= s.Length && int.TryParse(s.Slice(p, 2), System.Globalization.NumberStyles.HexNumber, null, out var hx))
                    {
                        p += 2;
                        ch = hx;
                        return true;
                    }
                    return false;
                case 'u':
                    if (p < s.Length && s[p] == '{')
                    {
                        var endBrace = s[(p + 1)..].IndexOf('}');
                        if (endBrace > 0 && int.TryParse(s.Slice(p + 1, endBrace), System.Globalization.NumberStyles.HexNumber, null, out var uc))
                        {
                            p += endBrace + 2;
                            ch = uc;
                            return true;
                        }
                        return false;
                    }
                    if (p + 4 <= s.Length && int.TryParse(s.Slice(p, 4), System.Globalization.NumberStyles.HexNumber, null, out var hu))
                    {
                        p += 4;
                        ch = hu;
                        return true;
                    }
                    return false;
                case 'p': case 'P': case 'k': case 'c':
                case '1': case '2': case '3': case '4': case '5': case '6': case '7': case '8': case '9':
                    return false;
                default:
                    ch = e;
                    return true;
            }
        }

        static bool ParseCharClass(ReadOnlySpan<char> s, ref int p, bool ic, out ulong mLo, out ulong mHi)
        {
            mLo = 0;
            mHi = 0;
            if (p >= s.Length) return false;
            var negated = false;
            if (s[p] == '^')
            {
                negated = true;
                p++;
            }

            var first = true;
            while (p < s.Length)
            {
                if (s[p] == ']' && !first)
                {
                    p++;
                    if (negated)
                    {
                        mLo = ~mLo;
                        mHi = ~mHi;
                    }
                    return true;
                }
                first = false;

                int startCh;
                if (s[p] == '\\')
                {
                    p++;
                    if (!TryReadEscapeChar(s, ref p, out startCh, out var classEsc)) return false;
                    if (classEsc != '\0')
                    {
                        SetEscapeClass(ref mLo, ref mHi, classEsc);
                        continue;
                    }
                }
                else
                {
                    startCh = s[p++];
                }

                if (ic && startCh >= 128) return false;

                if (p + 1 < s.Length && s[p] == '-' && s[p + 1] != ']')
                {
                    p++; // consume '-'
                    int endCh;
                    if (s[p] == '\\')
                    {
                        p++;
                        if (!TryReadEscapeChar(s, ref p, out endCh, out var endClassEsc) || endClassEsc != '\0') return false;
                    }
                    else
                    {
                        endCh = s[p++];
                    }
                    if (ic && endCh >= 128) return false;
                    if (endCh < startCh) return false;
                    SetRange(ref mLo, ref mHi, startCh, endCh, ic);
                }
                else
                {
                    SetChar(ref mLo, ref mHi, startCh, ic);
                }
            }
            return false;
        }

        static bool TrySkipQuantifier(ReadOnlySpan<char> s, ref int p, out bool canBeZero)
        {
            canBeZero = false;
            if (p >= s.Length) return true;
            switch (s[p])
            {
                case '*':
                    canBeZero = true;
                    p++;
                    if (p < s.Length && s[p] == '?') p++;
                    return true;
                case '?':
                    canBeZero = true;
                    p++;
                    if (p < s.Length && s[p] == '?') p++;
                    return true;
                case '+':
                    p++;
                    if (p < s.Length && s[p] == '?') p++;
                    return true;
                case '{':
                    var close = s[(p + 1)..].IndexOf('}');
                    if (close <= 0) return true; // literal '{'
                    var body = s.Slice(p + 1, close);
                    var comma = body.IndexOf(',');
                    var minSpan = comma >= 0 ? body[..comma] : body;
                    if (int.TryParse(minSpan, out var minCount))
                    {
                        canBeZero = minCount == 0;
                        p += close + 2;
                        if (p < s.Length && s[p] == '?') p++;
                    }
                    return true;
                default:
                    return true;
            }
        }

        static bool SkipBalancedGroup(ReadOnlySpan<char> s, ref int p)
        {
            var depth = 1;
            var inClass = false;
            while (p < s.Length && depth > 0)
            {
                var c = s[p++];
                if (c == '\\')
                {
                    if (p < s.Length) p++;
                    continue;
                }
                if (inClass)
                {
                    if (c == ']') inClass = false;
                    continue;
                }
                if (c == '[') inClass = true;
                else if (c == '(') depth++;
                else if (c == ')') depth--;
            }
            return depth == 0;
        }

        static bool ParseAlt(ReadOnlySpan<char> s, ref int p, bool ic, out ulong mLo, out ulong mHi, out bool nullable)
        {
            mLo = 0;
            mHi = 0;
            nullable = false;
            while (true)
            {
                if (!ParseSeq(s, ref p, ic, out var sLo, out var sHi, out var sNull)) return false;
                mLo |= sLo;
                mHi |= sHi;
                nullable |= sNull;
                if (p < s.Length && s[p] == '|')
                {
                    p++;
                    continue;
                }
                return true;
            }
        }

        static bool ParseSeq(ReadOnlySpan<char> s, ref int p, bool ic, out ulong mLo, out ulong mHi, out bool nullable)
        {
            mLo = 0;
            mHi = 0;
            nullable = true;
            while (p < s.Length && s[p] != '|' && s[p] != ')')
            {
                if (!nullable)
                {
                    // Already found a mandatory leading atom; skip the rest of this branch quickly.
                    var c = s[p++];
                    if (c == '\\') { if (p < s.Length) p++; }
                    else if (c == '[')
                    {
                        var first = true;
                        while (p < s.Length)
                        {
                            var cc = s[p++];
                            if (cc == '\\') { if (p < s.Length) p++; }
                            else if (cc == ']' && !first) break;
                            first = false;
                        }
                    }
                    else if (c == '(')
                    {
                        if (!SkipBalancedGroup(s, ref p)) return false;
                    }
                    continue;
                }

                ulong aLo = 0, aHi = 0;
                bool aNull = false;
                var ch = s[p++];
                switch (ch)
                {
                    case '^':
                    case '$':
                        aNull = true;
                        break;
                    case '.':
                        aLo = ~((1UL << '\n') | (1UL << '\r'));
                        aHi = ulong.MaxValue;
                        break;
                    case '[':
                        if (!ParseCharClass(s, ref p, ic, out aLo, out aHi)) return false;
                        break;
                    case '\\':
                        if (p >= s.Length) return false;
                        if (s[p] is 'b' or 'B')
                        {
                            p++;
                            aNull = true;
                        }
                        else
                        {
                            if (!TryReadEscapeChar(s, ref p, out var escCh, out var classEsc)) return false;
                            if (classEsc != '\0') SetEscapeClass(ref aLo, ref aHi, classEsc);
                            else
                            {
                                if (ic && escCh >= 128) return false;
                                SetChar(ref aLo, ref aHi, escCh, ic);
                            }
                        }
                        break;
                    case '(':
                        if (p < s.Length && s[p] == '?')
                        {
                            if (p + 1 >= s.Length) return false;
                            var next = s[p + 1];
                            if (next == ':')
                            {
                                p += 2;
                                if (!ParseAlt(s, ref p, ic, out aLo, out aHi, out aNull)) return false;
                                if (p >= s.Length || s[p] != ')') return false;
                                p++;
                            }
                            else if (next is '=' or '!')
                            {
                                p += 2;
                                if (!SkipBalancedGroup(s, ref p)) return false;
                                aNull = true;
                            }
                            else
                            {
                                return false;
                            }
                        }
                        else
                        {
                            if (!ParseAlt(s, ref p, ic, out aLo, out aHi, out aNull)) return false;
                            if (p >= s.Length || s[p] != ')') return false;
                            p++;
                        }
                        break;
                    default:
                        if (ic && ch >= 128) return false;
                        SetChar(ref aLo, ref aHi, ch, ic);
                        break;
                }

                if (!TrySkipQuantifier(s, ref p, out var canBeZero)) return false;
                mLo |= aLo;
                mHi |= aHi;
                if (!aNull && !canBeZero)
                {
                    nullable = false;
                }
            }
            return true;
        }
    }

    /// <summary>
    /// Compiles a language definition: all regular expressions, case matches etc. are compiled and all include rules are
    /// expanded. Also compiles the bracket definitions, supplies defaults, and does many sanity checks.
    /// </summary>
    public static CompiledLexer Compile(string languageId, MonarchLanguage json, Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(json);

        // Create our lexer
        var lexer = new CompiledLexer
        {
            LanguageId = languageId,
            IncludeLF = json.IncludeLF ?? false,
            NoThrow = false, // raise exceptions during compilation
            MaxStack = 100,
            Start = json.Start,
            IgnoreCase = json.IgnoreCase ?? false,
            Unicode = json.Unicode ?? false,
            TokenPostfix = json.TokenPostfix ?? "." + languageId,
            DefaultToken = json.DefaultToken ?? "source",
            UsesEmbedded = false, // becomes true if we find a nextEmbedded action
            StateNames = new HashSet<string>(json.Tokenizer.Select(static s => s.Key), StringComparer.Ordinal),
            Attributes = json.Attributes,
            Log = log,
        };

        // Compile an array of rules into newrules where RegExp objects are created.
        void AddRules(string state, List<CompiledRule> newrules, IReadOnlyList<MonarchLanguageRule> rules)
        {
            foreach (var rule in rules)
            {
                if (rule.Include is { } includeText)
                {
                    var include = includeText;
                    if (include.Length > 0 && include[0] == '@')
                    {
                        include = include[1..]; // peel off starting @
                    }

                    if (!json.Tokenizer.TryGetValue(include, out var included))
                    {
                        throw MonarchCommon.CreateError(lexer, "include target '" + include + "' is not defined at: " + state);
                    }

                    AddRules(state + "." + include, newrules, included);
                }
                else
                {
                    var newrule = new CompiledRule(state);

                    // Set up new rule attributes
                    if (!rule.IsExpanded)
                    {
                        SetRegex(lexer, newrule, rule.Regex!);
                        if (rule.IsShortWithNext)
                        {
                            if (rule.Action!.IsString)
                            {
                                newrule.Action = CompileAction(lexer, newrule.Name, new MonarchAction { Token = rule.Action.Text, Next = rule.Next });
                            }
                            else if (rule.Action.Array is null)
                            {
                                newrule.Action = CompileAction(lexer, newrule.Name, rule.Action.WithNext(rule.Next));
                            }
                            else
                            {
                                // an array is an object in JavaScript too: upstream sets `next` as a property of the array,
                                // and compileAction, which compiles the array as a group, never reads it
                                newrule.Action = CompileAction(lexer, newrule.Name, rule.Action);
                            }
                        }
                        else
                        {
                            newrule.Action = CompileAction(lexer, newrule.Name, rule.Action);
                        }
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(rule.Regex))
                        {
                            throw MonarchCommon.CreateError(lexer, "a rule must either be an array, or an object with a 'regex' or 'include' field at: " + state);
                        }

                        if (rule.Name is { } name)
                        {
                            newrule.Name = name;
                        }

                        SetRegex(lexer, newrule, rule.Regex);
                        newrule.Action = CompileAction(lexer, newrule.Name, rule.Action);
                    }

                    newrules.Add(newrule);
                }
            }
        }

        // compile the tokenizer rules
        if (json.Tokenizer.Count == 0)
        {
            throw MonarchCommon.CreateError(lexer, "a language definition must define the 'tokenizer' attribute as an object");
        }

        foreach (var (key, rules) in json.Tokenizer)
        {
            lexer.Start ??= key;
            var newrules = new List<CompiledRule>();
            AddRules("tokenizer." + key, newrules, rules);
            lexer.Tokenizer[key] = newrules;
            lexer.StateDispatches[key] = BuildStateDispatch(newrules);
        }

        // Set simple brackets
        IReadOnlyList<MonarchLanguageBracket> jsonBrackets = json.Brackets ??
        [
            new("{", "}", "delimiter.curly"),
            new("[", "]", "delimiter.square"),
            new("(", ")", "delimiter.parenthesis"),
            new("<", ">", "delimiter.angle"),
        ];

        var brackets = new List<CompiledBracket>();
        var asciiBrackets = new (string SanitizedToken, string RawToken, MonarchBracket Kind)?[128];
        foreach (var desc in jsonBrackets)
        {
            if (desc.Open == desc.Close)
            {
                throw MonarchCommon.CreateError(lexer, "open and close brackets in a 'brackets' attribute must be different: " + desc.Open +
                    "\n hint: use the 'bracket' attribute if matching on equal brackets is required.");
            }

            var rawToken = desc.Token + lexer.TokenPostfix;
            var sanitizedToken = MonarchCommon.Sanitize(rawToken);
            var open = MonarchCommon.FixCase(lexer, desc.Open);
            var close = MonarchCommon.FixCase(lexer, desc.Close);
            brackets.Add(new CompiledBracket(rawToken, open, close, sanitizedToken));

            if (open.Length == 1 && open[0] < 128)
            {
                var ch = open[0];
                asciiBrackets[ch] ??= (sanitizedToken, rawToken, MonarchBracket.Open);
                if (lexer.IgnoreCase && char.IsAsciiLetter(ch))
                {
                    asciiBrackets[char.ToUpperInvariant(ch)] ??= (sanitizedToken, rawToken, MonarchBracket.Open);
                }
            }
            if (close.Length == 1 && close[0] < 128)
            {
                var ch = close[0];
                asciiBrackets[ch] ??= (sanitizedToken, rawToken, MonarchBracket.Close);
                if (lexer.IgnoreCase && char.IsAsciiLetter(ch))
                {
                    asciiBrackets[char.ToUpperInvariant(ch)] ??= (sanitizedToken, rawToken, MonarchBracket.Close);
                }
            }
        }

        lexer.Brackets = brackets;
        lexer.AsciiBrackets = asciiBrackets;
        lexer.DefaultAction = CompiledAction.FromString(lexer.DefaultToken, ResolveStaticToken(lexer, lexer.DefaultToken));

        // Disable throw so the syntax highlighter goes, no matter what
        lexer.NoThrow = true;
        return lexer;
    }
}

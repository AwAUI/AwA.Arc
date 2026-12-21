using System;
using System.Collections.Generic;

namespace AwA.Arc.Barcode;

/// <summary>
/// Pure .NET zero-dependency 1D linear barcode encoder supporting Code 128 (Auto/B/C), Code 39,
/// EAN-13, EAN-8, UPC-A, ITF (Interleaved 2 of 5), and Codabar with check-digit calculation and validation.
/// </summary>
public static class BarcodeEncoder
{
    // ISO/IEC 15417 Code 128 bar/space width patterns (107 entries; index 106 is Stop with 7 elements).
    private static readonly string[] s_code128Patterns =
    [
        "212222", "222122", "222221", "121223", "121322", "131222", "122213", "122312", "132212", "221213",
        "221312", "231212", "112232", "122132", "122231", "113222", "123122", "123221", "223211", "221132",
        "221231", "213212", "223112", "312131", "311222", "321122", "321221", "312212", "322112", "322211",
        "212123", "212321", "232121", "111323", "131123", "131321", "112313", "132113", "132311", "211313",
        "231113", "231311", "112133", "112331", "132131", "113123", "113321", "133121", "313121", "211331",
        "231131", "213113", "213311", "213131", "311123", "311321", "331121", "312113", "312311", "332111",
        "314111", "221411", "431111", "111224", "111422", "121124", "121421", "141122", "141221", "112214",
        "112412", "122114", "122411", "142112", "142211", "241211", "221114", "413111", "241112", "134111",
        "111242", "121142", "121241", "114212", "124112", "124211", "411212", "421112", "421211", "212141",
        "214121", "412121", "111143", "111341", "131141", "114113", "114311", "411113", "411311", "113141",
        "114131", "311141", "411131", "211412", "211214", "211232", "2331112",
    ];

    // ISO/IEC 16388 Code 39 patterns (n=narrow 1, w=wide 2; alternating bar/space starting with bar).
    private static readonly (char Char, string Pattern)[] s_code39Table =
    [
        ('0', "nnnwwnwnn"), ('1', "wnnwnnnnw"), ('2', "nnwwnnnnw"), ('3', "wnwwnnnnn"), ('4', "nnnwwnnnw"),
        ('5', "wnnwwnnnn"), ('6', "nnwwwnnnn"), ('7', "nnnwnnwnw"), ('8', "wnnwnnwnn"), ('9', "nnwwnnwnn"),
        ('A', "wnnnnwnnw"), ('B', "nnwnnwnnw"), ('C', "wnwnnwnnn"), ('D', "nnnnwwnnw"), ('E', "wnnnwwnnn"),
        ('F', "nnwnwwnnn"), ('G', "nnnnnwwnw"), ('H', "wnnnnwwnn"), ('I', "nnwnnwwnn"), ('J', "nnnnwwwnn"),
        ('K', "wnnnnnnww"), ('L', "nnwnnnnww"), ('M', "wnwnnnnwn"), ('N', "nnnnwnnww"), ('O', "wnnnwnnwn"),
        ('P', "nnwnwnnwn"), ('Q', "nnnnnnwww"), ('R', "wnnnnnwwn"), ('S', "nnwnnnwwn"), ('T', "nnnnwnwwn"),
        ('U', "wwnnnnnnw"), ('V', "nwwnnnnnw"), ('W', "wwwnnnnnn"), ('X', "nwnnwnnnw"), ('Y', "wwnnwnnnn"),
        ('Z', "nwwnwnnnn"), ('-', "nwnnnnwnw"), ('.', "wwnnnnwnn"), (' ', "nwwnnnwnn"), ('$', "nwnwnwnnn"),
        ('/', "nwnwnnnwn"), ('+', "nwnnnwnwn"), ('%', "nnnwnwnwn"), ('*', "nwnnwnwnn"),
    ];

    // ISO/IEC 15420 EAN/UPC L-code (odd parity) 7-bit patterns; G = reversed R; R = inverted L.
    private static readonly string[] s_eanL =
    [
        "0001101", "0011001", "0010011", "0111101", "0100011",
        "0110001", "0101111", "0111011", "0110111", "0001011",
    ];

    private static readonly string[] s_eanParity =
    [
        "LLLLLL", "LLGLGG", "LLGGLG", "LLGGGL", "LGLLGG",
        "LGGLLG", "LGGGLL", "LGLGLG", "LGLGGL", "LGGLGL",
    ];

    // ISO/IEC 16390 ITF (Interleaved 2 of 5) 5-element patterns ('n'=1, 'w'=3).
    private static readonly string[] s_itfPatterns =
    [
        "nnwwn", "wnnnw", "nwnnw", "wwnnn", "nnwnw",
        "wnwnn", "nwwnn", "nnnww", "wnnwn", "nwnwn",
    ];

    // ANSI/AIM BC3-1995 Codabar 7-element patterns ('n'=1, 'w'=2; alternating bar/space starting with bar).
    private static readonly (char Char, string Pattern)[] s_codabarTable =
    [
        ('0', "nnnnnww"), ('1', "nnnnwwn"), ('2', "nnnwnnw"), ('3', "wwnnnnn"), ('4', "nnwnnwn"),
        ('5', "wnnnnwn"), ('6', "nwnnnnw"), ('7', "nwnnwnn"), ('8', "nwwnnnn"), ('9', "wnnwnnn"),
        ('-', "nnnwwnn"), ('$', "nnwwnnn"), (':', "wnnnwnw"), ('/', "wnwnnnw"), ('.', "wnwnwnn"),
        ('+', "nnwnwnw"), ('A', "nnwwnwn"), ('B', "nwnwnnw"), ('C', "nnnwnww"), ('D', "nnnwwwn"),
    ];

    public static BarcodeData Encode(string value, BarcodeSymbology symbology = BarcodeSymbology.Code128)
    {
        var result = TryEncode(value, symbology);
        if (result.IsSuccess) return result.Data!;
        throw new ArgumentException(result.ErrorMessage ?? $"Failed to encode {symbology} barcode.", nameof(value));
    }

    public static BarcodeEncodeResult TryEncode(string? value, BarcodeSymbology symbology = BarcodeSymbology.Code128)
    {
        if (string.IsNullOrEmpty(value))
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.Empty, "Barcode value cannot be empty.");
        }

        return symbology switch
        {
            BarcodeSymbology.Code128 => EncodeCode128(value, BarcodeSymbology.Code128),
            BarcodeSymbology.Code128B => EncodeCode128(value, BarcodeSymbology.Code128B),
            BarcodeSymbology.Code128C => EncodeCode128(value, BarcodeSymbology.Code128C),
            BarcodeSymbology.Code39 => EncodeCode39(value),
            BarcodeSymbology.Ean13 => EncodeEan13(value),
            BarcodeSymbology.Ean8 => EncodeEan8(value),
            BarcodeSymbology.UpcA => EncodeUpcA(value),
            BarcodeSymbology.Itf => EncodeItf(value),
            BarcodeSymbology.Codabar => EncodeCodabar(value),
            _ => BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCharacter, $"Unsupported symbology: {symbology}."),
        };
    }

    /// <summary>Computes the GS1 modulo-10 check digit for EAN-13 (12 digits), EAN-8 (7 digits), or UPC-A (11 digits).</summary>
    public static int ComputeGs1CheckDigit(ReadOnlySpan<char> digits)
    {
        int sum = 0;
        int weight = 3;
        for (int i = digits.Length - 1; i >= 0; i--)
        {
            int d = digits[i] - '0';
            if ((uint)d > 9) throw new ArgumentException("Check digit calculation requires ASCII digits only.", nameof(digits));
            sum += d * weight;
            weight = weight == 3 ? 1 : 3;
        }
        return (10 - (sum % 10)) % 10;
    }

    /// <summary>Validates whether <paramref name="value"/> conforms to <paramref name="symbology"/> (including check digits).</summary>
    public static bool Validate(string? value, BarcodeSymbology symbology)
        => TryEncode(value, symbology).IsSuccess;

    private static BarcodeEncodeResult EncodeCode128(string value, BarcodeSymbology mode)
    {
        var codes = new List<int>(value.Length + 4);

        if (mode == BarcodeSymbology.Code128B)
        {
            codes.Add(104); // Start B
            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                if (ch < 32 || ch > 127)
                {
                    return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCharacter, $"Code 128B does not support character '{ch}' (0x{(int)ch:X2}).");
                }
                codes.Add(ch - 32);
            }
        }
        else if (mode == BarcodeSymbology.Code128C)
        {
            if ((value.Length & 1) != 0)
            {
                return BarcodeEncodeResult.Failure(BarcodeEncodeError.OddLength, "Code 128C requires an even number of digits.");
            }
            codes.Add(105); // Start C
            for (int i = 0; i < value.Length; i += 2)
            {
                if (!IsAsciiDigit(value[i]) || !IsAsciiDigit(value[i + 1]))
                {
                    return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCharacter, "Code 128C accepts ASCII digits 0–9 only.");
                }
                codes.Add((value[i] - '0') * 10 + (value[i + 1] - '0'));
            }
        }
        else
        {
            // Auto switch between Code Set B and Code Set C (ISO/IEC 15417 optimal heuristic).
            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                if (ch < 32 || ch > 127)
                {
                    return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCharacter, $"Code 128 does not support character '{ch}' (0x{(int)ch:X2}).");
                }
            }

            int pos = 0;
            int runDigits = CountDigits(value, 0);
            bool inC = (runDigits == value.Length && runDigits >= 2 && (runDigits & 1) == 0) || runDigits >= 4;
            codes.Add(inC ? 105 : 104);

            while (pos < value.Length)
            {
                int digits = CountDigits(value, pos);
                if (inC)
                {
                    if (digits >= 2)
                    {
                        codes.Add((value[pos] - '0') * 10 + (value[pos + 1] - '0'));
                        pos += 2;
                        continue;
                    }
                    codes.Add(100); // Switch to Code B
                    inC = false;
                }
                else
                {
                    if (digits >= 6 || (digits >= 4 && pos + digits == value.Length && (digits & 1) == 0))
                    {
                        codes.Add(99); // Switch to Code C
                        inC = true;
                        continue;
                    }
                    codes.Add(value[pos] - 32);
                    pos++;
                }
            }
        }

        int checksum = codes[0];
        for (int i = 1; i < codes.Count; i++)
        {
            checksum += codes[i] * i;
        }
        codes.Add(checksum % 103);
        codes.Add(106); // Stop

        var modules = new List<byte>(codes.Count * 11 + 2);
        for (int i = 0; i < codes.Count; i++)
        {
            string pattern = s_code128Patterns[codes[i]];
            bool isBar = true;
            for (int j = 0; j < pattern.Length; j++)
            {
                int w = pattern[j] - '0';
                AppendModules(modules, isBar, w);
                isBar = !isBar;
            }
        }
        return BarcodeEncodeResult.Success(new BarcodeData(mode, value, value, null, modules.ToArray()));
    }

    private static BarcodeEncodeResult EncodeCode39(string value)
    {
        string upper = value.ToUpperInvariant();
        if (upper.Contains('*'))
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCharacter, "Code 39 payload cannot contain '*' delimiters.");
        }

        var modules = new List<byte>((upper.Length + 2) * 13);
        AppendCode39Char(modules, '*');
        for (int i = 0; i < upper.Length; i++)
        {
            if (!AppendCode39Char(modules, upper[i]))
            {
                return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCharacter, $"Code 39 does not support character '{value[i]}'.");
            }
        }
        // Final '*' without trailing inter-character gap.
        AppendPattern(modules, FindPattern(s_code39Table, '*')!, wideWidth: 2, narrowWidth: 1);
        return BarcodeEncodeResult.Success(new BarcodeData(BarcodeSymbology.Code39, value, upper, null, modules.ToArray()));
    }

    private static bool AppendCode39Char(List<byte> modules, char ch)
    {
        string? pat = FindPattern(s_code39Table, ch);
        if (pat is null) return false;
        AppendPattern(modules, pat, wideWidth: 2, narrowWidth: 1);
        modules.Add(0); // Narrow inter-character space
        return true;
    }

    private static BarcodeEncodeResult EncodeEan13(string value)
    {
        if (!AllAsciiDigits(value))
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCharacter, "EAN-13 accepts ASCII digits 0–9 only.");
        }
        if (value.Length != 12 && value.Length != 13)
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidLength, "EAN-13 requires 12 digits (auto check digit) or 13 digits.");
        }

        int expected = ComputeGs1CheckDigit(value.AsSpan(0, 12));
        if (value.Length == 13 && value[12] - '0' != expected)
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCheckDigit, $"Invalid EAN-13 check digit (expected {expected}).");
        }

        string full = value.Length == 12 ? value + (char)('0' + expected) : value;
        string parity = s_eanParity[full[0] - '0'];
        var modules = new List<byte>(95);

        AppendBits(modules, "101"); // Left guard
        for (int i = 0; i < 6; i++)
        {
            int d = full[i + 1] - '0';
            if (parity[i] == 'L') AppendBits(modules, s_eanL[d]);
            else AppendEanG(modules, d);
        }
        AppendBits(modules, "01010"); // Center guard
        for (int i = 0; i < 6; i++)
        {
            AppendEanR(modules, full[i + 7] - '0');
        }
        AppendBits(modules, "101"); // Right guard

        return BarcodeEncodeResult.Success(new BarcodeData(BarcodeSymbology.Ean13, value, full, (char)('0' + expected), modules.ToArray()));
    }

    private static BarcodeEncodeResult EncodeEan8(string value)
    {
        if (!AllAsciiDigits(value))
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCharacter, "EAN-8 accepts ASCII digits 0–9 only.");
        }
        if (value.Length != 7 && value.Length != 8)
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidLength, "EAN-8 requires 7 digits (auto check digit) or 8 digits.");
        }

        int expected = ComputeGs1CheckDigit(value.AsSpan(0, 7));
        if (value.Length == 8 && value[7] - '0' != expected)
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCheckDigit, $"Invalid EAN-8 check digit (expected {expected}).");
        }

        string full = value.Length == 7 ? value + (char)('0' + expected) : value;
        var modules = new List<byte>(67);

        AppendBits(modules, "101");
        for (int i = 0; i < 4; i++) AppendBits(modules, s_eanL[full[i] - '0']);
        AppendBits(modules, "01010");
        for (int i = 4; i < 8; i++) AppendEanR(modules, full[i] - '0');
        AppendBits(modules, "101");

        return BarcodeEncodeResult.Success(new BarcodeData(BarcodeSymbology.Ean8, value, full, (char)('0' + expected), modules.ToArray()));
    }

    private static BarcodeEncodeResult EncodeUpcA(string value)
    {
        if (!AllAsciiDigits(value))
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCharacter, "UPC-A accepts ASCII digits 0–9 only.");
        }
        if (value.Length != 11 && value.Length != 12)
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidLength, "UPC-A requires 11 digits (auto check digit) or 12 digits.");
        }

        int expected = ComputeGs1CheckDigit(value.AsSpan(0, 11));
        if (value.Length == 12 && value[11] - '0' != expected)
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCheckDigit, $"Invalid UPC-A check digit (expected {expected}).");
        }

        string full = value.Length == 11 ? value + (char)('0' + expected) : value;
        var modules = new List<byte>(95);

        AppendBits(modules, "101");
        for (int i = 0; i < 6; i++) AppendBits(modules, s_eanL[full[i] - '0']);
        AppendBits(modules, "01010");
        for (int i = 6; i < 12; i++) AppendEanR(modules, full[i] - '0');
        AppendBits(modules, "101");

        return BarcodeEncodeResult.Success(new BarcodeData(BarcodeSymbology.UpcA, value, full, (char)('0' + expected), modules.ToArray()));
    }

    private static BarcodeEncodeResult EncodeItf(string value)
    {
        if (!AllAsciiDigits(value))
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCharacter, "ITF (Interleaved 2 of 5) accepts ASCII digits 0–9 only.");
        }
        if ((value.Length & 1) != 0)
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.OddLength, "ITF requires an even number of digits.");
        }

        var modules = new List<byte>(value.Length * 9 + 9);
        AppendBits(modules, "1010"); // Start
        for (int i = 0; i < value.Length; i += 2)
        {
            string bars = s_itfPatterns[value[i] - '0'];
            string spaces = s_itfPatterns[value[i + 1] - '0'];
            for (int k = 0; k < 5; k++)
            {
                AppendModules(modules, true, bars[k] == 'w' ? 3 : 1);
                AppendModules(modules, false, spaces[k] == 'w' ? 3 : 1);
            }
        }
        AppendBits(modules, "11101"); // Stop (wide bar, narrow space, narrow bar)
        return BarcodeEncodeResult.Success(new BarcodeData(BarcodeSymbology.Itf, value, value, null, modules.ToArray()));
    }

    private static BarcodeEncodeResult EncodeCodabar(string value)
    {
        string upper = value.ToUpperInvariant();
        bool startsWithDelim = IsCodabarDelimiter(upper[0]);
        bool endsWithDelim = IsCodabarDelimiter(upper[^1]);
        if (startsWithDelim != endsWithDelim)
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidLength, "Codabar requires both start and stop delimiters (A–D) or neither.");
        }

        string encoded = startsWithDelim ? upper : ("A" + upper + "A");
        if (encoded.Length < 2)
        {
            return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidLength, "Codabar payload is too short.");
        }

        for (int i = 1; i < encoded.Length - 1; i++)
        {
            if (IsCodabarDelimiter(encoded[i]))
            {
                return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCharacter, $"Codabar delimiter '{encoded[i]}' is only allowed at the start or end.");
            }
        }

        var modules = new List<byte>(encoded.Length * 11);
        for (int i = 0; i < encoded.Length; i++)
        {
            string? pat = FindPattern(s_codabarTable, encoded[i]);
            if (pat is null)
            {
                return BarcodeEncodeResult.Failure(BarcodeEncodeError.InvalidCharacter, $"Codabar does not support character '{encoded[i]}'.");
            }
            AppendPattern(modules, pat, wideWidth: 2, narrowWidth: 1);
            if (i + 1 < encoded.Length) modules.Add(0); // Narrow inter-character gap
        }

        return BarcodeEncodeResult.Success(new BarcodeData(BarcodeSymbology.Codabar, value, encoded, null, modules.ToArray()));
    }

    private static bool IsCodabarDelimiter(char ch) => ch is 'A' or 'B' or 'C' or 'D';

    private static string? FindPattern((char Char, string Pattern)[] table, char ch)
    {
        for (int i = 0; i < table.Length; i++)
        {
            if (table[i].Char == ch) return table[i].Pattern;
        }
        return null;
    }

    private static void AppendPattern(List<byte> modules, string pattern, int wideWidth, int narrowWidth)
    {
        bool isBar = true;
        for (int i = 0; i < pattern.Length; i++)
        {
            AppendModules(modules, isBar, pattern[i] == 'w' ? wideWidth : narrowWidth);
            isBar = !isBar;
        }
    }

    private static void AppendBits(List<byte> modules, string bits)
    {
        for (int i = 0; i < bits.Length; i++)
        {
            modules.Add(bits[i] == '1' ? (byte)1 : (byte)0);
        }
    }

    private static void AppendEanG(List<byte> modules, int digit)
    {
        string l = s_eanL[digit];
        for (int i = l.Length - 1; i >= 0; i--)
        {
            modules.Add(l[i] == '0' ? (byte)1 : (byte)0);
        }
    }

    private static void AppendEanR(List<byte> modules, int digit)
    {
        string l = s_eanL[digit];
        for (int i = 0; i < l.Length; i++)
        {
            modules.Add(l[i] == '0' ? (byte)1 : (byte)0);
        }
    }

    private static void AppendModules(List<byte> modules, bool isBar, int count)
    {
        byte v = isBar ? (byte)1 : (byte)0;
        for (int i = 0; i < count; i++) modules.Add(v);
    }

    private static bool IsAsciiDigit(char ch) => (uint)(ch - '0') <= 9;

    private static bool AllAsciiDigits(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            if (!IsAsciiDigit(value[i])) return false;
        }
        return value.Length > 0;
    }

    private static int CountDigits(string value, int start)
    {
        int i = start;
        while (i < value.Length && IsAsciiDigit(value[i])) i++;
        return i - start;
    }
}

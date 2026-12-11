using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc;

/// <summary>Validation status of a national phone number against its country's expected lengths.</summary>
public enum PhoneNumberStatus
{
    /// <summary>No national digits (a typed trunk prefix alone is still empty).</summary>
    Empty,

    /// <summary>Fewer digits than a valid length, or a length between two valid ones.</summary>
    Incomplete,

    /// <summary>A valid length for the country.</summary>
    Valid,

    /// <summary>More digits than the longest valid length.</summary>
    TooLong,
}

/// <summary>
/// Country entry for <see cref="PhoneInput"/>. Patterns format the national significant number (no trunk prefix):
/// <c>#</c> is a digit, anything else is a separator. Valid lengths are the digit capacities of <see cref="Patterns"/>.
/// </summary>
public sealed class PhoneCountry
{
    private readonly int[] _lengths;

    public PhoneCountry(
        string iso,
        string name,
        string dial,
        IReadOnlyList<string> patterns,
        string example,
        string trunk = "0",
        IReadOnlyList<string>? areaCodes = null)
    {
        ArgumentNullException.ThrowIfNull(iso);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(dial);
        ArgumentNullException.ThrowIfNull(patterns);
        if (patterns.Count == 0)
        {
            throw new ArgumentException("A country needs at least one pattern.", nameof(patterns));
        }

        Iso = iso;
        Name = name;
        Dial = dial;
        Patterns = patterns;
        Example = example ?? string.Empty;
        Trunk = trunk ?? string.Empty;
        AreaCodes = areaCodes;

        _lengths = new int[patterns.Count];
        int min = int.MaxValue;
        int max = 0;
        for (int i = 0; i < patterns.Count; i++)
        {
            int cap = PhoneNumbers.Capacity(patterns[i]);
            _lengths[i] = cap;
            if (cap < min) min = cap;
            if (cap > max) max = cap;
        }

        MinLength = min == int.MaxValue ? 0 : min;
        MaxLength = max;
        Flag = PhoneNumbers.Flag(iso);
        ExampleDigits = PhoneNumbers.DigitsOnly(Example);
    }

    /// <summary>ISO 3166-1 alpha-2 code, such as "US".</summary>
    public string Iso { get; }

    /// <summary>English country name, such as "United States".</summary>
    public string Name { get; }

    /// <summary>Calling code without the plus, such as "44".</summary>
    public string Dial { get; }

    /// <summary>National formats from shortest to longest. <c>#</c> is a digit, anything else is a separator.</summary>
    public IReadOnlyList<string> Patterns { get; }

    /// <summary>Realistic national number used for placeholder and typing guide.</summary>
    public string Example { get; }

    /// <summary>Digits extracted from <see cref="Example"/>, precomputed for zero-allocation guide rendering.</summary>
    internal string ExampleDigits { get; }

    /// <summary>National trunk prefix people may type before the number (e.g. "0"); empty for none.</summary>
    public string Trunk { get; }

    /// <summary>Area codes that disambiguate this country when several share a calling code (e.g. Canada inside +1).</summary>
    public IReadOnlyList<string>? AreaCodes { get; }

    /// <summary>Regional indicator flag glyph for <see cref="Iso"/>.</summary>
    public string Flag { get; }

    /// <summary>Valid national lengths (the digit capacity of each pattern).</summary>
    public IReadOnlyList<int> Lengths => _lengths;

    /// <summary>Shortest valid national length.</summary>
    public int MinLength { get; }

    /// <summary>Longest valid national length.</summary>
    public int MaxLength { get; }

    /// <summary>Checks whether <paramref name="length"/> is one of this country's valid national lengths.</summary>
    internal bool HasValidLength(int length)
    {
        for (int i = 0; i < _lengths.Length; i++)
        {
            if (_lengths[i] == length) return true;
        }
        return false;
    }

    /// <inheritdoc />
    public override string ToString() => $"{Name} +{Dial}";
}

/// <summary>The country and national digits parsed from an international phone number.</summary>
/// <param name="Country">The country whose calling code (and area code, for shared codes) matched.</param>
/// <param name="National">National significant digits, capped at the country's longest length.</param>
public readonly record struct PhoneNumberParseResult(PhoneCountry Country, string National);

/// <summary>
/// Rich change payload emitted by <see cref="PhoneInput.OnValueChanged"/>: previous and new E.164 values,
/// selected country, formatted national display string, validation status, and <see cref="IsValid"/>.
/// </summary>
public sealed record PhoneInputValueChangedInfo(
    string OldValue,
    string NewValue,
    PhoneCountry Country,
    string Formatted,
    PhoneNumberStatus Status)
{
    /// <summary>True when <see cref="Status"/> is <see cref="PhoneNumberStatus.Valid"/>.</summary>
    public bool IsValid => Status == PhoneNumberStatus.Valid;
}

/// <summary>
/// International phone metadata (210+ ISO 3166-1 countries including all 49 official Arc countries with exact masks,
/// trunk prefixes, and area codes), O(1) dial-code &amp; ISO lookup, as-you-type national formatting, E.164 conversion,
/// live typing guide, validation status, and international number parsing.
/// </summary>
public static class PhoneNumbers
{
    private static readonly int[] s_dialSizes = [3, 2, 1];

    private static readonly string[] s_caAreaCodes =
        ("204 226 236 249 250 263 289 306 343 354 365 367 368 382 387 403 416 418 428 431 437 438 450 468 474 506 514 519 548 " +
         "579 581 584 587 604 613 639 647 672 683 705 709 742 753 778 780 782 807 819 825 867 873 879 902 905").Split(' ');

    private static PhoneCountry C(string iso, string name, string dial, string pattern, string example, string trunk = "0", string[]? areaCodes = null)
        => new(iso, name, dial, [pattern], example, trunk, areaCodes);

    private static PhoneCountry C(string iso, string name, string dial, string[] patterns, string example, string trunk = "0")
        => new(iso, name, dial, patterns, example, trunk);

    private static readonly PhoneCountry[] s_countries =
    [
        // --- 49 official AtomUI.Arc countries (exact order, patterns, examples, trunk & area codes) ---
        C("US", "United States", "1", "(###) ###-####", "2015550123", "1"),
        C("CA", "Canada", "1", "(###) ###-####", "5065550123", "1", s_caAreaCodes),
        C("MX", "Mexico", "52", "## #### ####", "2221234567", ""),
        C("BR", "Brazil", "55", ["(##) ####-####", "(##) #####-####"], "11961234567"),
        C("AR", "Argentina", "54", "## ####-####", "1123456789"),
        C("CO", "Colombia", "57", "### ### ####", "3211234567", ""),
        C("CL", "Chile", "56", "# #### ####", "221234567", ""),
        C("PE", "Peru", "51", "### ### ###", "912345678"),
        C("GB", "United Kingdom", "44", "#### ######", "7400123456"),
        C("IE", "Ireland", "353", "## ### ####", "850123456"),
        C("FR", "France", "33", "# ## ## ## ##", "612345678"),
        C("DE", "Germany", "49", ["### #######", "### ########"], "15123456789"),
        C("ES", "Spain", "34", "### ## ## ##", "612345678", ""),
        C("IT", "Italy", "39", ["### ### ###", "### ### ####"], "3123456789", ""),
        C("PT", "Portugal", "351", "### ### ###", "912345678", ""),
        C("NL", "Netherlands", "31", "# ########", "612345678"),
        C("BE", "Belgium", "32", "### ## ## ##", "470123456"),
        C("CH", "Switzerland", "41", "## ### ## ##", "781234567"),
        C("AT", "Austria", "43", ["### #######", "### ########"], "6641234567"),
        C("SE", "Sweden", "46", "## ### ## ##", "701234567"),
        C("NO", "Norway", "47", "### ## ###", "40612345", ""),
        C("DK", "Denmark", "45", "## ## ## ##", "32123456", ""),
        C("FI", "Finland", "358", ["## ### ####", "## ### #####"], "412345678"),
        C("PL", "Poland", "48", "### ### ###", "512345678", ""),
        C("CZ", "Czechia", "420", "### ### ###", "601123456", ""),
        C("GR", "Greece", "30", "### ### ####", "6912345678", ""),
        C("UA", "Ukraine", "380", "## ### ## ##", "501234567"),
        C("TR", "Turkey", "90", "### ### ## ##", "5012345678"),
        C("IL", "Israel", "972", "##-###-####", "502345678"),
        C("AE", "United Arab Emirates", "971", "## ### ####", "501234567"),
        C("SA", "Saudi Arabia", "966", "## ### ####", "512345678"),
        C("EG", "Egypt", "20", "### ### ####", "1001234567"),
        C("NG", "Nigeria", "234", "### ### ####", "8021234567"),
        C("KE", "Kenya", "254", "### ######", "712123456"),
        C("ZA", "South Africa", "27", "## ### ####", "711234567"),
        C("IN", "India", "91", "#####-#####", "8123456789"),
        C("PK", "Pakistan", "92", "### #######", "3012345678"),
        C("CN", "China", "86", "### #### ####", "13123456789"),
        C("JP", "Japan", "81", "##-####-####", "9012345678"),
        C("KR", "South Korea", "82", ["##-###-####", "##-####-####"], "1020000000"),
        C("TW", "Taiwan (China)", "886", "### ### ###", "912345678"),
        C("HK", "Hong Kong (China)", "852", "#### ####", "51234567", ""),
        C("SG", "Singapore", "65", "#### ####", "81234567", ""),
        C("PH", "Philippines", "63", "### ### ####", "9051234567"),
        C("ID", "Indonesia", "62", ["###-###-####", "###-####-####", "###-####-#####"], "81234567890"),
        C("TH", "Thailand", "66", "## ### ####", "812345678"),
        C("VN", "Vietnam", "84", "## ### ## ##", "912345678"),
        C("AU", "Australia", "61", "### ### ###", "412345678"),
        C("NZ", "New Zealand", "64", ["# ### ####", "## ### ####", "## #### ####"], "211234567"),

        // --- Extended ISO 3166-1 international catalog (210+ countries total) ---
        C("AF", "Afghanistan", "93", "## ### ####", "701234567"),
        C("AL", "Albania", "355", "## ### ####", "672123456"),
        C("DZ", "Algeria", "213", "### ## ## ##", "551234567"),
        C("AD", "Andorra", "376", "### ###", "312345", ""),
        C("AO", "Angola", "244", "### ### ###", "923123456", ""),
        C("AG", "Antigua and Barbuda", "1", "(###) ###-####", "2684641234", "1", ["268"]),
        C("AM", "Armenia", "374", "## ######", "77123456"),
        C("AW", "Aruba", "297", "### ####", "5601234", ""),
        C("AZ", "Azerbaijan", "994", "## ### ## ##", "401234567"),
        C("BS", "Bahamas", "1", "(###) ###-####", "2423591234", "1", ["242"]),
        C("BH", "Bahrain", "973", "#### ####", "36001234", ""),
        C("BD", "Bangladesh", "880", "####-######", "1812345678"),
        C("BB", "Barbados", "1", "(###) ###-####", "2462501234", "1", ["246"]),
        C("BY", "Belarus", "375", "## ###-##-##", "294911911", "8"),
        C("BZ", "Belize", "501", "###-####", "6221234", ""),
        C("BJ", "Benin", "229", "## ## ## ##", "90011234", ""),
        C("BM", "Bermuda", "1", "(###) ###-####", "4413701234", "1", ["441"]),
        C("BT", "Bhutan", "975", "## ## ## ##", "17123456", ""),
        C("BO", "Bolivia", "591", "# ### ####", "71234567"),
        C("BA", "Bosnia and Herzegovina", "387", "## ###-###", "61123456"),
        C("BW", "Botswana", "267", "## ### ###", "71123456", ""),
        C("BN", "Brunei", "673", "### ####", "7123456", ""),
        C("BG", "Bulgaria", "359", "## ### ####", "48123456"),
        C("BF", "Burkina Faso", "226", "## ## ## ##", "70123456", ""),
        C("BI", "Burundi", "257", "## ## ## ##", "79561234", ""),
        C("KH", "Cambodia", "855", "## ### ###", "91234567"),
        C("CM", "Cameroon", "237", "# ## ## ## ##", "671234567", ""),
        C("CV", "Cape Verde", "238", "### ## ##", "9911234", ""),
        C("KY", "Cayman Islands", "1", "(###) ###-####", "3453231234", "1", ["345"]),
        C("CF", "Central African Republic", "236", "## ## ## ##", "70012345", ""),
        C("TD", "Chad", "235", "## ## ## ##", "63012345", ""),
        C("KM", "Comoros", "269", "### ## ##", "3212345", ""),
        C("CG", "Congo", "242", "## ### ####", "061234567", ""),
        C("CD", "Congo (DRC)", "243", "### ### ###", "991234567"),
        C("CR", "Costa Rica", "506", "#### ####", "83123456", ""),
        C("CI", "Côte d'Ivoire", "225", "## ## ## ####", "0123456789", ""),
        C("HR", "Croatia", "385", "## ### ####", "921234567"),
        C("CU", "Cuba", "53", "# #######", "51234567"),
        C("CW", "Curaçao", "599", "# ### ####", "95181234", ""),
        C("CY", "Cyprus", "357", "## ######", "96123456", ""),
        C("DJ", "Djibouti", "253", "## ## ## ##", "77831001", ""),
        C("DM", "Dominica", "1", "(###) ###-####", "7672251234", "1", ["767"]),
        C("DO", "Dominican Republic", "1", "(###) ###-####", "8092345678", "1", ["809", "829", "849"]),
        C("EC", "Ecuador", "593", "## ### ####", "991234567"),
        C("SV", "El Salvador", "503", "#### ####", "70123456", ""),
        C("GQ", "Equatorial Guinea", "240", "### ### ###", "222123456", ""),
        C("ER", "Eritrea", "291", "# ### ###", "7123456"),
        C("EE", "Estonia", "372", ["### ####", "#### ####"], "51234567", ""),
        C("SZ", "Eswatini", "268", "#### ####", "76123456", ""),
        C("ET", "Ethiopia", "251", "## ### ####", "911234567"),
        C("FO", "Faroe Islands", "298", "######", "211234", ""),
        C("FJ", "Fiji", "679", "### ####", "7012345", ""),
        C("GF", "French Guiana", "594", "### ## ## ##", "694201234"),
        C("PF", "French Polynesia", "689", "## ## ## ##", "87123456", ""),
        C("GA", "Gabon", "241", "# ## ## ##", "60312345", ""),
        C("GM", "Gambia", "220", "### ####", "3012345", ""),
        C("GE", "Georgia", "995", "### ## ## ##", "555123456"),
        C("GH", "Ghana", "233", "## ### ####", "231234567"),
        C("GI", "Gibraltar", "350", "#### ####", "57123456", ""),
        C("GL", "Greenland", "299", "## ## ##", "221234", ""),
        C("GD", "Grenada", "1", "(###) ###-####", "4734031234", "1", ["473"]),
        C("GP", "Guadeloupe", "590", "### ## ## ##", "690001234"),
        C("GU", "Guam", "1", "(###) ###-####", "6713001234", "1", ["671"]),
        C("GT", "Guatemala", "502", "#### ####", "51234567", ""),
        C("GN", "Guinea", "224", "### ## ## ##", "601123456", ""),
        C("GW", "Guinea-Bissau", "245", "### ####", "9550123", ""),
        C("GY", "Guyana", "592", "### ####", "6091234", ""),
        C("HT", "Haiti", "509", "## ## ####", "34101234", ""),
        C("HN", "Honduras", "504", "####-####", "91234567", ""),
        C("HU", "Hungary", "36", "## ### ####", "201234567", "06"),
        C("IS", "Iceland", "354", "### ####", "6111234", ""),
        C("IR", "Iran", "98", "### ### ####", "9123456789"),
        C("IQ", "Iraq", "964", "### ### ####", "7912345678"),
        C("JM", "Jamaica", "1", "(###) ###-####", "8762101234", "1", ["876", "658"]),
        C("JO", "Jordan", "962", "# #### ####", "790123456"),
        C("KZ", "Kazakhstan", "7", "### ###-##-##", "7710009998", "8"),
        C("KI", "Kiribati", "686", "########", "72001234", ""),
        C("XK", "Kosovo", "383", "## ### ###", "43201234"),
        C("KW", "Kuwait", "965", "#### ####", "50012345", ""),
        C("KG", "Kyrgyzstan", "996", "### ######", "700123456"),
        C("LA", "Laos", "856", "## ## ### ###", "2023123456"),
        C("LV", "Latvia", "371", "## ### ###", "21234567", ""),
        C("LB", "Lebanon", "961", ["## ### ###", "# ### ###"], "71123456"),
        C("LS", "Lesotho", "266", "#### ####", "50123456", ""),
        C("LR", "Liberia", "231", "## ### ####", "770123456"),
        C("LY", "Libya", "218", "##-#######", "912345678"),
        C("LI", "Liechtenstein", "423", "### ## ##", "6602345", ""),
        C("LT", "Lithuania", "370", "### #####", "61234567", "8"),
        C("LU", "Luxembourg", "352", "### ### ###", "628123456", ""),
        C("MO", "Macao (China)", "853", "#### ####", "66123456", ""),
        C("MG", "Madagascar", "261", "## ## ### ##", "321234567"),
        C("MW", "Malawi", "265", "### ## ## ##", "991234567"),
        C("MY", "Malaysia", "60", ["##-### ####", "##-#### ####"], "123456789"),
        C("MV", "Maldives", "960", "###-####", "7712345", ""),
        C("ML", "Mali", "223", "## ## ## ##", "65012345", ""),
        C("MT", "Malta", "356", "#### ####", "96961234", ""),
        C("MH", "Marshall Islands", "692", "###-####", "2351234", "1"),
        C("MQ", "Martinique", "596", "### ## ## ##", "696201234"),
        C("MR", "Mauritania", "222", "## ## ## ##", "22123456", ""),
        C("MU", "Mauritius", "230", "#### ####", "52512345", ""),
        C("YT", "Mayotte", "262", "### ## ## ##", "639012345"),
        C("FM", "Micronesia", "691", "### ####", "3501234", "1"),
        C("MD", "Moldova", "373", "## ### ###", "62112345"),
        C("MC", "Monaco", "377", "## ## ## ##", "61234567", ""),
        C("MN", "Mongolia", "976", "#### ####", "88123456"),
        C("ME", "Montenegro", "382", "## ### ###", "67622901"),
        C("MS", "Montserrat", "1", "(###) ###-####", "6644923456", "1", ["664"]),
        C("MA", "Morocco", "212", "###-######", "650123456"),
        C("MZ", "Mozambique", "258", "## ### ####", "821234567", ""),
        C("MM", "Myanmar", "95", ["## ### ####", "# ### ####"], "921234567"),
        C("NA", "Namibia", "264", "## ### ####", "811234567"),
        C("NR", "Nauru", "674", "### ####", "5551234", ""),
        C("NP", "Nepal", "977", "###-#######", "9841234567"),
        C("NC", "New Caledonia", "687", "##.##.##", "751234", ""),
        C("NI", "Nicaragua", "505", "#### ####", "81234567", ""),
        C("NE", "Niger", "227", "## ## ## ##", "93123456", ""),
        C("MK", "North Macedonia", "389", "## ### ###", "72345678"),
        C("OM", "Oman", "968", "#### ####", "92123456", ""),
        C("PW", "Palau", "680", "### ####", "6201234", ""),
        C("PS", "Palestine", "970", "### ### ###", "599123456"),
        C("PA", "Panama", "507", "####-####", "61234567", ""),
        C("PG", "Papua New Guinea", "675", "#### ####", "70123456", ""),
        C("PY", "Paraguay", "595", "### ######", "961456789"),
        C("PR", "Puerto Rico", "1", "(###) ###-####", "7872345678", "1", ["787", "939"]),
        C("QA", "Qatar", "974", "#### ####", "33123456", ""),
        C("RE", "Réunion", "262", "### ## ## ##", "692123456"),
        C("RO", "Romania", "40", "### ### ###", "712034567"),
        C("RU", "Russia", "7", "### ###-##-##", "9123456789", "8"),
        C("RW", "Rwanda", "250", "### ### ###", "720123456"),
        C("KN", "Saint Kitts and Nevis", "1", "(###) ###-####", "8697652917", "1", ["869"]),
        C("LC", "Saint Lucia", "1", "(###) ###-####", "7582845678", "1", ["758"]),
        C("VC", "Saint Vincent and the Grenadines", "1", "(###) ###-####", "7844301234", "1", ["784"]),
        C("WS", "Samoa", "685", "## #####", "7212345", ""),
        C("SM", "San Marino", "378", "#### ######", "66661212", ""),
        C("ST", "São Tomé and Príncipe", "239", "### ####", "9812345", ""),
        C("SN", "Senegal", "221", "## ### ## ##", "701234567", ""),
        C("RS", "Serbia", "381", "## #######", "601234567"),
        C("SC", "Seychelles", "248", "# ### ###", "2510123", ""),
        C("SL", "Sierra Leone", "232", "## ######", "25123456"),
        C("SK", "Slovakia", "421", "### ### ###", "912123456"),
        C("SI", "Slovenia", "386", "## ### ###", "31234567"),
        C("SB", "Solomon Islands", "677", "#######", "7421234", ""),
        C("SO", "Somalia", "252", "## #######", "71123456"),
        C("SS", "South Sudan", "211", "### ### ###", "977123456"),
        C("LK", "Sri Lanka", "94", "## ### ####", "712345678"),
        C("SD", "Sudan", "249", "## ### ####", "911231234"),
        C("SR", "Suriname", "597", "###-####", "7412345", ""),
        C("SY", "Syria", "963", "### ### ###", "944567890"),
        C("TJ", "Tajikistan", "992", "## ### ####", "917123456", ""),
        C("TZ", "Tanzania", "255", "### ### ###", "621234567"),
        C("TL", "Timor-Leste", "670", "#### ####", "77212345", ""),
        C("TG", "Togo", "228", "## ## ## ##", "90112345", ""),
        C("TO", "Tonga", "676", "### ####", "7715123", ""),
        C("TT", "Trinidad and Tobago", "1", "(###) ###-####", "8682911234", "1", ["868"]),
        C("TN", "Tunisia", "216", "## ### ###", "20123456", ""),
        C("TM", "Turkmenistan", "993", "## ######", "66123456", "8"),
        C("TC", "Turks and Caicos Islands", "1", "(###) ###-####", "6492311234", "1", ["649"]),
        C("TV", "Tuvalu", "688", "######", "901234", ""),
        C("UG", "Uganda", "256", "### ######", "712345678"),
        C("UY", "Uruguay", "598", "## ### ###", "94231234"),
        C("UZ", "Uzbekistan", "998", "## ### ## ##", "912345678", "8"),
        C("VU", "Vanuatu", "678", "### ####", "5912345", ""),
        C("VA", "Vatican City", "39", "### ### ####", "3123456789", ""),
        C("VE", "Venezuela", "58", "###-#######", "4121234567"),
        C("VG", "British Virgin Islands", "1", "(###) ###-####", "2843001234", "1", ["284"]),
        C("VI", "U.S. Virgin Islands", "1", "(###) ###-####", "3406421234", "1", ["340"]),
        C("YE", "Yemen", "967", "### ### ###", "712345678"),
        C("ZM", "Zambia", "260", "## #######", "955123456"),
        C("ZW", "Zimbabwe", "263", "## ### ####", "712345678"),
    ];

    private static readonly FrozenDictionary<string, PhoneCountry> s_byIso = BuildIsoMap(s_countries);
    private static readonly FrozenDictionary<string, PhoneCountry[]> s_byDial = BuildDialMap(s_countries);

    private static FrozenDictionary<string, PhoneCountry> BuildIsoMap(PhoneCountry[] countries)
    {
        var map = new Dictionary<string, PhoneCountry>(countries.Length, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < countries.Length; i++)
        {
            map[countries[i].Iso] = countries[i];
        }
        return map.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }

    private static FrozenDictionary<string, PhoneCountry[]> BuildDialMap(PhoneCountry[] countries)
    {
        var grouped = new Dictionary<string, List<PhoneCountry>>(StringComparer.Ordinal);
        for (int i = 0; i < countries.Length; i++)
        {
            var c = countries[i];
            if (!grouped.TryGetValue(c.Dial, out var list))
            {
                list = new List<PhoneCountry>(2);
                grouped[c.Dial] = list;
            }
            list.Add(c);
        }
        var result = new Dictionary<string, PhoneCountry[]>(grouped.Count, StringComparer.Ordinal);
        foreach (var kv in grouped)
        {
            result[kv.Key] = kv.Value.ToArray();
        }
        return result.ToFrozenDictionary(StringComparer.Ordinal);
    }

    /// <summary>All built-in countries (210+ ISO 3166-1 entries, with the 49 official Arc countries first).</summary>
    public static IReadOnlyList<PhoneCountry> All { get; } = Array.AsReadOnly(s_countries);

    /// <summary>Alias for <see cref="All"/> matching AtomUI.Arc's <c>PhoneNumbers.Countries</c>.</summary>
    public static IReadOnlyList<PhoneCountry> Countries => All;

    /// <summary>Finds a country by ISO code (case-insensitive), or returns null if unknown.</summary>
    public static PhoneCountry? Find(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso)) return null;
        return s_byIso.TryGetValue(iso.Trim(), out var country) ? country : null;
    }

    /// <summary>Finds a country by ISO code (case-insensitive), falling back to United States ("US").</summary>
    public static PhoneCountry FindByIso(string? iso) => Find(iso) ?? s_countries[0];

    /// <summary>Counts digit placeholders (<c>#</c>) in a national formatting pattern.</summary>
    public static int Capacity(string pattern)
    {
        int count = 0;
        for (int i = 0; i < pattern.Length; i++)
        {
            if (pattern[i] == '#') count++;
        }
        return count;
    }

    /// <summary>Regional indicator flag glyph for a 2-letter ISO code (e.g. "US" -> "🇺🇸").</summary>
    public static string Flag(string iso)
    {
        if (string.IsNullOrEmpty(iso) || iso.Length != 2) return iso ?? string.Empty;
        int a = char.ToUpperInvariant(iso[0]) - 'A';
        int b = char.ToUpperInvariant(iso[1]) - 'A';
        if ((uint)a >= 26 || (uint)b >= 26) return iso;
        return string.Concat(char.ConvertFromUtf32(0x1F1E6 + a), char.ConvertFromUtf32(0x1F1E6 + b));
    }

    /// <summary>Strips all non-ASCII-digit characters from <paramref name="text"/>.</summary>
    public static string DigitsOnly(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        int nonDigits = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (!IsDigit(text[i])) nonDigits++;
        }
        if (nonDigits == 0) return text;
        if (nonDigits == text.Length) return string.Empty;

        var sb = new StringBuilder(text.Length - nonDigits);
        for (int i = 0; i < text.Length; i++)
        {
            if (IsDigit(text[i])) sb.Append(text[i]);
        }
        return sb.ToString();
    }

    /// <summary>
    /// Formats national digits as typed (existing AwA.Arc overload). Keeps a typed trunk prefix and only emits
    /// separators while digits follow, so a half-typed number never ends in ") " or "-".
    /// </summary>
    public static string FormatNational(string digits, PhoneCountry country)
        => FormatNational(country, digits);

    /// <summary>
    /// Formats national digits as typed (official AtomUI.Arc overload), keeping a typed trunk prefix:
    /// e.g. "07911123456" in GB reads "07911 123456".
    /// </summary>
    public static string FormatNational(PhoneCountry country, string digits)
    {
        ArgumentNullException.ThrowIfNull(country);
        if (string.IsNullOrEmpty(digits)) return string.Empty;

        var (trunk, rest) = SplitTrunk(country, digits);
        string pattern = PatternFor(country, rest.Length);
        string body = ApplyPattern(rest, pattern);
        if (trunk.Length == 0) return body;
        if (rest.Length == 0) return trunk;
        return trunk + (pattern.StartsWith('#') ? string.Empty : " ") + body;
    }

    /// <summary>Converts national digits (trunk prefix allowed) to E.164 ("+" + dial + national), or "" if empty.</summary>
    public static string ToE164(PhoneCountry country, string nationalDigits)
    {
        ArgumentNullException.ThrowIfNull(country);
        string body = SplitTrunk(country, nationalDigits ?? string.Empty).Body;
        return body.Length == 0 ? string.Empty : "+" + country.Dial + body;
    }

    /// <summary>Validates national digits (trunk prefix allowed) against <paramref name="country"/>'s expected lengths.</summary>
    public static PhoneNumberStatus GetStatus(PhoneCountry country, string nationalDigits)
    {
        ArgumentNullException.ThrowIfNull(country);
        int len = SplitTrunk(country, nationalDigits ?? string.Empty).Body.Length;
        if (len == 0) return PhoneNumberStatus.Empty;
        if (country.HasValidLength(len)) return PhoneNumberStatus.Valid;
        return len > country.MaxLength ? PhoneNumberStatus.TooLong : PhoneNumberStatus.Incomplete;
    }

    /// <summary>Alias for <see cref="GetStatus"/> matching AtomUI.Arc's <c>PhoneNumbers.StatusOf</c>.</summary>
    public static PhoneNumberStatus StatusOf(PhoneCountry country, string digits) => GetStatus(country, digits);

    /// <summary>
    /// Parses an international number starting with "+" or "00" (existing AwA.Arc tuple API).
    /// Longest calling code wins, +1 disambiguates Canada/Caribbean by area code, and trunk zero after dial code is dropped.
    /// </summary>
    public static (PhoneCountry Country, string NationalDigits)? TryParseInternational(string input)
    {
        var parsed = Parse(input);
        return parsed is { } r ? (r.Country, r.National) : null;
    }

    /// <summary>
    /// Reads "+44 (0)7911 123456", "0044 7911..." or "+14165550123" into a country and national digits.
    /// Uses O(1) dial-code index when <paramref name="pool"/> is null or the default catalog.
    /// </summary>
    public static PhoneNumberParseResult? Parse(string input, IEnumerable<PhoneCountry>? pool = null)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        string trimmed = input.Trim();
        bool hasPlus = trimmed.StartsWith('+');
        bool has00 = !hasPlus && trimmed.StartsWith("00", StringComparison.Ordinal);
        if (!hasPlus && !has00) return null;

        string digits = DigitsOnly(trimmed);
        if (has00)
        {
            digits = digits.Length >= 2 ? digits.Substring(2) : string.Empty;
        }
        if (digits.Length == 0) return null;

        bool useDefaultIndex = pool is null || ReferenceEquals(pool, All) || ReferenceEquals(pool, s_countries);
        IReadOnlyList<PhoneCountry>? customPool = null;
        if (!useDefaultIndex)
        {
            customPool = pool as IReadOnlyList<PhoneCountry> ?? new List<PhoneCountry>(pool!);
        }

        for (int s = 0; s < s_dialSizes.Length; s++)
        {
            int size = s_dialSizes[s];
            if (digits.Length < size) continue;

            string dial = digits.Substring(0, size);
            string rest = digits.Substring(size);

            PhoneCountry? matched = useDefaultIndex
                ? MatchDialFromDefaultIndex(dial, rest)
                : MatchDialFromPool(customPool!, dial, rest);

            if (matched is null) continue;

            // Drop trunk prefix written after calling code (e.g. "+44 (0)7911...") when remaining digits still meet MinLength
            if (matched.Trunk.Length > 0 &&
                rest.StartsWith(matched.Trunk, StringComparison.Ordinal) &&
                rest.Length - matched.Trunk.Length >= matched.MinLength)
            {
                rest = rest.Substring(matched.Trunk.Length);
            }

            return new PhoneNumberParseResult(matched, CapDigits(matched, rest));
        }

        return null;
    }

    /// <summary>Formats an E.164 number for display (e.g. "+44 7400 123456"), or returns input unchanged if unparseable.</summary>
    public static string Format(string e164)
    {
        if (string.IsNullOrEmpty(e164)) return e164 ?? string.Empty;
        return Parse(e164) is { } parsed
            ? $"+{parsed.Country.Dial} {FormatNational(parsed.Country, parsed.National)}"
            : e164;
    }

    /// <summary>Returns the remaining example digits in the country's expected shape for the faint typing guide.</summary>
    public static string Guide(PhoneCountry country, string digits, string formatted)
    {
        ArgumentNullException.ThrowIfNull(country);
        var (trunk, rest) = SplitTrunk(country, digits ?? string.Empty);
        string exampleDigits = country.ExampleDigits;
        if (rest.Length >= exampleDigits.Length) return string.Empty;

        string full = FormatNational(country, trunk + rest + exampleDigits.Substring(rest.Length));
        return full.StartsWith(formatted, StringComparison.Ordinal)
            ? full.Substring(formatted.Length)
            : string.Empty;
    }

    /// <summary>Human-readable expected length copy: "10", "9 or 10", "9, 10 or 11".</summary>
    public static string LengthCopy(PhoneCountry country)
    {
        ArgumentNullException.ThrowIfNull(country);
        var lengths = country.Lengths;
        if (lengths.Count == 1)
        {
            return lengths[0].ToString(CultureInfo.InvariantCulture);
        }
        var sb = new StringBuilder(16);
        for (int i = 0; i < lengths.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(i == lengths.Count - 1 ? " or " : ", ");
            }
            sb.Append(lengths[i].ToString(CultureInfo.InvariantCulture));
        }
        return sb.ToString();
    }

    /// <summary>Official Arc search rule: digits match calling codes either way; text matches name or exact ISO code.</summary>
    public static bool MatchesQuery(PhoneCountry country, string needle)
    {
        ArgumentNullException.ThrowIfNull(country);
        if (string.IsNullOrEmpty(needle)) return true;

        string digits = DigitsOnly(needle);
        if (digits.Length > 0 && IsDialQuery(needle))
        {
            return country.Dial.StartsWith(digits, StringComparison.Ordinal) ||
                   digits.StartsWith(country.Dial, StringComparison.Ordinal);
        }

        int plus = needle.IndexOf('+');
        string stripped = plus < 0 ? needle : needle.Remove(plus, 1);
        if (stripped.Length == 0) return true;

        return country.Name.Contains(needle, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(country.Iso, needle, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Position in formatted text just after the <paramref name="count"/>th digit.</summary>
    public static int CaretAfterDigits(string text, int count)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        if (count <= 0)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (IsDigit(text[i])) return i;
            }
            return text.Length;
        }
        int seen = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (IsDigit(text[i]) && ++seen == count) return i + 1;
        }
        return text.Length;
    }

    // ---- Internals ----

    internal static bool IsDigit(char ch) => ch is >= '0' and <= '9';

    internal static bool IsDialQuery(string needle)
    {
        for (int i = 0; i < needle.Length; i++)
        {
            char ch = needle[i];
            if (ch != '+' && !IsDigit(ch) && !char.IsWhiteSpace(ch) && ch != '(' && ch != ')' && ch != '-')
            {
                return false;
            }
        }
        return true;
    }

    internal static (string Trunk, string Body) SplitTrunk(PhoneCountry country, string digits)
    {
        if (country.Trunk.Length > 0 && digits.StartsWith(country.Trunk, StringComparison.Ordinal))
        {
            return (country.Trunk, digits.Substring(country.Trunk.Length));
        }
        return (string.Empty, digits);
    }

    /// <summary>A typed trunk prefix earns its own room; without one the longest valid length is the cap.</summary>
    internal static string CapDigits(PhoneCountry country, string digits)
    {
        int max = SplitTrunk(country, digits).Trunk.Length + country.MaxLength;
        return digits.Length <= max ? digits : digits.Substring(0, max);
    }

    internal static string PatternFor(PhoneCountry country, int length)
    {
        var patterns = country.Patterns;
        for (int i = 0; i < patterns.Count; i++)
        {
            if (country.Lengths[i] >= length) return patterns[i];
        }
        return patterns[patterns.Count - 1];
    }

    internal static string ApplyPattern(string digits, string pattern)
    {
        if (digits.Length == 0) return string.Empty;
        var sb = new StringBuilder(pattern.Length + digits.Length);
        int di = 0;
        for (int pi = 0; pi < pattern.Length && di < digits.Length; pi++)
        {
            char ch = pattern[pi];
            sb.Append(ch == '#' ? digits[di++] : ch);
        }
        if (di < digits.Length)
        {
            sb.Append(digits, di, digits.Length - di);
        }
        return sb.ToString();
    }

    private static PhoneCountry? MatchDialFromDefaultIndex(string dial, string rest)
    {
        if (!s_byDial.TryGetValue(dial, out var group) || group.Length == 0) return null;
        if (group.Length == 1) return group[0];

        PhoneCountry? plain = null;
        for (int i = 0; i < group.Length; i++)
        {
            var entry = group[i];
            if (entry.AreaCodes is { } codes)
            {
                for (int k = 0; k < codes.Count; k++)
                {
                    if (rest.StartsWith(codes[k], StringComparison.Ordinal))
                    {
                        return entry;
                    }
                }
            }
            else if (plain is null)
            {
                plain = entry;
            }
        }
        return plain ?? group[0];
    }

    private static PhoneCountry? MatchDialFromPool(IReadOnlyList<PhoneCountry> pool, string dial, string rest)
    {
        PhoneCountry? byArea = null;
        PhoneCountry? plain = null;
        PhoneCountry? first = null;
        for (int i = 0; i < pool.Count; i++)
        {
            var entry = pool[i];
            if (!string.Equals(entry.Dial, dial, StringComparison.Ordinal)) continue;
            first ??= entry;
            if (byArea is null && entry.AreaCodes is { } codes)
            {
                for (int k = 0; k < codes.Count; k++)
                {
                    if (rest.StartsWith(codes[k], StringComparison.Ordinal))
                    {
                        byArea = entry;
                        break;
                    }
                }
            }
            if (plain is null && entry.AreaCodes is null)
            {
                plain = entry;
            }
        }
        return byArea ?? plain ?? first;
    }
}

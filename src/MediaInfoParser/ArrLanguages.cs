using System;
using System.Collections.Generic;
using System.Linq;

namespace MediaInfoTools
{
    /// <summary>
    /// Language names as Radarr and Sonarr use them ("Portuguese (Brazil)", "Spanish (Latino)"), found from a language code or a BDInfo language name. Covers every language either
    /// app knows; a few are known to only one of them (Telugu and Kannada to Radarr, Uzbek and Malay
    /// to Sonarr, for example).
    /// </summary>
    internal static class ArrLanguages
    {
        // ISO 639-1 codes, then ISO 639-2 (bibliographic and terminology) codes, and old or
        // Chinese-variety codes MediaInfo and BDInfo can show
        private static readonly Dictionary<string, string> _byCode = new(StringComparer.OrdinalIgnoreCase)
        {
            { "en", "English" }, { "fr", "French" }, { "es", "Spanish" }, { "de", "German" },
            { "it", "Italian" }, { "da", "Danish" }, { "nl", "Dutch" }, { "ja", "Japanese" },
            { "is", "Icelandic" }, { "zh", "Chinese" }, { "ru", "Russian" }, { "pl", "Polish" },
            { "vi", "Vietnamese" }, { "sv", "Swedish" }, { "no", "Norwegian" }, { "nb", "Norwegian" },
            { "nn", "Norwegian" }, { "fi", "Finnish" }, { "tr", "Turkish" }, { "pt", "Portuguese" },
            { "el", "Greek" }, { "ko", "Korean" }, { "hu", "Hungarian" }, { "he", "Hebrew" },
            { "iw", "Hebrew" }, { "lt", "Lithuanian" }, { "cs", "Czech" }, { "hi", "Hindi" },
            { "ro", "Romanian" }, { "mo", "Romanian" }, { "th", "Thai" }, { "bg", "Bulgarian" },
            { "ar", "Arabic" }, { "uk", "Ukrainian" }, { "fa", "Persian" }, { "bn", "Bengali" },
            { "sk", "Slovak" }, { "lv", "Latvian" }, { "ca", "Catalan" }, { "hr", "Croatian" },
            { "sr", "Serbian" }, { "bs", "Bosnian" }, { "et", "Estonian" }, { "ta", "Tamil" },
            { "id", "Indonesian" }, { "in", "Indonesian" }, { "te", "Telugu" }, { "mk", "Macedonian" },
            { "sl", "Slovenian" }, { "ml", "Malayalam" }, { "kn", "Kannada" }, { "sq", "Albanian" },
            { "af", "Afrikaans" }, { "mr", "Marathi" }, { "tl", "Tagalog" }, { "ur", "Urdu" },
            { "rm", "Romansh" }, { "mn", "Mongolian" }, { "ka", "Georgian" }, { "ga", "Irish" },
            { "az", "Azerbaijani" }, { "uz", "Uzbek" }, { "ms", "Malay" },
            { "eng", "English" }, { "fre", "French" }, { "fra", "French" }, { "spa", "Spanish" },
            { "ger", "German" }, { "deu", "German" }, { "ita", "Italian" }, { "dan", "Danish" },
            { "dut", "Dutch" }, { "nld", "Dutch" }, { "jpn", "Japanese" }, { "ice", "Icelandic" },
            { "isl", "Icelandic" }, { "chi", "Chinese" }, { "zho", "Chinese" }, { "rus", "Russian" },
            { "pol", "Polish" }, { "vie", "Vietnamese" }, { "swe", "Swedish" }, { "nor", "Norwegian" },
            { "nob", "Norwegian" }, { "nno", "Norwegian" }, { "fin", "Finnish" }, { "tur", "Turkish" },
            { "por", "Portuguese" }, { "gre", "Greek" }, { "ell", "Greek" }, { "kor", "Korean" },
            { "hun", "Hungarian" }, { "heb", "Hebrew" }, { "lit", "Lithuanian" }, { "cze", "Czech" },
            { "ces", "Czech" }, { "hin", "Hindi" }, { "rum", "Romanian" }, { "ron", "Romanian" },
            { "tha", "Thai" }, { "bul", "Bulgarian" }, { "ara", "Arabic" }, { "ukr", "Ukrainian" },
            { "per", "Persian" }, { "fas", "Persian" }, { "ben", "Bengali" }, { "slo", "Slovak" },
            { "slk", "Slovak" }, { "lav", "Latvian" }, { "cat", "Catalan" }, { "hrv", "Croatian" },
            { "scr", "Croatian" }, { "srp", "Serbian" }, { "scc", "Serbian" }, { "bos", "Bosnian" },
            { "est", "Estonian" }, { "tam", "Tamil" }, { "ind", "Indonesian" }, { "tel", "Telugu" },
            { "mac", "Macedonian" }, { "mkd", "Macedonian" }, { "slv", "Slovenian" }, { "mal", "Malayalam" },
            { "kan", "Kannada" }, { "alb", "Albanian" }, { "sqi", "Albanian" }, { "afr", "Afrikaans" },
            { "mar", "Marathi" }, { "tgl", "Tagalog" }, { "urd", "Urdu" }, { "roh", "Romansh" },
            { "mon", "Mongolian" }, { "geo", "Georgian" }, { "kat", "Georgian" }, { "gle", "Irish" },
            { "aze", "Azerbaijani" }, { "uzb", "Uzbek" }, { "may", "Malay" }, { "msa", "Malay" },
            { "cmn", "Chinese" }, { "yue", "Chinese" }
        };

        // Spanish as spoken in Latin America: the region 419 or a Latin American country
        private static readonly HashSet<string> _latinAmerica = new(StringComparer.OrdinalIgnoreCase)
        {
            "419", "AR", "BO", "CL", "CO", "CR", "CU", "DO", "EC", "GT", "HN", "MX", "NI", "PA", "PE",
            "PR", "PY", "SV", "US", "UY", "VE"
        };

        // BDInfo's names (the ISO 639-2 English names) where they differ from Radarr's and Sonarr's
        private static readonly Dictionary<string, string> _bdInfoNames = new(StringComparer.Ordinal)
        {
            { "Norwegian Bokmål", "Norwegian" },
            { "Norwegian Nynorsk", "Norwegian" },
            { "Raeto-Romance", "Romansh" }
        };

        private static readonly HashSet<string> _names = new(_byCode.Values.Concat(new[] { "Portuguese (Brazil)", "Spanish (Latino)" }), StringComparer.Ordinal);

        /// <summary>The Radarr and Sonarr name for a language code such as "pt-BR", or null when neither app has it.</summary>
        public static string FromCode(string code)
        {
            var parts = code.Split('-');

            // A region is two letters ("BR", or "br" as some files have it) or three digits ("419");
            // three letters are a language extension ("zh-yue") and four a script ("zh-Hant")
            var region = parts.Skip(1).FirstOrDefault(p => (p.Length == 2 && p.All(char.IsAsciiLetter)) || (p.Length == 3 && p.All(char.IsAsciiDigit)));

            if (!_byCode.TryGetValue(parts[0], out var name))
            {
                return null;
            }

            return (name, region?.ToUpperInvariant()) switch
            {
                ("Portuguese", "BR") => "Portuguese (Brazil)",
                ("Spanish", var r) when r != null && _latinAmerica.Contains(r) => "Spanish (Latino)",

                // Temporary: Dutch (BE) is given as "Dutch", not "Flemish", until Radarr and Sonarr agree on it.
                // Both have a Flemish language, but Radarr can't map the name "Flemish" from an indexer (its
                // IsoLanguages table has no entry for it) and would drop the language; both map "Dutch".
                // RawLanguages still says "Dutch (BE)".
                _ => name
            };
        }

        /// <summary>The Radarr and Sonarr name for a language as BDInfo names it, or null when neither app has it.</summary>
        public static string FromBdInfoName(string name)
        {
            if (_names.Contains(name))
            {
                return name;
            }

            // BDInfo shows a language code it has no name for as the code itself
            return _bdInfoNames.TryGetValue(name, out var arrName) ? arrName : FromCode(name);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MediaInfoTools
{
    /// <summary>
    /// The words MediaInfo writes in each language its text output can be translated into
    /// (mediainfo --Language=file://fr.csv): section names, the labels and values this library
    /// reads, and language names. Taken from MediaInfo's own language files by
    /// the translations command of tools/MediaInfoParser.Tools. As MediaInfo does, an entry a translation leaves empty
    /// falls back to the English one.
    /// </summary>
    internal sealed class MediaInfoTranslations
    {
        private const string ResourceName = "MediaInfoTools.Resources.MediaInfoTranslations.tsv";
        private const string LanguageKeyPrefix = "Language_";

        private static readonly Lazy<IReadOnlyList<MediaInfoTranslations>> _all = new(Load);

        private readonly Dictionary<string, TrackKind> _kinds = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _codesByName = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _namesByCode = new(StringComparer.OrdinalIgnoreCase);

        private MediaInfoTranslations(string code, IReadOnlyDictionary<string, string> words)
        {
            Code = code;
            Separator = words["Config_Text_Separator"];
            NumberTag = words["Config_Text_NumberTag"];
            CompleteName = NormalizeLabel(words["CompleteName"]);
            Language = NormalizeLabel(words["Language"]);
            Title = NormalizeLabel(words["Title"]);
            Default = NormalizeLabel(words["Default"]);
            Forced = NormalizeLabel(words["Forced"]);
            Yes = words["Yes"];

            foreach (var kind in Enum.GetValues<TrackKind>())
            {
                _kinds.TryAdd(NormalizeLabel(words[kind.ToString()]), kind);
            }

            // Written by old MediaInfo versions before Menu replaced it
            _kinds.TryAdd(NormalizeLabel(words["Chapters"]), TrackKind.Menu);

            foreach (var (key, name) in words.Where(w => w.Key.StartsWith(LanguageKeyPrefix, StringComparison.Ordinal)))
            {
                var languageCode = key[LanguageKeyPrefix.Length..];
                _namesByCode.TryAdd(languageCode, name);
                _codesByName.TryAdd(name, languageCode);
            }
        }

        /// <summary>Every language, English first.</summary>
        public static IReadOnlyList<MediaInfoTranslations> All => _all.Value;

        public static MediaInfoTranslations English => All[0];

        public string Code { get; }

        /// <summary>What separates a label from its value: " : " in most languages, ": " in some, "：" in one.</summary>
        public string Separator { get; }

        /// <summary>What comes between a section's name and its number: " #" in most languages.</summary>
        public string NumberTag { get; }

        public string CompleteName { get; }
        public string Language { get; }
        public string Title { get; }
        public string Default { get; }
        public string Forced { get; }
        public string Yes { get; }

        public bool TryGetKind(string sectionName, out TrackKind kind)
        {
            return _kinds.TryGetValue(NormalizeLabel(sectionName), out kind);
        }

        /// <summary>
        /// A label as it can be compared: CJK translations write the spaces inside labels as full-width
        /// spaces ("전체　이름" for "전체 이름").
        /// </summary>
        public static string NormalizeLabel(string label)
        {
            return label.Replace('\u3000', ' ');
        }

        /// <summary>
        /// The language code behind a language name as this translation writes it, or null.
        /// MediaInfo writes a code it has a name for as that name ("Spanish (Latin America)"
        /// for es-419), else the name of its first part followed by the rest: "Portuguese (BR)"
        /// for pt-BR, "Chinese-Hant-TW" for zh-Hant-TW. A code it has no name for stays a code.
        /// </summary>
        public string FindCode(string name)
        {
            if (_codesByName.TryGetValue(name, out var code))
            {
                return code;
            }

            var open = name.LastIndexOf(" (", StringComparison.Ordinal);
            if (open > 0 && name.EndsWith(')') && _codesByName.TryGetValue(name[..open], out var baseCode))
            {
                return baseCode + "-" + name[(open + 2)..^1];
            }

            for (var dash = name.IndexOf('-', StringComparison.Ordinal); dash > 0; dash = name.IndexOf('-', dash + 1))
            {
                if (_codesByName.TryGetValue(name[..dash], out baseCode))
                {
                    return baseCode + name[dash..];
                }
            }

            return LooksLikeCode(name) ? name : null;
        }

        /// <summary>A language code's name as this translation writes it, the way MediaInfo builds it.</summary>
        public string NameOf(string code)
        {
            if (_namesByCode.TryGetValue(code, out var name))
            {
                return name;
            }

            var parts = code.Split('-');
            var first = _namesByCode.TryGetValue(parts[0], out var firstName) ? firstName : parts[0];

            return parts.Length switch
            {
                1 => first,
                2 => $"{first} ({parts[1]})",
                _ => first + code[parts[0].Length..]
            };
        }

        private static bool LooksLikeCode(string value)
        {
            var first = value.Split('-')[0];

            return first.Length is 2 or 3 && first.All(char.IsAsciiLetter) && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');
        }

        private static MediaInfoTranslations[] Load()
        {
            using var stream = typeof(MediaInfoTranslations).Assembly.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException($"Resource {ResourceName} is missing");
            using var reader = new StreamReader(stream);

            var header = reader.ReadLine()!.Split('\t');
            var rows = new List<string[]>();

            for (var line = reader.ReadLine(); line != null; line = reader.ReadLine())
            {
                rows.Add(line.Split('\t'));
            }

            var languages = new List<MediaInfoTranslations>();

            for (var column = 1; column < header.Length; column++)
            {
                var words = new Dictionary<string, string>(StringComparer.Ordinal);

                foreach (var row in rows)
                {
                    words[row[0]] = row[column].Length > 0 ? row[column] : row[1];
                }

                languages.Add(new MediaInfoTranslations(header[column], words));
            }

            return languages.ToArray();
        }
    }
}

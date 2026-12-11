using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace MediaInfoTools.Tools
{
    /// <summary>
    /// Writes MediaInfoTranslations.tsv: from MediaInfo's language files (one "key;value" CSV per language), only
    /// what the parser needs. That is each language's separator and number tag, its section names, the labels and
    /// values the parser reads, and its language names. One row per key, one column per language, English first.
    /// </summary>
    public static class TranslationTable
    {
        private static readonly string[] _keys =
        {
            "Config_Text_Separator", "Config_Text_NumberTag", "General", "Video", "Audio", "Text", "Other", "Image", "Menu", "Chapters",
            "CompleteName", "Language", "Title", "Default", "Forced", "Yes"
        };

        public static void Write(string languageFolder, string outputPath)
        {
            var files = Directory.GetFiles(languageFolder, "*.csv")
                .Where(path => Path.GetFileName(path) != "Language.csv") // The template every translation fills in
                .ToDictionary(Path.GetFileNameWithoutExtension, Load, StringComparer.Ordinal);

            var codes = new[] { "en" }.Concat(files.Keys.Where(code => code != "en").Order(StringComparer.Ordinal)).ToArray();
            var keys = _keys.Concat(files["en"].Keys.Where(key => key.StartsWith("Language_", StringComparison.Ordinal) && key != "Language_Name").Order(StringComparer.Ordinal)).ToArray();

            var table = new StringBuilder();
            table.Append("key\t").AppendJoin('\t', codes).Append('\n');

            foreach (var key in keys)
            {
                var values = codes.Select(code => files[code].GetValueOrDefault(key, string.Empty)).ToArray();

                if (values.Any(value => value.Contains('\t', StringComparison.Ordinal)))
                {
                    throw new InvalidDataException("A translation of " + key + " contains a tab");
                }

                table.Append(key).Append('\t').AppendJoin('\t', values).Append('\n');
            }

            File.WriteAllText(outputPath, table.ToString(), new UTF8Encoding(false));
            Console.WriteLine($"{keys.Length} keys x {codes.Length} languages -> {outputPath}");
        }

        private static Dictionary<string, string> Load(string path)
        {
            var entries = new Dictionary<string, string>(StringComparer.Ordinal);

            // ReadAllLines removes a byte-order mark and the line endings
            foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
            {
                var separator = line.IndexOf(';', StringComparison.Ordinal);

                if (separator >= 0)
                {
                    entries[line[..separator].Trim()] = line[(separator + 1)..];
                }
            }

            return entries;
        }
    }
}

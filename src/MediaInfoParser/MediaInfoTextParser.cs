using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MediaInfoTools
{
    /// <summary>
    /// Parses the default text output of MediaInfo (<c>mediainfo file.mkv</c>, without --Output or --Full),
    /// in English or in any language MediaInfo translates it into (<c>--Language=file://fr.csv</c>).
    /// </summary>
    /// <remarks>
    /// The format, as written by MediaInfoLib (MediaInfo_Inform.cpp):
    /// <list type="bullet">
    /// <item>Each stream is a section. A section starts with a header line naming the stream kind,
    /// followed by " #" and a number when the file has more than one stream of that kind ("Audio", "Text #2"),
    /// in the report's language ("Texte #2").</item>
    /// <item>Each following line is a field: the label padded with spaces to a column (40 characters, 25 full-width
    /// ones in Japanese; longer labels are cut), then the separator, then the value. The separator is " : " in most
    /// languages, ": " in Italian, Polish and Swedish and "：" in Chinese (Hong Kong). Values can themselves contain
    /// it or ":", and labels can contain ":" (Menu sections use times such as "00:00:36.384" as labels), so a line
    /// is split at the first separator.</item>
    /// <item>A blank line ends a section. Several files are simply written one after another,
    /// each starting with a "General" section.</item>
    /// <item>--inform_version and --inform_timestamp add "ReportBy" and "CreatedOn" fields after the last
    /// section of a file. They describe the report, not a stream, so they are skipped.</item>
    /// </list>
    /// The report's language is the one whose separator, number tag (" #", " Z" in Basque) and section names
    /// read every line. Its words for "Language", "Title", "Default", "Forced" and "Yes", and its language names,
    /// are then used to read the streams.
    /// </remarks>
    public static class MediaInfoTextParser
    {
        private const string MultipleValueSeparator = " / ";
        private const char ByteOrderMark = '﻿';

        /// <summary>Parses MediaInfo text output for one or more files.</summary>
        /// <param name="output">The complete text MediaInfo wrote.</param>
        /// <returns>One entry per file, in output order. Empty when the output is empty.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="output"/> is null.</exception>
        /// <exception cref="FormatException">In none of MediaInfo's languages is every line a section header or
        /// a field: the input is not MediaInfo's default text output.</exception>
        public static IReadOnlyList<MediaFile> Parse(string output)
        {
            ArgumentNullException.ThrowIfNull(output);

            var lines = output.TrimStart(ByteOrderMark).Split('\n').Select(line => line.TrimEnd()).ToArray();
            var (sections, languages) = ReadSections(lines);

            var files = new List<MediaFile>();
            var tracks = new List<MediaTrack>();
            string completeName = null;

            foreach (var section in sections)
            {
                var kind = section.Kind;

                if (kind == TrackKind.General && tracks.Count > 0)
                {
                    files.Add(new MediaFile(completeName, tracks.ToArray()));
                    tracks.Clear();
                }

                var track = ToTrack(kind, section, languages);

                if (kind == TrackKind.General)
                {
                    completeName = FirstValue(section.Fields, languages.Select(l => l.CompleteName));
                }

                tracks.Add(track);
            }

            if (tracks.Count > 0)
            {
                files.Add(new MediaFile(completeName, tracks.ToArray()));
            }

            return files;
        }

        // The sections as read in the first language that reads every line, and every language that does,
        // English first. Usually one; languages that write the same section names (Spanish and Galician, for
        // example) are all kept, and their words are all used to read the streams.
        private static (List<Section> Sections, MediaInfoTranslations[] Languages) ReadSections(string[] lines)
        {
            List<Section> sections = null;
            var languages = new List<MediaInfoTranslations>();
            var furthest = -1;

            foreach (var language in MediaInfoTranslations.All)
            {
                var read = TryReadSections(lines, language, out var failedAt);

                if (read != null)
                {
                    sections ??= read;
                    languages.Add(language);
                }
                else
                {
                    furthest = Math.Max(furthest, failedAt);
                }
            }

            if (sections == null)
            {
                throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"Line {furthest + 1} \"{lines[furthest]}\" is neither a MediaInfo section header nor a field, in any of MediaInfo's languages"));
            }

            return (sections, languages.ToArray());
        }

        // The sections as this language writes them, or null with the index of the first line it cannot read
        private static List<Section> TryReadSections(string[] lines, MediaInfoTranslations language, out int failedAt)
        {
            var sections = new List<Section>();
            Section current = null;
            failedAt = -1;

            for (var index = 0; index < lines.Length; index++)
            {
                var line = lines[index];

                if (line.Length == 0)
                {
                    current = null;
                }
                else if (TryParseField(line, language.Separator, out var field))
                {
                    // Fields outside a section (ReportBy, CreatedOn) describe the report, not a stream
                    current?.Fields.Add(field);
                }
                else if (TryParseHeader(line, language, out var kind, out var number))
                {
                    current = new Section(kind, number);
                    sections.Add(current);
                }
                else
                {
                    failedAt = index;
                    return null;
                }
            }

            return sections;
        }

        private static MediaTrack ToTrack(TrackKind kind, Section section, IReadOnlyList<MediaInfoTranslations> languages)
        {
            var language = FirstValue(section.Fields, languages.Select(l => l.Language));
            var rawLanguages = string.IsNullOrWhiteSpace(language)
                ? Array.Empty<string>()
                : language.Split(MultipleValueSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            return new MediaTrack(kind,
                                  section.Number,
                                  section.Fields.ToArray(),
                                  rawLanguages,
                                  rawLanguages.Select(raw => ArrName(raw, languages)).ToArray(),
                                  FirstValue(section.Fields, languages.Select(l => l.Title)),
                                  IsYes(FirstValue(section.Fields, languages.Select(l => l.Default)), languages),
                                  IsYes(FirstValue(section.Fields, languages.Select(l => l.Forced)), languages));
        }

        // The Radarr and Sonarr name of a language as the report names it; for a language neither app
        // has, its English name; for one MediaInfo could not name either, the report's own wording
        private static string ArrName(string raw, IEnumerable<MediaInfoTranslations> languages)
        {
            var code = languages.Select(language => language.FindCode(raw)).FirstOrDefault(c => c != null);

            if (code == null)
            {
                return raw;
            }

            return ArrLanguages.FromCode(code) ?? MediaInfoTranslations.English.NameOf(code);
        }

        private static bool IsYes(string value, IEnumerable<MediaInfoTranslations> languages)
        {
            return value != null && languages.Any(language => value == language.Yes);
        }

        // The value of the first field labelled with any of these labels (one per possible report language)
        private static string FirstValue(IEnumerable<MediaField> fields, IEnumerable<string> labels)
        {
            var wanted = labels.ToHashSet(StringComparer.Ordinal);

            return fields.FirstOrDefault(field => wanted.Contains(MediaInfoTranslations.NormalizeLabel(field.Name)))?.Value;
        }

        private static bool TryParseField(string line, string separator, out MediaField field)
        {
            var separatorIndex = line.IndexOf(separator, StringComparison.Ordinal);

            if (separatorIndex >= 0)
            {
                // Trim also removes the full-width spaces CJK labels are padded with
                field = new MediaField(line[..separatorIndex].Trim(), line[(separatorIndex + separator.Length)..].Trim());
                return true;
            }

            // A field with an empty value loses the separator's trailing space when the line is trimmed
            var emptyFieldEnding = separator.TrimEnd();

            if (line.EndsWith(emptyFieldEnding, StringComparison.Ordinal))
            {
                field = new MediaField(line[..^emptyFieldEnding.Length].Trim(), string.Empty);
                return true;
            }

            field = null;
            return false;
        }

        private static bool TryParseHeader(string line, MediaInfoTranslations language, out TrackKind kind, out int? number)
        {
            var name = line;
            number = null;

            var numberTagIndex = line.IndexOf(language.NumberTag, StringComparison.Ordinal);

            if (numberTagIndex >= 0)
            {
                name = line[..numberTagIndex];

                if (!int.TryParse(line[(numberTagIndex + language.NumberTag.Length)..], NumberStyles.None, CultureInfo.InvariantCulture, out var parsedNumber))
                {
                    kind = default;
                    return false;
                }

                number = parsedNumber;
            }

            return language.TryGetKind(name, out kind);
        }

        private sealed class Section
        {
            public Section(TrackKind kind, int? number)
            {
                Kind = kind;
                Number = number;
            }

            public TrackKind Kind { get; }
            public int? Number { get; }
            public List<MediaField> Fields { get; } = new();
        }
    }
}

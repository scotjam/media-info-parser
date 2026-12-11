using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MediaInfoTools
{
    /// <summary>
    /// Parses a BDInfo report: the full report, with one or more playlists, or its quick summary alone,
    /// as trackers often keep it. Each playlist becomes one <see cref="MediaFile"/>.
    /// </summary>
    /// <remarks>
    /// The format, as written by BDInfo (FormReport.cs):
    /// <list type="bullet">
    /// <item>The full report has, per playlist, "PLAYLIST REPORT:" with "Name:" first, then tables headed
    /// "VIDEO:", "AUDIO:", "SUBTITLES:" (graphics subtitles) and "TEXT:" (text subtitles). A table has a header
    /// row, a row of dashes, and a row per stream until a blank line. Columns are padded: in the audio, subtitle
    /// and text tables the codec takes 32 characters, then come the language, the bitrate ("640 kbps") and the
    /// description. A stream the playlist hides starts with "* ".</item>
    /// <item>The quick summary has one line per item, its label padded to 16 characters: "Playlist:",
    /// "Video:", "Audio: English / Dolby Digital Audio / 5.1 / ...", "Subtitle: English / 33.37 kbps".
    /// The full report repeats it at the end of each playlist; there it is skipped.</item>
    /// <item>The rest of the full report (disc information, files, chapters, stream diagnostics, notes and
    /// the forums paste) is free text as far as languages go, and is not read. "[code]" lines wrap parts of
    /// it for forums.</item>
    /// </list>
    /// BDInfo names languages in English (ISO 639-2 names), or shows the code when it has no name for it.
    /// </remarks>
    public static class BdInfoParser
    {
        private const char ByteOrderMark = '﻿';
        private const string Hidden = "* ";
        private const string Kbps = " kbps";
        private const string ValueSeparator = " / ";
        private const int StreamCodecWidth = 32;
        private const int SummaryLabelWidth = 16;

        private static readonly Dictionary<string, TrackKind> _tables = new(StringComparer.Ordinal)
        {
            { "VIDEO:", TrackKind.Video },
            { "AUDIO:", TrackKind.Audio },
            { "SUBTITLES:", TrackKind.Text },
            { "TEXT:", TrackKind.Text }
        };

        private static readonly HashSet<string> _summaryLabels = new(StringComparer.Ordinal)
        {
            "Disc Title:", "Disc Label:", "Disc Size:", "Protection:", "Extras:", "BDInfo:", "Playlist:", "Size:",
            "Length:", "Total Bitrate:", "Video:", "Audio:", "Subtitle:"
        };

        /// <summary>Parses a BDInfo report or quick summary.</summary>
        /// <param name="report">The report's text.</param>
        /// <returns>One entry per playlist, in report order. Empty when the report is empty.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="report"/> is null.</exception>
        /// <exception cref="FormatException">The text is neither a full BDInfo report nor a quick summary,
        /// or a stream table or summary line is not as BDInfo writes it.</exception>
        public static IReadOnlyList<MediaFile> Parse(string report)
        {
            ArgumentNullException.ThrowIfNull(report);

            var lines = report.TrimStart(ByteOrderMark)
                .Split('\n')
                .Select((line, index) => new Line(index + 1, line.TrimEnd()))
                .Where(line => line.Text is not ("[code]" or "[/code]"))
                .ToArray();

            if (lines.All(line => line.Text.Length == 0))
            {
                return Array.Empty<MediaFile>();
            }

            return lines.Any(line => line.Text == "PLAYLIST REPORT:") ? ParseFullReport(lines) : ParseQuickSummary(lines);
        }

        private static List<MediaFile> ParseFullReport(IReadOnlyList<Line> lines)
        {
            var files = new List<MediaFile>();
            List<MediaTrack> tracks = null;
            string name = null;

            for (var index = 0; index < lines.Count; index++)
            {
                var text = lines[index].Text;

                if (text == "PLAYLIST REPORT:")
                {
                    AddFile(files, name, tracks);
                    tracks = new List<MediaTrack>();
                    name = null;
                }
                else if (tracks != null && name == null && text.StartsWith("Name:", StringComparison.Ordinal))
                {
                    name = text["Name:".Length..].Trim();
                }
                else if (tracks != null && _tables.TryGetValue(text, out var kind))
                {
                    index = ReadTable(lines, index, kind, tracks);
                }
            }

            AddFile(files, name, tracks);

            return files;
        }

        // Reads the table whose heading is at lines[heading]; returns the index of its last line
        private static int ReadTable(IReadOnlyList<Line> lines, int heading, TrackKind kind, List<MediaTrack> tracks)
        {
            var index = heading + 1;

            while (index < lines.Count && lines[index].Text.Length == 0)
            {
                index++;
            }

            if (index + 1 >= lines.Count || !lines[index].Text.StartsWith("Codec", StringComparison.Ordinal) || !lines[index + 1].Text.StartsWith("-----", StringComparison.Ordinal))
            {
                throw NotBdInfo(lines[Math.Min(index, lines.Count - 1)], $"should be the column headings of the {lines[heading].Text} table");
            }

            for (index += 2; index < lines.Count && lines[index].Text.Length > 0; index++)
            {
                tracks.Add(kind == TrackKind.Video ? VideoRow(lines[index]) : StreamRow(lines[index], kind));
            }

            return index;
        }

        private static MediaTrack VideoRow(Line line)
        {
            var hidden = line.Text.StartsWith(Hidden, StringComparison.Ordinal);
            var codec = (hidden ? line.Text[Hidden.Length..] : line.Text).Split("  ", 2)[0].Trim();

            return Track(TrackKind.Video, new[] { new MediaField("Codec", codec), new MediaField("Row", line.Text.Trim()) }, null, hidden);
        }

        // "{codec,-32}{language,-16}{bitrate,-16}{description}"; the bitrate is the first "... kbps" after the codec
        private static MediaTrack StreamRow(Line line, TrackKind kind)
        {
            var text = line.Text;
            var kbps = text.Length > StreamCodecWidth ? text.IndexOf(Kbps, StreamCodecWidth, StringComparison.Ordinal) : -1;

            if (kbps < 0 || text[StreamCodecWidth - 1] != ' ')
            {
                throw NotBdInfo(line, "should be a stream: codec, language, bitrate in kbps and description");
            }

            var bitrateStart = kbps;
            while (bitrateStart > StreamCodecWidth && (char.IsAsciiDigit(text[bitrateStart - 1]) || text[bitrateStart - 1] is '.' or ','))
            {
                bitrateStart--;
            }

            if (bitrateStart == kbps)
            {
                throw NotBdInfo(line, "has no bitrate before \"kbps\"");
            }

            var hidden = text.StartsWith(Hidden, StringComparison.Ordinal);
            var codec = text[(hidden ? Hidden.Length : 0)..StreamCodecWidth].Trim();
            var language = text[StreamCodecWidth..bitrateStart].Trim();

            // The first "kbps" must be the bitrate column's, not one in the description
            if (language.Contains("  ", StringComparison.Ordinal) || language.Contains('/', StringComparison.Ordinal))
            {
                throw NotBdInfo(line, "has no bitrate after its language");
            }

            var bitrate = text[bitrateStart..(kbps + Kbps.Length)];
            var description = text[(kbps + Kbps.Length)..].Trim();

            var fields = new[]
            {
                new MediaField("Codec", codec),
                new MediaField("Language", language),
                new MediaField("Bitrate", bitrate),
                new MediaField("Description", description)
            };

            return Track(kind, fields, language, hidden);
        }

        private static List<MediaFile> ParseQuickSummary(IReadOnlyList<Line> lines)
        {
            var files = new List<MediaFile>();
            var tracks = new List<MediaTrack>();
            string name = null;

            foreach (var line in lines.Where(line => line.Text.Length > 0 && line.Text != "QUICK SUMMARY:"))
            {
                var hidden = line.Text.StartsWith(Hidden, StringComparison.Ordinal);
                var labelEnd = line.Text.IndexOf(':', StringComparison.Ordinal) + 1;
                var label = labelEnd > 0 ? line.Text[(hidden ? Hidden.Length : 0)..labelEnd] : null;

                if (label == null || !_summaryLabels.Contains(label) || (line.Text.Length > labelEnd && labelEnd < SummaryLabelWidth && line.Text[labelEnd] != ' '))
                {
                    throw NotBdInfo(line, "is not a line of a BDInfo report or quick summary");
                }

                var value = line.Text[labelEnd..].Trim();

                switch (label)
                {
                    // Each playlist's summary starts with the disc lines, or with "Playlist:" when they are left out
                    case "Disc Title:" or "Disc Label:" when tracks.Count > 0 || name != null:
                    case "Playlist:" when name != null:
                        AddFile(files, name, tracks);
                        tracks = new List<MediaTrack>();
                        name = label == "Playlist:" ? value : null;
                        break;
                    case "Playlist:":
                        name = value;
                        break;
                    case "Video:":
                        tracks.Add(Track(TrackKind.Video, new[] { new MediaField("Video", value) }, null, hidden));
                        break;
                    case "Audio:":
                    case "Subtitle:":
                        var language = value.Split(ValueSeparator, 2)[0].Trim();
                        var kind = label == "Audio:" ? TrackKind.Audio : TrackKind.Text;
                        tracks.Add(Track(kind, new[] { new MediaField(label.TrimEnd(':'), value) }, language, hidden));
                        break;
                }
            }

            AddFile(files, name, tracks);

            return files;
        }

        private static MediaTrack Track(TrackKind kind, IReadOnlyList<MediaField> fields, string language, bool hidden)
        {
            var raw = string.IsNullOrEmpty(language) ? Array.Empty<string>() : new[] { language };
            var allFields = hidden ? fields.Append(new MediaField("Hidden", "Yes")).ToArray() : fields;

            return new MediaTrack(kind, null, allFields, raw, raw.Select(l => ArrLanguages.FromBdInfoName(l) ?? l).ToArray(), null, false, false);
        }

        // Numbers the tracks as MediaInfo does: by position among tracks of their kind, when there are several
        private static void AddFile(List<MediaFile> files, string name, List<MediaTrack> tracks)
        {
            if (tracks == null || (tracks.Count == 0 && name == null))
            {
                return;
            }

            var numbered = tracks.Select(track =>
            {
                var sameKind = tracks.Where(t => t.Kind == track.Kind).ToList();
                int? number = sameKind.Count > 1 ? sameKind.IndexOf(track) + 1 : null;

                return new MediaTrack(track.Kind, number, track.Fields, track.RawLanguages, track.Languages, track.Title, track.IsDefault, track.IsForced);
            });

            files.Add(new MediaFile(name, numbered.ToArray()));
        }

        private static FormatException NotBdInfo(Line line, string problem)
        {
            return new FormatException(string.Create(CultureInfo.InvariantCulture, $"Line {line.Number} \"{line.Text}\" {problem}"));
        }

        private sealed record Line(int Number, string Text);
    }
}

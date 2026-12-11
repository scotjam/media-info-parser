using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace MediaInfoTools.Tools
{
    /// <summary>
    /// Writes the BDInfo fixtures. There is no disc to scan, so the reports are built with the same format strings
    /// BDInfo's FormReport.cs uses (UniqProject/BDInfo, UHD_Support branch): column widths, "kbps" formats, "* " for
    /// hidden streams and CRLF line endings. The disc, titles and numbers are made up.
    /// </summary>
    public static class BdInfoFixtures
    {
        private static readonly string[] _streamColumns = { "Codec", "Language", "Bitrate", "Description" };
        private static readonly string[] _streamDashes = { "---------------", "-------------", "-------------", "-----------" };
        private static readonly int[] _streamWidths = { 32, 16, 16, 16 };

        private static readonly string[] _disc =
        {
            Pad("Disc Title:", 16) + "Example Disc", Pad("Disc Label:", 16) + "EXAMPLE_DISC", Pad("Disc Size:", 16) + Thousands(46123456789) + " bytes",
            Pad("Protection:", 16) + "AACS", Pad("Extras:", 16) + "BD-Java", Pad("BDInfo:", 16) + "0.7.5.5"
        };

        private static readonly Playlist[] _playlists =
        {
            new(
                "00800.MPLS",
                "2:03:08.381",
                38123456789,
                41.27,
                new[] { new Video("MPEG-4 AVC Video", "33000 kbps", "1080p / 23.976 fps / 16:9 / High Profile 4.1") },
                new[]
                {
                    new Audio(false, "DTS-HD Master Audio", "English", 4214, "5.1 / 48 kHz / 4214 kbps / 24-bit (DTS Core: 5.1 / 48 kHz / 1509 kbps / 24-bit)"),
                    new Audio(false, "Dolby Digital Audio", "French", 640, "5.1 / 48 kHz / 640 kbps / DN -4dB"),
                    new Audio(false, "Dolby Digital Audio", "Norwegian Bokmål", 448, "5.1 / 48 kHz / 448 kbps"),
                    new Audio(true, "Dolby Digital Audio", "English", 192, "2.0 / 48 kHz / 192 kbps / DN -4dB / Dolby Surround")
                },
                new[]
                {
                    new Subtitle(false, "Presentation Graphics", "English", 33.37), new Subtitle(false, "Presentation Graphics", "Portuguese", 28.11),
                    new Subtitle(false, "Presentation Graphics", "Norwegian Nynorsk", 25.02), new Subtitle(false, "Presentation Graphics", "Raeto-Romance", 20.5),
                    new Subtitle(true, "Presentation Graphics", "qaa", 0.12)
                },
                new[] { new Subtitle(false, "Text Subtitles", "Swahili", 0.3) }),
            new(
                "00801.MPLS",
                "0:12:00.000",
                2123456789,
                23.59,
                new[] { new Video("MPEG-H HEVC Video", "20000 kbps", "2160p / 23.976 fps / 16:9 / Main 10 @ Level 5.1 @ High / 10 bits / HDR10 / BT.2020") },
                new[] { new Audio(false, "Dolby TrueHD/Atmos Audio", "German", 4512, "7.1 / 48 kHz / 4512 kbps / 24-bit (AC3 Embedded: 5.1 / 48 kHz / 640 kbps)") },
                new[] { new Subtitle(false, "Presentation Graphics", "German", 30.0) },
                Array.Empty<Subtitle>())
        };

        public static void Write(string folder)
        {
            Directory.CreateDirectory(folder);
            WriteReport(folder, "full-report.txt", FullReport());
            WriteReport(folder, "quick-summary.txt", new[] { "[code]" }.Concat(Summary(_playlists[0], true)).Append("[/code]"));
            WriteReport(folder, "two-quick-summaries.txt", Summary(_playlists[0], true).Append(string.Empty).Concat(Summary(_playlists[1], false)));
            Console.WriteLine("written to " + folder);
        }

        private static List<string> FullReport()
        {
            var lines = new List<string>(_disc)
            {
                string.Empty, Pad("Notes:", 16), string.Empty, "BDINFO HOME:", "  Cinema Squid (old)", "    http://www.cinemasquid.com/blu-ray/tools/bdinfo",
                "  UniqProject GitHub (new)", "   https://github.com/UniqProject/BDInfo", string.Empty, "INCLUDES FORUMS REPORT FOR:",
                "  AVS Forum Blu-ray Audio and Video Specifications Thread", "    http://www.avsforum.com/avs-vb/showthread.php?t=1155731", string.Empty
            };

            int[] forumWidths = { 64, 8, 8, 16, 18, 13, 13, 42, 0 };

            foreach (var p in _playlists)
            {
                lines.AddRange(new[]
                {
                    string.Empty, new string('*', 20), "PLAYLIST: " + p.Name, new string('*', 20), string.Empty, "<--- BEGIN FORUMS PASTE --->", "[code]",
                    Row(forumWidths, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, "Total", "Video", string.Empty, string.Empty).TrimEnd(),
                    Row(forumWidths, "Title", "Codec", "Length", "Movie Size", "Disc Size", "Bitrate", "Bitrate", "Main Audio Track", "Secondary Audio Track"),
                    Row(forumWidths, "-----", "------", "-------", "--------------", "----------------", "-----------", "-----------", "------------------", "---------------------"),
                    Row(forumWidths, p.Name, "AVC", p.Length[..7], Thousands(p.Size), "46,123,456,789", Number(p.Bitrate) + " Mbps", "33.00 Mbps", "English DTS-HD Master 5.1 4214Kbps", string.Empty),
                    "[/code]", string.Empty, "[code]", string.Empty, "DISC INFO:", string.Empty
                });
                lines.AddRange(_disc);
                lines.AddRange(new[]
                {
                    string.Empty, "PLAYLIST REPORT:", string.Empty, Pad("Name:", 24) + p.Name, Pad("Length:", 24) + p.Length + " (h:m:s.ms)",
                    Pad("Size:", 24) + Thousands(p.Size) + " bytes", Pad("Total Bitrate:", 24) + Number(p.Bitrate) + " Mbps"
                });

                if (p.Audio.Any(audio => audio.Hidden))
                {
                    lines.AddRange(new[] { string.Empty, "(*) Indicates included stream hidden by this playlist." });
                }

                lines.AddRange(new[] { string.Empty, "VIDEO:", string.Empty, Pad("Codec", 24) + Pad("Bitrate", 20) + Pad("Description", 16), Pad("---------------", 24) + Pad("-------------", 20) + Pad("-----------", 16) });
                lines.AddRange(p.Video.Select(video => Pad(video.Codec, 24) + Pad(video.Bitrate, 20) + Pad(video.Description, 16)));
                lines.AddRange(new[] { string.Empty, "AUDIO:", string.Empty });
                lines.AddRange(Table(p.Audio.Select(a => new[] { Hidden(a.Hidden) + a.Codec, a.Language, a.Kbps.ToString(CultureInfo.InvariantCulture).PadLeft(5) + " kbps", a.Description })));
                lines.AddRange(new[] { string.Empty, "SUBTITLES:", string.Empty });
                lines.AddRange(Table(SubtitleRows(p.Subtitles)));

                if (p.Text.Length > 0)
                {
                    lines.AddRange(new[] { string.Empty, "TEXT:", string.Empty });
                    lines.AddRange(Table(SubtitleRows(p.Text)));
                }

                lines.AddRange(new[]
                {
                    string.Empty, "FILES:", string.Empty, Pad("Name", 16) + Pad("Time In", 16) + Pad("Length", 16) + Pad("Size", 16) + Pad("Total Bitrate", 16),
                    Pad("---------------", 16) + Pad("-------------", 16) + Pad("-------------", 16) + Pad("-------------", 16) + Pad("-------------", 16),
                    Pad(Pad("00000.M2TS", 16) + Pad("0:00:00.000", 16) + Pad(p.Length, 16) + Thousands(p.Size), 64) + "  41,272 kbps",
                    string.Empty, "CHAPTERS:", string.Empty, Pad("Number", 16) + Pad("Time In", 16) + Pad("Length", 16) + Pad("Avg Video Rate", 16),
                    Pad("1", 16) + Pad("0:00:00.000", 16) + Pad("0:05:12.000", 16) + Pad("31,234 kbps", 16),
                    string.Empty, "STREAM DIAGNOSTICS:", string.Empty, Pad("File", 16) + Pad("PID", 16) + Pad("Type", 16) + Pad("Codec", 24) + Pad("Language", 24),
                    Pad("00000.M2TS", 16) + Pad("4113 (0x1011)", 16) + Pad("0x1B", 16) + Pad("AVC", 24) + Pad(string.Empty, 24),
                    string.Empty, "[/code]", string.Empty, "<---- END FORUMS PASTE ---->", string.Empty, "QUICK SUMMARY:", string.Empty
                });
                lines.AddRange(Summary(p, true));
                lines.Add(string.Empty);
            }

            return lines;
        }

        private static IEnumerable<string> Summary(Playlist p, bool withDisc)
        {
            var lines = (withDisc ? _disc.Take(4) : Enumerable.Empty<string>()).Concat(new[]
            {
                Pad("Playlist:", 16) + p.Name, Pad("Size:", 16) + Thousands(p.Size) + " bytes", Pad("Length:", 16) + p.Length,
                Pad("Total Bitrate:", 16) + Number(p.Bitrate) + " Mbps"
            });

            return lines
                .Concat(p.Video.Select(video => Pad("Video:", 16) + $"{video.Codec} / {video.Bitrate} / {video.Description}"))
                .Concat(p.Audio.Select(audio => Pad(Hidden(audio.Hidden) + "Audio:", 16) + $"{audio.Language} / {audio.Codec} / {audio.Description}"))
                .Concat(p.Subtitles.Select(sub => (Pad(Hidden(sub.Hidden) + "Subtitle:", 16) + $"{sub.Language} / {Kbps(sub.Kbps)} kbps").Replace("/  ", "/ ", StringComparison.Ordinal)));
        }

        private static IEnumerable<string[]> SubtitleRows(IEnumerable<Subtitle> subtitles)
        {
            return subtitles.Select(sub => new[] { Hidden(sub.Hidden) + sub.Codec, sub.Language, Kbps(sub.Kbps) + " kbps", string.Empty });
        }

        private static IEnumerable<string> Table(IEnumerable<string[]> rows)
        {
            return new[] { Row(_streamWidths, _streamColumns), Row(_streamWidths, _streamDashes) }.Concat(rows.Select(row => Row(_streamWidths, row)));
        }

        // Each value padded to its column, never cut, as BDInfo's {0,-n} formats do
        private static string Row(int[] widths, params string[] values)
        {
            return string.Concat(values.Zip(widths, Pad));
        }

        private static string Pad(string value, int width)
        {
            return value.PadRight(width);
        }

        private static string Hidden(bool hidden)
        {
            return hidden ? "* " : string.Empty;
        }

        private static string Kbps(double kbps)
        {
            return kbps.ToString("F2", CultureInfo.InvariantCulture).PadLeft(5);
        }

        private static string Thousands(long value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture);
        }

        private static string Number(double value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        // Lines lose their trailing spaces, except where BDInfo leaves a padded column at the end of a line
        private static void WriteReport(string folder, string name, IEnumerable<string> lines)
        {
            var text = string.Concat(lines.Select(line => (line.EndsWith("  ", StringComparison.Ordinal) ? line : line.TrimEnd()) + "\r\n"));
            File.WriteAllText(Path.Combine(folder, name), text, new UTF8Encoding(false));
        }

        private sealed record Playlist(string Name, string Length, long Size, double Bitrate, Video[] Video, Audio[] Audio, Subtitle[] Subtitles, Subtitle[] Text);

        private sealed record Video(string Codec, string Bitrate, string Description);

        private sealed record Audio(bool Hidden, string Codec, string Language, int Kbps, string Description);

        private sealed record Subtitle(bool Hidden, string Codec, string Language, double Kbps);
    }
}

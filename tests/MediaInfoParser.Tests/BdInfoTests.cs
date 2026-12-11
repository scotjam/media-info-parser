using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MediaInfoTools.Tests
{
    /// <summary>
    /// BDInfo reports built by tools/MediaInfoParser.Tools with BDInfo's own format strings: a full report
    /// with two playlists, a quick summary alone, and two quick summaries one after the other.
    /// </summary>
    public class BdInfoTests
    {
        [Fact]
        public void Full_report_gives_one_file_per_playlist()
        {
            var files = Parse("full-report.txt");

            Assert.Equal(new[] { "00800.MPLS", "00801.MPLS" }, files.Select(file => file.CompleteName));
            Assert.Equal(new[] { "German" }, files[1].AudioLanguages);
            Assert.Equal(new[] { "German" }, files[1].SubtitleLanguages);
        }

        [Fact]
        public void Full_report_languages_are_named_as_Radarr_and_Sonarr_name_them()
        {
            var file = Parse("full-report.txt")[0];

            Assert.Equal(new[] { "English", "French", "Norwegian" }, file.AudioLanguages);
            Assert.Equal(new[] { "English", "French", "Norwegian Bokmål" }, file.RawAudioLanguages);

            // Graphics subtitles, then text subtitles; "qaa" is a code BDInfo has no name for
            Assert.Equal(new[] { "English", "Portuguese", "Norwegian", "Romansh", "qaa", "Swahili" }, file.SubtitleLanguages);
            Assert.Equal(new[] { "English", "Portuguese", "Norwegian Nynorsk", "Raeto-Romance", "qaa", "Swahili" }, file.RawSubtitleLanguages);
        }

        [Fact]
        public void Full_report_rows_keep_their_columns_even_when_a_language_fills_its_own()
        {
            var file = Parse("full-report.txt")[0];

            var nynorsk = file.SubtitleTracks[2];
            Assert.Equal("Presentation Graphics", nynorsk.GetValue("Codec"));
            Assert.Equal("Norwegian Nynorsk", nynorsk.GetValue("Language"));
            Assert.Equal("25.02 kbps", nynorsk.GetValue("Bitrate"));

            var dts = file.AudioTracks[0];
            Assert.Equal("4214 kbps", dts.GetValue("Bitrate"));
            Assert.Equal("5.1 / 48 kHz / 4214 kbps / 24-bit (DTS Core: 5.1 / 48 kHz / 1509 kbps / 24-bit)", dts.GetValue("Description"));
        }

        [Fact]
        public void Full_report_marks_hidden_streams_and_numbers_tracks()
        {
            var file = Parse("full-report.txt")[0];

            Assert.Equal(new int?[] { 1, 2, 3, 4 }, file.AudioTracks.Select(track => track.Number));
            Assert.Equal(new[] { null, null, null, "Yes" }, file.AudioTracks.Select(track => track.GetValue("Hidden")));
            Assert.Equal("Dolby Digital Audio", file.AudioTracks[3].GetValue("Codec"));
            Assert.Null(Assert.Single(file.Tracks, track => track.Kind == TrackKind.Video).Number);
        }

        [Fact]
        public void Quick_summary_alone()
        {
            var file = Assert.Single(Parse("quick-summary.txt"));

            Assert.Equal("00800.MPLS", file.CompleteName);
            Assert.Equal(new[] { "English", "French", "Norwegian" }, file.AudioLanguages);
            Assert.Equal(new[] { "English", "Portuguese", "Norwegian", "Romansh", "qaa" }, file.SubtitleLanguages);
            Assert.Equal("Yes", file.AudioTracks[3].GetValue("Hidden"));
        }

        [Fact]
        public void Quick_summaries_one_after_another()
        {
            var files = Parse("two-quick-summaries.txt");

            Assert.Equal(new[] { "00800.MPLS", "00801.MPLS" }, files.Select(file => file.CompleteName));
            Assert.Equal(new[] { "German" }, files[1].AudioLanguages);
        }

        [Theory]
        [InlineData("Some notes about the disc")]
        [InlineData("Disc Label:     X\nAudio           English / DTS")] // label without its colon
        [InlineData("General\nComplete name                            : a.mkv")] // MediaInfo, not BDInfo
        public void Text_that_is_not_a_BDInfo_report_is_rejected(string report)
        {
            Assert.Throws<FormatException>(() => BdInfoParser.Parse(report));
        }

        [Fact]
        public void A_stream_row_without_a_bitrate_is_rejected()
        {
            var report = File.ReadAllText(FixturePath("full-report.txt")).Replace(" 640 kbps      5.1", " 640           5.1", StringComparison.Ordinal);

            var error = Assert.Throws<FormatException>(() => BdInfoParser.Parse(report));
            Assert.Contains("Dolby Digital Audio", error.Message, StringComparison.Ordinal);
        }

        [Theory]
        [InlineData("")]
        [InlineData("[code]\r\n\r\n[/code]")]
        public void Empty_report_yields_no_files(string report)
        {
            Assert.Empty(BdInfoParser.Parse(report));
        }

        [Fact]
        public void Null_input_is_rejected()
        {
            Assert.Throws<ArgumentNullException>(() => BdInfoParser.Parse(null));
        }

        private static IReadOnlyList<MediaFile> Parse(string fileName)
        {
            return BdInfoParser.Parse(File.ReadAllText(FixturePath(fileName)));
        }

        private static string FixturePath(string fileName)
        {
            return Path.Combine(AppContext.BaseDirectory, "Fixtures", "BdInfo", fileName);
        }
    }
}

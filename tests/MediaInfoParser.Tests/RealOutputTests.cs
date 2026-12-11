using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MediaInfoTools.Tests
{
    /// <summary>Tests against complete MediaInfo text output, of test files made with ffmpeg.</summary>
    public class RealOutputTests
    {
        [Fact]
        public void Single_unnumbered_audio_and_subtitle_sections()
        {
            var file = Assert.Single(ParseFixture("one-audio-one-subtitle.txt"));

            Assert.Equal(new[] { "English" }, file.AudioLanguages);
            Assert.Equal(new[] { "English" }, file.SubtitleLanguages);
            Assert.Null(Assert.Single(file.AudioTracks).Number);
            Assert.Equal(@"\\server\share\Movies\Example Movie (2000)\Example.Movie.2000.720p.WEB-DL.mkv", file.CompleteName);
        }

        [Fact]
        public void Many_subtitles_with_menu_and_report_footer()
        {
            var file = Assert.Single(ParseFixture("many-subtitles-with-menu.txt"));

            Assert.Equal(new[] { "English" }, file.AudioLanguages);
            Assert.Equal(43, file.SubtitleTracks.Count);
            Assert.Equal(
                new[]
                {
                    "English", "Arabic", "Bulgarian", "Chinese", "Czech", "Danish", "Dutch", "Estonian", "Finnish",
                    "French", "German", "Greek", "Hebrew", "Hindi", "Hungarian", "Indonesian", "Italian", "Japanese",
                    "Korean", "Latvian", "Lithuanian", "Malay", "Norwegian", "Polish", "Portuguese", "Russian",
                    "Slovak", "Slovenian", "Spanish", "Swedish", "Tamil", "Telugu", "Thai", "Turkish", "Ukrainian",
                    "Vietnamese"
                },
                file.SubtitleLanguages);

            var forced = file.SubtitleTracks[0];
            Assert.Equal(1, forced.Number);
            Assert.Equal("English (Forced)", forced.Title);
            Assert.True(forced.IsDefault);
            Assert.True(forced.IsForced);

            Assert.Equal(43, file.SubtitleTracks[^1].Number);
        }

        [Fact]
        public void Menu_labels_containing_colons_are_kept_whole_and_footer_is_not_a_field()
        {
            var file = Assert.Single(ParseFixture("many-subtitles-with-menu.txt"));
            var menu = file.Tracks[^1];

            Assert.Equal(TrackKind.Menu, menu.Kind);
            Assert.Equal(new[] { new MediaField("00:00:00.000", "Chapter 01"), new MediaField("00:00:36.384", "Chapter 02") }, menu.Fields);
        }

        [Fact]
        public void Two_files_in_one_output_with_crlf_line_endings()
        {
            var files = ParseFixture("two-files.txt");

            Assert.Equal(2, files.Count);
            Assert.Equal("multi.mkv", files[0].CompleteName);
            Assert.Equal(new[] { "English", "French", "Japanese" }, files[0].AudioLanguages);
            Assert.Equal(4, files[0].AudioTracks.Count); // The fourth audio track has no language tag
            Assert.Empty(files[0].AudioTracks[3].Languages);
            Assert.Equal(new[] { "English", "Spanish", "Portuguese (Brazil)" }, files[0].SubtitleLanguages);
            Assert.Equal(new[] { "English", "Spanish", "Portuguese (BR)" }, files[0].RawSubtitleLanguages);

            Assert.Equal("single.mp4", files[1].CompleteName);
            Assert.Equal(new[] { "German" }, files[1].AudioLanguages);
            Assert.Empty(files[1].SubtitleLanguages);
        }

        [Fact]
        public void Inform_version_and_timestamp_footers_are_skipped()
        {
            var files = ParseFixture("two-files-with-report-info.txt");

            Assert.Equal(2, files.Count);
            Assert.All(files, file => Assert.DoesNotContain(file.Tracks.SelectMany(track => track.Fields), field => field.Name is "ReportBy" or "CreatedOn"));
            Assert.Equal(new[] { "English", "French", "Japanese" }, files[0].AudioLanguages);
            Assert.Equal(new[] { "German" }, files[1].AudioLanguages);
        }

        [Fact]
        public void Mp4_with_numbered_tracks_and_audio_only_file_without_language()
        {
            var files = ParseFixture("mp4-and-flac.txt");

            Assert.Equal(2, files.Count);
            Assert.Equal(new[] { "Italian", "German" }, files[0].AudioLanguages);
            Assert.Equal(new[] { "Swedish", "Chinese" }, files[0].SubtitleLanguages);

            var flacAudio = Assert.Single(files[1].AudioTracks);
            Assert.Empty(flacAudio.Languages);
            Assert.Empty(files[1].AudioLanguages);
        }

        private static IReadOnlyList<MediaFile> ParseFixture(string fileName)
        {
            return MediaInfoTextParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName)));
        }
    }
}

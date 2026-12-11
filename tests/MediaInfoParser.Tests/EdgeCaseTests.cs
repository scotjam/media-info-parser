using System;
using System.Linq;

namespace MediaInfoTools.Tests
{
    /// <summary>Tests for format rules that the sample reports don't happen to exercise.</summary>
    public class EdgeCaseTests
    {
        [Fact]
        public void Several_languages_in_one_field_are_split()
        {
            var output = Lines(
                "General",
                "Complete name                            : broadcast.ts",
                "",
                "Audio",
                "Language                                 : English / French",
                "",
                "Text",
                "Language                                 : German / German / Italian");

            var file = Assert.Single(MediaInfoTextParser.Parse(output));

            Assert.Equal(new[] { "English", "French" }, file.AudioTracks[0].Languages);
            Assert.Equal(new[] { "German", "German", "Italian" }, file.SubtitleTracks[0].Languages);
            Assert.Equal(new[] { "German", "Italian" }, file.SubtitleLanguages);
        }

        [Fact]
        public void Language_more_info_is_not_mistaken_for_the_language()
        {
            var output = Lines(
                "General",
                "",
                "Audio",
                "Language                                 : English",
                "Language, more info                      : Director's Comments");

            var file = Assert.Single(MediaInfoTextParser.Parse(output));

            Assert.Equal(new[] { "English" }, file.AudioLanguages);
        }

        [Theory]
        [InlineData("Portuguese (BR)", "Portuguese (Brazil)")]
        [InlineData("Spanish (MX)", "Spanish (Latino)")]
        [InlineData("Spanish (Latin America)", "Spanish (Latino)")]
        [InlineData("Spanish (ES)", "Spanish")]
        [InlineData("Dutch (BE)", "Dutch")] // Not "Flemish" for now: Radarr drops that name
        [InlineData("Chinese (Traditional)", "Chinese")]
        [InlineData("Cantonese", "Chinese")]
        [InlineData("Norwegian Bokmal", "Norwegian")]
        [InlineData("Chinese-Hant-TW", "Chinese")]
        [InlineData("English (US)", "English")]
        [InlineData("Swahili (KE)", "Swahili (KE)")]
        [InlineData("qaa", "qaa")]
        [InlineData("Klingon, sort of", "Klingon, sort of")]
        public void Languages_are_named_as_Radarr_and_Sonarr_name_them(string raw, string arr)
        {
            var output = Lines("General", "", "Audio", "Language                                 : " + raw);

            var audio = Assert.Single(Assert.Single(MediaInfoTextParser.Parse(output)).AudioTracks);

            Assert.Equal(new[] { arr }, audio.Languages);
            Assert.Equal(new[] { raw }, audio.RawLanguages);
        }

        [Fact]
        public void Values_containing_the_separator_are_kept_whole()
        {
            var output = Lines(
                "General",
                "Title                                    : Part 1 : The Beginning",
                "Comment                                  : time=12:30");

            var general = Assert.Single(Assert.Single(MediaInfoTextParser.Parse(output)).Tracks);

            Assert.Equal("Part 1 : The Beginning", general.GetValue("Title"));
            Assert.Equal("time=12:30", general.GetValue("Comment"));
        }

        [Fact]
        public void Labels_cut_at_forty_characters_still_parse()
        {
            // MediaInfo cuts labels longer than its 40-character column, leaving no padding before " : "
            var output = Lines(
                "General",
                "",
                "Audio",
                "Format settings, Endianness and the rest : Little",
                "Language                                 : Japanese");

            var audio = Assert.Single(Assert.Single(MediaInfoTextParser.Parse(output)).AudioTracks);

            Assert.Equal("Little", audio.GetValue("Format settings, Endianness and the rest"));
            Assert.Equal(new[] { "Japanese" }, audio.Languages);
        }

        [Fact]
        public void Field_with_empty_value_is_kept()
        {
            var output = Lines("General", "Title                                    : ");

            var general = Assert.Single(Assert.Single(MediaInfoTextParser.Parse(output)).Tracks);

            Assert.Equal(string.Empty, general.GetValue("Title"));
        }

        [Fact]
        public void Every_stream_kind_header_is_recognised()
        {
            var output = Lines("General", "", "Video", "", "Audio #1", "", "Audio #2", "", "Text", "", "Other #1", "", "Image", "", "Menu", "", "Chapters");

            var file = Assert.Single(MediaInfoTextParser.Parse(output));

            Assert.Equal(
                new[] { TrackKind.General, TrackKind.Video, TrackKind.Audio, TrackKind.Audio, TrackKind.Text, TrackKind.Other, TrackKind.Image, TrackKind.Menu, TrackKind.Menu },
                file.Tracks.Select(track => track.Kind));
            Assert.Equal(new int?[] { null, null, 1, 2, null, 1, null, null, null }, file.Tracks.Select(track => track.Number));
        }

        [Fact]
        public void Byte_order_mark_and_missing_blank_lines_are_tolerated()
        {
            var output = "\uFEFFGeneral\r\nAudio\r\nLanguage                                 : Hindi\r\n";

            var file = Assert.Single(MediaInfoTextParser.Parse(output));

            Assert.Equal(new[] { "Hindi" }, file.AudioLanguages);
        }

        [Fact]
        public void Output_without_general_section_still_yields_a_file()
        {
            var output = Lines("Text #1", "Language                                 : Korean");

            var file = Assert.Single(MediaInfoTextParser.Parse(output));

            Assert.Null(file.CompleteName);
            Assert.Equal(new[] { "Korean" }, file.SubtitleLanguages);
        }

        [Theory]
        [InlineData("")]
        [InlineData("\r\n\r\n")]
        public void Empty_output_yields_no_files(string output)
        {
            Assert.Empty(MediaInfoTextParser.Parse(output));
        }

        [Theory]
        [InlineData("{\"media\":{\"track\":[]}}")] // --Output=JSON
        [InlineData("<?xml version=\"1.0\" encoding=\"UTF-8\"?>")] // --Output=XML
        [InlineData("0000 File Type (32 bytes)")] // --Details=1
        [InlineData("General\nAudio #x")] // malformed header
        [InlineData("General\nSound")] // not a stream kind in any language
        public void Input_that_is_not_default_text_output_is_rejected(string output)
        {
            Assert.Throws<FormatException>(() => MediaInfoTextParser.Parse(output));
        }

        [Fact]
        public void Null_input_is_rejected()
        {
            Assert.Throws<ArgumentNullException>(() => MediaInfoTextParser.Parse(null));
        }

        private static string Lines(params string[] lines)
        {
            return string.Join("\n", lines);
        }
    }
}

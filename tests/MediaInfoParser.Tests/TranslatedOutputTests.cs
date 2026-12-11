using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace MediaInfoTools.Tests
{
    /// <summary>
    /// One file, reported by MediaInfo 26.05 in each of its languages (mediainfo --Language=file://xx.csv sample.mkv).
    /// The file was made with ffmpeg for these tests: audio tagged eng, pt-BR and es-419, subtitles tagged fre,
    /// nl-BE, zh-TW and swa.
    /// </summary>
    public class TranslatedOutputTests
    {
        public static IEnumerable<object[]> Languages => Directory
            .GetFiles(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Translated"), "*.txt")
            .Select(path => new object[] { Path.GetFileNameWithoutExtension(path) });

        [Fact]
        public void Every_language_MediaInfo_ships_is_covered()
        {
            Assert.Equal(38, Languages.Count());
        }

        [Theory]
        [MemberData(nameof(Languages))]
        public void Languages_are_named_as_Radarr_and_Sonarr_name_them_whatever_the_report_language(string language)
        {
            var file = Assert.Single(Parse(language));

            Assert.Equal(new[] { "English", "Portuguese (Brazil)", "Spanish (Latino)" }, file.AudioLanguages);
            Assert.Equal(new[] { "French", "Dutch", "Chinese", "Swahili" }, file.SubtitleLanguages);
        }

        [Theory]
        [MemberData(nameof(Languages))]
        public void Sections_titles_and_flags_are_read_in_every_language(string language)
        {
            var file = Assert.Single(Parse(language));

            Assert.Equal("sample.mkv", file.CompleteName);
            Assert.Equal(
                new[] { TrackKind.General, TrackKind.Video, TrackKind.Audio, TrackKind.Audio, TrackKind.Audio, TrackKind.Text, TrackKind.Text, TrackKind.Text, TrackKind.Text },
                file.Tracks.Select(track => track.Kind));
            Assert.Equal(new int?[] { 1, 2, 3 }, file.AudioTracks.Select(track => track.Number));
            Assert.Equal(new[] { "Main", null, "Commentary" }, file.AudioTracks.Select(track => track.Title));
            Assert.Equal(new[] { true, false, false }, file.AudioTracks.Select(track => track.IsDefault));
            Assert.Equal(new[] { true, false, false, false }, file.SubtitleTracks.Select(track => track.IsForced));
        }

        [Theory]
        [InlineData("en", new[] { "English", "Portuguese (BR)", "Spanish (Latin America)" }, new[] { "French", "Dutch (BE)", "Chinese (Taiwan)", "Swahili" })]
        [InlineData("fr", new[] { "Anglais", "Portugais (BR)", "Espagnol (Amérique latine)" }, new[] { "Français", "Néerlandais (BE)", "Chinois (Taiwan)", "Swahili" })]
        public void Raw_languages_are_as_the_report_writes_them(string language, string[] audio, string[] subtitles)
        {
            var file = Assert.Single(Parse(language));

            Assert.Equal(audio, file.RawAudioLanguages);
            Assert.Equal(subtitles, file.RawSubtitleLanguages);
        }

        [Fact]
        public void Japanese_labels_padded_with_full_width_spaces_are_trimmed()
        {
            var audio = Assert.Single(Parse("ja")).AudioTracks[0];

            Assert.All(audio.Fields, field => Assert.Equal(field.Name.Trim(), field.Name));
            Assert.Equal("Main", audio.Title);
        }

        [Fact]
        public void Sections_in_more_than_one_language_are_rejected()
        {
            var output = string.Join("\n", "Général", "", "Video", "ID                                       : 1");

            var error = Assert.Throws<FormatException>(() => MediaInfoTextParser.Parse(output));
            Assert.Contains("Line 3", error.Message, StringComparison.Ordinal);
        }

        private static IReadOnlyList<MediaFile> Parse(string language)
        {
            return MediaInfoTextParser.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Translated", language + ".txt")));
        }
    }
}

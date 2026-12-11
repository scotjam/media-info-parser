using System;
using System.Collections.Generic;
using System.Linq;

namespace MediaInfoTools
{
    /// <summary>Everything a report says about one file (MediaInfo) or one playlist (BDInfo).</summary>
    public sealed class MediaFile
    {
        /// <summary>Creates a file from its parsed tracks.</summary>
        /// <param name="completeName">The path MediaInfo was given, or the BDInfo playlist's name; null when the report lacks it.</param>
        /// <param name="tracks">The file's tracks, in report order.</param>
        public MediaFile(string completeName, IReadOnlyList<MediaTrack> tracks)
        {
            ArgumentNullException.ThrowIfNull(tracks);

            CompleteName = completeName;
            Tracks = tracks;
            AudioTracks = tracks.Where(track => track.Kind == TrackKind.Audio).ToArray();
            SubtitleTracks = tracks.Where(track => track.Kind == TrackKind.Text).ToArray();
            AudioLanguages = DistinctLanguages(AudioTracks, track => track.Languages);
            SubtitleLanguages = DistinctLanguages(SubtitleTracks, track => track.Languages);
            RawAudioLanguages = DistinctLanguages(AudioTracks, track => track.RawLanguages);
            RawSubtitleLanguages = DistinctLanguages(SubtitleTracks, track => track.RawLanguages);
        }

        /// <summary>
        /// The path MediaInfo was given ("Complete name") or the BDInfo playlist ("00800.MPLS"),
        /// or null when the report lacks it.
        /// </summary>
        public string CompleteName { get; }

        /// <summary>All tracks, in report order, including MediaInfo's General section.</summary>
        public IReadOnlyList<MediaTrack> Tracks { get; }

        /// <summary>The audio tracks, in report order.</summary>
        public IReadOnlyList<MediaTrack> AudioTracks { get; }

        /// <summary>The subtitle tracks (MediaInfo "Text" streams, BDInfo subtitles and text), in report order.</summary>
        public IReadOnlyList<MediaTrack> SubtitleTracks { get; }

        /// <summary>
        /// Each language on any audio track as Radarr and Sonarr name it, listed once, in order of first
        /// appearance. See <see cref="MediaTrack.Languages"/>.
        /// </summary>
        public IReadOnlyList<string> AudioLanguages { get; }

        /// <summary>
        /// Each language on any subtitle track as Radarr and Sonarr name it, listed once, in order of first
        /// appearance. See <see cref="MediaTrack.Languages"/>.
        /// </summary>
        public IReadOnlyList<string> SubtitleLanguages { get; }

        /// <summary>Each language on any audio track exactly as the report names it, listed once, in order of first appearance.</summary>
        public IReadOnlyList<string> RawAudioLanguages { get; }

        /// <summary>Each language on any subtitle track exactly as the report names it, listed once, in order of first appearance.</summary>
        public IReadOnlyList<string> RawSubtitleLanguages { get; }

        private static string[] DistinctLanguages(IEnumerable<MediaTrack> tracks, Func<MediaTrack, IReadOnlyList<string>> languages)
        {
            return tracks.SelectMany(languages).Distinct(StringComparer.Ordinal).ToArray();
        }
    }
}

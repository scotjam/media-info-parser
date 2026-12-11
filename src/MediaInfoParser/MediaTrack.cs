using System;
using System.Collections.Generic;
using System.Linq;

namespace MediaInfoTools
{
    /// <summary>One stream of a file: a section of MediaInfo output, or a row of a BDInfo report.</summary>
    public sealed class MediaTrack
    {
        /// <summary>Creates a track.</summary>
        /// <param name="kind">The stream kind.</param>
        /// <param name="number">The stream's position among streams of its kind, or null when it is the only one.</param>
        /// <param name="fields">The stream's fields, in report order.</param>
        /// <param name="rawLanguages">The stream's languages exactly as the report names them.</param>
        /// <param name="languages">The same languages as Radarr and Sonarr name them.</param>
        /// <param name="title">The stream's title, or null.</param>
        /// <param name="isDefault">Whether the stream is flagged as default.</param>
        /// <param name="isForced">Whether the stream is flagged as forced.</param>
        public MediaTrack(TrackKind kind,
                          int? number,
                          IReadOnlyList<MediaField> fields,
                          IReadOnlyList<string> rawLanguages,
                          IReadOnlyList<string> languages,
                          string title,
                          bool isDefault,
                          bool isForced)
        {
            ArgumentNullException.ThrowIfNull(fields);
            ArgumentNullException.ThrowIfNull(rawLanguages);
            ArgumentNullException.ThrowIfNull(languages);

            Kind = kind;
            Number = number;
            Fields = fields;
            RawLanguages = rawLanguages;
            Languages = languages;
            Title = title;
            IsDefault = isDefault;
            IsForced = isForced;
        }

        /// <summary>The stream kind.</summary>
        public TrackKind Kind { get; }

        /// <summary>
        /// The position among streams of the same kind, taken from a header such as "Text #3".
        /// MediaInfo leaves the number out when a file has only one stream of that kind, so this is null then.
        /// </summary>
        public int? Number { get; }

        /// <summary>All fields of the stream, in report order, with labels as the report prints them.</summary>
        public IReadOnlyList<MediaField> Fields { get; }

        /// <summary>
        /// The stream's languages as Radarr and Sonarr name them, for example "English", "Portuguese (Brazil)"
        /// or "Spanish (Latino)", whatever language the report is written in. A language neither app knows
        /// is given in English as MediaInfo or BDInfo names it ("Swahili"). Usually one entry; a stream tagged
        /// with several languages has one entry per language; an untagged stream has none.
        /// </summary>
        public IReadOnlyList<string> Languages { get; }

        /// <summary>
        /// The stream's languages exactly as the report names them, for example "Portuguese (BR)",
        /// or "Portugais (BR)" in a report MediaInfo wrote in French.
        /// </summary>
        public IReadOnlyList<string> RawLanguages { get; }

        /// <summary>The stream's title, or null when it has none.</summary>
        public string Title { get; }

        /// <summary>True when the stream is flagged as default; false when not flagged or not stated.</summary>
        public bool IsDefault { get; }

        /// <summary>True when the stream is flagged as forced; false when not flagged or not stated.</summary>
        public bool IsForced { get; }

        /// <summary>Returns the value of the first field with this exact label, or null when there is none.</summary>
        /// <param name="name">The label as the report prints it, for example "Codec ID".</param>
        public string GetValue(string name)
        {
            return Fields.FirstOrDefault(field => field.Name == name)?.Value;
        }
    }
}

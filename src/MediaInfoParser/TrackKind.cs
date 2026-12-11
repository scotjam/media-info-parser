namespace MediaInfoTools
{
    /// <summary>
    /// The kind of stream a section describes. These are the stream kinds MediaInfo defines;
    /// each section of its text output starts with one of their names.
    /// </summary>
    public enum TrackKind
    {
        /// <summary>The container as a whole (the "General" section).</summary>
        General,

        /// <summary>A video stream.</summary>
        Video,

        /// <summary>An audio stream.</summary>
        Audio,

        /// <summary>A subtitle or caption stream (MediaInfo calls these "Text").</summary>
        Text,

        /// <summary>Anything else, such as time codes.</summary>
        Other,

        /// <summary>A still image, such as cover art.</summary>
        Image,

        /// <summary>Chapters or menus.</summary>
        Menu,
    }
}

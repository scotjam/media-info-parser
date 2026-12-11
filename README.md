# MediaInfoParser

A small C# library that reads which audio and subtitle languages a release has from its MediaInfo or BDInfo report, and names them the way Radarr and Sonarr do.

Trackers often show a release's MediaInfo or BDInfo report. That report says exactly which languages are in the file, while the release name often doesn't ("MULTi", or nothing at all). With this library, an indexer manager such as Prowlarr can turn the report into the `language` and `subs` attributes that Radarr and Sonarr already read, so they can make better download decisions.

## Language and requirements

- C# for .NET 8 or later.
- No dependencies.
- Everything in the repository is C#: the library, its tests, and the tool that builds the translation table and test fixtures. The other files are data (the translation table, test reports) and documentation.
- No regular expressions anywhere: not in the library, the tests or the tool. The parsers follow the exact layout MediaInfo and BDInfo write, using:
  - **MediaInfo:** each line is split at the first separator (" : " in most languages). Section headers are matched against MediaInfo's own section names in every language, using a dictionary lookup.
  - **BDInfo:** stream tables are cut at the fixed column widths BDInfo pads to, and the bitrate is found by its " kbps" ending. Quick-summary lines are split at " / ".
  - **Language names:** looked up in tables built from MediaInfo's language files and Radarr's and Sonarr's language lists.
  - **Plain .NET string methods** for the rest: `IndexOf`, `Split`, `StartsWith`, `EndsWith`, `Trim` and range slicing, plus `int.TryParse` for section numbers.
  - **Errors:** the format is checked line by line, so input that doesn't fit throws an error with the line number instead of being skipped.
- Code style follows Prowlarr's `.editorconfig` and StyleCop settings, and the build fails on any warning.

Size as of 11 December 2026, counting lines that aren't blank or comments:

| Part | Lines |
| --- | --- |
| Library (`src`, 8 C# files) | 659 |
| Tests (`tests`, 4 C# files) | 395 |
| Translation table and fixture builder (`tools`, 4 C# files) | 415 |

The two parsers make up most of the library: `MediaInfoTextParser` has 172 lines and `BdInfoParser` 191. The translation data MediaInfo's language files provide is kept in a data file, not in code.

## Input

A report as text, one of:

| Input | Parser | Example |
| --- | --- | --- |
| MediaInfo's default text output, for one or several files | `MediaInfoTextParser.Parse` | `mediainfo movie.mkv` |
| The same, translated into any of the 38 languages MediaInfo ships | `MediaInfoTextParser.Parse` | `mediainfo --Language=file://fr.csv movie.mkv` |
| A full BDInfo report, with one or more playlists | `BdInfoParser.Parse` | The "Scan Bitrates" report, including the `[code]` forums paste |
| One or more BDInfo quick summaries | `BdInfoParser.Parse` | `Audio: English / DTS-HD Master Audio / ...` |

Anything else throws `FormatException` with the line number, instead of silently returning "no languages". That includes MediaInfo's JSON, XML and HTML output, `--Details`, custom `--Inform` templates, and reports that mix languages.

## Output

A list of `MediaFile`, one per file in a MediaInfo report or one per playlist in a BDInfo report:

| Property | Contents |
| --- | --- |
| `CompleteName` | The file name, or the playlist ("00800.MPLS") |
| `AudioLanguages`, `SubtitleLanguages` | Each language once, named as Radarr and Sonarr name them |
| `RawAudioLanguages`, `RawSubtitleLanguages` | The same, worded exactly as the report wrote them |
| `Tracks`, `AudioTracks`, `SubtitleTracks` | Every section or stream, in report order |

Each `MediaTrack` has its `Kind` (General, Video, Audio, Text, Other, Image, Menu), `Number`, `Languages` and `RawLanguages`, `Title`, `IsDefault`, `IsForced`, and every field of its section as name and value pairs (`GetValue("Codec")`). BDInfo streams that a playlist hides have the field `Hidden: Yes`.

```csharp
using MediaInfoTools;

foreach (var file in MediaInfoTextParser.Parse(mediaInfoOutput))
{
    Console.WriteLine(file.CompleteName);
    Console.WriteLine("Audio:     " + string.Join(", ", file.AudioLanguages));    // English, Portuguese (Brazil)
    Console.WriteLine("Subtitles: " + string.Join(", ", file.SubtitleLanguages)); // French, Spanish (Latino)
}

foreach (var playlist in BdInfoParser.Parse(bdInfoReport))
{
    Console.WriteLine(playlist.CompleteName + ": " + string.Join(", ", playlist.AudioLanguages));
}
```

### How languages are named

The parser works out the language code behind each name (MediaInfo writes `pt-BR` as "Portuguese (BR)", or "Portugais (BR)" in a French report), then gives the name Radarr and Sonarr use:

| Report says | `Languages` | `RawLanguages` |
| --- | --- | --- |
| Portuguese (BR) | Portuguese (Brazil) | Portuguese (BR) |
| Portugais (BR), in a French report | Portuguese (Brazil) | Portugais (BR) |
| Spanish (Latin America), Spanish (MX) | Spanish (Latino) | as written |
| Dutch (BE) | Dutch, for now (see below) | Dutch (BE) |
| Chinese (Taiwan), Cantonese | Chinese | as written |
| Norwegian Bokmål (BDInfo) | Norwegian | Norwegian Bokmål |
| Swahili, which neither app has | Swahili | Swahili |

## How it has been tested

- **129 unit tests** (`dotnet test`) cover:
  - **MediaInfo:** reports in all 38 of MediaInfo 26.05's languages, multi-file output, a file with 43 subtitles and a chapter menu, and many edge cases of the format.
  - **BDInfo:** full reports and quick summaries, including hidden streams and language names wide enough to run into the next column.
  - **Errors:** input that isn't a valid report.
- **Fixtures:**
  - All MediaInfo fixtures are reports of small test files made with ffmpeg; none comes from a real release.
  - The BDInfo fixtures are built with BDInfo's own format strings for a made-up disc.
  - Both are written by the tool in `tools` (see Building).
- **Against Prowlarr, Radarr and Sonarr** (December 2026, `develop` branches, checked offline with no running apps):
  1. Every fixture was parsed, and its languages were put into Prowlarr's `ReleaseInfo.Languages` and `Subs`.
  2. Prowlarr's own code wrote them as a Torznab feed and a Newznab feed.
  3. Radarr's and Sonarr's own feed parsers read both feeds back.
  - **Result:** every parsed report arrived in both apps with exactly the languages sent. That covers all 38 report languages and BDInfo. Separately, each of the 61 language names the parser can give was sent on its own; the only ones lost are those listed below.

## Languages not yet covered

**Dropped by Radarr or Sonarr.** The parser names these correctly, but the app has no such language and ignores the name:

| App | Languages it drops |
| --- | --- |
| Radarr | Azerbaijani, Malay, Uzbek |
| Sonarr | Afrikaans, Albanian, Bengali, Kannada, Marathi, Mongolian, Tagalog, Telugu |
| Both | Any language neither app has, such as Swahili or Welsh. These keep their English name from the report, or their code ("qaa") if the report has no name for it. |

**Merged into a broader language.** The apps have no separate language for these:
- English, French, German and other regional variants become the base language.
- Every Chinese variety becomes Chinese.
- Portuguese from Portugal becomes Portuguese, and Spanish from Spain becomes Spanish.

**Flemish.** Dutch (BE) is given as "Dutch" as a temporary measure. Both apps have a Flemish language, but Radarr can't map the name "Flemish" when an indexer sends it, because its ISO language table has no entry for Flemish, so it drops the language. Both apps map "Dutch". This will change once Radarr and Sonarr handle Flemish the same way. `RawLanguages` still shows "Dutch (BE)".

**Subtitles.** Radarr ignores the `subs` attribute. Sonarr only uses it for Usenet indexers, where it sets a "Subtitles" flag.

**Report languages.** Only the 38 languages in MediaInfo's language files are supported. A translation added later needs the translation table to be rebuilt (see Building).

## Building

```
dotnet build
dotnet test
```

The tool in `tools/MediaInfoParser.Tools` rebuilds the generated files. Run it from anywhere in the repository:

```
dotnet run --project tools/MediaInfoParser.Tools -- translations <folder>
dotnet run --project tools/MediaInfoParser.Tools -- mediainfo-fixtures [<folder>]
dotnet run --project tools/MediaInfoParser.Tools -- bdinfo-fixtures
```

- `translations` rebuilds `src/MediaInfoParser/Resources/MediaInfoTranslations.tsv`. `<folder>` is `Source/Resource/Plugin/Language` from the MediaInfo repository.
- `mediainfo-fixtures` makes small test files with ffmpeg and writes their mediainfo reports, so ffmpeg and mediainfo must be on PATH. Given the same language files folder, it also writes the `Translated` reports.
- `bdinfo-fixtures` writes the BDInfo reports.

## Licence

MIT, see `LICENSE`. The MediaInfo words and output included are under MediaInfo's BSD 2-Clause licence, see `THIRD-PARTY-NOTICES.txt`.

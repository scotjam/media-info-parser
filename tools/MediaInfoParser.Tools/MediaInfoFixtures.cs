using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace MediaInfoTools.Tools
{
    /// <summary>
    /// Writes the MediaInfo fixtures from small test files made with ffmpeg and read with mediainfo, so that no
    /// fixture comes from a real release. The test files are made in a temporary folder and not kept.
    /// </summary>
    public static class MediaInfoFixtures
    {
        private static readonly string[] _bitExact = { "-fflags", "+bitexact", "-flags", "+bitexact", "-map_metadata", "-1" };

        // 43 subtitles: three English (one forced and default), the rest one per language, two each for French,
        // Portuguese and Spanish told apart by their titles
        private static readonly (string Code, string Title)[] _subtitles =
            new[] { ("eng", "English (Forced)"), ("eng", null), ("eng", "English (SDH)") }
            .Concat(Untitled("ara", "bul", "chi", "chi", "chi", "cze", "dan", "dut", "est", "fin"))
            .Concat(new[] { ("fre", "French (Canada)"), ("fre", "French (France)") })
            .Concat(Untitled("ger", "gre", "heb", "hin", "hun", "ind", "ita", "jpn", "kor", "lav", "lit", "may", "nor", "pol", "por"))
            .Concat(new[] { ("por", "Portuguese (Brazil)") })
            .Concat(Untitled("rus", "slo", "slv"))
            .Concat(new[] { ("spa", "Spanish (Latin America)"), ("spa", "Spanish (Spain)") })
            .Concat(Untitled("swe", "tam", "tel", "tha", "tur", "ukr", "vie"))
            .ToArray();

        public static void Write(string fixtures, string languageFolder)
        {
            var folder = Directory.CreateTempSubdirectory("mediainfo-fixtures-").FullName;

            try
            {
                File.WriteAllText(Path.Combine(folder, "s.srt"), "1\n00:00:00,000 --> 00:00:01,000\nHello\n");

                WriteFixture(fixtures, "one-audio-one-subtitle.txt", OneAudioOneSubtitle(folder));
                WriteFixture(fixtures, "many-subtitles-with-menu.txt", ManySubtitlesWithMenu(folder));

                if (languageFolder != null)
                {
                    Translated(folder, fixtures, languageFolder);
                }
            }
            finally
            {
                Directory.Delete(folder, true);
            }

            Console.WriteLine("written to " + fixtures);
        }

        private static IEnumerable<(string Code, string Title)> Untitled(params string[] codes)
        {
            return codes.Select(code => (code, (string)null));
        }

        private static string OneAudioOneSubtitle(string folder)
        {
            Run(folder, "ffmpeg", new[]
                {
                    "-f", "lavfi", "-i", "testsrc=d=2:s=320x240:r=24", "-f", "lavfi", "-i", "sine=d=2", "-i", "s.srt",
                    "-map", "0", "-map", "1", "-map", "2", "-c:v", "libx264", "-preset", "ultrafast", "-c:a", "aac", "-c:s", "srt",
                    "-metadata:s:a:0", "language=eng", "-metadata:s:s:0", "language=eng", "-disposition:a:0", "default",
                    "-disposition:s:0", "0"
                }.Concat(_bitExact).Append("one.mkv"));
            var report = MediaInfo(folder, "one.mkv");

            // As if the file had been read from a network share
            const string Name = " : one.mkv\n";
            var index = report.IndexOf(Name, StringComparison.Ordinal);
            return report[..index] + @" : \\server\share\Movies\Example Movie (2000)\Example.Movie.2000.720p.WEB-DL.mkv" + "\n" + report[(index + Name.Length)..];
        }

        private static string ManySubtitlesWithMenu(string folder)
        {
            File.WriteAllText(
                Path.Combine(folder, "chapters.txt"),
                ";FFMETADATA1\n[CHAPTER]\nTIMEBASE=1/1000\nSTART=0\nEND=36384\ntitle=Chapter 01\n[CHAPTER]\nTIMEBASE=1/1000\nSTART=36384\nEND=40000\ntitle=Chapter 02\n");

            var args = new List<string>
            {
                "-f", "lavfi", "-i", "testsrc=d=40:s=64x64:r=1", "-f", "lavfi", "-i", "sine=d=40", "-i", "s.srt", "-i", "chapters.txt",
                "-map", "0", "-map", "1"
            };

            for (var index = 0; index < _subtitles.Length; index++)
            {
                args.AddRange(new[] { "-map", "2", $"-metadata:s:s:{index}", "language=" + _subtitles[index].Code, $"-disposition:s:{index}", "0" });

                if (_subtitles[index].Title != null)
                {
                    args.AddRange(new[] { $"-metadata:s:s:{index}", "title=" + _subtitles[index].Title });
                }
            }

            args.AddRange(new[]
            {
                "-disposition:s:0", "default+forced", "-metadata:s:v:0", "language=eng", "-metadata:s:a:0", "language=eng",
                "-map_chapters", "3", "-c:v", "libx264", "-preset", "ultrafast", "-c:a", "aac", "-c:s", "srt",

                // Only the global metadata is dropped here, so the chapters keep their titles
                "-fflags", "+bitexact", "-flags", "+bitexact", "-map_metadata:g", "-1", "many.mkv"
            });

            Run(folder, "ffmpeg", args);
            return MediaInfo(folder, "--Inform_Version=1", "many.mkv");
        }

        // One file in every language MediaInfo can write its report in
        private static void Translated(string folder, string fixtures, string languageFolder)
        {
            var args = new List<string>
            {
                "-f", "lavfi", "-i", "testsrc=d=2:s=320x240:r=24", "-f", "lavfi", "-i", "sine=d=2", "-f", "lavfi", "-i", "sine=d=2",
                "-f", "lavfi", "-i", "sine=d=2"
            };

            for (var index = 0; index < 4; index++)
            {
                args.AddRange(new[] { "-i", "s.srt" });
            }

            for (var index = 0; index < 8; index++)
            {
                args.AddRange(new[] { "-map", index.ToString(System.Globalization.CultureInfo.InvariantCulture) });
            }

            args.AddRange(new[]
            {
                "-c:v", "libx264", "-preset", "ultrafast", "-c:a", "aac", "-c:s", "srt",
                "-metadata:s:a:0", "language=eng", "-metadata:s:a:0", "title=Main", "-metadata:s:a:1", "language=pt-BR",
                "-metadata:s:a:2", "language=es-419", "-metadata:s:a:2", "title=Commentary",
                "-metadata:s:s:0", "language=fre", "-metadata:s:s:1", "language=nl-BE", "-metadata:s:s:2", "language=zh-TW",
                "-metadata:s:s:3", "language=swa", "-disposition:a:0", "default", "-disposition:s:0", "forced"
            });
            args.AddRange(_bitExact);
            args.Add("sample.mkv");
            Run(folder, "ffmpeg", args);

            Directory.CreateDirectory(Path.Combine(fixtures, "Translated"));

            foreach (var csv in Directory.GetFiles(languageFolder, "*.csv").Order(StringComparer.Ordinal))
            {
                // Language.csv is the template every translation fills in
                if (Path.GetFileName(csv) != "Language.csv")
                {
                    var report = MediaInfo(folder, "--Language=file://" + Path.GetFullPath(csv), "sample.mkv");
                    WriteFixture(fixtures, Path.Combine("Translated", Path.GetFileNameWithoutExtension(csv) + ".txt"), report);
                }
            }
        }

        private static string MediaInfo(string folder, params string[] args)
        {
            return Run(folder, "mediainfo", args).Replace("\r\n", "\n", StringComparison.Ordinal);
        }

        private static string Run(string folder, string program, IEnumerable<string> args)
        {
            var start = new ProcessStartInfo(program)
            {
                WorkingDirectory = folder,
                RedirectStandardOutput = true,
                StandardOutputEncoding = Encoding.UTF8,
                UseShellExecute = false
            };

            foreach (var arg in program == "ffmpeg" ? new[] { "-v", "error", "-y" }.Concat(args) : args)
            {
                start.ArgumentList.Add(arg);
            }

            using var process = Process.Start(start);
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"{program} failed with exit code {process.ExitCode}");
            }

            return output;
        }

        private static void WriteFixture(string fixtures, string name, string text)
        {
            File.WriteAllText(Path.Combine(fixtures, name), text, new UTF8Encoding(false));
        }
    }
}

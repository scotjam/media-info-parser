using System;
using System.IO;

namespace MediaInfoTools.Tools
{
    /// <summary>
    /// Builds the files this repository generates rather than writes by hand:
    /// <list type="bullet">
    /// <item><c>translations &lt;folder&gt;</c>: src/MediaInfoParser/Resources/MediaInfoTranslations.tsv, from the folder
    /// holding MediaInfo's language files (Source/Resource/Plugin/Language in the MediaInfo repository).</item>
    /// <item><c>mediainfo-fixtures [folder]</c>: the MediaInfo test fixtures, from test files made with ffmpeg and read
    /// with mediainfo (both needed on PATH). With the language files folder, the Translated fixtures too.</item>
    /// <item><c>bdinfo-fixtures</c>: the BDInfo test fixtures, built with BDInfo's own format strings.</item>
    /// </list>
    /// Run from anywhere inside the repository: <c>dotnet run --project tools/MediaInfoParser.Tools -- bdinfo-fixtures</c>.
    /// </summary>
    public static class Program
    {
        public static int Main(string[] args)
        {
            var root = FindRepositoryRoot();

            switch (args.Length > 0 ? args[0] : null)
            {
                case "translations" when args.Length == 2:
                    TranslationTable.Write(args[1], Path.Combine(root, "src", "MediaInfoParser", "Resources", "MediaInfoTranslations.tsv"));
                    return 0;
                case "mediainfo-fixtures" when args.Length <= 2:
                    MediaInfoFixtures.Write(Fixtures(root), args.Length == 2 ? args[1] : null);
                    return 0;
                case "bdinfo-fixtures" when args.Length == 1:
                    BdInfoFixtures.Write(Path.Combine(Fixtures(root), "BdInfo"));
                    return 0;
                default:
                    Console.Error.WriteLine("Usage: translations <language files folder> | mediainfo-fixtures [language files folder] | bdinfo-fixtures");
                    return 1;
            }
        }

        private static string Fixtures(string root)
        {
            return Path.Combine(root, "tests", "MediaInfoParser.Tests", "Fixtures");
        }

        private static string FindRepositoryRoot()
        {
            for (var folder = new DirectoryInfo(Directory.GetCurrentDirectory()); folder != null; folder = folder.Parent)
            {
                if (File.Exists(Path.Combine(folder.FullName, "MediaInfoParser.sln")))
                {
                    return folder.FullName;
                }
            }

            throw new InvalidOperationException("Run this from inside the repository: MediaInfoParser.sln was not found above " + Directory.GetCurrentDirectory());
        }
    }
}

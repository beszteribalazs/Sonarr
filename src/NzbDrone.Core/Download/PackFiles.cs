using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Download
{
    public class PackFile
    {
        public int SeasonNumber { get; set; }

        // Empty when only the season is known, for example from the season folder
        public int[] EpisodeNumbers { get; set; } = [];
    }

    public static class PackFiles
    {
        // Returns the season and episodes of a file in a pack from its name, or only the season from its season folder, null when unknown
        public static PackFile Parse(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }

            var segments = relativePath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (segments.Length == 0)
            {
                return null;
            }

            var fileInfo = Parser.Parser.ParseTitle(segments.Last());

            if (fileInfo is { IsMultiSeason: false, IsDaily: false, SeasonNumbers.Count: 1 } &&
                !(fileInfo.IsAbsoluteNumbering && fileInfo.EpisodeNumbers.Length == 0))
            {
                return new PackFile
                {
                    SeasonNumber = fileInfo.SeasonNumbers[0],
                    EpisodeNumbers = fileInfo.EpisodeNumbers ?? []
                };
            }

            // Innermost folder first, the pack's own folder covers several seasons and returns no season
            for (var i = segments.Length - 2; i >= 0; i--)
            {
                var season = Parser.Parser.ParseSeasonFolder(segments[i]);

                if (season.HasValue)
                {
                    return new PackFile { SeasonNumber = season.Value };
                }
            }

            return null;
        }

        // Whether the file belongs to one of the episodes, by TVDB or by scene numbering. A file with only a known season is kept if any episode of that season is wanted
        public static bool IsWanted(PackFile file, IReadOnlyCollection<Episode> episodes)
        {
            if (file.EpisodeNumbers.Length == 0)
            {
                return episodes.Any(e => e.SeasonNumber == file.SeasonNumber || e.SceneSeasonNumber == file.SeasonNumber);
            }

            return episodes.Any(e =>
                (e.SeasonNumber == file.SeasonNumber && file.EpisodeNumbers.Contains(e.EpisodeNumber)) ||
                (e.SceneSeasonNumber == file.SeasonNumber && e.SceneEpisodeNumber.HasValue && file.EpisodeNumbers.Contains(e.SceneEpisodeNumber.Value)));
        }

        public static string FormatEpisodes(IEnumerable<Episode> episodes)
        {
            return string.Join(", ", episodes.Select(e => $"S{e.SeasonNumber:00}E{e.EpisodeNumber:00}"));
        }
    }
}

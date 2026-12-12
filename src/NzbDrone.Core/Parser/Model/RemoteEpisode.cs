using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Download.Clients;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Parser.Model
{
    public class RemoteEpisode
    {
        public ReleaseInfo Release { get; set; }
        public ParsedEpisodeInfo ParsedEpisodeInfo { get; set; }
        public SceneMapping SceneMapping { get; set; }
        public int? MappedSeasonNumber { get; set; }
        public Series Series { get; set; }
        public List<Series> AmbiguousSeries { get; set; } = new List<Series>();
        public List<Episode> Episodes { get; set; }

        // Ids of the episodes of a pack to download, empty when the whole release is downloaded
        public List<int> SelectedEpisodeIds { get; set; }

        // Only some episodes of the release are downloaded, so the download client has to skip the other files
        public bool RequiresFileSelection { get; set; }

        // Estimated size of the selected episodes, null when the whole release is downloaded
        public long? SelectedSize { get; set; }
        public bool EpisodeRequested { get; set; }
        public bool DownloadAllowed { get; set; }
        public TorrentSeedConfiguration SeedConfiguration { get; set; }
        public List<CustomFormat> CustomFormats { get; set; }
        public int CustomFormatScore { get; set; }
        public SeriesMatchType SeriesMatchType { get; set; }
        public List<Language> Languages { get; set; }
        public ReleaseSourceType ReleaseSource { get; set; }

        public RemoteEpisode()
        {
            Episodes = new List<Episode>();
            SelectedEpisodeIds = new List<int>();
            CustomFormats = new List<CustomFormat>();
            Languages = new List<Language>();
        }

        public bool HasSelectedEpisodes => SelectedEpisodeIds is { Count: > 0 };

        public long DownloadSize => SelectedSize ?? Release.Size;

        public bool IsRecentEpisode()
        {
            return Episodes.Any(e => e.AirDateUtc >= DateTime.UtcNow.Date.AddDays(-14));
        }

        public override string ToString()
        {
            return Release.Title;
        }
    }

    public enum ReleaseSourceType
    {
        Unknown = 0,
        Rss = 1,
        Search = 2,
        UserInvokedSearch = 3,
        InteractiveSearch = 4,
        ReleasePush = 5
    }
}

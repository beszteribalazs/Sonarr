using System;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.DecisionEngine
{
    public interface IPackEpisodeSelectionService
    {
        void SelectWantedEpisodes(RemoteEpisode remoteEpisode, SearchCriteriaBase searchCriteria);
    }

    public class PackEpisodeSelectionService : IPackEpisodeSelectionService
    {
        private readonly Logger _logger;

        public PackEpisodeSelectionService(Logger logger)
        {
            _logger = logger;
        }

        public void SelectWantedEpisodes(RemoteEpisode remoteEpisode, SearchCriteriaBase searchCriteria)
        {
            // Season packs and multi-season packs
            if (remoteEpisode.ParsedEpisodeInfo is not { FullSeason: true } ||
                remoteEpisode.Series == null ||
                remoteEpisode.Episodes.Empty())
            {
                return;
            }

            if (remoteEpisode.Release?.DownloadProtocol != DownloadProtocol.Torrent)
            {
                _logger.Debug("Pack {0} is not a torrent, unable to download only some of its episodes", remoteEpisode.Release?.Title);
                return;
            }

            var packEpisodes = remoteEpisode.Episodes;

            // A pack of a season that is still airing is probably incomplete, it is handled as a whole pack
            if (packEpisodes.Any(e => e.AirDateUtc.HasValue && e.AirDateUtc.Value > DateTime.UtcNow.AddHours(24)))
            {
                _logger.Debug("Pack {0} contains episodes that haven't aired yet, not selecting episodes", remoteEpisode.Release.Title);
                return;
            }

            var wantedEpisodeIds = packEpisodes.Where(IsMissing).Select(e => e.Id).ToHashSet();

            if (searchCriteria != null)
            {
                // The searched episodes are selected even if they are not missing, so they can still be upgraded from the pack
                wantedEpisodeIds.UnionWith(searchCriteria.Episodes.Select(e => e.Id));
            }

            var selectedEpisodes = packEpisodes.Where(e => wantedEpisodeIds.Contains(e.Id)).ToList();

            if (selectedEpisodes.Empty())
            {
                _logger.Debug("Pack {0} has no wanted episodes", remoteEpisode.Release.Title);
                return;
            }

            remoteEpisode.SelectedEpisodeIds = selectedEpisodes.Select(e => e.Id).ToList();
            remoteEpisode.Episodes = selectedEpisodes;

            if (selectedEpisodes.Count < packEpisodes.Count)
            {
                remoteEpisode.RequiresFileSelection = true;

                if (remoteEpisode.Release.Size > 0)
                {
                    remoteEpisode.SelectedSize = remoteEpisode.Release.Size * selectedEpisodes.Count / packEpisodes.Count;
                }
            }

            _logger.Debug("Selected episode(s) {0} of pack {1}", PackFiles.FormatEpisodes(selectedEpisodes), remoteEpisode.Release.Title);
        }

        private static bool IsMissing(Episode episode)
        {
            return episode.Monitored && !episode.HasFile && (!episode.AirDateUtc.HasValue || episode.AirDateUtc.Value <= DateTime.UtcNow);
        }
    }
}

using NLog;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class MultiSeasonSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public MultiSeasonSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public virtual DownloadSpecDecision IsSatisfiedBy(RemoteEpisode subject, ReleaseDecisionInformation information)
        {
            if (!subject.ParsedEpisodeInfo.IsMultiSeason)
            {
                return DownloadSpecDecision.Accept();
            }

            if (subject.HasSelectedEpisodes)
            {
                _logger.Debug("Multi-season release {0} accepted, only episode(s) {1} will be downloaded", subject.Release.Title, PackFiles.FormatEpisodes(subject.Episodes));
                return DownloadSpecDecision.Accept();
            }

            _logger.Debug("Multi-season release {0} rejected. It is not a torrent or none of its episodes are wanted", subject.Release.Title);
            return DownloadSpecDecision.Reject(DownloadRejectionReason.MultiSeason, "Multi-season release with no wanted episodes, or not a torrent");
        }
    }
}

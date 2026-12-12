using System;
using System.Collections.Generic;
using System.Linq;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.IndexerSearch;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.IndexerSearchTests
{
    [TestFixture]
    public class EpisodeSearchServiceFixture : CoreTest<EpisodeSearchService>
    {
        private List<Episode> _episodes;

        [SetUp]
        public void Setup()
        {
            _episodes =
            [
                new Episode { Id = 601, SeriesId = 1, SeasonNumber = 6, EpisodeNumber = 1, Monitored = true, AirDateUtc = DateTime.UtcNow.AddYears(-10) },
                new Episode { Id = 602, SeriesId = 1, SeasonNumber = 6, EpisodeNumber = 2, Monitored = true, AirDateUtc = DateTime.UtcNow.AddYears(-10) },
                new Episode { Id = 701, SeriesId = 1, SeasonNumber = 7, EpisodeNumber = 1, Monitored = true, AirDateUtc = DateTime.UtcNow.AddYears(-9) },
                new Episode { Id = 702, SeriesId = 1, SeasonNumber = 7, EpisodeNumber = 2, Monitored = true, AirDateUtc = DateTime.UtcNow.AddYears(-9) }
            ];

            Mocker.GetMock<IEpisodeService>()
                  .Setup(s => s.GetEpisodeBySeries(1))
                  .Returns(_episodes);

            Mocker.GetMock<IQueueService>()
                  .Setup(s => s.GetQueue())
                  .Returns(new List<Queue.Queue>());

            Mocker.GetMock<ISearchForReleases>()
                  .Setup(s => s.SeasonSearch(1, It.IsAny<int>(), It.IsAny<List<Episode>>(), It.IsAny<bool>(), It.IsAny<bool>(), false))
                  .ReturnsAsync(new List<DownloadDecision>());
        }

        private void GivenGrabbed(params int[] episodeIds)
        {
            var decision = new DownloadDecision(new RemoteEpisode { Episodes = _episodes.Where(e => episodeIds.Contains(e.Id)).ToList() });

            Mocker.GetMock<IProcessDownloadDecisions>()
                  .SetupSequence(s => s.ProcessDecisions(It.IsAny<List<DownloadDecision>>()))
                  .ReturnsAsync(new ProcessedDecisions([decision], [], []))
                  .ReturnsAsync(new ProcessedDecisions([], [], []));
        }

        [Test]
        public void should_not_search_season_whose_episodes_were_grabbed_with_an_earlier_pack()
        {
            GivenGrabbed(601, 602, 701, 702);

            Subject.Execute(new MissingEpisodeSearchCommand(1) { Monitored = true });

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.SeasonSearch(1, It.IsAny<int>(), It.IsAny<List<Episode>>(), It.IsAny<bool>(), It.IsAny<bool>(), false), Times.Once());
        }

        [Test]
        public void should_search_only_episodes_not_grabbed_with_an_earlier_pack()
        {
            GivenGrabbed(601, 602, 701);

            Subject.Execute(new MissingEpisodeSearchCommand(1) { Monitored = true });

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.SeasonSearch(1, It.IsAny<int>(), It.IsAny<List<Episode>>(), It.IsAny<bool>(), It.IsAny<bool>(), false), Times.Once());

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.EpisodeSearch(It.Is<Episode>(e => e.Id == 702), It.IsAny<bool>(), false), Times.Once());
        }

        [Test]
        public void should_not_search_episode_that_was_grabbed_with_an_earlier_pack()
        {
            GivenGrabbed(601, 701);

            Subject.Execute(new EpisodeSearchCommand([601, 701, 702]));

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.EpisodeSearch(601, It.IsAny<bool>(), false), Times.Once());

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.EpisodeSearch(701, It.IsAny<bool>(), false), Times.Never());

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.EpisodeSearch(702, It.IsAny<bool>(), false), Times.Once());
        }

        [Test]
        public void should_search_every_season_when_nothing_was_grabbed()
        {
            Mocker.GetMock<IProcessDownloadDecisions>()
                  .Setup(s => s.ProcessDecisions(It.IsAny<List<DownloadDecision>>()))
                  .ReturnsAsync(new ProcessedDecisions([], [], []));

            Subject.Execute(new MissingEpisodeSearchCommand(1) { Monitored = true });

            Mocker.GetMock<ISearchForReleases>()
                  .Verify(v => v.SeasonSearch(1, It.IsAny<int>(), It.IsAny<List<Episode>>(), It.IsAny<bool>(), It.IsAny<bool>(), false), Times.Exactly(2));
        }
    }
}

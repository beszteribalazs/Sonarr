using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class PackEpisodeSelectionServiceFixture : CoreTest<PackEpisodeSelectionService>
    {
        private RemoteEpisode _remoteEpisode;

        [SetUp]
        public void Setup()
        {
            // Three seasons of ten episodes, all aired and downloaded. Episode Ids are 101-110, 201-210 and 301-310
            var episodes = Enumerable.Range(1, 3)
                .SelectMany(season => Enumerable.Range(1, 10).Select(number => new Episode
                {
                    Id = (season * 100) + number,
                    SeriesId = 1,
                    SeasonNumber = season,
                    EpisodeNumber = number,
                    Monitored = true,
                    EpisodeFileId = 1,
                    AirDateUtc = DateTime.UtcNow.AddYears(-1)
                }))
                .ToList();

            _remoteEpisode = new RemoteEpisode
            {
                Series = Builder<Series>.CreateNew().With(s => s.Id = 1).Build(),
                Episodes = episodes,
                ParsedEpisodeInfo = new ParsedEpisodeInfo
                {
                    FullSeason = true,
                    SeasonNumbers = [1, 2, 3]
                },
                Release = new TorrentInfo
                {
                    Title = "Series.Title.S01-S03.720p.WEB-DL-RlsGrp",
                    DownloadProtocol = DownloadProtocol.Torrent,
                    Size = 30_000
                }
            };
        }

        private void GivenMissingEpisodes(params int[] episodeIds)
        {
            foreach (var episode in _remoteEpisode.Episodes.Where(e => episodeIds.Contains(e.Id)))
            {
                episode.EpisodeFileId = 0;
            }
        }

        private void GivenMissingSeason(int seasonNumber)
        {
            GivenMissingEpisodes(_remoteEpisode.Episodes.Where(e => e.SeasonNumber == seasonNumber).Select(e => e.Id).ToArray());
        }

        [Test]
        public void should_select_only_missing_episodes()
        {
            GivenMissingEpisodes(203, 305);

            Subject.SelectWantedEpisodes(_remoteEpisode, null);

            _remoteEpisode.SelectedEpisodeIds.Should().Equal(203, 305);
            _remoteEpisode.Episodes.Select(e => e.Id).Should().Equal(203, 305);
            _remoteEpisode.RequiresFileSelection.Should().BeTrue();
        }

        [Test]
        public void should_estimate_size_of_selected_episodes()
        {
            GivenMissingEpisodes(201, 202, 203);

            Subject.SelectWantedEpisodes(_remoteEpisode, null);

            _remoteEpisode.SelectedSize.Should().Be(3_000);
            _remoteEpisode.DownloadSize.Should().Be(3_000);
        }

        [Test]
        public void should_not_select_episodes_of_usenet_release()
        {
            _remoteEpisode.Release = new ReleaseInfo
            {
                Title = "Series.Title.S01-S03.720p.WEB-DL-RlsGrp",
                DownloadProtocol = DownloadProtocol.Usenet
            };

            GivenMissingSeason(2);

            Subject.SelectWantedEpisodes(_remoteEpisode, null);

            _remoteEpisode.HasSelectedEpisodes.Should().BeFalse();
        }

        [Test]
        public void should_select_missing_episodes_of_season_pack()
        {
            _remoteEpisode.ParsedEpisodeInfo.SeasonNumbers = [2];
            _remoteEpisode.Episodes = _remoteEpisode.Episodes.Where(e => e.SeasonNumber == 2).ToList();
            GivenMissingEpisodes(204);

            Subject.SelectWantedEpisodes(_remoteEpisode, null);

            _remoteEpisode.SelectedEpisodeIds.Should().Equal(204);
            _remoteEpisode.RequiresFileSelection.Should().BeTrue();
        }

        [Test]
        public void should_not_select_episodes_of_release_that_is_not_a_pack()
        {
            _remoteEpisode.ParsedEpisodeInfo.FullSeason = false;
            _remoteEpisode.ParsedEpisodeInfo.SeasonNumbers = [2];
            GivenMissingSeason(2);

            Subject.SelectWantedEpisodes(_remoteEpisode, null);

            _remoteEpisode.HasSelectedEpisodes.Should().BeFalse();
        }

        [Test]
        public void should_not_select_episodes_of_pack_with_unaired_episodes()
        {
            GivenMissingEpisodes(201);
            _remoteEpisode.Episodes.Single(e => e.Id == 310).AirDateUtc = DateTime.UtcNow.AddDays(7);

            Subject.SelectWantedEpisodes(_remoteEpisode, null);

            _remoteEpisode.HasSelectedEpisodes.Should().BeFalse();
            _remoteEpisode.Episodes.Should().HaveCount(30);
        }

        [Test]
        public void should_not_select_unmonitored_or_unaired_missing_episodes()
        {
            GivenMissingEpisodes(101, 301);

            _remoteEpisode.Episodes.Single(e => e.Id == 101).Monitored = false;
            _remoteEpisode.Episodes.Single(e => e.Id == 301).AirDateUtc = DateTime.UtcNow.AddDays(7);

            Subject.SelectWantedEpisodes(_remoteEpisode, null);

            _remoteEpisode.HasSelectedEpisodes.Should().BeFalse();
            _remoteEpisode.Episodes.Should().HaveCount(30);
        }

        [Test]
        public void should_select_missing_episodes_without_air_date()
        {
            GivenMissingEpisodes(203, 204);

            _remoteEpisode.Episodes.Single(e => e.Id == 204).AirDateUtc = null;

            Subject.SelectWantedEpisodes(_remoteEpisode, null);

            _remoteEpisode.SelectedEpisodeIds.Should().Equal(203, 204);
            _remoteEpisode.RequiresFileSelection.Should().BeTrue();
        }

        [Test]
        public void should_select_searched_episodes_even_if_they_are_not_missing()
        {
            GivenMissingEpisodes(305);

            var searchCriteria = new SingleEpisodeSearchCriteria
            {
                SeasonNumber = 1,
                EpisodeNumber = 2,
                Episodes = _remoteEpisode.Episodes.Where(e => e.Id == 102).ToList()
            };

            Subject.SelectWantedEpisodes(_remoteEpisode, searchCriteria);

            _remoteEpisode.SelectedEpisodeIds.Should().Equal(102, 305);
        }

        [Test]
        public void should_select_whole_searched_season()
        {
            var searchCriteria = new SeasonSearchCriteria
            {
                SeasonNumber = 1,
                Episodes = _remoteEpisode.Episodes.Where(e => e.SeasonNumber == 1).ToList()
            };

            Subject.SelectWantedEpisodes(_remoteEpisode, searchCriteria);

            _remoteEpisode.Episodes.Should().HaveCount(10).And.OnlyContain(e => e.SeasonNumber == 1);
        }

        [Test]
        public void should_not_require_file_selection_when_every_episode_is_selected()
        {
            GivenMissingSeason(1);
            GivenMissingSeason(2);
            GivenMissingSeason(3);

            Subject.SelectWantedEpisodes(_remoteEpisode, null);

            _remoteEpisode.SelectedEpisodeIds.Should().HaveCount(30);
            _remoteEpisode.RequiresFileSelection.Should().BeFalse();
            _remoteEpisode.SelectedSize.Should().BeNull();
        }

        [Test]
        public void should_ignore_searched_episodes_not_in_the_pack()
        {
            var searchCriteria = new SeasonSearchCriteria
            {
                SeasonNumber = 5,
                Episodes = new List<Episode> { new Episode { Id = 501, SeasonNumber = 5 } }
            };

            Subject.SelectWantedEpisodes(_remoteEpisode, searchCriteria);

            _remoteEpisode.HasSelectedEpisodes.Should().BeFalse();
        }
    }
}

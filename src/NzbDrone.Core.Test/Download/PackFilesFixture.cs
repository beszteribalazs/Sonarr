using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Download
{
    [TestFixture]
    public class PackFilesFixture : CoreTest
    {
        [TestCase("Series_Title_720p_HUN_ENG/S04/S04E01.mkv", 4, 1)]
        [TestCase("Series_Title_720p_HUN_ENG/S04/Series.Title.S04E01.720p.mkv", 4, 1)]
        [TestCase("Series.Title.S01-S08.720p/Series Title - S03E10 - Episode Title.mkv", 3, 10)]
        [TestCase("Series.Title.S01-S08.720p/Season 2/Series.Title.S02E05.720p.srt", 2, 5)]
        [TestCase("Series.Title.S01-S08.720p\\S06\\Series.Title.S06E01.mkv", 6, 1)]
        public void should_parse_season_and_episode_of_file(string path, int season, int episode)
        {
            var file = PackFiles.Parse(path);

            file.SeasonNumber.Should().Be(season);
            file.EpisodeNumbers.Should().Equal(episode);
        }

        [Test]
        public void should_parse_every_episode_of_multi_episode_file()
        {
            PackFiles.Parse("Pack/S02/Series.Title.S02E03E04.720p.mkv").EpisodeNumbers.Should().Equal(3, 4);
        }

        [Test]
        public void should_parse_only_season_from_season_folder()
        {
            var file = PackFiles.Parse("Series.Title.S01-S08.720p/Season 7/01.mkv");

            file.SeasonNumber.Should().Be(7);
            file.EpisodeNumbers.Should().BeEmpty();
        }

        [TestCase("Series.Title.S01-S08.720p/Series.Title.S01-S08.720p.nfo")]
        [TestCase("Series.Title.S01-S08.720p/Extras/Behind the Scenes.mkv")]
        [TestCase("")]
        public void should_return_null_when_season_is_unknown(string path)
        {
            PackFiles.Parse(path).Should().BeNull();
        }

        private static List<Episode> WantedEpisodes()
        {
            return
            [
                new Episode { SeasonNumber = 2, EpisodeNumber = 3 },
                new Episode { SeasonNumber = 4, EpisodeNumber = 1, SceneSeasonNumber = 3, SceneEpisodeNumber = 12 }
            ];
        }

        [TestCase("Pack/S02/S02E03.mkv", true)]
        [TestCase("Pack/S02/S02E04.mkv", false)]
        [TestCase("Pack/S02/S02E02E03.mkv", true)]
        [TestCase("Pack/S03/S03E12.mkv", true)]
        [TestCase("Pack/S03/S03E11.mkv", false)]
        [TestCase("Pack/S01/S01E03.mkv", false)]
        [TestCase("Pack/Season 2/01.mkv", true)]
        [TestCase("Pack/Season 5/01.mkv", false)]
        public void should_check_whether_file_is_wanted(string path, bool wanted)
        {
            PackFiles.IsWanted(PackFiles.Parse(path), WantedEpisodes()).Should().Be(wanted);
        }
    }
}

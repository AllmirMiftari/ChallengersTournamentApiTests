using AutoMapper;
using ChallengersTournamentApi.Mappings.Game;
using ChallengersTournamentApi.Mappings.Leaderboard;
using ChallengersTournamentApi.Mappings.Match;
using ChallengersTournamentApi.Mappings.Player;
using ChallengersTournamentApi.Mappings.Team;
using ChallengersTournamentApi.Mappings.Tournament;

namespace ChallengersTournamentApi.Tests.Helpers;

public static class MapperFactory
{
    public static IMapper Create() =>
        new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<GameMappingProfile>();
            cfg.AddProfile<TournamentMappingProfile>();
            cfg.AddProfile<PlayerMappingProfile>();
            cfg.AddProfile<TeamMappingProfile>();
            cfg.AddProfile<MatchMappingProfile>();
            cfg.AddProfile<LeaderboardMappingProfile>();
        }).CreateMapper();
}

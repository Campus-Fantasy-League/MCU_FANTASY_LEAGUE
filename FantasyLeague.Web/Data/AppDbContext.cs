using FantasyLeague.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FantasyLeague.Web.Data;

public class AppDbContext : IdentityDbContext<IdentityUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Team> Teams => Set<Team>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<Gameweek> Gameweeks => Set<Gameweek>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<LeagueFixture> LeagueFixtures => Set<LeagueFixture>();
    public DbSet<MatchEvent> MatchEvents => Set<MatchEvent>();
    public DbSet<Squad> Squads => Set<Squad>();
    public DbSet<SquadPlayer> SquadPlayers => Set<SquadPlayer>();
    public DbSet<SquadGameweekPick> SquadGameweekPicks => Set<SquadGameweekPick>();
    public DbSet<SquadGameweekTransfer> SquadGameweekTransfers => Set<SquadGameweekTransfer>();
    public DbSet<PlayerPoints> PlayerPoints => Set<PlayerPoints>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b); // required for Identity tables

        b.Entity<Player>().Property(p => p.Price).HasPrecision(10, 2);
        b.Entity<Player>().Property(p => p.Position).HasConversion<string>();
        b.Entity<Player>().HasIndex(p => p.ExternalId).IsUnique();
        b.Entity<Team>().HasIndex(t => t.ExternalId).IsUnique();
        b.Entity<Squad>().Property(s => s.Budget).HasPrecision(10, 2);
        b.Entity<MatchEvent>().Property(e => e.EventType).HasConversion<string>();

        b.Entity<SquadPlayer>().HasKey(sp => new { sp.SquadId, sp.PlayerId });
        b.Entity<SquadGameweekPick>().HasKey(p => new { p.SquadId, p.GameweekId, p.PlayerId });
        b.Entity<SquadGameweekPick>().HasOne<Squad>().WithMany().HasForeignKey(p => p.SquadId);
        b.Entity<SquadGameweekPick>().HasOne<Gameweek>().WithMany().HasForeignKey(p => p.GameweekId);
        b.Entity<SquadGameweekPick>().HasOne<Player>().WithMany().HasForeignKey(p => p.PlayerId);
        b.Entity<SquadGameweekTransfer>().HasKey(t => new { t.SquadId, t.GameweekId });
        b.Entity<SquadGameweekTransfer>().HasOne<Squad>().WithMany().HasForeignKey(t => t.SquadId);
        b.Entity<SquadGameweekTransfer>().HasOne<Gameweek>().WithMany().HasForeignKey(t => t.GameweekId);

        b.Entity<Match>().HasOne<Gameweek>().WithMany().HasForeignKey(m => m.GameweekId);
        b.Entity<Match>().HasOne<Team>().WithMany().HasForeignKey(m => m.HomeTeamId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Match>().HasOne<Team>().WithMany().HasForeignKey(m => m.AwayTeamId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<MatchEvent>().HasOne<Match>().WithMany().HasForeignKey(e => e.MatchId);
        b.Entity<MatchEvent>().HasOne<Player>().WithMany().HasForeignKey(e => e.PlayerId);
        b.Entity<LeagueFixture>().HasIndex(f => f.ExternalId).IsUnique();
        b.Entity<LeagueFixture>().HasOne<Team>().WithMany().HasForeignKey(f => f.HomeTeamId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<LeagueFixture>().HasOne<Team>().WithMany().HasForeignKey(f => f.AwayTeamId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<PlayerPoints>().HasOne<Player>().WithMany().HasForeignKey(p => p.PlayerId);
        b.Entity<PlayerPoints>().HasOne<Gameweek>().WithMany().HasForeignKey(p => p.GameweekId);
        b.Entity<PlayerPoints>().HasIndex(p => new { p.PlayerId, p.GameweekId }).IsUnique();
    }
}

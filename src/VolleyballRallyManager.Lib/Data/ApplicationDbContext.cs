using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VolleyballRallyManager.Lib.Models;

namespace VolleyballRallyManager.Lib.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Team> Teams { get; set; }
        public DbSet<RoundTemplate> RoundTemplates { get; set; }
        public DbSet<Match> Matches { get; set; }
        public DbSet<MatchSet> MatchSets { get; set; }
        public DbSet<Bulletin> Bulletins { get; set; }
        public DbSet<MatchUpdate> MatchUpdates { get; set; }
        public DbSet<Division> Divisions { get; set; }
        public DbSet<Tournament> Tournaments { get; set; }
        public DbSet<TournamentDivision> TournamentDivisions { get; set; }
        public DbSet<TournamentTeamDivision> TournamentTeamDivisions { get; set; }
        public DbSet<TournamentRound> TournamentRounds { get; set; }
        public DbSet<TournamentRoundTeam> TournamentRoundTeams { get; set; }
        public DbSet<TournamentAward> TournamentAwards { get; set; }
        public DbSet<Announcement> Announcements { get; set; }
        public DbSet<AnnouncementHistoryLog> AnnouncementHistoryLogs { get; set; }
        public DbSet<ChatRoom> ChatRooms { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<ChatRoomMembership> ChatRoomMemberships { get; set; }
        public DbSet<OAuthClient> OAuthClients { get; set; }
        public DbSet<OAuthAuthorizationCode> OAuthAuthorizationCodes { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // TournamentDivision and Team use single TournamentRoundId primary keys (inherited from BaseEntity)

            builder.Entity<TournamentTeamDivision>()
                .HasOne(ttd => ttd.Tournament)
                .WithMany(t => t.TournamentTeamDivisions)
                .HasForeignKey(ttd => ttd.TournamentId);

            /*builder.Entity<Team>()
                .HasOne(ttd => ttd.Team)
                .WithMany(t => t.TournamentTeamDivisions)
                .HasForeignKey(ttd => ttd.TeamId);
*/
            builder.Entity<TournamentTeamDivision>()
                .HasOne(ttd => ttd.Division)
                .WithMany(d => d.TournamentTeamDivisions)
                .HasForeignKey(ttd => ttd.DivisionId);

            // Configure Team relationships
            /* builder.Entity<Team>()
                 .HasMany(t => t.HomeMatches);

             builder.Entity<Team>()
                 .HasMany(t => t.AwayMatches);
 */
            // Configure Division relationships
            builder.Entity<Division>()
                .HasMany(d => d.TournamentTeamDivisions);
            //.WithOne(t => t.Division)
            //.HasForeignKey("DivisionId")
            //.OnDelete(DeleteBehavior.Restrict);

            // Configure Match relationships
            builder.Entity<Match>()
                .HasMany(m => m.Updates)
                .WithOne(u => u.Match)
                .HasForeignKey(u => u.MatchId);

            builder.Entity<Match>()
                .HasMany(m => m.Sets)
                .WithOne(ms => ms.Match)
                .HasForeignKey(ms => ms.MatchId)
                .OnDelete(DeleteBehavior.Cascade);
            /*builder.Entity<Match>()
                            .WithOne(m => m.HomeTeam)
                            .HasForeignKey(m => m.HomeTeamId)
                            .OnDelete(DeleteBehavior.Restrict);
                            builder.Entity<Match>()
                            .WithOne(m => m.AwayTeam)
                            .HasForeignKey(m => m.AwayTeamId)
                            .OnDelete(DeleteBehavior.Restrict);*/

            // Configure required properties
            builder.Entity<Team>()
                .Property(t => t.Name)
                .IsRequired();

            builder.Entity<Division>()
                .Property(d => d.Name)
                .IsRequired();

            builder.Entity<RoundTemplate>()
                .Property(r => r.Name)
                .IsRequired();

            // Configure RoundTemplate table name
            builder.Entity<RoundTemplate>()
                .ToTable("RoundTemplates");

            // Configure RoundTemplate enums as strings
            builder.Entity<RoundTemplate>()
                .Property(r => r.RecommendedMatchGenerationStrategy)
                .HasConversion<string>();

            builder.Entity<RoundTemplate>()
                .Property(r => r.RecommendedTeamSelectionStrategy)
                .HasConversion<string>();

            builder.Entity<Match>()
                .Property(m => m.CourtLocation)
                .IsRequired();

            builder.Entity<Bulletin>()
                .Property(a => a.Content)
                .IsRequired();

            builder.Entity<Announcement>()
                .Property(a => a.Title)
                .IsRequired()
                .HasMaxLength(200);

            builder.Entity<Announcement>()
                .Property(a => a.Content)
                .IsRequired();

            builder.Entity<Announcement>()
                .HasMany(a => a.HistoryLogs)
                .WithOne(h => h.Announcement)
                .HasForeignKey(h => h.AnnouncementId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<MatchUpdate>()
                .Property(u => u.Content)
                .IsRequired();

            builder.Entity<Bulletin>()
                .Property(o => o.Priority)
                .HasConversion<string>(); // Tells EF Core to store as string

            builder.Entity<MatchUpdate>()
                .Property(o => o.UpdateType)
                .HasConversion<string>(); // Tells EF Core to store as string

            builder.Entity<Announcement>()
                .Property(o => o.Priority)
                .HasConversion<string>(); // Tells EF Core to store as string

            // Configure TournamentRound relationships
            builder.Entity<TournamentRound>()
                .HasOne(tr => tr.Tournament)
                .WithMany()
                .HasForeignKey(tr => tr.TournamentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TournamentRound>()
                .HasOne(tr => tr.Division)
                .WithMany()
                .HasForeignKey(tr => tr.DivisionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<TournamentRound>()
                .HasOne(tr => tr.Round)
                .WithMany()
                .HasForeignKey(tr => tr.RoundTemplateId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<TournamentRound>()
                .HasMany(tr => tr.TournamentRoundTeams)
                .WithOne(trt => trt.TournamentRound)
                .HasForeignKey(trt => trt.TournamentRoundId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure TournamentRound enums as strings
            builder.Entity<TournamentRound>()
                .Property(tr => tr.AdvancingTeamSelectionStrategy)
                .HasConversion<string>();

            builder.Entity<TournamentRound>()
                .Property(tr => tr.QualifyingTeamSelectionStrategy)
                .HasConversion<string>();

            builder.Entity<TournamentRound>()
                .Property(tr => tr.MatchGenerationStrategy)
                .HasConversion<string>();

            builder.Entity<TournamentRound>()
                .Property(tr => tr.GroupingStrategy)
                .HasConversion<string>();

            // Configure TournamentRoundTeam relationships
            builder.Entity<TournamentRoundTeam>()
                .HasOne(trt => trt.Tournament)
                .WithMany()
                .HasForeignKey(trt => trt.TournamentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TournamentRoundTeam>()
                .HasOne(trt => trt.Division)
                .WithMany()
                .HasForeignKey(trt => trt.DivisionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<TournamentRoundTeam>()
                .HasOne(trt => trt.Round)
                .WithMany()
                .HasForeignKey(trt => trt.RoundTemplateId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<TournamentRoundTeam>()
                .HasOne(trt => trt.Team)
                .WithMany()
                .HasForeignKey(trt => trt.TeamId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configure ChatRoom
            builder.Entity<ChatRoom>()
                .Property(cr => cr.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Entity<ChatRoom>()
                .Property(cr => cr.RoomType)
                .HasConversion<string>();

            builder.Entity<ChatRoom>()
                .HasMany(cr => cr.Memberships)
                .WithOne(m => m.ChatRoom)
                .HasForeignKey(m => m.ChatRoomId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ChatRoom>()
                .HasMany(cr => cr.Messages)
                .WithOne(m => m.ChatRoom)
                .HasForeignKey(m => m.ChatRoomId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configure ChatMessage
            builder.Entity<ChatMessage>()
                .Property(cm => cm.Content)
                .IsRequired();

            builder.Entity<ChatMessage>()
                .Property(cm => cm.SenderId)
                .IsRequired();

            builder.Entity<ChatMessage>()
                .Property(cm => cm.SenderName)
                .IsRequired()
                .HasMaxLength(100);

            // Configure ChatRoomMembership
            builder.Entity<ChatRoomMembership>()
                .Property(crm => crm.UserId)
                .IsRequired();

            // Create index for faster queries
            builder.Entity<ChatMessage>()
                .HasIndex(cm => new { cm.ChatRoomId, cm.Timestamp });

            builder.Entity<ChatRoomMembership>()
                .HasIndex(crm => new { crm.UserId, crm.ChatRoomId })
                .IsUnique();

            builder.Entity<OAuthClient>().HasIndex(client => client.ClientId).IsUnique();
            builder.Entity<TournamentAward>().HasOne(a => a.Tournament).WithMany().HasForeignKey(a => a.TournamentId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<TournamentAward>().HasOne(a => a.Division).WithMany().HasForeignKey(a => a.DivisionId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<OAuthClient>().Property(client => client.ClientId).HasMaxLength(64).IsRequired();
            builder.Entity<OAuthClient>().Property(client => client.ClientName).HasMaxLength(256);
            builder.Entity<OAuthClient>().Property(client => client.RedirectUrisJson).IsRequired();
            builder.Entity<OAuthAuthorizationCode>().HasIndex(code => code.CodeHash).IsUnique();
            builder.Entity<OAuthAuthorizationCode>().HasIndex(code => code.ExpiresAt);
            builder.Entity<OAuthAuthorizationCode>().Property(code => code.CodeHash).HasMaxLength(64).IsRequired();
            builder.Entity<OAuthAuthorizationCode>().Property(code => code.ClientId).HasMaxLength(64).IsRequired();
            builder.Entity<OAuthAuthorizationCode>().Property(code => code.UserId).HasMaxLength(450).IsRequired();
            builder.Entity<OAuthAuthorizationCode>().Property(code => code.RedirectUri).HasMaxLength(2048).IsRequired();
            builder.Entity<OAuthAuthorizationCode>().Property(code => code.CodeChallenge).HasMaxLength(128).IsRequired();
            builder.Entity<OAuthAuthorizationCode>().Property(code => code.Resource).HasMaxLength(2048);

        }
    }
}

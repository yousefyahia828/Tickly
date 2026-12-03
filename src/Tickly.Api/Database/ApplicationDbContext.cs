using Tickly.Api.Notifications;
using Tickly.Api.Outbox;
using Tickly.Api.Pomodoro;
using Tickly.Api.Scoring;
using Tickly.Api.Todos;
using Tickly.Api.Users;

namespace Tickly.Api.Database;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<User> Users { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<EmailVerificationToken> EmailVerificationTokens { get; set; }
    public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }
    public DbSet<OutboxMessage> OutboxMessages { get; set; }
    public DbSet<TodoItem> TodoItems { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<UserProgress> UserProgresses { get; set; }
    public DbSet<ScoreEvent> ScoreEvents { get; set; }
    public DbSet<PomodoroSession> PomodoroSessions { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}

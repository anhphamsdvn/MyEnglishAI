using Microsoft.EntityFrameworkCore;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<VocabularyItem> VocabularyItems => Set<VocabularyItem>();
    public DbSet<ReviewCard> ReviewCards => Set<ReviewCard>();
    public DbSet<StudyLog> StudyLogs => Set<StudyLog>();
    public DbSet<WritingSubmission> WritingSubmissions => Set<WritingSubmission>();
    public DbSet<ConversationSession> ConversationSessions => Set<ConversationSession>();
    public DbSet<ConversationMessage> ConversationMessages => Set<ConversationMessage>();
    public DbSet<SeedBatch> SeedBatches => Set<SeedBatch>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<VocabularyItem>(e =>
        {
            e.Property(v => v.Word).HasMaxLength(100);
            e.Property(v => v.NormalizedWord).HasMaxLength(100);
            e.HasIndex(v => v.NormalizedWord).IsUnique();
            e.HasIndex(v => v.Topic);
            e.OwnsMany(v => v.Examples, x => x.ToJson());
            e.HasOne(v => v.Card).WithOne().HasForeignKey<ReviewCard>(c => c.VocabularyItemId).IsRequired();
            e.Navigation(v => v.Card).AutoInclude();
        });
        model.Entity<ReviewCard>().HasIndex(c => c.DueOn);
        model.Entity<StudyLog>(e =>
        {
            e.HasIndex(l => l.Date);
            // Deleting a word keeps the study history that streaks are built from.
            e.HasOne<VocabularyItem>().WithMany().HasForeignKey(l => l.VocabularyItemId).OnDelete(DeleteBehavior.SetNull);
        });
        model.Entity<WritingSubmission>().OwnsMany(w => w.Corrections, x => x.ToJson());
        model.Entity<ConversationSession>()
            .HasMany(s => s.Messages).WithOne().HasForeignKey(m => m.ConversationSessionId);
    }
}
